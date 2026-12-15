using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NanoProxy
{
    // ============================================================
    //  design tokens — Aurora (dark)
    // ============================================================
    static class Ui
    {
        // ---- surfaces ----
        public static readonly Color Canvas = Color.FromArgb(11, 13, 20);
        public static readonly Color Sidebar = Color.FromArgb(14, 17, 26);
        public static readonly Color Surface = Color.FromArgb(20, 24, 35);
        public static readonly Color Surface2 = Color.FromArgb(27, 32, 48);
        public static readonly Color Inset = Color.FromArgb(25, 29, 43);
        public static readonly Color Hover = Color.FromArgb(33, 39, 58);
        public static readonly Color Border = Color.FromArgb(38, 45, 66);
        public static readonly Color BorderSoft = Color.FromArgb(29, 34, 51);

        // ---- text ----
        public static readonly Color Text1 = Color.FromArgb(237, 240, 250);
        public static readonly Color Text2 = Color.FromArgb(160, 169, 192);
        public static readonly Color Text3 = Color.FromArgb(104, 113, 138);

        // ---- brand ----
        public static readonly Color Accent = Color.FromArgb(124, 107, 255);
        public static readonly Color AccentDark = Color.FromArgb(96, 82, 226);
        public static readonly Color AccentLight = Color.FromArgb(160, 148, 255);
        public static readonly Color AccentSoft = Color.FromArgb(38, 34, 78);
        public static readonly Color AccentLine = Color.FromArgb(76, 68, 146);

        // ---- semantic ----
        public static readonly Color Green = Color.FromArgb(52, 211, 145);
        public static readonly Color GreenDark = Color.FromArgb(30, 160, 110);
        public static readonly Color GreenSoft = Color.FromArgb(21, 52, 42);
        public static readonly Color Cyan = Color.FromArgb(80, 200, 245);
        public static readonly Color Amber = Color.FromArgb(255, 181, 84);
        public static readonly Color AmberSoft = Color.FromArgb(54, 41, 22);
        public static readonly Color Red = Color.FromArgb(255, 99, 112);
        public static readonly Color RedDark = Color.FromArgb(214, 70, 84);
        public static readonly Color RedSoft = Color.FromArgb(56, 26, 34);
        public static readonly Color RedLine = Color.FromArgb(104, 44, 54);

        // ---- type ----
        const string Family = "Microsoft YaHei UI";
        const string NumFamily = "Segoe UI";
        const string MonoFamily = "Consolas";
        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
        public static readonly Font Glyph = new Font("Segoe MDL2 Assets", 14F);

        public static Font F(float size, bool bold)
        {
            string key = "f" + size.ToString("0.0") + (bold ? "b" : "r");
            Font f;
            if (fonts.TryGetValue(key, out f)) return f;
            f = new Font(Family, size, bold ? FontStyle.Bold : FontStyle.Regular);
            fonts[key] = f;
            return f;
        }

        public static Font Num(float size, bool bold)
        {
            string key = "n" + size.ToString("0.0") + (bold ? "b" : "r");
            Font f;
            if (fonts.TryGetValue(key, out f)) return f;
            f = new Font(NumFamily, size, bold ? FontStyle.Bold : FontStyle.Regular);
            fonts[key] = f;
            return f;
        }

        public static Font Mono(float size)
        {
            string key = "m" + size.ToString("0.0");
            Font f;
            if (fonts.TryGetValue(key, out f)) return f;
            f = new Font(MonoFamily, size, FontStyle.Regular);
            fonts[key] = f;
            return f;
        }

        // ---- helpers ----
        public static Label Lbl(Control parent, string text, float size, bool bold, Color color,
                                int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = F(size, bold);
            l.ForeColor = color;
            l.Location = new Point(x, y);
            l.Size = new Size(w, h);
            l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.MiddleLeft;
            if (parent != null) parent.Controls.Add(l);
            return l;
        }

        public static Label LblRight(Control parent, string text, float size, bool bold, Color color,
                                     int x, int y, int w, int h)
        {
            Label l = Lbl(parent, text, size, bold, color, x, y, w, h);
            l.TextAlign = ContentAlignment.MiddleRight;
            return l;
        }

        public static AppButton Btn(Control parent, string text, BtnKind kind,
                                    int x, int y, int w, int h, EventHandler click)
        {
            AppButton b = new AppButton();
            b.Text = text;
            b.Kind = kind;
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            if (click != null) b.Activated += click;
            if (parent != null) parent.Controls.Add(b);
            return b;
        }

        public static GraphicsPath Round(Rectangle r, int rad)
        {
            GraphicsPath p = new GraphicsPath();
            int d = rad * 2;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d < 2) d = 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // 柔和投影（暗色下只留一点点深度）
        public static void Shadow(Graphics g, Rectangle r, int rad)
        {
            for (int i = 7; i >= 1; i--)
            {
                Rectangle rr = new Rectangle(r.X - i, r.Y - i + 4, r.Width + i * 2, r.Height + i * 2);
                using (GraphicsPath p = Round(rr, rad + i))
                using (SolidBrush b = new SolidBrush(Color.FromArgb(16, 0, 0, 0)))
                    g.FillPath(b, p);
            }
        }

        public static Color LatencyColor(int ms)
        {
            if (ms <= 0) return Text3;
            if (ms < 100) return Green;
            if (ms < 200) return Amber;
            return Red;
        }

        public static Color LatencySoft(int ms)
        {
            if (ms <= 0) return Inset;
            if (ms < 100) return GreenSoft;
            if (ms < 200) return AmberSoft;
            return RedSoft;
        }

        public static Color Tint(Color c, double amount)
        {
            int r = (int)(c.R + (255 - c.R) * amount);
            int g = (int)(c.G + (255 - c.G) * amount);
            int b = (int)(c.B + (255 - c.B) * amount);
            return Color.FromArgb(r, g, b);
        }

        public static string Rate(double bps)
        {
            if (bps < 1) return "0 B/s";
            if (bps < 1024) return ((int)bps) + " B/s";
            if (bps < 1048576) return (bps / 1024).ToString("0.0") + " KB/s";
            return (bps / 1048576).ToString("0.0") + " MB/s";
        }

        // ---------- flags ----------
        public static string FlagKey(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            if (text.IndexOf("香港") >= 0 || text.IndexOf("香江") >= 0) return "HK";
            if (text.IndexOf("日本") >= 0 || text.IndexOf("东京") >= 0) return "JP";
            if (text.IndexOf("新加坡") >= 0 || text.IndexOf("狮城") >= 0) return "SG";
            if (text.IndexOf("美国") >= 0 || text.IndexOf("西美") >= 0) return "US";
            if (text.IndexOf("英国") >= 0) return "GB";
            if (text.IndexOf("韩国") >= 0) return "KR";
            return null;
        }

        static void FillRect(Graphics g, Color c, float x, float y, float w, float h)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h);
        }

        static void FillOval(Graphics g, Color c, float x, float y, float w, float h)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x, y, w, h);
        }

        // Draws a small rounded flag for the region named in text; returns false when no flag matches.
        public static bool DrawFlag(Graphics g, string text, Rectangle r)
        {
            string key = FlagKey(text);
            if (key == null) return false;
            float x = r.X, y = r.Y, w = r.Width, h = r.Height;
            float cx = x + w / 2f, cy = y + h / 2f;
            GraphicsState saved = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int rad = Math.Max(2, (int)Math.Round(h / 5.0));
            using (GraphicsPath clip = Round(r, rad))
                g.SetClip(clip, CombineMode.Intersect);

            switch (key)
            {
                case "HK":
                    FillRect(g, Color.FromArgb(222, 41, 16), x, y, w, h);
                    for (int k = 0; k < 5; k++)
                    {
                        double a = (-90 + k * 72) * Math.PI / 180.0;
                        float px = cx + (float)Math.Cos(a) * h * 0.22f;
                        float py = cy + (float)Math.Sin(a) * h * 0.22f;
                        GraphicsState ps = g.Save();
                        g.TranslateTransform(px, py);
                        g.RotateTransform(-90 + k * 72);
                        FillOval(g, Color.White, -h * 0.20f, -h * 0.10f, h * 0.40f, h * 0.20f);
                        g.Restore(ps);
                    }
                    FillOval(g, Color.White, cx - h * 0.08f, cy - h * 0.08f, h * 0.16f, h * 0.16f);
                    break;
                case "JP":
                    FillRect(g, Color.White, x, y, w, h);
                    FillOval(g, Color.FromArgb(188, 0, 45), cx - h * 0.30f, cy - h * 0.30f, h * 0.60f, h * 0.60f);
                    break;
                case "SG":
                    FillRect(g, Color.White, x, y, w, h);
                    Color sgRed = Color.FromArgb(238, 37, 54);
                    FillRect(g, sgRed, x, y, w, h / 2f);
                    float mr = h * 0.20f;
                    float mx = x + w * 0.25f, my = y + h * 0.26f;
                    FillOval(g, Color.White, mx - mr, my - mr, mr * 2, mr * 2);
                    FillOval(g, sgRed, mx - mr + mr * 0.55f, my - mr + mr * 0.1f, mr * 1.6f, mr * 1.8f);
                    float sx0 = x + w * 0.46f, sy0 = y + h * 0.25f, sr = h * 0.16f;
                    double[] angs = new double[] { 270, 342, 54, 126, 198 };
                    for (int k = 0; k < 5; k++)
                    {
                        double a = angs[k] * Math.PI / 180.0;
                        FillOval(g, Color.White,
                            sx0 + (float)Math.Cos(a) * sr - h * 0.05f,
                            sy0 + (float)Math.Sin(a) * sr - h * 0.05f,
                            h * 0.10f, h * 0.10f);
                    }
                    break;
                case "US":
                    FillRect(g, Color.White, x, y, w, h);
                    float sh = h / 13f;
                    for (int i = 0; i < 13; i += 2)
                        FillRect(g, Color.FromArgb(178, 34, 52), x, y + i * sh, w, sh + 0.2f);
                    float cw = w * 0.42f, ch = sh * 7f;
                    FillRect(g, Color.FromArgb(60, 59, 110), x, y, cw, ch);
                    for (int ry = 0; ry < 4; ry++)
                        for (int rx = 0; rx < 5; rx++)
                        {
                            float sx = x + cw * (0.12f + rx * 0.19f);
                            float sy = y + ch * (0.14f + ry * 0.24f);
                            FillOval(g, Color.White, sx - 0.45f, sy - 0.45f, 0.9f, 0.9f);
                        }
                    break;
                case "GB":
                    FillRect(g, Color.FromArgb(1, 33, 105), x, y, w, h);
                    using (Pen pen = new Pen(Color.White, h * 0.18f))
                    {
                        g.DrawLine(pen, x, y, x + w, y + h);
                        g.DrawLine(pen, x + w, y, x, y + h);
                    }
                    using (Pen pen = new Pen(Color.FromArgb(200, 16, 46), h * 0.07f))
                    {
                        g.DrawLine(pen, x, y, x + w, y + h);
                        g.DrawLine(pen, x + w, y, x, y + h);
                    }
                    using (Pen pen = new Pen(Color.White, h * 0.30f))
                    {
                        g.DrawLine(pen, cx, y, cx, y + h);
                        g.DrawLine(pen, x, cy, x + w, cy);
                    }
                    using (Pen pen = new Pen(Color.FromArgb(200, 16, 46), h * 0.16f))
                    {
                        g.DrawLine(pen, cx, y, cx, y + h);
                        g.DrawLine(pen, x, cy, x + w, cy);
                    }
                    break;
                case "KR":
                    FillRect(g, Color.White, x, y, w, h);
                    float tr = h * 0.30f;
                    FillOval(g, Color.FromArgb(205, 46, 58), cx - tr, cy - tr, tr * 2, tr * 2);
                    {
                        GraphicsState hs = g.Save();
                        g.SetClip(new RectangleF(x, y + h / 2f, w, h / 2f), CombineMode.Intersect);
                        FillOval(g, Color.FromArgb(0, 71, 160), cx - tr, cy - tr, tr * 2, tr * 2);
                        g.Restore(hs);
                    }
                    float bw = w * 0.20f, bh = Math.Max(1f, h * 0.065f), bg = bh * 1.15f;
                    float[][] tri = new float[][]
                    {
                        new float[] { x + w * 0.21f, y + h * 0.27f, 45f },
                        new float[] { x + w * 0.79f, y + h * 0.27f, -45f },
                        new float[] { x + w * 0.21f, y + h * 0.73f, -45f },
                        new float[] { x + w * 0.79f, y + h * 0.73f, 45f }
                    };
                    using (Pen pen = new Pen(Color.FromArgb(30, 30, 34), bh))
                    {
                        foreach (float[] q in tri)
                        {
                            GraphicsState ts = g.Save();
                            g.TranslateTransform(q[0], q[1]);
                            g.RotateTransform(q[2]);
                            g.DrawLine(pen, -bw / 2f, -(bh + bg), bw / 2f, -(bh + bg));
                            g.DrawLine(pen, -bw / 2f, 0, bw / 2f, 0);
                            g.DrawLine(pen, -bw / 2f, bh + bg, bw / 2f, bh + bg);
                            g.Restore(ts);
                        }
                    }
                    break;
            }

            g.Restore(saved);
            using (GraphicsPath p = Round(r, rad))
            using (Pen pen = new Pen(Color.FromArgb(38, 18, 22, 40), 1F))
                g.DrawPath(pen, p);
            return true;
        }

        public static void Prepare(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }
    }

    enum BtnKind { Primary, Secondary, Ghost, Danger }

    // ============================================================
    //  window chrome
    // ============================================================
    // 窗口边缘缩放把手：自己接管鼠标拖动来改窗体 Bounds（子窗的 HT 命中码系统不会去缩放顶层窗体）
    class ResizeGrip : Control
    {
        readonly bool left, right, top, bottom;
        bool dragging;
        Point startMouse;
        Rectangle startBounds;

        public ResizeGrip(bool left, bool right, bool top, bool bottom)
        {
            this.left = left; this.right = right; this.top = top; this.bottom = bottom;
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            if ((left && top) || (right && bottom)) Cursor = Cursors.SizeNWSE;
            else if ((right && top) || (left && bottom)) Cursor = Cursors.SizeNESW;
            else if (left || right) Cursor = Cursors.SizeWE;
            else Cursor = Cursors.SizeNS;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Form f = FindForm();
                if (f != null)
                {
                    dragging = true;
                    startMouse = Cursor.Position;
                    startBounds = f.Bounds;
                    Capture = true;
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging)
            {
                Form f = FindForm();
                if (f != null)
                {
                    Point p = Cursor.Position;
                    int dx = p.X - startMouse.X, dy = p.Y - startMouse.Y;
                    int minW = Math.Max(200, f.MinimumSize.Width), minH = Math.Max(200, f.MinimumSize.Height);
                    int x = startBounds.X, y = startBounds.Y, w = startBounds.Width, h = startBounds.Height;
                    if (left)
                    {
                        int nx = startBounds.X + dx;
                        if (startBounds.Right - nx < minW) nx = startBounds.Right - minW;
                        x = nx; w = startBounds.Right - x;
                    }
                    else if (right)
                    {
                        w = startBounds.Width + dx;
                        if (w < minW) w = minW;
                    }
                    if (top)
                    {
                        int ny = startBounds.Y + dy;
                        if (startBounds.Bottom - ny < minH) ny = startBounds.Bottom - minH;
                        y = ny; h = startBounds.Bottom - y;
                    }
                    else if (bottom)
                    {
                        h = startBounds.Height + dy;
                        if (h < minH) h = minH;
                    }
                    if (x != f.Left || y != f.Top || w != f.Width || h != f.Height)
                        f.SetBounds(x, y, w, h);
                }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (dragging)
            {
                dragging = false;
                Capture = false;
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture) dragging = false;
            base.OnMouseCaptureChanged(e);
        }
    }

    class DragPanel : Panel
    {
        public DragPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && FindForm() != null)
            {
                Native.ReleaseCapture();
                Native.SendMessage(FindForm().Handle, 0x00A1, (IntPtr)0x0002, IntPtr.Zero);
            }
            base.OnMouseDown(e);
        }
    }

    class SidebarHeader : DragPanel
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            Rectangle mark = new Rectangle(22, 26, 36, 36);
            using (GraphicsPath p = Ui.Round(mark, 11))
            using (LinearGradientBrush b = new LinearGradientBrush(mark, Color.FromArgb(146, 134, 255), Color.FromArgb(86, 72, 224), 55F))
                g.FillPath(b, p);
            TextRenderer.DrawText(g, "N", Ui.F(15F, true), mark, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "NanoProxy", Ui.F(12F, true), new Rectangle(66, 24, 148, 26), Ui.Text1,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "本地代理 · v6.5", Ui.F(8F, false), new Rectangle(68, 48, 150, 20), Ui.Text3,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
    }

    // 自绘控件的可靠点击：按下与抬起都在自身矩形内才触发 Activated
    class Clickable : Control
    {
        bool downOnSelf;
        public event EventHandler Activated;

        protected virtual void OnActivated(EventArgs e)
        {
            if (Activated != null) Activated(this, e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            downOnSelf = e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            bool fire = downOnSelf && ClientRectangle.Contains(e.Location);
            downOnSelf = false;
            if (fire) OnActivated(EventArgs.Empty);
        }
    }

    class IconButton : Clickable
    {
        public string Kind = "close";
        bool hover;

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Size = new Size(32, 32);
            BackColor = Ui.Canvas;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            bool isClose = Kind == "close";
            if (hover)
            {
                Color hc = isClose ? Ui.Red : Ui.Hover;
                using (SolidBrush b = new SolidBrush(hc)) g.FillEllipse(b, 0, 0, Width - 1, Height - 1);
            }
            Color c = hover ? (isClose ? Color.White : Ui.Text1) : Ui.Text2;
            using (Pen pen = new Pen(c, 1.4F))
            {
                int cx = Width / 2, cy = Height / 2;
                if (!isClose) g.DrawLine(pen, cx - 6, cy, cx + 6, cy);
                else
                {
                    g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5);
                    g.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5);
                }
            }
        }
    }

    // ============================================================
    //  containers
    // ============================================================
    class PagePanel : Panel
    {
        public List<Rectangle> Shadows = new List<Rectangle>();
        public int ShadowRadius = 18;

        public PagePanel() { DoubleBuffered = true; BackColor = Ui.Canvas; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Shadows.Count == 0) return;
            Ui.Prepare(e.Graphics);
            foreach (Rectangle r in Shadows) Ui.Shadow(e.Graphics, r, ShadowRadius);
        }
    }

    class CardPanel : Panel
    {
        public int Radius = 18;
        public Color Fill = Ui.Surface;
        public Color Line = Ui.Border;

        public CardPanel() { DoubleBuffered = true; BackColor = Ui.Surface; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.Round(r, Radius))
            {
                using (SolidBrush b = new SolidBrush(Fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(Line)) g.DrawPath(pen, p);
            }
        }

        public static GraphicsPath Round(Rectangle r, int rad) { return Ui.Round(r, rad); }
    }

    // 节点列表：开启双缓冲（LVS_EX_DOUBLEBUFFER + WinForms DoubleBuffered），消除鼠标滑过行时的频闪
    class BufferedListView : ListView
    {
        const int LVM_SETEXTENDEDLISTVIEWSTYLE = 0x1037;
        const int LVS_EX_DOUBLEBUFFER = 0x00010000;

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        public BufferedListView()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            DoubleBuffered = true;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            SendMessage(Handle, LVM_SETEXTENDEDLISTVIEWSTYLE, (IntPtr)LVS_EX_DOUBLEBUFFER, (IntPtr)LVS_EX_DOUBLEBUFFER);
        }
    }

    // 首页 hero：深靛渐变 + 柔光 + 全部内容自绘
    class HeroPanel : Panel
    {
        public bool Connected;
        public string ChipText = "检测中";
        public Color ChipFore = Ui.Amber;
        public Color ChipTint = Ui.AmberSoft;
        public string ConnTitle = "连接状态";
        public string ConnSub = "";
        public double SpeedDown, SpeedUp;
        public int ConnCount;
        public int ModeIndex;
        public int PendingMode;
        public string[] Modes = new string[] { "规则", "全局", "TUN" };

        public event EventHandler PowerClick;
        public event EventHandler ModeClick;

        bool pHover, pDown;
        int segHover = -1;

        public static readonly Rectangle PowerRect = new Rectangle(34, 44, 108, 108);
        public Rectangle SegRect { get { return new Rectangle(Width - 206, 70, 180, 38); } }

        public HeroPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Canvas;
        }

        // ---- 动图背景（exe 内嵌资源 hero.gif，40 帧 / 120ms，约 4.8 秒无缝循环）----
        static Image heroGif;
        static MemoryStream heroGifStream;
        static bool heroGifInit;
        static Timer heroTimer;
        static int heroFrame;
        static int heroFrameCount;
        static readonly List<HeroPanel> heroInstances = new List<HeroPanel>();
        static readonly object heroLock = new object();

        static void InitHeroGif()
        {
            if (heroGifInit) return;
            heroGifInit = true;
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream s = asm.GetManifestResourceStream("hero.gif");
                if (s == null) return;
                heroGifStream = new MemoryStream();
                s.CopyTo(heroGifStream);
                s.Dispose();
                heroGifStream.Position = 0;
                heroGif = Image.FromStream(heroGifStream);
                heroFrameCount = heroGif.GetFrameCount(FrameDimension.Time);
                if (heroFrameCount > 1)
                {
                    heroTimer = new Timer();
                    heroTimer.Interval = 120;
                    heroTimer.Tick += OnHeroTick;
                    heroTimer.Start();
                }
            }
            catch { heroGif = null; }
        }

        static void OnHeroTick(object sender, EventArgs e)
        {
            if (heroGif == null) return;
            heroFrame++;
            if (heroFrame >= heroFrameCount) heroFrame = 0;
            try { heroGif.SelectActiveFrame(FrameDimension.Time, heroFrame); }
            catch { }
            lock (heroLock)
            {
                for (int i = 0; i < heroInstances.Count; i++) heroInstances[i].Invalidate();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            InitHeroGif();
            lock (heroLock) { if (!heroInstances.Contains(this)) heroInstances.Add(this); }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            lock (heroLock) heroInstances.Remove(this);
            base.OnHandleDestroyed(e);
        }

        public void SetStatus(string chip, Color fore, Color tint)
        {
            ChipText = chip; ChipFore = fore; ChipTint = tint; Invalidate();
        }

        public void SetConn(bool connected, string title, string sub)
        {
            Connected = connected; ConnTitle = title; ConnSub = sub; Invalidate();
        }

        public void SetSpeeds(double down, double up, int conns)
        {
            SpeedDown = down; SpeedUp = up; ConnCount = conns; Invalidate();
        }

        public void SetMode(int idx)
        {
            if (ModeIndex != idx) { ModeIndex = idx; Invalidate(); }
        }

        int SegHit(Point p)
        {
            if (!SegRect.Contains(p)) return -1;
            int i = (p.X - SegRect.X) / 60;
            if (i < 0) i = 0;
            if (i > 2) i = 2;
            return i;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool h = PowerRect.Contains(e.Location);
            int sh = SegHit(e.Location);
            if (h != pHover || sh != segHover)
            {
                pHover = h; segHover = sh;
                Cursor = (h || sh >= 0) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            pHover = false; pDown = false; segHover = -1; Cursor = Cursors.Default; Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && PowerRect.Contains(e.Location)) { pDown = true; Invalidate(); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool hitPower = pDown && PowerRect.Contains(e.Location);
            int mode = SegHit(e.Location);
            bool wasDown = pDown;
            pDown = false;
            if (hitPower) { Invalidate(); if (PowerClick != null) PowerClick(this, EventArgs.Empty); base.OnMouseUp(e); return; }
            if (mode >= 0 && mode != ModeIndex)
            {
                PendingMode = mode;
                if (ModeClick != null) ModeClick(this, EventArgs.Empty);
            }
            else if (wasDown) Invalidate();
            base.OnMouseUp(e);
        }

        static void Glow(Graphics g, float cx, float cy, float radius, Color c)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(cx - radius, cy - radius, radius * 2, radius * 2);
                using (PathGradientBrush b = new PathGradientBrush(p))
                {
                    b.CenterPoint = new PointF(cx, cy);
                    b.CenterColor = c;
                    b.SurroundColors = new Color[] { Color.FromArgb(0, c) };
                    g.FillPath(b, p);
                }
            }
        }

        void DrawPower(Graphics g)
        {
            int cx = PowerRect.X + PowerRect.Width / 2;
            int cy = PowerRect.Y + PowerRect.Height / 2;
            int rad = PowerRect.Width / 2 - 4;
            Rectangle disc = new Rectangle(cx - rad, cy - rad, rad * 2, rad * 2);
            Color glow = Connected ? Ui.Green : Ui.AccentLight;
            for (int i = 5; i >= 1; i--)
            {
                Rectangle gr = new Rectangle(disc.X - i * 3, disc.Y - i * 3 + 1, disc.Width + i * 6, disc.Height + i * 6);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(Connected ? 14 : 10, glow))) g.FillEllipse(b, gr);
            }
            using (Pen ring = new Pen(Color.FromArgb(46, glow), 1.2F))
                g.DrawEllipse(ring, disc.X - 4, disc.Y - 4, disc.Width + 8, disc.Height + 8);

            Color c1 = Connected ? Color.FromArgb(62, 230, 165) : Color.FromArgb(150, 138, 255);
            Color c2 = Connected ? Color.FromArgb(20, 146, 102) : Color.FromArgb(88, 74, 222);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(disc);
                using (LinearGradientBrush b = new LinearGradientBrush(disc, c1, c2, 68F)) g.FillPath(b, p);
            }
            if (pHover)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(pDown ? 10 : 28, 255, 255, 255))) g.FillEllipse(b, disc);
            }
            else if (pDown)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(18, 0, 0, 0))) g.FillEllipse(b, disc);
            }

            using (Pen pen = new Pen(Color.White, 3.2F))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                int r2 = 16;
                g.DrawArc(pen, cx - r2, cy - r2 + 1, r2 * 2, r2 * 2, -62, 304);
                g.DrawLine(pen, cx, cy - r2 - 3, cx, cy - 2);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);

            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.Round(r, 18))
            {
                if (heroGif != null)
                {
                    GraphicsState st = g.Save();
                    g.SetClip(p, CombineMode.Intersect);
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(heroGif, new Rectangle(0, 0, Width, Height));
                    // 左侧轻压暗，保证电源按钮和文字对比度
                    using (LinearGradientBrush ov = new LinearGradientBrush(new Rectangle(0, 0, Width + 1, Height + 1),
                               Color.FromArgb(64, 10, 12, 26), Color.FromArgb(0, 10, 12, 26), 22F))
                        g.FillRectangle(ov, new Rectangle(0, 0, Width, Height));
                    g.Restore(st);
                }
                else
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, Width, Height),
                               Color.FromArgb(34, 38, 86), Color.FromArgb(15, 18, 36), 18F))
                        g.FillPath(b, p);
                    GraphicsState st = g.Save();
                    g.SetClip(p, CombineMode.Intersect);
                    Glow(g, Width - 30, 0, 230, Color.FromArgb(85, 124, 106, 255));
                    Glow(g, Width - 200, Height + 30, 210, Color.FromArgb(60, 70, 190, 255));
                    Glow(g, 70, Height + 20, 150, Color.FromArgb(45, 60, 220, 165));
                    g.Restore(st);
                }
                using (Pen pen = new Pen(Color.FromArgb(44, 200, 190, 255))) g.DrawPath(pen, p);
            }

            DrawPower(g);

            // status chip
            Font chipFont = Ui.F(9.5F, true);
            Size csz = TextRenderer.MeasureText(ChipText, chipFont);
            Rectangle chip = new Rectangle(160, 42, csz.Width + 38, 26);
            using (GraphicsPath cp = Ui.Round(chip, 13))
            using (SolidBrush cb = new SolidBrush(ChipTint)) g.FillPath(cb, cp);
            using (SolidBrush db = new SolidBrush(ChipFore)) g.FillEllipse(db, chip.X + 12, chip.Y + 10, 7, 7);
            TextRenderer.DrawText(g, ChipText, chipFont, new Rectangle(chip.X + 26, chip.Y, chip.Width - 30, chip.Height),
                ChipFore, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, ConnTitle, Ui.F(15F, true), new Rectangle(160, 74, 320, 30), Ui.Text1,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, ConnSub, Ui.F(9F, false), new Rectangle(160, 104, 340, 20), Ui.Text2,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "↓ " + Ui.Rate(SpeedDown), Ui.F(9.5F, true), new Rectangle(160, 144, 140, 22), Ui.Cyan,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "↑ " + Ui.Rate(SpeedUp), Ui.F(9.5F, true), new Rectangle(300, 144, 140, 22), Ui.Green,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, ConnCount + " 个连接", Ui.F(9F, false), new Rectangle(440, 144, 160, 22), Ui.Text2,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);

            // mode label + segment
            TextRenderer.DrawText(g, "模式", Ui.F(8.5F, false), new Rectangle(SegRect.X, SegRect.Y - 22, 120, 18), Ui.Text3,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            using (GraphicsPath sp = Ui.Round(SegRect, 10))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(200, 12, 15, 28))) g.FillPath(sb, sp);
            using (GraphicsPath sp2 = Ui.Round(SegRect, 10))
            using (Pen spen = new Pen(Color.FromArgb(52, 60, 104))) g.DrawPath(spen, sp2);
            int cw = SegRect.Width / 3;
            for (int i = 0; i < 3; i++)
            {
                Rectangle cell = new Rectangle(SegRect.X + i * cw + 3, SegRect.Y + 3, cw - 6, SegRect.Height - 7);
                if (i == ModeIndex)
                {
                    using (GraphicsPath cp2 = Ui.Round(cell, 8))
                    using (LinearGradientBrush lb = new LinearGradientBrush(cell, Color.FromArgb(150, 138, 255), Color.FromArgb(100, 86, 232), 20F))
                        g.FillPath(lb, cp2);
                }
                else if (i == segHover)
                {
                    using (GraphicsPath hp = Ui.Round(cell, 8))
                    using (SolidBrush hb = new SolidBrush(Color.FromArgb(46, 255, 255, 255))) g.FillPath(hb, hp);
                }
                TextRenderer.DrawText(g, Modes[i], i == ModeIndex ? Ui.F(10F, true) : Ui.F(10F, false), cell,
                    i == ModeIndex ? Color.White : (i == segHover ? Ui.Text1 : Ui.Text2),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    // ============================================================
    //  buttons & inputs
    // ============================================================
    class AppButton : Clickable
    {
        public BtnKind Kind = BtnKind.Secondary;
        public string Glyph;
        bool hover, down;

        public AppButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Ui.F(10F, false);
            Size = new Size(120, 38);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            if (Parent != null)
                using (SolidBrush pb = new SolidBrush(Parent.BackColor)) g.FillRectangle(pb, ClientRectangle);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill, line, fore;
            switch (Kind)
            {
                case BtnKind.Primary:
                    fill = down ? Ui.AccentDark : Ui.Accent;
                    line = Color.Transparent;
                    fore = Color.White;
                    break;
                case BtnKind.Danger:
                    fill = hover ? Ui.RedSoft : Ui.Surface2;
                    line = hover ? Ui.RedLine : Ui.Border;
                    fore = Ui.Red;
                    break;
                case BtnKind.Ghost:
                    fill = hover ? Ui.Hover : Color.Transparent;
                    line = Color.Transparent;
                    fore = hover ? Ui.Text1 : Ui.Text2;
                    break;
                default:
                    fill = down ? Ui.Inset : (hover ? Ui.Hover : Ui.Surface2);
                    line = Ui.Border;
                    fore = Ui.Text1;
                    break;
            }
            using (GraphicsPath p = Ui.Round(r, 10))
            {
                if (Kind == BtnKind.Primary)
                {
                    using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(150, 138, 255), Color.FromArgb(100, 86, 232), 20F))
                        g.FillPath(b, p);
                }
                else if (fill.A > 0)
                {
                    using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                }
                if (line.A > 0) using (Pen pen = new Pen(line)) g.DrawPath(pen, p);
            }
            Size ts = TextRenderer.MeasureText(Text, Font);
            int gw = 0;
            if (!string.IsNullOrEmpty(Glyph)) gw = TextRenderer.MeasureText(Glyph, Ui.Glyph).Width + 8;
            int total = ts.Width + gw;
            int x = (Width - total) / 2;
            if (gw > 0)
            {
                TextRenderer.DrawText(g, Glyph, Ui.Glyph, new Rectangle(x, 0, gw - 8, Height), fore,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
                x += gw;
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, ts.Width + 2, Height), fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
    }

    class Chip : Control
    {
        public Color Tint = Ui.GreenSoft;
        public Color Fore = Ui.Green;
        public bool Dot = true;
        bool hover;

        public Chip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = Ui.F(9.5F, true);
            Size = new Size(110, 28);
            BackColor = Ui.Surface;
        }

        public void Fit()
        {
            Size ts = TextRenderer.MeasureText(Text, Font);
            Width = ts.Width + (Dot ? 36 : 24);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.Round(r, Height / 2))
            using (SolidBrush b = new SolidBrush(Tint)) g.FillPath(b, p);
            int x = 12;
            if (Dot)
            {
                using (SolidBrush b = new SolidBrush(Fore)) g.FillEllipse(b, 12, Height / 2 - 3, 7, 7);
                x = 26;
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(x, 0, Width - x - 10, Height), Fore,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
        }
    }

    class SegmentControl : Control
    {
        public string[] Items = new string[] { "规则", "全局", "TUN" };
        public event EventHandler SelectedChanged;
        int sel;
        int hover = -1;

        public SegmentControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Ui.F(10F, false);
            Size = new Size(192, 36);
        }

        public int SelectedIndex
        {
            get { return sel; }
            set { if (sel != value) { sel = value; Invalidate(); } }
        }

        int CellAt(int x)
        {
            int w = Width / Items.Length;
            int i = x / w;
            if (i < 0) i = 0;
            if (i >= Items.Length) i = Items.Length - 1;
            return i;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = CellAt(e.X);
            if (h != hover) { hover = h; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int idx = CellAt(e.X);
            if (idx != sel)
            {
                sel = idx;
                Invalidate();
                if (SelectedChanged != null) SelectedChanged(this, EventArgs.Empty);
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.Round(r, 10))
            using (SolidBrush b = new SolidBrush(Ui.Inset)) g.FillPath(b, p);
            using (GraphicsPath p0 = Ui.Round(r, 10))
            using (Pen pen = new Pen(Ui.BorderSoft)) g.DrawPath(pen, p0);

            int w = Width / Items.Length;
            for (int i = 0; i < Items.Length; i++)
            {
                Rectangle cell = new Rectangle(i * w + 3, 3, w - 6, Height - 7);
                if (i == sel)
                {
                    using (GraphicsPath pr = Ui.Round(cell, 8))
                    using (LinearGradientBrush lb = new LinearGradientBrush(cell, Color.FromArgb(150, 138, 255), Color.FromArgb(100, 86, 232), 20F))
                        g.FillPath(lb, pr);
                }
                else if (i == hover)
                {
                    using (GraphicsPath p3 = Ui.Round(cell, 8))
                    using (SolidBrush b3 = new SolidBrush(Ui.Hover)) g.FillPath(b3, p3);
                }
                TextRenderer.DrawText(g, Items[i], i == sel ? Ui.F(10F, true) : Font, cell,
                    i == sel ? Color.White : (i == hover ? Ui.Text1 : Ui.Text2),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
    }

    class PowerButton : Control
    {
        public bool Connected;
        bool hover, down;

        public PowerButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(96, 96);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            int cx = Width / 2, cy = Height / 2;
            int rad = Math.Min(Width, Height) / 2 - 4;
            Rectangle disc = new Rectangle(cx - rad, cy - rad, rad * 2, rad * 2);

            Color glow = Connected ? Ui.Green : Ui.AccentLight;
            for (int i = 5; i >= 1; i--)
            {
                Rectangle gr = new Rectangle(disc.X - i * 3, disc.Y - i * 3 + 1, disc.Width + i * 6, disc.Height + i * 6);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(Connected ? 14 : 10, glow))) g.FillEllipse(b, gr);
            }
            using (Pen ring = new Pen(Color.FromArgb(46, glow), 1.2F))
                g.DrawEllipse(ring, disc.X - 4, disc.Y - 4, disc.Width + 8, disc.Height + 8);

            Color c1 = Connected ? Color.FromArgb(62, 230, 165) : Color.FromArgb(150, 138, 255);
            Color c2 = Connected ? Color.FromArgb(20, 146, 102) : Color.FromArgb(88, 74, 222);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(disc);
                using (LinearGradientBrush b = new LinearGradientBrush(disc, c1, c2, 68F)) g.FillPath(b, p);
            }
            if (hover)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(down ? 10 : 28, 255, 255, 255)))
                    g.FillEllipse(b, disc);
            }
            else if (down)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(18, 0, 0, 0))) g.FillEllipse(b, disc);
            }

            using (Pen pen = new Pen(Color.White, 3.2F))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                int r2 = 16;
                g.DrawArc(pen, cx - r2, cy - r2 + 1, r2 * 2, r2 * 2, -62, 304);
                g.DrawLine(pen, cx, cy - r2 - 3, cx, cy - 2);
            }
        }
    }

    class Meter : Control
    {
        public double Ratio;
        public bool Warn = true;

        public Meter()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(200, 8);
            BackColor = Ui.Surface;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            if (Parent != null && BackColor.A > 0)
                using (SolidBrush pb = new SolidBrush(BackColor)) g.FillRectangle(pb, ClientRectangle);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            int rad = Height / 2;
            using (GraphicsPath p = Ui.Round(r, rad))
            using (SolidBrush b = new SolidBrush(Ui.Inset)) g.FillPath(b, p);
            if (Ratio > 0.004)
            {
                int w = (int)(Width * Math.Min(1.0, Ratio));
                if (w < Height) w = Height;
                Rectangle fr = new Rectangle(0, 0, w, Height - 1);
                Color c1 = (Warn && Ratio > 0.92) ? Ui.Red : Ui.AccentLight;
                Color c2 = (Warn && Ratio > 0.92) ? Ui.RedDark : Ui.Accent;
                using (GraphicsPath p2 = Ui.Round(fr, rad))
                using (LinearGradientBrush b2 = new LinearGradientBrush(fr, c1, c2, 0F))
                    g.FillPath(b2, p2);
            }
        }
    }

    // 实时速度走势图
    class Spark : Control
    {
        const int N = 60;
        double[] down = new double[N];
        double[] up = new double[N];

        public Spark()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Surface;
        }

        public void Push(double d, double u)
        {
            Array.Copy(down, 1, down, 0, N - 1);
            Array.Copy(up, 1, up, 0, N - 1);
            down[N - 1] = d;
            up[N - 1] = u;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            using (SolidBrush bg = new SolidBrush(Ui.Surface)) g.FillRectangle(bg, ClientRectangle);
            int W = Width, H = Height;
            if (W < 8 || H < 8) return;

            using (Pen gp = new Pen(Ui.BorderSoft))
            {
                g.DrawLine(gp, 0, H - 1, W, H - 1);
                g.DrawLine(gp, 0, H / 2, W, H / 2);
            }
            double max = 1;
            for (int i = 0; i < N; i++)
            {
                if (down[i] > max) max = down[i];
                if (up[i] > max) max = up[i];
            }
            max *= 1.15;

            PointF[] pd = new PointF[N + 2];
            PointF[] pu = new PointF[N];
            PointF[] pl = new PointF[N];
            pd[0] = new PointF(0, H - 1);
            for (int i = 0; i < N; i++)
            {
                float x = (float)i * (W - 1) / (N - 1);
                pl[i] = new PointF(x, (float)(H - 2 - down[i] / max * (H - 6)));
                pu[i] = new PointF(x, (float)(H - 2 - up[i] / max * (H - 6)));
                pd[i + 1] = pl[i];
            }
            pd[N + 1] = new PointF(W - 1, H - 1);

            using (GraphicsPath area = new GraphicsPath())
            {
                area.AddLines(pd);
                area.CloseFigure();
                using (LinearGradientBrush b = new LinearGradientBrush(new Rectangle(0, 0, W, H),
                           Color.FromArgb(95, Ui.Cyan), Color.FromArgb(0, Ui.Cyan), 90F))
                    g.FillPath(b, area);
            }
            using (Pen pen = new Pen(Ui.Cyan, 1.6F)) g.DrawLines(pen, pl);
            using (Pen pen = new Pen(Ui.Green, 1.3F)) g.DrawLines(pen, pu);
        }
    }

    class ToggleSwitch : Clickable
    {
        public event EventHandler CheckedChanged;
        bool checkedOn;
        bool hover;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Size = new Size(44, 24);
            BackColor = Ui.Surface;
        }

        public bool Checked
        {
            get { return checkedOn; }
            set { if (checkedOn != value) { checkedOn = value; Invalidate(); } }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnActivated(EventArgs e)
        {
            checkedOn = !checkedOn;
            Invalidate();
            if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            base.OnActivated(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color track = checkedOn ? Ui.Accent : (hover ? Color.FromArgb(62, 73, 102) : Color.FromArgb(50, 59, 84));
            using (GraphicsPath p = Ui.Round(r, Height / 2))
            using (SolidBrush b = new SolidBrush(track)) g.FillPath(b, p);
            int k = Height - 6;
            int kx = checkedOn ? Width - k - 3 : 3;
            using (SolidBrush sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                g.FillEllipse(sh, kx, 4, k, k);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, kx, 3, k, k);
        }
    }

    class NavItem : Clickable
    {
        public string Glyph;
        public bool Active;
        bool hover;

        public NavItem()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Size = new Size(188, 42);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            using (SolidBrush pb = new SolidBrush(Parent != null ? Parent.BackColor : Ui.Sidebar))
                g.FillRectangle(pb, ClientRectangle);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            if (Active || hover)
            {
                using (GraphicsPath p = Ui.Round(r, 11))
                using (SolidBrush b = new SolidBrush(Active ? Ui.AccentSoft : Ui.Hover)) g.FillPath(b, p);
            }
            if (Active)
            {
                using (SolidBrush b = new SolidBrush(Ui.Accent))
                    g.FillRectangle(b, 0, Height / 2 - 9, 3, 18);
            }
            Color c = Active ? Ui.AccentLight : (hover ? Ui.Text1 : Ui.Text2);
            TextRenderer.DrawText(g, Glyph, Ui.Glyph, new Rectangle(16, 0, 30, Height), c,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Text, Ui.F(10.5F, Active), new Rectangle(46, 0, Width - 58, Height), c,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    class Dot : Control
    {
        public Color Color = Ui.Green;
        public bool Pulse;

        public Dot()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(8, 8);
            BackColor = Ui.Surface;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            if (Pulse)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(40, Color))) g.FillEllipse(b, -3, -3, 14, 14);
            }
            using (SolidBrush b = new SolidBrush(Color)) g.FillEllipse(b, 0, 0, 7, 7);
        }
    }

    class FlagBox : Control
    {
        string flagText = "";
        public string FlagText
        {
            get { return flagText; }
            set { flagText = value ?? ""; Invalidate(); }
        }

        public FlagBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Surface;
            TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Ui.Prepare(e.Graphics);
            Ui.DrawFlag(e.Graphics, flagText, new Rectangle(0, 0, Width, Height));
        }
    }

    // 可点击的胶囊标签（地区快速选线 / 节点筛选）
    class TagChip : Clickable
    {
        public bool Active;
        bool hover;

        public TagChip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Font = Ui.F(9F, false);
            Size = new Size(84, 32);
            BackColor = Ui.Surface;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            using (SolidBrush b = new SolidBrush(Ui.Surface)) g.FillRectangle(b, ClientRectangle);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill, line, fore;
            if (Active) { fill = Ui.AccentSoft; line = Ui.AccentLine; fore = Ui.AccentLight; }
            else if (hover) { fill = Ui.Hover; line = Ui.Border; fore = Ui.Text1; }
            else { fill = Ui.Inset; line = Ui.BorderSoft; fore = Ui.Text2; }
            using (GraphicsPath p = Ui.Round(r, Height / 2))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                using (Pen pen = new Pen(line)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, Text, Active ? Ui.F(9F, true) : Font, r, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    // 自绘细滚动条，替代系统白色滚动条
    class SlimScroll : Control
    {
        public event EventHandler ValueChanged;
        int total, visible = 1, val;
        bool dragging, hover;
        int grab;

        public SlimScroll()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Surface;
            Visible = false;
        }

        public int Value { get { return val; } }
        public int MaxValue { get { return Math.Max(0, total - visible); } }

        public void Configure(int totalRows, int visibleRows, int value)
        {
            total = Math.Max(0, totalRows);
            visible = Math.Max(1, visibleRows);
            if (value < 0) value = 0;
            if (value > MaxValue) value = MaxValue;
            val = value;
            bool shouldShow = total > visible;
            if (Visible != shouldShow) Visible = shouldShow;
            Invalidate();
        }

        int ThumbHeight()
        {
            if (total <= 0) return Height;
            int h = (int)Math.Round((double)Height * visible / total);
            if (h < 30) h = 30;
            if (h > Height) h = Height;
            return h;
        }

        Rectangle ThumbRect()
        {
            int th = ThumbHeight();
            int span = Height - th;
            int y = MaxValue > 0 ? (int)Math.Round((double)span * val / MaxValue) : 0;
            return new Rectangle(2, y, Width - 4, th);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; if (!dragging) Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && MaxValue > 0)
            {
                Rectangle tr = ThumbRect();
                dragging = true;
                if (tr.Contains(e.Location)) grab = e.Y - tr.Y;
                else
                {
                    grab = tr.Height / 2;
                    DragTo(e.Y);
                }
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) DragTo(e.Y);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragging = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (MaxValue > 0)
            {
                int nv = val - (e.Delta / 120) * 3;
                if (nv < 0) nv = 0;
                if (nv > MaxValue) nv = MaxValue;
                if (nv != val) { val = nv; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
            }
            base.OnMouseWheel(e);
        }

        void DragTo(int mouseY)
        {
            int th = ThumbHeight();
            int span = Height - th;
            if (span <= 0) return;
            double ratio = (double)(mouseY - grab) / span;
            int nv = (int)Math.Round(ratio * MaxValue);
            if (nv < 0) nv = 0;
            if (nv > MaxValue) nv = MaxValue;
            if (nv != val) { val = nv; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            using (SolidBrush b = new SolidBrush(BackColor)) g.FillRectangle(b, ClientRectangle);
            if (MaxValue <= 0) return;
            Rectangle tr = ThumbRect();
            Color c = (hover || dragging) ? Color.FromArgb(120, 130, 158) : Color.FromArgb(74, 84, 110);
            using (GraphicsPath p = Ui.Round(tr, Math.Min(3, tr.Width / 2)))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }
    }

    // 带提示文字的输入框（搜索、订阅链接）
    class SearchBox : Control
    {
        TextBox box;
        string hint;
        string glyph;
        public event EventHandler QueryChanged;

        public SearchBox() : this("搜索节点名称…", "\uE721") { }

        public SearchBox(string hint, string glyph)
        {
            this.hint = hint ?? "";
            this.glyph = glyph ?? "";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Surface;
            Size = new Size(300, 38);
            box = new TextBox();
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Ui.Inset;
            box.ForeColor = Ui.Text3;
            box.Font = Ui.F(10F, false);
            box.Text = this.hint;
            box.Location = new Point(this.glyph.Length > 0 ? 48 : 14, (Height - box.Height) / 2);
            box.Width = this.glyph.Length > 0 ? Width - 60 : Width - 28;
            box.GotFocus += delegate
            {
                if (box.Text == this.hint) { box.Text = ""; box.ForeColor = Ui.Text1; }
                Invalidate();
            };
            box.LostFocus += delegate
            {
                if (box.Text.Length == 0) { box.Text = this.hint; box.ForeColor = Ui.Text3; }
                Invalidate();
            };
            box.TextChanged += delegate
            {
                Invalidate();
                if (QueryChanged != null) QueryChanged(this, EventArgs.Empty);
            };
            Controls.Add(box);
        }

        public string Query
        {
            get { string t = box.Text.Trim(); return t == hint ? "" : t; }
        }

        public void SetQuery(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                box.ForeColor = Ui.Text3;
                box.Text = hint;
            }
            else
            {
                box.ForeColor = Ui.Text1;
                box.Text = s;
            }
        }

        public void FocusInput() { box.Focus(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            box.Focus();
            base.OnMouseDown(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (box != null)
            {
                box.Width = Math.Max(20, Width - (glyph.Length > 0 ? 60 : 28));
                box.Top = (Height - box.Height) / 2;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.Prepare(g);
            using (SolidBrush bg = new SolidBrush(Ui.Surface)) g.FillRectangle(bg, ClientRectangle);
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Ui.Round(r, 10))
            using (SolidBrush b = new SolidBrush(Ui.Inset)) g.FillPath(b, p);
            using (GraphicsPath p = Ui.Round(r, 10))
            using (Pen pen = new Pen(box.Focused ? Ui.AccentLine : Ui.Border)) g.DrawPath(pen, p);
            if (glyph.Length > 0)
                TextRenderer.DrawText(g, glyph, Ui.Glyph, new Rectangle(12, 0, 30, Height), Ui.Text3,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
        }
    }
}
