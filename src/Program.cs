using System;
using System.Reflection;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("AudioSwitch")]
[assembly: AssemblyProduct("AudioSwitch")]
[assembly: AssemblyDescription("One-click audio output switcher for the Windows tray")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace AudioSwitch
{
    static class Program
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "AudioSwitch";

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        static NotifyIcon tray;
        static IntPtr iconHandle;
        static string iconState;

        [STAThread]
        static int Main(string[] args)
        {
            SetProcessDPIAware();
            if (args.Length > 0 && args[0] == "--list") { List(); return 0; }
            if (args.Length > 0 && args[0] == "--selftest") { SelfTest(); return 0; }
            bool showNow = args.Length > 0 && args[0] == "--show";

            bool created;
            using (var mutex = new Mutex(true, "AudioSwitch.SingleInstance", out created))
            {
                if (!created) return 0;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                string cfg = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AudioSwitch.cfg");
                Tr.Code = Tr.Read(cfg) ?? Tr.SystemDefault();
                var fly = new Flyout();
                tray = new NotifyIcon();
                BuildMenu(fly);
                tray.MouseUp += delegate (object s, MouseEventArgs e)
                {
                    if (e.Button != MouseButtons.Left) return;
                    if (fly.Visible) fly.HideFlyout();
                    else if ((DateTime.UtcNow - fly.HiddenAt).TotalMilliseconds > 300) fly.ShowFlyout();
                };
                fly.StateChanged += delegate { UpdateTray(fly); };
                UpdateTray(fly);
                tray.Visible = true;
                if (showNow) fly.ShowFlyout();
                Application.Run();
                tray.Visible = false;
            }
            return 0;
        }

        static void BuildMenu(Flyout fly)
        {
            var menu = new ContextMenuStrip();
            var auto = new ToolStripMenuItem(Tr.S("autostart"));
            auto.Checked = AutostartOn();
            auto.Click += delegate { SetAutostart(!auto.Checked); auto.Checked = AutostartOn(); };
            menu.Items.Add(auto);
            var lang = new ToolStripMenuItem(Tr.S("language"));
            for (int i = 0; i < Tr.Codes.Length; i++)
            {
                string code = Tr.Codes[i];
                var item = new ToolStripMenuItem(Tr.Names[i]);
                item.Checked = code == Tr.Code;
                item.Click += delegate { Tr.Code = code; fly.SaveConfig(); BuildMenu(fly); fly.Invalidate(); };
                lang.DropDownItems.Add(item);
            }
            menu.Items.Add(lang);
            menu.Items.Add(Tr.S("exit")).Click += delegate { tray.Visible = false; Application.Exit(); };
            tray.ContextMenuStrip = menu;
        }

        static void UpdateTray(Flyout fly)
        {
            string label = null;
            foreach (var s in fly.Slots) if (s.Id == fly.DefaultId) label = s.Label;
            string kind = Glyph.KindFor(label);
            bool light = false;
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("SystemUsesLightTheme");
                    light = v is int && (int)v == 1;
                }
            }
            catch { }
            string state = kind + light + (label ?? "");
            if (state == iconState) return;
            iconState = state;
            using (var bmp = new Bitmap(32, 32))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Glyph.Draw(g, kind, new RectangleF(1, 1, 30, 30), light ? Color.Black : Color.White, 2f);
                }
                IntPtr h = bmp.GetHicon();
                tray.Icon = Icon.FromHandle(h);
                if (iconHandle != IntPtr.Zero) DestroyIcon(iconHandle);
                iconHandle = h;
            }
            string text = "AudioSwitch" + (label != null ? ": " + label : "");
            tray.Text = text.Length > 63 ? text.Substring(0, 63) : text;
        }

        static bool AutostartOn()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null; }
            catch { return false; }
        }

        static void SetAutostart(bool on)
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (on) k.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(RunName, false);
                }
            }
            catch { }
        }

        // Round trip on an app that is not playing: route it away, read back, hand it back.
        static void SelfTest()
        {
            string def = Audio.GetDefaultId();
            Console.WriteLine("setdefault(current) hr=" + Audio.SetDefault(def));
            string other = null;
            foreach (var d in Audio.GetDevices()) if (d.Id != def) other = d.Id;
            foreach (var a in Audio.GetApps())
            {
                if (a.Active || a.DeviceId != null || other == null) continue;
                Console.WriteLine("app " + a.Key);
                Console.WriteLine("set ok=" + Audio.SetAppDevice(a.Pids[0], other) + " readback match=" + (Audio.GetAppDevice(a.Pids[0]) == other));
                Console.WriteLine("clear ok=" + Audio.SetAppDevice(a.Pids[0], null) + " readback=" + (Audio.GetAppDevice(a.Pids[0]) ?? "-"));
                return;
            }
            Console.WriteLine("no idle app to test with");
        }

        // Diagnostic output: AudioSwitch.exe --list > out.txt
        static void List()
        {
            string def = Audio.GetDefaultId();
            foreach (var d in Audio.GetDevices())
                Console.WriteLine("device\t" + (d.Id == def ? "*" : " ") + "\t" + d.Id + "\t" + d.Desc + "\t" + d.Iface);
            Console.WriteLine("routing\t" + Audio.RoutingAvailable);
            foreach (var a in Audio.GetApps())
                Console.WriteLine("app\t" + a.Key + "\tvol=" + a.Volume + "\tmute=" + a.Muted + "\tactive=" + a.Active + "\troute=" + (a.DeviceId ?? "-"));
        }
    }
}
