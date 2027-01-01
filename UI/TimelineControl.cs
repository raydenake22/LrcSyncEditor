using LrcSyncEditor.Core;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LrcSyncEditor.UI
{
    public sealed class SpectrogramLane
    {
        public string Label;
        public Spectrogram Spec;
    }

    public sealed class TimelineControl : Control
    {
        private int _rulerHeightCache;
        private int _rulerDpiCache;

        private int _currentDpi = 96;

        private int CurrentDpi
        {
            get { return _currentDpi; }
        }

        private void RefreshDpi()
        {
            try
            {
                using (Graphics g = CreateGraphics())
                {
                    _currentDpi = Math.Max(96, (int)Math.Round(g.DpiX));
                }
            }
            catch
            {
                _currentDpi = 96;
            }
            _rulerDpiCache = 0;
            _lyricDpiCache = 0;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RefreshDpi();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x02E0) RefreshDpi(); // WM_DPICHANGED 視窗移到不同 DPI 螢幕時重量測
            base.WndProc(ref m);
        }

        private double DpiScale
        {
            get { return Math.Max(1.0, CurrentDpi / 96.0); }
        }

        private int _lyricLaneHeightCache;
        private int _lyricDpiCache;

        private int LyricLaneHeight
        {
            get
            {
                if (_lyricDpiCache != CurrentDpi || _lyricLaneHeightCache <= 0)
                {
                    int clipTextHeight = TextRenderer.MeasureText(Strings.T("TextLyrics"), _clipFont).Height;
                    int deltaTextHeight = TextRenderer.MeasureText("+0 ms", _deltaFont).Height;
                    _lyricLaneHeightCache = clipTextHeight + deltaTextHeight + (int)Math.Round(26 * DpiScale);
                    _lyricDpiCache = CurrentDpi;
                }
                return _lyricLaneHeightCache;
            }
        }

        private int RulerHeight
        {
            get
            {
                if (_rulerDpiCache != CurrentDpi || _rulerHeightCache <= 0)
                {
                    int textHeight = TextRenderer.MeasureText("00:00.0", _rulerFont).Height;
                    _rulerHeightCache = textHeight + (int)Math.Round(10 * DpiScale);
                    _rulerDpiCache = CurrentDpi;
                }
                return _rulerHeightCache;
            }
        }


        private const double MinFrequency = 50.0;
        private const double MaxFrequency = 12000.0;

        private List<SpectrogramLane> _lanes = new List<SpectrogramLane>();
        private int _lanesVersion;
        private readonly object _tileLock = new object();
        private Bitmap _tileBitmap;
        private bool _tileDisposed;
        private byte[] _tileIntensity;
        private int _tileWidth;
        private int _tileHeight;
        private int _spectrogramContrastPosition = TimelineMath.ContrastSliderDefaultPosition;
        private byte[] _contrastLut = TimelineMath.BuildContrastLutAtPosition(TimelineMath.ContrastSliderDefaultPosition);
        private double _tileStartTime;
        private double _tileSecondsPerPixel;
        private string _tileKey = string.Empty;
        private double _tileDirtyStartTime = double.NaN;
        private double _tileDirtyEndTime = double.NaN;

        private double _viewStart;
        private double _secondsPerPixel = 0.02;
        private double _playheadTime;
        private LyricClip _selectedClip;
        private bool _logScale = true;
        private int _fftSize = Spectrogram.DefaultFftSize;

        private LyricClip _dragClip;
        private double _dragGrabOffset;
        private double _dragOriginalTime;
        private double _dragRiseBefore = double.NaN;
        private double _dragRiseAfter = double.NaN;
        private bool _dragEditStarted;
        private bool _seekDragging;

        private readonly HashSet<LyricClip> _selectedClips = new HashSet<LyricClip>();
        private List<LyricClip> _dragGroup;
        private List<double> _dragGroupOriginalTimes;
        private bool _bandSelecting;
        private bool _bandMoved;
        private Point _bandStart;
        private Point _bandCurrent;

        private readonly Font _rulerFont = new Font("Segoe UI", 8f);
        private readonly Font _laneFont = new Font("Segoe UI", 8f, FontStyle.Bold);
        private readonly Font _clipFont = new Font("Segoe UI", 9f);
        private readonly Font _deltaFont = new Font("Segoe UI", 8f);

        private static readonly int[] Palette = BuildPalette();
        private static readonly Color RiseBeforeColor = Color.FromArgb(0xFF, 0x00, 0xFF);
        private static readonly Color RiseAfterColor = Color.FromArgb(0x00, 0x00, 0xFF);
        private static readonly Color VocalCurveColor = Color.FromArgb(0x00, 0xFF, 0x00);
        private static readonly Pen RiseBeforePen = new Pen(RiseBeforeColor, 3f);
        private static readonly Pen RiseAfterPen = new Pen(RiseAfterColor, 3f);
        private static readonly Pen VocalCurvePen = new Pen(VocalCurveColor, 2.5f);
        private static readonly Color NeedsReviewColor = Color.Red;
        private static readonly Color SelectedClipColor = Color.Yellow;
        private static readonly Pen PlayheadPen = new Pen(Color.White, 2f);

        // 框選空心矩形淺灰色線不填色
        private static readonly Pen BandPen = new Pen(Color.FromArgb(220, 220, 220), 1f);
        private static readonly Pen LaneLinePen = new Pen(Color.FromArgb(70, 70, 70));
        private static readonly Pen RulerTickPen = new Pen(Color.FromArgb(110, 110, 110));
        private static readonly SolidBrush RulerBrush = new SolidBrush(Color.FromArgb(32, 32, 32));
        private static readonly SolidBrush LyricLaneBrush = new SolidBrush(Color.FromArgb(24, 24, 24));
        private static readonly SolidBrush ClipBrush = new SolidBrush(Color.FromArgb(45, 70, 95));
        private static readonly SolidBrush EmptyClipBrush = new SolidBrush(Color.FromArgb(38, 38, 38));


        private List<LyricClip> _clips = new List<LyricClip>();

        public List<LyricClip> Clips
        {
            get { return _clips; }
            set { _clips = value ?? new List<LyricClip>(); }
        }

        /// <summary>MDX 每個框架的人聲活動值 0..1 (CurveAligner.FrameSeconds)，null 表示未分析。</summary>
        public float[] VocalCurve { get; set; }
        private string _overlayText;

        /// <summary>
        /// 聲譜圖區中央提示字串 (如人聲與伴奏皆已停用)，null 或空字串表示不顯示。
        /// </summary>
        public string OverlayText
        {
            get { return _overlayText; }
            set
            {
                if (_overlayText == value) return;
                _overlayText = value;
                Invalidate();
            }
        }

        public bool ShowVocalCurve { get; set; }
        public bool ShowRiseBeforeLine { get; set; }
        public bool ShowRiseAfterLine { get; set; }
        public bool MagnetEnabled { get; set; }

        private double _riseSearchSeconds = 0.6;

        /// <summary>句前線、句後線與拖動磁石吸附共用的搜尋範圍秒數，跟隨最接近搜尋範圍設定。</summary>
        public double RiseSearchSeconds
        {
            get { return _riseSearchSeconds; }
            set
            {
                if (_riseSearchSeconds == value) return;
                _riseSearchSeconds = value;
                Invalidate();
            }
        }
        public double Duration { get; set; }

        public event Action<LyricClip> ClipSelected;
        /// <summary>拖動歌詞片段期間時間碼即時變更，供文字編輯欄位同步。</summary>
        public event Action<LyricClip> ClipTimeChanged;
        public event Action EditStarted;
        public event Action EditCommitted;
        public event Action<double> SeekRequested;
        /// <summary>時間軸拖動放開，供播放層決定是否續播。</summary>
        public event Action SeekEnded;
        public event Action<string> CursorInfoChanged;
        public event Action ViewChanged;
        /// <summary>右鍵選單改 FFT 大小後通知宿主重建聲譜圖。</summary>
        public event Action<int> FftSizeChanged;
        /// <summary>右鍵選單改 Scale 後通知宿主記 ini。</summary>
        public event Action<bool> LogScaleChanged;

        public TimelineControl()
        {
            DoubleBuffered = true;
            BackColor = Color.Black;
            Clips = new List<LyricClip>();
            ShowVocalCurve = true;
            ShowRiseBeforeLine = true;
            ShowRiseAfterLine = true;
            MagnetEnabled = true;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            ContextMenuStrip = BuildContextMenu();
        }

        public int FftSize
        {
            get { return _fftSize; }
            set
            {
                if (value == 512 || value == 1024 || value == 2048 || value == 4096 || value == 8192)
                {
                    _fftSize = value;
                }
            }
        }

        public int SpectrogramContrastPosition
        {
            get { return _spectrogramContrastPosition; }
            set
            {
                int clamped = TimelineMath.ClampContrastSliderPosition(value);
                if (clamped == _spectrogramContrastPosition) return;
                _spectrogramContrastPosition = clamped;
                _contrastLut = TimelineMath.BuildContrastLutAtPosition(clamped);
                RemapTileContrast();
                Invalidate(SpecRect);
            }
        }

        /// <summary>目前刻度位置對應的對比 gamma (唯讀)。</summary>
        public double SpectrogramContrast
        {
            get
            {
                return TimelineMath.ContrastGammaAtPosition(_spectrogramContrastPosition);
            }
        }

        /// <summary>
        /// 以目前對比 LUT 把圖磚原始強度重映射成全新點陣圖後交換。
        /// </summary>
        private void RemapTileContrast()
        {
            lock (_tileLock)
            {
                if (_tileDisposed || _tileBitmap == null || _tileIntensity == null) return;
                if (_tileBitmap.Width != _tileWidth || _tileBitmap.Height != _tileHeight) return;
                Bitmap fresh = BuildTileBitmap(_tileWidth, _tileHeight, _tileIntensity, _contrastLut);
                Bitmap old = _tileBitmap;
                _tileBitmap = fresh;
                old.Dispose();
            }
        }

        /// <summary>
        /// 由原始強度與對比 LUT 建立全新圖磚點陣圖。
        /// </summary>
        private static Bitmap BuildTileBitmap(int width, int height, byte[] intensity, byte[] lut)
        {
            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = data.Stride;
                IntPtr scan0 = data.Scan0;
                Parallel.For(0, height, new ParallelOptions(), y =>
                {
                    unsafe
                    {
                        byte* row = (byte*)scan0 + y * stride;
                        int offset = y * width;
                        for (int x = 0; x < width; x++)
                        {
                            int argb = Palette[lut[intensity[offset + x]]];
                            byte* pixel = row + x * 4;
                            pixel[0] = (byte)argb;
                            pixel[1] = (byte)(argb >> 8);
                            pixel[2] = (byte)(argb >> 16);
                            pixel[3] = 255;
                        }
                    }
                });
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
            return bitmap;
        }

        public bool LogScale
        {
            get { return _logScale; }
            set
            {
                if (_logScale == value) return;
                _logScale = value;
                _tileKey = string.Empty;
                Invalidate();
                LogScaleChanged?.Invoke(value);
            }
        }


        private ContextMenuStrip BuildContextMenu()
        {
            var menu = new ContextMenuStrip();

            var fftItem = new ToolStripMenuItem("FFT Size");
            foreach (int size in new int[] { 512, 1024, 2048, 4096, 8192 })
            {
                int captured = size;
                var item = new ToolStripMenuItem(size.ToString());
                item.Click += delegate
                {
                    if (_fftSize == captured) return;
                    _fftSize = captured;
                    FftSizeChanged?.Invoke(captured);
                };
            }
            menu.Items.Add(fftItem);

            var scaleItem = new ToolStripMenuItem("Scale");
            var linearItem = new ToolStripMenuItem("Linear");
            linearItem.Click += (sender, e) => LogScale = false;
            var logItem = new ToolStripMenuItem("Logarithmic");
            logItem.Click += (sender, e) => LogScale = true;
            scaleItem.DropDownItems.Add(linearItem);
            scaleItem.DropDownItems.Add(logItem);
            menu.Items.Add(scaleItem);

            menu.Opening += delegate
            {
                foreach (ToolStripMenuItem item in fftItem.DropDownItems)
                {
                    item.Checked = int.Parse(item.Text) == _fftSize;
                }
                linearItem.Checked = !_logScale;
                logItem.Checked = _logScale;
            };
            return menu;
        }

        public void SetLanes(List<SpectrogramLane> lanes)
        {
            _lanes = lanes ?? new List<SpectrogramLane>();
            _lanesVersion++;
            _tileKey = string.Empty;
            Invalidate();
        }

        /// <summary>
        /// 聲譜圖漸進計算新就緒區間，只標記該時間範圍為 Dirty，下次繪製重新渲染圖磚對應欄位，並只失效畫面該段，已計算的部份不重畫。
        /// </summary>
        public void NotifySpectrogramProgress(double fromSeconds, double toSeconds)
        {
            if (double.IsNaN(_tileDirtyStartTime) || fromSeconds < _tileDirtyStartTime)
            {
                _tileDirtyStartTime = fromSeconds;
            }
            if (double.IsNaN(_tileDirtyEndTime) || toSeconds > _tileDirtyEndTime)
            {
                _tileDirtyEndTime = toSeconds;
            }
            InvalidateTimeRange(fromSeconds, toSeconds);
        }

        /// <summary>
        /// 只失效指定時間範圍對應的畫面欄位。
        /// </summary>
        public void InvalidateTimeRange(double fromSeconds, double toSeconds)
        {
            int x0 = Math.Max(0, TimeToX(fromSeconds) - 2);
            int x1 = Math.Min(Width, TimeToX(toSeconds) + 2);
            if (x1 > x0)
            {
                Invalidate(new Rectangle(x0, 0, x1 - x0, Height));
            }
        }

        public double ViewStart
        {
            get { return _viewStart; }
            set
            {
                double clamped = ClampViewStart(value);
                if (Math.Abs(clamped - _viewStart) < 1e-9) return;
                _viewStart = clamped;
                Invalidate();
                ViewChanged?.Invoke();
            }
        }

        public double SecondsPerPixel
        {
            get { return _secondsPerPixel; }
            set
            {
                double clamped = Math.Max(0.0005, Math.Min(1.0, value));
                if (Math.Abs(clamped - _secondsPerPixel) < 1e-12) return;
                _secondsPerPixel = clamped;
                _viewStart = ClampViewStart(_viewStart);
                Invalidate();
                ViewChanged?.Invoke();
            }
        }

        public double VisibleSeconds
        {
            get { return Width * _secondsPerPixel; }
        }

        public double PlayheadTime
        {
            get { return _playheadTime; }
            set
            {
                if (Math.Abs(value - _playheadTime) < 1e-9) return;
                int oldX = TimeToX(_playheadTime);
                _playheadTime = value;
                int newX = TimeToX(_playheadTime);
                // 只重建播放游標舊新位置兩條窄帶不整圖重建
                Invalidate(new Rectangle(oldX - 3, 0, 7, Height));
                Invalidate(new Rectangle(newX - 3, 0, 7, Height));
            }
        }


        public List<LyricClip> SelectedClips
        {
            get
            {
                return new List<LyricClip>(_selectedClips);
            }
        }

        public LyricClip SelectedClip
        {
            get { return _selectedClip; }
            set
            {
                _selectedClip = value;
                _selectedClips.Clear();
                if (value != null) _selectedClips.Add(value);
                Invalidate();
            }
        }

        private double ClampViewStart(double value)
        {
            double max = Math.Max(0.0, Duration - VisibleSeconds);
            if (value < 0) return 0.0;
            if (value > max) return max;
            return value;
        }

        public int TimeToX(double time)
        {
            return (int)Math.Round((time - _viewStart) / _secondsPerPixel);
        }

        public double XToTime(int x)
        {
            return _viewStart + x * _secondsPerPixel;
        }

        public void FitToWidth()
        {
            if (Duration <= 0 || Width <= 0) return;
            _viewStart = 0.0;
            SecondsPerPixel = Duration / Width;
            Invalidate();
            ViewChanged?.Invoke();
        }

        public void EnsureVisible(double time)
        {
            if (time < _viewStart || time > _viewStart + VisibleSeconds)
            {
                ViewStart = time - VisibleSeconds * 0.1;
            }
        }

        public void ZoomAt(int x, double factor)
        {
            double anchorTime = XToTime(x);
            double newSpp = Math.Max(0.0005, Math.Min(1.0, _secondsPerPixel * factor));
            _secondsPerPixel = newSpp;
            _viewStart = ClampViewStart(anchorTime - x * newSpp);
            Invalidate();
            ViewChanged?.Invoke();
        }

        private Rectangle SpecRect
        {
            get
            {
                int height = Math.Max(10, Height - RulerHeight - LyricLaneHeight);
                return new Rectangle(0, RulerHeight, Width, height);
            }
        }

        private Rectangle LyricRect
        {
            get
            {
                return new Rectangle(0, Height - LyricLaneHeight, Width, LyricLaneHeight);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _viewStart = ClampViewStart(_viewStart);
            Invalidate();
            ViewChanged?.Invoke();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle clip = e.ClipRectangle;
            g.Clear(Color.Black);
            DrawRuler(g, clip);
            DrawSpectrogram(g, clip);
            DrawOverlayText(g);
            DrawVocalCurve(g, clip);
            DrawLyricLane(g, clip);
            DrawSelectionBand(g);
            DrawPlayhead(g);
        }

        private void DrawOverlayText(Graphics g)
        {
            if (string.IsNullOrEmpty(_overlayText)) return;
            Rectangle rect = SpecRect;
            if (rect.Width <= 0 || rect.Height <= 0) return;
            Size size = TextRenderer.MeasureText(g, _overlayText, _clipFont);
            var point = new Point(rect.Left + Math.Max(0, (rect.Width - size.Width) / 2), rect.Top + Math.Max(0, (rect.Height - size.Height) / 2));
            TextRenderer.DrawText(g, _overlayText, _clipFont, point, Color.FromArgb(220, 220, 220));
        }

        private void DrawRuler(Graphics g, Rectangle clip)
        {
            g.FillRectangle(RulerBrush, new Rectangle(clip.Left, 0, clip.Width, RulerHeight));
            // 標籤間距依實際字型量測，固定像素門檻在高 DPI 會讓標籤擠成一串重疊。
            int labelWidth = Math.Max(TextRenderer.MeasureText(g, "00:00.0", _rulerFont).Width, TextRenderer.MeasureText(g, "0:00:00", _rulerFont).Width);
            double interval = TimelineMath.ChooseRulerInterval(_secondsPerPixel, labelWidth + 14);
            double minor = TimelineMath.ChooseMinorTickInterval(interval);

            // 小刻度線
            double firstMinor = Math.Floor(XToTime(clip.Left) / minor) * minor;
            double last = XToTime(clip.Right);
            for (double t = firstMinor; t <= last; t += minor)
            {
                int x = TimeToX(t);
                if (x < clip.Left || x > clip.Right) continue;
                g.DrawLine(RulerTickPen, x, RulerHeight - (int)Math.Round(4 * DpiScale), x, RulerHeight);
            }

            // 文字標籤，間距保證不重疊
            double first = Math.Floor(XToTime(clip.Left) / interval) * interval;
            for (double t = first; t <= last; t += interval)
            {
                int x = TimeToX(t);
                if (x < clip.Left - labelWidth || x > clip.Right) continue;
                g.DrawLine(RulerTickPen, x, RulerHeight - (int)Math.Round(7 * DpiScale), x, RulerHeight);
                string label = TimelineMath.FormatRulerLabel(t, interval);
                TextRenderer.DrawText(g, label, _rulerFont, new Point(x + (int)Math.Round(3 * DpiScale), (int)Math.Round(3 * DpiScale)), Color.FromArgb(200, 200, 200));
            }
        }

        private void DrawSpectrogram(Graphics g, Rectangle clip)
        {
            Rectangle rect = SpecRect;
            if (_lanes.Count == 0 || rect.Width <= 0 || rect.Height <= 0)
            {
                if (Duration <= 0) // 已載入音訊但停用所有軌道時不顯示開啟提示。
                {
                    TextRenderer.DrawText(g, Strings.T("TextOpenAudioFileShowSpectrogram"), _clipFont, new Point(12, rect.Top + 12), Color.Gray);
                }
                return;
            }

            lock (_tileLock)
            {
                if (_tileDisposed) return;
                EnsureTile(rect);
                Bitmap tile = _tileBitmap;
                if (tile == null) return;
                int srcX = (int)Math.Round((_viewStart - _tileStartTime) / _secondsPerPixel);

                Rectangle dest = Rectangle.Intersect(clip, rect);
                if (dest.Width <= 0 || dest.Height <= 0) return;
                int srcLeft = srcX + dest.Left;
                int srcTop = dest.Top - rect.Top;
                int shiftLeft = Math.Max(0, -srcLeft);
                int shiftTop = Math.Max(0, -srcTop);
                dest.X += shiftLeft;
                dest.Width -= shiftLeft;
                dest.Y += shiftTop;
                dest.Height -= shiftTop;
                srcLeft += shiftLeft;
                srcTop += shiftTop;
                dest.Width = Math.Min(dest.Width, tile.Width - srcLeft);
                dest.Height = Math.Min(dest.Height, tile.Height - srcTop);

                // DrawImage 前完整驗證來源矩形落在圖磚內，不吻合時直接跳過並記錄。
                if (dest.Width <= 0 || dest.Height <= 0 || srcLeft < 0 || srcTop < 0 || srcLeft + dest.Width > tile.Width || srcTop + dest.Height > tile.Height)
                {
                    Console.WriteLine(Strings.Format("TextDrawSpectrogramSkippedOutRangeSourceRectangle", srcLeft, srcTop, dest.Width, dest.Height, tile.Width, tile.Height));
                    return;
                }
                InterpolationMode oldInterpolation = g.InterpolationMode;
                PixelOffsetMode oldPixelOffset = g.PixelOffsetMode;
                try
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(tile, dest, new Rectangle(srcLeft, srcTop, dest.Width, dest.Height), GraphicsUnit.Pixel);
                }
                finally
                {
                    g.InterpolationMode = oldInterpolation;
                    g.PixelOffsetMode = oldPixelOffset;
                }
            }

            int laneHeight = rect.Height / _lanes.Count;
            for (int i = 0; i < _lanes.Count; i++)
            {
                int top = rect.Top + i * laneHeight;
                if (i > 0)
                {
                    g.DrawLine(LaneLinePen, clip.Left, top, clip.Right, top);
                }
                if (clip.Left <= 6)
                {
                    TextRenderer.DrawText(g, _lanes[i].Label, _laneFont, new Point(6, top + 4), Color.FromArgb(220, 220, 220));
                }
            }
        }


        private void EnsureTile(Rectangle rect)
        {
            if (_tileDisposed) return;
            int tileWidth = TimelineMath.ComputeTileWidth(rect.Width);
            string key = $"{_lanesVersion}|{(_logScale ? 1 : 0)}|{tileWidth}x{rect.Height}";

            bool hasTile = _tileBitmap != null;
            bool sameKey = key == _tileKey;
            bool sameScale = Math.Abs(_tileSecondsPerPixel - _secondsPerPixel) < 1e-12;
            bool coversView = TimelineMath.TileCovers(_tileStartTime, tileWidth, _secondsPerPixel, _viewStart, rect.Width);
            bool covered = hasTile && sameKey && sameScale && coversView;

            if (covered)
            {
                if (!double.IsNaN(_tileDirtyStartTime) && _tileBitmap != null && _tileIntensity != null)
                {
                    int x0 = Math.Max(0, (int)Math.Floor((_tileDirtyStartTime - _tileStartTime) / _secondsPerPixel) - 1);
                    int x1 = Math.Min(tileWidth, (int)Math.Ceiling((_tileDirtyEndTime - _tileStartTime) / _secondsPerPixel) + 1);
                    if (x1 > x0)
                    {
                        RenderTileColumns(_tileBitmap, tileWidth, rect.Height, x0, x1);
                    }
                    _tileDirtyStartTime = double.NaN;
                    _tileDirtyEndTime = double.NaN;
                }
                return;
            }
            _tileDirtyStartTime = double.NaN;
            _tileDirtyEndTime = double.NaN;

            _tileStartTime = TimelineMath.TileStartTime(_viewStart, _secondsPerPixel, tileWidth, rect.Width);
            _tileSecondsPerPixel = _secondsPerPixel;
            _tileKey = key;
            Bitmap oldBmp = _tileBitmap;
            _tileBitmap = RenderTile(tileWidth, rect.Height);
            oldBmp?.Dispose();
        }

        private double FrequencyAtRatio(double ratio)
        {
            if (_logScale)
            {
                return MaxFrequency * Math.Pow(MinFrequency / MaxFrequency, ratio);
            }
            return MaxFrequency - ratio * (MaxFrequency - MinFrequency);
        }

        private Bitmap RenderTile(int width, int height)
        {
            _tileWidth = width;
            _tileHeight = height;
            _tileIntensity = new byte[width * height];
            var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            RenderTileColumns(bitmap, width, height, 0, width);
            return bitmap;
        }


        private void RenderTileColumns(Bitmap bitmap, int width, int height, int x0, int x1)
        {
            byte[] tileIntensity = _tileIntensity;
            byte[] contrastLut = _contrastLut;
            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                int laneCount = _lanes.Count;
                int laneHeight = height / laneCount;
                int stride = data.Stride;
                IntPtr scan0 = data.Scan0;

                Spectrogram first = _lanes[0].Spec;
                double binsPerHz = (double)first.FftSize / first.SampleRate;
                var rowBinStart = new double[laneHeight];
                var rowBinEnd = new double[laneHeight];
                for (int y = 0; y < laneHeight; y++)
                {
                    double high = FrequencyAtRatio((double)y / laneHeight);
                    double low = FrequencyAtRatio((double)(y + 1) / laneHeight);
                    rowBinStart[y] = low * binsPerHz;
                    rowBinEnd[y] = high * binsPerHz;
                }
                int binLo = Math.Max(0, (int)Math.Floor(MinFrequency * binsPerHz));
                int binHi = Math.Min(first.BinCount - 1, (int)Math.Ceiling(MaxFrequency * binsPerHz));

                using (var buffers = new ThreadLocal<int[]>(() => new int[first.BinCount + 1]))
                {
                    Parallel.For(x0, x1, new ParallelOptions(), x =>
                    {
                        double time = _tileStartTime + x * _secondsPerPixel;
                        int[] prefix = buffers.Value;
                        for (int lane = 0; lane < laneCount; lane++)
                        {
                            Spectrogram spec = _lanes[lane].Spec;
                            bool inRange = time >= 0.0 && (Duration <= 0 || time <= Duration); // 超出曲目長度範圍填黑
                            int frame = spec.TimeToFrame(time);
                            int sum = 0;
                            for (int bin = 0; bin <= binHi; bin++)
                            {
                                if (bin >= binLo && inRange)
                                {
                                    double db = spec.DbAt(frame, bin);
                                    double v = (db + 90.0) / 90.0;
                                    if (v < 0.0) v = 0.0;
                                    if (v > 1.0) v = 1.0;
                                    sum += (int)(v * 255.0);
                                }
                                prefix[bin + 1] = sum;
                            }
                            int laneTop = lane * laneHeight;
                            int laneBottom = lane == laneCount - 1 ? height : laneTop + laneHeight;
                            unsafe
                            {
                                byte* basePtr = (byte*)scan0;
                                for (int y = laneTop; y < laneBottom; y++)
                                {
                                    int row = Math.Min(y - laneTop, laneHeight - 1);
                                    double rangeStart = rowBinStart[row];
                                    double rangeEnd = rowBinEnd[row];
                                    int start = Math.Max(binLo, (int)Math.Floor(rangeStart));
                                    int end = Math.Min(binHi + 1, (int)Math.Ceiling(rangeEnd));
                                    int intensity = 0;
                                    if (end > start)
                                    {
                                        intensity = (prefix[end] - prefix[start]) / (end - start);
                                    }
                                    tileIntensity[y * width + x] = (byte)intensity;
                                    int argb = Palette[contrastLut[intensity]];
                                    byte* pixel = basePtr + y * stride + x * 4;
                                    pixel[0] = (byte)argb;
                                    pixel[1] = (byte)(argb >> 8);
                                    pixel[2] = (byte)(argb >> 16);
                                    pixel[3] = 255;
                                }
                            }
                        }
                    });
                }
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }

        private static int[] BuildPalette()
        {
            int[][] stops = new int[][]
            {
                new int[] { 0, 0, 0 }, new int[] { 128, 0, 128 },
                new int[] { 255, 0, 0 }, new int[] { 255, 128, 0 },
                new int[] { 255, 255, 128 },
                new int[] { 255, 255, 128 },
                new int[] { 255, 255, 255 },
                new int[] { 255, 255, 255 }
            };
            int[] palette = new int[256];
            for (int i = 0; i < 256; i++)
            {
                double t = i / 255.0 * (stops.Length - 1);
                int s = Math.Min((int)t, stops.Length - 2);
                double f = t - s;
                int r = (int)(stops[s][0] + (stops[s + 1][0] - stops[s][0]) * f);
                int gg = (int)(stops[s][1] + (stops[s + 1][1] - stops[s][1]) * f);
                int b = (int)(stops[s][2] + (stops[s + 1][2] - stops[s][2]) * f);
                palette[i] = unchecked((int)0xFF000000) | (r << 16) | (gg << 8) | b;
            }
            return palette;
        }

        private double ClipEndTime(int index)
        {
            if (index + 1 < Clips.Count) return Clips[index + 1].Time;
            return Duration > 0 ? Duration : Clips[index].Time + 2.0;
        }


        private void DrawVocalCurve(Graphics g, Rectangle clip)
        {
            if (VocalCurve == null || VocalCurve.Length == 0) return;

            Rectangle rect = SpecRect;
            if (rect.Width <= 0 || rect.Height <= 0) return;

            if (ShowVocalCurve)
            {
                int x0 = Math.Max(0, clip.Left);
                int x1 = Math.Min(Width - 1, clip.Right);
                var points = new List<PointF>();
                for (int x = x0; x <= x1; x++)
                {
                    double time = XToTime(x);
                    int index = (int)(time / CurveAligner.FrameSeconds);
                    if (index < 0 || index >= VocalCurve.Length)
                    {
                        if (points.Count > 1)
                        {
                            g.DrawLines(VocalCurvePen, points.ToArray());
                        }
                        points.Clear();
                        continue;
                    }
                    float y = rect.Bottom - VocalCurve[index] * rect.Height;
                    points.Add(new PointF(x, y));
                }
                if (points.Count > 1)
                {
                    g.DrawLines(VocalCurvePen, points.ToArray());
                }
            }

            if ((!ShowRiseBeforeLine && !ShowRiseAfterLine) || Clips == null) return;
            double viewEnd = _viewStart + VisibleSeconds;
            foreach (LyricClip clipItem in Clips)
            {
                if (clipItem.IsEmpty) continue;
                if (clipItem.Time + RiseSearchSeconds < _viewStart || clipItem.Time - RiseSearchSeconds > viewEnd) continue;
                if (ShowRiseBeforeLine)
                {
                    double riseBefore = CurveAligner.FindRise(VocalCurve, clipItem.Time - RiseSearchSeconds, clipItem.Time, true);
                    DrawRiseLine(g, riseBefore, RiseBeforePen);
                }
                if (ShowRiseAfterLine)
                {
                    double riseAfter = CurveAligner.FindRise(VocalCurve, clipItem.Time, clipItem.Time + RiseSearchSeconds, false);
                    DrawRiseLine(g, riseAfter, RiseAfterPen);
                }
            }
        }

        private void DrawRiseLine(Graphics g, double time, Pen pen)
        {
            if (double.IsNaN(time)) return;
            int x = TimeToX(time);
            if (x < -2 || x > Width + 2) return;
            g.DrawLine(pen, x, RulerHeight, x, Height);
        }

        private void DrawLyricLane(Graphics g, Rectangle clip)
        {
            Rectangle lane = LyricRect;
            g.FillRectangle(LyricLaneBrush, new Rectangle(clip.Left, lane.Top, clip.Width, lane.Height));
            g.DrawLine(LaneLinePen, clip.Left, lane.Top, clip.Right, lane.Top);

            for (int i = 0; i < Clips.Count; i++)
            {
                LyricClip clipItem = Clips[i];
                int x1 = TimeToX(clipItem.Time);
                int x2 = TimeToX(ClipEndTime(i));
                if (x2 < clip.Left || x1 > clip.Right) continue;
                int lanePad = (int)Math.Round(6 * DpiScale);
                var rect = new Rectangle(x1, lane.Top + lanePad, Math.Max(3, x2 - x1 - 2), lane.Height - lanePad * 2);

                bool selected = _selectedClips.Contains(clipItem);
                g.FillRectangle(clipItem.IsEmpty ? EmptyClipBrush : ClipBrush, rect);

                Color border = clipItem.NeedsReview ? NeedsReviewColor : selected ? SelectedClipColor : Color.FromArgb(120, 140, 160);
                using (var pen = new Pen(border, selected || clipItem.NeedsReview ? 2f : 1f))
                {
                    if (clipItem.IsEmpty && !clipItem.NeedsReview && !selected)
                    {
                        pen.DashStyle = DashStyle.Dash;
                    }
                    g.DrawRectangle(pen, rect);
                }

                if (rect.Width > 24)
                {
                    int textPad = (int)Math.Round(6 * DpiScale);
                    int clipTextHeight = TextRenderer.MeasureText(g, Strings.T("TextLyrics"), _clipFont).Height;
                    var textRect = new Rectangle(rect.Left + textPad, rect.Top + (int)Math.Round(5 * DpiScale), rect.Width - textPad * 2, clipTextHeight);
                    TextRenderer.DrawText(g, clipItem.Text, _clipFont, textRect, clipItem.NeedsReview ? NeedsReviewColor : Color.White, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
                    if (clipItem.DeltaMs.HasValue)
                    {
                        string delta = string.Format("{0:+0;-0;0} ms", Math.Round(clipItem.DeltaMs.Value));
                        int deltaTextHeight = TextRenderer.MeasureText(g, delta, _deltaFont).Height;
                        var deltaRect = new Rectangle(rect.Left + textPad, textRect.Bottom + (int)Math.Round(2 * DpiScale), rect.Width - textPad * 2, deltaTextHeight);
                        TextRenderer.DrawText(g, delta, _deltaFont, deltaRect, clipItem.NeedsReview ? NeedsReviewColor : Color.FromArgb(170, 220, 170), TextFormatFlags.Left | TextFormatFlags.NoPadding);
                    }
                }
            }
        }

        private Rectangle BandRect
        {
            get
            {
                Rectangle lane = LyricRect;
                int x1 = Math.Min(_bandStart.X, _bandCurrent.X);
                int x2 = Math.Max(_bandStart.X, _bandCurrent.X);
                int y1 = Math.Max(lane.Top, Math.Min(_bandStart.Y, _bandCurrent.Y));
                int y2 = Math.Min(lane.Bottom - 1, Math.Max(_bandStart.Y, _bandCurrent.Y));
                return new Rectangle(x1, y1, Math.Max(0, x2 - x1), Math.Max(0, y2 - y1));
            }
        }


        private void DrawSelectionBand(Graphics g)
        {
            if (!_bandSelecting || !_bandMoved) return;
            Rectangle rect = BandRect;
            if (rect.Width > 0 && rect.Height > 0)
            {
                g.DrawRectangle(BandPen, rect);
            }
        }

        private void DrawPlayhead(Graphics g)
        {
            int x = TimeToX(_playheadTime);
            if (x < 0 || x > Width) return;
            g.DrawLine(PlayheadPen, x, 0, x, Height);
        }

        private LyricClip HitClip(int x, int y)
        {
            if (y < LyricRect.Top) return null;
            double time = XToTime(x);
            for (int i = 0; i < Clips.Count; i++)
            {
                if (time >= Clips[i].Time && time < ClipEndTime(i))
                {
                    return Clips[i];
                }
            }
            return null;
        }


        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (e.Button != MouseButtons.Left) return;
            bool ctrlDown = (ModifierKeys & Keys.Control) != 0;

            LyricClip clip = HitClip(e.X, e.Y);
            if (clip != null)
            {
                if (ctrlDown)
                {
                    if (_selectedClips.Contains(clip))
                    {
                        _selectedClips.Remove(clip);
                        if (_selectedClip == clip)
                        {
                            _selectedClip = null;
                            foreach (LyricClip c in Clips)
                            {
                                if (_selectedClips.Contains(c))
                                {
                                    _selectedClip = c;
                                    break;
                                }
                            }
                        }
                    }
                    else
                    {
                        _selectedClips.Add(clip);
                        _selectedClip = clip;
                        ClipSelected?.Invoke(clip);
                    }
                    Invalidate();
                    return;
                }
                if (!_selectedClips.Contains(clip) || _selectedClips.Count <= 1)
                {
                    _selectedClips.Clear();
                    _selectedClips.Add(clip);
                }

                // 已在多選集合時保持整組拖動整組移動。
                _selectedClip = clip;
                ClipSelected?.Invoke(clip);
                _dragClip = clip;
                _dragGrabOffset = XToTime(e.X) - clip.Time;
                _dragOriginalTime = clip.Time;
                _dragEditStarted = false;
                _dragGroup = new List<LyricClip>();
                _dragGroupOriginalTimes = new List<double>();
                foreach (LyricClip c in Clips)
                {
                    if (_selectedClips.Contains(c))
                    {
                        _dragGroup.Add(c);
                        _dragGroupOriginalTimes.Add(c.Time);
                    }
                }

                // 吸附目標在按下時以原時間固定計算，拖動中不隨 clip.Time 移動而追逐。
                _dragRiseBefore = VocalCurve != null && ShowRiseBeforeLine ? CurveAligner.FindRise(VocalCurve, clip.Time - RiseSearchSeconds, clip.Time, true) : double.NaN;
                _dragRiseAfter = VocalCurve != null && ShowRiseAfterLine ? CurveAligner.FindRise(VocalCurve, clip.Time, clip.Time + RiseSearchSeconds, false) : double.NaN;
                Invalidate();
            }
            else if (e.Y >= LyricRect.Top)
            {
                _bandSelecting = true;
                _bandMoved = false;
                _bandStart = e.Location;
                _bandCurrent = e.Location;
            }
            else
            {
                _selectedClips.Clear();
                if (_selectedClip != null)
                {
                    _selectedClips.Add(_selectedClip);
                }
                _seekDragging = true;
                SeekRequested?.Invoke(Math.Max(0.0, XToTime(e.X)));
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            ReportCursor(e.X, e.Y);

            if (_bandSelecting && e.Button == MouseButtons.Left)
            {
                _bandCurrent = e.Location;
                if (Math.Abs(e.X - _bandStart.X) > 4 ||
                    Math.Abs(e.Y - _bandStart.Y) > 4)
                {
                    _bandMoved = true;
                }
                Invalidate(LyricRect);
                return;
            }

            if (_seekDragging && e.Button == MouseButtons.Left)
            {
                SeekRequested?.Invoke(Math.Max(0.0, XToTime(e.X)));
                return;
            }

            if (_dragClip == null || e.Button != MouseButtons.Left) return;

            int index = Clips.IndexOf(_dragClip);
            if (index < 0 || _dragGroup == null)
            {
                // 拖動中歌詞清單被換掉時中止拖動
                _dragClip = null;
                _dragGroup = null;
                return;
            }

            double newTime = XToTime(e.X) - _dragGrabOffset;
            bool altDown = (ModifierKeys & Keys.Alt) != 0;
            if (MagnetEnabled && !altDown)
            {
                newTime = Snap(newTime, index);
            }
            double delta = newTime - _dragOriginalTime;
            double minDelta = double.NegativeInfinity;
            double maxDelta = double.PositiveInfinity;
            for (int i = 0; i < Clips.Count; i++)
            {
                if (!_selectedClips.Contains(Clips[i])) continue;
                int gi = _dragGroup.IndexOf(Clips[i]);
                if (gi < 0) continue;
                double original = _dragGroupOriginalTimes[gi];
                minDelta = Math.Max(minDelta, -original);
                if (Duration > 0)
                {
                    maxDelta = Math.Min(maxDelta, Duration - original);
                }
                if (i > 0 && !_selectedClips.Contains(Clips[i - 1]))
                {
                    minDelta = Math.Max(minDelta, Clips[i - 1].Time + 0.12 - original);
                }
                if (i + 1 < Clips.Count && !_selectedClips.Contains(Clips[i + 1]))
                {
                    maxDelta = Math.Min(maxDelta, Clips[i + 1].Time - 0.12 - original);
                }
            }
            delta = maxDelta < minDelta ? (minDelta + maxDelta) / 2.0 : Math.Max(minDelta, Math.Min(maxDelta, delta));

            bool changed = false;
            for (int i = 0; i < _dragGroup.Count; i++)
            {
                if (Math.Abs(_dragGroupOriginalTimes[i] + delta - _dragGroup[i].Time) > 1e-9)
                {
                    changed = true;
                    break;
                }
            }
            if (!changed) return;

            if (!_dragEditStarted)
            {
                _dragEditStarted = true;
                EditStarted?.Invoke();
            }
            for (int i = 0; i < _dragGroup.Count; i++)
            {
                _dragGroup[i].Time = _dragGroupOriginalTimes[i] + delta;
                _dragGroup[i].DeltaMs = null;
                _dragGroup[i].NeedsReview = false;
            }
            Invalidate();

            // 多選拖動中不通知文字欄，放開才一次更新避免逐條重寫時間碼造成閃爍。
            if (_dragGroup.Count == 1 && ClipTimeChanged != null)
            {
                ClipTimeChanged(_dragGroup[0]);
            }
            CursorInfoChanged?.Invoke(Strings.Format("TextMoving01000", LrcDocument.FormatTime(_dragClip.Time), Math.Round(delta * 1000.0), (_dragGroup.Count > 1 ? $"，共 {_dragGroup.Count} 項" : string.Empty)));
        }

        private double Snap(double time, int clipIndex)
        {
            double threshold = 8.0 * _secondsPerPixel;
            double best = time;
            double bestDistance = threshold;

            void consider(double target)
            {
                double distance = Math.Abs(target - time);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = target;
                }
            }

            consider(_playheadTime);
            if (clipIndex > 0) consider(Clips[clipIndex - 1].Time);
            if (clipIndex + 1 < Clips.Count) consider(Clips[clipIndex + 1].Time);

            if (!double.IsNaN(_dragRiseBefore)) consider(_dragRiseBefore);
            if (!double.IsNaN(_dragRiseAfter)) consider(_dragRiseAfter);
            return best;
        }


        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_bandSelecting)
            {
                _bandSelecting = false;
                if (_bandMoved)
                {
                    Rectangle rect = BandRect;
                    double bandStart = XToTime(rect.Left);
                    double bandEnd = XToTime(rect.Right);
                    bool ctrlDown = (ModifierKeys & Keys.Control) != 0;
                    if (!ctrlDown) _selectedClips.Clear();
                    LyricClip first = null;
                    for (int i = 0; i < Clips.Count; i++)
                    {
                        if (Clips[i].Time < bandEnd && ClipEndTime(i) > bandStart)
                        {
                            _selectedClips.Add(Clips[i]);
                            if (first == null) first = Clips[i];
                        }
                    }
                    if (first != null)
                    {
                        _selectedClip = first;
                        ClipSelected?.Invoke(first);
                    }
                    else if (!ctrlDown)
                    {
                        _selectedClip = null;
                    }
                }
                else
                {
                    _selectedClips.Clear();
                    _selectedClip = null;
                    SeekRequested?.Invoke(Math.Max(0.0, XToTime(e.X)));
                    SeekEnded?.Invoke();
                }
                _bandMoved = false;
                Invalidate();
                return;
            }
            if (_dragClip != null && _dragEditStarted)
            {
                if (_dragGroup != null && _dragGroup.Count > 1 && ClipTimeChanged != null)
                {
                    foreach (LyricClip c in _dragGroup)
                    {
                        ClipTimeChanged(c);
                    }
                }
                EditCommitted?.Invoke();
            }
            _dragClip = null;
            _dragGroup = null;
            _dragGroupOriginalTimes = null;
            bool wasSeekDragging = _seekDragging;
            _seekDragging = false;
            if (wasSeekDragging && SeekEnded != null) SeekEnded();
        }



        /// <summary>
        /// 滾輪縮放，以游標所在時間點為錨，游標下時間保持不動每格約 1.25 倍，Ctrl+滾輪保留舊行為捲動時間，捲軸與拖動照常。縮放上下限由 ZoomAt 的每像素秒數範圍限制。
        /// </summary>
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (e.Delta == 0) return;
            if ((ModifierKeys & Keys.Control) != 0)
            {
                double shift = VisibleSeconds * 0.1 * (e.Delta > 0 ? -1 : 1);
                ViewStart = _viewStart + shift;
            }
            else
            {
                double steps = e.Delta / 120.0;
                ZoomAt(e.X, Math.Pow(1.0 / 1.25, steps));
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            SeekRequested?.Invoke(Math.Max(0.0, XToTime(e.X)));
        }

        private void ReportCursor(int x, int y)
        {
            if (CursorInfoChanged == null || _dragClip != null) return;
            double time = Math.Max(0.0, XToTime(x));
            string info = Strings.T("TextCursorPosition") + LrcDocument.FormatTime(time);
            Rectangle spec = SpecRect;
            if (y >= spec.Top && y < spec.Bottom && _lanes.Count > 0)
            {
                int laneHeight = spec.Height / _lanes.Count;
                int lane = Math.Min(_lanes.Count - 1, (y - spec.Top) / laneHeight);
                int laneTop = spec.Top + lane * laneHeight;
                double ratio = laneHeight <= 1 ? 0.0 : (double)(y - laneTop) / (laneHeight - 1);
                double frequency = FrequencyAtRatio(ratio);
                info += $"　{frequency:0} Hz";
            }
            CursorInfoChanged(info);
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                lock (_tileLock)
                {
                    _tileDisposed = true;
                    _tileBitmap?.Dispose();
                    _tileBitmap = null;
                    _tileIntensity = null;
                }
                ContextMenuStrip?.Dispose();
                _rulerFont.Dispose();
                _laneFont.Dispose();
                _clipFont.Dispose();
                _deltaFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
