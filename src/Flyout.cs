using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AudioSwitch
{
    class Slot { public string Id, Label; }

    static class Glyph
    {
        public static GraphicsPath RR(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static void Rounded(Graphics g, Pen p, float x, float y, float w, float h, float r)
        {
            using (var path = RR(new RectangleF(x, y, w, h), r)) g.DrawPath(p, path);
        }

        // Icons are drawn in a 24x24 box, like the design.
        public static void Draw(Graphics g, string kind, RectangleF box, Color c, float width)
        {
            var st = g.Save();
            g.TranslateTransform(box.X, box.Y);
            g.ScaleTransform(box.Width / 24f, box.Height / 24f);
            using (var p = new Pen(c, width))
            using (var path = new GraphicsPath())
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                switch (kind)
                {
                    case "headset":
                        path.AddLine(4, 14, 4, 12); path.AddArc(4, 4, 16, 16, 180, 180); path.AddLine(20, 12, 20, 14);
                        g.DrawPath(p, path);
                        Rounded(g, p, 3, 14, 4, 6, 1.5f); Rounded(g, p, 17, 14, 4, 6, 1.5f);
                        break;
                    case "speaker":
                        Rounded(g, p, 6, 3, 12, 18, 2);
                        g.DrawEllipse(p, 9, 11, 6, 6); g.DrawEllipse(p, 11, 6.5f, 2, 2);
                        break;
                    case "lock":
                        Rounded(g, p, 5, 11, 14, 9, 2);
                        path.AddLine(8, 11, 8, 8); path.AddArc(8, 4, 8, 8, 180, 180); path.AddLine(16, 8, 16, 11);
                        g.DrawPath(p, path);
                        break;
                    case "unlock":
                        Rounded(g, p, 5, 11, 14, 9, 2);
                        path.AddLine(8, 11, 8, 8); path.AddArc(8, 4, 8, 8, 180, 140);
                        g.DrawPath(p, path);
                        break;
                    case "vol":
                    case "mute":
                        g.DrawPolygon(p, new[] { new PointF(4, 10), new PointF(4, 14), new PointF(7, 14), new PointF(12, 18), new PointF(12, 6), new PointF(7, 10) });
                        if (kind == "vol") g.DrawArc(p, 10, 8, 8, 8, -48, 96);
                        else { g.DrawLine(p, 16, 9, 21, 15); g.DrawLine(p, 21, 9, 16, 15); }
                        break;
                    case "plus":
                        g.DrawLine(p, 12, 5, 12, 19); g.DrawLine(p, 5, 12, 19, 12);
                        break;
                    case "trash":
                        g.DrawLine(p, 4, 7, 20, 7);
                        g.DrawLines(p, new[] { new PointF(9, 7), new PointF(9, 4), new PointF(15, 4), new PointF(15, 7) });
                        g.DrawLines(p, new[] { new PointF(6, 7), new PointF(7, 20), new PointF(17, 20), new PointF(18, 7) });
                        break;
                }
            }
            g.Restore(st);
        }

        public static string KindFor(string label)
        {
            string l = (label ?? "").ToLowerInvariant();
            return (l.Contains("headset") || l.Contains("kopfh") || l.Contains("headphone")) ? "headset" : "speaker";
        }
    }

    class Lay
    {
        public float W, H;
        public RectangleF[] Col, Btn, Area;
        public RectangleF Plus, Trash, Dock, Lock, Mute, Slider, Label, Value;
        public List<KeyValuePair<RectangleF, AppInfo>> Tiles = new List<KeyValuePair<RectangleF, AppInfo>>();
    }

    class Flyout : Form
    {
        static readonly Color Bg = Color.FromArgb(0x20, 0x22, 0x25), Panel = Color.FromArgb(0x2a, 0x2d, 0x31),
            Line = Color.FromArgb(0x34, 0x37, 0x3c), Off = Color.FromArgb(0x3a, 0x3e, 0x44), Fg = Color.FromArgb(0xf2, 0xf3, 0xf5),
            Dim = Color.FromArgb(0xb4, 0xb8, 0xbf), Dash = Color.FromArgb(0x5b, 0x60, 0x68), Red = Color.FromArgb(0xc9, 0x3c, 0x37),
            RedLine = Color.FromArgb(0xff, 0x8a, 0x84), Amber = Color.FromArgb(0xe8, 0xa1, 0x3a);

        public List<Slot> Slots = new List<Slot>();
        public string DefaultId;
        public DateTime HiddenAt = DateTime.MinValue;
        public event EventHandler StateChanged;

        List<DeviceInfo> devices = new List<DeviceInfo>();
        List<AppInfo> apps = new List<AppInfo>();
        readonly HashSet<string> unlocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string selKey, tipText;
        bool deleteMode, menuOpen, dragging, sliding;
        AppInfo pressApp;
        PointF pressPt, dragPt;
        float S = 1f;
        Color accent = Color.FromArgb(0x4c, 0xc2, 0xff), accentFg = Color.Black;
        readonly Timer timer = new Timer();
        readonly ToolTip tip = new ToolTip();
        readonly Font fLabel, fSmall, fText;
        readonly string cfgPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AudioSwitch.cfg");

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();

        public Flyout()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Bg;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            fLabel = new Font("Segoe UI Semibold", 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            fSmall = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
            fText = new Font("Segoe UI", 13f, FontStyle.Regular, GraphicsUnit.Pixel);
            using (var g = CreateGraphics()) S = g.DpiX / 96f;
            timer.Interval = 1000;
            timer.Tick += delegate { if (Visible && !dragging && !sliding && !menuOpen) RefreshData(); };
            LoadConfig();
            RefreshData();
        }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x80; return cp; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int round = 2;
            DwmSetWindowAttribute(Handle, 33, ref round, 4);
        }

        // ---------- config ----------

        void LoadConfig()
        {
            Slots.Clear();
            try
            {
                if (File.Exists(cfgPath))
                {
                    foreach (var line in File.ReadAllLines(cfgPath))
                    {
                        var p = line.Split('\t');
                        if (p.Length >= 2 && p[0].Length > 0 && p[0] != "lang") Slots.Add(new Slot { Id = p[0], Label = p[1] });
                    }
                    return;
                }
            }
            catch { }
            // First start: begin with the device that is the default right now.
            string def = Audio.GetDefaultId();
            foreach (var d in Audio.GetDevices())
                if (d.Id == def) Slots.Add(new Slot { Id = d.Id, Label = LabelFor(d) });
            SaveConfig();
        }

        public void SaveConfig()
        {
            try
            {
                var lines = new List<string>();
                lines.Add("lang\t" + Tr.Code);
                foreach (var s in Slots) lines.Add(s.Id + "\t" + s.Label);
                File.WriteAllLines(cfgPath, lines.ToArray());
            }
            catch { }
        }

        string LabelFor(DeviceInfo d)
        {
            string label = (d.Iface ?? "").ToLowerInvariant().Contains("headset") ? "Headset" : d.Desc;
            if (string.IsNullOrEmpty(label)) label = d.FullName;
            foreach (var s in Slots) if (s.Label == label) return d.FullName;
            return label;
        }

        // ---------- state ----------

        bool HasSlot(string id)
        {
            if (id == null) return false;
            foreach (var s in Slots) if (s.Id == id) return true;
            return false;
        }

        string ColOf(AppInfo a)
        {
            if (HasSlot(a.DeviceId)) return a.DeviceId;
            return HasSlot(DefaultId) ? DefaultId : null;
        }

        bool Locked(AppInfo a) { return a.DeviceId != null && !unlocked.Contains(a.Key); }

        AppInfo Sel()
        {
            foreach (var a in apps) if (a.Key == selKey) return a;
            return null;
        }

        string NameOf(AppInfo a)
        {
            string n;
            if (names.TryGetValue(a.Key, out n)) return n;
            n = null;
            try
            {
                if (a.Path != null)
                {
                    n = FileVersionInfo.GetVersionInfo(a.Path).FileDescription;
                    if (string.IsNullOrWhiteSpace(n)) n = System.IO.Path.GetFileNameWithoutExtension(a.Path);
                }
                else n = Process.GetProcessById((int)a.Pids[0]).ProcessName;
            }
            catch { }
            if (string.IsNullOrWhiteSpace(n)) n = a.Key;
            names[a.Key] = n.Trim();
            return names[a.Key];
        }

        Bitmap IconOf(AppInfo a)
        {
            Bitmap b;
            if (icons.TryGetValue(a.Key, out b)) return b;
            b = null;
            try
            {
                if (a.Path != null)
                    using (var ic = Icon.ExtractAssociatedIcon(a.Path)) b = ic.ToBitmap();
            }
            catch { }
            icons[a.Key] = b;
            return b;
        }

        static void SetRoute(AppInfo a, string id)
        {
            foreach (var pid in a.Pids) Audio.SetAppDevice(pid, id);
            a.DeviceId = id;
        }

        public void RefreshData()
        {
            Audio.Release(apps);
            devices = Audio.GetDevices();
            DefaultId = Audio.GetDefaultId();
            apps = Audio.GetApps();
            apps.Sort(delegate (AppInfo x, AppInfo y) { return string.Compare(NameOf(x), NameOf(y), StringComparison.CurrentCultureIgnoreCase); });
            Relayout();
            Invalidate();
            if (StateChanged != null) StateChanged(this, EventArgs.Empty);
        }

        void SwitchTo(Slot s)
        {
            Audio.SetDefault(s.Id);
            // Apps that were moved by hand but unlocked follow the button again.
            foreach (var a in apps)
                if (a.DeviceId != null && unlocked.Contains(a.Key)) SetRoute(a, null);
            unlocked.Clear();
            RefreshData();
        }

        void DropOn(AppInfo a, Slot s)
        {
            if (ColOf(a) == s.Id) return;
            SetRoute(a, s.Id == DefaultId ? null : s.Id);
            unlocked.Remove(a.Key);
            selKey = a.Key;
            RefreshData();
        }

        void ToggleLock(AppInfo a)
        {
            if (Locked(a))
            {
                if (a.DeviceId == DefaultId) SetRoute(a, null);
                else unlocked.Add(a.Key);
            }
            else if (a.DeviceId != null) unlocked.Remove(a.Key);
            else
            {
                string col = ColOf(a);
                if (col != null) SetRoute(a, col);
            }
            Invalidate();
        }

        // ---------- layout ----------

        Lay Compute()
        {
            var L = new Lay();
            int n = Slots.Count;
            var per = new List<AppInfo>[n];
            int max = 0;
            for (int i = 0; i < n; i++)
            {
                per[i] = new List<AppInfo>();
                foreach (var a in apps) if (ColOf(a) == Slots[i].Id) per[i].Add(a);
                max = Math.Max(max, per[i].Count);
            }
            int rows = Math.Max(2, (max + 3) / 4);
            float areaH = rows * 36 + (rows - 1) * 6;
            float colH = 8 + 60 + 8 + areaH + 8;
            float colsW = n * 188f;
            L.W = Math.Max(12 + colsW + 40 + 12, 340);
            L.H = 12 + colH + 10 + 52 + 12;
            L.Col = new RectangleF[n]; L.Btn = new RectangleF[n]; L.Area = new RectangleF[n];
            for (int i = 0; i < n; i++)
            {
                float x = 12 + i * 188f;
                L.Col[i] = new RectangleF(x, 12, 180, colH);
                L.Btn[i] = new RectangleF(x + 8, 20, 164, 60);
                L.Area[i] = new RectangleF(x + 8, 88, 164, areaH);
                for (int j = 0; j < per[i].Count; j++)
                    L.Tiles.Add(new KeyValuePair<RectangleF, AppInfo>(
                        new RectangleF(x + 9 + (j % 4) * 42, 88 + (j / 4) * 42, 36, 36), per[i][j]));
            }
            float sx = L.W - 12 - 40;
            float trashH = (float)Math.Round((colH - 6) / 4);
            L.Plus = new RectangleF(sx, 12, 40, colH - 6 - trashH);
            L.Trash = new RectangleF(sx, 12 + colH - trashH, 40, trashH);
            L.Dock = new RectangleF(12, 12 + colH + 10, L.W - 24, 52);
            float r = L.Dock.Right - 12, cy = L.Dock.Y + 26;
            L.Value = new RectangleF(r - 30, cy - 10, 30, 20); r -= 38;
            L.Slider = new RectangleF(r - 130, cy - 12, 130, 24); r -= 138;
            L.Mute = new RectangleF(r - 36, cy - 18, 36, 36); r -= 44;
            L.Lock = new RectangleF(r - 36, cy - 18, 36, 36); r -= 44;
            L.Label = new RectangleF(L.Dock.X + 12, cy - 10, Math.Max(0, r - L.Dock.X - 12), 20);
            return L;
        }

        void Relayout()
        {
            var L = Compute();
            var size = new Size((int)Math.Ceiling(L.W * S), (int)Math.Ceiling(L.H * S));
            if (size == ClientSize) return;
            int right = Right, bottom = Bottom;
            bool placed = Visible;
            ClientSize = size;
            if (placed) Location = new Point(right - Width, bottom - Height);
        }

        public void ShowFlyout()
        {
            ReadAccent();
            deleteMode = false;
            RefreshData();
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int m = (int)(12 * S);
            Location = new Point(wa.Right - Width - m, wa.Bottom - Height - m);
            Show();
            Activate();
            SetForegroundWindow(Handle);
            timer.Start();
        }

        public void HideFlyout()
        {
            if (!Visible) return;
            timer.Stop();
            dragging = false; sliding = false; pressApp = null; deleteMode = false;
            HiddenAt = DateTime.UtcNow;
            Hide();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!menuOpen) HideFlyout();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) HideFlyout();
            base.OnKeyDown(e);
        }

        void ReadAccent()
        {
            Color c = Color.FromArgb(0x4c, 0xc2, 0xff);
            try
            {
                // Windows 11 uses the lighter palette entry for accents on dark surfaces.
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent"))
                {
                    var b = k == null ? null : k.GetValue("AccentPalette") as byte[];
                    if (b != null && b.Length >= 8) c = Color.FromArgb(b[4], b[5], b[6]);
                    else
                        using (var d = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
                        {
                            object v = d == null ? null : d.GetValue("AccentColor");
                            if (v is int) { int i = (int)v; c = Color.FromArgb(i & 0xff, (i >> 8) & 0xff, (i >> 16) & 0xff); }
                        }
                }
            }
            catch { }
            accent = c;
            double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
            accentFg = lum > 0.5 ? Color.FromArgb(0x10, 0x11, 0x13) : Color.White;
        }

        // ---------- painting ----------

        static void Fill(Graphics g, RectangleF r, float rad, Color c)
        {
            using (var p = Glyph.RR(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
        }

        static void Stroke(Graphics g, RectangleF r, float rad, Color c, float w, bool dashed)
        {
            using (var p = Glyph.RR(r, rad)) using (var pen = new Pen(c, w))
            {
                if (dashed) pen.DashPattern = new float[] { 3, 3 };
                g.DrawPath(pen, p);
            }
        }

        static void Str(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment align)
        {
            using (var b = new SolidBrush(c))
            using (var sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.Alignment = align; sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(s, f, b, r, sf);
            }
        }

        void DrawTile(Graphics g, RectangleF r, AppInfo a, bool selected)
        {
            Fill(g, r, 8, Off);
            var bmp = IconOf(a);
            var ir = new RectangleF(r.X + 4, r.Y + 4, 28, 28);
            if (bmp != null)
            {
                using (var ia = new ImageAttributes())
                {
                    var cm = new ColorMatrix(); cm.Matrix33 = a.Muted ? 0.35f : 1f;
                    ia.SetColorMatrix(cm);
                    g.DrawImage(bmp, new[] { new PointF(ir.X, ir.Y), new PointF(ir.Right, ir.Y), new PointF(ir.X, ir.Bottom) },
                        new RectangleF(0, 0, bmp.Width, bmp.Height), GraphicsUnit.Pixel, ia);
                }
            }
            else Str(g, NameOf(a).Substring(0, 1).ToUpper(), fLabel, a.Muted ? Dim : Fg, r, StringAlignment.Center);
            if (selected) Stroke(g, RectangleF.Inflate(r, 2, 2), 10, Color.White, 2, false);
            if (Locked(a))
            {
                var br = new RectangleF(r.Right - 12, r.Bottom - 12, 16, 16);
                using (var b = new SolidBrush(Fg)) g.FillEllipse(b, br);
                Glyph.Draw(g, "lock", RectangleF.Inflate(br, -3, -3), Bg, 3f);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Bg);
            g.ScaleTransform(S, S);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var L = Compute();
            int dropCol = -1;
            if (dragging) for (int i = 0; i < L.Col.Length; i++) if (L.Col[i].Contains(dragPt)) dropCol = i;

            for (int i = 0; i < Slots.Count; i++)
            {
                bool on = Slots[i].Id == DefaultId;
                Fill(g, L.Col[i], 10, Panel);
                Color border = deleteMode ? RedLine : (i == dropCol ? Color.White : (on ? accent : Line));
                Stroke(g, L.Col[i], 10, border, 1, false);
                Fill(g, L.Btn[i], 8, on ? accent : Off);
                Color fg = on ? accentFg : Fg;
                var b = L.Btn[i];
                Glyph.Draw(g, Glyph.KindFor(Slots[i].Label), new RectangleF(b.X + 12, b.Y + 18, 24, 24), fg, 1.8f);
                Str(g, Slots[i].Label, fLabel, fg, new RectangleF(b.X + 44, b.Y + 10, b.Width - 50, 22), StringAlignment.Near);
                Str(g, Tr.S(deleteMode ? "removeq" : (on ? "active" : "switch")), fSmall, fg, new RectangleF(b.X + 45, b.Y + 31, b.Width - 51, 18), StringAlignment.Near);
            }

            var sel = Sel();
            foreach (var t in L.Tiles)
            {
                if (dragging && t.Value == pressApp) continue;
                DrawTile(g, t.Key, t.Value, sel == t.Value);
            }

            Stroke(g, L.Plus, 10, Dash, 1, true);
            Glyph.Draw(g, "plus", new RectangleF(L.Plus.X + 11, L.Plus.Y + L.Plus.Height / 2 - 9, 18, 18), Dim, 2f);
            if (deleteMode) Fill(g, L.Trash, 10, Red); else Stroke(g, L.Trash, 10, Dash, 1, true);
            Glyph.Draw(g, "trash", new RectangleF(L.Trash.X + 12, L.Trash.Y + L.Trash.Height / 2 - 8, 16, 16), deleteMode ? Color.White : Dim, 2f);

            // Dock: lock, mute, volume for the selected app.
            Fill(g, L.Dock, 10, Panel);
            bool has = sel != null;
            Color idle = has ? Fg : Dash;
            Str(g, has ? NameOf(sel) : Tr.S("clickapp"), fText, has ? Fg : Dim, L.Label, StringAlignment.Near);
            bool lk = has && Locked(sel), mu = has && sel.Muted;
            Fill(g, L.Lock, 8, lk ? accent : Off);
            Glyph.Draw(g, lk ? "lock" : "unlock", RectangleF.Inflate(L.Lock, -9, -9), lk ? accentFg : idle, 2f);
            Fill(g, L.Mute, 8, mu ? Amber : Off);
            Glyph.Draw(g, mu ? "mute" : "vol", RectangleF.Inflate(L.Mute, -9, -9), mu ? Color.FromArgb(0x24, 0x17, 0x03) : idle, 2f);
            float v = has ? Math.Max(0, Math.Min(1, sel.Volume)) : 0;
            var tr = new RectangleF(L.Slider.X + 7, L.Slider.Y + 10, L.Slider.Width - 14, 4);
            Fill(g, tr, 2, Off);
            if (has)
            {
                if (v > 0.02f) Fill(g, new RectangleF(tr.X, tr.Y, Math.Max(4, tr.Width * v), 4), 2, accent);
                float tx = tr.X + tr.Width * v;
                using (var b = new SolidBrush(accent)) g.FillEllipse(b, tx - 7, tr.Y - 5, 14, 14);
                Str(g, ((int)Math.Round(v * 100)).ToString(), fText, Fg, L.Value, StringAlignment.Far);
            }

            if (dragging && pressApp != null)
                DrawTile(g, new RectangleF(dragPt.X - 18, dragPt.Y - 18, 36, 36), pressApp, true);
        }

        // ---------- mouse ----------

        PointF P(MouseEventArgs e) { return new PointF(e.X / S, e.Y / S); }

        void SlideTo(Lay L, PointF p)
        {
            var a = Sel();
            if (a == null) return;
            float v = (p.X - (L.Slider.X + 7)) / (L.Slider.Width - 14);
            Audio.SetVolume(a, Math.Max(0, Math.Min(1, v)));
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            var p = P(e);
            var L = Compute();
            foreach (var t in L.Tiles)
                if (t.Key.Contains(p)) { pressApp = t.Value; pressPt = p; return; }
            if (Sel() != null && L.Slider.Contains(p)) { sliding = true; SlideTo(L, p); }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var p = P(e);
            if (sliding) { SlideTo(Compute(), p); return; }
            if (pressApp != null)
            {
                if (!dragging && (Math.Abs(p.X - pressPt.X) > 4 || Math.Abs(p.Y - pressPt.Y) > 4)) dragging = true;
                if (dragging) { dragPt = p; Invalidate(); }
                return;
            }
            var L = Compute();
            string t = null;
            foreach (var kv in L.Tiles) if (kv.Key.Contains(p)) t = NameOf(kv.Value);
            if (t == null)
                for (int i = 0; i < L.Btn.Length; i++)
                    if (L.Btn[i].Contains(p))
                        foreach (var d in devices) if (d.Id == Slots[i].Id) t = d.FullName;
            if (t == null && L.Plus.Contains(p)) t = Tr.S("add");
            if (t == null && L.Trash.Contains(p)) t = Tr.S("remove");
            if (t == null && L.Lock.Contains(p)) t = Tr.S("pin");
            if (t == null && L.Mute.Contains(p)) t = Tr.S("mute");
            if (t != tipText) { tipText = t; tip.SetToolTip(this, t ?? ""); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            var p = P(e);
            var L = Compute();
            if (sliding) { sliding = false; return; }
            if (pressApp != null)
            {
                var a = pressApp; bool wasDrag = dragging;
                pressApp = null; dragging = false;
                if (wasDrag)
                {
                    for (int i = 0; i < L.Col.Length; i++)
                        if (L.Col[i].Contains(p)) { DropOn(a, Slots[i]); return; }
                }
                else selKey = selKey == a.Key ? null : a.Key;
                Invalidate();
                return;
            }
            for (int i = 0; i < L.Btn.Length; i++)
                if (L.Btn[i].Contains(p))
                {
                    if (deleteMode) { Slots.RemoveAt(i); deleteMode = false; SaveConfig(); RefreshData(); }
                    else SwitchTo(Slots[i]);
                    return;
                }
            if (L.Plus.Contains(p)) { deleteMode = false; ShowAddMenu(e.Location); return; }
            if (L.Trash.Contains(p)) { deleteMode = !deleteMode && Slots.Count > 0; Invalidate(); return; }
            var sel = Sel();
            if (sel != null && L.Lock.Contains(p)) { ToggleLock(sel); return; }
            if (sel != null && L.Mute.Contains(p)) { Audio.SetMute(sel, !sel.Muted); Invalidate(); return; }
            if (deleteMode) { deleteMode = false; Invalidate(); }
        }

        void ShowAddMenu(Point at)
        {
            var m = new ContextMenuStrip();
            foreach (var d in devices)
            {
                if (HasSlot(d.Id)) continue;
                var dev = d;
                m.Items.Add(d.FullName).Click += delegate
                {
                    Slots.Add(new Slot { Id = dev.Id, Label = LabelFor(dev) });
                    SaveConfig();
                    RefreshData();
                };
            }
            if (m.Items.Count == 0) m.Items.Add(Tr.S("nomore")).Enabled = false;
            menuOpen = true;
            m.Closed += delegate
            {
                menuOpen = false;
                BeginInvoke((MethodInvoker)delegate { if (GetForegroundWindow() != Handle) HideFlyout(); });
            };
            m.Show(this, at);
        }
    }
}
