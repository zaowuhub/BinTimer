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
        private ContextMenuStrip _menu;
        private readonly System.Windows.Forms.Timer _timer;
        private readonly System.Windows.Forms.Timer _updateTimer;
        private bool _busyUpdate;

        private ToolStripMenuItem _miStatus;
        private ToolStripMenuItem _miClean;
        private ToolStripMenuItem _miAuto;
        private ToolStripMenuItem _miStartup;
        private ToolStripMenuItem _miUpdate;

        private SettingsForm _settingsForm;

        private readonly Icon _iconNormal;
        private readonly Icon _iconAlert;

        private readonly DateTime _startedAt = DateTime.Now;
        private long _lastSize;
        private long _lastCount;
        private string _lastSignature = "";
        private DateTime _lastQueryUtc = DateTime.MinValue;
        private volatile bool _querying;
        private volatile bool _cleaning;
        private int _noProgressCount;
        private DateTime _backoffUntil = DateTime.MinValue;
        private string _blockedBy;
        private DateTime _blockedNotifiedAt = DateTime.MinValue;
        private SynchronizationContext _ui;
        private volatile EventWaitHandle _activate;
        private volatile EventWaitHandle _quit;

        /// <summary>
        /// 监听「用户又双击了一次 exe」的信号。第二实例会被单实例互斥体挡掉，
        /// 以前是静默退出、看起来像没启动；现在把已有实例的设置面板叫到前面。
        /// </summary>
        public void WatchActivate(EventWaitHandle handle)
        {
            _activate = handle;
            Thread watcher = new Thread(delegate()
            {
                try
                {
                    while (true)
                    {
                        EventWaitHandle h = _activate;
                        if (h == null) return;
                        h.WaitOne();                 // 阻塞等信号，退出时由 StopActivateWatcher 唤醒
                        if (_activate == null) return;
                        Post(ShowSettings);          // ShowSettings 是幂等的：已经开着就前置
                    }
                }
                catch
                {
                }
            });
            watcher.IsBackground = true;
            watcher.Name = "BinTimerActivate";
            watcher.Start();
        }

        private void StopActivateWatcher()
        {
            EventWaitHandle h = _activate;
            _activate = null;
            if (h != null)
            {
                try { h.Set(); }               // 让等待中的线程醒来，看到 null 后自然退出
                catch { }
            }
        }

        /// <summary>
        /// 监听 <c>--quit</c>：让脚本能要求已驻留的实例正常退出（走 ExitApp，收托盘图标、停定时器），
        /// 而不是只能 taskkill。发版前清理驻留进程、以及"结束进程后无残留"的自动验证都靠它。
        /// </summary>
        public void WatchQuit(EventWaitHandle handle)
        {
            _quit = handle;
            Thread watcher = new Thread(delegate()
            {
                try
                {
                    EventWaitHandle h = _quit;
                    if (h == null) return;
                    h.WaitOne();
                    if (_quit == null) return;
                    Post(ExitApp);
                }
                catch
                {
                }
            });
            watcher.IsBackground = true;
            watcher.Name = "BinTimerQuit";
            watcher.Start();
        }

        private void StopQuitWatcher()
        {
            EventWaitHandle h = _quit;
            _quit = null;
            if (h != null)
            {
                try { h.Set(); }
                catch { }
            }
        }

        public TrayContext()
        {
            _cfg = Config.Load();
            Lang.Set(_cfg.Language);

            // exe 挪过位置时，注册表里的自启项还指着旧路径：悄悄改回当前路径，别让用户以为自启丢了
            try
            {
                if (AutoStart.Repair()) Log.Info("autostart path repaired: " + AutoStart.ExePath);
            }
            catch (Exception ex)
            {
                // 自启项写不进去（策略限制、注册表权限）时用户只看到"自启没生效"，日志里要留依据
                Log.Warn("autostart repair failed: " + ex.Message);
            }

            // 开了管理员清理却还挂在 Run 键上：这次是管理员进程，顺手升级成最高权限计划任务，
            // 之后重启拉起来的也是管理员，自动清理就不会再被 UAC 卡住
            if (_cfg.SystemMode)
            {
                try
                {
                    if (AutoStart.MigrateToTask()) Log.Info("autostart migrated to scheduled task: " + AutoStart.TaskName);
                }
                catch (Exception ex)
                {
                    Log.Warn("autostart migrate failed: " + ex.Message);
                }
            }

            _iconNormal = AppRes.Normal;
            _iconAlert = AppRes.Alert;

            BuildMenu();

            _tray = new NotifyIcon();
            _tray.ContextMenuStrip = _menu;
            _tray.Icon = _iconNormal;
            _tray.Text = Lang.T("trayName");
            _tray.Visible = true;
            _tray.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowFromTray();
            };
            _tray.MouseDoubleClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) ShowFromTray();
            };
            _tray.BalloonTipClicked += delegate { ShowSettings(); };

            // 上次自替换被占用挡下时，这里补一句：否则用户以为已经升级，实际还在跑旧版
            string leftover = Updater.TakeFailedMarker();
            if (leftover != null)
            {
                Log.Warn("previous self-update did not replace exe" + (leftover.Length > 0 ? ": " + leftover : ""));
                _tray.BalloonTipTitle = Lang.T("updLeftoverTitle");
                _tray.BalloonTipText = Lang.T("updLeftover");
                _tray.BalloonTipIcon = ToolTipIcon.Warning;
                _tray.ShowBalloonTip(10000);
            }
            else if (Config.IsFirstRun)
            {
                // 双击 exe 不会出现窗口，首次运行先说一句"我在托盘里"
                Log.Info("first run: language defaulted to " + Lang.Code);
                _tray.BalloonTipTitle = Lang.T("trayName");
                _tray.BalloonTipText = Lang.T("firstRunTip");
                _tray.BalloonTipIcon = ToolTipIcon.Info;
                _tray.ShowBalloonTip(8000);
            }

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

            Lang.Changed += LangChanged;
        }

        /// <summary>语言变化：重建托盘菜单（菜单项多，重建比逐项改文案更稳）。</summary>
        private void LangChanged(object sender, EventArgs e)
        {
            try
            {
                BuildMenu();
                _tray.ContextMenuStrip = _menu;
                _tray.Text = Lang.T("trayName");
                UpdateMenuState();
                ApplyStatus(_lastSize, _lastCount);
            }
            catch (Exception ex)
            {
                // 切语言时重建菜单失败会让界面停在旧语言，用户只会觉得"没切过去"，留一条日志
                Log.Warn("menu rebuild on language change failed: " + ex.Message);
            }
        }

        /// <summary>构造托盘菜单：所有文案都走 Lang，切语言时整体重建。</summary>
        private void BuildMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Renderer = new MenuRenderer();
            menu.Font = Ui.F;
            menu.BackColor = Color.FromArgb(45, 45, 45);
            menu.ForeColor = Ui.Text;
            // 托盘菜单是原生 ToolStrip，不经过自绘那套换算，需要在这里手工乘缩放：
            // 只放大字体而图标区与内边距不变的话，高 DPI 下文字会被挤在 16px 的行里
            menu.Padding = new Padding(0, Ui.Px(5), 0, Ui.Px(5));
            menu.ImageScalingSize = new Size(Ui.Px(16), Ui.Px(16));

            _miStatus = new ToolStripMenuItem(Lang.T("menuScanning"));
            _miStatus.Enabled = false;
            _miStatus.Font = Ui.FBold;
            _miStatus.ForeColor = Ui.TextStrong;

            _miClean = new ToolStripMenuItem(Lang.T("menuCleanNow"));
            _miClean.Enabled = false;
            _miClean.Click += delegate { ManualClean(); };

            ToolStripMenuItem miSettings = new ToolStripMenuItem(Lang.T("menuSettings"));
            miSettings.Click += delegate { ShowSettings(); };

            ToolStripMenuItem miHistory = new ToolStripMenuItem(Lang.T("menuHistory"));
            miHistory.Click += delegate { ShowHistory(); };

            ToolStripMenuItem miPreview = new ToolStripMenuItem(Lang.T("menuPreview"));
            miPreview.Click += delegate { ShowPreview(); };

            ToolStripMenuItem miPlan = new ToolStripMenuItem(Lang.T("menuLastPlan"));
            miPlan.Click += delegate
            {
                OpenFile(Config.PlanPath, Lang.T("msgNoPlan"));
            };

            ToolStripMenuItem miOpenBin = new ToolStripMenuItem(Lang.T("menuOpenBin"));
            miOpenBin.Click += delegate
            {
                try { Process.Start("explorer.exe", "shell:RecycleBinFolder"); }
                catch (Exception ex) { Log.Warn("open recycle bin folder failed: " + ex.Message); }
            };

            _miAuto = new ToolStripMenuItem(Lang.T("menuAutoOn"));
            _miAuto.Click += delegate
            {
                _cfg.Enabled = !_cfg.Enabled;
                _cfg.Save();
                _noProgressCount = 0;
                _backoffUntil = DateTime.MinValue;
                UpdateMenuState();
                ApplyStatus(_lastSize, _lastCount);
            };

            _miStartup = new ToolStripMenuItem(Lang.T("menuStartup"));
            _miStartup.Click += delegate
            {
                bool target = !AutoStart.IsEnabled();
                // 管理员清理模式要配最高权限自启，否则登录拉起的是普通进程、每次清理都弹 UAC
                if (!AutoStart.SetEnabled(target, _cfg.SystemMode))
                {
                    MessageBox.Show(Lang.T("msgStartupFail"), "BinTimer",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                UpdateMenuState();
            };

            ToolStripMenuItem miConfig = new ToolStripMenuItem(Lang.T("menuConfigDir"));
            miConfig.Click += delegate
            {
                try { Process.Start("explorer.exe", "\"" + Config.ConfigDir + "\""); }
                catch (Exception ex) { Log.Warn("open config folder failed: " + ex.Message); }
            };

            ToolStripMenuItem miDiag = new ToolStripMenuItem(Lang.T("menuDiag"));
            miDiag.Click += delegate
            {
                string err;
                string zip = Diagnostics.Export(out err);
                if (zip != null)
                {
                    try { Process.Start("explorer.exe", "/select,\"" + zip + "\""); }
                    catch (Exception ex) { Log.Warn("reveal diagnostic bundle failed: " + ex.Message); }
                    MessageBox.Show(Lang.F("msgDiagSaved", zip), "BinTimer",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(Lang.F("msgDiagFail", err), "BinTimer",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            _miUpdate = new ToolStripMenuItem(Lang.T("menuUpdate"));
            _miUpdate.Click += delegate { BeginCheckUpdate(true); };

            ToolStripMenuItem miExit = new ToolStripMenuItem(Lang.T("menuExit"));
            miExit.Click += delegate { ExitApp(); };

            ToolStripItem[] order = new ToolStripItem[] {
                _miStatus, null, _miClean, miSettings, miHistory, null,
                miPreview, miPlan, miOpenBin, null,
                _miAuto, _miStartup, miConfig, miDiag, null, _miUpdate, miExit
            };
            foreach (ToolStripItem it in order)
            {
                if (it == null) menu.Items.Add(new ToolStripSeparator());
                else
                {
                    it.Padding = new Padding(0, 4, 0, 4);
                    menu.Items.Add(it);
                }
            }
            menu.Opening += delegate { RequestQuery(null, true); };

            ContextMenuStrip old = _menu;
            _menu = menu;
            if (_tray != null) _tray.ContextMenuStrip = _menu;
            if (old != null) old.Dispose();
            UpdateMenuState();
        }

        /// <summary>点托盘图标：窗口藏着就还原，已经开着就提到前面；都没有才新建。</summary>
        private void ShowFromTray()
        {
            if (_settingsForm != null)
            {
                _settingsForm.ShowFromTray();
                return;
            }
            ShowSettings();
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
            if (_miAuto == null || _miStartup == null) return;
            _miAuto.Checked = _cfg.Enabled;
            _miAuto.Text = Lang.T(_cfg.Enabled ? "menuAutoOn" : "menuAutoOff");
            _miStartup.Checked = AutoStart.IsEnabled();
        }

        /// <summary>把统计结果刷到界面（只在 UI 线程调用）。</summary>
        private void ApplyStatus(long size, long count)
        {
            _lastSize = size;
            _lastCount = count;

            string sep = Lang.T("sep");
            string text = Lang.T("rb") + sep + RecycleBin.FormatSize(size) + " / " + RecycleBin.FormatCount(count);
            if (_miStatus != null) _miStatus.Text = text;
            if (_miClean != null) _miClean.Enabled = count > 0 && !_cleaning;

            bool alert = count > 0 && (TriggerSize() || TriggerCount());
            Icon icon = alert ? _iconAlert : _iconNormal;
            if (!ReferenceEquals(_tray.Icon, icon)) _tray.Icon = icon;

            string tip;
            if (_cleaning) tip = Lang.T("tipCleaning");
            else
            {
                tip = "BinTimer · " + text;
                if (!_cfg.Enabled) tip += Lang.T("tipPaused");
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
                catch (Exception ex) { Log.Error(ex); }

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
                catch (Exception ex)
                {
                    // Post 失败说明 UI 消息泵已经没了（正在退出）：只复位标志，但要留痕，
                    // 否则"点了按钮没反应"永远查不出是这一步掉的
                    Log.Warn("query result post failed: " + ex.Message);
                    _querying = false;
                }
            });
        }

        private bool TriggerSize()
        {
            return Policy.SizeTrigger(_cfg.RuleSize, _lastSize, _cfg.SizeMB);
        }

        private bool TriggerCount()
        {
            return Policy.CountTrigger(_cfg.RuleCount, _lastCount, _cfg.Count);
        }

        private bool TriggerTime()
        {
            return Policy.TimeTrigger(_cfg.RuleTime, _lastCount, _cfg.LastClean, _cfg.Hours, DateTime.Now);
        }

        private void OnTick()
        {
            // 这里以前每次巡检都调 EmptyWorkingSet 把工作集强行换出：每次 tick 都有一次短暂缺页，
            // 而且"内存占用"被周期性压回低位，真实增长被掩盖（自动审计的斜率会假性见底）。
            // 现在只在一次清理结束后归还一次内存。
            if (_cleaning) return;
            RequestQuery(EvaluateTriggers, false);
        }

        private void EvaluateTriggers()
        {
            if (!_cfg.Enabled || _cleaning) return;
            if (DateTime.Now < _backoffUntil) return;
            if ((DateTime.Now - _startedAt).TotalSeconds < 15) return;   // 启动缓冲
            if (_lastCount <= 0) return;

            if (TriggerSize() || TriggerCount() || TriggerTime())
            {
                string code;
                if (TriggerSize()) code = History.CodeSize;
                else if (TriggerCount()) code = History.CodeCount;
                else code = History.CodeTime;

                StartClean(true, code, null, _lastSize, _lastCount);
            }
        }

        private void ManualClean()
        {
            if (_cleaning || _querying) return;

            // 回收站条目多的时候 SHQueryRecycleBin 要几百毫秒到几秒，以前在消息循环里同步调用，
            // 点完「立即清理」界面像卡死一样。现在先放后台算，算完再回 UI 线程弹确认。
            _querying = true;
            EnsureUiContext();

            ThreadPool.QueueUserWorkItem(delegate
            {
                long size = 0, count = 0;
                try { RecycleBin.Query(out size, out count); }
                catch (Exception ex) { Log.Error(ex); }

                try
                {
                    _ui.Post(delegate
                    {
                        _querying = false;
                        _lastQueryUtc = DateTime.UtcNow;
                        ApplyStatus(size, count);

                        if (count <= 0)
                        {
                            MessageBox.Show(Lang.T("msgEmptyBin"), "BinTimer",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }

                        DialogResult r = MessageBox.Show(
                            Lang.F("msgConfirmClean", RecycleBin.FormatSize(size), RecycleBin.FormatCount(count), ""),
                            "BinTimer", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
                        if (r != DialogResult.OK) return;

                        StartClean(false, History.CodeManual, null, size, count);
                    }, null);
                }
                catch (Exception ex)
                {
                    // Post 失败说明 UI 消息泵已经没了（正在退出）：只复位标志，但要留痕，
                    // 否则"点了按钮没反应"永远查不出是这一步掉的
                    Log.Warn("query result post failed: " + ex.Message);
                    _querying = false;
                }
            });
        }

        /// <summary>后台线程执行清理，绝不让文件操作阻塞 UI。</summary>
        private void StartClean(bool auto, string code, string arg, long sizeBefore, long countBefore)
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
                        // 高级选项：提权 + 一次性 SYSTEM 计划任务。注意这并不等于"绕过安全软件"：
                        // 实测 360 在 SYSTEM 身份下照样拒绝删回收站（结果里 Denied>0、Blocker=360），
                        // 这条路只对"卡在 ACL/UAC 上"的机器有用，遇到驱动级拦截仍得去加白名单。
                        string msg;
                        int ms;
                        long keepProt;
                        bool blocked;
                        string blocker;
                        bool ok = SystemClean.Launch(_cfg.EffectiveKeepHours, out msg, out ms, out keepProt,
                                                     out blocked, out blocker);
                        res = CleanResult.ForSystem(ok, msg, ms);
                        res.Protected = keepProt;
                        res.Blocked = blocked;
                        res.Blocker = blocker;
                    }
                    else
                    {
                        res = RecycleBin.EmptySilent(_cfg.EffectiveKeepHours, Config.PlanPath);
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex);
                    if (sysMode) res = CleanResult.ForSystem(false, ex.Message, 0);
                }

                try
                {
                    _ui.Post(delegate { FinishClean(auto, code, arg, res, sizeBefore, countBefore); }, null);
                }
                catch
                {
                }
            });
            th.IsBackground = true;
            th.SetApartmentState(ApartmentState.STA);
            th.Start();
        }

        private void FinishClean(bool auto, string code, string arg, CleanResult res, long sizeBefore, long countBefore)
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
            // SYSTEM 通道失败时不能把 Protected 当成“保护期内保留”：那是 worker 顺带报回来的数字，
            // 一旦当成 kept 就会走进下面的“保护期”分支，把“被 360 拦了”错记成“按规则保留”。
            bool sysFailed = sysMode && res != null && !res.SystemOk;
            long keptByRule = (res != null && !sysFailed) ? res.Protected : 0;

            if (removed > 0 || (countAfter == 0 && countBefore > 0))
            {
                History.Add(freed, removed, !auto, code, arg, keptByRule, sysMode, countAfter);
                _cfg.LastClean = DateTime.Now;
                _noProgressCount = 0;
                _blockedBy = null;
                _backoffUntil = DateTime.Now.AddSeconds(Math.Max(30, _cfg.CheckIntervalSec));

                if (_cfg.Notify)
                {
                    string body = Lang.F("balloonBody", RecycleBin.FormatSize(freed), RecycleBin.FormatCount(removed));
                    if (keptByRule > 0) body += Lang.F("balloonKeptLine", keptByRule);
                    if (countAfter > 0) body += Lang.F("balloonLeftLine", RecycleBin.FormatCount(countAfter));
                    _tray.ShowBalloonTip(4000, Lang.T(auto ? "balloonAutoTitle" : "balloonManualTitle"), body, ToolTipIcon.Info);
                }
            }
            else if (keptByRule > 0)
            {
                // 触发条件满足了，但条目全在保护期内：不清、不算失败，重置计时后过一会儿再看
                History.Add(0, 0, !auto, code, arg, keptByRule, sysMode, countAfter);
                _cfg.LastClean = DateTime.Now;
                _noProgressCount = 0;
                _backoffUntil = DateTime.Now.AddMinutes(30);

                if (_cfg.Notify)
                {
                    _tray.ShowBalloonTip(4000, Lang.T("balloonKeepTitle"),
                        Lang.F("balloonKeepBody", keptByRule), ToolTipIcon.Info);
                }
            }
            else if (res != null && res.Blocked)
            {
                // 被安全软件拦截：记录一次，退避 30 分钟，并只提醒一次。
                // 这个分支必须排在 sysMode 前面——SYSTEM 通道同样会被 360 拦，
                // 排在后面就只剩一句“系统通道失败”，看不出是谁拦的。
                string whoRaw = res.Blocker ?? "";
                string who = whoRaw.Length == 0 ? Lang.T("security") : whoRaw;
                _blockedBy = who;
                _noProgressCount++;
                _backoffUntil = DateTime.Now.AddMinutes(30);
                // 记录里存原始名字（空就留空），显示时再按当前语言补“安全软件”
                History.Add(0, 0, !auto, History.CodeBlocked, whoRaw, 0, sysMode, countAfter);

                if ((DateTime.Now - _blockedNotifiedAt).TotalHours >= 6)
                {
                    _blockedNotifiedAt = DateTime.Now;
                    _tray.ShowBalloonTip(8000, Lang.F("balloonBlockTitle", who),
                        Lang.F("balloonBlockBody", who), ToolTipIcon.Warning);
                }
                _tray.Icon = _iconAlert;
            }
            else if (sysMode)
            {
                // SYSTEM 通道没成功：多半是取消了 UAC 或提权被拒，不暂停自动清理，只退避
                string msg = string.IsNullOrEmpty(res.FirstError) ? Lang.T("unknown") : res.FirstError;
                _noProgressCount++;
                _backoffUntil = DateTime.Now.AddMinutes(30);
                History.Add(0, 0, !auto, History.CodeSysFail, null, 0, true, countAfter);

                if (_cfg.Notify && (DateTime.Now - _blockedNotifiedAt).TotalHours >= 1)
                {
                    _blockedNotifiedAt = DateTime.Now;
                    _tray.ShowBalloonTip(7000, Lang.T("balloonSysFailTitle"), msg, ToolTipIcon.Warning);
                }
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
                        _tray.ShowBalloonTip(6000, Lang.T("balloonPausedTitle"),
                            Lang.T("balloonPausedBody"),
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
                MessageBox.Show(Lang.T("msgPreviewFail") + ex.Message, "BinTimer",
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
            catch (Exception ex)
            {
                // 记事本拉不起来时，用户看到的是"点了没反应"，日志里至少能查到原因
                Log.Warn("open text file failed (" + path + "): " + ex.Message);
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
            if (_settingsForm != null)
            {
                _settingsForm.ShowFromTray();
                return;
            }

            SettingsForm f = new SettingsForm(_cfg);
            _settingsForm = f;
            f.FormClosed += delegate
            {
                _settingsForm = null;
                if (f.Saved)
                {
                    _timer.Interval = Math.Max(5, _cfg.CheckIntervalSec) * 1000;
                    _noProgressCount = 0;
                    _backoffUntil = DateTime.MinValue;
                    UpdateMenuState();
                    ApplyStatus(_lastSize, _lastCount);
                }
                RequestQuery(null, true);
                RecycleBin.TrimWorkingSet();
            };
            // 非模态：点最小化只是隐藏，再点托盘图标能原样回来（输入不会丢）
            f.Show();
            f.Activate();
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
                    MessageBox.Show(Lang.T("updBusy"), "BinTimer",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return;
            }

            _busyUpdate = true;
            if (manual)
            {
                _miUpdate.Text = Lang.T("menuUpdateChecking");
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
            _miUpdate.Text = Lang.T("menuUpdate");

            if (info == null)
            {
                if (manual)
                {
                    MessageBox.Show(
                        err != null ? err : Lang.F("updToDate", Updater.CurrentText),
                        "BinTimer", MessageBoxButtons.OK,
                        err != null ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
                }
                return;
            }

            _miUpdate.Text = Lang.F("menuUpdateFound", Updater.Short(info.Version));

            if (!manual)
            {
                _tray.ShowBalloonTip(7000, Lang.F("updBalloonTitle", Updater.Short(info.Version)),
                    Lang.F("updBalloonBody", RecycleBin.FormatSize(info.Size)),
                    ToolTipIcon.Info);
                return;
            }

            string body = Lang.F("updLineCurrent", Updater.CurrentText) + "\r\n" +
                          Lang.F("updLineLatest", Updater.Short(info.Version)) +
                          (info.Size > 0 ? "\r\n" + Lang.F("updLineSize", RecycleBin.FormatSize(info.Size)) : "") +
                          (info.Notes.Length > 0 ? "\r\n\r\n" + Lang.T("updNotes") + "\r\n" + info.Notes : "") +
                          "\r\n\r\n" + Lang.T("updAsk");

            if (MessageBox.Show(body, Lang.T("updFoundTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            {
                StartDownload(info);
            }
        }

        private void StartDownload(UpdateInfo info)
        {
            _busyUpdate = true;
            _miUpdate.Text = Lang.F("menuUpdateDownload", Updater.Short(info.Version));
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
                        _miUpdate.Text = Lang.T("menuUpdate");
                        MessageBox.Show(err, Lang.T("updFailTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    _miUpdate.Text = Lang.T("menuUpdateRestart");
                    DialogResult r = MessageBox.Show(
                        Lang.F("updReadyBody", Updater.Short(info.Version)),
                        Lang.T("updReadyTitle"), MessageBoxButtons.OKCancel, MessageBoxIcon.Information);

                    if (r != DialogResult.OK)
                    {
                        _miUpdate.Text = Lang.T("menuUpdate");
                        return;
                    }

                    string aerr;
                    if (Updater.Apply(file, out aerr))
                    {
                        ExitApp();
                    }
                    else
                    {
                        _miUpdate.Text = Lang.T("menuUpdate");
                        MessageBox.Show(aerr, Lang.T("updFailTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                });
            });
        }

        private void ExitApp()
        {
            StopActivateWatcher();
            StopQuitWatcher();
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
