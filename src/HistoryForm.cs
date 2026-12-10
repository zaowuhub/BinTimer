using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace BinTimer
{
    /// <summary>清理记录窗口（深色 PS 风格，自绘列表，无系统滚动条）。</summary>
    internal sealed class HistoryForm : PsDialog
    {
        private readonly HistoryList _list;
        private readonly Label _summary;
        private readonly Label _empty;
        private readonly PsLink _clear;
        private readonly PsBtn _btnClose;

        public HistoryForm()
            : base("BinTimer", new Size(420, 420))
        {
            ShowInTaskbar = false;
            Icon = AppRes.Window;

            _summary = new Label();
            _summary.Font = Ui.FSmall;
            _summary.ForeColor = Ui.TextDim;
            _summary.BackColor = Color.Transparent;
            _summary.AutoSize = false;
            _summary.TextAlign = ContentAlignment.MiddleLeft;
            _summary.SetBounds(16, 24, 290, 32);
            Content.Controls.Add(_summary);

            _clear = new PsLink();
            _clear.SetBounds(330, 33, 72, 18);
            _clear.Click += ClearClick;
            Content.Controls.Add(_clear);

            _list = new HistoryList();
            _list.SetBounds(0, 57, 418, 308);
            Content.Controls.Add(_list);

            _empty = new Label();
            _empty.Font = Ui.F;
            _empty.ForeColor = Ui.TextOff;
            _empty.BackColor = Color.Transparent;
            _empty.AutoSize = false;
            _empty.TextAlign = ContentAlignment.MiddleCenter;
            _empty.SetBounds(0, 200, 418, 24);
            Content.Controls.Add(_empty);
            _empty.BringToFront();

            _btnClose = new PsBtn();
            _btnClose.SetBounds(330, 380, 72, 26);
            _btnClose.Click += delegate { Close(); };
            Content.Controls.Add(_btnClose);

            Content.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen p = new Pen(Ui.Line))
                {
                    e.Graphics.DrawLine(p, 0, 56, Content.Width, 56);
                    e.Graphics.DrawLine(p, 0, 365, Content.Width, 365);
                }
            };

            ApplyLanguage();
            Reload();
        }

        protected override void ApplyLanguage()
        {
            Text = Lang.T("hisTitle");
            _clear.Text = Lang.T("hisClear");
            _empty.Text = Lang.T("hisEmpty");
            _btnClose.Text = Lang.T("hisClose");
            Bar.SyncLanguage();
            Reload();
        }

        private void Reload()
        {
            List<History.Entry> items = History.Load(500);
            long freed = 0, removed = 0;
            foreach (History.Entry e in items)
            {
                freed += e.Freed;
                removed += e.Count;
            }

            _summary.Text = items.Count == 0
                ? Lang.T("hisSumNone")
                : Lang.F("hisSum", items.Count, RecycleBin.FormatSize(freed), RecycleBin.FormatCount(removed));

            _clear.Visible = items.Count > 0;
            _empty.Visible = items.Count == 0;
            _list.SetItems(items);
        }

        private void ClearClick(object sender, EventArgs e)
        {
            DialogResult r = MessageBox.Show(this,
                Lang.T("hisClearConfirm"),
                Lang.T("hisTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
            if (r != DialogResult.OK) return;

            History.Clear();
            Reload();
        }

        /// <summary>自绘记录列表：纯绘制、无子控件、无系统滚动条。</summary>
        private sealed class HistoryList : Control
        {
            private const int RowH = 44;
            private List<History.Entry> _items = new List<History.Entry>();
            private int _scroll;

            public HistoryList()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                         ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                BackColor = Ui.FieldBg;
            }

            public void SetItems(List<History.Entry> items)
            {
                _items = items ?? new List<History.Entry>();
                _scroll = 0;
                Invalidate();
            }

            private int MaxScroll
            {
                get { return Math.Max(0, _items.Count - Math.Max(1, Height / RowH)); }
            }

            protected override void OnMouseWheel(MouseEventArgs e)
            {
                int next = _scroll + (e.Delta > 0 ? -1 : 1) * 2;
                if (next < 0) next = 0;
                if (next > MaxScroll) next = MaxScroll;
                if (next != _scroll) { _scroll = next; Invalidate(); }
                base.OnMouseWheel(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.Clear(Ui.FieldBg);

                int visible = Math.Max(1, Height / RowH);
                using (Pen hair = new Pen(Ui.Line))
                {
                    for (int i = 0; i < visible; i++)
                    {
                        int idx = _scroll + i;
                        if (idx >= _items.Count) break;

                        History.Entry it = _items[idx];
                        int y = i * RowH;
                        if (i % 2 == 1)
                        {
                            using (SolidBrush b = new SolidBrush(Ui.RowAlt))
                                g.FillRectangle(b, 0, y, Width, RowH);
                        }

                        Ui.Left(g, it.Time.ToString("yyyy-MM-dd HH:mm"), Ui.F, Ui.TextStrong, 16, y + 6, 160, 17);

                        bool blocked = History.IsBlocked(it);
                        Color rc = blocked ? Ui.Warn : (it.Manual ? Ui.LinkColor : Ui.TextDim);
                        Ui.Right(g, History.Describe(it), Ui.FSmall, rc, Width - 246, y + 7, 230, 16);

                        string detail = Lang.F("hisFreed", RecycleBin.FormatSize(it.Freed), RecycleBin.FormatCount(it.Count));
                        if (it.Kept > 0) detail += Lang.F("hisKept", it.Kept);
                        if (it.Remaining > 0) detail += Lang.F("hisLeft", RecycleBin.FormatCount(it.Remaining));
                        Ui.Left(g, detail, Ui.FSmall, Ui.TextDim, 16, y + 23, Width - 32, 16);

                        g.DrawLine(hair, 16, y + RowH - 1, Width - 16, y + RowH - 1);
                    }
                }

                if (MaxScroll > 0)
                {
                    int visibleRows = Math.Max(1, Height / RowH);
                    int thumbH = Math.Max(24, Height * visibleRows / _items.Count);
                    int top = (Height - thumbH) * _scroll / MaxScroll;
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(105, 105, 105)))
                        g.FillRectangle(b, Width - 5, top, 3, thumbH);
                }
            }

        }
    }
}
