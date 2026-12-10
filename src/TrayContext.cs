using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace BinTimer
{
    /// <summary>
    /// 托盘常驻主程序：无主窗口、无后台服务、无轮询遍历。
    /// 统计与清理都在后台线程执行，UI 线程永不阻塞；
    /// 空闲时每次“巡检”只做几次目录时间戳读取，CPU 占用接近 0。
    /// </summary>
    internal sealed class TrayContext : ApplicationContext
    {
        private readonly Config _cfg;
        private readonly NotifyIcon _tray;
        private readonly ContextMenuStrip _menu;
        private readonly System.Windows.Forms.Timer _timer;
        private readonly System.Windows.Forms.Timer _updateTimer;
        private bool _busyUpdate;

        private readonly ToolStripMenuItem _miStatus;
        private readonly ToolStripMenuItem _miClean;
        private readonly ToolStripMenuItem _miAuto;
        private readonly ToolStripMenuItem _miStartup;
        private readonly ToolStripMenuItem _miUpdate;

        private readonly Icon _iconNormal;
        private readonly Icon _iconAlert;

        private readonly DateTime _startedAt = DateTime.Now;
        private long _lastSize;
        private long _lastCount;
        private string _lastSignature = "";
        private DateTime _lastQueryUtc = DateTime.MinValue;
        private bool _querying;
        private bool _cleaning;
        private int _noProgressCount;
        private DateTime _backoffUntil = DateTime.MinValue;
        private string _blockedBy;
        private DateTime _blockedNotifiedAt = DateTime.MinValue;
        private SynchronizationContext _ui;

        public TrayContext()
        {
            _cfg = Config.Load();

            _iconNormal = AppRes.Normal;
            _iconAlert = AppRes.Alert;

            _miStatus = new ToolStripMenuItem("回收站：统计中…");
            _miStatus.Enabled = false;

            _miClean = new ToolStripMenuItem("立即清理回收站");
            _miClean.Enabled = false;
            _miClean.Click += delegate { ManualClean(); };

            ToolStripMenuItem miSettings = new ToolStripMenuItem("设置…");
            miSettings.Click += delegate { ShowSettings(); };

            ToolStripMenuItem miHistory = new ToolStripMenuItem("清理记录…");
            miHistory.Click += delegate { ShowHistory(); };

            ToolStripMenuItem miPreview = new ToolStripMenuItem("试运行（看看会清掉什么）");
            miPreview.Click += delegate { ShowPreview(); };

            ToolStripMenuItem miPlan = new ToolStripMenuItem("上次清理清单");
            miPlan.Click += delegate { OpenFile(Config.PlanPath, "还没有清理清单，先清理或试运行一次。"); };

            ToolStripMenuItem miOpenBin = new ToolStripMenuItem("打开回收站");
            miOpenBin.Click += delegate
            {
                try { Process.Start("explorer.exe", "shell:RecycleBinFolder"); }
                catch { }
            };

            _miAuto = new ToolStripMenuItem("启用自动清理");
            _miAuto.Click += delegate
            {
                _cfg.Enabled = !_cfg.Enabled;
                _cfg.Save();
                _noProgressCount = 0;
                _backoffUntil = DateTime.MinValue;
                UpdateMenuState();
                ApplyStatus(_lastSize, _lastCount);
            };

            _miStartup = new ToolStripMenuItem("开机自动启动");
            _miStartup.Click += delegate
            {
                bool target = !AutoStart.IsEnabled();
                if (!AutoStart.SetEnabled(target))
                {
                    MessageBox.Show("设置开机启动失败，可能被安全软件拦截。", "BinTimer",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                UpdateMenuState();
            };

            ToolStripMenuItem miConfig = new ToolStripMenuItem("打开配置目录");
            miConfig.Click += delegate
            {
                try { Process.Start("explorer.exe", "\"" + Config.ConfigDir + "\""); }
                catch { }
            };

            _miUpdate = new ToolStripMenuItem("检查更新…");
            _miUpdate.Click += delegate { BeginCheckUpdate(true); };

            ToolStripMenuItem miExit = new ToolStripMenuItem("退出");
            miExit.Click += delegate { ExitApp(); };

            _menu = new ContextMenuStrip();
            _menu.Renderer = new MenuRenderer();
            _menu.Font = Ui.F;
            _menu.BackColor = Color.FromArgb(45, 45, 45);
            _menu.ForeColor = Ui.Text;
            _menu.Padding = new Padding(0, 5, 0, 5);
            _menu.ImageScalingSize = new Size(16, 16);
            _miStatus.Font = Ui.FBold;
            _miStatus.ForeColor = Ui.TextStrong;

            ToolStripItem[] items = new ToolStripItem[] {
                _miStatus, null, _miClean, miSettings, miHistory, null,
                miPreview, miPlan, miOpenBin, null,
                _miAuto, _miStartup, miConfig, null, _miUpdate, miExit
            };
            foreach (ToolStripItem it in items)
            {
                if (it == null) _menu.Items.Add(new ToolStripSeparator());
                else
                {
                    it.Padding = new Padding(0, 4, 0, 4);
                    _menu.Items.Add(it);
                }
            }
            _menu.Opening += delegate { RequestQuery(null, true); };

            _tray = new NotifyIcon();
            _tray.ContextMenuStrip = _menu;
            _tray.Icon = _iconNormal;
            _tray.Text = "BinTimer 回收站自动清理";
            _tray.Visible = true;
            _tray.DoubleClick += delegate { ShowSettings(); };
            _tray.BalloonTipClicked += delegate { ShowSettings(); };

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = _cfg.CheckIntervalSec * 1000;
            _timer.Tick += delegate { OnTick(); };
            _timer.Start();

            EnsureUiContext();

            // 启动 20 秒后静默查一次新版本（每天最多一次，可在 config.ini 里关掉）
            _updateTimer = new System.Windows.Forms.Timer();
            _updateTimer.Interval = 20000;
            _updateTimer.Tick += delegate
            {
                _updateTimer.Stop();
                _updateTimer.Dispose();
                if (_cfg.AutoUpdate && (DateTime.Now - _cfg.LastUpdateCheck).TotalHours >= 24)
                {
                    BeginCheckUpdate(false);
                }
            };
            _updateTimer.Start();

            UpdateMenuState();

            long size, count;
            RecycleBin.Query(out size, out count);
            _lastSize = size;
            _lastCount = count;
            _lastSignature = RecycleBin.GetSignature();
            _lastQueryUtc = DateTime.UtcNow;
            ApplyStatus(size, count);
            RecycleBin.TrimWorkingSet();
        }

        private void EnsureUiContext()
        {
            if (_ui == null)
            {
                _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            }
        }

        private void UpdateMenuState()
        {
            _miAuto.Checked = _cfg.Enabled;
            _miAuto.Text = _cfg.Enabled ? "启用自动清理" : "已暂停自动清理（点击恢复）";
            _miStartup.Checked = AutoStart.IsEnabled();
        }

        /// <summary>把统计结果刷到界面（只在 UI 线程调用）。</summary>
        private void ApplyStatus(long size, long count)
        {
            _lastSize = size;
            _lastCount = count;

            string text = "回收站：" + RecycleBin.FormatSize(size) + " / " + RecycleBin.FormatCount(count);
            _miStatus.Text = text;
            _miClean.Enabled = count > 0 && !_cleaning;

            bool alert = count > 0 && (TriggerSize() || TriggerCount());
            Icon icon = alert ? _iconAlert : _iconNormal;
            if (!ReferenceEquals(_tray.Icon, icon)) _tray.Icon = icon;

            string tip;
            if (_cleaning) tip = "BinTimer｜正在清理回收站…";
            else
            {
                tip = "BinTimer｜" + text;
                if (!_cfg.Enabled) tip += "（自动清理已暂停）";
            }
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            _tray.Text = tip;
        }

        /// <summary>后台查询一次回收站统计，force=false 时若指纹未变则跳过。</summary>
        private void RequestQuery(Action whenDone, bool force)
        {
            if (_querying) return;

            string sig = RecycleBin.GetSignature();
            bool changed = !string.Equals(sig, _lastSignature, StringComparison.Ordinal);
            bool stale = (DateTime.UtcNow - _lastQueryUtc).TotalSeconds > 600;

            if (!force && !changed && !stale)
            {
                if (whenDone != null) whenDone();
                return;
            }

            _lastSignature = sig;
            _querying = true;
            EnsureUiContext();

            ThreadPool.QueueUserWorkItem(delegate
            {
                long size = 0, count = 0;
                try { RecycleBin.Query(out size, out count); }
                catch { }

                try
                {
                    _ui.Post(delegate
                    {
                        _querying = false;
                        _lastQueryUtc = DateTime.UtcNow;
                        ApplyStatus(size, count);
                        if (whenDone != null)
                        {
                            try { whenDone(); }
                            catch { }
                        }
                    }, null);
                }
                catch
                {
                    _querying = false;
                }
            });
        }

        private bool TriggerSize()
        {
            return _cfg.RuleSize && _lastSize >= (long)(_cfg.SizeMB * 1024d * 1024d);
        }

        private bool TriggerCount()
        {
            return _cfg.RuleCount && _lastCount >= _cfg.Count;
        }

        private bool TriggerTime()
        {
            if (!_cfg.RuleTime) return false;
            if (_lastCount <= 0) return false;
            if (_cfg.LastClean == DateTime.MinValue) return false;
            return (DateTime.Now - _cfg.LastClean).TotalHours >= _cfg.Hours;
        }

        private void OnTick()
        {
            try
            {
                if (_cleaning) return;
                RequestQuery(EvaluateTriggers, false);
            }
            finally
            {
                RecycleBin.TrimWorkingSet();
            }
        }

        private void EvaluateTriggers()
        {
            if (!_cfg.Enabled || _cleaning) return;
            if (DateTime.Now < _backoffUntil) return;
            if ((DateTime.Now - _startedAt).TotalSeconds < 15) return;   // 启动缓冲
            if (_lastCount <= 0) return;

            if (TriggerSize() || TriggerCount() || TriggerTime())
            {
                string reason;
                if (TriggerSize()) reason = "容量达到上限";
                else if (TriggerCount()) reason = "文件数量达到上限";
                else reason = "距上次清理已到时间";

                StartClean(true, reason, _lastSize, _lastCount);
            }
        }

        private void ManualClean()
        {
            long size, count;
            RecycleBin.Query(out size, out count);
            _lastQueryUtc = DateTime.UtcNow;
            ApplyStatus(size, count);

            if (count <= 0)
            {
                MessageBox.Show("回收站已经是空的了。", "BinTimer",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult r = MessageBox.Show(
                "确定要清空回收站吗？\r\n\r\n当前：" + RecycleBin.FormatSize(size) + " / " + RecycleBin.FormatCount(count) +
                "\r\n此操作不可撤销。",
                "BinTimer", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
            if (r != DialogResult.OK) return;

            StartClean(false, "手动清理", size, count);
        }

        /// <summary>后台线程执行清理，绝不让文件操作阻塞 UI。</summary>
        private void StartClean(bool auto, string reason, long sizeBefore, long countBefore)
        {
            if (_cleaning) return;
            EnsureUiContext();
            _cleaning = true;
            ApplyStatus(_lastSize, _lastCount);

            bool sysMode = _cfg.SystemMode;

            Thread th = new Thread(delegate()
            {
                CleanResult res = null;
                try
                {
                    if (sysMode)
                    {
                        // 高级选项：提权 + 一次性 SYSTEM 计划任务，绕开安全软件对普通进程的拦截
                        string msg;
                        int ms;
                        long keepProt;
                        bool ok = SystemClean.Launch(_cfg.EffectiveKeepHours, out msg, out ms, out keepProt);
                        res = CleanResult.ForSystem(ok, msg, ms);
                        res.Protected = keepProt;
                    }
                    else
                    {
                        res = RecycleBin.EmptySilent(_cfg.EffectiveKeepHours, Config.PlanPath);
                    }
                }
                catch (Exception ex)
                {
                    if (sysMode) res = CleanResult.ForSystem(false, ex.Message, 0);
                }

                try
                {
                    _ui.Post(delegate { FinishClean(auto, reason, res, sizeBefore, countBefore); }, null);
                }
                catch
                {
                }
            });
            th.IsBackground = true;
            th.SetApartmentState(ApartmentState.STA);
            th.Start();
        }

        private void FinishClean(bool auto, string reason, CleanResult res, long sizeBefore, long countBefore)
        {
            _cleaning = false;

            long countAfter, sizeAfter;
            RecycleBin.Query(out sizeAfter, out countAfter);
            _lastQueryUtc = DateTime.UtcNow;
            _lastSignature = RecycleBin.GetSignature();

            long removed = countBefore - countAfter;
            if (removed < 0) removed = 0;
            long freed = sizeBefore - sizeAfter;
            if (freed < 0) freed = 0;

            bool sysMode = res != null && res.SystemMode;
            string why = sysMode ? reason + "·SYSTEM" : reason;
            long keptByRule = res != null ? res.Protected : 0;
            if (keptByRule > 0) why += "·保留" + keptByRule + "项";

            if (removed > 0 || (countAfter == 0 && countBefore > 0))
            {
                History.Add(freed, removed, !auto, why, countAfter);
                _cfg.LastClean = DateTime.Now;
                _noProgressCount = 0;
                _blockedBy = null;
                _backoffUntil = DateTime.Now.AddSeconds(Math.Max(30, _cfg.CheckIntervalSec));

                if (_cfg.Notify)
                {
                    string body = "释放 " + RecycleBin.FormatSize(freed) + "，清除 " + RecycleBin.FormatCount(removed) + "。";
                    if (keptByRule > 0) body += "\r\n保留了最近删除的 " + keptByRule + " 项。";
                    if (countAfter > 0) body += "\r\n仍有 " + RecycleBin.FormatCount(countAfter) + " 未清掉。";
                    _tray.ShowBalloonTip(4000, auto ? "已自动清理回收站" : "已清理回收站", body, ToolTipIcon.Info);
                }
            }
            else if (keptByRule > 0)
            {
                // 触发条件满足了，但条目全在保护期内：不清、不算失败，重置计时后过一会儿再看
                History.Add(0, 0, !auto, why, countAfter);
                _cfg.LastClean = DateTime.Now;
                _noProgressCount = 0;
                _backoffUntil = DateTime.Now.AddMinutes(30);

                if (_cfg.Notify)
                {
                    _tray.ShowBalloonTip(4000, "暂不清空回收站",
                        "回收站里的 " + keptByRule + " 项都是最近删除的，已按保护规则保留。", ToolTipIcon.Info);
                }
            }
            else if (sysMode)
            {
                // SYSTEM 通道没成功：通常是取消了 UAC 或提权被拒，不暂停自动清理，只退避
                string msg = string.IsNullOrEmpty(res.FirstError) ? "未知原因" : res.FirstError;
                _noProgressCount++;
                _backoffUntil = DateTime.Now.AddMinutes(30);
                History.Add(0, 0, !auto, "SYSTEM 清理失败", countAfter);

                if (_cfg.Notify && (DateTime.Now - _blockedNotifiedAt).TotalHours >= 1)
                {
                    _blockedNotifiedAt = DateTime.Now;
                    _tray.ShowBalloonTip(7000, "以 SYSTEM 权限清理失败", msg, ToolTipIcon.Warning);
                }
            }
            else if (res != null && res.Blocked)
            {
                // 被安全软件整体拦截：记录一次，退避 30 分钟，并只提醒一次
                string who = string.IsNullOrEmpty(res.Blocker) ? "安全软件" : res.Blocker;
                _blockedBy = who;
                _noProgressCount++;
                _backoffUntil = DateTime.Now.AddMinutes(30);
                History.Add(0, 0, !auto, "被拦截：" + who, countAfter);

                if ((DateTime.Now - _blockedNotifiedAt).TotalHours >= 6)
                {
                    _blockedNotifiedAt = DateTime.Now;
                    _tray.ShowBalloonTip(8000, "清理被 " + who + " 拦截",
                        "删除请求被安全软件拒绝（连新建的测试文件都删不掉）。\r\n请把 BinTimer.exe 加入 " + who +
                        " 的信任区，或在它的防护设置里关闭“回收站/文件保护”。", ToolTipIcon.Warning);
                }
                _tray.Icon = _iconAlert;
            }
            else
            {
                // 一个都没清掉：多半是需要管理员权限的项目，逐级退避并最终暂停
                _noProgressCount++;
                _backoffUntil = DateTime.Now.AddMinutes(30);
                if (_noProgressCount >= 3 && _cfg.Enabled)
                {
                    _cfg.Enabled = false;
                    if (_cfg.Notify)
                    {
                        _tray.ShowBalloonTip(6000, "已暂停自动清理",
                            "多次清理都没有删掉任何项目，自动清理已暂停。\r\n右键托盘图标 → 设置 可重新开启。",
                            ToolTipIcon.Warning);
                    }
                }
            }

            _cfg.Save();
            UpdateMenuState();
            ApplyStatus(sizeAfter, countAfter);
            RecycleBin.TrimWorkingSet();
        }

        /// <summary>试运行：生成清单并打开，不删除任何文件。</summary>
        private void ShowPreview()
        {
            try
            {
                string text = RecycleBin.Preview(_cfg.EffectiveKeepHours);
                System.IO.File.WriteAllText(Config.PreviewPath, text, new System.Text.UTF8Encoding(true));
                OpenFile(Config.PreviewPath, null);
            }
            catch (Exception ex)
            {
                MessageBox.Show("生成清单失败：" + ex.Message, "BinTimer",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            RecycleBin.TrimWorkingSet();
        }

        private void OpenFile(string path, string notFoundMessage)
        {
            try
            {
                if (!System.IO.File.Exists(path))
                {
                    if (notFoundMessage != null)
                    {
                        MessageBox.Show(notFoundMessage, "BinTimer",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return;
                }
                System.Diagnostics.Process.Start("notepad.exe", "\"" + path + "\"");
            }
            catch
            {
            }
        }

        private void ShowHistory()
        {
            using (HistoryForm f = new HistoryForm())
            {
                f.ShowDialog();
            }
            RecycleBin.TrimWorkingSet();
        }

        private void ShowSettings()
        {
            using (SettingsForm f = new SettingsForm(_cfg))
            {
                DialogResult r = f.ShowDialog();
                if (r == DialogResult.OK)
                {
                    _timer.Interval = Math.Max(5, _cfg.CheckIntervalSec) * 1000;
                    _noProgressCount = 0;
                    _backoffUntil = DateTime.MinValue;
                }
            }
            UpdateMenuState();
            RequestQuery(null, true);
            RecycleBin.TrimWorkingSet();
        }

        private void Post(Action action)
        {
            EnsureUiContext();
            try { _ui.Post(delegate { action(); }, null); }
            catch { try { action(); } catch { } }
        }

        /// <summary>检查更新。manual=false 时（开机静默检查）不弹窗，只用气泡提示。</summary>
        private void BeginCheckUpdate(bool manual)
        {
            if (_busyUpdate)
            {
                if (manual)
                {
                    MessageBox.Show("正在处理上一次的更新请求，请稍候。", "BinTimer",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return;
            }

            _busyUpdate = true;
            if (manual)
            {
                _miUpdate.Text = "正在检查更新…";
                _miUpdate.Enabled = false;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                string err;
                UpdateInfo info = null;
                try { info = Updater.Check(out err); }
                catch (Exception ex) { err = ex.Message; }

                if (info != null || err != null)
                {
                    _cfg.LastUpdateCheck = DateTime.Now;
                    _cfg.Save();
                }
                if (err == null && info == null && manual)
                {
                    _cfg.LastUpdateCheck = DateTime.Now;
                    _cfg.Save();
                }

                Post(delegate { OnUpdateChecked(info, err, manual); });
            });
        }

        private void OnUpdateChecked(UpdateInfo info, string err, bool manual)
        {
            _busyUpdate = false;
            _miUpdate.Enabled = true;
            _miUpdate.Text = "检查更新…";

            if (info == null)
            {
                if (manual)
                {
                    MessageBox.Show(
                        err != null ? err : ("已经是最新版本（v" + Updater.CurrentText + "）。"),
                        "BinTimer", MessageBoxButtons.OK,
                        err != null ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                }
                return;
            }

            _miUpdate.Text = "发现新版本 v" + Updater.Short(info.Version) + "，点击更新";

            if (!manual)
            {
                _tray.ShowBalloonTip(7000, "BinTimer 有新版本 v" + Updater.Short(info.Version),
                    "右键托盘图标 → 检查更新，可以一键升级（约 " + RecycleBin.FormatSize(info.Size) + "）。",
                    ToolTipIcon.Info);
                return;
            }

            string body = "当前版本：v" + Updater.CurrentText + "\r\n" +
                          "最新版本：v" + Updater.Short(info.Version) +
                          (info.Size > 0 ? "\r\n文件大小：" + RecycleBin.FormatSize(info.Size) : "") +
                          (info.Notes.Length > 0 ? "\r\n\r\n更新内容：\r\n" + info.Notes : "") +
                          "\r\n\r\n现在就下载并更新？（完成后程序会自动重启）";

            if (MessageBox.Show(body, "发现新版本", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                StartDownload(info);
            }
        }

        private void StartDownload(UpdateInfo info)
        {
            _busyUpdate = true;
            _miUpdate.Text = "正在下载 v" + Updater.Short(info.Version) + "…";
            _miUpdate.Enabled = false;

            ThreadPool.QueueUserWorkItem(delegate
            {
                string file, err;
                bool ok = false;
                try { ok = Updater.Download(info, out file, out err); }
                catch (Exception ex) { file = null; err = ex.Message; }

                Post(delegate
                {
                    _busyUpdate = false;
                    _miUpdate.Enabled = true;

                    if (!ok)
                    {
                        _miUpdate.Text = "检查更新…";
                        MessageBox.Show(err, "更新失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    _miUpdate.Text = "重启完成更新…";
                    DialogResult r = MessageBox.Show(
                        "v" + Updater.Short(info.Version) + " 已下载并通过 SHA256 校验。\r\n\r\n" +
                        "点“确定”后会立即退出并替换程序文件，约 3 秒后自动重新启动。",
                        "更新就绪", MessageBoxButtons.OKCancel, MessageBoxIcon.Information);

                    if (r != DialogResult.OK)
                    {
                        _miUpdate.Text = "检查更新…";
                        return;
                    }

                    string aerr;
                    if (Updater.Apply(file, out aerr))
                    {
                        ExitApp();
                    }
                    else
                    {
                        _miUpdate.Text = "检查更新…";
                        MessageBox.Show(aerr, "更新失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                });
            });
        }

        private void ExitApp()
        {
            try
            {
                _timer.Stop();
                _timer.Dispose();
                _tray.Visible = false;
                _tray.Dispose();
            }
            catch
            {
            }
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
