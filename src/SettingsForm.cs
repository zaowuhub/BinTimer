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
        // 文字列原来只有 118px，俄语/西班牙语/法语的规则句（"Количество свыше"、
        // "Elementos superiores a"）会被单行硬切。整体右移 14px：118 → 132 给文字，
        // 数字列与单位列跟着右移，右边界仍落在内容区 286 上。
        private const int ColText = 12;       // 规则文字起点
        private const int ColNum = 150;       // 数字框左边缘
        private const int NumW = 64;          // 数字框宽度（右边缘 214）
        private const int ColUnit = 218;      // 单位文字左边缘
        private const int UnitW = 64;         // 单位区宽度（右边缘 282，右侧留 6px 余量）
        private const int RuleTextW = 132;    // 三条规则复选框的文字区宽度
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
        private readonly PsLink _lnkHistory;
        private readonly Label _lblNow;
        private readonly Label _lblToast;
        private readonly PsBtn _btnClean;
        private readonly PsBtn _btnCancel;
        private readonly PsBtn _btnSave;

        private readonly ToolTip _tip = new ToolTip();
        private readonly System.Windows.Forms.Timer _toastTimer = new System.Windows.Forms.Timer();

        private bool _cleaning;
        private bool _unitHooked;      // 容量单位切换的回调只挂一次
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
            _lblNow.SetBounds(Ui.Px(12), Ui.Px(26), Ui.Px(178), Ui.Px(20));
            Content.Controls.Add(_lblNow);

            _lnkHistory = new PsLink();
            _lnkHistory.SetBounds(Ui.Px(188), Ui.Px(27), Ui.Px(86), Ui.Px(18));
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
            _cbSize = MakeCheck(ColText, 73, RuleTextW);
            _numSize = MakeNum(72, (decimal)Config.MinSizeMB, (decimal)Config.MaxSizeMB, 100m, 0, 1m);
            _segUnit = new PsSeg("MB", "GB");
            _segUnit.SetBounds(Ui.Px(ColUnit), Ui.Px(72), Ui.Px(70), Ui.Px(22));
            Content.Controls.Add(_segUnit);

            _cbCount = MakeCheck(ColText, 101, RuleTextW);
            _numCount = MakeNum(100, Config.MinCount, Config.MaxCount, 100m, 0, 1000m);
            _unitCount = MakeUnit(ColUnit, 100, UnitW);

            _cbTime = MakeCheck(ColText, 129, RuleTextW);
            _numHours = MakeNum(128, (decimal)Config.MinHours, (decimal)Config.MaxHours, 1m, 0, 168m);
            _unitHours = MakeUnit(ColUnit, 128, UnitW);

            // ---------- 选项 ----------
            _cbNotify = MakeCheck(ColText, 175, 190);
            _cbStartup = MakeCheck(ColText, 197, 190);
            _cbSystem = MakeCheck(ColText, 219, 190);
            _cbSystem.CheckedChanged += delegate { ShowInfo(); };

            // 防误删：最近删除的文件先留着（同样走数字列 + 单位列）
            _cbKeep = MakeCheck(ColText, 241, RuleTextW);
            _numKeep = MakeNum(240, (decimal)Config.MinKeepHours, (decimal)Config.MaxKeepHours, 1m, 0, 2m);
            _unitKeep = MakeUnit(ColUnit, 240, UnitW);

            _lblInt = new Label();
            _lblInt.Font = Ui.F;
            _lblInt.ForeColor = Ui.Text;
            _lblInt.BackColor = Color.Transparent;
            _lblInt.AutoSize = false;
            _lblInt.TextAlign = ContentAlignment.MiddleLeft;
            _lblInt.SetBounds(Ui.Px(29), Ui.Px(264), Ui.Px(100), Ui.Px(20));
            Content.Controls.Add(_lblInt);

            _numInterval = MakeNum(263, Config.MinIntervalSec, Config.MaxIntervalSec, 5m, 0, 60m);
            _unitSec = MakeUnit(ColUnit, 263, UnitW);

            _tip.AutoPopDelay = 12000;

            // ---------- 轻提示（保存结果 / 清理反馈，2.5 秒后自动消失） ----------
            _lblToast = new Label();
            _lblToast.Font = Ui.FSmall;
            _lblToast.ForeColor = Ui.TextDim;
            _lblToast.BackColor = Color.Transparent;
            _lblToast.AutoSize = false;
            _lblToast.TextAlign = ContentAlignment.MiddleLeft;
            _lblToast.Visible = false;
            _lblToast.SetBounds(Ui.Px(12), Ui.Px(292), Ui.Px(262), Ui.Px(18));
            Content.Controls.Add(_lblToast);

            _toastTimer.Interval = 2500;
            _toastTimer.Tick += delegate { _toastTimer.Stop(); _lblToast.Visible = false; };

            _btnClean = new PsBtn();
            _btnClean.SetBounds(Ui.Px(12), Ui.Px(318), Ui.Px(84), Ui.Px(26));
            _btnClean.Click += BtnClean_Click;
            Content.Controls.Add(_btnClean);

            _btnCancel = new PsBtn();
            _btnCancel.SetBounds(Ui.Px(110), Ui.Px(318), Ui.Px(76), Ui.Px(26));
            _btnCancel.Click += delegate { Close(); };
            Content.Controls.Add(_btnCancel);

            _btnSave = new PsBtn();
            _btnSave.Primary = true;
            _btnSave.SetBounds(Ui.Px(196), Ui.Px(318), Ui.Px(78), Ui.Px(26));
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

        /// <summary>
        /// _toastTimer 不是子控件，基类的 Controls 释放不会带走它。
        /// 实测（30 次与 100 次开关窗口的 A/B）：不释放它并不会造成可测量的内存或句柄增长——
        /// Timer→Tick 委托→窗体虽然成环，但整条链没有外部根，GC 能整体回收。
        /// 这里仍然显式释放，理由只是不想依赖 GC 时机，而不是在堵一个泄漏。
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toastTimer.Stop();
                _toastTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        // ---------------- 控件工厂 ----------------

        private PsCheck MakeCheck(int x, int y, int w)
        {
            PsCheck c = new PsCheck();
            c.SetBounds(Ui.Px(x), Ui.Px(y), Ui.Px(w), Ui.Px(20));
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
            l.SetBounds(Ui.Px(x), Ui.Px(y), Ui.Px(w), Ui.Px(22));
            Content.Controls.Add(l);
            return l;
        }

        /// <summary>数字框统一落在 ColNum / NumW 这一列，y 与同行文字框保持 1px 内差。</summary>
        private PsNum MakeNum(int y, decimal min, decimal max, decimal step, int decimals, decimal value)
        {
            PsNum n = new PsNum();
            n.SetBounds(Ui.Px(ColNum), Ui.Px(y), Ui.Px(NumW), Ui.Px(22));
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
            Ui.SectionHeader(g, Lang.T("secAuto"), 54, Ui.U(Content.Width));
            Ui.SectionHeader(g, Lang.T("secOpt"), 158, Ui.U(Content.Width));
            using (Pen p = new Pen(Ui.Line))
            {
                g.DrawLine(p, 0, Ui.Px(50), Content.Width, Ui.Px(50));
                g.DrawLine(p, 0, Ui.Px(290), Content.Width, Ui.Px(290));
            }
            using (Pen p = new Pen(Ui.Frame))
            {
                g.DrawLine(p, 0, Ui.Px(154), Content.Width, Ui.Px(154));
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

            _cbKeep.Text = Lang.T("keepLabel");
            _unitKeep.Text = Lang.T("keepUnit");
            _lblInt.Text = Lang.T("intLabel");
            _unitSec.Text = Lang.T("unitSec");

            _btnClean.Text = _cleaning ? Lang.T("btnCleaning") : Lang.T("btnCleanNow");
            _btnCancel.Text = Lang.T("btnCancel");
            _btnSave.Text = Lang.T("btnSave");

            _tip.SetToolTip(_cbSystem, Lang.T("tipSystem"));
            _tip.SetToolTip(_cbKeep, Lang.T("tipKeep"));

            Bar.SyncLanguage();
            Content.Invalidate(true);
            ShowInfo();
        }

        // ---------------- 状态同步 ----------------

        /// <summary>
        /// 容量框的上限跟着单位走：MB 到 1024000，GB 只有 1000（= 1 TB）。
        /// convert=true 用于用户点单位切换：把当前数字一并换算（500000 MB → 488 GB），
        /// 否则数字不动、含义却变了 1024 倍。convert=false 用于从配置装载。
        /// </summary>
        private void ApplySizeRange(bool convert)
        {
            bool gb = _segUnit.SelectedIndex == 1;
            decimal v = _numSize.Value;                 // 先按旧范围取值，改完上限就取不到了
            if (convert) v = gb ? Math.Round(v / 1024m, 0) : v * 1024m;

            _numSize.Step = gb ? 1m : 100m;
            _numSize.Minimum = 1m;
            _numSize.Maximum = gb ? (decimal)(Config.MaxSizeMB / 1024d) : (decimal)Config.MaxSizeMB;
            _numSize.Value = v;                        // setter 会按新范围夹紧
        }

        private void LoadFromConfig()
        {
            _cbSize.Checked = _cfg.RuleSize;
            if (_cfg.SizeMB >= 1024)
            {
                _segUnit.SelectedIndex = 1;
                ApplySizeRange(false);
                _numSize.Value = Clamp((decimal)(_cfg.SizeMB / 1024d), 1m, _numSize.Maximum);
            }
            else
            {
                _segUnit.SelectedIndex = 0;
                ApplySizeRange(false);
                _numSize.Value = Clamp((decimal)_cfg.SizeMB, 1m, _numSize.Maximum);
            }

            // 单位切换只在第一次挂，重复打开面板不要再叠一层
            if (!_unitHooked)
            {
                _segUnit.SelectedIndexChanged += delegate { ApplySizeRange(true); };
                _unitHooked = true;
            }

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
        }

        /// <summary>轻提示：底部一行文字，2.5 秒后自动消失（不打断操作、不关窗口）。</summary>
        private void ShowToast(string text, bool warn)
        {
            _lblToast.Text = text;
            _lblToast.ForeColor = warn ? Ui.Warn : Ui.TextDim;
            _lblToast.Visible = text.Length > 0;
            _toastTimer.Stop();
            _toastTimer.Start();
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
            _cfg.SizeMB = Config.SizeToMB(_numSize.Value, _segUnit.SelectedIndex == 1);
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

            // 勾了“以管理员身份清理”就必须用最高权限自启，否则自动清理每次要 runas 弹 UAC。
            // 只在状态变化、或落地方式跟当前配置不匹配时才动系统，避免每次保存都跑一遍 schtasks。
            bool wantStartup = _cbStartup.Checked;
            bool needTask = _cfg.SystemMode && SystemClean.IsElevated;
            bool modeOk = !wantStartup ||
                          (needTask ? AutoStart.TaskReady() : !AutoStart.TaskExists());
            if (wantStartup != AutoStart.IsEnabled() || !modeOk)
            {
                if (!AutoStart.SetEnabled(wantStartup, _cfg.SystemMode))
                {
                    MessageBox.Show(this, Lang.T("msgStartupFail"), "BinTimer",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            bool persisted = _cfg.Save();
            Saved = true;
            if (Modal) DialogResult = DialogResult.OK;
            // 保存后不关窗、不最小化，只在底部出一条轻提示。
            // 没写进磁盘就必须说清楚——否则用户以为存下了，重启后设置全回退。
            ShowToast(Lang.T(persisted ? "msgSaved" : "msgSaveDiskFail"), !persisted);
        }

        private void BtnClean_Click(object sender, EventArgs e)
        {
            if (_cleaning) return;

            long size, count;
            RecycleBin.Query(out size, out count);
            ShowInfo();

            if (count <= 0)
            {
                ShowToast(Lang.T("footEmpty"), false);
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
            ShowToast(Lang.T("footCleaning"), true);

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
                        bool blocked;
                        string blocker;
                        bool ok = SystemClean.Launch(keep, out msg, out ms, out keepProt, out blocked, out blocker);
                        res = CleanResult.ForSystem(ok, msg, ms);
                        res.Protected = keepProt;
                        res.Blocked = blocked;
                        res.Blocker = blocker;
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
                ShowToast(Lang.F("footErr", err ?? Lang.T("unknown")), true);
                return;
            }

            long removed = _countBefore - afterCount;
            if (removed < 0) removed = 0;
            long freed = _sizeBefore - afterSize;
            if (freed < 0) freed = 0;
            long kept = (res.SystemMode && !res.SystemOk) ? 0 : res.Protected;
            string tail = kept > 0 ? Lang.F("footKeptTail", kept) : "";

            if (removed > 0 || afterCount == 0)
            {
                _cfg.LastClean = DateTime.Now;
                _cfg.Save();
                History.Add(freed, removed, true, History.CodeManual, null, kept, res.SystemMode, afterCount);
                ShowToast(Lang.F("footCleaned", RecycleBin.FormatSize(freed), RecycleBin.FormatCount(removed)) +
                          tail + (afterCount > 0 ? Lang.F("footLeftTail", RecycleBin.FormatCount(afterCount)) : ""), false);
            }
            else if (kept > 0)
            {
                ShowToast(Lang.F("footKept", kept) + tail, false);
            }
            else if (res.Blocked)
            {
                // 拦截判定优先于“系统通道失败”：SYSTEM 身份同样会被 360 拦，
                // 排在后面就只剩一句“系统通道失败”，看不出是谁拦的。
                string who = string.IsNullOrEmpty(res.Blocker) ? Lang.T("security") : res.Blocker;
                History.Add(0, 0, true, History.CodeBlocked, res.Blocker ?? "", 0, res.SystemMode, afterCount);
                ShowToast(Lang.F("footBlocked", who), true);
            }
            else if (res.SystemMode)
            {
                History.Add(0, 0, true, History.CodeSysFail, null, 0, true, afterCount);
                ShowToast(Lang.F("footSysFail", res.FirstError ?? Lang.T("unknown")), true);
            }
            else
            {
                ShowToast(Lang.T("footNoDelete"), true);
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
