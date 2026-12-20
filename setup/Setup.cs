using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("AudioSwitch Setup")]
[assembly: AssemblyProduct("AudioSwitch")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace AudioSwitch
{
    // Per-user installer: copies the app to %LOCALAPPDATA%\Programs\AudioSwitch, no admin rights.
    // The same exe is copied along as Uninstall.exe and removes everything with --uninstall.
    static class Setup
    {
        const string Version = "1.0.0";
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AudioSwitch";

        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        static string Dest
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AudioSwitch"); }
        }
        static string Exe { get { return Path.Combine(Dest, "AudioSwitch.exe"); } }
        static string Cfg { get { return Path.Combine(Dest, "AudioSwitch.cfg"); } }
        static string Shortcut
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "AudioSwitch.lnk"); }
        }

        [STAThread]
        static int Main(string[] args)
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Tr.Code = Tr.Read(Cfg) ?? Tr.SystemDefault();
            bool silent = Array.IndexOf(args, "--silent") >= 0;
            try
            {
                if (Array.IndexOf(args, "--uninstall") >= 0)
                {
                    if (silent || MessageBox.Show(Tr.S("uninstq"), "AudioSwitch", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        Uninstall();
                    return 0;
                }
                if (silent)
                {
                    // AudioSwitch-Setup.exe --silent [de|en|fr|it|es]
                    foreach (var a in args) if (Array.IndexOf(Tr.Codes, a) >= 0) Tr.Code = a;
                    Install(Tr.Code, true);
                    return 0;
                }
            }
            catch (Exception ex)
            {
                if (!silent) MessageBox.Show(Tr.S("failed") + "\n" + ex.Message, "AudioSwitch", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
            Application.Run(new SetupForm());
            return 0;
        }

        static void StopApp()
        {
            foreach (var p in Process.GetProcessesByName("AudioSwitch"))
            {
                try { p.Kill(); p.WaitForExit(3000); } catch { }
            }
        }

        public static void Install(string lang, bool autostart)
        {
            StopApp();
            Directory.CreateDirectory(Dest);
            using (var src = Assembly.GetExecutingAssembly().GetManifestResourceStream("AudioSwitch.exe"))
            using (var dst = File.Create(Exe))
                src.CopyTo(dst);
            string self = Application.ExecutablePath, uninst = Path.Combine(Dest, "Uninstall.exe");
            if (!string.Equals(self, uninst, StringComparison.OrdinalIgnoreCase)) File.Copy(self, uninst, true);
            Tr.Write(Cfg, lang);

            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic link = shell.CreateShortcut(Shortcut);
            link.TargetPath = Exe;
            link.Save();

            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (autostart) k.SetValue("AudioSwitch", "\"" + Exe + "\"");
                else k.DeleteValue("AudioSwitch", false);
            }
            using (var k = Registry.CurrentUser.CreateSubKey(UninstKey))
            {
                k.SetValue("DisplayName", "AudioSwitch");
                k.SetValue("DisplayVersion", Version);
                k.SetValue("DisplayIcon", Exe);
                k.SetValue("InstallLocation", Dest);
                k.SetValue("UninstallString", "\"" + uninst + "\" --uninstall");
                k.SetValue("QuietUninstallString", "\"" + uninst + "\" --uninstall --silent");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
            Process.Start(Exe);
        }

        static void Uninstall()
        {
            StopApp();
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                if (k != null) k.DeleteValue("AudioSwitch", false);
            Registry.CurrentUser.DeleteSubKeyTree(UninstKey, false);
            try { File.Delete(Shortcut); } catch { }
            // This exe sits in the folder it removes, so a detached cmd deletes it a moment later.
            var psi = new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 >nul & rd /s /q \"" + Dest + "\"");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WorkingDirectory = Path.GetTempPath();
            Process.Start(psi);
        }
    }

    class SetupForm : Form
    {
        readonly Label tagline = new Label(), langLabel = new Label();
        readonly ComboBox lang = new ComboBox();
        readonly CheckBox autostart = new CheckBox();
        readonly Button install = new Button();

        public SetupForm()
        {
            Text = "AudioSwitch Setup";
            Font = new Font("Segoe UI", 9f);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(380, 210);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            var title = new Label { Text = "AudioSwitch", Font = new Font("Segoe UI Semibold", 15f), Location = new Point(20, 16), AutoSize = true };
            tagline.SetBounds(22, 52, 340, 20);
            langLabel.SetBounds(22, 92, 110, 20);
            lang.SetBounds(136, 88, 222, 24);
            lang.DropDownStyle = ComboBoxStyle.DropDownList;
            lang.Items.AddRange(Tr.Names);
            lang.SelectedIndex = Array.IndexOf(Tr.Codes, Tr.Code);
            lang.SelectedIndexChanged += delegate { Tr.Code = Tr.Codes[lang.SelectedIndex]; Localize(); };
            autostart.SetBounds(22, 126, 340, 22);
            autostart.Checked = true;
            install.SetBounds(238, 164, 120, 30);
            install.Click += delegate { Run(); };
            AcceptButton = install;
            Controls.AddRange(new Control[] { title, tagline, langLabel, lang, autostart, install });
            Localize();
        }

        void Localize()
        {
            tagline.Text = Tr.S("tagline");
            langLabel.Text = Tr.S("language");
            autostart.Text = Tr.S("autostart");
            install.Text = Tr.S("install");
        }

        void Run()
        {
            install.Enabled = false;
            try
            {
                Setup.Install(Tr.Code, autostart.Checked);
                MessageBox.Show(this, Tr.S("done"), "AudioSwitch", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Tr.S("failed") + "\n" + ex.Message, "AudioSwitch", MessageBoxButtons.OK, MessageBoxIcon.Error);
                install.Enabled = true;
            }
        }
    }
}
