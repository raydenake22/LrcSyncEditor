using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace LrcSyncEditor.Core
{
    /// <summary>
    /// 一行歌詞在時間軸上的一個條狀物。LRC 一行可含多個時間碼，每個時間碼對應一個 <see cref="LyricClip"/>，但共用同一份文字。
    /// </summary>
    public sealed class LyricClip
    {
        public int LineIndex;
        public int TokenIndex;
        public string Text = string.Empty;
        public double OriginalTime;
        public double Time;
        /// <summary>自動對齊後移動的毫秒數，null 表示尚未對齊或已手動改過。</summary>
        public double? DeltaMs;
        /// <summary>偏移過大或信心度低，需要人工檢查。</summary>
        public bool NeedsReview;

        public bool IsEmpty
        {
            get { return string.IsNullOrWhiteSpace(Text); }
        }
    }

    /// <summary>
    /// 直接操作 LRC 檔案的文件模型。解析時保留每一行的原始內容，儲存時只改寫被動過的時間碼，
    /// </summary>
    public sealed class LrcDocument
    {
        private static readonly Regex TimeTokenRegex = new Regex(@"\[(\d+):(\d{1,2})(?:[.:](\d{1,3}))?\]", RegexOptions.Compiled);
        private static readonly Regex VersionSuffixRegex = new Regex(@"\.(\d{2,})$", RegexOptions.Compiled);

        // 標籤行 [ti:...], [ar:...], [offset:0] 等冒號前不是數字。
        private static readonly Regex MetadataLineRegex = new Regex(@"^\s*\[(?!\d+:)[A-Za-z#][^\]]*:[^\]]*\]\s*$", RegexOptions.Compiled);

        private string[] _rawLines = new string[0];
        private Encoding _encoding = new UTF8Encoding(true);
        private string _newLine = "\r\n";

        public string FilePath { get; private set; }
        public List<LyricClip> Clips { get; private set; }

        private LrcDocument()
        {
            Clips = new List<LyricClip>();
        }

        public static LrcDocument CreateNew()
        {
            return new LrcDocument();
        }

        public static LrcDocument Load(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            string text = Decode(bytes, out Encoding encoding);

            var doc = new LrcDocument
            {
                FilePath = path,
                _encoding = encoding,
                _newLine = text.Contains("\r\n") ? "\r\n" : "\n",
                _rawLines = SortLines(ExpandLines(text.Replace("\r\n", "\n").Split('\n')))
            };
            doc.Clips = ParseClips(doc._rawLines);
            return doc;
        }


        public string GetText()
        {
            // 顯示用展開版逐行一個時間碼，換行固定 CRLF，WinForms TextBox 只支援 CRLF 換行。
            return BuildContent(false).Replace("\r\n", "\n").Replace("\n", "\r\n");
        }

        /// <summary>
        /// 以文字編輯區全文取代文件內容並重新解析歌詞片段。
        /// </summary>
        public void ReplaceText(string text)
        {
            if (text == null) text = string.Empty;
            _rawLines = SortLines(ExpandLines(text.Replace("\r\n", "\n").Split('\n')));
            Clips = ParseClips(_rawLines);
        }

        private static string[] ExpandLines(string[] rawLines)
        {
            var expanded = new List<string>();
            foreach (string line in rawLines)
            {
                MatchCollection matches = TimeTokenRegex.Matches(line);
                if (matches.Count < 2)
                {
                    expanded.Add(line);
                    continue;
                }
                string lyricText = TimeTokenRegex.Replace(line, string.Empty);
                foreach (Match match in matches)
                {
                    expanded.Add(match.Value + lyricText);
                }
            }
            return expanded.ToArray();
        }

        private sealed class LineBlock
        {
            public double Time;
            public int Index;
            public readonly List<string> Lines = new List<string>();
        }

        private static string[] SortLines(string[] rawLines)
        {
            var metadata = new List<string>();
            var header = new List<string>();
            var blocks = new List<LineBlock>();
            LineBlock current = null;

            int count = rawLines.Length;
            bool trailingEmpty = count > 1 && rawLines[count - 1].Length == 0;
            int limit = trailingEmpty ? count - 1 : count;

            for (int i = 0; i < limit; i++)
            {
                string line = rawLines[i];
                Match match = TimeTokenRegex.Match(line);
                if (match.Success)
                {
                    current = new LineBlock
                    {
                        Time = ParseToken(match),
                        Index = i
                    };
                    current.Lines.Add(line);
                    blocks.Add(current);
                }
                else if (MetadataLineRegex.IsMatch(line))
                {
                    metadata.Add(line);
                }
                else if (current != null)
                {
                    current.Lines.Add(line);
                }
                else
                {
                    header.Add(line);
                }
            }

            blocks.Sort((a, b) =>
            {
                int byTime = a.Time.CompareTo(b.Time);
                return byTime != 0 ? byTime : a.Index.CompareTo(b.Index);
            });

            var sorted = new List<string>(count);
            sorted.AddRange(metadata);
            sorted.AddRange(header);
            foreach (LineBlock block in blocks)
            {
                sorted.AddRange(block.Lines);
            }
            if (trailingEmpty)
            {
                sorted.Add(string.Empty);
            }
            return sorted.ToArray();
        }

        private static List<LyricClip> ParseClips(string[] rawLines)
        {
            var clips = new List<LyricClip>();
            for (int i = 0; i < rawLines.Length; i++)
            {
                string line = rawLines[i];
                MatchCollection matches = TimeTokenRegex.Matches(line);
                if (matches.Count == 0)
                {
                    continue;
                }

                string lyricText = TimeTokenRegex.Replace(line, string.Empty);
                for (int t = 0; t < matches.Count; t++)
                {
                    double seconds = ParseToken(matches[t]);
                    clips.Add(new LyricClip
                    {
                        LineIndex = i,
                        TokenIndex = t,
                        Text = lyricText,
                        OriginalTime = seconds,
                        Time = seconds
                    });
                }
            }

            clips.Sort((a, b) =>
            {
                int byTime = a.Time.CompareTo(b.Time);
                if (byTime != 0) return byTime;
                int byLine = a.LineIndex.CompareTo(b.LineIndex);
                return byLine != 0 ? byLine : a.TokenIndex.CompareTo(b.TokenIndex);
            });
            return clips;
        }

        private static string Decode(byte[] bytes, out Encoding encoding)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                encoding = new UTF8Encoding(true);
                return encoding.GetString(bytes, 3, bytes.Length - 3);
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                encoding = Encoding.Unicode;
                return encoding.GetString(bytes, 2, bytes.Length - 2);
            }

            // 先試嚴格 UTF-8，失敗時嘗試 CP950。
            try
            {
                var strict = new UTF8Encoding(false, true);
                string text = strict.GetString(bytes);
                encoding = new UTF8Encoding(true);
                return text;
            }
            catch (DecoderFallbackException)
            {
                encoding = Encoding.GetEncoding(950);
                return encoding.GetString(bytes);
            }
        }

        private static double ParseToken(Match match)
        {
            int minutes = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            int seconds = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            double fraction = 0.0;
            if (match.Groups[3].Success)
            {
                string digits = match.Groups[3].Value;
                fraction = int.Parse(digits, CultureInfo.InvariantCulture) / Math.Pow(10, digits.Length);
            }
            return minutes * 60.0 + seconds + fraction;
        }

        public static string FormatToken(double seconds)
        {
            if (seconds < 0) seconds = 0;
            int totalMs = (int)Math.Round(seconds * 1000.0);
            int minutes = totalMs / 60000;
            int rest = totalMs % 60000;
            return string.Format(CultureInfo.InvariantCulture, "[{0:00}:{1:00}.{2:000}]", minutes, rest / 1000, rest % 1000);
        }

        public static string FormatTime(double seconds)
        {
            if (seconds < 0) seconds = 0;
            int totalMs = (int)Math.Round(seconds * 1000.0);
            int minutes = totalMs / 60000;
            int rest = totalMs % 60000;
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}.{2:000}", minutes, rest / 1000, rest % 1000);
        }

        public static bool TryParseUserTime(string input, double currentSeconds, out double result)
        {
            result = currentSeconds;
            if (string.IsNullOrWhiteSpace(input)) return false;
            input = input.Trim();

            if ((input[0] == '+' || input[0] == '-') && input.IndexOf(':') < 0)
            {
                if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out double ms))
                {
                    result = Math.Max(0.0, currentSeconds + ms / 1000.0);
                    return true;
                }
                return false;
            }

            Match match = Regex.Match(input, @"^(\d+):(\d{1,2})(?:[.:](\d{1,3}))?$");
            if (!match.Success) return false;
            result = ParseToken(match);
            return true;
        }

        public bool IsOriginalVersionFile
        {
            get
            {
                string stem = Path.GetFileNameWithoutExtension(FilePath);
                Match match = VersionSuffixRegex.Match(stem);
                return match.Success && int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) == 0;
            }
        }

        private string FamilyStem
        {
            get
            {
                string stem = Path.GetFileNameWithoutExtension(FilePath);
                Match match = VersionSuffixRegex.Match(stem);
                return match.Success ? stem.Substring(0, match.Index) : stem;
            }
        }

        private string VersionPath(int version)
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(FilePath));
            string name = string.Format(CultureInfo.InvariantCulture, "{0}.{1:00}.lrc", FamilyStem, version);
            return Path.Combine(directory, name);
        }

        private int NextVersionNumber()
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(FilePath));
            string pattern = FamilyStem + ".*.lrc";
            int max = 0;
            foreach (string file in Directory.GetFiles(directory, pattern))
            {
                string stem = Path.GetFileNameWithoutExtension(file);
                Match match = VersionSuffixRegex.Match(stem);
                if (!match.Success) continue;
                if (!string.Equals(stem.Substring(0, match.Index), FamilyStem, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                int version = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                if (version > max) max = version;
            }
            return max + 1;
        }

        /// <summary>
        /// 儲存到工作檔，並產生下一個序號版本。首次儲存前先把磁碟上的原檔複製為 .00.lrc。傳回新產生的序號檔路徑。
        /// </summary>
        public string Save()
        {
            return Save(true);
        }


        public string Save(bool versionBackup)
        {
            if (IsOriginalVersionFile)
            {
                throw new InvalidOperationException(Strings.T("ErrorCannotOverwriteOriginalVersion0File"));
            }

            if (versionBackup)
            {
                string originalPath = VersionPath(0);
                if (!File.Exists(originalPath) && File.Exists(FilePath))
                {
                    File.Copy(FilePath, originalPath, false);
                }
            }

            string content = BuildContent();
            File.WriteAllText(FilePath, content, _encoding);

            if (!versionBackup) return FilePath;
            string versionPath = VersionPath(NextVersionNumber());
            File.Copy(FilePath, versionPath, false);
            return versionPath;
        }

        /// <summary>
        /// 第一次儲存寫入指定路徑並記住，不產生序號版本，之後的儲存以 Save 維護版本。
        /// </summary>
        public string SaveToNewFile(string path)
        {
            FilePath = path;
            File.WriteAllText(path, BuildContent(), _encoding);
            return path;
        }

        private string BuildContent()
        {
            return BuildContent(true);
        }

        private string BuildContent(bool compress)
        {
            // 每行要改寫的時間碼，依 TokenIndex 排序後逐個取代。
            var byLine = new Dictionary<int, List<LyricClip>>();
            foreach (LyricClip clip in Clips)
            {
                if (!byLine.TryGetValue(clip.LineIndex, out List<LyricClip> list))
                {
                    list = new List<LyricClip>();
                    byLine[clip.LineIndex] = list;
                }
                list.Add(clip);
            }

            var outputLines = new List<string>();
            for (int i = 0; i < _rawLines.Length; i++)
            {
                string line = _rawLines[i];
                if (byLine.TryGetValue(i, out List<LyricClip> clips))
                {
                    clips.Sort((a, b) => a.TokenIndex.CompareTo(b.TokenIndex));
                    int index = 0;
                    line = TimeTokenRegex.Replace(line, match =>
                    {
                        if (index >= clips.Count) return match.Value;
                        return FormatToken(clips[index++].Time);
                    });
                }
                outputLines.Add(line);
            }
            bool hasContent = false;
            foreach (string line in outputLines)
            {
                if (!string.IsNullOrWhiteSpace(line))
                {
                    hasContent = true;
                    break;
                }
            }
            if (!hasContent) return string.Empty;
            if (!compress)
            {
                List<string> display = AddSignatureAndBlankLine(outputLines);
                AlignLineIndexes(display);
                return string.Join(_newLine, display);
            }
            return string.Join(_newLine, AddSignatureAndBlankLine(CompressRepeatedLines(outputLines)));
        }

        public static string SignatureBy { get; set; }
        public static string SignatureRe { get; set; }
        public static string SignatureVe { get; set; }

        private void AlignLineIndexes(List<string> displayLines)
        {
            var ordered = new List<LyricClip>(Clips);
            ordered.Sort((a, b) =>
            {
                int byLine = a.LineIndex.CompareTo(b.LineIndex);
                return byLine != 0 ? byLine : a.TokenIndex.CompareTo(b.TokenIndex);
            });
            int clipIndex = 0;
            for (int i = 0; i < displayLines.Count && clipIndex < ordered.Count; i++)
            {
                int tokens = TimeTokenRegex.Matches(displayLines[i]).Count;
                for (int t = 0; t < tokens && clipIndex < ordered.Count; t++)
                {
                    ordered[clipIndex].LineIndex = i;
                    ordered[clipIndex].TokenIndex = t;
                    clipIndex++;
                }
            }
            _rawLines = displayLines.ToArray();
        }

        private static List<string> AddSignatureAndBlankLine(
            List<string> lines)
        {
            var signature = new Dictionary<string, string>();
            var removeKeys = new HashSet<string>();
            if (!string.IsNullOrWhiteSpace(SignatureBy))
            {
                signature["by"] = SignatureBy.Trim();
            }
            if (SignatureRe != null)
            {
                if (string.IsNullOrWhiteSpace(SignatureRe))
                {
                    removeKeys.Add("re");
                }
                else
                {
                    signature["re"] = SignatureRe.Trim();
                }
            }
            if (SignatureVe != null)
            {
                if (string.IsNullOrWhiteSpace(SignatureVe))
                {
                    removeKeys.Add("ve");
                }
                else
                {
                    signature["ve"] = SignatureVe.Trim();
                }
            }
            var output = new List<string>();
            var seen = new HashSet<string>();
            int i = 0;

            // 開頭標籤區，連續的 [英文字母:值] 行。
            for (; i < lines.Count; i++)
            {
                Match match = Regex.Match(lines[i], @"^\s*\[([A-Za-z#]+):.*\]\s*$");
                if (!match.Success) break;
                string key = match.Groups[1].Value.ToLowerInvariant();
                if (removeKeys.Contains(key)) continue;
                if ((key == "by" || key == "re" || key == "ve") && !signature.ContainsKey(key))
                {
                    output.Add(lines[i]); // 未設定時保留原始標籤不刪除不改寫。
                }
                else if (signature.TryGetValue(key, out string value))
                {
                    if (seen.Contains(key)) continue;
                    seen.Add(key);
                    output.Add("[" + key + ":" + value + "]");
                }
                else
                {
                    output.Add(lines[i]);
                }
            }
            foreach (KeyValuePair<string, string> pair in signature)
            {
                if (!seen.Contains(pair.Key))
                {
                    output.Add("[" + pair.Key + ":" + pair.Value + "]");
                }
            }

            while (i < lines.Count && string.IsNullOrWhiteSpace(lines[i])) // 標籤區與歌詞之間空一行 (略過原有空行避免疊加)。
            {
                i++;
            }
            if (i < lines.Count) output.Add(string.Empty);
            for (; i < lines.Count; i++)
            {
                output.Add(lines[i]);
            }
            return output;
        }


        private static List<string> CompressRepeatedLines(List<string> lines)
        {
            var firstIndexByText = new Dictionary<string, int>();
            var tokensByFirstIndex = new Dictionary<int, List<string>>();
            var remove = new HashSet<int>();
            for (int i = 0; i < lines.Count; i++)
            {
                MatchCollection matches = TimeTokenRegex.Matches(lines[i]);
                if (matches.Count == 0) continue;
                string text = TimeTokenRegex.Replace(lines[i], string.Empty).Trim();
                var tokens = new List<string>();
                foreach (Match match in matches)
                {
                    tokens.Add(match.Value);
                }
                if (!firstIndexByText.TryGetValue(text, out int first))
                {
                    firstIndexByText[text] = i;
                    tokensByFirstIndex[i] = tokens;
                }
                else
                {
                    tokensByFirstIndex[first].AddRange(tokens);
                    remove.Add(i);
                }
            }
            var output = new List<string>();
            for (int i = 0; i < lines.Count; i++)
            {
                if (remove.Contains(i)) continue;
                if (tokensByFirstIndex.TryGetValue(i, out List<string> tokens) && tokens.Count > 1)
                {
                    string text = TimeTokenRegex.Replace(lines[i], string.Empty).Trim();
                    output.Add(string.Concat(tokens) + (text.Length > 0 ? text : " "));
                }
                else
                {
                    output.Add(lines[i]);
                }
            }
            return output;
        }
    }
}
