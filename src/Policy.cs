using System;

namespace BinTimer
{
    /// <summary>
    /// 纯判定策略：三条规则是否触发、条目是否落在保护期内。
    /// 不依赖 UI、回收站或文件系统，方便脱离界面做单元测试。
    /// </summary>
    public static class Policy
    {
        public const double BytesPerMB = 1024.0 * 1024.0;

        /// <summary>规则一：回收站占用容量是否达到阈值（MB）。</summary>
        public static bool SizeTrigger(bool enabled, long lastBytes, double sizeMB)
        {
            return enabled && lastBytes >= (long)(sizeMB * BytesPerMB);
        }

        /// <summary>规则二：回收站条目数是否达到阈值。</summary>
        public static bool CountTrigger(bool enabled, long lastCount, long countThreshold)
        {
            return enabled && lastCount >= countThreshold;
        }

        /// <summary>规则三：距上次清理是否超过阈值小时数（回收站非空才参与）。</summary>
        public static bool TimeTrigger(bool enabled, long lastCount, DateTime lastClean, double hours, DateTime now)
        {
            if (!enabled || lastCount <= 0) return false;
            if (lastClean == DateTime.MinValue) return false;
            return (now - lastClean).TotalHours >= hours;
        }

        /// <summary>该条目是否落在保护期内（删除时间 ≥ 当前时刻 − keepHours）；keepHours ≤ 0 视为不保护。</summary>
        public static bool IsProtected(DateTime deletedUtc, double keepHours, DateTime nowUtc)
        {
            if (keepHours <= 0) return false;
            DateTime cutoff = nowUtc.AddHours(-keepHours);
            return deletedUtc >= cutoff;
        }
    }
}
