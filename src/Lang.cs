using System;
using System.Collections.Generic;

namespace BinTimer
{
    /// <summary>
    /// 界面文案表：一个 key 一份中文 + 一份英文。
    /// 语言切换只改 Lang.Code，然后由 Lang.Changed 通知各窗口重新取文案，
    /// 不需要重建控件、也不会丢掉用户正在编辑的数值。
    /// </summary>
    internal static class Lang
    {
        public const string Zh = "zh";
        public const string En = "en";

        private static string _code = Zh;

        /// <summary>语言变化时触发（托盘菜单、设置窗口、记录窗口都靠它刷新）。</summary>
        public static event EventHandler Changed;

        public static string Code
        {
            get { return _code; }
        }

        public static bool IsEn
        {
            get { return _code == En; }
        }

        public static void Set(string code)
        {
            _code = (code == En) ? En : Zh;
        }

        /// <summary>切换语言并通知所有窗口；返回值是切换后的语言代码。</summary>
        public static string Toggle()
        {
            _code = (_code == En) ? Zh : En;
            if (Changed != null) Changed(null, EventArgs.Empty);
            return _code;
        }

        public static string T(string key)
        {
            string[] v = Map[key];
            if (v == null) return key;
            return IsEn ? v[1] : v[0];
        }

        public static string F(string key, params object[] args)
        {
            string s = T(key);
            for (int i = 0; i < args.Length; i++)
            {
                s = s.Replace("{" + i + "}", args[i] == null ? "" : args[i].ToString());
            }
            return s;
        }

        /// <summary>标题栏语言按钮的文字：显示“点它以后会变成什么”。</summary>
        public static string SwitchLabel
        {
            get { return IsEn ? "中" : "EN"; }
        }

        private static readonly Dictionary<string, string[]> Map = BuildMap();

        private static Dictionary<string, string[]> BuildMap()
        {
            Dictionary<string, string[]> m = new Dictionary<string, string[]>(StringComparer.Ordinal);

            // -------- 通用 --------
            m["rb"] = new string[] { "回收站", "Recycle bin" };

            // -------- 托盘 --------
            m["trayName"] = new string[] { "BinTimer 回收站自动清理", "BinTimer · recycle bin cleaner" };
            m["menuScanning"] = new string[] { "回收站：统计中…", "Recycle bin: scanning…" };
            m["menuCleanNow"] = new string[] { "立即清理回收站", "Empty recycle bin now" };
            m["menuSettings"] = new string[] { "设置…", "Settings…" };
            m["menuHistory"] = new string[] { "清理记录…", "History…" };
            m["menuPreview"] = new string[] { "试运行（看看会清掉什么）", "Dry run (see what would go)" };
            m["menuLastPlan"] = new string[] { "上次清理清单", "Last clean list" };
            m["menuOpenBin"] = new string[] { "打开回收站", "Open recycle bin" };
            m["menuAutoOn"] = new string[] { "启用自动清理", "Enable auto clean" };
            m["menuAutoOff"] = new string[] { "已暂停自动清理（点击恢复）", "Auto clean paused (click to resume)" };
            m["menuStartup"] = new string[] { "开机自动启动", "Start with Windows" };
            m["menuConfigDir"] = new string[] { "打开配置目录", "Open config folder" };
            m["menuUpdate"] = new string[] { "检查更新…", "Check for updates…" };
            m["menuExit"] = new string[] { "退出", "Exit" };
            m["menuUpdateChecking"] = new string[] { "正在检查更新…", "Checking for updates…" };
            m["menuUpdateFound"] = new string[] { "发现新版本 v{0}，点击更新", "v{0} available — click to update" };
            m["menuUpdateDownload"] = new string[] { "正在下载 v{0}…", "Downloading v{0}…" };
            m["menuUpdateRestart"] = new string[] { "重启完成更新…", "Restarting to update…" };

            m["tipCleaning"] = new string[] { "BinTimer｜正在清理回收站…", "BinTimer | cleaning recycle bin…" };
            m["tipPaused"] = new string[] { "（自动清理已暂停）", " (auto clean paused)" };

            // -------- 清理提示 --------
            m["msgEmptyBin"] = new string[] { "回收站已经是空的了。", "The recycle bin is already empty." };
            m["msgConfirmClean"] = new string[] {
                "确定要清空回收站吗？\r\n\r\n当前：{0} / {1}\r\n此操作不可撤销。{2}",
                "Empty the recycle bin now?\r\n\r\nCurrent: {0} / {1}\r\nThis cannot be undone.{2}" };
            m["msgConfirmCleanSys"] = new string[] {
                "\r\n将以管理员身份执行（会弹出一次授权）。",
                "\r\nWill run as administrator (one elevation prompt)." };

            m["balloonAutoTitle"] = new string[] { "已自动清理回收站", "Recycle bin cleaned automatically" };
            m["balloonManualTitle"] = new string[] { "已清理回收站", "Recycle bin cleaned" };
            m["balloonBody"] = new string[] { "释放 {0}，清除 {1}。", "Freed {0}, removed {1}." };
            m["balloonKeptLine"] = new string[] { "\r\n保留了最近删除的 {0} 项。", "\r\nKept {0} recently deleted item(s)." };
            m["balloonLeftLine"] = new string[] { "\r\n仍有 {0} 未清掉。", "\r\n{0} item(s) still remain." };
            m["balloonKeepTitle"] = new string[] { "暂不清空回收站", "Recycle bin left alone" };
            m["balloonKeepBody"] = new string[] {
                "回收站里的 {0} 项都是最近删除的，已按保护规则保留。",
                "{0} item(s) were deleted recently and kept by the protection rule." };
            m["balloonSysFailTitle"] = new string[] { "以管理员身份清理失败", "Administrator clean failed" };
            m["balloonBlockTitle"] = new string[] { "清理被 {0} 拦截", "Cleaning blocked by {0}" };
            m["balloonBlockBody"] = new string[] {
                "删除请求被安全软件拒绝（连新建的测试文件都删不掉）。\r\n请把 BinTimer.exe 加入 {0} 的信任区，或在它的防护设置里关闭“回收站/文件保护”。",
                "The delete request was refused (even a freshly created test file could not be removed).\r\nAdd BinTimer.exe to the trusted list of {0}, or turn off its “recycle bin / file protection”." };
            m["balloonPausedTitle"] = new string[] { "已暂停自动清理", "Auto clean paused" };
            m["balloonPausedBody"] = new string[] {
                "多次清理都没有删掉任何项目，自动清理已暂停。\r\n右键托盘图标 → 设置 可重新开启。",
                "Several attempts removed nothing, so auto clean is paused.\r\nRight-click the tray icon → Settings to turn it back on." };

            m["security"] = new string[] { "安全软件", "a security tool" };
            m["unknown"] = new string[] { "未知原因", "unknown reason" };

            // -------- 清理原因（写入记录） --------
            m["reasonSize"] = new string[] { "容量达到上限", "size limit" };
            m["reasonCount"] = new string[] { "文件数量达到上限", "item limit" };
            m["reasonTime"] = new string[] { "距上次清理已到时间", "time limit" };
            m["reasonManual"] = new string[] { "手动清理", "manual clean" };
            m["reasonAuto"] = new string[] { "自动清理", "auto clean" };
            m["reasonSysTag"] = new string[] { "·管理员", "·ADMIN" };
            m["reasonSysFail"] = new string[] { "管理员清理失败", "Administrator clean failed" };
            m["reasonBlocked"] = new string[] { "被拦截：{0}", "Blocked by {0}" };
            m["reasonKeep"] = new string[] { "·保留{0}项", "·kept {0}" };

            // -------- 更新 --------
            m["updBusy"] = new string[] { "正在处理上一次的更新请求，请稍候。", "Another update is still running, please wait." };
            m["updToDate"] = new string[] { "已经是最新版本（v{0}）。", "You are on the latest version (v{0})." };
            m["updBalloonTitle"] = new string[] { "BinTimer 有新版本 v{0}", "BinTimer v{0} is available" };
            m["updBalloonBody"] = new string[] {
                "右键托盘图标 → 检查更新，可以一键升级（约 {0}）。",
                "Right-click the tray icon → Check for updates to upgrade in one click (about {0})." };
            m["updFoundTitle"] = new string[] { "发现新版本", "Update available" };
            m["updLineCurrent"] = new string[] { "当前版本：v{0}", "Current: v{0}" };
            m["updLineLatest"] = new string[] { "最新版本：v{0}", "Latest: v{0}" };
            m["updLineSize"] = new string[] { "文件大小：{0}", "Size: {0}" };
            m["updNotes"] = new string[] { "更新内容：", "What's new:" };
            m["updAsk"] = new string[] { "现在就下载并更新？（完成后程序会自动重启）", "Download and update now? (The app restarts when done.)" };
            m["updFailTitle"] = new string[] { "更新失败", "Update failed" };
            m["updReadyTitle"] = new string[] { "更新就绪", "Ready to update" };
            m["updReadyBody"] = new string[] {
                "v{0} 已下载并通过 SHA256 校验。\r\n\r\n点“确定”后会立即退出并替换程序文件，约 3 秒后自动重新启动。",
                "v{0} downloaded and passed SHA256 verification.\r\n\r\nClick OK to exit, replace the program file, and restart in about 3 seconds." };

            // -------- 设置窗口 --------
            m["setTitle"] = new string[] { "BinTimer", "BinTimer" };
            m["lnkHistory"] = new string[] { "清理记录", "History" };
            m["secAuto"] = new string[] { "自动清理", "AUTO CLEAN" };
            m["secOpt"] = new string[] { "选项", "OPTIONS" };
            m["ruleSize"] = new string[] { "占用容量达到", "Size over" };
            m["ruleCount"] = new string[] { "文件数量达到", "Items over" };
            m["ruleTime"] = new string[] { "距上次清理超过", "Last clean over" };
            m["unitItems"] = new string[] { "项", "items" };
            m["unitHours"] = new string[] { "小时", "hours" };
            m["optNotify"] = new string[] { "清理后弹出通知", "Notify after cleaning" };
            m["optStartup"] = new string[] { "开机自动启动", "Start with Windows" };
            m["optSystem"] = new string[] { "以管理员身份清理", "Clean as administrator" };
            m["hintUac"] = new string[] { "", "" };
            m["keepLabel"] = new string[] { "保护最近", "Protect last" };
            m["keepUnit"] = new string[] { "小时内删除", "hours" };
            m["intLabel"] = new string[] { "检查间隔", "Check interval" };
            m["unitSec"] = new string[] { "秒", "sec" };
            m["btnCleanNow"] = new string[] { "立即清理", "Clean now" };
            m["btnCleaning"] = new string[] { "清理中…", "Cleaning…" };
            m["btnCancel"] = new string[] { "取消", "Cancel" };
            m["btnSave"] = new string[] { "保存", "Save" };
            m["msgSaved"] = new string[] { "保存成功", "Saved" };
            m["rbStatus"] = new string[] { "回收站  {0} · {1}", "Recycle bin  {0} · {1}" };
            m["footNever"] = new string[] { "尚未清理", "Never cleaned" };
            m["footLast"] = new string[] { "上次清理 {0}", "Last clean {0}" };
            m["modeSys"] = new string[] { "管理员模式", "Administrator mode" };
            m["modeOn"] = new string[] { "自动清理运行中", "Auto clean running" };
            m["modeOff"] = new string[] { "自动清理已暂停", "Auto clean paused" };
            m["msgNeedRule"] = new string[] {
                "请至少启用一条清理规则。\r\n如暂时不想自动清理，可在托盘菜单里暂停。",
                "Enable at least one rule.\r\nTo pause auto cleaning for a while, use the tray menu." };
            m["msgStartupFail"] = new string[] { "设置开机启动失败，可能被安全软件拦截。", "Could not change auto-start; a security tool may have blocked it." };
            m["footEmpty"] = new string[] { "回收站是空的，无需清理", "Recycle bin is empty — nothing to clean" };
            m["footCleaning"] = new string[] { "正在清空回收站，请稍候…", "Emptying the recycle bin, please wait…" };
            m["footErr"] = new string[] { "清理出错：{0}", "Clean failed: {0}" };
            m["footCleaned"] = new string[] { "已清理 {0} · {1}", "Cleaned {0} · {1}" };
            m["footKeptTail"] = new string[] { " · 保留 {0} 项", " · kept {0}" };
            m["footLeftTail"] = new string[] { " · 剩 {0}", " · {0} left" };
            m["footKept"] = new string[] {
                "这 {0} 项都是最近删除的，已按保护规则保留",
                "All {0} item(s) were deleted recently and kept by the protection rule" };
            m["footSysFail"] = new string[] { "以管理员身份清理失败：{0}", "Administrator clean failed: {0}" };
            m["footBlocked"] = new string[] {
                "清理被 {0} 拦截，请勾选上方“以管理员身份清理”后重试",
                "Blocked by {0}. Tick “Clean as administrator” above and retry." };
            m["footNoDelete"] = new string[] {
                "没有删除任何项目，可能被占用或需要更高权限",
                "Nothing was deleted — in use, or needs higher privileges" };

            // -------- 清理记录窗口 --------
            m["hisTitle"] = new string[] { "清理记录", "Clean history" };
            m["hisClear"] = new string[] { "清空记录", "Clear all" };
            m["hisEmpty"] = new string[] { "还没有清理记录", "No records yet" };
            m["hisSumNone"] = new string[] { "暂无记录", "No records" };
            m["hisSum"] = new string[] {
                "共 {0} 条   ·   累计释放 {1}   ·   {2}",
                "{0} records   ·   freed {1}   ·   {2}" };
            m["hisClearConfirm"] = new string[] {
                "确定清空全部清理记录吗？\r\n\r\n只删除记录文本，不会影响回收站里的文件。",
                "Clear the whole history?\r\n\r\nOnly the log text is deleted; files in the recycle bin are untouched." };
            m["hisClose"] = new string[] { "关闭", "Close" };
            m["hisFreed"] = new string[] { "释放 {0}   ·   清除 {1}", "Freed {0}   ·   removed {1}" };
            m["hisLeft"] = new string[] { "   ·   剩余 {0}", "   ·   {0} left" };
            m["hisKept"] = new string[] { "   ·   保留 {0}", "   ·   kept {0}" };

            // -------- 标题栏 --------
            m["barLangTip"] = new string[] { "切换到英文界面", "Switch to Chinese" };
            m["barMinTip"] = new string[] { "最小化到托盘", "Minimize to tray" };

            return m;
        }
    }
}
