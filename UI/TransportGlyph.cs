using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LrcSyncEditor.UI
{
    /// <summary>
    /// 傳輸按鈕圖形 GDI+ 實心向量繪製，任意 DPI 色彩跟隨系統。
    /// </summary>
    public static class TransportGlyph
    {
        /// <summary>
        /// 傳輸按鈕實心圖形: 0 上一行, 1 播放, 2 暫停, 3 停止, 4 下一行。幾何比例以按鈕短邊為基準，抗鋸齒填色，停用時用系統灰字色。
        /// </summary>
        public static void Draw(Graphics graphics, Button button, int kind)
        {
            float size = Math.Min(button.Width, button.Height) * 0.38f;
            float cx = button.Width / 2f;
            float cy = button.Height / 2f;
            float half = size / 2f;
            Color color = button.Enabled ? SystemColors.ControlText : SystemColors.GrayText;
            var oldMode = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(color))
            {
                if (kind == 1)
                {
                    graphics.FillPolygon(brush, new[]
                    {
                        new PointF(cx - half * 0.75f, cy - half),
                        new PointF(cx - half * 0.75f, cy + half),
                        new PointF(cx + half, cy)
                    });
                }
                else if (kind == 2)
                {
                    float bar = size * 0.32f;
                    graphics.FillRectangle(brush, cx - half, cy - half, bar, size);
                    graphics.FillRectangle(brush, cx + half - bar, cy - half, bar, size);
                }
                else if (kind == 3)
                {
                    graphics.FillRectangle(brush, cx - half * 0.85f, cy - half * 0.85f, size * 0.85f, size * 0.85f);
                }
                else
                {
                    float bar = size * 0.22f;
                    float triHalf = half;
                    if (kind == 0)
                    {
                        graphics.FillRectangle(brush, cx - half, cy - half, bar, size);
                        graphics.FillPolygon(brush, new[]
                        {
                            new PointF(cx + half, cy - triHalf),
                            new PointF(cx + half, cy + triHalf),
                            new PointF(cx - half + bar + size * 0.08f, cy)
                        });
                    }
                    else
                    {
                        graphics.FillPolygon(brush, new[]
                        {
                            new PointF(cx - half, cy - triHalf),
                            new PointF(cx - half, cy + triHalf),
                            new PointF(cx + half - bar - size * 0.08f, cy)
                        });
                        graphics.FillRectangle(brush, cx + half - bar, cy - half, bar, size);
                    }
                }
            }
            graphics.SmoothingMode = oldMode;
        }
    }
}
