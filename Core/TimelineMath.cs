using System;
using System.Globalization;

namespace LrcSyncEditor.Core
{
    /// <summary>
    /// 時間軸純計算邏輯，刻度間隔圖磚幾何，與繪製分離。
    /// </summary>
    public static class TimelineMath
    {
        /// <summary>刻度標籤間隔階梯(秒)。</summary>
        public static readonly double[] RulerIntervals =
        {
            0.1, 0.25, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 900, 1800, 3600
        };

        /// <summary>
        /// 依縮放選刻度標籤間隔，取階梯中第一個使標籤像素間距不小於 minSpacingPx 的間隔保證標籤不重疊。縮小到全曲自動用大間隔，放大到細節自動用小間隔。
        /// </summary>
        public static double ChooseRulerInterval(double secondsPerPixel, double minSpacingPx)
        {
            if (secondsPerPixel <= 0) return RulerIntervals[0];
            foreach (double candidate in RulerIntervals)
            {
                if (candidate / secondsPerPixel >= minSpacingPx)
                {
                    return candidate;
                }
            }
            return RulerIntervals[RulerIntervals.Length - 1];
        }


        /// <summary>
        /// 小刻度間隔，標籤間隔的五分之一對齊階梯值，小刻度線可密，只有文字標籤受間距限制。
        /// </summary>
        public static double ChooseMinorTickInterval(double labelInterval)
        {
            double minor = labelInterval / 5.0;
            double best = RulerIntervals[0];
            foreach (double candidate in RulerIntervals)
            {
                if (candidate <= minor + 1e-9) best = candidate;
            }
            return best;
        }


        /// <summary>
        /// 刻度標籤格式依間隔調整，小於 1 秒顯示十分之一秒。
        /// </summary>
        public static string FormatRulerLabel(double seconds, double interval)
        {
            if (seconds < 0) seconds = 0;
            if (interval < 1.0)
            {
                int totalTenths = (int)Math.Round(seconds * 10.0);
                int minutes = totalTenths / 600;
                int restTenths = totalTenths % 600;
                return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}.{2}", minutes, restTenths / 10, restTenths % 10);
            }
            int totalSeconds = (int)Math.Round(seconds);
            if (totalSeconds >= 3600)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", totalSeconds / 3600, totalSeconds % 3600 / 60, totalSeconds % 60);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", totalSeconds / 60, totalSeconds % 60);
        }

        /// <summary>
        /// 圖磚寬度可見寬三倍，上限 4096px，但永遠不小於可見寬，否則可見區右側必然超出圖磚變黑。
        /// </summary>
        public static int ComputeTileWidth(int viewWidth)
        {
            if (viewWidth <= 0) return 0;
            long desired = (long)viewWidth * 3;
            int cap = Math.Max(4096, viewWidth);
            long width = Math.Min(cap, Math.Max(viewWidth, desired));
            return (int)width;
        }


        /// <summary>
        /// 圖磚左側預留邊距，剩餘寬度左右均分使圖磚置於可見區中央。
        /// </summary>
        public static int TileLeftMarginPx(int tileWidth, int viewWidth)
        {
            return Math.Max(0, (tileWidth - viewWidth) / 2);
        }

        /// <summary>
        /// 圖磚起始時間，可見區左緣往左預留邊距，不小於 0。
        /// </summary>
        public static double TileStartTime(double viewStart, double secondsPerPixel, int tileWidth, int viewWidth)
        {
            double margin = TileLeftMarginPx(tileWidth, viewWidth) * secondsPerPixel;
            return Math.Max(0.0, viewStart - margin);
        }


        public const int ContrastSliderMinimumPosition = 0;
        public const int ContrastSliderNeutralPosition = 1;
        public const int ContrastSliderMaximumGammaPosition = 7;
        public const int ContrastSliderMaximumPosition = 8;
        public const int ContrastSliderDefaultPosition = 3;
        public const double HighlightBoostThreshold = 0.65;

        private static readonly double[] ContrastGammaStops =
        {
            0.90, 1.00, 1.30, 1.60, 1.95, 2.30,
            2.65, 3.00, 3.00
        };

        private static readonly double[] HighlightBoostStops =
        {
            0.0, 0.0, 0.0, 0.0, 0.0, 0.0,
            0.0, 0.0, 1.15
        };

        public static int ClampContrastSliderPosition(int position)
        {
            return Math.Max(ContrastSliderMinimumPosition, Math.Min(ContrastSliderMaximumPosition, position));
        }

        /// <summary>控制桿格位對應的對比 gamma。</summary>
        public static double ContrastGammaAtPosition(int position)
        {
            return ContrastGammaStops[ClampContrastSliderPosition(position)];
        }

        public static double HighlightBoostAtPosition(int position)
        {
            return HighlightBoostStops[ClampContrastSliderPosition(position)];
        }

        public static string ContrastSliderLabel(int position)
        {
            int clamped = ClampContrastSliderPosition(position);
            int offset = clamped - ContrastSliderNeutralPosition;
            if (offset > 0)
            {
                return Strings.Format("TextSpectrogramContrast0", offset);
            }
            return Strings.Format("TextSpectrogramContrast02", offset);
        }

        public static int ContrastSliderPositionFromPreviousStop(int previousStop)
        {
            if (previousStop <= ContrastSliderMaximumGammaPosition)
            {
                return Math.Max(ContrastSliderMinimumPosition, previousStop);
            }
            return ContrastSliderMaximumPosition;
        }

        public static int PreviousContrastSliderStop(int position)
        {
            int clamped = ClampContrastSliderPosition(position);
            return clamped > ContrastSliderMaximumGammaPosition ? 11 : clamped;
        }

        public static int ContrastSliderPositionFromGamma(double gamma)
        {
            int best = ContrastSliderMinimumPosition;
            double bestDiff = double.MaxValue;
            for (int i = 0; i <= ContrastSliderMaximumGammaPosition; i++)
            {
                double diff = Math.Abs(ContrastGammaStops[i] - gamma);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = i;
                }
            }
            return best;
        }

        public static int ContrastSliderPositionFromLegacyPosition(int legacyPosition)
        {
            if (legacyPosition <= 4)
            {
                double gamma = 0.8 + 0.05 * Math.Max(0, legacyPosition);
                return ContrastSliderPositionFromGamma(gamma);
            }
            if (legacyPosition <= 44)
            {
                double gamma = 1.0 + 0.05 * (legacyPosition - 4);
                return ContrastSliderPositionFromGamma(gamma);
            }

            return ContrastSliderMaximumPosition;
        }

        public static int LegacyContrastSliderPosition(int position)
        {
            int[] legacy =
            {
                2, 4, 10, 16, 23, 30, 37, 44, 60
            };
            return legacy[ClampContrastSliderPosition(position)];
        }

        public static double ApplySpectrogramContrast(double value, double gamma)
        {
            return ApplySpectrogramContrast(value, gamma, 0.0);
        }

        public static double ApplySpectrogramContrast(
            double value, double gamma, double highlight)
        {
            if (value <= 0.0) return 0.0;
            if (value >= 1.0) return 1.0;
            if (gamma < 0.5) gamma = 0.5;
            if (gamma > 3.0) gamma = 3.0;
            double mapped = Math.Pow(value, gamma);
            if (highlight <= 0.0 || value <= HighlightBoostThreshold)
            {
                return mapped;
            }
            if (highlight > 1.25) highlight = 1.25;
            double t = (value - HighlightBoostThreshold) / (1.0 - HighlightBoostThreshold);
            double factor = Math.Min(1.0, highlight * Math.Sqrt(t));
            return mapped + (1.0 - mapped) * factor;
        }

        /// <summary>
        /// 對比色階 LUT，強度 0～255 映射到對比後強度。
        /// </summary>
        public static byte[] BuildContrastLut(double gamma)
        {
            return BuildContrastLut(gamma, 0.0);
        }

        /// <summary>
        /// 對比加高亮增強色階 LUT。
        /// </summary>
        public static byte[] BuildContrastLut(
            double gamma, double highlight)
        {
            var lut = new byte[256];
            for (int i = 0; i < 256; i++)
            {
                double mapped = ApplySpectrogramContrast(i / 255.0, gamma, highlight);
                lut[i] = (byte)Math.Round(mapped * 255.0);
            }
            return lut;
        }

        /// <summary>
        /// 依控制桿刻度位置建立色階 LUT。
        /// </summary>
        public static byte[] BuildContrastLutAtPosition(int position)
        {
            return BuildContrastLut(ContrastGammaAtPosition(position), HighlightBoostAtPosition(position));
        }


        /// <summary>
        /// 圖磚是否完整覆蓋可見區。
        /// <summary>
        public static bool TileCovers(double tileStartTime, int tileWidth, double secondsPerPixel, double viewStart, int viewWidth)
        {
            double viewEnd = viewStart + viewWidth * secondsPerPixel;
            double tileEnd = tileStartTime + tileWidth * secondsPerPixel;
            return tileStartTime <= viewStart + 1e-9 && tileEnd >= viewEnd - 1e-9;
        }
    }
}
