using System;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace BinTimer
{
    /// <summary>
    /// 设置窗口：Photoshop 风格深灰面板，1px 直角边框，标题栏 24px。
    /// 288px 窄面板，三条规则共用一套列网格：
    /// 文字列 x=12 · 数字列 x=136 w=64 · 单位列 x=204 w=68，
    /// 所有数字框右边缘严格对齐在同一条竖线上。
    /// </summary>
    internal sealed class SettingsForm : PsDialog
    {
        // 统一列网格
        private const int ColText = 12;       // 规则文字起点
        private const int ColNum = 136;       // 数字框左边缘
        private const int NumW = 64;          // 数字框宽度（右边缘 200）
        private const int ColUnit = 204;      // 单位文字左边缘
        private const int UnitW = 68;         // 单位区宽度（右边缘 272）
        private const int RowH = 28;          // 行距

        private readonly Config _cfg;

        private readonly PsCheck _cbSize;
        private readonly PsNum _numSize;
        private readonly PsSeg _segUnit;

        private readonly PsCheck _cbCount;
        private readonly PsNum _numCount;
        private readonly Label _unitCount;

        private readonly PsCheck _cbTime;
        private readonly PsNum _numHours;
        private readonly Label _unitHours;

        private readonly PsNum _numInterval;
        private readonly PsCheck _cbNotify;
        private readonly PsCheck _cbStartup;
        private readonly PsCheck _cbSystem;
        private readonly PsCheck _cbKeep;
        private readonly PsNum _numKeep;
        private readonly Label _unitKeep;

        private readonly Label _lblInt;
        private readonly Label _unitSec;
        private readonly Label _hintSys;
        private readonly PsLink _lnkHistory;
        private readonly Label _lblNow;
        private readonly Label _lblFooter;
        private readonly PsBtn _btnClean;
        private readonly PsBtn _btnCancel;
        private readonly PsBtn _btnSave;

        private readonly ToolTip _tip = new ToolTip();

        private bool _cleaning;
        private long _sizeBefore;
        private long _countBefore;

        /// <summary>点过“保存”后为 true；窗口改成非模态显示后，靠它判断要不要应用新配置。</summary>
        public bool Saved { get; private set; }

        public SettingsForm(Config cfg)
            : base("BinTimer", new Size(288, 356))
        {
            _cfg = cfg;
            Icon = AppRes.Window;

            // ---------- 状态行 ----------
            _lblNow = new Label();
            _lblNow.Font = Ui.F;
            _lblNow.ForeColor = Ui.TextDim;
            _lblNow.BackColor = Color.Transparent;
            _lblNow.AutoSize = false;
            _lblNow.TextAlign = ContentAlignment.MiddleLeft;
            _lblNow.SetBounds(12, 26, 178, 20);
            Content.Controls.Add(_lblNow);

            _lnkHistory = new PsLink();
            _lnkHistory.SetBounds(188, 27, 86, 18);
            _lnkHistory.Click += delegate
            {
                using (HistoryForm h = new HistoryForm())
                {
                    h.ShowDialog(this);
                }
                ShowInfo();
            };
            Content.Controls.Add(_lnkHistory);

            // ---------- 自动清理（三条规则，同一列网格） ----------
            _cbSize = MakeCheck(ColText, 73, 118);
            _numSize = MakeNum(72, 1m, 1024000m, 100m, 0, 1m);
            _segUnit = new PsSeg("MB", "GB");
            _segUnit.SetBounds(ColUnit, 72, 70, 22);
            Content.Controls.Add(_segUnit);

            _cbCount = MakeCheck(ColText, 101, 118);
            _numCount = MakeNum(100, 1m, 10000000m, 100m, 0, 1000m);
            _unitCount = MakeUnit(ColUnit, 100, UnitW);

            _cbTime = MakeCheck(ColText, 129, 118);
            _numHours = MakeNum(128, 1m, 8760m, 1m, 0, 168m);
            _unitHours = MakeUnit(ColUnit, 128, UnitW);

            // ---------- 选项 ----------
            _cbNotify = MakeCheck(ColText, 175, 190);
            _cbStartup = MakeCheck(ColText, 197, 190);
            _cbSystem = MakeCheck(ColText, 219, 190);
            _cbSystem.CheckedChanged += delegate { ShowInfo(); };

            _hintSys = new Label();
            _hintSys.Font = Ui.FSmall;
            _hintSys.ForeColor = Ui.TextOff;
            _hintSys.BackColor = Color.Transparent;
            _hintSys.AutoSize = false;
            _hintSys.TextAlign = ContentAlignment.MiddleRight;
            _hintSys.SetBounds(214, 220, 60, 20);
            Content.Controls.Add(_hintSys);

            // 防误删：最近删除的文件先留着（同样走数字列 + 单位列）
            _cbKeep = MakeCheck(ColText, 241, 118);
            _numKeep = MakeNum(240, 1m, 720m, 1m, 0, 2m);
            _unitKeep = MakeUnit(ColUnit, 240, UnitW);

            _lblInt = new Label();
            _lblInt.Font = Ui.F;
            _lblInt.ForeColor = Ui.Text;
            _lblInt.BackColor = Color.Transparent;
            _lblInt.AutoSize = false;
            _lblInt.TextAlign = ContentAlignment.MiddleLeft;
            _lblInt.SetBounds(32, 264, 100, 20);
            Content.Controls.Add(_lblInt);

            _numInterval = MakeNum(263, 5m, 3600m, 5m, 0, 60m);
            _unitSec = MakeUnit(ColUnit, 263, UnitW);

            _tip.AutoPopDelay = 12000;

            // ---------- 底部 ----------
            _lblFooter = new Label();
            _lblFooter.Font = Ui.FSmall;
            _lblFooter.ForeColor = Ui.TextDim;
            _lblFooter.BackColor = Color.Transparent;
            _lblFooter.AutoSize = false;
            _lblFooter.TextAlign = ContentAlignment.MiddleLeft;
            _lblFooter.SetBounds(12, 292, 262, 18);
            Content.Controls.Add(_lblFooter);

            _btnClean = new PsBtn();
            _btnClean.SetBounds(12, 318, 84, 26);
            _btnClean.Click += BtnClean_Click;
            Content.Controls.Add(_btnClean);

            _btnCancel = new PsBtn();
            _btnCancel.SetBounds(110, 318, 76, 26);
            _btnCancel.Click += delegate { Close(); };
            Content.Controls.Add(_btnCancel);

            _btnSave = new PsBtn();
            _btnSave.Primary = true;
            _btnSave.SetBounds(196, 318, 78, 26);
            _btnSave.Click += BtnSave_Click;
            Content.Controls.Add(_btnSave);

            Content.Paint += ContentPaint;

            _cbSize.CheckedChanged += delegate { SyncEnabled(); };
            _cbCount.CheckedChanged += delegate { SyncEnabled(); };
            _cbTime.CheckedChanged += delegate { SyncEnabled(); };

            ApplyLanguage();
            LoadFromConfig();
            ShowInfo();
            SyncEnabled();
        }

        // ---------------- 控件工厂 ----------------

        private PsCheck MakeCheck(int x, int y, int w)
        {
            PsCheck c = new PsCheck();
            c.SetBounds(x, y, w, 20);
            Content.Controls.Add(c);
            return c;
        }

        private Label MakeUnit(int x, int y, int w)
        {
            Label l = new Label();
            l.Font = Ui.F;
            l.ForeColor = Ui.TextDim;
            l.BackColor = Color.Transparent;
            l.AutoSize = false;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.SetBounds(x, y, w, 22);
            Content.Controls.Add(l);
            return l;
        }

        /// <summary>数字框统一落在 ColNum / NumW 这一列，y 与同行文字框保持 1px 内差。</summary>
        private PsNum MakeNum(int y, decimal min, decimal max, decimal step, int decimals, decimal value)
        {
            PsNum n = new PsNum();
            n.SetBounds(ColNum, y, NumW, 22);
            n.Minimum = min;
            n.Maximum = max;
            n.Step = step;
            n.DecimalPlaces = decimals;
            n.Value = value;
            Content.Controls.Add(n);
            return n;
        }

        private void ContentPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Ui.SectionHeader(g, Lang.T("secAuto"), 54, Content.Width);
            Ui.SectionHeader(g, Lang.T("secOpt"), 158, Content.Width);
            using (Pen p = new Pen(Ui.Line))
            {
                g.DrawLine(p, 0, 50, Content.Width, 50);
                g.DrawLine(p, 0, 290, Content.Width, 290);
            }
            using (Pen p = new Pen(Ui.Frame))
            {
                g.DrawLine(p, 0, 154, Content.Width, 154);
            }
        }

        // ---------------- 语言 ----------------

        protected override void ApplyLanguage()
        {
            _lnkHistory.Text = Lang.T("lnkHistory");

            _cbSize.Text = Lang.T("ruleSize");
            _cbCount.Text = Lang.T("ruleCount");
            _cbTime.Text = Lang.T("ruleTime");
            _unitCount.Text = Lang.T("unitItems");
            _unitHours.Text = Lang.T("unitHours");

            _cbNotify.Text = Lang.T("optNotify");
            _cbStartup.Text = Lang.T("optStartup");
            _cbSystem.Text = Lang.T("optSystem");
            _hintSys.Text = Lang.T("hintUac");

            _cbKeep.Text = Lang.T("keepLabel");
            _unitKeep.Text = Lang.T("keepUnit");
            _lblInt.Text = Lang.T("intLabel");
            _unitSec.Text = Lang.T("unitSec");

            _btnClean.Text = _cleaning ? Lang.T("btnCleaning") : Lang.T("btnCleanNow");
            _btnCancel.Text = Lang.T("btnCancel");
            _btnSave.Text = Lang.T("btnSave");

            _tip.SetToolTip(_cbSystem, Lang.IsEn
                ? "Clean with SYSTEM privileges: an elevated child process registers a one-shot SYSTEM scheduled task to do the deleting.\r\nUse this when a security tool blocks a normal process from emptying the recycle bin.\r\nEach clean then asks for one UAC confirmation."
                : "以 SYSTEM 权限执行清理：由管理员子进程注册一次性 SYSTEM 计划任务来完成删除。\r\n用于安全软件（360 等）拦截普通进程删除回收站的情况。\r\n开启后每次清理都会弹出一次管理员授权（UAC）。");
            _tip.SetToolTip(_cbKeep, Lang.IsEn
                ? "Protect recently deleted files: items deleted within this window are skipped, so an accidental delete can still be undone.\r\n0 or unchecked means no protection (everything goes)."
                : "保护最近删除的文件：这段时间内删除的条目会被跳过，避免刚误删就再也找不回来。\r\n设为 0 或取消勾选即为不保护（一次全清）。");

            Bar.SyncLanguage();
            Content.Invalidate(true);
            ShowInfo();
        }

        // ---------------- 状态同步 ----------------

        private void LoadFromConfig()
        {
            _cbSize.Checked = _cfg.RuleSize;
            if (_cfg.SizeMB >= 1024)
            {
                _segUnit.SelectedIndex = 1;
                _numSize.Step = 1m;
                _numSize.Value = Clamp((decimal)(_cfg.SizeMB / 1024d), 1m, 1024000m);
            }
            else
            {
                _segUnit.SelectedIndex = 0;
                _numSize.Step = 100m;
                _numSize.Value = Clamp((decimal)_cfg.SizeMB, 1m, 1024000m);
            }

            _segUnit.SelectedIndexChanged += delegate
            {
                _numSize.Step = _segUnit.SelectedIndex == 1 ? 1m : 100m;
                if (_segUnit.SelectedIndex == 1 && _numSize.Value < 1m) _numSize.Value = 1m;
            };

            _cbCount.Checked = _cfg.RuleCount;
            _numCount.Value = Clamp(_cfg.Count, 1m, 10000000m);

            _cbTime.Checked = _cfg.RuleTime;
            _numHours.Value = Clamp((decimal)_cfg.Hours, 1m, 8760m);

            _numInterval.Value = Clamp(_cfg.CheckIntervalSec, 5m, 3600m);
            _cbNotify.Checked = _cfg.Notify;
            _cbSystem.Checked = _cfg.SystemMode;
            _cbKeep.Checked = _cfg.KeepRecent;
            _numKeep.Value = Clamp((decimal)_cfg.KeepHours, 1m, 720m);
            _cbKeep.CheckedChanged += delegate { SyncEnabled(); };
            _cbStartup.Checked = AutoStart.IsEnabled();
        }

        private void SyncEnabled()
        {
            _numSize.Enabled = _cbSize.Checked;
            _segUnit.Enabled = _cbSize.Checked;
            _numCount.Enabled = _cbCount.Checked;
            _numHours.Enabled = _cbTime.Checked;
            _numKeep.Enabled = _cbKeep.Checked;
        }

        private void ShowInfo()
        {
            long size, count;
            RecycleBin.Query(out size, out count);
            _lblNow.Text = Lang.F("rbStatus", RecycleBin.FormatSize(size), RecycleBin.FormatCount(count));

            if (_cleaning) return;

            string last = _cfg.LastClean == DateTime.MinValue
                ? Lang.T("footNever")
                : Lang.F("footLast", _cfg.LastClean.ToString("MM-dd HH:mm", CultureInfo.CurrentCulture));
            string mode = _cbSystem.Checked
                ? Lang.T("modeSys")
                : (_cfg.Enabled ? Lang.T("modeOn") : Lang.T("modeOff"));
            SetFooter(last + "  ·  " + mode, false);
        }

        private void SetFooter(string text, bool warn)
        {
            _lblFooter.Text = text;
            _lblFooter.ForeColor = warn ? Ui.Warn : Ui.TextDim;
        }

        // ---------------- 交互 ----------------

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !e.Control && !e.Shift && !e.Alt)
            {
                BtnSave_Click(this, EventArgs.Empty);
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (_cleaning) return;

            if (!_cbSize.Checked && !_cbCount.Checked && !_cbTime.Checked)
            {
                MessageBox.Show(this, Lang.T("msgNeedRule"),
                    "BinTimer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _cfg.RuleSize = _cbSize.Checked;
            _cfg.SizeMB = _segUnit.SelectedIndex == 1 ? (double)_numSize.Value * 1024d : (double)_numSize.Value;
            _cfg.RuleCount = _cbCount.Checked;
            _cfg.Count = (long)_numCount.Value;
            _cfg.RuleTime = _cbTime.Checked;
            _cfg.Hours = (double)_numHours.Value;
            _cfg.CheckIntervalSec = (int)_numInterval.Value;
            _cfg.Notify = _cbNotify.Checked;
            _cfg.SystemMode = _cbSystem.Checked;
            _cfg.KeepRecent = _cbKeep.Checked;
            _cfg.KeepHours = (int)_numKeep.Value;
            _cfg.Language = Lang.Code;

            if (_cbStartup.Checked != AutoStart.IsEnabled())
            {
                if (!AutoStart.SetEnabled(_cbStartup.Checked))
                {
                    MessageBox.Show(this, Lang.T("msgStartupFail"), "BinTimer",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            _cfg.Save();
            Saved = true;
            if (Modal) DialogResult = DialogResult.OK;
            Close();
        }

        private void BtnClean_Click(object sender, EventArgs e)
        {
            if (_cleaning) return;

            long size, count;
            RecycleBin.Query(out size, out count);
            ShowInfo();

            if (count <= 0)
            {
                SetFooter(Lang.T("footEmpty"), false);
                return;
            }

            string extra = _cbSystem.Checked ? Lang.T("msgConfirmCleanSys") : "";
            DialogResult r = MessageBox.Show(this,
                Lang.F("msgConfirmClean", RecycleBin.FormatSize(size), RecycleBin.FormatCount(count), extra),
                "BinTimer", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
            if (r != DialogResult.OK) return;

            _cleaning = true;
            _sizeBefore = size;
            _countBefore = count;
            _btnClean.Enabled = false;
            _btnSave.Enabled = false;
            _btnClean.Text = Lang.T("btnCleaning");
            SetFooter(Lang.T("footCleaning"), true);

            bool sysMode = _cbSystem.Checked;
            double keep = _cbKeep.Checked ? (double)_numKeep.Value : 0;

            Thread th = new Thread(delegate()
            {
                CleanResult res = null;
                string err = null;
                try
                {
                    if (sysMode)
                    {
                        string msg;
                        int ms;
                        long keepProt;
                        bool ok = SystemClean.Launch(keep, out msg, out ms, out keepProt);
                        res = CleanResult.ForSystem(ok, msg, ms);
                        res.Protected = keepProt;
                    }
                    else
                    {
                        res = RecycleBin.EmptySilent(keep, Config.PlanPath);
                    }
                }
                catch (Exception ex) { err = ex.Message; }

                try
                {
                    BeginInvoke(new MethodInvoker(delegate { FinishClean(res, err); }));
                }
                catch
                {
                }
            });
            th.IsBackground = true;
            th.SetApartmentState(ApartmentState.STA);
            th.Start();
        }

        private void FinishClean(CleanResult res, string err)
        {
            _cleaning = false;
            _btnClean.Enabled = true;
            _btnSave.Enabled = true;
            _btnClean.Text = Lang.T("btnCleanNow");

            long afterSize, afterCount;
            RecycleBin.Query(out afterSize, out afterCount);
            _lblNow.Text = Lang.F("rbStatus", RecycleBin.FormatSize(afterSize), RecycleBin.FormatCount(afterCount));

            if (res == null)
            {
                SetFooter(Lang.F("footErr", err ?? Lang.T("unknown")), true);
                return;
            }

            long removed = _countBefore - afterCount;
            if (removed < 0) removed = 0;
            long freed = _sizeBefore - afterSize;
            if (freed < 0) freed = 0;
            long kept = res.Protected;
            string tail = kept > 0 ? Lang.F("footKeptTail", kept) : "";

            if (removed > 0 || afterCount == 0)
            {
                _cfg.LastClean = DateTime.Now;
                _cfg.Save();
                History.Add(freed, removed, true, History.CodeManual, null, kept, res.SystemMode, afterCount);
                SetFooter(Lang.F("footCleaned", RecycleBin.FormatSize(freed), RecycleBin.FormatCount(removed)) +
                          tail + (afterCount > 0 ? Lang.F("footLeftTail", RecycleBin.FormatCount(afterCount)) : ""), false);
            }
            else if (kept > 0)
            {
                SetFooter(Lang.F("footKept", kept) + tail, false);
            }
            else if (res.SystemMode)
            {
                History.Add(0, 0, true, History.CodeSysFail, null, 0, true, afterCount);
                SetFooter(Lang.F("footSysFail", res.FirstError ?? Lang.T("unknown")), true);
            }
            else if (res.Blocked)
            {
                string who = string.IsNullOrEmpty(res.Blocker) ? Lang.T("security") : res.Blocker;
                History.Add(0, 0, true, History.CodeBlocked, res.Blocker ?? "", 0, res.SystemMode, afterCount);
                SetFooter(Lang.F("footBlocked", who), true);
            }
            else
            {
                SetFooter(Lang.T("footNoDelete"), true);
            }

            RecycleBin.TrimWorkingSet();
        }

        private static decimal Clamp(decimal v, decimal min, decimal max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
