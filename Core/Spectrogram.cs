using System;
using System.Threading;
using System.Threading.Tasks;

namespace LrcSyncEditor.Core
{
    public interface IMonoSampleSource
    {
        /// <summary>總取樣數。</summary>
        int Length { get; }

        void Read(int start, float[] destination, int destinationOffset, int count);
    }

    public sealed class Spectrogram
    {
        public const int DefaultFftSize = 2048;
        public const int HopSize = 256;

        private const double MaxStoredFrequency = 12000.0;

        public int FftSize { get; private set; }
        public int BinCount { get; private set; }

        public int SampleRate { get; private set; }
        public int FrameCount { get; private set; }
        public byte[,] MagnitudeDb { get; private set; }

        public double DbAt(int frame, int bin)
        {
            return MagnitudeDb[frame, bin] * (90.0 / 255.0) - 90.0;
        }

        public double FrameTime(int frame)
        {
            return ((double)frame * HopSize + FftSize / 2.0) / SampleRate;
        }

        public int TimeToFrame(double seconds)
        {
            int frame = (int)Math.Round((seconds * SampleRate - FftSize / 2.0) / HopSize);
            if (frame < 0) frame = 0;
            if (frame >= FrameCount) frame = FrameCount - 1;
            return frame;
        }

        public double BinFrequency(int bin)
        {
            return (double)bin * SampleRate / FftSize;
        }

        public int FrequencyToBin(double frequency)
        {
            int bin = (int)Math.Round(frequency * FftSize / SampleRate);
            if (bin < 0) bin = 0;
            if (bin >= BinCount) bin = BinCount - 1;
            return bin;
        }

        public static Spectrogram Compute(IMonoSampleSource samples, int sampleRate)
        {
            return Compute(samples, sampleRate, DefaultFftSize);
        }

        public static Spectrogram Compute(IMonoSampleSource samples, int sampleRate, int fftSize)
        {
            return ComputeProgressive(samples, sampleRate, fftSize, null, CancellationToken.None);
        }

        public static Spectrogram ComputeProgressive(IMonoSampleSource samples, int sampleRate, int fftSize, Action<Spectrogram, int> onChunk, CancellationToken cancellationToken)
        {
            int binCount = Math.Min(fftSize / 2 + 1, (int)Math.Ceiling(MaxStoredFrequency * fftSize / sampleRate) + 1);
            int frameCount = samples.Length <= fftSize ? 1 : 1 + (samples.Length - fftSize) / HopSize;

            var spec = new Spectrogram
            {
                SampleRate = sampleRate,
                FftSize = fftSize,
                BinCount = binCount,
                FrameCount = frameCount,
                MagnitudeDb = new byte[frameCount, binCount]
            };

            float[] window = new float[fftSize];
            for (int i = 0; i < fftSize; i++)
            {
                window[i] = 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * i / (fftSize - 1));
            }
            int[] bitReversed = BuildBitReversal(fftSize);
            BuildTwiddles(fftSize, out float[] twiddleCos, out float[] twiddleSin);

            // 每個執行緒各一份 FFT 緩衝區, [0]實部, [1]虛部。
            float[][] createBuffers()
            {
                float[] real = new float[fftSize];
                float[] imaginary = new float[fftSize];
                return new float[][] { real, imaginary };
            }

            using (var buffers = new ThreadLocal<float[][]>(createBuffers))
            {
                const int chunkFrames = 2048;
                for (int chunkStart = 0; chunkStart < frameCount; chunkStart += chunkFrames)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        return null;
                    }
                    int chunkEnd = Math.Min(frameCount, chunkStart + chunkFrames);
                    // 本段取樣一次讀入區塊緩衝，幀計算只碰區塊。
                    int blockStart = chunkStart * HopSize;
                    var block = new float[(chunkEnd - chunkStart) * HopSize + fftSize];
                    samples.Read(blockStart, block, 0, block.Length);
                    Parallel.For(chunkStart, chunkEnd, new ParallelOptions(), frame =>
                    {
                        float[] real = buffers.Value[0];
                        float[] imag = buffers.Value[1];
                        int start = (frame - chunkStart) * HopSize;
                        for (int i = 0; i < fftSize; i++)
                        {
                            float sample = block[start + i];
                            real[i] = sample * window[i];
                            imag[i] = 0f;
                        }
                        Fft(real, imag, fftSize, bitReversed, twiddleCos, twiddleSin);
                        float scale = 4f / fftSize;
                        for (int bin = 0; bin < binCount; bin++)
                        {
                            float re = real[bin];
                            float im = imag[bin];
                            double magnitude =
                                Math.Sqrt(re * re + im * im) * scale;
                            double db = 20.0 * Math.Log10(magnitude + 1e-9);
                            if (db < -90.0) db = -90.0;
                            if (db > 0.0) db = 0.0;
                            spec.MagnitudeDb[frame, bin] = (byte)Math.Round((db + 90.0) / 90.0 * 255.0);
                        }
                    });
                    onChunk?.Invoke(spec, chunkEnd);
                }
            }
            return spec;
        }

        /// <summary>
        /// 只計算既有聲譜圖的指定幀範圍，取樣逐區塊由來源讀取。分軌聲譜圖隨 MDX 進度推入新區間用。
        /// </summary>
        public static void ComputeFrames(Spectrogram spec, IMonoSampleSource samples, int startFrame, int endFrame)
        {
            if (spec == null || samples == null) return;
            int fftSize = spec.FftSize;
            startFrame = Math.Max(0, startFrame);
            endFrame = Math.Min(spec.FrameCount, endFrame);
            if (endFrame <= startFrame) return;
            float[] window = new float[fftSize];
            for (int i = 0; i < fftSize; i++)
            {
                window[i] = 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * i / (fftSize - 1));
            }
            int[] bitReversed = BuildBitReversal(fftSize);
            BuildTwiddles(fftSize, out float[] twiddleCos, out float[] twiddleSin);
            int blockStart = startFrame * HopSize;
            var block = new float[(endFrame - startFrame) * HopSize + fftSize];
            samples.Read(blockStart, block, 0, block.Length);

            float[][] createBuffers()
            {
                float[] real = new float[fftSize];
                float[] imaginary = new float[fftSize];
                return new float[][] { real, imaginary };
            }

            using (var buffers = new ThreadLocal<float[][]>(createBuffers))
            {
                Parallel.For(startFrame, endFrame, new ParallelOptions(), frame =>
                {
                    float[] real = buffers.Value[0];
                    float[] imag = buffers.Value[1];
                    int start = (frame - startFrame) * HopSize;
                    for (int i = 0; i < fftSize; i++)
                    {
                        float sample = block[start + i];
                        real[i] = sample * window[i];
                        imag[i] = 0f;
                    }
                    Fft(real, imag, fftSize, bitReversed, twiddleCos, twiddleSin);
                    float scale = 4f / fftSize;
                    for (int bin = 0; bin < spec.BinCount; bin++)
                    {
                        float re = real[bin];
                        float im = imag[bin];
                        double magnitude = Math.Sqrt(re * re + im * im) * scale;
                        double db = 20.0 * Math.Log10(magnitude + 1e-9);
                        if (db < -90.0) db = -90.0;
                        if (db > 0.0) db = 0.0;
                        spec.MagnitudeDb[frame, bin] = (byte)Math.Round((db + 90.0) / 90.0 * 255.0);
                    }
                });
            }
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

        /// <summary>迭代式 Cooley–Tukey FFT(基數 2，抽取時間)。</summary>
        private static void Fft(float[] real, float[] imag, int fftSize, int[] bitReversed, float[] twiddleCos, float[] twiddleSin)
        {
            for (int i = 0; i < fftSize; i++)
            {
                int j = bitReversed[i];
                if (j > i)
                {
                    (real[j], real[i]) = (real[i], real[j]);
                    (imag[j], imag[i]) = (imag[i], imag[j]);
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
                        int twiddleIndex = k * step;
                        float cos = twiddleCos[twiddleIndex];
                        float sin = twiddleSin[twiddleIndex];
                        int even = start + k;
                        int odd = even + half;
                        float oddReal = real[odd] * cos - imag[odd] * sin;
                        float oddImag = real[odd] * sin + imag[odd] * cos;
                        real[odd] = real[even] - oddReal;
                        imag[odd] = imag[even] - oddImag;
                        real[even] += oddReal;
                        imag[even] += oddImag;
                    }
                }
            }
        }
    }
}
