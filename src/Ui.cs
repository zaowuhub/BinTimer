using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace BinTimer
{
    /// <summary>Photoshop 风格配色：深灰面板、深色输入框、直角边框、蓝色强调。</summary>
    internal static class Ui
    {
        public static readonly Color FormBg = Color.FromArgb(56, 56, 56);      // 窗口底
        public static readonly Color TitleBg = Color.FromArgb(42, 42, 42);     // 标题栏
        public static readonly Color Frame = Color.FromArgb(24, 24, 24);       // 外框 1px
        public static readonly Color Line = Color.FromArgb(74, 74, 74);        // 分隔线
        public static readonly Color FieldBg = Color.FromArgb(38, 38, 38);     // 输入框底
        public static readonly Color FieldBorder = Color.FromArgb(25, 25, 25);
        public static readonly Color FieldFocus = Color.FromArgb(76, 127, 199);
        public static readonly Color Text = Color.FromArgb(207, 207, 207);
        public static readonly Color TextStrong = Color.FromArgb(232, 232, 232);
        public static readonly Color TextDim = Color.FromArgb(143, 143, 143);
        public static readonly Color TextOff = Color.FromArgb(105, 105, 105);
        public static readonly Color Accent = Color.FromArgb(38, 128, 235);
        public static readonly Color AccentHover = Color.FromArgb(58, 141, 235);
        public static readonly Color AccentDown = Color.FromArgb(28, 110, 208);
        public static readonly Color BtnBg = Color.FromArgb(74, 74, 74);
        public static readonly Color BtnHover = Color.FromArgb(86, 86, 86);
        public static readonly Color BtnDown = Color.FromArgb(62, 62, 62);
        public static readonly Color BtnBorder = Color.FromArgb(35, 35, 35);
        public static readonly Color Warn = Color.FromArgb(232, 163, 61);
        public static readonly Color LinkColor = Color.FromArgb(78, 161, 255);
        public static readonly Color RowAlt = Color.FromArgb(43, 43, 43);

        // DPI：进程声明为 System DPI Aware（见 src/app.manifest），整个进程只有一个 DPI。
        // 启动时按系统 DPI 算一次 S，之后所有布局与绘制都乘它。
        // 96 DPI 下 S == 1，Px() 原样返回，界面与旧版逐像素一致。
        private static float _s = 1f;
        public static float S { get { return _s; } }

        /// <summary>按主屏 DPI 初始化缩放（在创建任何窗口之前调用一次）。</summary>
        public static void UseScreenDpi()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    UseDpi((int)Math.Round(g.DpiX));
                }
            }
            catch
            {
            }
        }

        public static void UseDpi(int dpi)
        {
            float s = (dpi <= 0 ? 96f : dpi) / 96f;
            if (s < 1f) s = 1f;                  // 低于 100% 不缩小：只会让字更难认
            if (Math.Abs(s - _s) < 0.005f) return;

            _s = s;
            F = Make(11f * _s, FontStyle.Regular);
            FBold = Make(11f * _s, FontStyle.Bold);
            FSmall = Make(10f * _s, FontStyle.Regular);
            FTitle = Make(11f * _s, FontStyle.Regular);
        }

        /// <summary>逻辑像素 → 设备像素。</summary>
        public static int Px(int v) { return (int)Math.Round(v * _s); }
        public static int Px(double v) { return (int)Math.Round(v * _s); }

        /// <summary>设备像素 → 逻辑像素（鼠标命中测试用）。</summary>
        public static int U(int v) { return _s <= 1f ? v : (int)Math.Round(v / _s); }

        public static Font F;
        public static Font FBold;
        public static Font FSmall;
        public static Font FTitle;

        static Ui()
        {
            // 字号用「像素」而不是「磅」：界面是固定像素自绘，11px ≈ 8.25pt @96DPI。
            // 用磅的话，系统缩放 150% 时字会自己放大 1.5 倍、控件盒子却还是原像素，文字会挤出去；
            // 用像素则任何 DPI 下字与框的比例都不变（代价是高缩放下界面偏小，属已知限制）。
            F = Make(11f, FontStyle.Regular);
            FBold = Make(11f, FontStyle.Bold);
            FSmall = Make(10f, FontStyle.Regular);
            FTitle = Make(11f, FontStyle.Regular);
        }

        private static Font Make(float size, FontStyle style)
        {
            try { return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Pixel); }
            catch { }
            try { return new Font("Microsoft YaHei", size, style, GraphicsUnit.Pixel); }
            catch { }
            return new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Pixel);
        }

        public static void Draw(Graphics g, string s, Font f, Color c, Rectangle r, TextFormatFlags extra)
        {
            // TextRenderer 走 GDI，不吃 Graphics 的 WorldTransform，所以矩形在这里自己乘 S
            Rectangle rr = (_s == 1f) ? r : new Rectangle(Px(r.X), Px(r.Y), Px(r.Width), Px(r.Height));
            TextRenderer.DrawText(g, s, f, rr, c,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | extra);
        }

        public static void Left(Graphics g, string s, Font f, Color c, int x, int y, int w, int h)
        {
            Draw(g, s, f, c, new Rectangle(x, y, w, h), TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        public static void Right(Graphics g, string s, Font f, Color c, int x, int y, int w, int h)
        {
            Draw(g, s, f, c, new Rectangle(x, y, w, h), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        public static void Center(Graphics g, string s, Font f, Color c, int x, int y, int w, int h)
        {
            Draw(g, s, f, c, new Rectangle(x, y, w, h),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        /// <summary>分组标题：小灰字 + 右侧一条延伸的分隔线（Photoshop 面板风格）。</summary>
        public static void SectionHeader(Graphics g, string caption, int y, int width)
        {
            const int x = 12;
            Draw(g, caption, FSmall, TextDim, new Rectangle(x, y, 200, 16),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            int tw = TextRenderer.MeasureText(g, caption, FSmall, new Size(Px(1000), Px(16)),
                TextFormatFlags.NoPadding).Width;
            using (Pen p = new Pen(Line))
            {
                g.DrawLine(p, Px(x) + tw + Px(9), Px(y) + Px(8), Px(width) - Px(12), Px(y) + Px(8));
            }
        }
    }

    /// <summary>PS 风格对话框：1px 直角边框、24px 标题栏、无图标、无阴影。</summary>
    internal class PsDialog : Form
    {
        protected readonly Panel Content;
        protected readonly PsTitleBar Bar;

        /// <summary>为 true 时表示用户点了最小化：窗口只隐藏，再次点击托盘图标恢复。</summary>
        public bool HiddenToTray { get; private set; }

        public PsDialog(string title, Size clientSize)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(Ui.Px(clientSize.Width), Ui.Px(clientSize.Height));
            BackColor = Ui.Frame;
            Padding = new Padding(Ui.Px(1));
            Font = Ui.F;
            DoubleBuffered = true;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = true;

            Content = new Panel();
            Content.Dock = DockStyle.Fill;
            Content.BackColor = Ui.FormBg;
            Controls.Add(Content);

            Bar = new PsTitleBar(title);
            Bar.SetBounds(0, 0, ClientSize.Width - Ui.Px(2), Ui.Px(PsTitleBar.BarHeight));
            Bar.CloseClicked += delegate { OnCloseClicked(); };
            Bar.MinimizeClicked += delegate { OnMinimizeClicked(); };
            Bar.LanguageClicked += delegate { OnLanguageClicked(); };
            Content.Controls.Add(Bar);
        }

        protected virtual void OnCloseClicked()
        {
            // 非模态窗口不能设置 DialogResult（会抛异常），只有模态时才写
            if (Modal) DialogResult = DialogResult.Cancel;
            Close();
        }

        /// <summary>最小化：不退出、不销毁，只是隐藏到托盘，下次点图标回来还是原样。</summary>
        protected virtual void OnMinimizeClicked()
        {
            HiddenToTray = true;
            Hide();
        }

        /// <summary>语言按钮：弹出多语言菜单，选择后写回配置并通知所有窗口换文案。</summary>
        protected virtual void OnLanguageClicked()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.BackColor = Ui.FormBg;
            menu.ForeColor = Ui.TextStrong;
            menu.ShowImageMargin = false;

            for (int i = 0; i < Lang.Codes.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem mi = new ToolStripMenuItem(Lang.Names[i]);
                mi.Checked = Lang.Code == Lang.Codes[idx];
                mi.ForeColor = Ui.TextStrong;
                mi.Click += delegate { ChooseLanguage(Lang.Codes[idx]); };
                menu.Items.Add(mi);
            }

            Control anchor = Bar.LangButton;
            Point p = anchor.PointToScreen(new Point(0, anchor.Height));
            menu.Show(p);
        }

        private void ChooseLanguage(string code)
        {
            Lang.SetAndNotify(code);
            Config.SaveLanguage(code);
            Bar.SyncLanguage();
        }

        /// <summary>从托盘恢复：把隐藏的窗口重新显示并置前。</summary>
        public void ShowFromTray()
        {
            HiddenToTray = false;
            // 用 Visible 而不是 Show()：Show() 对“已用 ShowDialog 打开、只是被 Hide 起来”的窗口会抛异常
            Visible = true;
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Lang.Changed += LangChanged;
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            Lang.Changed -= LangChanged;
            base.OnHandleDestroyed(e);
        }

        private void LangChanged(object sender, EventArgs e)
        {
            ApplyLanguage();
        }

        /// <summary>子类覆盖：用当前语言重置所有控件文案（不重建控件，不丢用户输入）。</summary>
        protected virtual void ApplyLanguage()
        {
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                OnCloseClicked();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }
    }

    /// <summary>24px 标题栏：标题文字 + 语言切换 + 最小化 + 关闭。</summary>
    internal sealed class PsTitleBar : Panel
    {
        public const int BarHeight = 24;
        private const int BtnW = 24;
        private const int LangW = 28;

        private readonly string _title;
        private readonly PsCloseButton _close;
        private readonly PsMinButton _min;
        private readonly PsLangButton _lang;

        /// <summary>供弹窗定位语言菜单用。</summary>
        public Control LangButton { get { return _lang; } }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        public event EventHandler CloseClicked;
        public event EventHandler MinimizeClicked;
        public event EventHandler LanguageClicked;

        public PsTitleBar(string title)
        {
            _title = title;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            BackColor = Ui.TitleBg;
            Height = BarHeight;

            _lang = new PsLangButton();
            _lang.Click += delegate { if (LanguageClicked != null) LanguageClicked(this, EventArgs.Empty); };
            Controls.Add(_lang);
            SyncLanguage();

            _min = new PsMinButton();
            _min.Click += delegate { if (MinimizeClicked != null) MinimizeClicked(this, EventArgs.Empty); };
            Controls.Add(_min);

            _close = new PsCloseButton();
            _close.Click += delegate { if (CloseClicked != null) CloseClicked(this, EventArgs.Empty); };
            Controls.Add(_close);

            LayoutButtons();
        }

        /// <summary>语言按钮文字（EN / 中）跟着当前语言走。</summary>
        public void SyncLanguage()
        {
            if (_lang == null) return;
            _lang.Text = Lang.SwitchLabel;
            _lang.Tip = Lang.T("barLangTip");
            _lang.Invalidate();
        }

        private void LayoutButtons()
        {
            if (_close == null) return;
            int w = Width;
            int bw = Ui.Px(BtnW), lw = Ui.Px(LangW), bh = Height;
            _close.SetBounds(w - bw, 0, bw, bh);
            _min.SetBounds(w - bw * 2, 0, bw, bh);
            _lang.SetBounds(w - bw * 2 - lw, 0, lw, bh);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutButtons();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                Form f = FindForm();
                if (f != null) SendMessage(f.Handle, 0xA1, 0x2, 0);
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (SolidBrush b = new SolidBrush(Ui.TitleBg)) g.FillRectangle(b, ClientRectangle);
            using (Pen p = new Pen(Ui.Frame))
            {
                g.DrawLine(p, 0, Height - 1, Width, Height - 1);
            }
            int textRight = Ui.U(Width) - BtnW * 2 - LangW - 8;
            Ui.Left(g, _title, Ui.FTitle, Ui.Text, 9, 0, textRight - 9, Ui.U(Height));
        }
    }

    /// <summary>标题栏最小化按钮：一条横线，悬停浅底。</summary>
    internal sealed class PsMinButton : Control
    {
        private bool _hover;

        public PsMinButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Default;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (_hover)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(62, 62, 62)))
                    g.FillRectangle(b, ClientRectangle);
            }
            int cy = Height / 2;
            int half = Ui.Px(4), dy = Ui.Px(1);
            using (Pen p = new Pen(_hover ? Color.White : Color.FromArgb(190, 190, 190), 1.3f * Ui.S))
            {
                g.DrawLine(p, Width / 2 - half, cy + dy, Width / 2 + half, cy + dy);
            }
        }
    }

    /// <summary>标题栏语言按钮：显示 EN / 中，悬停浅底。</summary>
    internal sealed class PsLangButton : Control
    {
        private bool _hover;
        public string Tip = "";

        public PsLangButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Text = "EN";
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (_hover)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(62, 62, 62)))
                    g.FillRectangle(b, ClientRectangle);
            }
            Ui.Center(g, Text, Ui.FSmall, _hover ? Ui.TextStrong : Ui.TextDim, 0, 0, Ui.U(Width), Ui.U(Height));
        }
    }


    /// <summary>标题栏关闭按钮：× ，悬停红底。</summary>
    internal sealed class PsCloseButton : Control
    {
        private bool _hover;

        public PsCloseButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Default;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            if (_hover)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(196, 43, 28)))
                    g.FillRectangle(b, ClientRectangle);
            }
            int cx = Width / 2, cy = Height / 2 - (Height % 2 == 0 ? 1 : 0), r = Ui.Px(4);
            using (Pen p = new Pen(_hover ? Color.White : Color.FromArgb(190, 190, 190), 1.3f * Ui.S))
            {
                g.DrawLine(p, cx - r, cy - r, cx + r, cy + r);
                g.DrawLine(p, cx - r, cy + r, cx + r, cy - r);
            }
        }
    }

    /// <summary>PS 风格复选框：13×13 方框 + 文字。</summary>
    internal sealed class PsCheck : Control
    {
        private bool _checked;
        private bool _hover;
        private bool _focus;

        public event EventHandler CheckedChanged;

        public PsCheck()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.Selectable | ControlStyles.StandardClick, true);
            BackColor = Color.Transparent;
            Height = Ui.Px(20);
            Width = Ui.Px(120);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Focus();
            Checked = !Checked;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) { Checked = !Checked; e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { _focus = true; Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { _focus = false; Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int box = Ui.Px(13);
            int top = (Height - box) / 2;
            Rectangle r = new Rectangle(0, top, box, box);

            using (SolidBrush b = new SolidBrush(_checked ? Ui.Accent : Ui.FieldBg))
                g.FillRectangle(b, r);
            using (Pen p = new Pen(_checked ? Ui.AccentDown : (_hover ? Color.FromArgb(120, 120, 120) : Color.FromArgb(90, 90, 90))))
                g.DrawRectangle(p, r);

            if (_checked)
            {
                using (Pen p = new Pen(Color.White, 1.6f * Ui.S))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLines(p, new Point[] {
                        new Point(r.X + Ui.Px(3), r.Y + Ui.Px(6)),
                        new Point(r.X + Ui.Px(5), r.Y + Ui.Px(9)),
                        new Point(r.X + Ui.Px(10), r.Y + Ui.Px(3))
                    });
                }
            }
            else if (_focus)
            {
                using (Pen p = new Pen(Color.FromArgb(90, Ui.FieldFocus)))
                    g.DrawRectangle(p, r.X - 1, r.Y - 1, r.Width + 1, r.Height + 1);
            }

            Color tc = Enabled ? Ui.Text : Ui.TextOff;
            int boxL = Ui.U(box);
            Ui.Left(g, Text, Ui.F, tc, boxL + 7, 0, Ui.U(Width) - boxL - 7, Ui.U(Height));
        }
    }

    /// <summary>深色数字输入框，右侧上下步进。</summary>
    internal sealed class PsNum : Control
    {
        private readonly TextBox _tb;
        private decimal _min = 1m, _max = 1000000m, _step = 1m;
        private int _decimals;
        private bool _focus, _hotUp, _hotDown;

        public event EventHandler ValueChanged;

        public PsNum()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.Selectable, true);
            Size = new Size(92, 22);
            BackColor = Color.Transparent;

            _tb = new TextBox();
            _tb.BorderStyle = BorderStyle.None;
            _tb.Font = Ui.F;
            _tb.BackColor = Ui.FieldBg;
            _tb.ForeColor = Ui.TextStrong;
            _tb.TextAlign = HorizontalAlignment.Left;
            _tb.Text = "1";
            _tb.GotFocus += delegate { _focus = true; Invalidate(); };
            _tb.LostFocus += delegate { _focus = false; Commit(); Invalidate(); };
            _tb.KeyPress += TbKeyPress;
            _tb.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Up) { Bump(1); e.Handled = true; }
                else if (e.KeyCode == Keys.Down) { Bump(-1); e.Handled = true; }
            };
            Controls.Add(_tb);
        }

        public decimal Minimum { get { return _min; } set { _min = value; } }
        public decimal Maximum { get { return _max; } set { _max = value; } }
        public decimal Step { get { return _step; } set { _step = value; } }
        public int DecimalPlaces { get { return _decimals; } set { _decimals = value; } }

        public decimal Value
        {
            get
            {
                decimal v;
                if (decimal.TryParse(_tb.Text.Trim(), out v)) return Clamp(v);
                return _min;
            }
            set
            {
                _tb.Text = Clamp(value).ToString(_decimals > 0 ? "0." + new string('0', _decimals) : "0");
                Invalidate();
            }
        }

        public new bool Enabled
        {
            get { return base.Enabled; }
            set
            {
                base.Enabled = value;
                _tb.Enabled = value;
                _tb.ForeColor = value ? Ui.TextStrong : Ui.TextOff;
                Invalidate();
            }
        }

        private decimal Clamp(decimal v)
        {
            if (v < _min) return _min;
            if (v > _max) return _max;
            return v;
        }

        private void TbKeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar)) return;
            if (char.IsDigit(e.KeyChar)) return;
            if (_decimals > 0 && e.KeyChar == '.' && _tb.Text.IndexOf('.') < 0) return;
            e.Handled = true;
        }

        private void Commit()
        {
            decimal v;
            if (!decimal.TryParse(_tb.Text.Trim(), out v)) v = _min;
            v = Clamp(v);
            _tb.Text = v.ToString(_decimals > 0 ? "0." + new string('0', _decimals) : "0");
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }

        private void Bump(int dir)
        {
            Value = Clamp(Value + _step * dir);
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }

        private static int StepperW { get { return Ui.Px(13); } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.X >= Width - StepperW) Bump(e.Y < Height / 2 ? 1 : -1);
            else _tb.Focus();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool up = e.X >= Width - StepperW && e.Y < Height / 2;
            bool down = e.X >= Width - StepperW && e.Y >= Height / 2;
            if (up != _hotUp || down != _hotDown)
            {
                _hotUp = up; _hotDown = down;
                Cursor = e.X >= Width - StepperW ? Cursors.Hand : Cursors.IBeam;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hotUp = _hotDown = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (Enabled) Bump(e.Delta > 0 ? 1 : -1);
            base.OnMouseWheel(e);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_tb == null) return;
            int w = Width - Ui.Px(8) - StepperW;
            if (w < Ui.Px(16)) w = Ui.Px(16);
            _tb.SetBounds(Ui.Px(5), Math.Max(1, (Height - _tb.PreferredHeight) / 2 + 1), w, _tb.PreferredHeight);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle box = new Rectangle(0, 0, Width, Height);
            using (SolidBrush b = new SolidBrush(Enabled ? Ui.FieldBg : Color.FromArgb(44, 44, 44)))
                g.FillRectangle(b, box);
            using (Pen p = new Pen(_focus && Enabled ? Ui.FieldFocus : Ui.FieldBorder))
                g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);

            if (!Enabled) return;

            int sx = Width - StepperW;
            using (Pen sep = new Pen(Color.FromArgb(58, 58, 58)))
            {
                g.DrawLine(sep, sx, Ui.Px(1), sx, Height - Ui.Px(2));
                g.DrawLine(sep, sx + Ui.Px(1), Height / 2, Width - Ui.Px(2), Height / 2);
            }
            DrawChevron(g, sx + StepperW / 2, Height / 4, true, _hotUp ? Ui.TextStrong : Color.FromArgb(150, 150, 150));
            DrawChevron(g, sx + StepperW / 2, Height * 3 / 4, false, _hotDown ? Ui.TextStrong : Color.FromArgb(150, 150, 150));
        }

        private static void DrawChevron(Graphics g, int cx, int cy, bool up, Color c)
        {
            using (Pen p = new Pen(c, 1.3f * Ui.S))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                if (up)
                {
                    g.DrawLine(p, cx - Ui.Px(3), cy + Ui.Px(2), cx, cy - Ui.Px(1));
                    g.DrawLine(p, cx, cy - Ui.Px(1), cx + Ui.Px(3), cy + Ui.Px(2));
                }
                else
                {
                    g.DrawLine(p, cx - Ui.Px(3), cy - Ui.Px(2), cx, cy + Ui.Px(1));
                    g.DrawLine(p, cx, cy + Ui.Px(1), cx + Ui.Px(3), cy - Ui.Px(2));
                }
            }
        }
    }

    /// <summary>PS 风格分段按钮（MB / GB）。</summary>
    internal sealed class PsSeg : Control
    {
        private readonly string[] _items;
        private int _sel, _hot = -1;

        public event EventHandler SelectedIndexChanged;

        public PsSeg(params string[] items)
        {
            _items = items;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Height = Ui.Px(22);
            Width = Ui.Px(84);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public int SelectedIndex
        {
            get { return _sel; }
            set
            {
                if (value < 0 || value >= _items.Length || value == _sel) return;
                _sel = value;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        private int Hit(int x)
        {
            int w = Width / _items.Length;
            int i = x / Math.Max(1, w);
            if (i < 0) i = 0;
            if (i >= _items.Length) i = _items.Length - 1;
            return i;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled) return;
            Focus();
            SelectedIndex = Hit(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!Enabled) return;
            int i = Hit(e.X);
            if (i != _hot) { _hot = i; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _hot = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int segW = Width / _items.Length;
            for (int i = 0; i < _items.Length; i++)
            {
                Rectangle r = new Rectangle(i * segW, 0, segW, Height);
                bool sel = i == _sel && Enabled;
                Color bg = sel ? Ui.Accent : (i == _hot && Enabled ? Ui.BtnHover : Ui.BtnBg);
                if (!Enabled) bg = Color.FromArgb(44, 44, 44);
                using (SolidBrush b = new SolidBrush(bg)) g.FillRectangle(b, r);
                using (Pen p = new Pen(Enabled ? Ui.BtnBorder : Color.FromArgb(52, 52, 52)))
                    g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
                Ui.Center(g, _items[i], Ui.F, Enabled ? (sel ? Color.White : Ui.Text) : Ui.TextOff,
                    Ui.U(r.X), Ui.U(r.Y), Ui.U(r.Width), Ui.U(r.Height));
            }
        }
    }

    /// <summary>PS 风格按钮。</summary>
    internal sealed class PsBtn : Control
    {
        private bool _hover, _down;
        public bool Primary { get; set; }

        public PsBtn()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Size = new Size(Ui.Px(80), Ui.Px(26));
            Font = Ui.F;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Focus(); Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color bg, bd, fg = Ui.Text;

            if (!Enabled)
            {
                bg = Color.FromArgb(48, 48, 48);
                bd = Color.FromArgb(40, 40, 40);
                fg = Ui.TextOff;
            }
            else if (Primary)
            {
                bg = _down ? Ui.AccentDown : (_hover ? Ui.AccentHover : Ui.Accent);
                bd = Color.FromArgb(22, 92, 175);
                fg = Color.White;
            }
            else
            {
                bg = _down ? Ui.BtnDown : (_hover ? Ui.BtnHover : Ui.BtnBg);
                bd = Ui.BtnBorder;
            }

            using (SolidBrush b = new SolidBrush(bg)) g.FillRectangle(b, 0, 0, Width, Height);
            using (Pen p = new Pen(bd)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            Ui.Center(g, Text, Font, fg, 0, 0, Ui.U(Width), Ui.U(Height));
        }
    }

    /// <summary>PS 风格文字链接。</summary>
    internal sealed class PsLink : Control
    {
        private bool _hover;

        public PsLink()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = Ui.Px(18);
            Width = Ui.Px(80);
            Font = Ui.FSmall;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color c = _hover ? Color.FromArgb(120, 185, 255) : Ui.LinkColor;
            Ui.Right(g, Text, Font, c, 0, 0, Ui.U(Width), Ui.U(Height));
            if (_hover)
            {
                int w = TextRenderer.MeasureText(g, Text, Font, new Size(Ui.Px(2000), Height), TextFormatFlags.NoPadding).Width;
                using (Pen p = new Pen(c))
                    g.DrawLine(p, Width - w, Height - Ui.Px(4), Width - 1, Height - Ui.Px(4));
            }
        }
    }

    /// <summary>深色托盘菜单渲染。</summary>
    internal sealed class MenuRenderer : ToolStripProfessionalRenderer
    {
        public MenuRenderer() : base(new C()) { RoundedEdges = false; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Color.FromArgb(45, 45, 45)))
                e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen p = new Pen(Ui.Frame))
                e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(62, 62, 62)))
                e.Graphics.FillRectangle(b, new Rectangle(2, 0, e.Item.Width - 4, e.Item.Height));
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (!e.Item.Enabled) e.TextColor = Ui.TextOff;
            else e.TextColor = e.Item.Selected ? Color.White : Ui.Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            Rectangle r = e.Item.ContentRectangle;
            using (Pen p = new Pen(Ui.Line))
                e.Graphics.DrawLine(p, r.Left + 6, r.Height / 2, r.Right - 6, r.Height / 2);
        }

        private sealed class C : ProfessionalColorTable
        {
            public override Color MenuBorder { get { return Ui.Frame; } }
            public override Color MenuItemBorder { get { return Color.Transparent; } }
            public override Color MenuItemSelected { get { return Color.FromArgb(62, 62, 62); } }
            public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(62, 62, 62); } }
            public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(62, 62, 62); } }
            public override Color MenuItemPressedGradientBegin { get { return Color.FromArgb(62, 62, 62); } }
            public override Color MenuItemPressedGradientEnd { get { return Color.FromArgb(62, 62, 62); } }
            public override Color ToolStripDropDownBackground { get { return Color.FromArgb(45, 45, 45); } }
            public override Color ImageMarginGradientBegin { get { return Color.FromArgb(45, 45, 45); } }
            public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(45, 45, 45); } }
            public override Color ImageMarginGradientEnd { get { return Color.FromArgb(45, 45, 45); } }
            public override Color SeparatorDark { get { return Ui.Line; } }
            public override Color SeparatorLight { get { return Ui.Line; } }
        }
    }

    internal static class AppRes
    {
        private static Icon _normal;
        private static Icon _alert;
        private static Icon _window;

        public static Icon Icon(string name)
        {
            return Icon(name, SystemInformation.SmallIconSize.Width);
        }

        public static Icon Icon(string name, int size)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream(name))
                {
                    if (s != null) return new Icon(s, size, size);
                }
            }
            catch { }
            return null;
        }

        /// <summary>32px 版本，给窗口/任务栏按钮用（16px 的给任务栏会糊）。</summary>
        public static Icon Window
        {
            get
            {
                if (_window == null) _window = Icon("BinTimer.IconNormal", 32) ?? Normal;
                return _window;
            }
        }

        public static Icon Normal
        {
            get
            {
                if (_normal == null) _normal = Icon("BinTimer.IconNormal") ?? SystemIcons.Application;
                return _normal;
            }
        }

        public static Icon Alert
        {
            get
            {
                if (_alert == null) _alert = Icon("BinTimer.IconAlert") ?? SystemIcons.Warning;
                return _alert;
            }
        }
    }
}
