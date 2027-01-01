using System;
using System.Collections.Generic;

namespace LrcSyncEditor.Core
{
    /// <summary>
    /// 人聲活動曲線的升起點判定。曲線由 MdxEngine 產生 (MDX-Net 人聲粗分離逐幀能量, 0..1),
    /// </summary>
    public static class CurveAligner
    {
        public const double FrameSeconds = 1024.0 / 44100.0;
        public const double RiseThreshold = 0.5;

        public static double FindRise(float[] probs, double fromSec, double toSec, bool last)
        {
            if (probs == null || probs.Length == 0) return double.NaN;
            int from = Math.Max(1, (int)(fromSec / FrameSeconds));
            int to = Math.Min(probs.Length - 1, (int)(toSec / FrameSeconds));
            double found = double.NaN;
            double bestSlope = 0;
            int bestIndex = -1;
            for (int i = from; i <= to; i++)
            {
                if (probs[i - 1] < RiseThreshold && probs[i] >= RiseThreshold)
                {
                    double fraction = (RiseThreshold - probs[i - 1]) / Math.Max(1e-9, probs[i] - probs[i - 1]);
                    found = (i - 1 + fraction) * FrameSeconds;
                    if (!last) return found;
                }
                double slope = probs[i] - probs[i - 1];
                if (slope > bestSlope)
                {
                    bestSlope = slope;
                    bestIndex = i;
                }
            }

            if (bestIndex >= 0 && bestSlope > 0.05)
            {
                double slopePoint = bestIndex * FrameSeconds;
                double boundary = last ? toSec : fromSec;
                if (double.IsNaN(found) || Math.Abs(slopePoint - boundary) < Math.Abs(found - boundary)) return slopePoint;
            }
            return found;
        }

        public static double FindNearestRise(float[] probs, double targetSec, double rangeSec)
        {
            if (probs == null || probs.Length == 0) return double.NaN;
            // 候選就是畫面上的句前線與句後線本身，取距 targetSec 較近者
            double before = FindRise(probs, targetSec - rangeSec, targetSec, true);
            double after = FindRise(probs, targetSec, targetSec + rangeSec, false);
            if (double.IsNaN(before)) return after;
            if (double.IsNaN(after)) return before;
            return Math.Abs(before - targetSec) <= Math.Abs(after - targetSec) ? before : after;
        }

        /// <summary>
        /// 在 targetSec 附近找人聲結束點，曲線由高於 threshold 跌破 threshold 的下降跨越點 (線性插值次幀精度)，取距 targetSec 最近的一次，搜尋範圍 ±toleranceSec。
        /// </summary>
        public static double FindVocalEnd(float[] probs, double targetSec, double toleranceSec, double threshold)
        {
            if (probs == null || probs.Length == 0) return double.NaN;
            int from = Math.Max(1, (int)((targetSec - toleranceSec) / FrameSeconds));
            int to = Math.Min(probs.Length - 1, (int)((targetSec + toleranceSec) / FrameSeconds));
            double best = double.NaN;
            double bestDistance = double.MaxValue;
            for (int i = from; i <= to; i++)
            {
                if (probs[i - 1] >= threshold && probs[i] < threshold)
                {
                    double fraction = (probs[i - 1] - threshold) / Math.Max(1e-9, probs[i - 1] - probs[i]);
                    double end = (i - 1 + fraction) * FrameSeconds;
                    double distance = Math.Abs(end - targetSec);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = end;
                    }
                }
            }
            return best;
        }

        public static void AlignAllToRise(float[] probs, IList<LyricClip> clips, int mode, double toleranceSec, double emptyEndThreshold, double readySeconds, double nearestRangeSec, out int aligned, out int skipped)
        {
            AlignToRise(probs, clips, null, mode, toleranceSec, emptyEndThreshold, readySeconds, nearestRangeSec, out aligned, out skipped);
        }

        /// <summary>
        /// 只對齊 selected 集合內的行(null = 全部)。
        /// </summary>
        public static void AlignSelectedToRise(float[] probs, IList<LyricClip> clips, HashSet<LyricClip> selected, int mode, double toleranceSec, double emptyEndThreshold, double readySeconds, double nearestRangeSec, out int aligned, out int skipped)
        {
            AlignToRise(probs, clips, selected, mode, toleranceSec, emptyEndThreshold, readySeconds, nearestRangeSec, out aligned, out skipped);
        }

        private static void AlignToRise(float[] probs, IList<LyricClip> clips, HashSet<LyricClip> selected, int mode, double toleranceSec, double emptyEndThreshold, double readySeconds, double nearestRangeSec, out int aligned, out int skipped)
        {
            aligned = 0;
            skipped = 0;
            if (clips == null) return;
            for (int i = 0; i < clips.Count; i++)
            {
                LyricClip clip = clips[i];
                if (selected != null && !selected.Contains(clip))
                {
                    continue;
                }

                // 曲線只算到 readySeconds，之後的行跳過，邊界附近也跳過，避免未算區的 0 被誤判人聲結束。
                if (clip.Time > readySeconds - 0.6)
                {
                    if (!clip.IsEmpty) skipped++;
                    continue;
                }
                if (probs == null || probs.Length == 0)
                {
                    if (!clip.IsEmpty) skipped++;
                    continue;
                }

                // 空行截斷標記永遠對齊人聲結束點，不跟隨句前/句後線選擇。
                double rise;
                if (clip.IsEmpty) rise = FindVocalEnd(probs, clip.Time, toleranceSec, emptyEndThreshold);
                else if (mode == 2) rise = FindNearestRise(probs, clip.Time, nearestRangeSec);
                else if (mode == 1) rise = FindRise(probs, clip.Time, clip.Time + nearestRangeSec, false);
                else rise = FindRise(probs, clip.Time - nearestRangeSec, clip.Time, true);

                double maxMove = toleranceSec;
                if (mode == 2 && !clip.IsEmpty) maxMove = nearestRangeSec;
                if (double.IsNaN(rise) || Math.Abs(rise - clip.Time) > maxMove)
                {
                    skipped++;
                    continue;
                }
                double minTime = i > 0 ? clips[i - 1].Time + 0.12 : 0.0;
                double maxTime = i + 1 < clips.Count ? clips[i + 1].Time - 0.12 : double.MaxValue;
                if (rise < minTime || rise > maxTime)
                {
                    skipped++;
                    continue;
                }

                clip.DeltaMs = (rise - clip.Time) * 1000.0;
                clip.Time = rise;
                clip.NeedsReview = false;
                aligned++;
            }
        }

        public static bool TrySnapToRise(float[] probs, IList<double> clipTimes, double targetSec, double toleranceSec, double rangeSec, double? anchorClipTime, out double snappedSec, out bool isRiseAfter, out double offsetMs)
        {
            snappedSec = targetSec;
            isRiseAfter = false;
            offsetMs = double.NaN;
            if (probs == null || probs.Length == 0 || clipTimes == null)
            {
                return false;
            }
            double bestTime = double.NaN;
            bool bestIsRiseAfter = false;
            double bestDistance = double.MaxValue;
            foreach (double clipTime in clipTimes)
            {
                // 有指定正在同步的行時只考慮該行的兩條線，避免貼到相鄰行的升起點。
                if (anchorClipTime.HasValue && Math.Abs(clipTime - anchorClipTime.Value) > 1e-9) continue;

                double riseBefore = FindRise(probs, clipTime - rangeSec, clipTime, true);
                double riseAfter = FindRise(probs, clipTime, clipTime + rangeSec, false);
                if (!double.IsNaN(riseBefore) && Math.Abs(riseBefore - targetSec) < bestDistance)
                {
                    bestDistance = Math.Abs(riseBefore - targetSec);
                    bestTime = riseBefore;
                    bestIsRiseAfter = false;
                }
                if (!double.IsNaN(riseAfter) && Math.Abs(riseAfter - targetSec) < bestDistance)
                {
                    bestDistance = Math.Abs(riseAfter - targetSec);
                    bestTime = riseAfter;
                    bestIsRiseAfter = true;
                }
            }
            if (double.IsNaN(bestTime)) return false;
            offsetMs = (bestTime - targetSec) * 1000.0;
            if (bestDistance > toleranceSec) return false;
            snappedSec = bestTime;
            isRiseAfter = bestIsRiseAfter;
            return true;
        }
    }
}
