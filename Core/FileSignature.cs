using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace LrcSyncEditor.Core
{
    /// <summary>以檔案簽名魔術字串辨識的檔案種類。</summary>
    public enum FileKind { Unknown, Wave, Flac, Mp3, Mp4, Ogg, Wma, LrcText }

    /// <summary>
    /// 檔案種類辨識: 讀檔頭簽名判斷。文字檔無簽名，以內容特徵 (時間碼標籤) 判定 LRC。
    /// </summary>
    public static class FileSignature
    {
        private static readonly Regex TimeTagRegex = new Regex(@"\[\d{1,3}:\d{2}([.:]\d{1,3})?\]", RegexOptions.Compiled);

        /// <summary>
        /// 辨識檔案種類，讀不到或無法判定回 Unknown。
        /// </summary>
        public static FileKind Detect(string path)
        {
            try
            {
                var header = new byte[16];
                int read;
                using (var stream = File.OpenRead(path))
                {
                    read = stream.Read(header, 0, header.Length);
                }
                if (read >= 12 && Matches(header, 0, "RIFF") && Matches(header, 8, "WAVE"))
                {
                    return FileKind.Wave;
                }
                if (read >= 4 && Matches(header, 0, "fLaC"))
                {
                    return FileKind.Flac;
                }
                if (read >= 3 && Matches(header, 0, "ID3"))
                {
                    return FileKind.Mp3;
                }
                // MPEG 音訊框架同步字，AAC ADTS 同樣以此開頭，兩者都傳遞 Media Foundation 解碼。
                if (read >= 2 && header[0] == 0xFF && (header[1] & 0xE0) == 0xE0)
                {
                    return FileKind.Mp3;
                }
                if (read >= 8 && Matches(header, 4, "ftyp"))
                {
                    return FileKind.Mp4;
                }
                if (read >= 4 && Matches(header, 0, "OggS"))
                {
                    return FileKind.Ogg;
                }
                if (read >= 16 && header[0] == 0x30 && header[1] == 0x26 && header[2] == 0xB2 && header[3] == 0x75)
                {
                    return FileKind.Wma;
                }
                return DetectText(path);
            }
            catch
            {
                return FileKind.Unknown;
            }
        }

        /// <summary>
        /// 是否為可載入的音訊種類。
        /// </summary>
        public static bool IsAudio(FileKind kind)
        {
            return kind == FileKind.Wave || kind == FileKind.Flac || kind == FileKind.Mp3 || kind == FileKind.Mp4 || kind == FileKind.Ogg || kind == FileKind.Wma;
        }

        private static bool Matches(byte[] data, int offset, string signature)
        {
            for (int i = 0; i < signature.Length; i++)
            {
                if (data[offset + i] != (byte)signature[i])
                {
                    return false;
                }
            }
            return true;
        }

        private static FileKind DetectText(string path)
        {
            var buffer = new byte[8192];
            int read;
            using (var stream = File.OpenRead(path))
            {
                read = stream.Read(buffer, 0, buffer.Length);
            }
            if (read == 0) return FileKind.Unknown;
            string text;
            if (read >= 2 && buffer[0] == 0xFF && buffer[1] == 0xFE)
            {
                text = Encoding.Unicode.GetString(buffer, 0, read);
            }
            else if (read >= 2 && buffer[0] == 0xFE && buffer[1] == 0xFF)
            {
                text = Encoding.BigEndianUnicode.GetString(buffer, 0, read);
            }
            else
            {
                text = Encoding.UTF8.GetString(buffer, 0, read);
            }
            return TimeTagRegex.IsMatch(text) ? FileKind.LrcText : FileKind.Unknown;
        }
    }
}
