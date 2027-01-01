using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace LrcSyncEditor.Core
{
    /// <summary>
    /// FLAC 轉碼器。邏輯行為由 muse.ai 定義。
    /// </summary>
    public static class FlacEncoder
    {
        private const int BlockSize = 4096;

        /// <summary>
        /// 編碼立體聲 PCM16 為 FLAC 寫入檔案，tags 為 Vorbis Comment 欄位。
        /// </summary>
        public static void Encode(string path, short[] interleaved, int sampleRate, IDictionary<string, string> tags)
        {
            int frames = interleaved.Length / 2;
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                WriteHeader(stream, frames, sampleRate, interleaved, tags);
                var left = new int[BlockSize];
                var right = new int[BlockSize];
                int frameNumber = 0;
                for (int start = 0; start < frames; start += BlockSize, frameNumber++)
                {
                    int count = Math.Min(BlockSize, frames - start);
                    for (int i = 0; i < count; i++)
                    {
                        left[i] = interleaved[(start + i) * 2];
                        right[i] = interleaved[(start + i) * 2 + 1];
                    }
                    WriteFrame(stream, left, right, count, frameNumber);
                }
            }
        }


        private static void WriteHeader(Stream stream, int frames, int sampleRate, short[] interleaved, IDictionary<string, string> tags)
        {
            var header = new MemoryStream();
            header.Write(Encoding.ASCII.GetBytes("fLaC"), 0, 4);

            // STREAMINFO (34 位元組)，非最後區塊。
            var info = new byte[34];
            info[0] = BlockSize >> 8;
            info[1] = BlockSize & 0xFF;
            info[2] = BlockSize >> 8;
            info[3] = BlockSize & 0xFF;

            // min/max framesize 0 = 未知。
            ulong packed = ((ulong)(uint)sampleRate << 44) |
                ((ulong)1 << 41) | // 通道數-1 = 1 (立體聲)
                ((ulong)15 << 36) | // 位元深度-1 = 15 (16-bit)
                (uint)frames; // 總取樣數 (36-bit)

            for (int i = 0; i < 8; i++)
            {
                info[10 + i] = (byte)(packed >> (56 - i * 8));
            }

            using (var md5 = MD5.Create())
            {
                var pcmBytes = new byte[interleaved.Length * 2];
                Buffer.BlockCopy(interleaved, 0, pcmBytes, 0, pcmBytes.Length);
                byte[] hash = md5.ComputeHash(pcmBytes);
                Array.Copy(hash, 0, info, 18, 16);
            }
            WriteMetadataBlock(header, 0, info, false);

            // Vorbis Comment (最後區塊)。
            var comment = new MemoryStream();
            byte[] vendor = Encoding.UTF8.GetBytes("LrcSyncEditor");
            WriteInt32Le(comment, vendor.Length);
            comment.Write(vendor, 0, vendor.Length);
            var entries = new List<byte[]>();
            if (tags != null)
            {
                foreach (KeyValuePair<string, string> tag in tags)
                {
                    if (string.IsNullOrEmpty(tag.Key) || tag.Value == null) continue;
                    entries.Add(Encoding.UTF8.GetBytes(tag.Key.ToUpperInvariant() + "=" + tag.Value));
                }
            }
            WriteInt32Le(comment, entries.Count);
            foreach (byte[] entry in entries)
            {
                WriteInt32Le(comment, entry.Length);
                comment.Write(entry, 0, entry.Length);
            }
            WriteMetadataBlock(header, 4, comment.ToArray(), true);

            byte[] bytes = header.ToArray();
            stream.Write(bytes, 0, bytes.Length);
        }

        private static void WriteMetadataBlock(Stream stream, int type,
            byte[] data, bool last)
        {
            stream.WriteByte((byte)((last ? 0x80 : 0) | type));
            stream.WriteByte((byte)(data.Length >> 16));
            stream.WriteByte((byte)(data.Length >> 8));
            stream.WriteByte((byte)data.Length);
            stream.Write(data, 0, data.Length);
        }

        private static void WriteInt32Le(Stream stream, int value)
        {
            stream.WriteByte((byte)value);
            stream.WriteByte((byte)(value >> 8));
            stream.WriteByte((byte)(value >> 16));
            stream.WriteByte((byte)(value >> 24));
        }



        ////////////////////////////// FRAME //////////////////////////////

        private sealed class SubframePlan
        {
            public int[] Samples;
            public int BitsPerSample;
            public int Order;
            public int RiceParameter;
            public long EstimatedBits;
        }

        private static SubframePlan PlanSubframe(int[] samples, int count, int bitsPerSample)
        {
            SubframePlan best = null;
            var residual = new int[count];
            for (int order = 0; order <= 4; order++)
            {
                if (count <= order) continue;
                for (int i = order; i < count; i++)
                {
                    int predicted;
                    switch (order)
                    {
                        case 0: predicted = 0; break;
                        case 1: predicted = samples[i - 1]; break;
                        case 2:
                            predicted = 2 * samples[i - 1] - samples[i - 2];
                            break;
                        case 3:
                            predicted = 3 * samples[i - 1] - 3 * samples[i - 2] + samples[i - 3];
                            break;
                        default:
                            predicted = 4 * samples[i - 1] - 6 * samples[i - 2] + 4 * samples[i - 3] - samples[i - 4];
                            break;
                    }
                    residual[i] = samples[i] - predicted;
                }
                for (int rice = 0; rice <= 14; rice++)
                {
                    long bits = 0;
                    for (int i = order; i < count; i++)
                    {
                        int value = residual[i];
                        uint mapped = value >= 0 ? (uint)(value << 1) : (uint)((-value << 1) - 1);
                        bits += (mapped >> rice) + 1 + rice;
                        if (best != null && bits >= best.EstimatedBits) break;
                    }
                    if (best == null || bits < best.EstimatedBits)
                    {
                        best = new SubframePlan
                        {
                            Samples = samples,
                            BitsPerSample = bitsPerSample,
                            Order = order,
                            RiceParameter = rice,
                            EstimatedBits = bits
                        };
                    }
                }
            }
            return best;
        }

        private static void WriteFrame(Stream stream, int[] left, int[] right, int count, int frameNumber)
        {
            var side = new int[count];
            var mid = new int[count];
            for (int i = 0; i < count; i++)
            {
                side[i] = left[i] - right[i];
                mid[i] = (left[i] + right[i]) >> 1;
            }

            var plans = new SubframePlan[4][];
            plans[0] = new[]
            {
                PlanSubframe(left, count, 16),
                PlanSubframe(right, count, 16)
            };
            plans[1] = new[]
            {
                PlanSubframe(left, count, 16),
                PlanSubframe(side, count, 17)
            };
            plans[2] = new[]
            {
                PlanSubframe(side, count, 17),
                PlanSubframe(right, count, 16)
            };
            plans[3] = new[]
            {
                PlanSubframe(mid, count, 16),
                PlanSubframe(side, count, 17)
            };

            int bestMode = 0;
            long bestBits = long.MaxValue;
            for (int mode = 0; mode < 4; mode++)
            {
                long bits = plans[mode][0].EstimatedBits + plans[mode][1].EstimatedBits;
                if (bits < bestBits)
                {
                    bestBits = bits;
                    bestMode = mode;
                }
            }

            int channelAssignment = bestMode == 0 ? 1 : bestMode == 1 ? 8 : bestMode == 2 ? 9 : 10;

            var frame = new MemoryStream();
            var writer = new BitWriter(frame);
            writer.WriteBits(0x3FFE, 14); // 同步碼
            writer.WriteBits(0, 1); // 保留
            writer.WriteBits(0, 1); // 固定區塊策略
            writer.WriteBits(0x7, 4); // 區塊大小 16-bit 表示
            writer.WriteBits(0, 4); // 取樣率由 STREAMINFO
            writer.WriteBits((uint)channelAssignment, 4);
            writer.WriteBits(0, 3); // 位元深度由 STREAMINFO
            writer.WriteBits(0, 1); // 保留
            WriteCodedNumber(writer, frameNumber);
            writer.WriteBits((uint)(count - 1), 16);
            writer.FlushToByte();
            byte[] headerBytes = frame.ToArray();
            frame.WriteByte(Crc8(headerBytes));

            WriteSubframe(writer, plans[bestMode][0], count);
            WriteSubframe(writer, plans[bestMode][1], count);
            writer.FlushToByte();
            byte[] frameBytes = frame.ToArray();
            ushort crc = Crc16(frameBytes);
            frame.WriteByte((byte)(crc >> 8));
            frame.WriteByte((byte)crc);

            byte[] all = frame.ToArray();
            stream.Write(all, 0, all.Length);
        }


        private static void WriteSubframe(BitWriter writer, SubframePlan plan, int count)
        {
            int order = plan.Order;
            writer.WriteBits(0, 1); // padding
            writer.WriteBits((uint)(0x08 | order), 6); // 固定預測器
            writer.WriteBits(0, 1); // 無 wasted bits
            for (int i = 0; i < order; i++)
            {
                writer.WriteSigned(plan.Samples[i], plan.BitsPerSample);
            }

            // 殘差 Rice 編碼，partition order 0。
            writer.WriteBits(0, 2);
            writer.WriteBits(0, 4);
            writer.WriteBits((uint)plan.RiceParameter, 4);
            for (int i = order; i < count; i++)
            {
                int predicted;
                int[] samples = plan.Samples;
                switch (order)
                {
                    case 0: predicted = 0; break;
                    case 1: predicted = samples[i - 1]; break;
                    case 2:
                        predicted = 2 * samples[i - 1] - samples[i - 2];
                        break;
                    case 3:
                        predicted = 3 * samples[i - 1] - 3 * samples[i - 2] + samples[i - 3];
                        break;
                    default:
                        predicted = 4 * samples[i - 1] - 6 * samples[i - 2] + 4 * samples[i - 3] - samples[i - 4];
                        break;
                }
                int value = samples[i] - predicted;
                uint mapped = value >= 0 ? (uint)(value << 1) : (uint)((-value << 1) - 1);
                uint quotient = mapped >> plan.RiceParameter;
                for (uint q = 0; q < quotient; q++)
                {
                    writer.WriteBits(0, 1);
                }
                writer.WriteBits(1, 1);
                if (plan.RiceParameter > 0)
                {
                    writer.WriteBits(mapped & ((1u << plan.RiceParameter) - 1), plan.RiceParameter);
                }
            }
        }


        private static void WriteCodedNumber(BitWriter writer, int value)
        {
            // FLAC 幀號 UTF-8 式編碼 (1-7 位元組)。
            if (value < 0x80)
            {
                writer.WriteBits((uint)value, 8);
            }
            else if (value < 0x800)
            {
                writer.WriteBits((uint)(0xC0 | (value >> 6)), 8);
                writer.WriteBits((uint)(0x80 | (value & 0x3F)), 8);
            }
            else if (value < 0x10000)
            {
                writer.WriteBits((uint)(0xE0 | (value >> 12)), 8);
                writer.WriteBits((uint)(0x80 | ((value >> 6) & 0x3F)), 8);
                writer.WriteBits((uint)(0x80 | (value & 0x3F)), 8);
            }
            else
            {
                writer.WriteBits((uint)(0xF0 | (value >> 18)), 8);
                writer.WriteBits((uint)(0x80 | ((value >> 12) & 0x3F)), 8);
                writer.WriteBits((uint)(0x80 | ((value >> 6) & 0x3F)), 8);
                writer.WriteBits((uint)(0x80 | (value & 0x3F)), 8);
            }
        }


        private static byte Crc8(byte[] data)
        {
            int crc = 0;
            foreach (byte b in data)
            {
                crc ^= b;
                for (int i = 0; i < 8; i++)
                {
                    crc = (crc & 0x80) != 0 ? ((crc << 1) ^ 0x07) & 0xFF : (crc << 1) & 0xFF;
                }
            }
            return (byte)crc;
        }

        private static ushort Crc16(byte[] data)
        {
            int crc = 0;
            foreach (byte b in data)
            {
                crc ^= b << 8;
                for (int i = 0; i < 8; i++)
                {
                    crc = (crc & 0x8000) != 0 ? ((crc << 1) ^ 0x8005) & 0xFFFF : (crc << 1) & 0xFFFF;
                }
            }
            return (ushort)crc;
        }



        private sealed class BitWriter
        {
            private readonly Stream _stream;
            private uint _accumulator;
            private int _bitCount;

            public BitWriter(Stream stream)
            {
                _stream = stream;
            }

            public void WriteBits(uint value, int bits)
            {
                _accumulator = (_accumulator << bits) | (value & (bits >= 32 ? 0xFFFFFFFFu : ((1u << bits) - 1)));
                _bitCount += bits;
                while (_bitCount >= 8)
                {
                    _bitCount -= 8;
                    _stream.WriteByte((byte)(_accumulator >> _bitCount));
                }
                _accumulator &= _bitCount == 0 ? 0u : ((1u << _bitCount) - 1);
            }

            public void WriteSigned(int value, int bits)
            {
                WriteBits((uint)value, bits);
            }

            public void FlushToByte()
            {
                if (_bitCount == 0) return;
                _stream.WriteByte((byte)(_accumulator << (8 - _bitCount)));
                _accumulator = 0;
                _bitCount = 0;
            }
        }
    }
}
