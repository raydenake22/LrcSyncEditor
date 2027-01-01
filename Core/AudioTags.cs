using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LrcSyncEditor.Core
{
    /// <summary>
    /// 音訊檔案標籤讀取: FLAC Vorbis Comment, MP3 ID3v2, WAV LIST INFO。只讀標頭區，不解碼音訊。傳回正規化鍵名對應值，讀不到傳回空字典。
    /// </summary>
    public static class AudioTags
    {
        public static Dictionary<string, string> Read(string path)
        {
            var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (path == null) return tags;
            try
            {
                using (var stream = File.OpenRead(path))
                {
                    byte[] head = new byte[12];
                    int read = stream.Read(head, 0, head.Length);
                    if (read < 4) return tags;
                    stream.Position = 0;
                    if (head[0] == 'f' && head[1] == 'L' && head[2] == 'a' && head[3] == 'C')
                    {
                        ReadFlac(stream, tags);
                    }
                    else if (head[0] == 'I' && head[1] == 'D' && head[2] == '3')
                    {
                        ReadId3(stream, tags);
                    }
                    else if (head[0] == 'R' && head[1] == 'I' && head[2] == 'F' && head[3] == 'F')
                    {
                        ReadWavInfo(stream, tags);
                    }
                }
            }
            catch
            {
                // 標籤讀取失敗傳回已讀到的部分。
            }
            return tags;
        }

        private static void Put(Dictionary<string, string> tags, string key, string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            value = value.Trim().TrimEnd('\0').Trim();
            if (value.Length == 0 || tags.ContainsKey(key)) return;
            tags[key] = value;
        }

        ////////////////////////////// FLAC Vorbis Comment //////////////////////////////

        private static void ReadFlac(Stream stream, Dictionary<string, string> tags)
        {
            stream.Position = 4;
            var header = new byte[4];
            while (stream.Read(header, 0, 4) == 4)
            {
                bool last = (header[0] & 0x80) != 0;
                int type = header[0] & 0x7F;
                int length = (header[1] << 16) | (header[2] << 8) | header[3];
                if (length < 0 || length > 64 * 1024 * 1024) return;
                if (type == 4)
                {
                    var block = new byte[length];
                    if (stream.Read(block, 0, length) != length) return;
                    ParseVorbisComment(block, tags);
                    return;
                }
                stream.Seek(length, SeekOrigin.Current);
                if (last) return;
            }
        }

        private static void ParseVorbisComment(byte[] block,
            Dictionary<string, string> tags)
        {
            int pos = 0;
            int vendorLength = ReadInt32Le(block, ref pos);
            if (vendorLength < 0) return;
            pos += vendorLength;
            int count = ReadInt32Le(block, ref pos);
            if (count < 0 || count > 10000) return;
            for (int i = 0; i < count; i++)
            {
                int length = ReadInt32Le(block, ref pos);
                if (length <= 0 || pos + length > block.Length) return;
                string entry = Encoding.UTF8.GetString(block, pos, length);
                pos += length;
                int equals = entry.IndexOf('=');
                if (equals <= 0) continue;
                string key = entry.Substring(0, equals).Trim().ToUpperInvariant();
                string value = entry.Substring(equals + 1);
                switch (key)
                {
                    case "TITLE": Put(tags, "title", value); break;
                    case "ARTIST": Put(tags, "artist", value); break;
                    case "ALBUM": Put(tags, "album", value); break;
                    case "ALBUMARTIST":
                    case "ALBUM ARTIST": Put(tags, "album_artist", value); break;
                    case "DATE":
                    case "YEAR": Put(tags, "year", value); break;
                    case "TRACKNUMBER": Put(tags, "track", value); break;
                    case "DISCNUMBER": Put(tags, "disc", value); break;
                    case "GENRE": Put(tags, "genre", value); break;
                    case "COMPOSER": Put(tags, "composer", value); break;
                    case "LYRICIST": Put(tags, "lyricist", value); break;
                    case "ISRC": Put(tags, "isrc", value); break;
                    case "COMMENT":
                    case "DESCRIPTION": Put(tags, "comment", value); break;
                    default:
                        if (key.StartsWith("LRC_"))
                        {
                            Put(tags, key.ToLowerInvariant(), value);
                        }
                        break;
                }
            }
        }

        private static int ReadInt32Le(byte[] data, ref int pos)
        {
            if (pos + 4 > data.Length) return -1;
            int value = data[pos] | (data[pos + 1] << 8) | (data[pos + 2] << 16) | (data[pos + 3] << 24);
            pos += 4;
            return value;
        }

        ////////////////////////////// MP3 ID3v2 //////////////////////////////

        private static void ReadId3(Stream stream, Dictionary<string, string> tags)
        {
            var header = new byte[10];
            if (stream.Read(header, 0, 10) != 10) return;
            int major = header[3];
            int size = (header[6] & 0x7F) << 21 | (header[7] & 0x7F) << 14 | (header[8] & 0x7F) << 7 | (header[9] & 0x7F);
            if (size <= 0 || size > 64 * 1024 * 1024) return;
            var block = new byte[size];
            if (stream.Read(block, 0, size) != size) return;
            int pos = 0;
            while (pos + 10 <= block.Length)
            {
                string id = Encoding.ASCII.GetString(block, pos, 4);
                if (id[0] == '\0') break;
                int frameSize;
                if (major >= 4)
                {
                    frameSize = (block[pos + 4] & 0x7F) << 21 | (block[pos + 5] & 0x7F) << 14 | (block[pos + 6] & 0x7F) << 7 | (block[pos + 7] & 0x7F);
                }
                else
                {
                    frameSize = (block[pos + 4] << 24) | (block[pos + 5] << 16) | (block[pos + 6] << 8) | block[pos + 7];
                }
                pos += 10;
                if (frameSize <= 0 || pos + frameSize > block.Length)
                {
                    break;
                }
                if (id[0] == 'T' && id != "TXXX")
                {
                    string value = DecodeId3Text(block, pos, frameSize);
                    switch (id)
                    {
                        case "TIT2": Put(tags, "title", value); break;
                        case "TPE1": Put(tags, "artist", value); break;
                        case "TPE2": Put(tags, "album_artist", value); break;
                        case "TALB": Put(tags, "album", value); break;
                        case "TYER":
                        case "TDRC":
                        case "TDOR": Put(tags, "year", value); break;
                        case "TRCK": Put(tags, "track", value); break;
                        case "TPOS": Put(tags, "disc", value); break;
                        case "TCON": Put(tags, "genre", value); break;
                        case "TCOM": Put(tags, "composer", value); break;
                        case "TEXT": Put(tags, "lyricist", value); break;
                        case "TSRC": Put(tags, "isrc", value); break;
                    }
                }
                pos += frameSize;
            }
        }

        private static string DecodeId3Text(byte[] block, int pos, int length)
        {
            if (length <= 1) return string.Empty;
            int encoding = block[pos];
            int start = pos + 1;
            int count = length - 1;
            string value;
            switch (encoding)
            {
                case 1:
                    value = Encoding.Unicode.GetString(block, start, count);
                    break;
                case 2:
                    value = Encoding.BigEndianUnicode.GetString(block, start, count);
                    break;
                case 3:
                    value = Encoding.UTF8.GetString(block, start, count);
                    break;
                default:
                    value = Encoding.GetEncoding(28591).GetString(block, start, count);
                    break;
            }
            int nul = value.IndexOf('\0');
            if (nul >= 0) value = value.Substring(0, nul);
            return value.Trim('\uFEFF', ' ', '\0');
        }

        ////////////////////////////// WAV LIST INFO //////////////////////////////

        private static void ReadWavInfo(Stream stream, Dictionary<string, string> tags)
        {
            stream.Position = 12;
            var header = new byte[8];
            while (stream.Read(header, 0, 8) == 8)
            {
                string id = Encoding.ASCII.GetString(header, 0, 4);
                int size = header[4] | (header[5] << 8) | (header[6] << 16) | (header[7] << 24);
                if (size < 0 || size > 64 * 1024 * 1024) return;
                if (id == "LIST" && size >= 4)
                {
                    var block = new byte[size];
                    if (stream.Read(block, 0, size) != size) return;
                    if (Encoding.ASCII.GetString(block, 0, 4) == "INFO")
                    {
                        ParseWavInfo(block, tags);
                    }
                    return;
                }
                stream.Seek(size + (size & 1), SeekOrigin.Current);
            }
        }

        private static void ParseWavInfo(byte[] block, Dictionary<string, string> tags)
        {
            int pos = 4;
            while (pos + 8 <= block.Length)
            {
                string id = Encoding.ASCII.GetString(block, pos, 4);
                int size = block[pos + 4] | (block[pos + 5] << 8) | (block[pos + 6] << 16) | (block[pos + 7] << 24);
                pos += 8;
                if (size < 0 || pos + size > block.Length) return;
                string value = Encoding.UTF8.GetString(block, pos, size).TrimEnd('\0', ' ');
                switch (id)
                {
                    case "INAM": Put(tags, "title", value); break;
                    case "IART": Put(tags, "artist", value); break;
                    case "IPRD": Put(tags, "album", value); break;
                    case "ICRD": Put(tags, "year", value); break;
                    case "ITRK": Put(tags, "track", value); break;
                    case "IGNR": Put(tags, "genre", value); break;
                    case "ICMT": Put(tags, "comment", value); break;
                }
                pos += size + (size & 1);
            }
        }
    }
}
