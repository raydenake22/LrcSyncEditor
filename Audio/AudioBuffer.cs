using System;
using System.IO;
using LrcSyncEditor.Core;

namespace LrcSyncEditor.Audio
{
    /// <summary>
    /// 音訊緩衝唯一儲存為交錯 PCM16 (16/24/32-bit 與 float 來源一律轉 PCM16)，float 只在計算區塊中短暫存在並逐區塊按需產生。
    /// </summary>
    public sealed class AudioBuffer
    {
        public string FilePath { get; private set; }
        public int SampleRate { get; private set; }
        public int Channels { get; private set; }
        public long Frames { get; private set; }
        /// <summary>交錯 PCM16，唯一儲存格式。</summary>
        public short[] InterleavedPcm16 { get; private set; }

        public double DurationSeconds
        {
            get { return SampleRate > 0 ? (double)Frames / SampleRate : 0.0; }
        }

        public static short FloatToPcm16(float value)
        {
            float clamped = Math.Max(-1f, Math.Min(1f, value));
            return (short)Math.Round(clamped * 32767f);
        }

        /// <summary>
        /// 讀取單一通道 start, start+count 的 float 取樣，超出範圍補零。計算區塊用，不保留全長 float 陣列。
        /// </summary>
        public void ReadChannelFloat(int channel, long start, float[] destination, int destinationOffset, int count)
        {
            if (channel < 0 || channel >= Channels) channel = 0;
            for (int i = 0; i < count; i++)
            {
                long frame = start + i;
                destination[destinationOffset + i] = frame >= 0 && frame < Frames ? InterleavedPcm16[frame * Channels + channel] / 32768f : 0f;
            }
        }

        /// <summary>
        /// 讀取中置聲道 start, start+count 的 float 取樣，超出範圍補零。
        /// </summary>
        public void ReadMidFloat(long start, float[] destination, int destinationOffset, int count)
        {
            float scale = 1f / (Channels * 32768f);
            for (int i = 0; i < count; i++)
            {
                long frame = start + i;
                if (frame < 0 || frame >= Frames)
                {
                    destination[destinationOffset + i] = 0f;
                    continue;
                }
                int sum = 0;
                long baseIndex = frame * Channels;
                for (int ch = 0; ch < Channels; ch++)
                {
                    sum += InterleavedPcm16[baseIndex + ch];
                }
                destination[destinationOffset + i] = sum * scale;
            }
        }

        /// <summary>中置聲道取樣來源。</summary>
        public IMonoSampleSource MidSource()
        {
            return new MidSampleSource(this);
        }

        private sealed class MidSampleSource : IMonoSampleSource
        {
            private readonly AudioBuffer _audio;

            public MidSampleSource(AudioBuffer audio)
            {
                _audio = audio;
            }

            public int Length
            {
                get { return (int)Math.Min(int.MaxValue, _audio.Frames); }
            }

            public void Read(int start, float[] destination, int destinationOffset, int count)
            {
                _audio.ReadMidFloat(start, destination, destinationOffset, count);
            }
        }

        /// <summary>
        /// 由交錯 PCM16 建立，Media Foundation 解碼輸出本來就是 PCM16，直接進儲存不經 float。
        /// </summary>
        public static AudioBuffer FromPcm16(string path, int sampleRate, int channels, short[] interleavedPcm16)
        {
            return new AudioBuffer
            {
                FilePath = path,
                SampleRate = sampleRate,
                Channels = channels,
                Frames = channels > 0 ? interleavedPcm16.Length / channels : 0,
                InterleavedPcm16 = interleavedPcm16
            };
        }

        public static AudioBuffer Load(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var reader = new BinaryReader(stream))
            {
                string riff = ReadFourCc(reader);
                if (riff != "RIFF" && riff != "RIFX")
                {
                    throw new InvalidDataException(Strings.T("ErrorUnrecognizedRIFFHeaderValidWAVEAudio"));
                }
                reader.ReadUInt32(); // RIFF 大小，不使用
                if (ReadFourCc(reader) != "WAVE")
                {
                    throw new InvalidDataException(Strings.T("ErrorUnrecognizedWAVEHeaderValidWAVEAudio"));
                }

                int audioFormat = 0;
                int channels = 0;
                int sampleRate = 0;
                int bitsPerSample = 0;
                byte[] data = null;

                while (stream.Position + 8 <= stream.Length)
                {
                    string chunkId = ReadFourCc(reader);
                    uint chunkSize = reader.ReadUInt32();
                    long chunkStart = stream.Position;

                    if (chunkId == "fmt ")
                    {
                        audioFormat = reader.ReadUInt16();
                        channels = reader.ReadUInt16();
                        sampleRate = (int)reader.ReadUInt32();
                        reader.ReadUInt32(); // byte rate
                        reader.ReadUInt16(); // block align
                        bitsPerSample = reader.ReadUInt16();
                        if (audioFormat == 0xFFFE && chunkSize >= 40)
                        {
                            // WAVE_FORMAT_EXTENSIBLE: SubFormat GUID 前兩位元組為實際格式。
                            stream.Position = chunkStart + 24;
                            audioFormat = reader.ReadUInt16();
                        }
                    }
                    else if (chunkId == "data")
                    {
                        data = reader.ReadBytes((int)Math.Min(chunkSize, stream.Length - stream.Position));
                    }

                    long next = chunkStart + chunkSize + (chunkSize % 2); // chunk 以偶數位元組對齊。
                    if (next > stream.Length) break;
                    stream.Position = next;
                }

                if (data == null || channels <= 0 || sampleRate <= 0)
                {
                    throw new InvalidDataException(Strings.T("ErrorWAVEAudioMissingFmtDataChunk"));
                }
                if (audioFormat != 1 && audioFormat != 3)
                {
                    throw new InvalidDataException(Strings.T("ErrorUnsupportedWAVEEncodingFormat") + audioFormat + Strings.T("ErrorOnlyPCMIEEEFloatSupported"));
                }

                int bytesPerSample = bitsPerSample / 8;
                if (bytesPerSample <= 0)
                {
                    throw new InvalidDataException(Strings.T("ErrorInvalidBitDepth") + bitsPerSample);
                }
                long frames = data.Length / (bytesPerSample * channels);

                var wav = new AudioBuffer
                {
                    FilePath = path,
                    SampleRate = sampleRate,
                    Channels = channels,
                    Frames = frames,
                    InterleavedPcm16 = new short[frames * channels]
                };

                for (long i = 0; i < frames * channels; i++)
                {
                    long offset = i * bytesPerSample;
                    // 16-bit 直接複製，其餘位元深度轉 PCM16。
                    if (audioFormat == 1 && bitsPerSample == 16)
                    {
                        wav.InterleavedPcm16[i] = BitConverter.ToInt16(data, (int)offset);
                    }
                    else
                    {
                        float sample = ReadSample(data, offset, audioFormat, bitsPerSample);
                        wav.InterleavedPcm16[i] = FloatToPcm16(sample);
                    }
                }
                return wav;
            }
        }

        private static string ReadFourCc(BinaryReader reader)
        {
            byte[] bytes = reader.ReadBytes(4);
            if (bytes.Length < 4) return string.Empty;
            return new string(new[]
            {
                (char)bytes[0], (char)bytes[1], (char)bytes[2], (char)bytes[3]
            });
        }

        private static float ReadSample(byte[] data, long offset, int audioFormat, int bits)
        {
            if (audioFormat == 3)
            {
                if (bits == 32) return BitConverter.ToSingle(data, (int)offset);
                if (bits == 64) return (float)BitConverter.ToDouble(data, (int)offset);
            }
            else
            {
                switch (bits)
                {
                    case 8:
                        return (data[offset] - 128) / 128f;
                    case 16:
                        return BitConverter.ToInt16(data, (int)offset) / 32768f;
                    case 24:
                        int value = data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16);
                        if ((value & 0x800000) != 0) value |= unchecked((int)0xFF000000);
                        return value / 8388608f;
                    case 32:
                        return BitConverter.ToInt32(data, (int)offset) / 2147483648f;
                }
            }
            throw new InvalidDataException(Strings.T("ErrorUnsupportedBitDepth") + bits);
        }
    }
}
