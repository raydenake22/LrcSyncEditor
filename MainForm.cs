using LrcSyncEditor.Audio;
using LrcSyncEditor.Core;
using LrcSyncEditor.UI;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace LrcSyncEditor
{
    /// <summary>
    /// 主表單: 工具列與檢視欄位在設計器維護，時間軸自訂控制項於執行階段掛入 panelTimelineHost。
    /// </summary>
    public partial class MainForm : Form
    {
        private readonly TimelineControl _timeline;
        private Icon _systemIcon; // 執行階段引用的系統圖示，表單關閉後才釋放。
        private readonly WaveOutPlayer _player = new WaveOutPlayer();
        private readonly Timer _timer = new Timer();
        private readonly UndoStack _undo = new UndoStack();
        private readonly Settings _settings = new Settings(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "LrcSyncEditor.ini"));

        private AudioBuffer _wav;
        private LrcDocument _lrc = LrcDocument.CreateNew();
        private Spectrogram _midSpec;
        private int _fftSize = Spectrogram.DefaultFftSize;
        private bool _spectrogramLogScale = true;
        private bool _updatingScrollBar;
        private bool _dirty;
        private float[] _vocalCurve;
        // MDX 分軌 (人聲/伴奏波形) 與播放用 AudioBuffer (需要時才建)。
        // 兩按鈕都啟用時不使用分軌，直接播放原曲。
        private MdxEngine.Result _stems; // 播放器目前來源是否為分軌 (漸進計算時即時補寫緩衝用)
        private bool _updatingStemButtons;
        private bool _spectrogramFollowStems = true;
        private readonly ToolStripProgressBar _mdxProgressBar; // MDX 曲線已計算到的秒數: 已算部分即時可用於貼齊/對齊不必等整首算完，未算部分曲線為 0，不可判定。
        private double _vocalCurveReadySeconds;
        private readonly LyricSyncController _sync;
        private readonly StemController _stemController;
        private readonly PlaybackController _playback;
        private readonly AnalysisSession _analysis;
        private Label _firstRunHint;
        private const double DefaultSplitterRatio = 0.64; // 下半區域高度可拖動調整，每次啟動回到預設比例。


        public MainForm()
        {
            _settings.Load();
            Strings.Initialize(_settings.GetString("Language", "auto"));
            InitializeComponent();
            ApplyLanguage();
            ApplySystemIcon();
            _preview = new PreviewControl(txtPreview);
            _menu = new NativeMenu(this);
            _whatsThis = new WhatsThisHelp(this, toolTip2);
            _whatsThis.ActiveChanged += active =>
            {
                UpdateMenuChecks();
                SetStatus(active ? Strings.T("StatusHelpModeClickAnyControlView") : Strings.T("StatusHelpModeOff"));
            };
            UpdateTitle();
            _menu.Create();
            txtLyricEditor.HideSelection = false;
            LoadSettings();
            if (!_settings.FileExisted) ShowFirstRunHint();
            ApplySignatureSettings();
            _menu.RebuildRecent(_recentItems); // 選單在 LoadSettings 前建立，記錄讀入後重建子選單。
            KeyPreview = true;
            AllowDrop = true;

            _timeline = new TimelineControl { Dock = DockStyle.Fill, Name = "timeline" };
            panelTimelineHost.Controls.Add(_timeline);
            _playback = new PlaybackController(
                new PlaybackController.Host
                {
                    Player = _player,
                    Timeline = _timeline,
                    GetAudio = () => _wav,
                    GetClips = () => _lrc.Clips,
                    SetStatus = SetStatus,
                    UpdatePreview = () => UpdatePreview(),
                    SetPlayPauseText = playing => btnLyricPlay.Text = playing ? Strings.T("MenuPauseP") : Strings.T("MenuPlayP"),
                    SetTimeText = text => lblPlaybackTime.Text = text
                });
            _stemController = new StemController(
                new StemController.Host
                {
                    Owner = this,
                    Timeline = _timeline,
                    Player = _player,
                    GetAudio = () => _wav,
                    GetStems = () => _stems,
                    GetMidSpec = () => _midSpec,
                    GetVocalEnabled = () => chkVocal.Checked,
                    GetAccompanimentEnabled = () => chkAccompaniment.Checked,
                    GetFollowStems = () => _spectrogramFollowStems,
                    GetMdxRunning = () => _analysis.MdxRunning,
                    GetFftSize = () => _fftSize,
                    GetPlaybackSeconds = () => _playback.CurrentSeconds,
                    StartMdx = () => _analysis.StartMdx(_wav),
                    SetStatus = SetStatus,
                    UpdatePlaybackButtons = () => _playback.UpdatePlaybackButtons(),
                    UpdatePlaybackTimeLabel = () => _playback.UpdatePlaybackTimeLabel()
                });
            _sync = new LyricSyncController(txtLyricEditor,
                new LyricSyncController.Host
                {
                    GetDocument = () => _lrc,
                    SetDocument = value => _lrc = value,
                    Timeline = _timeline,
                    GetPlaybackSeconds = () => _playback.CurrentSeconds,
                    GetAutoSnap = () => chkAutoSnap.Checked,
                    GetAlignMode = () => AlignMode,
                    GetSnapToleranceMs = () => (double)numSnapTolerance.Value,
                    GetEmptyEndThreshold = () => (double)numEmptyEndThreshold.Value,
                    GetNearestRangeMs = () => (double)numNearestRange.Value,
                    GetVocalCurve = () => _vocalCurve,
                    GetCurveReadySeconds = () => _vocalCurveReadySeconds,
                    ClampClipTime = ClampClipTime,
                    CaptureSnapshot = CaptureSnapshot,
                    RecordUndo = snapshot => _undo.Record(snapshot),
                    PushUndo = PushUndo,
                    SetDirty = SetDirty,
                    SetStatus = SetStatus,
                    UpdateTitle = UpdateTitle,
                    OnClipSelected = OnClipSelected
                });
            _timeline.SpectrogramContrastPosition = trkSpectrogramContrast.Value;
            UpdateContrastLabel();
            _timeline.LogScale = _spectrogramLogScale;
            _timeline.FftSize = _fftSize;
            _timeline.LogScaleChanged += logScale =>
            {
                _spectrogramLogScale = logScale;
                SaveSettings();
            };
            trkSpectrogramContrast.ValueChanged += (sender, e) =>
            {
                _timeline.SpectrogramContrastPosition = trkSpectrogramContrast.Value;
                UpdateContrastLabel();
                SaveSettings();
            };

            // MDX 曲線與句前/句後線顯示開關 (預設全開)。
            _timeline.ShowVocalCurve = chkCurve.Checked;
            _timeline.ShowRiseBeforeLine = chkRiseBefore.Checked;
            _timeline.ShowRiseAfterLine = chkRiseAfter.Checked;
            _timeline.RiseSearchSeconds = (double)numNearestRange.Value / 1000.0;

            chkCurve.CheckedChanged += delegate
            {
                _timeline.ShowVocalCurve = chkCurve.Checked;
                _timeline.Invalidate();
            };

            chkRiseBefore.CheckedChanged += delegate
            {
                _timeline.ShowRiseBeforeLine = chkRiseBefore.Checked;
                _timeline.Invalidate();
            };

            chkRiseAfter.CheckedChanged += delegate
            {
                _timeline.ShowRiseAfterLine = chkRiseAfter.Checked;
            _timeline.RiseSearchSeconds = (double)numNearestRange.Value / 1000.0;
                _timeline.Invalidate();
            };

            // 人聲/伴奏分軌開關: 都啟用直接播放原曲，關掉一個才進入分軌工作，都關完全靜音。
            chkVocal.CheckedChanged += delegate
            {
                if (!_updatingStemButtons) _stemController.ApplyStemMode();
            };

            chkAccompaniment.CheckedChanged += delegate
            {
                if (!_updatingStemButtons) _stemController.ApplyStemMode();
            };

            radAlignBefore.CheckedChanged += (sender, e) => SaveSettings();
            radAlignAfter.CheckedChanged += (sender, e) => SaveSettings();
            radAlignNearest.CheckedChanged += (sender, e) => SaveSettings();

            chkMagnet.CheckedChanged += delegate
            {
                _timeline.MagnetEnabled = chkMagnet.Checked;
                UpdateMenuChecks();
            };

            // 即時預覽預設開啟，開關狀態記憶在 ini，由檢視功能表切換 (ApplyPreviewVisibility)。
            ApplyPreviewVisibility();
            btnSyncSelected.Click += (sender, e) => _sync.SyncSelectedLyricLine();
            btnAutoAlignAll.Click += (sender, e) => _sync.AlignAllToMdxLine();
            btnAutoAlignSelected.Click += (sender, e) => _sync.AlignSelectedToMdxLine();
            chkAutoSnap.CheckedChanged += (sender, e) => SaveSettings();
            numSnapTolerance.ValueChanged += (sender, e) => SaveSettings();
            numEmptyEndThreshold.ValueChanged += (sender, e) => SaveSettings();
            numNearestRange.ValueChanged += delegate
            {
                _timeline.RiseSearchSeconds = (double)numNearestRange.Value / 1000.0;
                SaveSettings();
            };
            numOffsetMs.ValueChanged += delegate
            {
                if (_updatingOffset) return;
                ApplyOffsetToEditorText();
                UpdatePreview(true);
            };

            btnOffsetMinus50.Click += (sender, e) => AdjustOffset(-50);
            btnOffsetMinus10.Click += (sender, e) => AdjustOffset(-10);
            btnOffsetPlus10.Click += (sender, e) => AdjustOffset(10);
            btnOffsetPlus50.Click += (sender, e) => AdjustOffset(50);
            btnLyricBack.Click += (sender, e) => _playback.SeekRelative(-5.0);
            btnLyricPlay.Click += (sender, e) => _playback.TogglePlayPause();
            btnLyricForward.Click += (sender, e) => _playback.SeekRelative(5.0);
            btnExternalEditor.Click += (sender, e) => OpenInExternalEditor();
            btnSaveLyric.Click += (sender, e) => SaveLrc();


            // MDX 計算進度條放狀態列右側，計算時才顯示。
            _mdxProgressBar = new ToolStripProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Width = 220,
                Visible = false
            };
            statusStrip.Items.Add(_mdxProgressBar);
            _analysis = new AnalysisSession(
                new AnalysisSession.Host
                {
                    Owner = this,
                    Timeline = _timeline,
                    Stem = _stemController,
                    Sync = _sync,
                    ProgressBar = _mdxProgressBar,
                    Version = AppVersion,
                    GetAudio = () => _wav,
                    GetMidSpec = () => _midSpec,
                    SetMidSpec = value => _midSpec = value,
                    SetStems = value => _stems = value,
                    SetVocalCurve = value => _vocalCurve = value,
                    GetCurveReadySeconds = () => _vocalCurveReadySeconds,
                    SetCurveReadySeconds = value => _vocalCurveReadySeconds = value,
                    GetFftSize = () => _fftSize,
                    GetAudioPath = () => _audioPath,
                    GetAudioHash = () => _wavHash,
                    GetVocalEnabled = () => chkVocal.Checked,
                    GetAccompanimentEnabled = () => chkAccompaniment.Checked,
                    GetFollowStems = () => _spectrogramFollowStems,
                    SetStatus = SetStatus,
                    GetStatus = () => lblStatus.Text
                });


            // 播放控項按鈕圖形以 GDI+ 實心向量繪製
            btnTransportPrev.Paint += (sender, e) => TransportGlyph.Draw(e.Graphics, btnTransportPrev, 0);
            btnTransportPlay.Paint += (sender, e) => TransportGlyph.Draw(e.Graphics, btnTransportPlay, 1);
            btnTransportPause.Paint += (sender, e) => TransportGlyph.Draw(e.Graphics, btnTransportPause, 2);
            btnTransportStop.Paint += (sender, e) => TransportGlyph.Draw(e.Graphics, btnTransportStop, 3);
            btnTransportNext.Paint += (sender, e) => TransportGlyph.Draw(e.Graphics, btnTransportNext, 4);
            btnTransportPrev.Click += (sender, e) => _playback.SeekToNeighborClip(false);
            btnTransportPlay.Click += (sender, e) => _playback.PlayPlayback();
            btnTransportPause.Click += (sender, e) => _playback.PausePlayback();
            btnTransportStop.Click += (sender, e) => { _playback.StopPlayback(); _playback.SeekTo(0.0); };
            btnTransportNext.Click += (sender, e) => _playback.SeekToNeighborClip(true);
            txtLyricEditor.TextChanged += _sync.OnLyricEditorTextChanged;
            txtLyricEditor.TextChanged += delegate
            {
                SyncOffsetFromEditorText();
                UpdatePreview(true);
            };

            txtLyricEditor.MouseUp += (sender, e) => _sync.OnLyricEditorCursorMoved();
            txtLyricEditor.KeyUp += (sender, e) => _sync.OnLyricEditorCursorMoved();
            txtLyricEditor.Click += (sender, e) => _sync.OnLyricEditorCursorMoved();
            Shown += delegate
            {
                UpdateInspectorRowHeight();
                UpdateLowerPanelMinimum();
                ApplySplitterRatio();
            };

            _timeline.ClipSelected += OnClipSelected;
            _timeline.ClipTimeChanged += clip => _sync.UpdateLyricEditorToken(clip);
            _timeline.EditStarted += () => PushUndo();
            _timeline.EditCommitted += delegate
            {
                SetDirty(true);
                _sync.RefreshLyricEditorText(false);
            };

            _timeline.SeekRequested += _playback.ScrubTo;
            _timeline.SeekEnded += _playback.OnSeekEnded;
            _timeline.ViewChanged += UpdateScrollBar;
            _timeline.FftSizeChanged += OnFftSizeChanged;
            hScrollBar.Scroll += OnScrollBarScroll;
            hScrollBar.ValueChanged += OnScrollBarValueChanged;
            _timeline.CursorInfoChanged += info => lblCursor.Text = info;

            _timer.Interval = 30;
            _timer.Tick += (sender, e) => _playback.OnTimerTick();
            _timer.Start();

            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;
            FormClosing += OnFormClosing;
        }

        private void SetStatus(string message)
        {
            lblStatus.Text = message;
        }

        private void SetDirty(bool dirty)
        {
            _dirty = dirty;
            UpdateTitle();
        }

        private void UpdateTitle()
        {
            // 有檔案用檔名，沒有檔案時 '未命名'，已修改或文字區未套用變更時在最前面加 *。
            string name = (_lrc != null && _lrc.FilePath != null) ? Path.GetFileName(_lrc.FilePath) : Strings.T("TextUntitled");
            bool modified = _dirty || (_sync != null && _sync.IsDirty);
            Text = (modified ? "*" : string.Empty) + name + " - " + AppName + " v" + AppVersion;
        }


        #region 開啟檔案

        private void OpenWavDialog()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = Strings.T("TextAudioFilesWavFlacMp3M4a");
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    LoadWav(dialog.FileName);
                }
            }
        }


        private void OpenLrcDialog()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = Strings.T("TextLRCLyricsLrcTxtAllFiles");
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    LoadLrc(dialog.FileName);
                }
            }
        }

        #endregion



        private void LoadWav(string path, bool loadPaired = true)
        {
            bool vocalOnly = path.EndsWith(".vocal", StringComparison.OrdinalIgnoreCase);
            string basePath = vocalOnly ? path.Substring(0, path.Length - ".vocal".Length) : path;
            try
            {
                SetStatus(Strings.T("StatusLoadingAudio"));
                Application.DoEvents();

                _wav = FileSignature.Detect(path) == FileKind.Wave ? AudioBuffer.Load(path) : MediaFoundationDecoder.Decode(path); // 以檔案簽名辨識種類，不靠副檔名。
                _player.Load(_wav);
                _wavHash = VocalFile.HashFile(path);
                _audioPath = path;
                _midSpec = null;
                _vocalCurve = null;
                _timeline.VocalCurve = null;
                _stems = null; // 載入新音訊檔案後重設音軌
                _stemController.ResetPlayback();
                _stemController.ClearStemSpecs();
                _timeline.OverlayText = null;
                _updatingStemButtons = true;
                chkVocal.Checked = true;
                chkAccompaniment.Checked = true;
                _updatingStemButtons = false;

                _timeline.Duration = _wav.DurationSeconds;
                _timeline.PlayheadTime = 0.0;
                _stemController.SetMidLane();
                _timeline.FitToWidth();
                _playback.UpdatePlaybackButtons();
                _playback.UpdatePlaybackTimeLabel();

                SetStatus(Strings.Format("StatusLoaded01Channels2Hz", Path.GetFileName(path), _wav.Channels, _wav.SampleRate, LrcDocument.FormatTime(_wav.DurationSeconds)));
                UpdateScrollBar();

                // .vocal 檔案 (FLAC 人聲 + 標籤內曲線) 存在時自動載入，直接載入 .vocal 時只播人聲，曲線取標籤。
                bool curveHit;
                float[] cachedCurve;
                if (vocalOnly)
                {
                    curveHit = VocalFile.TryLoadCurve(path, out cachedCurve);
                }
                else
                {
                    curveHit = VocalFile.TryLoad(path, _wavHash, _wav, out cachedCurve, out MdxEngine.Result vocalStems);
                    if (vocalStems != null) _stems = vocalStems;
                }
                _analysis.StartSpectrogram(_wav.MidSource(), _wav.SampleRate);
                if (curveHit)
                {
                    _vocalCurve = cachedCurve;
                    _vocalCurveReadySeconds = _wav.DurationSeconds;
                    _timeline.VocalCurve = cachedCurve;
                    _timeline.Invalidate();
                    SetStatus(_stems != null ? Strings.T("StatusLoadedMDXCurveStemsFromVocal") : Strings.T("StatusLoadedMDXVocalCurveFromVocal"));
                }
                else if (!vocalOnly)
                {
                    _analysis.StartMdx(_wav);
                }

                AddRecentItem(path);
                bool pairCancelled = false;
                if (loadPaired)
                {
                    // 配對表優先，其次同名 sibling LRC，目前文件有未儲存變更時 LoadLrc 會先詢問，取消則不記錄新配對。
                    string pairedLrc = _settings.FindLrcForAudio(Path.GetFullPath(basePath));
                    bool pairHandled = false;
                    if (pairedLrc != null)
                    {
                        if (File.Exists(pairedLrc))
                        {
                            pairHandled = true;
                            if (!string.Equals(_lrc?.FilePath, pairedLrc, StringComparison.OrdinalIgnoreCase))
                            {
                                if (!LoadLrc(pairedLrc, false))
                                {
                                    pairCancelled = true;
                                }
                            }
                        }
                        else
                        {
                            _settings.RemovePairForAudio(Path.GetFullPath(path));
                            SaveSettings();
                        }
                    }
                    if (!pairHandled && !pairCancelled)
                    {
                        string siblingLrc = Path.ChangeExtension(basePath, ".lrc");
                        if (!File.Exists(siblingLrc))
                        {
                            siblingLrc = Path.ChangeExtension(basePath, ".txt");
                        }
                        if (File.Exists(siblingLrc) && !string.Equals(_lrc?.FilePath, siblingLrc, StringComparison.OrdinalIgnoreCase))
                        {
                            if (!LoadLrc(siblingLrc, false))
                            {
                                pairCancelled = true;
                            }
                        }
                    }
                }
                if (!pairCancelled)
                {
                    RememberCurrentPair();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Strings.T("DialogLoadFailed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                SetStatus(Strings.T("StatusFailedLoadAudio"));
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        /// <summary>
        /// 開新檔案: 清空已載入音訊，LRC，分軌與曲線，取消背景計算並釋放記憶體，回到啟動狀態。有未儲存變更時先確認。
        /// </summary>
        private void NewFile()
        {
            if ((_dirty || _sync.IsDirty) && !ConfirmDiscardChanges())  return;
            
            _analysis.CancelAll();
            _player.Clear();
            _wav = null;
            _audioPath = null;
            _wavHash = null;
            _midSpec = null;
            _vocalCurve = null;
            _vocalCurveReadySeconds = 0;
            _stems = null;
            _stemController.ResetPlayback();
            _stemController.ClearStemSpecs();
            _lrc = LrcDocument.CreateNew();
            _undo.Clear();
            _timeline.SetLanes(null);
            _timeline.Clips = _lrc.Clips;
            _timeline.SelectedClip = null;
            _timeline.VocalCurve = null;
            _timeline.OverlayText = null;
            _timeline.Duration = 0;
            _timeline.PlayheadTime = 0;
            _updatingStemButtons = true;
            chkVocal.Checked = true;
            chkAccompaniment.Checked = true;
            _updatingStemButtons = false;
            _sync.RefreshLyricEditorText(true);
            UpdatePreview(true);
            _playback.UpdatePlaybackButtons();
            _playback.UpdatePlaybackTimeLabel();
            UpdateScrollBar();
            _timeline.Invalidate();
            SetDirty(false);
            UpdateTitle();
            SetStatus(Strings.Format("StatusNewFileStartedManagedMemory0", GC.GetTotalMemory(false) / 1048576.0, System.Diagnostics.Process.GetCurrentProcess().WorkingSet64 / 1048576.0));

            // 大陣列在 LOH 強制壓縮回收才會把區段還給系統。
            GC.Collect(2, GCCollectionMode.Forced, true, true);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, true, true); // 清理第二次確定完全清理
        }

        private bool LoadLrc(string path, bool loadPaired = true)
        {
            try
            {
                if ((_dirty || _sync.IsDirty) && !ConfirmDiscardChanges()) return false;
                _lrc = LrcDocument.Load(path);
                _timeline.Clips = _lrc.Clips;
                _undo.Clear();
                SetDirty(false);
                _sync.RefreshLyricEditorText(true);
                _timeline.SelectedClip = _lrc.Clips.Count > 0 ? _lrc.Clips[0] : null;
                OnClipSelected(_timeline.SelectedClip);
                _timeline.Invalidate();
                SetStatus(Strings.Format("StatusLoaded01LyricLines", Path.GetFileName(path), _lrc.Clips.Count));
                UpdateTitle();
                AddRecentItem(path);
                if (loadPaired)
                {
                    string pairedAudio = _settings.FindAudioForLrc(Path.GetFullPath(path));
                    if (pairedAudio != null)
                    {
                        if (File.Exists(pairedAudio))
                        {
                            if (!string.Equals(_audioPath, pairedAudio, StringComparison.OrdinalIgnoreCase))
                            {
                                LoadWav(pairedAudio, false);
                            }
                        }
                        else
                        {
                            _settings.RemovePairForLrc(Path.GetFullPath(path));
                            SaveSettings();
                        }
                    }
                }
                RememberCurrentPair();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Strings.T("DialogFailedLoadLyrics"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        /// <summary>
        /// 音訊與 LRC 同時載入時記錄配對到 INI，之後開任一邊自動開另一邊。
        /// </summary>
        private void RememberCurrentPair()
        {
            if (string.IsNullOrEmpty(_audioPath) || _lrc == null || string.IsNullOrEmpty(_lrc.FilePath)) return;
            _settings.RememberPair(Path.GetFullPath(_audioPath), Path.GetFullPath(_lrc.FilePath));
            SaveSettings();
        }

        /// <summary>
        /// 重新整理: 從磁碟重新載入目前 LRC 檔案。有未儲存變更時先確認 (儲存/捨棄/取消)。
        /// </summary>
        private void ReloadLrc()
        {
            if (_lrc == null || _lrc.FilePath == null)
            {
                SetStatus(Strings.T("StatusLRCFileOpen"));
                return;
            }
            LoadLrc(_lrc.FilePath, false);
            UpdatePreview(true);
        }

        private bool ConfirmDiscardChanges()
        {
            DialogResult result = MessageBox.Show(this, Strings.T("DialogDoWantSaveChanges"), Strings.T("DialogWarning"), MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
            if (result == DialogResult.Cancel) return false;
            if (result == DialogResult.Yes) return SaveLrc();
            return true;
        }


        #region 水平捲軸與 FFT 大小

        /// <summary>
        /// 捲軸單位 10ms。HScrollBar 可達最大值為 Maximum - LargeChange + 1，所以 Maximum 要加回 LargeChange。
        /// </summary>
        private void UpdateScrollBar()
        {
            if (_updatingScrollBar) return;
            _updatingScrollBar = true;
            try
            {
                int total = (int)Math.Ceiling(_timeline.Duration * 100.0);
                int large = Math.Max(1, (int)Math.Round(_timeline.VisibleSeconds * 100.0));
                hScrollBar.Minimum = 0;
                hScrollBar.LargeChange = large;
                hScrollBar.SmallChange = Math.Max(1, large / 10);
                hScrollBar.Maximum = Math.Max(large - 1, total + large - 1);
                int value = (int)Math.Round(_timeline.ViewStart * 100.0);
                hScrollBar.Value = Math.Max(0, Math.Min(hScrollBar.Maximum - large + 1, value));
                hScrollBar.Enabled = total > large;
            }
            finally
            {
                _updatingScrollBar = false;
            }
        }

        private void OnScrollBarScroll(object sender, ScrollEventArgs e)
        {
            if (_updatingScrollBar) return;
            _timeline.ViewStart = e.NewValue / 100.0;
        }

        private void OnScrollBarValueChanged(object sender, EventArgs e)
        {
            if (_updatingScrollBar) return;
            _timeline.ViewStart = hScrollBar.Value / 100.0;
        }

        private void OnFftSizeChanged(int fftSize)
        {
            _fftSize = fftSize;
            SaveSettings();
            _stemController.ClearStemSpecs();
            if (_spectrogramFollowStems && _stems != null &&                chkVocal.Checked != chkAccompaniment.Checked)
            {
                _stemController.EnsureStemSpectrogram();
            }
            if (_wav == null)
            {
                SetStatus(Strings.Format("StatusFFTSizeSet0", fftSize));
                return;
            }
            SetStatus(Strings.Format("StatusFFTSizeSet0RebuildingSpectrogram", fftSize));
            _analysis.StartSpectrogram(_wav.MidSource(), _wav.SampleRate);
        }

        #endregion


        private readonly PreviewControl _preview;
        private bool _updatingOffset;
        private bool _versionBackup;
        private string _signatureBy = string.Empty;
        private readonly string AppName = ((AssemblyTitleAttribute)Attribute.GetCustomAttribute(Assembly.GetExecutingAssembly(), typeof(AssemblyTitleAttribute))).Title;
        private readonly string AppVersion = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        private bool _signatureReEnabled = true;
        private bool _signatureVeEnabled = true;
        private string _wavHash;
        private string _audioPath;
        private bool _previewEnabled = true;
        private readonly NativeMenu _menu;
        private readonly WhatsThisHelp _whatsThis;

        /// <summary>對齊模式: 0 句前線, 1 句後線, 2 最接近的線。</summary>
        private int AlignMode
        {
            get
            {
                return radAlignAfter.Checked ? 1 : radAlignBefore.Checked ? 0 : 2;
            }
        }

        private readonly List<string> _recentItems = new List<string>();



        #region 編輯

        private void OnClipSelected(LyricClip clip)
        {
            _sync.SelectLyricEditorLine(clip);
        }

        private double ClampClipTime(LyricClip clip, double time)
        {
            int index = _lrc.Clips.IndexOf(clip);
            double min = index > 0 ? _lrc.Clips[index - 1].Time + 0.12 : 0.0;
            double max = index + 1 < _lrc.Clips.Count ? _lrc.Clips[index + 1].Time - 0.12 : (_wav != null ? _wav.DurationSeconds : double.MaxValue);
            if (max < min) return (min + max) / 2.0; // 相鄰行間距不足 0.24 秒時 min 會大於 max，取兩者中點避免被夾到相鄰行另一側。
            return Math.Max(min, Math.Min(max, time));
        }

        private void NudgeSelected(double deltaSeconds)
        {
            LyricClip clip = _timeline.SelectedClip;
            if (clip == null || _lrc == null) return;
            double clamped = ClampClipTime(clip, clip.Time + deltaSeconds);
            if (Math.Abs(clamped - clip.Time) < 1e-9) return;
            PushUndo();
            clip.Time = clamped;
            clip.DeltaMs = null;
            clip.NeedsReview = false;
            SetDirty(true);
            _timeline.Invalidate();
            _sync.UpdateLyricEditorToken(clip);
            _sync.RefreshLyricEditorDirtyFlag();
        }

        // 復原／重做 

        private Snapshot CaptureSnapshot()
        {
            var snapshot = new Snapshot
            {
                DocumentText = _lrc.GetText(),
                EditorText = txtLyricEditor.Text,
                Times = new double[_lrc.Clips.Count],
                Deltas = new double?[_lrc.Clips.Count],
                Flags = new bool[_lrc.Clips.Count],
                SelectedIndex = _timeline.SelectedClip != null ? _lrc.Clips.IndexOf(_timeline.SelectedClip) : -1,
                WasDirty = _dirty
            };
            for (int i = 0; i < _lrc.Clips.Count; i++)
            {
                snapshot.Times[i] = _lrc.Clips[i].Time;
                snapshot.Deltas[i] = _lrc.Clips[i].DeltaMs;
                snapshot.Flags[i] = _lrc.Clips[i].NeedsReview;
            }
            return snapshot;
        }

        private void ApplySnapshot(Snapshot snapshot)
        {
            _lrc.ReplaceText(snapshot.DocumentText);
            _timeline.Clips = _lrc.Clips;
            for (int i = 0; i < _lrc.Clips.Count && i < snapshot.Times.Length; i++)
            {
                _lrc.Clips[i].Time = snapshot.Times[i];
                _lrc.Clips[i].DeltaMs = snapshot.Deltas[i];
                _lrc.Clips[i].NeedsReview = snapshot.Flags[i];
            }
            _sync.SetEditorText(snapshot.EditorText);
            LyricClip selected = null;
            if (snapshot.SelectedIndex >= 0 && snapshot.SelectedIndex < _lrc.Clips.Count)
            {
                selected = _lrc.Clips[snapshot.SelectedIndex];
            }
            else if (_lrc.Clips.Count > 0)
            {
                selected = _lrc.Clips[0];
            }
            _timeline.SelectedClip = selected;
            OnClipSelected(selected);
            SetDirty(snapshot.WasDirty);
            _timeline.Invalidate();
            _sync.RefreshLyricEditorDirtyFlag();
        }

        private void PushUndo()
        {
            if (_lrc == null) return;
            _undo.Record(CaptureSnapshot());
        }

        private void Undo()
        {
            if (_lrc == null || !_undo.CanUndo)
            {
                SetStatus(Strings.T("StatusThereNothingUndo"));
                return;
            }
            ApplySnapshot(_undo.Undo(CaptureSnapshot()));
            SetStatus(Strings.T("StatusUndidLastStep"));
        }

        private void Redo()
        {
            if (_lrc == null || !_undo.CanRedo) return;
            ApplySnapshot(_undo.Redo(CaptureSnapshot()));
            SetStatus(Strings.T("StatusRedone"));
        }

        #endregion



        #region 儲存

        private bool SaveLrc()
        {
            if (_lrc == null) _lrc = LrcDocument.CreateNew();
            // 壓縮在文件寫出層必要執行 BuildContent，編輯器內維持逐行展開方便編輯。
            if (_sync.IsDirty && !_sync.ApplyLyricEditorText())
            {
                return false;
            }
            if (_lrc.FilePath == null && !_dirty &&
                string.IsNullOrWhiteSpace(txtLyricEditor.Text))
            {
                SetStatus(Strings.T("StatusThereNothingSave"));
                return false;
            }
            if (!_dirty && _lrc.FilePath != null)
            {
                _sync.RefreshLyricEditorText(true);
                SetStatus(Strings.T("StatusFileHasChanged"));
                return true;
            }
            try
            {
                if (_lrc.FilePath == null)
                {
                    // 從零建立的新檔案: 第一次儲存先選路徑，預設與音訊檔案相同路徑。
                    using (var dialog = new SaveFileDialog())
                    {
                        dialog.Filter = Strings.T("TextLRCLyricsLrcAllFiles");
                        dialog.DefaultExt = "lrc";
                        dialog.AddExtension = true;
                        if (_wav != null)
                        {
                            dialog.InitialDirectory = Path.GetDirectoryName(_wav.FilePath);
                            dialog.FileName = Path.GetFileNameWithoutExtension(_wav.FilePath) + ".lrc";
                        }
                        else
                        {
                            dialog.FileName = Strings.T("TextUntitledLrc");
                        }
                        if (dialog.ShowDialog(this) != DialogResult.OK)
                        {
                            SetStatus(Strings.T("StatusSaveCanceled"));
                            return false;
                        }
                        string savedPath = _lrc.SaveToNewFile(dialog.FileName);
                        _sync.RefreshLyricEditorText(true);
                        SetDirty(false);
                        UpdateTitle();
                        SetStatus(Strings.Format("StatusSaved0", Path.GetFileName(savedPath)));
                        return true;
                    }
                }
                string versionPath = _lrc.Save(_versionBackup);
                _sync.RefreshLyricEditorText(true);
                SetDirty(false);
                SetStatus(_versionBackup ? Strings.Format("StatusSavedCreatedVersion0", Path.GetFileName(versionPath)) : Strings.Format("StatusSaved02", Path.GetFileName(versionPath)));
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Strings.T("DialogError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        #endregion


        #region 快速鍵與拖放

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            bool textInputFocused = txtLyricEditor.Focused;
            bool typingInEditor = txtLyricEditor.Focused && _sync.IsDirty;

            if (e.KeyCode == Keys.F5) // 重新整理 LRC
            {
                ReloadLrc();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.N) // 開新檔案
            {
                NewFile();
            }
            else if (e.Control && e.KeyCode == Keys.S) // 儲存 LRC
            {
                SaveLrc();
            }
            else if (e.Control && e.KeyCode == Keys.Z && !e.Shift && !typingInEditor) // 復原
            {
                Undo();
            }
            else if (e.Control && (e.KeyCode == Keys.Y || (e.Shift && e.KeyCode == Keys.Z)) && !typingInEditor) // 重做
            {
                Redo();
            }
            else if (textInputFocused)
            {
                return;
            }
            else if (e.KeyCode == Keys.Space && _timeline.Focused) // 播放/暫停
            {
                _playback.TogglePlayPause();
            }
            else if (e.Shift && e.KeyCode == Keys.Oemcomma)
            {
                _playback.SeekRelative(-5.0);
            }
            else if (e.Shift && e.KeyCode == Keys.OemPeriod)
            {
                _playback.SeekRelative(5.0);
            }
            else if (e.KeyCode == Keys.Oemcomma)
            {
                NudgeSelected(e.Alt ? -0.100 : -0.010);
            }
            else if (e.KeyCode == Keys.OemPeriod)
            {
                NudgeSelected(e.Alt ? 0.100 : 0.010);
            }
            else
            {
                return;
            }
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            if (!(e.Data.GetData(DataFormats.FileDrop) is string[] files)) return;
            foreach (string file in files)
            {
                FileKind kind = FileSignature.Detect(file);
                if (FileSignature.IsAudio(kind))
                {
                    LoadWav(file);
                }
                else if (kind == FileKind.LrcText || string.Equals(Path.GetExtension(file), ".txt", StringComparison.OrdinalIgnoreCase))
                {
                    LoadLrc(file);
                }
            }
        }

        #endregion



        private void UpdateContrastLabel()
        {
            lblSpectrogramContrast.Text = TimelineMath.ContrastSliderLabel(trkSpectrogramContrast.Value);
        }

        /// <summary>依目前語言套用設計器控制項文字與工具提示，設計器保留繁體中文原值。</summary>
        private void ApplyLanguage()
        {
            chkVocal.Text = Strings.T("LabelVocals");
            chkAccompaniment.Text = Strings.T("LabelAccompaniment");
            chkCurve.Text = Strings.T("LabelMDXCurve");
            chkRiseBefore.Text = Strings.T("LabelBeforeLine");
            chkRiseAfter.Text = Strings.T("LabelAfterLine");
            chkMagnet.Text = Strings.T("LabelMagnet");
            lblSpectrogramContrast.Text = Strings.T("LabelSpectrogramContrast2");
            groupSync.Text = Strings.T("LabelSyncOptions");
            btnSyncSelected.Text = Strings.T("MenuSyncSelectedLineS");
            chkAutoSnap.Text = Strings.T("MenuSnapVocalsV");
            radAlignBefore.Text = Strings.T("LabelAlignBeforeLine");
            radAlignAfter.Text = Strings.T("LabelAlignAfterLine");
            radAlignNearest.Text = Strings.T("LabelAlignNearestLine");
            btnAutoAlignAll.Text = Strings.T("ButtonAlignAll");
            btnAutoAlignSelected.Text = Strings.T("ButtonAutoAlign");
            lblEmptyEndThreshold.Text = Strings.T("LabelEmptyLineEndThreshold");
            lblNearestRange.Text = Strings.T("LabelNearestSearchRange");
            groupOffset.Text = Strings.T("LabelOffset");
            groupPlayback.Text = Strings.T("LabelPlaybackOptions");
            lblPlaybackTimeCaption.Text = Strings.T("LabelPlaybackTime");
            // 各語言標籤長度不同，相鄰控制項依實際寬度接續排列，不用固定座標。
            numSnapTolerance.Left = chkAutoSnap.Right + 12;
            lblSnapToleranceUnit.Left = numSnapTolerance.Right + 10;
            numEmptyEndThreshold.Left = lblEmptyEndThreshold.Right + 12;
            numNearestRange.Left = lblNearestRange.Right + 12;
            lblNearestRangeUnit.Left = numNearestRange.Right + 10;
            radAlignAfter.Left = radAlignBefore.Right + 12;
            radAlignNearest.Left = radAlignAfter.Right + 12;
            lblPlaybackTime.Left = lblPlaybackTimeCaption.Right + 6;
            btnLyricPlay.Text = Strings.T("MenuPlayP");
            btnSaveLyric.Text = Strings.T("ButtonSave");
            btnExternalEditor.Text = Strings.T("ButtonOpenExternalEditor");
            lblStatus.Text = Strings.T("StatusReady");
            UpdateTitle();
            toolTip2.SetToolTip(panelInspector, Strings.T("HelpPlaybackDisplayToolbarRNTransportControls"));
            toolTip1.SetToolTip(btnTransportPrev, Strings.T("TooltipGoPreviousLyricLine"));
            toolTip2.SetToolTip(btnTransportPrev, Strings.T("HelpPreviousLineRNMovesPlayCursor"));
            toolTip1.SetToolTip(btnTransportPlay, Strings.T("TooltipPlay"));
            toolTip2.SetToolTip(btnTransportPlay, Strings.T("HelpPlayRNPlaysFromPlayCursor"));
            toolTip1.SetToolTip(btnTransportPause, Strings.T("TooltipPause"));
            toolTip2.SetToolTip(btnTransportPause, Strings.T("HelpPauseRNStopsAtCurrentPosition"));
            toolTip1.SetToolTip(btnTransportStop, Strings.T("TooltipStop"));
            toolTip2.SetToolTip(btnTransportStop, Strings.T("HelpStopRNStopsPlaybackMovesPlay"));
            toolTip1.SetToolTip(btnTransportNext, Strings.T("TooltipGoNextLyricLine"));
            toolTip2.SetToolTip(btnTransportNext, Strings.T("HelpNextLineRNMovesPlayCursor"));
            toolTip2.SetToolTip(panelSpacer, Strings.T("HelpEmptySpaceRNThisPlaceholderCan"));
            toolTip1.SetToolTip(chkVocal, Strings.T("TooltipToggleVocalStem"));
            toolTip2.SetToolTip(chkVocal, Strings.T("HelpVocalsRNWithOnlyVocalsEnabled"));
            toolTip1.SetToolTip(chkAccompaniment, Strings.T("TooltipToggleAccompanimentStem"));
            toolTip2.SetToolTip(chkAccompaniment, Strings.T("HelpAccompanimentRNWithOnlyAccompanimentEnabled"));
            toolTip1.SetToolTip(chkCurve, Strings.T("TooltipShowHideMDXVocalCurve"));
            toolTip2.SetToolTip(chkCurve, Strings.T("HelpMDXCurveRNTheGreenCurve"));
            toolTip1.SetToolTip(chkRiseBefore, Strings.T("TooltipShowHideBeforeLines"));
            toolTip2.SetToolTip(chkRiseBefore, Strings.T("HelpBeforeLineRNTheLastVocal"));
            toolTip1.SetToolTip(chkRiseAfter, Strings.T("TooltipShowHideAfterLines"));
            toolTip2.SetToolTip(chkRiseAfter, Strings.T("HelpAfterLineRNTheFirstVocal"));
            toolTip1.SetToolTip(chkMagnet, Strings.T("TooltipToggleLyricClipSnapping"));
            toolTip2.SetToolTip(chkMagnet, Strings.T("HelpMagnetRNWhenDraggedNearPlay"));
            toolTip1.SetToolTip(lblSpectrogramContrast, Strings.T("TooltipAdjustSpectrogramContrast"));
            toolTip2.SetToolTip(lblSpectrogramContrast, Strings.T("HelpSpectrogramContrastRNMoveRightIncrease"));
            toolTip2.SetToolTip(panelTimelineHost, Strings.T("HelpTimelineRNClickLyricClipSelect"));
            toolTip2.SetToolTip(hScrollBar, Strings.T("HelpHorizontalScrollBarRNViewsOther"));
            toolTip2.SetToolTip(groupSync, Strings.T("HelpSyncOptionsRNSettingsSyncingAuto"));
            toolTip1.SetToolTip(btnSyncSelected, Strings.T("TooltipSyncSelectedLyricCurrentPlaybackTime"));
            toolTip2.SetToolTip(btnSyncSelected, Strings.T("HelpSyncSelectedLineRNInsertsUpdates"));
            toolTip1.SetToolTip(chkAutoSnap, Strings.T("TooltipAutomaticallyCorrectVocalPositionWhenSyncing"));
            toolTip2.SetToolTip(chkAutoSnap, Strings.T("HelpSnapVocalsRNLyricLinesSnap"));
            toolTip1.SetToolTip(radAlignBefore, Strings.T("TooltipUseBeforeLineAsAutoAlign"));
            toolTip2.SetToolTip(radAlignBefore, Strings.T("HelpAlignBeforeLineRNSearchesOnly"));
            toolTip1.SetToolTip(radAlignAfter, Strings.T("TooltipUseAfterLineAsAutoAlign"));
            toolTip2.SetToolTip(radAlignAfter, Strings.T("HelpAlignAfterLineRNSearchesOnly"));
            toolTip1.SetToolTip(radAlignNearest, Strings.T("TooltipUseNearestReferenceLineAutoAlign"));
            toolTip2.SetToolTip(radAlignNearest, Strings.T("HelpAlignNearestLineRNSearchesBefore"));
            toolTip2.SetToolTip(numSnapTolerance, Strings.T("HelpSnapToleranceRNInMillisecondsBefore"));
            toolTip1.SetToolTip(btnAutoAlignAll, Strings.T("TooltipAutoAlignAllLyricsSelectedMode"));
            toolTip2.SetToolTip(btnAutoAlignAll, Strings.T("HelpAlignAllRNCorrectsAllTimestamps"));
            toolTip1.SetToolTip(btnAutoAlignSelected, Strings.T("TooltipAutoAlignSelectedLyrics"));
            toolTip2.SetToolTip(btnAutoAlignSelected, Strings.T("HelpAutoAlignRNCorrectsTimestampsRubber"));
            toolTip2.SetToolTip(lblEmptyEndThreshold, Strings.T("HelpEmptyLineEndThresholdRNEmpty"));
            toolTip2.SetToolTip(lblNearestRange, Strings.T("HelpNearestSearchRangeRNInMilliseconds"));
            toolTip2.SetToolTip(groupOffset, Strings.T("HelpOffsetRNGlobalLRCTimeOffset"));
            toolTip2.SetToolTip(numOffsetMs, Strings.T("HelpOffsetRNWrittenOffsetTagMilliseconds"));
            toolTip1.SetToolTip(btnOffsetPlus50, Strings.T("Tooltip50MsEarlier"));
            toolTip2.SetToolTip(btnOffsetPlus50, Strings.T("Help50MsEarlierRNShowsAll"));
            toolTip1.SetToolTip(btnOffsetPlus10, Strings.T("Tooltip10MsEarlier"));
            toolTip2.SetToolTip(btnOffsetPlus10, Strings.T("Help10MsEarlierRNShowsAll"));
            toolTip1.SetToolTip(btnOffsetMinus10, Strings.T("Tooltip10MsLater"));
            toolTip2.SetToolTip(btnOffsetMinus10, Strings.T("Help10MsLaterRNShowsAll"));
            toolTip1.SetToolTip(btnOffsetMinus50, Strings.T("Tooltip50MsLater"));
            toolTip2.SetToolTip(btnOffsetMinus50, Strings.T("Help50MsLaterRNShowsAll"));
            toolTip2.SetToolTip(groupPlayback, Strings.T("HelpPlaybackOptionsRNPlaybackControlsCurrent"));
            toolTip2.SetToolTip(lblPlaybackTimeCaption, Strings.T("HelpPlaybackTimeRNShowsCurrentPlayback"));
            toolTip1.SetToolTip(btnLyricBack, Strings.T("TooltipBack5Seconds"));
            toolTip2.SetToolTip(btnLyricBack, Strings.T("HelpBack5SecondsRNMovesPlayback"));
            toolTip1.SetToolTip(btnLyricPlay, Strings.T("TooltipPlayPause"));
            toolTip2.SetToolTip(btnLyricPlay, Strings.T("HelpPlayPauseRNPausesDuringPlayback"));
            toolTip1.SetToolTip(btnLyricForward, Strings.T("TooltipForward5Seconds"));
            toolTip2.SetToolTip(btnLyricForward, Strings.T("HelpForward5SecondsRNMovesPlayback"));
            toolTip2.SetToolTip(txtLyricEditor, Strings.T("HelpLyricEditorRNOneTimestampLyric"));
            toolTip1.SetToolTip(btnSaveLyric, Strings.T("TooltipSaveCurrentFile"));
            toolTip2.SetToolTip(btnSaveLyric, Strings.T("HelpSaveRNAppliesEditorContentsWrites"));
            toolTip1.SetToolTip(btnExternalEditor, Strings.T("TooltipOpenCurrentFileNotepad"));
            toolTip2.SetToolTip(btnExternalEditor, Strings.T("HelpOpenExternalEditorRNSavesUnapplied"));
            toolTip2.SetToolTip(txtPreview, Strings.T("HelpPreviewRNTheCurrentLyricCentered"));
            toolTip2.SetToolTip(statusStrip, Strings.T("HelpStatusBarRNShowsStatusMessages"));
            toolTip2.SetToolTip(this, Strings.T("HelpWhatRNYouClickedBorderPart"));
        }
        private void LoadSettings()
        {
            _settings.Load();
            chkAutoSnap.Checked = _settings.GetBool("AutoSnap", chkAutoSnap.Checked);
            _versionBackup = _settings.GetBool("VersionBackup", false);
            _signatureBy = _settings.GetString("SignatureBy", string.Empty);
            _signatureReEnabled = _settings.GetBool("SignatureReEnabled", true);
            _signatureVeEnabled = _settings.GetBool("SignatureVeEnabled", true);
            if (_settings.Contains("AlignMode"))
            {
                int mode = _settings.GetInt("AlignMode", 2);
                radAlignBefore.Checked = mode == 0;
                radAlignAfter.Checked = mode == 1;
                radAlignNearest.Checked = mode == 2;
            }
            _previewEnabled = _settings.GetBool("Preview", true);
            _spectrogramFollowStems = _settings.GetBool("SpectrogramFollowStems", true);
            _spectrogramLogScale = _settings.GetString("SpectrogramScale", "Logarithmic") != "Linear";
            int fftSize = _settings.GetInt("SpectrogramFftSize", _fftSize);
            if (fftSize == 512 || fftSize == 1024 || fftSize == 2048 || fftSize == 4096 || fftSize == 8192)
            {
                _fftSize = fftSize;
            }

            if (_settings.Contains("SpectrogramContrastStop2"))
            {
                trkSpectrogramContrast.Value = TimelineMath.ClampContrastSliderPosition(_settings.GetInt("SpectrogramContrastStop2", trkSpectrogramContrast.Value));
            }
            else if (_settings.Contains("SpectrogramContrastStop"))
            {
                trkSpectrogramContrast.Value = TimelineMath.ContrastSliderPositionFromPreviousStop(_settings.GetInt("SpectrogramContrastStop", 0));
            }
            else if (_settings.Contains("SpectrogramContrastPosition"))
            {
                trkSpectrogramContrast.Value = TimelineMath.ContrastSliderPositionFromLegacyPosition(_settings.GetInt("SpectrogramContrastPosition", 0));
            }
            else if (_settings.Contains("SpectrogramContrast"))
            {
                trkSpectrogramContrast.Value = TimelineMath.ContrastSliderPositionFromGamma(_settings.GetInt("SpectrogramContrast", 160) / 100.0);
            }
            numEmptyEndThreshold.Value = Math.Max(numEmptyEndThreshold.Minimum, Math.Min(numEmptyEndThreshold.Maximum, (decimal)_settings.GetDouble("EmptyEndThreshold", (double)numEmptyEndThreshold.Value)));
            numNearestRange.Value = Math.Max(numNearestRange.Minimum, Math.Min(numNearestRange.Maximum, _settings.GetInt("NearestRangeMs", (int)numNearestRange.Value)));
            numSnapTolerance.Value = Math.Max(numSnapTolerance.Minimum, Math.Min(numSnapTolerance.Maximum, _settings.GetInt("SnapToleranceMs", (int)numSnapTolerance.Value)));
            _recentItems.Clear();
            _recentItems.AddRange(_settings.RecentItems);
        }

        /// <summary>
        /// 播放工具列列高依播放按鈕實際所需高度計算。
        /// </summary>
        private void UpdateInspectorRowHeight()
        {
            // 列高以播放按鈕為準，對比控制桿高度不列入否則列被撐高多出一行空行。
            int needed = btnTransportPlay.Bottom + panelInspector.Padding.Vertical + panelInspector.Margin.Vertical;
            if (rootLayout.RowStyles[1].Height < needed)
            {
                rootLayout.RowStyles[1].Height = needed;
            }
        }

        private void UpdateLowerPanelMinimum()
        {
            int leftRowHeight = panelLyricOptions.Margin.Top + groupPlayback.Bottom + panelLyricOptions.Margin.Bottom;
            int panel2Min = tableLyricEditor.Padding.Top + leftRowHeight + panelLyricButtons.Height + tableLyricEditor.Padding.Bottom;

            int nonSplitClientHeight = ClientSize.Height - splitMain.Height;
            int neededClientHeight = nonSplitClientHeight + splitMain.Panel1MinSize + splitMain.SplitterWidth + panel2Min;
            int frameHeight = Height - ClientSize.Height;
            int neededHeight = neededClientHeight + frameHeight;
            if (MinimumSize.Height < neededHeight)
            {
                MinimumSize = new Size(MinimumSize.Width, neededHeight);
            }

            int available = splitMain.Height - splitMain.Panel1MinSize - splitMain.SplitterWidth;
            if (available > 0)
            {
                splitMain.Panel2MinSize = Math.Min(panel2Min, available);
            }
        }

        private void ApplySplitterRatio()
        {
            int height = splitMain.Height;
            if (height <= 0) return;
            int max = height - splitMain.Panel2MinSize - splitMain.SplitterWidth;
            if (max < splitMain.Panel1MinSize) return;
            int distance = (int)Math.Round(height * DefaultSplitterRatio);
            distance = Math.Max(splitMain.Panel1MinSize, Math.Min(max, distance));
            splitMain.SplitterDistance = distance;
        }

        private static readonly string[] SettingsKeyOrder =
        {
            "AutoSnap", "VersionBackup", "SignatureBy",
            "SignatureReEnabled", "SignatureVeEnabled",
            "AlignMode", "Preview", "SpectrogramFollowStems",
            "EmptyEndThreshold", "NearestRangeMs",
            "SnapToleranceMs", "SpectrogramContrast",
            "SpectrogramContrastPosition",
            "SpectrogramContrastStop", "SpectrogramContrastStop2",
            "SpectrogramScale", "SpectrogramFftSize", "Language"
        };

        private void SaveSettings()
        {
            _settings.Set("AutoSnap", chkAutoSnap.Checked);
            _settings.Set("VersionBackup", _versionBackup);
            _settings.Set("SignatureBy", _signatureBy);
            _settings.Set("SignatureReEnabled", _signatureReEnabled);
            _settings.Set("SignatureVeEnabled", _signatureVeEnabled);
            _settings.Set("AlignMode", AlignMode);
            _settings.Set("Preview", _previewEnabled);
            _settings.Set("SpectrogramFollowStems", _spectrogramFollowStems);
            _settings.Set("EmptyEndThreshold", (double)numEmptyEndThreshold.Value, "0.00");
            _settings.Set("NearestRangeMs", (int)numNearestRange.Value);
            _settings.Set("SnapToleranceMs", (int)numSnapTolerance.Value);
            _settings.Set("SpectrogramContrast", (int)Math.Round(TimelineMath.ContrastGammaAtPosition(trkSpectrogramContrast.Value) * 100.0));
            _settings.Set("SpectrogramContrastPosition", TimelineMath.LegacyContrastSliderPosition(trkSpectrogramContrast.Value));
            _settings.Set("SpectrogramContrastStop", TimelineMath.PreviousContrastSliderStop(trkSpectrogramContrast.Value));
            _settings.Set("SpectrogramContrastStop2", trkSpectrogramContrast.Value);
            _settings.Set("SpectrogramScale", _spectrogramLogScale ? "Logarithmic" : "Linear");
            _settings.Set("SpectrogramFftSize", _fftSize);
            _settings.RecentItems.Clear();
            _settings.RecentItems.AddRange(_recentItems);
            _settings.Save(SettingsKeyOrder);
        }

        private void ShowSignatureInfoDialog()
        {
            using (var form = new SignatureInfoForm(_signatureBy, _signatureReEnabled, AppName, _signatureVeEnabled, AppVersion))
            {
                if (form.ShowDialog(this) != DialogResult.OK) return;
                _signatureBy = form.Author;
                _signatureReEnabled = form.ReEnabled;
                _signatureVeEnabled = form.VeEnabled;
                ApplySignatureSettings();
                SaveSettings();
                SetStatus(Strings.T("StatusSignatureInformationSaved"));
            }
        }

        private void ApplySignatureSettings()
        {
            LrcDocument.SignatureBy = _signatureBy;
            LrcDocument.SignatureRe = _signatureReEnabled ? AppName : string.Empty;
            LrcDocument.SignatureVe = _signatureVeEnabled ? AppVersion : string.Empty;
        }

        private void OpenInExternalEditor()
        {
            if (_lrc == null || _lrc.FilePath == null || _dirty || _sync.IsDirty)
            {
                if (!SaveLrc()) return;
            }
            try
            {
                System.Diagnostics.Process.Start("notepad.exe", "\"" + _lrc.FilePath + "\"");
                SetStatus(Strings.Format("StatusOpened0Notepad", Path.GetFileName(_lrc.FilePath)));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Strings.T("DialogError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AdjustOffset(int deltaMs)
        {
            decimal value = numOffsetMs.Value + deltaMs;
            numOffsetMs.Value = Math.Max(numOffsetMs.Minimum, Math.Min(numOffsetMs.Maximum, value));
        }

        private void SyncOffsetFromEditorText()
        {
            Match match = Regex.Match(txtLyricEditor.Text, @"\[offset:\s*([+-]?\d+)\s*\]", RegexOptions.IgnoreCase);
            int value = 0;
            if (match.Success) int.TryParse(match.Groups[1].Value, out value);
            value = Math.Max(-2000, Math.Min(2000, value));
            if ((int)numOffsetMs.Value == value) return;
            _updatingOffset = true;
            try { numOffsetMs.Value = value; }
            finally { _updatingOffset = false; }
        }

        private void ApplyOffsetToEditorText()
        {
            int value = (int)numOffsetMs.Value;
            string tag = "[offset:" + value + "]";
            string text = txtLyricEditor.Text;
            string updated;
            if (Regex.IsMatch(text, @"\[offset:[^\]]*\]", RegexOptions.IgnoreCase))
            {
                updated = new Regex(@"\[offset:[^\]]*\]", RegexOptions.IgnoreCase).Replace(text, tag, 1);
            }
            else
            {
                updated = tag + "\r\n" + text;
            }
            if (updated == text) return;
            int selectionStart = txtLyricEditor.SelectionStart;
            _sync.SetEditorText(updated);
            txtLyricEditor.SelectionStart = Math.Min(selectionStart, txtLyricEditor.TextLength);
            _sync.RefreshLyricEditorDirtyFlag();
            UpdateTitle();
        }

        private void UpdatePreview()
        {
            UpdatePreview(false);
        }

        // 第一次執行提示用獨立標籤疊在預覽上方，不寫入預覽內容，不影響預覽邏輯。
        private void ShowFirstRunHint()
        {
            _firstRunHint = new Label
            {
                Text = Strings.T("TextFirstRunPreviewHint"),
                ForeColor = System.Drawing.Color.Gray,
                BackColor = System.Drawing.Color.White,
                Font = txtPreview.Font,
                TextAlign = System.Drawing.ContentAlignment.TopCenter,
                Padding = new Padding(0, 60, 0, 0),
                Dock = DockStyle.Fill
            };
            txtPreview.Controls.Add(_firstRunHint);
            _firstRunHint.BringToFront();
        }

        private void UpdatePreview(bool force)
        {
            if (_firstRunHint != null && txtLyricEditor.TextLength > 0)
            {
                txtPreview.Controls.Remove(_firstRunHint);
                _firstRunHint.Dispose();
                _firstRunHint = null;
            }
            _preview.SetSource(txtLyricEditor.Lines, _playback.CurrentSeconds + (double)numOffsetMs.Value / 1000.0);
            _preview.Update(force);
        }

        private bool SaveLrcAs()
        {
            if (_lrc == null) _lrc = LrcDocument.CreateNew();
            if (_sync.IsDirty && !_sync.ApplyLyricEditorText())
            {
                return false;
            }
            try
            {
                using (var dialog = new SaveFileDialog())
                {
                    dialog.Filter = Strings.T("TextLRCLyricsLrcAllFiles");
                    dialog.Title = Strings.T("TextSaveAs");
                    dialog.DefaultExt = "lrc";
                    dialog.AddExtension = true;
                    string current = _lrc.FilePath ?? _wav?.FilePath;
                    if (current != null)
                    {
                        dialog.InitialDirectory = Path.GetDirectoryName(current);
                        dialog.FileName = Path.GetFileNameWithoutExtension(current) + ".lrc";
                    }
                    else
                    {
                        dialog.FileName = Strings.T("TextUntitledLrc");
                    }
                    if (dialog.ShowDialog(this) != DialogResult.OK)
                    {
                        SetStatus(Strings.T("StatusCanceled"));
                        return false;
                    }
                    string savedPath = _lrc.SaveToNewFile(dialog.FileName);
                    _sync.RefreshLyricEditorText(true);
                    SetDirty(false);
                    UpdateTitle();
                    SetStatus(Strings.Format("StatusSavedAs0", Path.GetFileName(savedPath)));
                    return true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Strings.T("DialogError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void ApplyPreviewVisibility()
        {
            txtPreview.Visible = _previewEnabled;
            tableLyricEditor.ColumnStyles[2].Width = _previewEnabled ? 50f : 0f;
            if (_previewEnabled) UpdatePreview(true);
        }

        private void SetLanguage(string selection)
        {
            _settings.Set("Language", selection);
            Strings.Initialize(selection);
            ApplyLanguage();
            UpdateTitle();
            if (_firstRunHint != null) _firstRunHint.Text = Strings.T("TextFirstRunPreviewHint");
            UpdateContrastLabel();
            _playback.UpdatePlaybackButtons();
            _menu.Create();
            _menu.RebuildRecent(_recentItems);
            UpdateMenuChecks();
            SaveSettings();
            SetStatus(Strings.T("StatusLanguageSettingApplied"));
        }

        private void UpdateMenuChecks()
        {
            _menu.UpdateChecks(_versionBackup, chkMagnet.Checked, _previewEnabled, _spectrogramFollowStems, _whatsThis.Active);
        }

        protected override void WndProc(ref Message message)
        {
            const int WM_COMMAND = 0x0111;
            if (message.Msg == WM_COMMAND)
            {
                int id = (int)(message.WParam.ToInt64() & 0xFFFF);
                switch (id)
                {
                    case NativeMenu.MenuOpenAudio: OpenWavDialog(); return;
                    case NativeMenu.MenuOpenLrc: OpenLrcDialog(); return;
                    case NativeMenu.MenuNew: NewFile(); return;
                    case NativeMenu.MenuSave: SaveLrc(); return;
                    case NativeMenu.MenuSaveAs: SaveLrcAs(); return;
                    case NativeMenu.MenuExit: Close(); return;
                    case NativeMenu.MenuUndo: Undo(); return;
                    case NativeMenu.MenuRedo: Redo(); return;
                    case NativeMenu.MenuSyncLine: _sync.SyncSelectedLyricLine(); return;
                    case NativeMenu.MenuSignatureInfo: ShowSignatureInfoDialog(); return;
                    case NativeMenu.MenuVersionBackup:
                        _versionBackup = !_versionBackup;
                        UpdateMenuChecks();
                        SaveSettings();
                        SetStatus(_versionBackup ? Strings.T("StatusVersionBackupSave") : Strings.T("StatusVersionBackupSaveOff"));
                        return;
                    case NativeMenu.MenuPlay: _playback.PlayPlayback(); return;
                    case NativeMenu.MenuPause: _playback.PausePlayback(); return;
                    case NativeMenu.MenuStop:
                        _playback.StopPlayback();
                        _playback.SeekTo(0.0);
                        return;
                    case NativeMenu.MenuPrevLine: _playback.SeekToNeighborClip(false); return;
                    case NativeMenu.MenuNextLine: _playback.SeekToNeighborClip(true); return;
                    case NativeMenu.MenuBack5: _playback.SeekRelative(-5.0); return;
                    case NativeMenu.MenuForward5: _playback.SeekRelative(5.0); return;
                    case NativeMenu.MenuAutoAlign: _sync.AlignAllToMdxLine(); return;
                    case NativeMenu.MenuMagnet: chkMagnet.Checked = !chkMagnet.Checked; return;
                    case NativeMenu.MenuFit: _timeline.FitToWidth(); return;
                    case NativeMenu.MenuRefresh: ReloadLrc(); return;
                    case NativeMenu.MenuPreview:
                        _previewEnabled = !_previewEnabled;
                        ApplyPreviewVisibility();
                        UpdateMenuChecks();
                        SaveSettings();
                        return;
                    case NativeMenu.MenuExportVocal: _stemController.ExportStem(true); return;
                    case NativeMenu.MenuExportAccompaniment: _stemController.ExportStem(false); return;
                    case NativeMenu.MenuSpectrogramFollowStems:
                        _spectrogramFollowStems = !_spectrogramFollowStems;
                        UpdateMenuChecks();
                        SaveSettings();
                        if (_spectrogramFollowStems && _stems != null && chkVocal.Checked != chkAccompaniment.Checked)
                        {
                            _stemController.EnsureStemSpectrogram();
                        }
                        _stemController.SetMidLane();
                        SetStatus(_spectrogramFollowStems ? Strings.T("StatusSpectrogramNowFollowsStems") : Strings.T("StatusSpectrogramNowAlwaysShowsOriginalAudio"));
                        return;
                    case NativeMenu.MenuLanguageAuto: SetLanguage("auto"); return;
                    case NativeMenu.MenuLanguageChinese: SetLanguage("zh"); return;
                    case NativeMenu.MenuLanguageEnglish: SetLanguage("en"); return;
                    case NativeMenu.MenuLanguageSimplifiedChinese: SetLanguage("zh-cn"); return;
                    case NativeMenu.MenuLanguageJapanese: SetLanguage("ja"); return;
                    case NativeMenu.MenuWhatsThis: _whatsThis.Toggle(); return;
                    case NativeMenu.MenuAbout: ShowAbout(); return;
                    default:
                        if (id >= NativeMenu.MenuRecentBase && id < NativeMenu.MenuRecentBase + NativeMenu.MaxRecentItems)
                        {
                            OpenRecentItem(id - NativeMenu.MenuRecentBase);
                            return;
                        }
                        break;
                }
            }
            base.WndProc(ref message);
        }

        /// <summary>
        /// 最近使用的項目: 音訊與 LRC 共用一份清單，最新在最前最多 10 項，重複開啟移到最前，記錄寫在 ini 的 Recent1..Recent10。
        /// </summary>
        private void AddRecentItem(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            string full = Path.GetFullPath(path);
            _recentItems.RemoveAll(item => string.Equals(item, full, StringComparison.OrdinalIgnoreCase));
            _recentItems.Insert(0, full);
            while (_recentItems.Count > NativeMenu.MaxRecentItems)
            {
                _recentItems.RemoveAt(_recentItems.Count - 1);
            }
            _menu.RebuildRecent(_recentItems);
            SaveSettings();
        }

        private void OpenRecentItem(int index)
        {
            if (index < 0 || index >= _recentItems.Count) return;
            string path = _recentItems[index];
            if (!File.Exists(path))
            {
                MessageBox.Show(this, Strings.T("DialogFileDoesExistWasRemovedFrom") + path, Strings.T("DialogRecentItems"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _recentItems.RemoveAt(index);
                _menu.RebuildRecent(_recentItems);
                SaveSettings();
                return;
            }
            if (FileSignature.Detect(path) == FileKind.LrcText || string.Equals(Path.GetExtension(path), ".txt", StringComparison.OrdinalIgnoreCase))
            {
                LoadLrc(path);
            }
            else
            {
                LoadWav(path);
            }
        }

        private void ShowAbout()
        {
            MessageBox.Show(this, Strings.Format("Dialog01MDXNALyricTimestamp", AppName, AppVersion), Strings.T("DialogAbout"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if ((_dirty || _sync.IsDirty) && !ConfirmDiscardChanges())
            {
                e.Cancel = true;
                return;
            }
            SaveSettings();
            _analysis.CancelMdx();
            _timer.Stop();
            _player.Dispose();
        }

        // 圖示於執行階段引用系統圖示。抽取失敗就隱藏圖示，不影響程式運作。
        private void ApplySystemIcon()
        {
            try
            {
                string path = Path.Combine(Environment.SystemDirectory, "shell32.dll");
                IntPtr[] large = new IntPtr[1];
                IntPtr[] small = new IntPtr[1];
                uint count = ExtractIconEx(path, -242, large, small, 1);
                IntPtr handle = large[0] != IntPtr.Zero ? large[0] : small[0];
                if (count == 0 || handle == IntPtr.Zero)
                {
                    ShowIcon = false;
                    return;
                }
                using (Icon extracted = Icon.FromHandle(handle)) _systemIcon = (Icon)extracted.Clone();
                if (large[0] != IntPtr.Zero) DestroyIcon(large[0]);
                if (small[0] != IntPtr.Zero) DestroyIcon(small[0]);
                Icon = _systemIcon;
                ShowIcon = true;
            }
            catch
            {
                ShowIcon = false;
            }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint ExtractIconEx(string fileName, int iconIndex, IntPtr[] largeIcons, IntPtr[] smallIcons, uint iconCount);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

    }
}
