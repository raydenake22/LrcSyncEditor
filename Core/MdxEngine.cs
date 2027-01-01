using LrcSyncEditor.Audio;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LrcSyncEditor.Core
{
    /// <summary>
    /// 完全由 muse.ai 寫的，LEON不變更。
    /// MDX-Net 人聲粗分離 (UVR_MDXNET_9482) 推理，取代 Silero VAD。
    /// 模型規格: 44.1kHz 立體聲、n_fft 4096、hop 1024、dim_f 2048、
    /// 每 chunk 256 幀，輸入/輸出皆 [1, 4, 2048, 256]，
    /// 四個平面依序為 L 實部、L 虛部、R 實部、R 虛部 (未正規化的 STFT)。
    /// 輸出人聲聲譜是通用中間數據: 逐幀能量換算成 0..1
    /// 人聲活動曲線供句前/句後升起點判定，同一份聲譜再以
    /// iSTFT 重建人聲波形，伴奏以原曲 (44.1kHz) 相減取得，
    /// 幀長 CurveAligner.FrameSeconds (1024/44100，約 23.2ms)。
    /// chunk 步進 192 幀、只保留中間 192 幀 (兩端各丟 32 幀)，
    /// 避免 chunk 邊緣效應污染曲線，首尾 chunk 例外保留到邊界。
    /// 原生 onnxruntime.dll 為 win-x64，程序必須 64 位元 (csproj PlatformTarget x64)。
    /// </summary>
    public static class MdxEngine
    {
        public const string ModelFileName = "UVR_MDXNET_9482.onnx";

        /// <summary>
        /// 一趟 MDX 推理的全部產出: 人聲活動曲線與人聲波形。
        /// 人聲以交錯 PCM16 立體聲儲存；伴奏不儲存，
        /// 需要時以 44.1kHz 原曲 PCM16 相減逐區塊產生。
        /// </summary>
        public sealed class Result
        {
            public float[] Curve;
            /// <summary>人聲交錯 PCM16 立體聲 (44.1kHz)。</summary>
            public short[] VocalPcm16;
            /// <summary>
            /// 44.1kHz 立體聲原曲交錯 PCM16 (伴奏相減用)，
            /// 來源本來就是 44.1kHz 立體聲時與原曲共用同一陣列。
            /// </summary>
            public short[] MixPcm16;
            public int SampleRate;
            /// <summary>有效幀數 (人聲與原曲取短)。</summary>
            public int Frames;
            /// <summary>
            /// 已計算完成、可即時播放的取樣數 (漸進回報用)，
            /// 之後的部分為 0。完成時等於 Frames。
            /// </summary>
            public int ReadySamples;

            /// <summary>
            /// 取得分軌 [from, to) 區間交錯 PCM16。
            /// 人聲直接複製；伴奏逐取樣以原曲相減產生。
            /// </summary>
            public short[] GetStemPcm16(bool vocal, int from, int to)
            {
                from = Math.Max(0, from);
                to = Math.Min(Frames, to);
                if (to <= from) return new short[0];
                var pcm = new short[(to - from) * 2];
                if (vocal)
                {
                    Array.Copy(VocalPcm16, from * 2, pcm, 0,
                        pcm.Length);
                }
                else
                {
                    for (int i = 0; i < pcm.Length; i++)
                    {
                        int value = MixPcm16[from * 2 + i] -
                            VocalPcm16[from * 2 + i];
                        if (value > 32767) value = 32767;
                        if (value < -32768) value = -32768;
                        pcm[i] = (short)value;
                    }
                }
                return pcm;
            }

            /// <summary>分軌中置聲道取樣來源 (聲譜圖逐區塊讀)。</summary>
            public IMonoSampleSource MidSource(bool vocal)
            {
                return new StemMidSource(this, vocal);
            }

            private sealed class StemMidSource : IMonoSampleSource
            {
                private readonly Result _result;
                private readonly bool _vocal;

                public StemMidSource(Result result, bool vocal)
                {
                    _result = result;
                    _vocal = vocal;
                }

                public int Length { get { return _result.Frames; } }

                public void Read(int start, float[] destination,
                    int destinationOffset, int count)
                {
                    const float scale = 1f / (2 * 32768f);
                    for (int i = 0; i < count; i++)
                    {
                        int frame = start + i;
                        if (frame < 0 || frame >= _result.Frames)
                        {
                            destination[destinationOffset + i] = 0f;
                            continue;
                        }
                        int left = _result.VocalPcm16[frame * 2];
                        int right = _result.VocalPcm16[frame * 2 + 1];
                        if (!_vocal)
                        {
                            left = _result.MixPcm16[frame * 2] - left;
                            right = _result.MixPcm16[frame * 2 + 1] -
                                right;
                        }
                        destination[destinationOffset + i] =
                            (left + right) * scale;
                    }
                }
            }
        }

        private const int SampleRate44100 = 44100;
        private const int FftSize = 4096;
        private const int HopSize = 1024;
        private const int DimF = 2048;
        private const int DimT = 256;
        private const int ChunkStride = 192;
        private const int ChunkTrim = (DimT - ChunkStride) / 2;
        // 人聲能量統計頻段 80Hz..8kHz 對應的 bin 範圍
        private const int EnergyBinLow = 7;
        private const int EnergyBinHigh = 743;
        private const int AccumRingSize = 1 << 19;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string fileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern bool SetDllDirectory(string path);

        private static bool _nativePreloaded;
        private static readonly object PreloadLock = new object();

        /// <summary>
        /// 以完整路徑預載 exe 同目錄的原生 onnxruntime.dll。
        /// 失敗時擲出含 Win32 錯誤碼的例外，讓呼叫端顯示完整原因，
        /// 而不是只看到 TypeInitializationException 外層。
        /// </summary>
        public static void PreloadNative(string baseDir)
        {
            lock (PreloadLock)
            {
                PreloadNativeLocked(baseDir);
            }
        }

        private static void PreloadNativeLocked(string baseDir)
        {
            if (_nativePreloaded) return;
            string nativePath = Path.Combine(baseDir, "onnxruntime.dll");
            if (!File.Exists(nativePath))
            {
                throw new FileNotFoundException(
                    Strings.T("TextNativeOnnxruntimeDllFoundShouldSame") + nativePath,
                    nativePath);
            }
            SetDllDirectory(baseDir);
            IntPtr handle = LoadLibrary(nativePath);
            if (handle == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();
                string hint = error == 193
                    ? Strings.T("Text193ValidWin32ApplicationUsually32")
                    : error == 126
                        ? Strings.T("Text126SpecifiedModuleCouldFoundUsually")
                        : string.Empty;
                throw new InvalidOperationException(string.Format(
                    Strings.T("TextLoadLibraryFailedPreloadOnnxruntimeDllWin32"),
                    error, hint, nativePath));
            }
            _nativePreloaded = true;
        }

        /// <summary>把例外鏈完整攤開（外層加全部 InnerException）。</summary>
        public static string DescribeException(Exception ex)
        {
            var builder = new StringBuilder();
            int depth = 0;
            for (Exception current = ex; current != null; current = current.InnerException)
            {
                if (depth > 0) builder.AppendLine("--- InnerException ---");
                builder.AppendLine(current.GetType().FullName + ": " + current.Message);
                depth++;
            }
            return builder.ToString().TrimEnd();
        }

        /// <summary>
        /// 對音訊跑 MDX 人聲分離，回傳曲線與人聲 PCM16。
        /// 儲存全程 PCM16，float 只活在推理區塊與環形累加器。
        /// 在背景執行緒呼叫；失敗擲出例外由呼叫端顯示完整鏈。
        /// </summary>
        public static Result Run(AudioBuffer audio,
            string baseDir, CancellationToken cancellationToken,
            Action<double, Result> progress)
        {
            if (audio == null || audio.Frames == 0)
            {
                return new Result
                {
                    Curve = new float[0],
                    VocalPcm16 = new short[0],
                    MixPcm16 = new short[0],
                    SampleRate = SampleRate44100,
                    Frames = 0
                };
            }

            PreloadNative(baseDir);
            string modelPath = Path.Combine(baseDir, ModelFileName);
            if (!File.Exists(modelPath))
            {
                throw new FileNotFoundException(
                    Strings.T("TextCouldFind") + ModelFileName + Strings.T("TextShouldSameFolderAsExe") + modelPath,
                    modelPath);
            }

            short[] mix44 = ToStereo44100Pcm16(audio);
            int rawLength = mix44.Length / 2;
            int rawFrameCount = rawLength / HopSize + 1;
            // 首尾各補 ChunkTrim 幀靜音，讓首尾 chunk 的邊緣效應
            // 落在補白區，曲線首尾與中段同等可靠；完成後裁掉補白。
            // 補白以索引偏移表示，不實際配置補白陣列。
            int padSamples = ChunkTrim * HopSize;
            int frameCount = rawFrameCount + ChunkTrim * 2;

            var vocalEnergy = new double[frameCount];
            var mixEnergy = new double[frameCount];
            // 人聲波形 overlap-add 環形累加器: 寫入頭與已讀
            // 位置的距離有上界 (約 46 萬取樣)，環大小 2^19
            // 足夠且不覆寫未讀區間；讀過的槽位立即歸零待重用。
            var vocalAccumLeft = new float[AccumRingSize];
            var vocalAccumRight = new float[AccumRingSize];
            var zeroState = new int[1];
            // 漸進產出: 每個 chunk 算完就把新完成區間正規化
            // 寫入人聲 PCM16 並回報，呼叫端可即時播放/顯示
            // 已算部分，不必等整首完成。未算部分為 0。
            var partial = new Result
            {
                Curve = new float[rawFrameCount],
                VocalPcm16 = new short[rawLength * 2],
                MixPcm16 = mix44,
                SampleRate = SampleRate44100,
                Frames = rawLength,
                ReadySamples = 0
            };

            float[] window = new float[FftSize];
            for (int i = 0; i < FftSize; i++)
            {
                // 週期型 Hann 窗，與 PyTorch hann_window 預設一致
                window[i] = 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * i / FftSize);
            }
            int[] bitReversed = BuildBitReversal(FftSize);
            BuildTwiddles(FftSize, out float[] twiddleCos, out float[] twiddleSin);

            using (var session = new OrtSession(modelPath, Environment.ProcessorCount))
            {
                var inputBuffer = new float[4 * DimF * DimT];
                var outputBuffer = new float[4 * DimF * DimT];
                for (int chunkStart = 0; chunkStart < frameCount; chunkStart += ChunkStride)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    FillChunk(mix44, rawLength, padSamples, chunkStart, window,
                        bitReversed, twiddleCos, twiddleSin, inputBuffer);
                    AccumulateEnergy(inputBuffer, chunkStart, frameCount, mixEnergy);

                    session.Run(inputBuffer, DimF, DimT, outputBuffer);
                    AccumulateEnergy(outputBuffer, chunkStart, frameCount, vocalEnergy);
                    AccumulateWaveform(outputBuffer, chunkStart, frameCount,
                        window, bitReversed, twiddleCos, twiddleSin,
                        vocalAccumLeft, vocalAccumRight);
                    // 本 chunk 保留幀已完整覆蓋到
                    // (chunkStart+ChunkStride) 幀中心之前的取樣，
                    // 正規化填入漸進分軌並回報曲線與分軌。
                    int ready = Math.Min(rawLength,
                        (chunkStart + ChunkStride) * HopSize - padSamples);
                    if (ready > partial.ReadySamples)
                    {
                        FillStemRegion(partial, partial.ReadySamples,
                            ready, padSamples, frameCount, window,
                            vocalAccumLeft, vocalAccumRight, zeroState);
                        partial.ReadySamples = ready;
                    }
                    if (progress != null)
                    {
                        int doneFrames = Math.Min(frameCount,
                            chunkStart + ChunkStride + ChunkTrim);
                        partial.Curve = BuildPartialCurve(
                            vocalEnergy, mixEnergy, doneFrames,
                            rawFrameCount);
                        progress(Math.Min(1.0,
                            (double)(chunkStart + ChunkStride)
                                / frameCount), partial);
                    }
                }
            }

            float[] curve = BuildCurve(vocalEnergy, mixEnergy);
            var trimmed = new float[rawFrameCount];
            Array.Copy(curve, ChunkTrim, trimmed, 0,
                Math.Min(rawFrameCount, curve.Length - ChunkTrim));

            // 補齊最後一段並回傳完整結果 (與漸進回報同一組陣列)。
            FillStemRegion(partial, partial.ReadySamples, rawLength,
                padSamples, frameCount, window,
                vocalAccumLeft, vocalAccumRight, zeroState);
            partial.Curve = trimmed;
            partial.ReadySamples = rawLength;
            return partial;
        }

        /// <summary>
        /// 把環形累加器 [from, to) 取樣區間除以窗平方和
        /// (WOLA 正規化) 寫入人聲 PCM16。窗平方和不儲存，
        /// 依覆蓋該取樣的幀 (至多 4 幀) 解析計算。
        /// 讀過的累加器槽位歸零，供環形重用。
        /// </summary>
        private static void FillStemRegion(Result result, int from,
            int to, int padSamples, int frameCount, float[] window,
            float[] accumLeft, float[] accumRight, int[] zeroState)
        {
            for (int i = from; i < to; i++)
            {
                int index = padSamples + i + FftSize / 2;
                float sum = WindowSquareSum(index, frameCount, window);
                float scale = sum > 1e-8f ? 1f / sum : 0f;
                int slot = index & (AccumRingSize - 1);
                result.VocalPcm16[i * 2] = AudioBuffer.FloatToPcm16(
                    accumLeft[slot] * scale);
                result.VocalPcm16[i * 2 + 1] =
                    AudioBuffer.FloatToPcm16(
                        accumRight[slot] * scale);
            }
            int zeroTo = padSamples + to + FftSize / 2;
            for (int index = zeroState[0]; index < zeroTo; index++)
            {
                int slot = index & (AccumRingSize - 1);
                accumLeft[slot] = 0f;
                accumRight[slot] = 0f;
            }
            if (zeroTo > zeroState[0]) zeroState[0] = zeroTo;
        }

        /// <summary>
        /// 累加器索引處的窗平方和: 每幀恰累加一次，
        /// 覆蓋該索引的幀至多 4 個，逐幀查窗值平方加總。
        /// </summary>
        private static float WindowSquareSum(int index,
            int frameCount, float[] window)
        {
            int firstFrame = Math.Max(0,
                (index - FftSize + HopSize) / HopSize);
            int lastFrame = Math.Min(frameCount - 1, index / HopSize);
            float sum = 0f;
            for (int frame = firstFrame; frame <= lastFrame; frame++)
            {
                float value = window[index - frame * HopSize];
                sum += value * value;
            }
            return sum;
        }

        /// <summary>
        /// 把一個 chunk 的人聲聲譜以 iSTFT 還原並 overlap-add
        /// 累加到人聲波形。保留區間與 AccumulateEnergy 相同
        /// (中間 ChunkStride 幀)，相鄰 chunk 保留幀恰好相接，
        /// 窗重疊由窗平方和正規化。模型輸出只有 2048 bin，
        /// Nyquist bin 以 0 計，其餘 bin 共軛鏡像補齊。
        /// 逐幀順序累加避免重疊寫入競態，運算量遠小於推理。
        /// </summary>
        private static void AccumulateWaveform(float[] spectrum,
            int chunkStart, int frameCount, float[] window,
            int[] bitReversed, float[] twiddleCos, float[] twiddleSin,
            float[] accumLeft, float[] accumRight)
        {
            int keepFrom = chunkStart == 0 ? 0 : ChunkTrim;
            int keepTo = Math.Min(DimT, frameCount - chunkStart);
            if (chunkStart + ChunkStride < frameCount)
            {
                keepTo = Math.Min(keepTo, ChunkTrim + ChunkStride);
            }
            var real = new float[FftSize];
            var imag = new float[FftSize];
            for (int t = keepFrom; t < keepTo; t++)
            {
                int start = (chunkStart + t) * HopSize;
                for (int channel = 0; channel < 2; channel++)
                {
                    int planeReal = (channel * 2) * DimF * DimT + t;
                    int planeImag = (channel * 2 + 1) * DimF * DimT + t;
                    for (int bin = 0; bin < DimF; bin++)
                    {
                        real[bin] = spectrum[planeReal + bin * DimT];
                        // 逆 FFT: 共軛 -> 正 FFT -> 共軛，
                        // 輸入先取共軛 (虛部變號)。
                        imag[bin] = -spectrum[planeImag + bin * DimT];
                    }
                    real[DimF] = 0f;
                    imag[DimF] = 0f;
                    for (int bin = 1; bin < DimF; bin++)
                    {
                        real[FftSize - bin] = real[bin];
                        imag[FftSize - bin] = -imag[bin];
                    }
                    Fft(real, imag, bitReversed, twiddleCos, twiddleSin);
                    float[] accum = channel == 0 ? accumLeft : accumRight;
                    float scale = 1f / FftSize;
                    for (int i = 0; i < FftSize; i++)
                    {
                        accum[(start + i) & (AccumRingSize - 1)] +=
                            real[i] * scale * window[i];
                    }
                }
            }
        }

        /// <summary>
        /// 以已計算的前 doneFrames 幀能量組成暫定曲線
        /// (長度 rawFrameCount，未算部分為 0，補白已裁掉)。
        /// </summary>
        private static float[] BuildPartialCurve(double[] vocalEnergy,
            double[] mixEnergy, int doneFrames, int rawFrameCount)
        {
            var vocal = new double[doneFrames];
            var mix = new double[doneFrames];
            Array.Copy(vocalEnergy, vocal, doneFrames);
            Array.Copy(mixEnergy, mix, doneFrames);
            float[] partial = BuildCurve(vocal, mix);
            var result = new float[rawFrameCount];
            int copy = Math.Min(rawFrameCount,
                Math.Max(0, partial.Length - ChunkTrim));
            if (copy > 0) Array.Copy(partial, ChunkTrim, result, 0, copy);
            return result;
        }

        /// <summary>
        /// 把一個 chunk 的 256 幀 STFT 填入 inputBuffer。
        /// 來源為 44.1kHz 立體聲 PCM16，逐取樣轉 float；
        /// 補白區與窗外取樣為零 (center padding)。
        /// 版面 [平面, bin, 幀]，平面依序 L 實、L 虛、R 實、R 虛。
        /// </summary>
        private static void FillChunk(short[] mix44, int rawLength,
            int padSamples, int chunkStart, float[] window,
            int[] bitReversed, float[] twiddleCos, float[] twiddleSin,
            float[] inputBuffer)
        {
            Array.Clear(inputBuffer, 0, inputBuffer.Length);
            using (var buffers = new ThreadLocal<float[][]>(
                // delegate { return new[] { new float[FftSize], new float[FftSize] }; }))
                () => new[] { new float[FftSize], new float[FftSize] }))
            {
                Parallel.For(0, DimT, new ParallelOptions(), t =>
                {
                    int frame = chunkStart + t;
                    int center = frame * HopSize;
                    float[] real = buffers.Value[0];
                    float[] imag = buffers.Value[1];
                    for (int channel = 0; channel < 2; channel++)
                    {
                        for (int i = 0; i < FftSize; i++)
                        {
                            int index = center - FftSize / 2 + i
                                - padSamples;
                            float sample = index >= 0 &&
                                index < rawLength
                                ? mix44[index * 2 + channel] / 32768f
                                : 0f;
                            real[i] = sample * window[i];
                            imag[i] = 0f;
                        }
                        Fft(real, imag, bitReversed, twiddleCos, twiddleSin);
                        int planeReal = (channel * 2) * DimF * DimT;
                        int planeImag = (channel * 2 + 1) * DimF * DimT;
                        for (int bin = 3; bin < DimF; bin++) // 前 3 個 bin 歸零，與 UVR 推理一致
                        {
                            inputBuffer[planeReal + bin * DimT + t] = real[bin];
                            inputBuffer[planeImag + bin * DimT + t] = imag[bin];
                        }
                    }
                });
            }
        }

        /// <summary>
        /// 把一個 chunk 聲譜在人聲頻段的逐幀能量累加到 energy。
        /// 只寫入保留區間 (中間 ChunkStride 幀，首 chunk 從 0 開始)，
        /// 相鄰 chunk 的保留區間恰好相接、不重疊。
        /// </summary>
        private static void AccumulateEnergy(float[] spectrum, int chunkStart,
            int frameCount, double[] energy)
        {
            int keepFrom = chunkStart == 0 ? 0 : ChunkTrim;
            int keepTo = Math.Min(DimT, frameCount - chunkStart);
            // 最後一個 chunk 保留到結尾，其餘只保留中間段
            if (chunkStart + ChunkStride < frameCount)
            {
                keepTo = Math.Min(keepTo, ChunkTrim + ChunkStride);
            }
            for (int t = keepFrom; t < keepTo; t++)
            {
                double sum = 0.0;
                for (int plane = 0; plane < 4; plane++)
                {
                    int planeBase = plane * DimF * DimT + t;
                    for (int bin = EnergyBinLow; bin <= EnergyBinHigh; bin++)
                    {
                        float value = spectrum[planeBase + bin * DimT];
                        sum += (double)value * value;
                    }
                }
                energy[chunkStart + t] = sum;
            }
        }

        /// <summary>
        /// 由人聲能量與混音能量建立 0..1 活動曲線:
        /// 人聲能量取 dB，以全曲第 20/95 百分位為底/頂正規化，
        /// 再乘上人聲佔比閘門 sqrt(人聲能量/混音能量) 壓低純 BGM 段的洩漏，
        /// 最後 3 幀移動平均平滑。參數為第一版啟發式，待實測校準。
        /// </summary>
        private static float[] BuildCurve(double[] vocalEnergy, double[] mixEnergy)
        {
            int count = vocalEnergy.Length;
            var curve = new float[count];
            if (count == 0) return curve;

            var db = new double[count];
            for (int i = 0; i < count; i++)
            {
                db[i] = 10.0 * Math.Log10(vocalEnergy[i] + 1e-12);
            }
            double floor = Percentile(db, 0.20);
            double ceiling = Percentile(db, 0.95);
            if (ceiling - floor < 6.0) ceiling = floor + 6.0;

            for (int i = 0; i < count; i++)
            {
                double level = (db[i] - floor) / (ceiling - floor);
                if (level < 0.0) level = 0.0;
                if (level > 1.0) level = 1.0;
                double ratio = mixEnergy[i] > 1e-12
                    ? vocalEnergy[i] / mixEnergy[i]
                    : 0.0;
                double gate = Math.Sqrt(Math.Min(1.0, ratio)) * 1.5;
                if (gate > 1.0) gate = 1.0;
                curve[i] = (float)(level * gate);
            }

            var smoothed = new float[count];
            for (int i = 0; i < count; i++)
            {
                float a = curve[Math.Max(0, i - 1)];
                float b = curve[i];
                float c = curve[Math.Min(count - 1, i + 1)];
                smoothed[i] = (a + b + c) / 3f;
            }
            return smoothed;
        }

        private static double Percentile(double[] values, double fraction)
        {
            var sorted = (double[])values.Clone();
            Array.Sort(sorted);
            int index = (int)Math.Round(fraction * (sorted.Length - 1));
            return sorted[index];
        }

        /// <summary>
        /// 轉成 44.1kHz 立體聲交錯 PCM16。來源本來就是
        /// 44.1kHz 立體聲時直接回傳原陣列，不複製；
        /// 單聲道複製成雙聲道；取樣率不同時線性插值
        /// (降取樣先做簡單平均低通)，結果仍存 PCM16。
        /// </summary>
        public static short[] ToStereo44100Pcm16(AudioBuffer audio)
        {
            if (audio.SampleRate == SampleRate44100 &&
                audio.Channels == 2)
            {
                return audio.InterleavedPcm16;
            }
            int channels = audio.Channels;
            double ratio = (double)audio.SampleRate / SampleRate44100;
            int outLength = (int)(audio.Frames / ratio);
            var output = new short[outLength * 2];
            int average = Math.Max(1, (int)Math.Round(ratio));
            short[] source = audio.InterleavedPcm16;
            for (int i = 0; i < outLength; i++)
            {
                double center = i * ratio;
                for (int channel = 0; channel < 2; channel++)
                {
                    int sourceChannel = Math.Min(channel, channels - 1);
                    float value;
                    if (average > 1)
                    {
                        double sum = 0;
                        int count = 0;
                        int from = (int)(center - average / 2.0);
                        for (int j = from; j < from + average; j++)
                        {
                            if (j >= 0 && j < audio.Frames)
                            {
                                sum += source[j * channels +
                                    sourceChannel];
                                count++;
                            }
                        }
                        value = count > 0
                            ? (float)(sum / count / 32768.0) : 0f;
                    }
                    else
                    {
                        int index = (int)center;
                        double fraction = center - index;
                        float a = index < audio.Frames
                            ? source[index * channels + sourceChannel]
                                / 32768f
                            : 0f;
                        float b = index + 1 < audio.Frames
                            ? source[(index + 1) * channels +
                                sourceChannel] / 32768f
                            : a;
                        value = (float)(a + (b - a) * fraction);
                    }
                    output[i * 2 + channel] =
                        AudioBuffer.FloatToPcm16(value);
                }
            }
            return output;
        }

        private static int[] BuildBitReversal(int fftSize)
        {
            int bits = 0;
            while ((1 << bits) < fftSize) bits++;
            int[] result = new int[fftSize];
            for (int i = 0; i < fftSize; i++)
            {
                int reversed = 0;
                int value = i;
                for (int b = 0; b < bits; b++)
                {
                    reversed = (reversed << 1) | (value & 1);
                    value >>= 1;
                }
                result[i] = reversed;
            }
            return result;
        }

        private static void BuildTwiddles(int fftSize, out float[] cos, out float[] sin)
        {
            cos = new float[fftSize / 2];
            sin = new float[fftSize / 2];
            for (int i = 0; i < fftSize / 2; i++)
            {
                double angle = -2.0 * Math.PI * i / fftSize;
                cos[i] = (float)Math.Cos(angle);
                sin[i] = (float)Math.Sin(angle);
            }
        }

        /// <summary>迭代式 Cooley–Tukey FFT（基數 2，抽取時間），與 Spectrogram 同實作。</summary>
        private static void Fft(float[] real, float[] imag, int[] bitReversed,
            float[] twiddleCos, float[] twiddleSin)
        {
            int fftSize = real.Length;
            for (int i = 0; i < fftSize; i++)
            {
                int j = bitReversed[i];
                if (j > i)
                {
                    float tempReal = real[i]; real[i] = real[j]; real[j] = tempReal;
                    float tempImag = imag[i]; imag[i] = imag[j]; imag[j] = tempImag;
                }
            }

            for (int length = 2; length <= fftSize; length <<= 1)
            {
                int half = length / 2;
                int step = fftSize / length;
                for (int start = 0; start < fftSize; start += length)
                {
                    for (int k = 0; k < half; k++)
                    {
                        int twiddle = k * step;
                        float cos = twiddleCos[twiddle];
                        float sin = twiddleSin[twiddle];
                        int a = start + k;
                        int b = a + half;
                        float br = real[b] * cos - imag[b] * sin;
                        float bi = real[b] * sin + imag[b] * cos;
                        real[b] = real[a] - br;
                        imag[b] = imag[a] - bi;
                        real[a] += br;
                        imag[a] += bi;
                    }
                }
            }
        }
    }
}
