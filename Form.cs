using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace NanoProxy
{
    class ControlForm : Form
    {
        public event EventHandler RealExitRequested;

        const int W = 960, H = 700;
        const int SIDE = 220;
        const int CX = 244, CW = 692;
        const int PY = 84, PH = 596;

        PagePanel home, nodes, profile, settings;
        PagePanel[] pages;
        NavItem[] navs;
        int page;

        Label title, subtitle, footer;
        Label nodeName, nodeSub;
        Label sBig, sPct, sExpire;
        Label pBig, pTotal, pUsed, pExpire;
        Label coreTitle, coreSub;
        Chip nodeChip;
        FlagBox nodeFlag;
        HeroPanel hero;
        Spark spark;
        Meter sMeter, pMeter;
        Meter[] distMeters;
        Label[] distCounts;
        Label distTotal;
        TagChip[] regionChips;
        TagChip[] regFilterChips;
        SearchBox sbSearch;
        SearchBox subBox;
        Label subStatus;
        AppButton importBtn;
        bool importing;
        ListView list;
        SlimScroll listScroll;
        ToggleSwitch chkAuto;
        Dot coreDot;
        Control nodeActions;
        Panel sidePanel;
        CardPanel coreCard;
        NavItem quitNav;
        DragPanel dragBar;
        IconButton bMinBtn, bCloseBtn;
        CardPanel nodeCard, trafficCard, regionCard, subCard, nodesCard;
        Label trafficFresh;
        AppButton switchBtn;
        AppButton[] quickBtns;
        CardPanel c1Card, c2Card, c3Card;
        AppButton copyBtn, siteBtn, dashBtn;
        Label subHint;
        CardPanel genCard, opsCard, aboutCard;
        AppButton[] opsBtns;
        Label[] aboutVals;
        ResizeGrip gLeft, gRight, gTopSide, gTopMain, gBotSide, gBotMain, gTL, gTR, gBL, gBR;
        Rectangle restoreBounds;
        bool maximized;
        System.Windows.Forms.Timer timer;
        int tick;
        int hoverRow = -1;
        bool realExit;
        bool testing;
        bool segGuard;
        string statusMode = "规则分流";
        string filterRegion = null;
        Dictionary<string, int> delays = new Dictionary<string, int>();
        static readonly string[] RegKeys = new string[] { "HK", "JP", "SG", "US", "GB", "KR" };

        long lastDl = -1, lastUl = -1;
        DateTime lastStatTime = DateTime.UtcNow;
        double spdDown, spdUp;

        public ControlForm()
        {
            Text = "NanoProxy";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(W, H);
            MinimumSize = new Size(880, 700);
            BackColor = Ui.Canvas;
            Font = Ui.F(10F, false);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);

            BuildSidebar();
            BuildChrome();
            BuildHome();
            BuildNodes();
            BuildProfile();
            BuildSettings();
            pages = new PagePanel[] { home, nodes, profile, settings };
            BuildGrips();
            LayoutAll();

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 2000;
            timer.Tick += delegate { OnTick(); };
            timer.Start();

            RefreshConn();
            RefreshCurrent();
            RefreshMode();
            RefreshStats();
            RefreshDistribution();
            LoadTraffic();
            RefreshSubUi();

            ShowPage(Sub.Url.Length > 0 ? 0 : 2);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyRegion();
            LayoutAll();
        }

        void ApplyRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            if (maximized) { Region = null; return; }
            using (GraphicsPath p = Ui.Round(new Rectangle(0, 0, Width, Height), 14))
                Region = new Region(p);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Ui.Prepare(e.Graphics);
            using (GraphicsPath p = Ui.Round(new Rectangle(0, 0, Width - 1, Height - 1), 14))
            using (Pen pen = new Pen(Ui.Border)) e.Graphics.DrawPath(pen, p);
        }

        // ---------- chrome ----------
        void BuildSidebar()
        {
            Panel side = new Panel();
            side.Location = new Point(0, 0);
            side.Size = new Size(SIDE, H);
            side.BackColor = Ui.Sidebar;
            side.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Ui.Border)) e.Graphics.DrawLine(pen, SIDE - 1, 0, SIDE - 1, side.Height);
            };
            sidePanel = side;
            Controls.Add(side);

            SidebarHeader head = new SidebarHeader();
            head.Location = new Point(0, 0);
            head.Size = new Size(SIDE, 72);
            head.BackColor = Ui.Sidebar;
            side.Controls.Add(head);

            string[] texts = new string[] { "首页", "节点", "套餐", "设置" };
            string[] glyphs = new string[] { "\uE80F", "\uE774", "\uE7BF", "\uE713" };
            navs = new NavItem[4];
            for (int i = 0; i < 4; i++)
            {
                NavItem n = new NavItem();
                n.Text = texts[i];
                n.Glyph = glyphs[i];
                n.Location = new Point(16, 110 + i * 48);
                n.Size = new Size(SIDE - 32, 42);
                int idx = i;
                n.Activated += delegate { ShowPage(idx); };
                navs[i] = n;
                side.Controls.Add(n);
            }

            // 内核状态卡
            CardPanel core = new CardPanel();
            core.Radius = 12;
            core.Location = new Point(12, H - 144);
            core.Size = new Size(SIDE - 24, 60);
            coreCard = core;
            side.Controls.Add(core);

            coreDot = new Dot();
            coreDot.Location = new Point(16, 18);
            core.Controls.Add(coreDot);

            coreTitle = Ui.Lbl(core, "内核运行中", 9.5F, true, Ui.Text1, 32, 12, 130, 20);
            coreSub = Ui.Lbl(core, "127.0.0.1:" + Program.MixedPort, 8.5F, false, Ui.Text3, 16, 34, 164, 18);
            coreSub.Font = Ui.Mono(8.5F);

            NavItem quit = new NavItem();
            quit.Text = "退出";
            quit.Glyph = "\uE7E8";
            quit.Location = new Point(12, H - 72);
            quit.Size = new Size(SIDE - 24, 40);
            quit.Activated += delegate { RealExit(); };
            side.Controls.Add(quit);
            quitNav = quit;
        }

        void BuildChrome()
        {
            DragPanel drag = new DragPanel();
            drag.Location = new Point(SIDE, 0);
            drag.Size = new Size(W - SIDE, 72);
            drag.BackColor = Ui.Canvas;
            drag.MouseDoubleClick += delegate { ToggleMax(); };
            dragBar = drag;
            Controls.Add(drag);

            IconButton bMin = new IconButton();
            bMin.Kind = "min";
            bMin.Location = new Point(W - 80, 10);
            bMin.Size = new Size(32, 32);
            bMin.Activated += delegate { WindowState = FormWindowState.Minimized; };
            bMinBtn = bMin;
            Controls.Add(bMin);

            IconButton bClose = new IconButton();
            bClose.Kind = "close";
            bClose.Location = new Point(W - 40, 10);
            bClose.Size = new Size(32, 32);
            bClose.Activated += delegate { Close(); };
            bCloseBtn = bClose;
            Controls.Add(bClose);

            title = Ui.Lbl(this, "概览", 17F, true, Ui.Text1, CX, 14, 300, 36);
            subtitle = Ui.Lbl(this, "", 9F, false, Ui.Text3, CX + 1, 52, 380, 22);

            Panel acts = new Panel();
            acts.Location = new Point(CX + CW - 376, 14);
            acts.Size = new Size(308, 36);
            acts.BackColor = Ui.Canvas;
            Controls.Add(acts);
            nodeActions = acts;
            Ui.Btn(acts, "使用选中", BtnKind.Secondary, 0, 0, 96, 36, delegate { UseSelected(); });
            Ui.Btn(acts, "刷新", BtnKind.Secondary, 106, 0, 96, 36, delegate { ReloadNodes(); });
            Ui.Btn(acts, "测速", BtnKind.Primary, 212, 0, 96, 36, delegate { RunSpeedTest(); });
            acts.BringToFront();
            drag.SendToBack();
        }

        void ShowPage(int idx)
        {
            Program.Log("showpage " + idx);
            page = idx;
            for (int i = 0; i < pages.Length; i++) pages[i].Visible = (i == idx);
            nodeActions.Visible = idx == 1;
            for (int i = 0; i < navs.Length; i++)
            {
                navs[i].Active = (i == idx);
                navs[i].Invalidate();
            }
            if (idx == 0)
            {
                title.Text = "概览";
                subtitle.Text = "连接状态、实时流量与订阅";
            }
            else if (idx == 1)
            {
                title.Text = "节点";
                subtitle.Text = "单击选择 · 双击切换 · 自动组自动挑最快线路";
                ReloadNodes();
                if (delays.Count == 0 && !testing) RunSpeedTest();
            }
            else if (idx == 2)
            {
                title.Text = "套餐";
                subtitle.Text = "订阅用量、到期时间与节点分布";
                RefreshDistribution();
            }
            else
            {
                title.Text = "设置";
                subtitle.Text = "启动项、内核与数据目录";
            }
        }

        // ---------- home ----------
        void BuildHome()
        {
            home = new PagePanel();
            home.Location = new Point(CX, PY);
            home.Size = new Size(CW, PH);
            Controls.Add(home);

            hero = new HeroPanel();
            hero.Location = new Point(0, 0);
            hero.Size = new Size(CW, 190);
            hero.PowerClick += delegate { TogglePower(); };
            hero.ModeClick += delegate { OnModePick(hero.PendingMode); };
            home.Controls.Add(hero);
            home.Shadows.Add(new Rectangle(0, 0, CW, 190));

            // 当前节点
            nodeCard = Card(home, 0, 202, 338, 134);
            Ui.Lbl(nodeCard, "当前节点", 8.5F, false, Ui.Text3, 22, 14, 200, 18);
            nodeFlag = new FlagBox();
            nodeFlag.Location = new Point(22, 44);
            nodeFlag.Size = new Size(30, 21);
            nodeCard.Controls.Add(nodeFlag);
            nodeName = Ui.Lbl(nodeCard, "--", 14F, true, Ui.Text1, 62, 38, 254, 30);
            nodeSub = Ui.Lbl(nodeCard, "", 8.5F, false, Ui.Text2, 22, 72, 296, 18);
            nodeChip = new Chip();
            nodeChip.Dot = false;
            nodeChip.Location = new Point(22, 94);
            nodeChip.Text = "--";
            nodeChip.Fit();
            nodeCard.Controls.Add(nodeChip);
            switchBtn = Ui.Btn(nodeCard, "切换节点", BtnKind.Secondary, 222, 90, 94, 36, delegate { ShowPage(1); });

            // 实时流量
            trafficCard = Card(home, 354, 202, 338, 134);
            CardPanel traffic = trafficCard;
            Ui.Lbl(traffic, "实时流量", 8.5F, false, Ui.Text3, 22, 14, 100, 18);
            trafficFresh = Ui.LblRight(traffic, "2 秒刷新", 8.5F, false, Ui.Text3, 200, 14, 116, 18);
            spark = new Spark();
            spark.Location = new Point(22, 40);
            spark.Size = new Size(294, 64);
            traffic.Controls.Add(spark);
            Ui.Lbl(traffic, "↓ 下载", 8F, false, Ui.Cyan, 22, 105, 60, 18);
            Ui.Lbl(traffic, "↑ 上传", 8F, false, Ui.Green, 82, 105, 60, 18);

            // 快捷选线
            regionCard = Card(home, 0, 348, 338, 124);
            Ui.Lbl(regionCard, "快捷选线", 8.5F, false, Ui.Text3, 22, 14, 200, 18);
            string[] regs = new string[] { "香港", "日本", "新加坡", "美国", "英国", "韩国" };
            regionChips = new TagChip[regs.Length];
            for (int i = 0; i < regs.Length; i++)
            {
                TagChip c = new TagChip();
                c.Text = regs[i];
                c.Location = new Point(22 + (i % 3) * 100, 44 + (i / 3) * 38);
                c.Size = new Size(92, 30);
                string rn = regs[i];
                c.Activated += delegate { PickRegion(rn); };
                regionChips[i] = c;
                regionCard.Controls.Add(c);
            }

            // 订阅流量
            subCard = Card(home, 354, 348, 338, 124);
            CardPanel sub = subCard;
            Ui.Lbl(sub, "订阅流量", 8.5F, false, Ui.Text3, 22, 14, 200, 18);
            sBig = Ui.Lbl(sub, "已用 --", 15F, true, Ui.Text1, 22, 34, 220, 30);
            sPct = Ui.LblRight(sub, "", 9F, false, Ui.Text2, 232, 40, 84, 20);
            sMeter = new Meter();
            sMeter.Location = new Point(22, 76);
            sMeter.Size = new Size(294, 8);
            sub.Controls.Add(sMeter);
            sExpire = Ui.Lbl(sub, "", 8F, false, Ui.Text3, 22, 92, 294, 18);

            // 快捷动作
            string[] names = new string[] { "刷新状态", "测速", "打开日志", "打开套餐" };
            quickBtns = new AppButton[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                quickBtns[i] = Ui.Btn(home, names[i], BtnKind.Secondary, i * 176, 486, 164, 38,
                    delegate { OnQuick(idx); });
            }

            footer = Ui.Lbl(home, "本地代理 127.0.0.1:" + Program.MixedPort + "   ·   数据目录 " + Program.AppDir,
                8.5F, false, Ui.Text3, 1, 540, CW - 2, 20);
        }

        CardPanel Card(Control parent, int x, int y, int w, int h)
        {
            CardPanel c = new CardPanel();
            c.Location = new Point(x, y);
            c.Size = new Size(w, h);
            parent.Controls.Add(c);
            PagePanel p = parent as PagePanel;
            if (p != null) p.Shadows.Add(new Rectangle(x, y, w, h));
            return c;
        }

        // ---------- nodes ----------
        static string ShortType(string type)
        {
            if (type == "Vless") return "VLESS";
            if (type == "Hysteria2") return "Hy2";
            if (type == "Tuic") return "TUIC";
            if (type == "Shadowsocks") return "SS";
            if (type == "WireGuard") return "WG";
            if (type == "VMess") return "VMess";
            if (type == "Trojan") return "Trojan";
            if (type == "Http") return "HTTP";
            if (type == "Socks5") return "SOCKS";
            return type.Length > 0 ? type : "节点";
        }

        void BuildNodes()
        {
            nodes = new PagePanel();
            nodes.Location = new Point(CX, PY);
            nodes.Size = new Size(CW, PH);
            Controls.Add(nodes);

            CardPanel card = Card(nodes, 0, 0, CW, PH);
            nodesCard = card;

            sbSearch = new SearchBox();
            sbSearch.Location = new Point(22, 18);
            sbSearch.Size = new Size(300, 38);
            sbSearch.QueryChanged += delegate { ReloadNodes(); };
            card.Controls.Add(sbSearch);

            string[] flt = new string[] { "全部", "香港", "日本", "新加坡", "美国", "英国", "韩国" };
            int[] fw = new int[] { 64, 72, 72, 84, 72, 72, 72 };
            int fx = 22;
            regFilterChips = new TagChip[flt.Length];
            for (int i = 0; i < flt.Length; i++)
            {
                TagChip c = new TagChip();
                c.Text = flt[i];
                c.Location = new Point(fx, 68);
                c.Size = new Size(fw[i], 30);
                c.Active = i == 0;
                int idx = i;
                c.Activated += delegate
                {
                    filterRegion = idx == 0 ? null : Ui.FlagKey(flt[idx]);
                    for (int k = 0; k < regFilterChips.Length; k++)
                    {
                        regFilterChips[k].Active = (k == idx);
                        regFilterChips[k].Invalidate();
                    }
                    ReloadNodes();
                };
                regFilterChips[i] = c;
                card.Controls.Add(c);
                fx += fw[i] + 8;
            }

            list = new BufferedListView();
            list.Location = new Point(14, 112);
            list.Size = new Size(CW - 28, PH - 126);
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Ui.Surface;
            list.ForeColor = Ui.Text1;
            list.Font = Ui.F(10F, false);
            list.OwnerDraw = true;
            list.Columns.Add("节点", 226);
            list.Columns.Add("延迟", 74);
            list.Columns.Add("类型", 70);
            list.Columns.Add("当前线路", 222);
            list.Columns.Add("选中", 70);
            ImageList rowHeight = new ImageList();
            rowHeight.ImageSize = new Size(1, 42);
            rowHeight.ColorDepth = ColorDepth.Depth32Bit;
            list.SmallImageList = rowHeight;

            list.DrawColumnHeader += delegate(object s, DrawListViewColumnHeaderEventArgs e)
            {
                using (SolidBrush b = new SolidBrush(Ui.Surface)) e.Graphics.FillRectangle(b, e.Bounds);
                using (Pen pen = new Pen(Ui.BorderSoft))
                    e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, Ui.F(8.5F, true),
                    new Rectangle(e.Bounds.X + 12, e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height),
                    Ui.Text3, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            };

            list.DrawItem += delegate(object s, DrawListViewItemEventArgs e)
            {
                Rectangle row = new Rectangle(0, e.Bounds.Y, list.ClientSize.Width, e.Bounds.Height);
                Color bg = Ui.Surface;
                if (e.Item.Selected) bg = Ui.AccentSoft;
                else if (e.Item.Index == hoverRow) bg = Ui.Hover;
                using (SolidBrush b = new SolidBrush(bg)) e.Graphics.FillRectangle(b, row);
                using (Pen pen = new Pen(Ui.BorderSoft))
                    e.Graphics.DrawLine(pen, 0, row.Bottom - 1, row.Right, row.Bottom - 1);
                if (e.Item.Selected)
                {
                    using (SolidBrush b = new SolidBrush(Ui.Accent))
                        e.Graphics.FillRectangle(b, 0, row.Y + 10, 3, row.Height - 20);
                }
            };

            list.DrawSubItem += delegate(object s, DrawListViewSubItemEventArgs e)
            {
                e.DrawDefault = false;
                Graphics g = e.Graphics;
                Ui.Prepare(g);
                Rectangle b = e.Bounds;
                string txt = e.SubItem.Text;
                bool isNow = e.Item.SubItems[4].Text == "✓";
                bool isGroup = e.Item.SubItems[2].Text == "自动组";

                if (e.ColumnIndex == 0)
                {
                    Color c = isGroup ? Ui.AccentLight : Ui.Text1;
                    Rectangle fr = new Rectangle(b.X + 12, b.Y + (b.Height - 15) / 2, 22, 15);
                    Ui.DrawFlag(g, txt, fr);
                    TextRenderer.DrawText(g, txt, Ui.F(10F, isGroup || isNow),
                        new Rectangle(b.X + 42, b.Y, b.Width - 48, b.Height), c,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                }
                else if (e.ColumnIndex == 1)
                {
                    int ms = 0;
                    int.TryParse(txt.Replace(" ms", ""), out ms);
                    Color c = Ui.LatencyColor(ms);
                    Rectangle chipR = new Rectangle(b.X + 8, b.Y + 10, 62, 22);
                    using (GraphicsPath p = Ui.Round(chipR, 11))
                    using (SolidBrush bb = new SolidBrush(Ui.LatencySoft(ms))) g.FillPath(bb, p);
                    TextRenderer.DrawText(g, txt, Ui.F(8.5F, true), chipR, c,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                else if (e.ColumnIndex == 2)
                {
                    Color c = isGroup ? Ui.AccentLight : Ui.Text2;
                    Color bg = isGroup ? Ui.AccentSoft : Ui.Inset;
                    Rectangle chipR = new Rectangle(b.X + 6, b.Y + 10, 60, 22);
                    using (GraphicsPath p = Ui.Round(chipR, 11))
                    using (SolidBrush bb = new SolidBrush(bg)) g.FillPath(bb, p);
                    TextRenderer.DrawText(g, txt, Ui.F(8.5F, false), chipR, c,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                else if (e.ColumnIndex == 3)
                {
                    if (txt.Length > 0)
                    {
                        Rectangle fr = new Rectangle(b.X + 8, b.Y + (b.Height - 11) / 2, 16, 11);
                        Ui.DrawFlag(g, txt, fr);
                    }
                    TextRenderer.DrawText(g, txt, Ui.F(9F, false),
                        new Rectangle(b.X + 30, b.Y, b.Width - 34, b.Height), Ui.Text2,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                }
                else if (isNow)
                {
                    Rectangle cr = new Rectangle(b.X + 14, b.Y + 12, 18, 18);
                    using (SolidBrush bb = new SolidBrush(Ui.Green)) g.FillEllipse(bb, cr);
                    using (Pen pen = new Pen(Color.White, 1.8F))
                    {
                        g.DrawLine(pen, cr.X + 4, cr.Y + 9, cr.X + 8, cr.Y + 13);
                        g.DrawLine(pen, cr.X + 8, cr.Y + 13, cr.X + 14, cr.Y + 5);
                    }
                }
            };

            list.MouseMove += delegate(object s, MouseEventArgs e)
            {
                ListViewHitTestInfo h = list.HitTest(e.Location);
                int idx = h.Item != null ? h.Item.Index : -1;
                if (idx != hoverRow)
                {
                    int old = hoverRow;
                    hoverRow = idx;
                    InvalidateNodeRow(old);
                    InvalidateNodeRow(idx);
                }
            };
            list.MouseLeave += delegate
            {
                int old = hoverRow;
                hoverRow = -1;
                InvalidateNodeRow(old);
            };
            list.DoubleClick += delegate { UseSelected(); };
            card.Controls.Add(list);

            listScroll = new SlimScroll();
            listScroll.Location = new Point(14 + (CW - 28) - 12, 112 + 4);
            listScroll.Size = new Size(12, (PH - 126) - 8);
            listScroll.ValueChanged += delegate
            {
                if (list.Items.Count == 0) return;
                int idx = listScroll.Value;
                if (idx < 0) idx = 0;
                if (idx >= list.Items.Count) idx = list.Items.Count - 1;
                try { list.TopItem = list.Items[idx]; } catch { }
                HideListScrollbar();
                list.Refresh();
            };
            card.Controls.Add(listScroll);
            listScroll.BringToFront();
            list.HandleCreated += delegate { HideListScrollbar(); };
            list.MouseWheel += delegate(object s, MouseEventArgs e)
            {
                HandledMouseEventArgs he = e as HandledMouseEventArgs;
                if (he != null) he.Handled = true;
                ScrollListBy(-(e.Delta / 120) * 3);
            };
        }

        void ScrollListBy(int rows)
        {
            if (list == null || list.Items.Count == 0) return;
            int top = list.TopItem != null ? list.TopItem.Index : 0;
            top += rows;
            if (top < 0) top = 0;
            if (top > list.Items.Count - 1) top = list.Items.Count - 1;
            try { list.TopItem = list.Items[top]; } catch { }
            SyncScroll();
        }

        // 只重绘受 hover 影响的那两行，避免整表重绘导致频闪
        void InvalidateNodeRow(int idx)
        {
            if (list == null || idx < 0 || idx >= list.Items.Count) return;
            Rectangle b = list.Items[idx].Bounds;
            if (b.Height <= 0) { list.Invalidate(); return; }
            list.Invalidate(new Rectangle(0, b.Top, list.ClientSize.Width, b.Height), false);
        }

        [DllImport("user32.dll")]
        static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

        void HideListScrollbar()
        {
            if (list != null && list.IsHandleCreated)
            {
                ShowScrollBar(list.Handle, 1, false);
                ShowScrollBar(list.Handle, 0, false);
            }
        }

        void SyncScroll()
        {
            if (list == null || listScroll == null) return;
            HideListScrollbar();
            int vis = (list.ClientSize.Height - 26) / 42;
            if (vis < 1) vis = 1;
            int total = list.Items.Count;
            int top = 0;
            if (total > 0 && list.TopItem != null) top = list.TopItem.Index;
            listScroll.Configure(total, vis, top);
        }

        static string MidEllipsis(string s, int max)
        {
            if (string.IsNullOrEmpty(s) || s.Length <= max) return s;
            int keep = max - 1;
            int head = keep * 2 / 3;
            int tail = keep - head;
            return s.Substring(0, head) + "…" + s.Substring(s.Length - tail);
        }

        // ---------- profile ----------
        void BuildProfile()
        {
            profile = new PagePanel();
            profile.Location = new Point(CX, PY);
            profile.Size = new Size(CW, PH);
            Controls.Add(profile);

            // ① 订阅链接
            c1Card = Card(profile, 0, 0, CW, 150);
            CardPanel c1 = c1Card;
            Ui.Lbl(c1, "订阅链接", 8.5F, false, Ui.Text3, 24, 14, 200, 18);
            subHint = Ui.LblRight(c1, "支持 Clash 配置 / 分享链接", 8.5F, false, Ui.Text3, 300, 14, 368, 18);
            subBox = new SearchBox("粘贴订阅链接（https://…）", "\uE71B");
            subBox.Location = new Point(24, 38);
            subBox.Size = new Size(492, 38);
            c1.Controls.Add(subBox);
            importBtn = Ui.Btn(c1, "导入订阅", BtnKind.Primary, 528, 38, 140, 38, delegate { ImportSub(); });
            subStatus = Ui.Lbl(c1, "", 9F, false, Ui.Text2, 24, 84, 306, 22);
            subStatus.AutoEllipsis = true;
            copyBtn = Ui.Btn(c1, "复制", BtnKind.Ghost, 340, 82, 72, 32, delegate
            {
                if (!string.IsNullOrEmpty(Api.SubUrl)) { try { Clipboard.SetText(Api.SubUrl); } catch { } }
            });
            siteBtn = Ui.Btn(c1, "打开官网", BtnKind.Ghost, 418, 82, 100, 32, delegate { Program.OpenProfile(); });
            dashBtn = Ui.Btn(c1, "网页面板", BtnKind.Secondary, 524, 82, 144, 32, delegate { Program.OpenDash(); });

            // ② 订阅流量
            c2Card = Card(profile, 0, 162, CW, 166);
            CardPanel c2 = c2Card;
            Ui.Lbl(c2, "订阅流量", 8.5F, false, Ui.Text3, 24, 14, 300, 18);
            pBig = Ui.Lbl(c2, "已用 --", 22F, true, Ui.Text1, 24, 32, 420, 50);
            pBig.Font = Ui.Num(22F, true);
            pTotal = Ui.LblRight(c2, "总量 --", 10F, false, Ui.Text2, 440, 46, 228, 22);
            pMeter = new Meter();
            pMeter.Location = new Point(24, 94);
            pMeter.Size = new Size(644, 10);
            c2.Controls.Add(pMeter);
            pUsed = Ui.Lbl(c2, "", 9F, false, Ui.Text2, 24, 114, 400, 20);
            pExpire = Ui.LblRight(c2, "", 9F, false, Ui.Text3, 400, 114, 268, 20);

            // ③ 节点分布
            c3Card = Card(profile, 0, 340, CW, 256);
            CardPanel c3 = c3Card;
            Ui.Lbl(c3, "节点分布", 8.5F, false, Ui.Text3, 24, 14, 300, 18);
            distTotal = Ui.LblRight(c3, "", 8.5F, false, Ui.Text3, 440, 14, 228, 18);
            string[] regs = new string[] { "香港", "日本", "新加坡", "美国", "英国", "韩国" };
            distMeters = new Meter[6];
            distCounts = new Label[6];
            for (int i = 0; i < regs.Length; i++)
            {
                int y = 46 + i * 32;
                FlagBox fb = new FlagBox();
                fb.FlagText = regs[i];
                fb.Location = new Point(24, y + 4);
                fb.Size = new Size(22, 15);
                c3.Controls.Add(fb);
                Ui.Lbl(c3, regs[i], 9F, false, Ui.Text1, 56, y, 70, 20);
                Meter m = new Meter();
                m.Warn = false;
                m.Location = new Point(130, y + 7);
                m.Size = new Size(410, 7);
                c3.Controls.Add(m);
                distMeters[i] = m;
                distCounts[i] = Ui.LblRight(c3, "0", 9F, true, Ui.Text2, 552, y, 110, 20);
            }
        }

        // ---------- subscription ----------
        void RefreshSubUi()
        {
            string u = Sub.Url;
            subBox.SetQuery(u);
            if (!string.IsNullOrEmpty(u))
            {
                subStatus.ForeColor = Ui.Text2;
                subStatus.Text = "已保存订阅 · " + Sub.HostOf(u);
            }
            else
            {
                subStatus.ForeColor = Ui.Text3;
                subStatus.Text = "尚未添加订阅";
            }
        }

        void SetSubStatus(string msg, bool err)
        {
            subStatus.ForeColor = err ? Ui.Red : Ui.Text2;
            subStatus.Text = msg;
        }

        void ImportSub()
        {
            if (importing) return;
            string url = subBox.Query;
            if (string.IsNullOrEmpty(url))
            {
                SetSubStatus("请先粘贴订阅链接", true);
                return;
            }
            importing = true;
            importBtn.Text = "导入中…";
            importBtn.Invalidate();
            SetSubStatus("正在下载并校验订阅…", false);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string msg;
                bool ok = true;
                try
                {
                    string res = Sub.Apply(url);
                    msg = "导入成功 · " + res;
#if TESTUI
                    try
                    {
                        Api.Put("/configs?force=true", "{\"path\":\"" + Api.Esc(Program.CfgPath) + "\"}");
                    }
                    catch { }
                    Thread.Sleep(400);
#else
                    Program.RestartCore();
                    Thread.Sleep(600);
#endif
                }
                catch (Exception ex) { ok = false; msg = ex.Message; }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        importing = false;
                        importBtn.Text = "导入订阅";
                        importBtn.Invalidate();
                        SetSubStatus(msg, !ok);
                        if (ok)
                        {
                            subBox.SetQuery(url);
                            RefreshConn();
                            RefreshCurrent();
                            RefreshMode();
                            RefreshStats();
                            ReloadNodes();
                            RefreshDistribution();
                            LoadTraffic();
                        }
                    });
                }
                catch { }
            });
        }

        // ---------- settings ----------
        void BuildSettings()
        {
            settings = new PagePanel();
            settings.Location = new Point(CX, PY);
            settings.Size = new Size(CW, PH);
            Controls.Add(settings);

            genCard = Card(settings, 0, 0, CW, 92);
            CardPanel general = genCard;
            Ui.Lbl(general, "开机自动启动", 12F, true, Ui.Text1, 24, 20, 300, 24);
            Ui.Lbl(general, "登录后自动拉起内核并开启系统代理", 9F, false, Ui.Text2, 24, 46, 400, 20);

            chkAuto = new ToggleSwitch();
            chkAuto.Location = new Point(CW - 24 - 44, 34);
            chkAuto.Checked = Program.AutoStartEnabled();
            chkAuto.CheckedChanged += delegate { Program.SetAutoStart(chkAuto.Checked); };
            general.Controls.Add(chkAuto);

            opsCard = Card(settings, 0, 104, CW, 160);
            CardPanel ops = opsCard;
            Ui.Lbl(ops, "操作", 8.5F, false, Ui.Text3, 24, 14, 200, 18);
            opsBtns = new AppButton[5];
            opsBtns[0] = Ui.Btn(ops, "打开网页面板", BtnKind.Secondary, 24, 42, 196, 40, delegate { Program.OpenDash(); });
            opsBtns[1] = Ui.Btn(ops, "重启内核", BtnKind.Secondary, 234, 42, 196, 40,
                delegate { Program.RestartCore(); RefreshConn(); });
            opsBtns[2] = Ui.Btn(ops, "打开日志文件夹", BtnKind.Secondary, 444, 42, 196, 40,
                delegate { Program.TryOpen(Program.AppDir); });
            opsBtns[3] = Ui.Btn(ops, "以管理员身份重启", BtnKind.Secondary, 24, 94, 196, 40,
                delegate { Program.RelaunchElevated(); });
            opsBtns[4] = Ui.Btn(ops, "退出并关闭代理", BtnKind.Danger, 234, 94, 196, 40, delegate { RealExit(); });

            aboutCard = Card(settings, 0, 276, CW, 204);
            CardPanel about = aboutCard;
            Ui.Lbl(about, "关于", 8.5F, false, Ui.Text3, 24, 14, 200, 18);
            string[] keys = new string[] { "数据目录", "配置文件", "本地代理", "内核版本" };
            string[] vals = new string[] { Program.AppDir, Program.CfgPath, "127.0.0.1:" + Program.MixedPort, "mihomo v1.19.35" };
            aboutVals = new Label[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                int y = 42 + i * 26;
                Ui.Lbl(about, keys[i], 9F, false, Ui.Text3, 24, y, 100, 20);
                Label v = Ui.Lbl(about, vals[i], 9F, false, Ui.Text1, 130, y, CW - 160, 20);
                v.AutoEllipsis = true;
                if (i == 1) { v.Font = Ui.Mono(8.5F); v.Text = MidEllipsis(vals[i], 62); }
                if (i >= 2) v.Font = Ui.Mono(9F);
                aboutVals[i] = v;
            }
        }

        // ---------- resize / layout ----------
        void BuildGrips()
        {
            gLeft = MakeGrip(Ui.Sidebar, true, false, false, false);
            gRight = MakeGrip(Ui.Canvas, false, true, false, false);
            gTopSide = MakeGrip(Ui.Sidebar, false, false, true, false);
            gTopMain = MakeGrip(Ui.Canvas, false, false, true, false);
            gBotSide = MakeGrip(Ui.Sidebar, false, false, false, true);
            gBotMain = MakeGrip(Ui.Canvas, false, false, false, true);
            gTL = MakeGrip(Ui.Sidebar, true, false, true, false);
            gTR = MakeGrip(Ui.Canvas, false, true, true, false);
            gBL = MakeGrip(Ui.Sidebar, true, false, false, true);
            gBR = MakeGrip(Ui.Canvas, false, true, false, true);
        }

        ResizeGrip MakeGrip(Color bg, bool l, bool r, bool t, bool b)
        {
            ResizeGrip g = new ResizeGrip(l, r, t, b);
            g.BackColor = bg;
            Controls.Add(g);
            return g;
        }

        void ToggleMax()
        {
            if (maximized)
            {
                maximized = false;
                Bounds = restoreBounds;
            }
            else
            {
                restoreBounds = Bounds;
                maximized = true;
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                Bounds = wa;
            }
            ApplyRegion();
            LayoutAll();
        }

        void SetShadows(PagePanel p, params Rectangle[] rects)
        {
            p.Shadows.Clear();
            p.Shadows.AddRange(rects);
            p.Invalidate();
        }

        void LayoutAll()
        {
            if (pages == null || sidePanel == null) return;
            int w = ClientSize.Width, h = ClientSize.Height;
            if (w < 200 || h < 200) return;
            SuspendLayout();

            // sidebar
            sidePanel.Size = new Size(SIDE, h);
            sidePanel.Invalidate();
            coreCard.Top = h - 144;
            quitNav.Top = h - 72;

            // chrome
            dragBar.Width = w - SIDE;
            bMinBtn.Left = w - 80;
            bCloseBtn.Left = w - 40;
            nodeActions.Left = w - 400;

            int pw = w - CX - 24;
            int ph = h - PY - 20;
            // pages
            home.SetBounds(CX, PY, pw, ph);
            nodes.SetBounds(CX, PY, pw, ph);
            profile.SetBounds(CX, PY, pw, ph);
            settings.SetBounds(CX, PY, pw, ph);

            int extra = ph - PH;

            // ----- home -----
            int colW = (pw - 16) / 2;
            int xR = colW + 16;
            int y2 = 202 + extra / 3;
            int y3 = 348 + extra * 2 / 3;
            hero.SetBounds(0, 0, pw, 190);
            nodeCard.SetBounds(0, y2, colW, 134);
            trafficCard.SetBounds(xR, y2, colW, 134);
            regionCard.SetBounds(0, y3, colW, 124);
            subCard.SetBounds(xR, y3, colW, 124);

            nodeName.Width = colW - 84;
            nodeSub.Width = colW - 44;
            switchBtn.SetBounds(colW - 116, 90, 94, 36);
            spark.SetBounds(22, 40, colW - 44, 64);
            trafficFresh.SetBounds(colW - 138, 14, 116, 18);
            int chipW = (colW - 60) / 3;
            for (int i = 0; i < regionChips.Length; i++)
                regionChips[i].SetBounds(22 + (i % 3) * (chipW + 8), 44 + (i / 3) * 38, chipW, 30);
            sBig.Width = colW - 128;
            sPct.Left = colW - 106;
            sMeter.Width = colW - 44;
            sExpire.Width = colW - 44;
            int bw = (pw - 36) / 4;
            for (int i = 0; i < quickBtns.Length; i++)
                quickBtns[i].SetBounds(i * (bw + 12), ph - 110, bw, 38);
            footer.SetBounds(1, ph - 56, pw - 2, 20);
            SetShadows(home,
                new Rectangle(0, 0, pw, 190),
                new Rectangle(0, y2, colW, 134),
                new Rectangle(xR, y2, colW, 134),
                new Rectangle(0, y3, colW, 124),
                new Rectangle(xR, y3, colW, 124));

            // ----- nodes -----
            nodesCard.SetBounds(0, 0, pw, ph);
            list.SetBounds(14, 112, pw - 28, ph - 126);
            listScroll.SetBounds(14 + (pw - 28) - 12, 116, 12, (ph - 126) - 8);
            int delta = (pw - 28) - 664;
            if (list.Columns.Count == 5)
            {
                list.Columns[0].Width = 226 + delta / 2;
                list.Columns[3].Width = 222 + delta - delta / 2;
            }
            SetShadows(nodes, new Rectangle(0, 0, pw, ph));

            // ----- profile -----
            int c2y = 162 + extra / 3;
            int c3y = 340 + extra * 2 / 3;
            c1Card.SetBounds(0, 0, pw, 150);
            c2Card.SetBounds(0, c2y, pw, 166);
            c3Card.SetBounds(0, c3y, pw, 256);
            subHint.Left = pw - 392;
            importBtn.Left = pw - 164;
            subBox.Width = importBtn.Left - 36;
            copyBtn.Left = pw - 352;
            subStatus.Width = Math.Max(120, copyBtn.Left - 36);
            siteBtn.Left = pw - 274;
            dashBtn.Left = pw - 168;
            pMeter.Width = pw - 48;
            pTotal.Left = pw - 252;
            pExpire.Left = pw - 292;
            pUsed.Width = Math.Max(120, pExpire.Left - 24 - 12);
            distTotal.Left = pw - 252;
            for (int i = 0; i < distMeters.Length; i++)
            {
                distMeters[i].Width = pw - 282;
                distCounts[i].Left = pw - 140;
            }
            SetShadows(profile,
                new Rectangle(0, 0, pw, 150),
                new Rectangle(0, c2y, pw, 166),
                new Rectangle(0, c3y, pw, 256));

            // ----- settings -----
            int opsY = 104 + extra / 3;
            int aboutY = 276 + extra * 2 / 3;
            genCard.SetBounds(0, 0, pw, 92);
            opsCard.SetBounds(0, opsY, pw, 160);
            aboutCard.SetBounds(0, aboutY, pw, 204);
            chkAuto.Left = pw - 24 - 44;
            int obw = (pw - 48 - 28) / 3;
            for (int i = 0; i < 3; i++) opsBtns[i].SetBounds(24 + i * (obw + 14), 42, obw, 40);
            for (int i = 0; i < 2; i++) opsBtns[3 + i].SetBounds(24 + i * (obw + 14), 94, obw, 40);
            for (int i = 0; i < aboutVals.Length; i++) aboutVals[i].Width = pw - 160;
            SetShadows(settings,
                new Rectangle(0, 0, pw, 92),
                new Rectangle(0, opsY, pw, 160),
                new Rectangle(0, aboutY, pw, 204));

            // ----- resize grips -----
            int g = 6;
            gLeft.SetBounds(0, g, g, h - 2 * g);
            gRight.SetBounds(w - g, g, g, h - 2 * g);
            gTopSide.SetBounds(0, 0, SIDE, g);
            gTopMain.SetBounds(SIDE, 0, w - SIDE - g, g);
            gBotSide.SetBounds(0, h - g, SIDE, g);
            gBotMain.SetBounds(SIDE, h - g, w - SIDE - g, g);
            gTL.SetBounds(0, 0, g, g);
            gTR.SetBounds(w - g, 0, g, g);
            gBL.SetBounds(0, h - g, g, g);
            gBR.SetBounds(w - g, h - g, g, g);
            ResizeGrip[] strips = new ResizeGrip[] { gLeft, gRight, gTopSide, gTopMain, gBotSide, gBotMain };
            for (int i = 0; i < strips.Length; i++) strips[i].BringToFront();
            ResizeGrip[] corners = new ResizeGrip[] { gTL, gTR, gBL, gBR };
            for (int i = 0; i < corners.Length; i++) corners[i].BringToFront();

            ResumeLayout(true);
        }

        // ---------- actions ----------
        public void RealExit()
        {
            realExit = true;
            if (RealExitRequested != null) RealExitRequested(this, EventArgs.Empty);
        }

        void OnQuick(int idx)
        {
            if (idx == 0) { RefreshConn(); RefreshCurrent(); RefreshMode(); RefreshStats(); LoadTraffic(); }
            else if (idx == 1) { ShowPage(1); RunSpeedTest(); }
            else if (idx == 2) Program.TryOpen(Program.AppDir);
            else ShowPage(2);
        }

        void TogglePower()
        {
            bool on = Program.SystemProxyEnabled() && Program.SystemProxyIsOurs();
            bool ok;
            if (on)
            {
                ok = Program.SetSystemProxy(false);
            }
            else
            {
                if (!Program.PortOpen(Program.MixedPort)) Program.RestartCore();
                ok = Program.SetSystemProxy(true);
            }
            RefreshConn();
            if (!ok) WarnProxy();
        }

        public void WarnProxy()
        {
            MessageBox.Show(this,
                "系统代理写入失败：当前进程权限不足（完整性级别 Low，或 exe 位于沙箱目录）。\r\n\r\n" +
                "解决办法：\r\n" +
                "1) 把 NanoProxy 整个文件夹复制到桌面等普通目录再运行（推荐）\r\n" +
                "2) 或右键 exe → 以管理员身份运行\r\n" +
                "3) 或点设置页的「以管理员身份重启」",
                "NanoProxy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        void OnModePick(int i)
        {
            if (segGuard) return;
            if (i == 2) SetTun(true);
            else { SetTun(false); SetMode(i == 1 ? "global" : "rule"); }
        }

        void SetMode(string mode)
        {
            try { Api.Call("PATCH", "/configs", "{\"mode\":\"" + mode + "\"}"); }
            catch (Exception ex) { Program.Log("mode: " + ex.Message); }
            RefreshMode();
        }

        void ReloadCoreConfig()
        {
            try
            {
                Api.Put("/configs?force=true", "{\"path\":\"" + Api.Esc(Program.CfgPath) + "\"}");
                Program.Log("config reloaded");
            }
            catch (Exception ex)
            {
                Program.Log("reload: " + ex.Message);
                Program.RestartCore();
            }
        }

        void SetTun(bool on)
        {
            if (on && !Program.IsAdmin())
            {
                DialogResult r = MessageBox.Show(this,
                    "TUN 模式需要管理员权限（要创建虚拟网卡接管全部流量）。\r\n\r\n" +
                    "点「是」：写入配置并以管理员身份重启，重启后 TUN 自动生效。\r\n" +
                    "点「否」：保持当前模式。",
                    "NanoProxy", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) { RefreshMode(); return; }
                if (!Program.WriteTunConfig(true))
                {
                    MessageBox.Show(this, "写入配置失败，详见日志。", "NanoProxy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    RefreshMode();
                    return;
                }
                Program.RelaunchElevated();
                return;
            }
            bool wasTun = false;
            try
            {
                Dictionary<string, object> cfg = Api.Get("/configs");
                Dictionary<string, object> tt = Api.AsDict(cfg != null && cfg.ContainsKey("tun") ? cfg["tun"] : null);
                if (tt != null && tt.ContainsKey("enable")) wasTun = Convert.ToBoolean(tt["enable"]);
            }
            catch { }
            if (!Program.WriteTunConfig(on))
            {
                MessageBox.Show(this, "写入配置失败，详见日志。", "NanoProxy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                RefreshMode();
                return;
            }
            if (on || wasTun) Program.RestartCore();
            if (on) SetMode("rule");
            RefreshMode();
            if (on)
            {
                bool ok = false;
                for (int i = 0; i < 12; i++)
                {
                    Thread.Sleep(500);
                    try
                    {
                        Dictionary<string, object> d = Api.Get("/configs");
                        Dictionary<string, object> t = Api.AsDict(d != null && d.ContainsKey("tun") ? d["tun"] : null);
                        if (t != null && t.ContainsKey("enable") && Convert.ToBoolean(t["enable"])) { ok = true; break; }
                    }
                    catch { }
                }
                if (!ok)
                    MessageBox.Show(this,
                        "TUN 未能启动。请确认 NanoProxy 是以管理员身份运行。\r\n\r\n内核日志末尾：\r\n" + Program.CoreLogTail(8),
                        "NanoProxy", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void RefreshMode()
        {
            string m = "rule";
            bool tun = false;
            try
            {
                Dictionary<string, object> d = Api.Get("/configs");
                if (d != null && d.ContainsKey("mode")) m = d["mode"] as string;
                Dictionary<string, object> t = Api.AsDict(d != null && d.ContainsKey("tun") ? d["tun"] : null);
                if (t != null && t.ContainsKey("enable")) tun = Convert.ToBoolean(t["enable"]);
            }
            catch { }
            statusMode = tun ? "TUN 接管" : (m == "global" ? "全局代理" : "规则分流");
            segGuard = true;
            hero.SetMode(tun ? 2 : (m == "global" ? 1 : 0));
            segGuard = false;
        }

        void RefreshConn()
        {
            bool port = Program.PortOpen(Program.MixedPort);
            bool sys = Program.SystemProxyEnabled();
            bool ours = Program.SystemProxyIsOurs();
            bool on = port && sys && ours;

            string chip, ctitle, csub;
            Color fore, tint;
            if (on)
            {
                chip = "已连接"; fore = Ui.Green; tint = Ui.GreenSoft;
                ctitle = "系统代理运行中";
                csub = "127.0.0.1:" + Program.MixedPort + " · " + statusMode;
            }
            else if (!port)
            {
                chip = "内核未运行"; fore = Ui.Red; tint = Ui.RedSoft;
                ctitle = "内核未运行";
                csub = "点电源按钮重新拉起内核";
            }
            else if (!sys)
            {
                chip = "已断开"; fore = Ui.Amber; tint = Ui.AmberSoft;
                ctitle = "系统代理已关闭";
                csub = "点电源按钮重新连接";
            }
            else
            {
                chip = "被占用"; fore = Ui.Amber; tint = Ui.AmberSoft;
                ctitle = "系统代理被占用";
                csub = "当前指向 " + (Program.SystemProxyServer() ?? "?");
            }

            hero.SetConn(on, ctitle, csub);
            hero.SetStatus(chip, fore, tint);

            coreDot.Color = port ? Ui.Green : Ui.Red;
            coreDot.Pulse = port;
            coreDot.Invalidate();
            coreTitle.Text = port ? "内核运行中" : "内核未运行";
        }

        void RefreshStats()
        {
            try
            {
                Dictionary<string, object> c = Api.Get("/connections");
                long dl = 0, ul = 0;
                if (c != null && c.ContainsKey("downloadTotal")) dl = Convert.ToInt64(c["downloadTotal"]);
                if (c != null && c.ContainsKey("uploadTotal")) ul = Convert.ToInt64(c["uploadTotal"]);
                IList conns = Api.AsList(c != null && c.ContainsKey("connections") ? c["connections"] : null);
                int n = conns == null ? 0 : conns.Count;

                DateTime t = DateTime.UtcNow;
                if (lastDl >= 0)
                {
                    double dt = (t - lastStatTime).TotalSeconds;
                    if (dt > 0.2)
                    {
                        spdDown = Math.Max(0, (dl - lastDl) / dt);
                        spdUp = Math.Max(0, (ul - lastUl) / dt);
                        spark.Push(spdDown, spdUp);
                    }
                }
                lastDl = dl; lastUl = ul; lastStatTime = t;
                hero.SetSpeeds(spdDown, spdUp, n);
            }
            catch
            {
                lastDl = -1; lastUl = -1;
                hero.SetSpeeds(0, 0, 0);
            }
        }

        void PickRegion(string name)
        {
            try
            {
                Dictionary<string, object> d = Api.Get("/proxies");
                Dictionary<string, object> proxies = Api.AsDict(d["proxies"]);
                Dictionary<string, object> sel = Api.AsDict(proxies[Api.SelGroup]);
                IList all = Api.AsList(sel["all"]);
                string best = null;
                foreach (object o in all)
                {
                    string nm = o as string;
                    if (nm == null) continue;
                    if (nm.IndexOf(name) >= 0 && nm.IndexOf("自动") >= 0) { best = nm; break; }
                }
                if (best != null)
                {
                    Api.Put("/proxies/" + Uri.EscapeDataString(Api.SelGroup), "{\"name\":\"" + Api.Esc(best) + "\"}");
                    Program.Log("select region " + best);
                }
            }
            catch (Exception ex) { Program.Log("region: " + ex.Message); }
            RefreshCurrent();
        }

        void RefreshCurrent()
        {
            try
            {
                Dictionary<string, object> d = Api.Get("/proxies");
                Dictionary<string, object> proxies = Api.AsDict(d["proxies"]);
                Dictionary<string, object> sel = Api.AsDict(proxies[Api.SelGroup]);
                string now = sel["now"] as string;
                string final = now;
                Dictionary<string, object> p = Api.AsDict(proxies[now]);
                string type = p.ContainsKey("type") ? p["type"] as string : "";
                if (type == "URLTest")
                {
                    final = p["now"] as string;
                    p = Api.AsDict(proxies[final]);
                }
                nodeFlag.FlagText = final;
                nodeName.Text = Api.Clean(final);
                int dl = Api.DelayOf(p);
                nodeSub.Text = "分组 " + Api.Clean(now) + (dl > 0 ? " · 延迟 " + dl + " ms" : "");
                nodeChip.Text = dl > 0 ? dl + " ms" : "--";
                nodeChip.Fore = Ui.LatencyColor(dl);
                nodeChip.Tint = Ui.LatencySoft(dl);
                nodeChip.Fit();
                nodeChip.Invalidate();

                string key = Ui.FlagKey(now);
                for (int i = 0; i < regionChips.Length; i++)
                {
                    bool a = (RegKeys[i] == key);
                    if (regionChips[i].Active != a) { regionChips[i].Active = a; regionChips[i].Invalidate(); }
                }
            }
            catch
            {
                nodeFlag.FlagText = "";
                nodeName.Text = "内核未运行";
                nodeSub.Text = "";
                nodeChip.Text = "--";
                nodeChip.Fore = Ui.Text3;
                nodeChip.Tint = Ui.Inset;
                nodeChip.Fit();
                nodeChip.Invalidate();
                for (int i = 0; i < regionChips.Length; i++)
                {
                    if (regionChips[i].Active) { regionChips[i].Active = false; regionChips[i].Invalidate(); }
                }
            }
        }

        void ReloadNodes()
        {
            try
            {
                Dictionary<string, object> d = Api.Get("/proxies");
                Dictionary<string, object> proxies = Api.AsDict(d["proxies"]);
                Dictionary<string, object> sel = Api.AsDict(proxies[Api.SelGroup]);
                IList all = Api.AsList(sel["all"]);
                string now = sel["now"] as string;
                string q = sbSearch != null ? sbSearch.Query.ToLowerInvariant() : "";

                list.BeginUpdate();
                int prevTop = 0;
                if (list.Items.Count > 0 && list.TopItem != null) prevTop = list.TopItem.Index;
                list.Items.Clear();
                foreach (object o in all)
                {
                    string name = o as string;
                    if (name == null) continue;
                    Dictionary<string, object> p = Api.AsDict(proxies[name]);
                    if (p == null) continue;
                    string clean = Api.Clean(name);
                    if (filterRegion != null && Ui.FlagKey(name) != filterRegion) continue;
                    if (q.Length > 0 && clean.ToLowerInvariant().IndexOf(q) < 0) continue;

                    string type = p.ContainsKey("type") ? p["type"] as string : "";
                    bool isGroup = (type == "URLTest" || type == "Selector");
                    int dl = Api.DelayOf(p);
                    if (delays.ContainsKey(name)) dl = delays[name];
                    string rawNow = p.ContainsKey("now") ? p["now"] as string : null;
                    if (isGroup && rawNow != null && delays.ContainsKey(rawNow)) dl = delays[rawNow];

                    ListViewItem it = new ListViewItem(clean);
                    it.SubItems.Add(dl > 0 ? dl + " ms" : "--");
                    it.SubItems.Add(isGroup ? "自动组" : ShortType(type));
                    string inner = "";
                    if (isGroup && p.ContainsKey("now")) inner = Api.Clean(p["now"] as string);
                    it.SubItems.Add(inner);
                    it.SubItems.Add(name == now ? "✓" : "");
                    it.Tag = name;
                    list.Items.Add(it);
                }
                list.EndUpdate();
                HideListScrollbar();
                list.Refresh();
                if (prevTop > 0 && list.Items.Count > 0)
                {
                    if (prevTop > list.Items.Count - 1) prevTop = list.Items.Count - 1;
                    try { list.TopItem = list.Items[prevTop]; } catch { }
                }
                SyncScroll();
            }
            catch (Exception ex) { Program.Log("nodes: " + ex.Message); }
        }

        void UseSelected()
        {
            if (list.SelectedItems.Count == 0) return;
            string name = list.SelectedItems[0].Tag as string;
            if (name == null) return;
            try
            {
                Api.Put("/proxies/" + Uri.EscapeDataString(Api.SelGroup), "{\"name\":\"" + Api.Esc(name) + "\"}");
                Program.Log("select " + name);
            }
            catch (Exception ex) { Program.Log("select: " + ex.Message); }
            ReloadNodes();
            RefreshCurrent();
        }

        void RunSpeedTest()
        {
            if (testing) return;
            testing = true;
            Text = "NanoProxy - 测速中...";
            Thread t = new Thread((ThreadStart)delegate
            {
                Dictionary<string, int> map = new Dictionary<string, int>();
                try
                {
                    Dictionary<string, object> d = Api.Get("/proxies");
                    Dictionary<string, object> proxies = Api.AsDict(d["proxies"]);
                    Dictionary<string, object> sel = Api.AsDict(proxies[Api.SelGroup]);
                    IList all = Api.AsList(sel["all"]);
                    foreach (object o in all)
                    {
                        string name = o as string;
                        if (name == null) continue;
                        Dictionary<string, object> p = Api.AsDict(proxies[name]);
                        if (p == null) continue;
                        string type = p.ContainsKey("type") ? p["type"] as string : "";
                        if (type != "URLTest") continue;
                        try
                        {
                            string path = "/group/" + Uri.EscapeDataString(name) + "/delay?url=" +
                                          Uri.EscapeDataString(Api.TestUrl) + "&timeout=4000";
                            Dictionary<string, object> res = Api.Get(path);
                            foreach (KeyValuePair<string, object> kv in res)
                            {
                                try { map[kv.Key] = Convert.ToInt32(kv.Value); }
                                catch { }
                            }
                        }
                        catch { }
                    }
                }
                catch (Exception ex) { Program.Log("speedtest: " + ex.Message); }

                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        delays = map;
                        testing = false;
                        Text = "NanoProxy";
                        ReloadNodes();
                        RefreshCurrent();
                    });
                }
                catch { testing = false; }
            });
            t.IsBackground = true;
            t.Start();
        }

        void RefreshDistribution()
        {
            try
            {
                Dictionary<string, object> d = Api.Get("/proxies");
                Dictionary<string, object> proxies = Api.AsDict(d["proxies"]);
                Dictionary<string, object> sel = Api.AsDict(proxies[Api.SelGroup]);
                IList all = Api.AsList(sel["all"]);
                int[] counts = new int[RegKeys.Length];
                foreach (object o in all)
                {
                    string nm = o as string;
                    if (nm == null) continue;
                    Dictionary<string, object> p = Api.AsDict(proxies[nm]);
                    if (p == null) continue;
                    string type = p.ContainsKey("type") ? p["type"] as string : "";
                    if (type == "URLTest" || type == "Selector") continue;
                    string k = Ui.FlagKey(nm);
                    if (k == null) continue;
                    int idx = Array.IndexOf(RegKeys, k);
                    if (idx >= 0) counts[idx]++;
                }
                int max = 1;
                int total = 0;
                for (int i = 0; i < counts.Length; i++) { if (counts[i] > max) max = counts[i]; total += counts[i]; }
                distTotal.Text = "共 " + total + " 个节点";
                for (int i = 0; i < counts.Length; i++)
                {
                    distCounts[i].Text = counts[i].ToString();
                    distMeters[i].Ratio = (double)counts[i] / max;
                    distMeters[i].Invalidate();
                }
            }
            catch { }
        }

        static string ExpireText(long expire, bool withRemain)
        {
            if (expire <= 0) return "不限时";
            DateTime dt = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(expire).ToLocalTime();
            string s = "到期 " + dt.ToString("yyyy-MM-dd");
            if (withRemain)
            {
                int days = (int)Math.Floor((dt.Date - DateTime.Now.Date).TotalDays);
                if (days >= 0) s += "（剩 " + days + " 天）";
            }
            return s;
        }

        void UpdateTraffic(long up, long down, long total, long expire)
        {
            long used = up + down;
            double ratio = total > 0 ? (double)used / total : 0;
            string usedStr = Api.Fmt(used);
            string totalStr = total > 0 ? Api.Fmt(total) : "--";
            string pct = total > 0 ? (ratio * 100).ToString("0.0") + "%" : "--";

            sBig.Text = "已用 " + usedStr;
            sPct.Text = pct;
            sExpire.Text = ExpireText(expire, false) + (total > 0 ? " · 总量 " + totalStr : "");
            sMeter.Ratio = ratio;
            sMeter.Invalidate();

            pBig.Text = "已用 " + usedStr;
            pTotal.Text = "总量 " + totalStr + " · " + pct;
            pUsed.Text = "已用 " + usedStr + " / " + totalStr;
            pExpire.Text = ExpireText(expire, true);
            pMeter.Ratio = ratio;
            pMeter.Invalidate();
        }

        void LoadTraffic()
        {
            Thread t = new Thread((ThreadStart)delegate
            {
                string info = null;
                try { info = Api.FetchSubInfo(); }
                catch (Exception ex) { Program.Log("traffic: " + ex.Message); }
                if (info == null) return;
                long up = 0, down = 0, total = 0, expire = 0;
                foreach (string part in info.Split(';'))
                {
                    string[] kv = part.Trim().Split('=');
                    if (kv.Length != 2) continue;
                    long v = 0;
                    try { v = long.Parse(kv[1].Trim()); } catch { continue; }
                    if (kv[0].Trim() == "upload") up = v;
                    else if (kv[0].Trim() == "download") down = v;
                    else if (kv[0].Trim() == "total") total = v;
                    else if (kv[0].Trim() == "expire") expire = v;
                }
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        UpdateTraffic(up, down, total, expire);
                        RefreshDistribution();
                    });
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        void OnTick()
        {
            tick++;
            RefreshConn();
            RefreshStats();
            if (tick % 2 == 0) { RefreshCurrent(); RefreshMode(); }
            if (tick % 15 == 0 && page == 1 && !testing) ReloadNodes();
            if (page == 1) SyncScroll();
            if (tick % 150 == 0) { LoadTraffic(); }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!realExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(e);
        }
    }
}
