using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using LrcSyncEditor.Audio;
using LrcSyncEditor.Core;

namespace LrcSyncEditor.UI
{
    public sealed class AnalysisSession
    {
        /// <summary>主表單提供的環境與回呼。</summary>
        public sealed class Host
        {
            public Form Owner;
            public TimelineControl Timeline;
            public StemController Stem;
            public LyricSyncController Sync;
            public ToolStripProgressBar ProgressBar;
            public string Version;
            public Func<AudioBuffer> GetAudio;
            public Func<Spectrogram> GetMidSpec;
            public Action<Spectrogram> SetMidSpec;
            public Action<MdxEngine.Result> SetStems;
            public Action<float[]> SetVocalCurve;
            public Func<double> GetCurveReadySeconds;
            public Action<double> SetCurveReadySeconds;
            public Func<int> GetFftSize;
            public Func<string> GetAudioPath;
            public Func<string> GetAudioHash;
            public Func<bool> GetVocalEnabled;
            public Func<bool> GetAccompanimentEnabled;
            public Func<bool> GetFollowStems;
            public Action<string> SetStatus;
            public Func<string> GetStatus;

            public AudioBuffer Audio { get { return GetAudio(); } }
            public Spectrogram MidSpec
            {
                get { return GetMidSpec(); }
            }
            public double CurveReadySeconds
            {
                get { return GetCurveReadySeconds(); }
            }
            public int FftSize { get { return GetFftSize(); } }
            public string AudioPath
            {
                get { return GetAudioPath(); }
            }
            public string AudioHash
            {
                get { return GetAudioHash(); }
            }
            public bool VocalEnabled
            {
                get { return GetVocalEnabled(); }
            }
            public bool AccompanimentEnabled
            {
                get { return GetAccompanimentEnabled(); }
            }
            public bool FollowStems
            {
                get { return GetFollowStems(); }
            }
        }

        private readonly Host _host;
        private int _specGeneration;
        private CancellationTokenSource _specCancellation;
        private int _mdxGeneration;
        private CancellationTokenSource _mdxCancellation;
        private int _progressPercent = -1;

        /// <summary>MDX 是否計算中。</summary>
        public bool MdxRunning { get; private set; }

        public AnalysisSession(Host host)
        {
            _host = host;
        }

        /// <summary>表單關閉時取消 MDX 推理。</summary>
        public void CancelMdx()
        {
            _mdxCancellation?.Cancel();
        }

        /// <summary>取消全部背景計算。</summary>
        public void CancelAll()
        {
            CancelMdx();
            _specCancellation?.Cancel();
            _mdxGeneration++;
            _specGeneration++;
        }

        public void StartSpectrogram(IMonoSampleSource mid, int sampleRate)
        {
            _specCancellation?.Cancel();
            _specCancellation = new CancellationTokenSource();
            CancellationToken token = _specCancellation.Token;
            int generation = ++_specGeneration;
            int fftSize = _host.FftSize;
            int previousFramesDone = 0;
            Task.Run(() =>
            {
                Spectrogram spec = Spectrogram.ComputeProgressive(mid, sampleRate, fftSize, (partial, framesDone) =>
                {
                    if (_host.Owner.IsDisposed || _host.Owner.Disposing) return;
                    _host.Owner.BeginInvoke((MethodInvoker)(() =>
                    {
                        if (generation != _specGeneration) return;
                        if (_host.MidSpec != partial)
                        {
                            _host.SetMidSpec(partial);
                            _host.Stem.SetMidLane();
                        }
                        else
                        {
                            // 同一聲譜圖物件逐段填入，只推入新就緒區間不整條重畫。
                            _host.Timeline.NotifySpectrogramProgress(previousFramesDone * (double)Spectrogram.HopSize / sampleRate, framesDone * (double)Spectrogram.HopSize / sampleRate);
                        }
                        previousFramesDone = framesDone;
                        if (framesDone < partial.FrameCount)
                        {
                            _host.SetStatus(Strings.Format("StatusComputingSpectrogram0", framesDone * 100 / partial.FrameCount));
                        }
                        else if (_host.GetStatus != null && _host.GetStatus().StartsWith(Strings.T("StatusComputingSpectrogram")))
                        {
                            _host.SetStatus(Strings.T("StatusReady"));
                        }
                    }));
                }, token);
                if (spec == null || generation != _specGeneration) return;
            });
        }

        public void StartMdx(AudioBuffer audio)
        {
            int generation = ++_mdxGeneration;
            _mdxCancellation?.Cancel();
            _mdxCancellation = new CancellationTokenSource();
            CancellationToken token = _mdxCancellation.Token;
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            MdxRunning = true;
            var mdxStopwatch = System.Diagnostics.Stopwatch.StartNew();
            _progressPercent = -1;
            _host.ProgressBar.Value = 0;
            _host.ProgressBar.Visible = true;
            _host.SetCurveReadySeconds(0.0);
            _host.SetStatus(Strings.T("StatusComputingMDXVocalSeparation0"));
            var thread =
                new Thread(() =>
                {
                    try
                    {
                        MdxEngine.Result result = MdxEngine.Run(audio, baseDir, token, (fraction, partial) =>
                        {
                            int percent = (int)Math.Round(fraction * 100.0);
                            if (_host.Owner.IsDisposed || _host.Owner.Disposing) return;
                            _host.Owner.BeginInvoke((MethodInvoker)delegate
                            {
                                if (generation != _mdxGeneration) return;
                                _host.SetStems(partial);
                                _host.Stem.InvalidateBuffers();
                                _host.SetVocalCurve(partial.Curve);
                                double previousReadySeconds = _host.CurveReadySeconds;
                                _host.SetCurveReadySeconds(_host.Audio != null ? fraction * _host.Audio.DurationSeconds : 0.0);
                                _host.Timeline.VocalCurve = partial.Curve;
                                _host.Timeline.InvalidateTimeRange(previousReadySeconds, _host.CurveReadySeconds);
                                _host.Sync.ProcessPendingSnaps();
                                _host.Stem.UpdateStemPlaybackProgress(partial);
                                if (percent == _progressPercent) return;
                                _progressPercent = percent;
                                _host.ProgressBar.Value = Math.Max(0, Math.Min(100, percent));
                                _host.SetStatus(Strings.Format("StatusComputingMDXVocalSeparation02", percent));
                            });
                        });
                        if (_host.Owner.IsDisposed || _host.Owner.Disposing) return;

                        _host.Owner.BeginInvoke((MethodInvoker)delegate
                        {
                            if (generation != _mdxGeneration) return;
                            MdxRunning = false;
                            _host.ProgressBar.Visible = false;
                            float[] probabilities = result.Curve;
                            _host.SetStems(result);
                            _host.Stem.InvalidateBuffers();
                            _host.SetVocalCurve(probabilities);
                            _host.SetCurveReadySeconds(_host.Audio != null ? _host.Audio.DurationSeconds : double.MaxValue);
                            VocalFile.SaveAsync(_host.AudioPath, _host.AudioHash, result, _host.Version, delegate (string message)
                            {
                                 if (_host.Owner.IsDisposed || _host.Owner.Disposing) return;
                                 _host.Owner.BeginInvoke((MethodInvoker)delegate
                                 {
                                      _host.SetStatus(message);
                                 });
                            });
                            _host.Timeline.VocalCurve = probabilities;
                            _host.Timeline.Invalidate();
                            _host.Sync.ProcessPendingSnaps();
                            _host.SetStatus(Strings.Format("StatusMDXVocalSeparationComplete0Frames", probabilities.Length, mdxStopwatch.Elapsed.TotalSeconds));
                            if (_host.VocalEnabled != _host.AccompanimentEnabled)
                            {
                                if (_host.Stem.PlaybackActive)
                                {
                                    _host.Stem.WriteStemRegion(_host.Stem.ReadySamplesWritten, result.ReadySamples);
                                }
                                else
                                {
                                    _host.Stem.ApplyStemMode();
                                }
                                if (_host.FollowStems)
                                {
                                    _host.Stem.EnsureStemSpectrogram();
                                }
                            }
                        });
                    }
                    catch (OperationCanceledException)
                    {
                        // 換歌取消舊推理，靜默結束。
                    }
                    catch (Exception ex)
                    {
                        if (_host.Owner.IsDisposed || _host.Owner.Disposing) return;
                        _host.Owner.BeginInvoke((MethodInvoker)delegate
                        {
                            if (generation != _mdxGeneration) return;
                            MdxRunning = false;
                            _host.ProgressBar.Visible = false;
                            _host.SetStatus(Strings.T("StatusMDXVocalSeparationFailed"));
                            MessageBox.Show(_host.Owner, Strings.T("DialogMDXVocalSeparationInferenceFailed") + Environment.NewLine + Environment.NewLine + MdxEngine.DescribeException(ex), Strings.T("DialogError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                        });
                    }
                })
                {
                    IsBackground = true
                };
            thread.Start();
        }
    }
}
