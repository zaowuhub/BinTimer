using System;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace BinTimer
{
    /// <summary>
    /// 设置窗口：Photoshop 风格深灰面板，1px 直角边框，标题栏 24px、无图标。
    /// 宽度 288px 的窄面板布局：状态行 → 自动清理三条规则 → 选项 → 底部按钮。
    /// </summary>
    internal sealed class SettingsForm : PsDialog
    {
        private readonly Config _cfg;

        private readonly PsCheck _cbSize;
        private readonly PsNum _numSize;
        private readonly PsSeg _segUnit;

        private readonly PsCheck _cbCount;
        private readonly PsNum _numCount;

        private readonly PsCheck _cbTime;
        private readonly PsNum _numHours;

        private readonly PsNum _numInterval;
        private readonly PsCheck _cbNotify;
        private readonly PsCheck _cbStartup;
        private readonly PsCheck _cbSystem;
        private readonly PsCheck _cbKeep;
        private readonly PsNum _numKeep;

        private readonly Label _lblNow;
        private readonly Label _lblFooter;
        private readonly PsBtn _btnClean;
        private readonly PsBtn _btnSave;

        private bool _cleaning;
        private long _sizeBefore;
        private long _countBefore;

        public SettingsForm(Config cfg)
            : base("BinTimer", new Size(288, 356))
        {
            _cfg = cfg;

            // 窗口图标：不设的话任务栏按钮会显示 WinForms 的默认图标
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

            PsLink lnkHistory = new PsLink();
            lnkHistory.Text = "清理记录";
            lnkHistory.SetBounds(190, 27, 84, 18);
            lnkHistory.Click += delegate
            {
                using (HistoryForm h = new HistoryForm())
                {
                    h.ShowDialog(this);
                }
                ShowInfo();
            };
            Content.Controls.Add(lnkHistory);

            // ---------- 自动清理 ----------
            _cbSize = MakeCheck("占用容量达到", 12, 73, 118);
            _numSize = MakeNum(136, 72, 64, 1m, 1024000m, 100m, 0, 1m);
            _segUnit = new PsSeg("MB", "GB");
            _segUnit.SetBounds(204, 72, 70, 22);
            Content.Controls.Add(_segUnit);

            _cbCount = MakeCheck("文件数量达到", 12, 101, 118);
            _numCount = MakeNum(136, 100, 64, 1m, 10000000m, 100m, 0, 1000m);
            MakeUnit("项", 204, 100);

            _cbTime = MakeCheck("距上次清理超过", 12, 129, 118);
            _numHours = MakeNum(136, 128, 64, 1m, 8760m, 1m, 0, 168m);
            MakeUnit("小时", 204, 128);

            // ---------- 选项 ----------
            _cbNotify = MakeCheck("清理后弹出通知", 12, 175, 190);
            _cbStartup = MakeCheck("开机自动启动", 12, 197, 190);
            _cbSystem = MakeCheck("以 SYSTEM 权限清理", 12, 219, 190);
            _cbSystem.CheckedChanged += delegate { ShowInfo(); };

            Label hintSys = new Label();
            hintSys.Text = "需 UAC";
            hintSys.Font = Ui.FSmall;
            hintSys.ForeColor = Ui.TextOff;
            hintSys.BackColor = Color.Transparent;
            hintSys.AutoSize = false;
            hintSys.TextAlign = ContentAlignment.MiddleRight;
            hintSys.SetBounds(214, 220, 60, 20);
            Content.Controls.Add(hintSys);

            // 防误删：最近删除的文件先留着
            _cbKeep = MakeCheck("保护最近", 12, 241, 118);
            _numKeep = MakeNum(136, 240, 40, 1m, 720m, 1m, 0, 2m);
            MakeUnit("小时内删除", 182, 240, 92);

            Label lblInt = new Label();
            lblInt.Text = "检查间隔";
            lblInt.Font = Ui.F;
            lblInt.ForeColor = Ui.Text;
            lblInt.BackColor = Color.Transparent;
            lblInt.AutoSize = false;
            lblInt.TextAlign = ContentAlignment.MiddleLeft;
            lblInt.SetBounds(32, 264, 100, 20);
            Content.Controls.Add(lblInt);

            _numInterval = MakeNum(180, 263, 54, 5m, 3600m, 5m, 0, 60m);
            MakeUnit("秒", 240, 263, 34);

            ToolTip tip = new ToolTip();
            tip.AutoPopDelay = 12000;
            tip.SetToolTip(_cbSystem,
                "以 SYSTEM 权限执行清理：由管理员子进程注册一次性 SYSTEM 计划任务来完成删除。\r\n" +
                "用于安全软件（360 等）拦截普通进程删除回收站的情况。\r\n" +
                "开启后每次清理都会弹出一次管理员授权（UAC）。");
            tip.SetToolTip(_cbKeep,
                "保护最近删除的文件：这段时间内删除的条目会被跳过，避免刚误删就再也找不回来。\r\n" +
                "设为 0 或取消勾选即为不保护（一次全清）。");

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
            _btnClean.Text = "立即清理";
            _btnClean.SetBounds(12, 318, 84, 26);
            _btnClean.Click += BtnClean_Click;
            Content.Controls.Add(_btnClean);

            PsBtn btnCancel = new PsBtn();
            btnCancel.Text = "取消";
            btnCancel.SetBounds(110, 318, 76, 26);
            btnCancel.Click += delegate { Close(); };
            Content.Controls.Add(btnCancel);

            _btnSave = new PsBtn();
            _btnSave.Text = "保存";
            _btnSave.Primary = true;
            _btnSave.SetBounds(196, 318, 78, 26);
            _btnSave.Click += BtnSave_Click;
            Content.Controls.Add(_btnSave);

            Content.Paint += ContentPaint;

            _cbSize.CheckedChanged += delegate { SyncEnabled(); };
            _cbCount.CheckedChanged += delegate { SyncEnabled(); };
            _cbTime.CheckedChanged += delegate { SyncEnabled(); };

            LoadFromConfig();
            ShowInfo();
            SyncEnabled();
        }

        // ---------------- 控件工厂 ----------------

        private PsCheck MakeCheck(string text, int x, int y, int w)
        {
            PsCheck c = new PsCheck();
            c.Text = text;
            c.SetBounds(x, y, w, 20);
            Content.Controls.Add(c);
            return c;
        }

        private Label MakeUnit(string text, int x, int y)
        {
            return MakeUnit(text, x, y, 70);
        }

        private Label MakeUnit(string text, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = Ui.F;
            l.ForeColor = Ui.TextDim;
            l.BackColor = Color.Transparent;
            l.AutoSize = false;
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.SetBounds(x, y, w, 22);
            Content.Controls.Add(l);
            return l;
        }

        private PsNum MakeNum(int x, int y, int w, decimal min, decimal max, decimal step, int decimals, decimal value)
        {
            PsNum n = new PsNum();
            n.SetBounds(x, y, w, 22);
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
            Ui.SectionHeader(g, "自动清理", 54, Content.Width);
            Ui.SectionHeader(g, "选项", 158, Content.Width);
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
            _lblNow.Text = "回收站  " + RecycleBin.FormatSize(size) + " · " + RecycleBin.FormatCount(count);

            if (_cleaning) return;

            string last = _cfg.LastClean == DateTime.MinValue
                ? "尚未清理"
                : "上次清理 " + _cfg.LastClean.ToString("MM-dd HH:mm", CultureInfo.CurrentCulture);
            string mode = _cbSystem.Checked ? "SYSTEM 模式" : (_cfg.Enabled ? "自动清理运行中" : "自动清理已暂停");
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
                MessageBox.Show(this, "请至少启用一条清理规则。\r\n如暂时不想自动清理，可在托盘菜单里暂停。",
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

            if (_cbStartup.Checked != AutoStart.IsEnabled())
            {
                if (!AutoStart.SetEnabled(_cbStartup.Checked))
                {
                    MessageBox.Show(this, "设置开机启动失败，可能被安全软件拦截。", "BinTimer",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            _cfg.Save();
            DialogResult = DialogResult.OK;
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
                SetFooter("回收站是空的，无需清理", false);
                return;
            }

            string extra = _cbSystem.Checked ? "\r\n将以 SYSTEM 权限执行（会弹出一次管理员授权）。" : "";
            DialogResult r = MessageBox.Show(this,
                "确定要清空回收站吗？\r\n\r\n当前：" + RecycleBin.FormatSize(size) + " / " + RecycleBin.FormatCount(count) +
                "\r\n此操作不可撤销。" + extra,
                "BinTimer", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
            if (r != DialogResult.OK) return;

            _cleaning = true;
            _sizeBefore = size;
            _countBefore = count;
            _btnClean.Enabled = false;
            _btnSave.Enabled = false;
            _btnClean.Text = "清理中…";
            SetFooter("正在清空回收站，请稍候…", true);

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
            _btnClean.Text = "立即清理";

            long afterSize, afterCount;
            RecycleBin.Query(out afterSize, out afterCount);
            _lblNow.Text = "回收站  " + RecycleBin.FormatSize(afterSize) + " · " + RecycleBin.FormatCount(afterCount);

            if (res == null)
            {
                SetFooter("清理出错：" + (err ?? "未知错误"), true);
                return;
            }

            long removed = _countBefore - afterCount;
            if (removed < 0) removed = 0;
            long freed = _sizeBefore - afterSize;
            if (freed < 0) freed = 0;
            long kept = res.Protected;
            string tail = kept > 0 ? " · 保留 " + kept + " 项" : "";

            if (removed > 0 || afterCount == 0)
            {
                _cfg.LastClean = DateTime.Now;
                _cfg.Save();
                History.Add(freed, removed, true,
                    (res.SystemMode ? "手动清理·SYSTEM" : "手动清理") + (kept > 0 ? "·保留" + kept + "项" : ""), afterCount);
                SetFooter("已清理 " + RecycleBin.FormatSize(freed) + " · " + RecycleBin.FormatCount(removed) +
                          tail + (afterCount > 0 ? " · 剩 " + RecycleBin.FormatCount(afterCount) : ""), false);
            }
            else if (kept > 0)
            {
                SetFooter("这 " + kept + " 项都是最近删除的，已按保护规则保留" + tail, false);
            }
            else if (res.SystemMode)
            {
                History.Add(0, 0, true, "SYSTEM 清理失败", afterCount);
                SetFooter("以 SYSTEM 权限清理失败：" + (res.FirstError ?? "未知原因"), true);
            }
            else if (res.Blocked)
            {
                string who = string.IsNullOrEmpty(res.Blocker) ? "安全软件" : res.Blocker;
                History.Add(0, 0, true, "被拦截：" + who, afterCount);
                SetFooter("清理被 " + who + " 拦截，请勾选上方“以 SYSTEM 权限清理”后重试", true);
            }
            else
            {
                SetFooter("没有删除任何项目，可能被占用或需要更高权限", true);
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
