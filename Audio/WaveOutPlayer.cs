using LrcSyncEditor.Core;
using System;
using System.Runtime.InteropServices;

namespace LrcSyncEditor.Audio
{
    /// <summary>
    /// 以 WinMM waveOut 播放 PCM16。播放位置讀音訊時鐘 waveOutGetPosition 的位元組計數，不靠 Timer 推算避免播放游標漂移。
    /// </summary>
    public sealed class WaveOutPlayer : IDisposable
    {
        private const int WaveMapper = -1;
        private const int WaveFormatPcm = 1;
        private const int TimeBytes = 4;
        private const int WavhdrDone = 0x00000001;

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveFormatEx
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHdr
        {
            public IntPtr lpData;
            public uint dwBufferLength;
            public uint dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags;
            public uint dwLoops;
            public IntPtr lpNext;
            public IntPtr reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MmTime
        {
            public uint wType;
            public uint u;
            public uint pad1;
            public uint pad2;
        }

        [DllImport("winmm.dll")]
        private static extern int waveOutOpen(out IntPtr handle, int deviceId, ref WaveFormatEx format, IntPtr callback, IntPtr instance, int flags);

        [DllImport("winmm.dll")]
        private static extern int waveOutPrepareHeader(IntPtr handle, ref WaveHdr header, int size);

        [DllImport("winmm.dll")]
        private static extern int waveOutUnprepareHeader(IntPtr handle, ref WaveHdr header, int size);

        [DllImport("winmm.dll")]
        private static extern int waveOutWrite(IntPtr handle, ref WaveHdr header, int size);

        [DllImport("winmm.dll")]
        private static extern int waveOutPause(IntPtr handle);

        [DllImport("winmm.dll")]
        private static extern int waveOutRestart(IntPtr handle);

        [DllImport("winmm.dll")]
        private static extern int waveOutReset(IntPtr handle);

        [DllImport("winmm.dll")]
        private static extern int waveOutClose(IntPtr handle);

        [DllImport("winmm.dll")]
        private static extern int waveOutGetPosition(IntPtr handle, ref MmTime time, int size);

        private IntPtr _handle = IntPtr.Zero;
        private IntPtr _buffer = IntPtr.Zero;
        private WaveHdr _header;
        private bool _headerPrepared;
        private int _sampleRate;
        private int _channels;
        private long _totalBytes;
        private long _startByteOffset;

        public bool IsPlaying { get; private set; }
        public bool IsPaused { get; private set; }

        public double DurationSeconds
        {
            get
            {
                if (_sampleRate == 0 || _channels == 0) return 0.0;
                return (double)_totalBytes / (_sampleRate * _channels * 2);
            }
        }

        public void Load(AudioBuffer wav)
        {
            LoadPcm16(wav.InterleavedPcm16, wav.SampleRate, wav.Channels);
        }

        /// <summary>
        /// 載入交錯 PCM16 作為播放來源 (原曲/人聲/伴奏/靜音切換共用)。切換前呼叫端先記下播放位置，載入後以 PlayFrom 回到原位置。
        /// </summary>
        public void LoadPcm16(short[] interleavedPcm16, int sampleRate, int channels)
        {
            Stop();
            CloseDevice();
            FreeBuffer();

            _sampleRate = sampleRate;
            _channels = channels;
            _totalBytes = (long)interleavedPcm16.Length * 2;
            _buffer = Marshal.AllocHGlobal((IntPtr)Math.Max(2, _totalBytes));
            Marshal.Copy(interleavedPcm16, 0, _buffer, interleavedPcm16.Length);

            var format = new WaveFormatEx
            {
                wFormatTag = WaveFormatPcm,
                nChannels = (ushort)_channels,
                nSamplesPerSec = (uint)_sampleRate,
                nAvgBytesPerSec = (uint)(_sampleRate * _channels * 2),
                nBlockAlign = (ushort)(_channels * 2),
                wBitsPerSample = 16,
                cbSize = 0
            };
            int result = waveOutOpen(out _handle, WaveMapper, ref format, IntPtr.Zero, IntPtr.Zero, 0);
            if (result != 0)
            {
                _handle = IntPtr.Zero;
                throw new InvalidOperationException(Strings.Format("ErrorCouldOpenAudioOutputDeviceN", result));
            }
        }

        /// <summary>
        /// 把交錯 PCM16 寫入已載入緩衝的指定幀位置，不中斷播放。MDX 漸進計算時把新算好的分軌區間即時補進播放緩衝，播放游標之後的內容隨算隨更新。
        /// </summary>
        public void WritePcm16(short[] interleavedPcm16, long startFrame)
        {
            if (_buffer == IntPtr.Zero || _channels <= 0) return;
            long byteOffset = startFrame * _channels * 2;
            if (byteOffset < 0 || byteOffset >= _totalBytes) return;
            long count = Math.Min(interleavedPcm16.Length, (_totalBytes - byteOffset) / 2);
            if (count <= 0) return;
            Marshal.Copy(interleavedPcm16, 0, IntPtr.Add(_buffer, (int)byteOffset), (int)count);
        }

        // maxSeconds > 0 時只播一小格，音高不變不改取樣率，只播游標位置的短片段。
        public void PlayFrom(double seconds, double maxSeconds = 0.0)
        {
            if (_handle == IntPtr.Zero) return;
            StopInternal();

            long frame = (long)Math.Round(seconds * _sampleRate);
            if (frame < 0) frame = 0;
            long maxFrame = _totalBytes / (_channels * 2);
            if (frame > maxFrame) frame = maxFrame;
            _startByteOffset = frame * _channels * 2;
            long remaining = _totalBytes - _startByteOffset;
            if (maxSeconds > 0.0)
            {
                remaining = Math.Min(remaining, (long)(maxSeconds * _sampleRate) * _channels * 2);
            }
            if (remaining <= 0)
            {
                IsPlaying = false;
                return;
            }

            _header = new WaveHdr
            {
                lpData = IntPtr.Add(_buffer, (int)_startByteOffset),
                dwBufferLength = (uint)remaining,
                dwFlags = 0,
                dwLoops = 1
            };
            int headerSize = Marshal.SizeOf(typeof(WaveHdr));
            int result = waveOutPrepareHeader(_handle, ref _header, headerSize);
            if (result != 0)
            {
                throw new InvalidOperationException(Strings.Format("ErrorWaveOutPrepareHeaderFailedNNErrorCode0", result));
            }
            _headerPrepared = true;
            result = waveOutWrite(_handle, ref _header, headerSize);
            if (result != 0)
            {
                throw new InvalidOperationException(Strings.T("ErrorWaveOutWriteFailedNNErrorCodeResult"));
            }
            IsPlaying = true;
            IsPaused = false;
        }

        public void Pause()
        {
            if (_handle == IntPtr.Zero || !IsPlaying || IsPaused) return;
            waveOutPause(_handle);
            IsPaused = true;
        }

        public void Resume()
        {
            if (_handle == IntPtr.Zero || !IsPaused) return;
            waveOutRestart(_handle);
            IsPaused = false;
        }

        public void Stop()
        {
            StopInternal();
            IsPlaying = false;
            IsPaused = false;
        }

        private void StopInternal()
        {
            if (_handle == IntPtr.Zero) return;
            waveOutReset(_handle);
            if (_headerPrepared)
            {
                int headerSize = Marshal.SizeOf(typeof(WaveHdr));
                waveOutUnprepareHeader(_handle, ref _header, headerSize);
                _headerPrepared = false;
            }
        }

        /// <summary>目前播放位置秒，讀取音訊時鐘。</summary>
        public double PositionSeconds
        {
            get
            {
                if (_handle == IntPtr.Zero || _sampleRate == 0) return 0.0;
                if (!IsPlaying) return _startByteOffset / (double)(_sampleRate * _channels * 2);
                var time = new MmTime { wType = TimeBytes };
                int result = waveOutGetPosition(_handle, ref time, Marshal.SizeOf(typeof(MmTime)));
                if (result != 0 || time.wType != TimeBytes)
                {
                    return _startByteOffset / (double)(_sampleRate * _channels * 2);
                }
                long bytes = _startByteOffset + time.u;
                if (bytes > _totalBytes) bytes = _totalBytes;
                return bytes / (double)(_sampleRate * _channels * 2);
            }
        }

        /// <summary>播放是否已經自然結束。</summary>
        public bool HasFinished
        {
            get
            {
                return IsPlaying && !IsPaused && (_header.dwFlags & WavhdrDone) != 0;
            }
        }

        private void CloseDevice()
        {
            if (_handle != IntPtr.Zero)
            {
                waveOutClose(_handle);
                _handle = IntPtr.Zero;
            }
        }

        private void FreeBuffer()
        {
            if (_buffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_buffer);
                _buffer = IntPtr.Zero;
            }
        }

        /// <summary>清空播放來源並釋放緩衝。</summary>
        public void Clear()
        {
            Stop();
            CloseDevice();
            FreeBuffer();
            _sampleRate = 0;
            _channels = 0;
            _totalBytes = 0;
            _startByteOffset = 0;
        }

        public void Dispose()
        {
            Stop();
            CloseDevice();
            FreeBuffer();
        }
    }
}
