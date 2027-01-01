using LrcSyncEditor.Audio;
using LrcSyncEditor.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LrcSyncEditor.UI
{
    public sealed class StemController
    {
        /// <summary>
        /// 主表單提供的環境與回呼。
        /// </summary>
        public sealed class Host
        {
            public Form Owner;
            public TimelineControl Timeline;
            public WaveOutPlayer Player;
            public Func<AudioBuffer> GetAudio;
            public Func<MdxEngine.Result> GetStems;
            public Func<Spectrogram> GetMidSpec;
            public Func<bool> GetVocalEnabled;
            public Func<bool> GetAccompanimentEnabled;
            public Func<bool> GetFollowStems;
            public Func<bool> GetMdxRunning;
            public Func<int> GetFftSize;
            public Func<double> GetPlaybackSeconds;
            public Action StartMdx;
            public Action<string> SetStatus;
            public Action UpdatePlaybackButtons;
            public Action UpdatePlaybackTimeLabel;

            public AudioBuffer Audio { get { return GetAudio(); } }
            public MdxEngine.Result Stems
            {
                get { return GetStems(); }
            }
            public Spectrogram MidSpec
            {
                get { return GetMidSpec(); }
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
            public bool MdxRunning
            {
                get { return GetMdxRunning(); }
            }
            public int FftSize { get { return GetFftSize(); } }
            public double PlaybackSeconds
            {
                get { return GetPlaybackSeconds(); }
            }
        }

        private readonly Host _host;

        private readonly Spectrogram[] _stemSpecs = new Spectrogram[3];
        private readonly double[] _stemSpecReadySeconds = new double[3];
        private int _stemSpecGeneration;
        private CancellationTokenSource _stemSpecCancellation;

        /// <summary>播放器目前來源是否為分軌。</summary>
        public bool PlaybackActive { get; private set; }

        public int ReadySamplesWritten { get; private set; }

        public StemController(Host host)
        {
            _host = host;
        }

        /// <summary>
        /// 新歌載入時重置分軌播放狀態。
        /// </summary>
        public void ResetPlayback()
        {
            PlaybackActive = false;
            ReadySamplesWritten = 0;
        }

        /// <summary>
        /// 分軌結果更新通知。播放緩衝以 PCM16 逐區塊產生。
        /// </summary>
        public void InvalidateBuffers()
        {
        }


        public void ClearStemSpecs()
        {
            _stemSpecs[1] = null;
            _stemSpecs[2] = null;
            _stemSpecReadySeconds[1] = 0.0;
            _stemSpecReadySeconds[2] = 0.0;
            _stemSpecGeneration++;
            _stemSpecCancellation?.Cancel();
        }

        public void SetMidLane()
        {
            var lanes = new List<SpectrogramLane>();
            bool vocal = _host.VocalEnabled;
            bool accompaniment = _host.AccompanimentEnabled;
            if (!vocal && !accompaniment)
            {
                _host.Timeline.SetLanes(lanes);
                return;
            }
            int stemFor = vocal && !accompaniment ? 1 : accompaniment && !vocal ? 2 : 0;
            if (_host.FollowStems && stemFor != 0 && _stemSpecs[stemFor] != null)
            {
                lanes.Add(new SpectrogramLane
                {
                    Label = stemFor == 1 ? "VOCAL" : "INSTRUMENTAL",
                    Spec = _stemSpecs[stemFor]
                });
            }
            else if (_host.MidSpec != null)
            {
                lanes.Add(new SpectrogramLane
                {
                    Label = "MID",
                    Spec = _host.MidSpec
                });
            }
            _host.Timeline.SetLanes(lanes);
        }

        ////////////////////////////// 人聲/伴奏分軌 //////////////////////////////

        public void ApplyStemMode()
        {
            if (_host.Audio == null)
            {
                _host.SetStatus(Strings.T("StatusAudioLoadedStemsHaveEffect"));
                return;
            }
            bool vocal = _host.VocalEnabled;
            bool accompaniment = _host.AccompanimentEnabled;
            _host.Timeline.OverlayText = !vocal && !accompaniment ? Strings.T("TextEnableStemShowSpectrogram") : null;
            if (vocal && accompaniment)
            {
                SwitchPlaybackSource(_host.Audio.InterleavedPcm16, _host.Audio.SampleRate, _host.Audio.Channels);
                SetMidLane();
                _host.SetStatus(Strings.T("StatusPlayingOriginalAudio"));
                return;
            }
            if (!vocal && !accompaniment)
            {
                SwitchPlaybackSource(null);
                SetMidLane();
                _host.SetStatus(Strings.T("StatusAllStemsDisabled"));
                return;
            }
            if (_host.Stems == null)
            {
                SetMidLane();
                if (_host.MdxRunning)
                {
                    _host.SetStatus(Strings.T("StatusMDXComputingPlaybackSwitchStemsWhen"));
                }
                else
                {
                    _host.SetStatus(Strings.T("StatusStemsComputedYetRunningMDXVocal"));
                    _host.StartMdx();
                }
                return;
            }
            SwitchPlaybackSource(_host.Stems.GetStemPcm16(vocal, 0, _host.Stems.Frames), _host.Stems.SampleRate, 2, true);
            ReadySamplesWritten = _host.Stems.ReadySamples;
            if (_host.FollowStems) EnsureStemSpectrogram();
            SetMidLane();
            _host.SetStatus(vocal ? Strings.T("StatusPlayingVocalsOnly") : Strings.T("StatusPlayingAccompanimentOnly"));
        }


        public void UpdateStemPlaybackProgress(MdxEngine.Result partial)
        {
            if (_host.VocalEnabled == _host.AccompanimentEnabled) return;
            if (!PlaybackActive)
            {
                ApplyStemMode();
            }
            else if (partial.ReadySamples > ReadySamplesWritten)
            {
                WriteStemRegion(ReadySamplesWritten, partial.ReadySamples);
            }
            if (_host.FollowStems)
            {
                double readySeconds = partial.SampleRate > 0 ? (double)partial.ReadySamples / partial.SampleRate : 0.0;
                int stemFor = _host.VocalEnabled ? 1 : 2;
                if (readySeconds - _stemSpecReadySeconds[stemFor] >= 8.0)
                {
                    double fromSeconds = _stemSpecReadySeconds[stemFor];
                    _stemSpecReadySeconds[stemFor] = readySeconds;
                    if (_stemSpecs[stemFor] == null)
                    {
                        EnsureStemSpectrogram();
                    }
                    else
                    {
                        ExtendStemSpectrogram(stemFor, fromSeconds, readySeconds);
                    }
                }
            }
        }


        public void WriteStemRegion(int from, int to)
        {
            if (_host.Stems == null || to <= from) return;
            to = Math.Min(to, _host.Stems.Frames);
            if (to <= from) return;
            short[] pcm = _host.Stems.GetStemPcm16(_host.VocalEnabled, from, to);
            _host.Player.WritePcm16(pcm, from);
            ReadySamplesWritten = to;
        }


        /// <summary>
        /// 切換播放來源並保留位置與播放/暫停狀態。 PCM16 為 null 表示靜音。
        /// </summary>
        private void SwitchPlaybackSource(short[] pcm16, int sampleRate = 44100, int channels = 2, bool stemSource = false)
        {
            PlaybackActive = stemSource;
            double position = _host.PlaybackSeconds;
            bool playing = _host.Player.IsPlaying && !_host.Player.IsPaused;
            bool paused = _host.Player.IsPaused;
            if (pcm16 != null)
            {
                _host.Player.LoadPcm16(pcm16, sampleRate, channels);
            }
            else
            {
                long frames = (long)Math.Ceiling(_host.Audio.DurationSeconds * 44100.0);
                _host.Player.LoadPcm16(new short[frames * 2], 44100, 2);
            }
            _host.Timeline.PlayheadTime = position;
            if (playing || paused)
            {
                _host.Player.PlayFrom(position);
                if (paused) _host.Player.Pause();
            }
            _host.UpdatePlaybackButtons();
            _host.UpdatePlaybackTimeLabel();
        }


        private void ExtendStemSpectrogram(int stemFor, double fromSeconds, double toSeconds)
        {
            if (_host.Stems == null || _stemSpecs[stemFor] == null) return;
            Spectrogram spec = _stemSpecs[stemFor];
            int sampleRate = _host.Stems.SampleRate;
            int startFrame = Math.Max(0, (int)Math.Floor(fromSeconds * sampleRate / Spectrogram.HopSize));
            int endFrame = Math.Min(spec.FrameCount, (int)Math.Ceiling(toSeconds * sampleRate / Spectrogram.HopSize));
            if (endFrame <= startFrame) return;
            IMonoSampleSource source = _host.Stems.MidSource(stemFor == 1);
            Task.Run(() =>
            {
                Spectrogram.ComputeFrames(spec, source, startFrame, endFrame);
                if (_host.Owner.IsDisposed || _host.Owner.Disposing) return;
                _host.Owner.BeginInvoke((MethodInvoker)(() =>
                {
                    if (_stemSpecs[stemFor] != spec) return;
                    int currentFor = _host.VocalEnabled && !_host.AccompanimentEnabled ? 1 : _host.AccompanimentEnabled && !_host.VocalEnabled ? 2 : 0;
                    if (currentFor == stemFor)
                    {
                        _host.Timeline.NotifySpectrogramProgress(fromSeconds, toSeconds);
                    }
                }));
            });
        }

        public void EnsureStemSpectrogram()
        {
            if (_host.Stems == null) return;
            int stemFor = _host.VocalEnabled && !_host.AccompanimentEnabled ? 1 : 2;
            if (_stemSpecs[stemFor] != null)
            {
                double readySeconds = _host.Stems.SampleRate > 0 ? (double)_host.Stems.ReadySamples / _host.Stems.SampleRate : 0.0;
                if (readySeconds > _stemSpecReadySeconds[stemFor] + 0.5)
                {
                    double fromSeconds = _stemSpecReadySeconds[stemFor];
                    _stemSpecReadySeconds[stemFor] = readySeconds;
                    ExtendStemSpectrogram(stemFor, fromSeconds, readySeconds);
                }
                SetMidLane();
                return;
            }
            _stemSpecCancellation?.Cancel();
            _stemSpecCancellation = new CancellationTokenSource();
            CancellationToken token = _stemSpecCancellation.Token;
            int generation = ++_stemSpecGeneration;
            int fftSize = _host.FftSize;
            IMonoSampleSource source = _host.Stems.MidSource(stemFor == 1);
            int sampleRate = _host.Stems.SampleRate;
            _stemSpecReadySeconds[stemFor] = sampleRate > 0 ? (double)_host.Stems.ReadySamples / sampleRate : 0.0;
            int previousFramesDone = 0;
            Task.Run(() =>
            {
                Spectrogram spec = Spectrogram.ComputeProgressive(source, sampleRate, fftSize, (partial, framesDone) =>
                {
                    if (_host.Owner.IsDisposed || _host.Owner.Disposing) return;
                    _host.Owner.BeginInvoke((MethodInvoker)(() =>
                    {
                        if (generation != _stemSpecGeneration) return;
                        if (_stemSpecs[stemFor] != partial)
                        {
                            _stemSpecs[stemFor] = partial;
                            SetMidLane();
                        }
                        else
                        {
                            _host.Timeline.NotifySpectrogramProgress(previousFramesDone * (double)Spectrogram.HopSize / sampleRate, framesDone * (double)Spectrogram.HopSize / sampleRate);
                        }
                        previousFramesDone = framesDone;
                    }));
                }, token);
                if (spec == null || generation != _stemSpecGeneration)
                {
                    return;
                }
                if (_host.Owner.IsDisposed || _host.Owner.Disposing) return;
                _host.Owner.BeginInvoke((MethodInvoker)(() =>
                {
                    if (generation != _stemSpecGeneration) return;
                    if (_stemSpecs[stemFor] != spec)
                    {
                        _stemSpecs[stemFor] = spec;
                        SetMidLane();
                    }
                }));
            });
        }


        public void ExportStem(bool vocal)
        {
            if (_host.Audio == null)
            {
                _host.SetStatus(Strings.T("StatusAudioLoadedThereStemExport"));
                return;
            }
            if (_host.Stems == null || _host.Stems.ReadySamples < _host.Stems.Frames)
            {
                if (_host.MdxRunning)
                {
                    _host.SetStatus(Strings.T("StatusMDXComputingStemExportedWhenDone"));
                }
                else
                {
                    _host.SetStatus(Strings.T("StatusStemsComputedYetRunningMDXVocal"));
                    _host.StartMdx();
                }
                return;
            }
            string baseName = _host.Audio.FilePath != null ? Path.GetFileNameWithoutExtension(_host.Audio.FilePath) : Strings.T("TextUntitled");
            using (var dialog = new SaveFileDialog())
            {
                dialog.Filter = Strings.T("TextWAVEAudioWav");
                dialog.Title = vocal ? Strings.T("TextExportVocals") : Strings.T("TextExportAccompaniment");
                dialog.FileName = baseName + (vocal ? "_vocal.wav" : "_instrumental.wav");
                if (_host.Audio.FilePath != null)
                {
                    dialog.InitialDirectory = Path.GetDirectoryName(_host.Audio.FilePath);
                }
                if (dialog.ShowDialog(_host.Owner) != DialogResult.OK) return;
                try
                {
                    WriteWavPcm16(dialog.FileName, vocal);
                    _host.SetStatus(Strings.Format("StatusExported01", Strings.T(vocal ? "LabelVocals" : "LabelAccompaniment"), Path.GetFileName(dialog.FileName)));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(_host.Owner, ex.Message, Strings.T("DialogError"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        /// <summary>
        /// 串流寫出分軌 WAV，逐區塊產生 PCM16 寫入。
        /// </summary>
        private void WriteWavPcm16(string path, bool vocal)
        {
            int sampleRate = _host.Stems.SampleRate;
            int frames = _host.Stems.Frames;
            int dataBytes = frames * 4;
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(new[] { 'R', 'I', 'F', 'F' });
                writer.Write(36 + dataBytes);
                writer.Write(new[] { 'W', 'A', 'V', 'E' });
                writer.Write(new[] { 'f', 'm', 't', ' ' });
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)2);
                writer.Write(sampleRate);
                writer.Write(sampleRate * 4);
                writer.Write((short)4);
                writer.Write((short)16);
                writer.Write(new[] { 'd', 'a', 't', 'a' });
                writer.Write(dataBytes);
                const int blockFrames = 65536;
                for (int from = 0; from < frames; from += blockFrames)
                {
                    short[] pcm = _host.Stems.GetStemPcm16(vocal, from, Math.Min(frames, from + blockFrames));
                    var bytes = new byte[pcm.Length * 2];
                    Buffer.BlockCopy(pcm, 0, bytes, 0, bytes.Length);
                    writer.Write(bytes);
                }
            }
        }
    }
}
