using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace LrcSyncEditor.UI
{
    public sealed class FilePair
    {
        public string Audio;
        public string Lrc;
    }

    public sealed class Settings
    {
        private readonly string _path;
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _recentItems = new List<string>();
        private readonly List<FilePair> _pairs = new List<FilePair>();

        public Settings(string path)
        {
            _path = path;
        }

        /// <summary>最近使用的項目 (最新在最前)。</summary>
        public List<string> RecentItems
        {
            get { return _recentItems; }
        }

        /// <summary>音訊↔LRC 配對 (最新在最前，最多 10 對)。</summary>
        public List<FilePair> Pairs
        {
            get { return _pairs; }
        }

        public string FindLrcForAudio(string audioPath)
        {
            foreach (FilePair pair in _pairs)
            {
                if (string.Equals(pair.Audio, audioPath, StringComparison.OrdinalIgnoreCase))
                {
                    return pair.Lrc;
                }
            }
            return null;
        }

        public string FindAudioForLrc(string lrcPath)
        {
            foreach (FilePair pair in _pairs)
            {
                if (string.Equals(pair.Lrc, lrcPath, StringComparison.OrdinalIgnoreCase))
                {
                    return pair.Audio;
                }
            }
            return null;
        }


        public void RememberPair(string audioPath, string lrcPath)
        {
            if (string.IsNullOrEmpty(audioPath) || string.IsNullOrEmpty(lrcPath)) return;
            _pairs.RemoveAll(pair => string.Equals(pair.Audio, audioPath, StringComparison.OrdinalIgnoreCase) || string.Equals(pair.Lrc, lrcPath, StringComparison.OrdinalIgnoreCase));
            _pairs.Insert(0, new FilePair
            {
                Audio = audioPath,
                Lrc = lrcPath
            });
            while (_pairs.Count > 10)
            {
                _pairs.RemoveAt(_pairs.Count - 1);
            }
        }

        public void RemovePairForAudio(string audioPath)
        {
            _pairs.RemoveAll(pair => string.Equals(pair.Audio, audioPath, StringComparison.OrdinalIgnoreCase));
        }

        public void RemovePairForLrc(string lrcPath)
        {
            _pairs.RemoveAll(pair => string.Equals(pair.Lrc, lrcPath, StringComparison.OrdinalIgnoreCase));
        }

        public bool Contains(string key)
        {
            return _values.ContainsKey(key);
        }

        public string GetString(string key, string defaultValue)
        {
            return _values.TryGetValue(key, out string value) ? value : defaultValue;
        }

        public bool GetBool(string key, bool defaultValue)
        {
            if (!_values.TryGetValue(key, out string value))
            {
                return defaultValue;
            }
            return value != "0";
        }

        public int GetInt(string key, int defaultValue)
        {
            return _values.TryGetValue(key, out string value) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : defaultValue;
        }

        public double GetDouble(string key, double defaultValue)
        {
            return _values.TryGetValue(key, out string value) && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : defaultValue;
        }

        public void Set(string key, string value)
        {
            _values[key] = value ?? string.Empty;
        }

        public void Set(string key, bool value)
        {
            _values[key] = value ? "1" : "0";
        }

        public void Set(string key, int value)
        {
            _values[key] = value.ToString(CultureInfo.InvariantCulture);
        }

        public void Set(string key, double value, string format)
        {
            _values[key] = value.ToString(format, CultureInfo.InvariantCulture);
        }


        /// <summary>載入時 INI 檔案是否存在，不存在表示第一次執行。</summary>
        public bool FileExisted { get; private set; }

        public void Load()
        {
            FileExisted = File.Exists(_path);
            _values.Clear();
            _recentItems.Clear();
            _pairs.Clear();
            var pairAudio = new Dictionary<int, string>();
            var pairLrc = new Dictionary<int, string>();
            try
            {
                if (!File.Exists(_path)) return;
                foreach (string line in File.ReadAllLines(_path))
                {
                    string trimmed = line.Trim();
                    int equals = trimmed.IndexOf('=');
                    if (equals <= 0) continue;
                    string key = trimmed.Substring(0, equals);
                    string value = trimmed.Substring(equals + 1);
                    bool isPairAudio = TryParsePairKey(key, "Audio", out int pairIndex);
                    bool isPairLrc = !isPairAudio && TryParsePairKey(key, "Lrc", out pairIndex);
                    if (isPairAudio)
                    {
                        if (value.Length > 0) pairAudio[pairIndex] = value;
                    }
                    else if (isPairLrc)
                    {
                        if (value.Length > 0) pairLrc[pairIndex] = value;
                    }
                    else if (key.StartsWith("Recent", StringComparison.OrdinalIgnoreCase) && key.Length > 6)
                    {
                        if (value.Length > 0 && !_recentItems.Contains(value))
                        {
                            _recentItems.Add(value);
                        }
                    }
                    else
                    {
                        _values[key] = value;
                    }
                }
                for (int i = 1; i <= 10; i++)
                {
                    if (pairAudio.TryGetValue(i, out string audio) && pairLrc.TryGetValue(i, out string lrc))
                    {
                        _pairs.Add(new FilePair
                        {
                            Audio = audio,
                            Lrc = lrc
                        });
                    }
                }
            }
            catch
            {
                // ini 讀不到就用預設值，不影響編輯。
            }
        }

        private static bool TryParsePairKey(string key, string suffix, out int index)
        {
            index = 0;
            if (!key.StartsWith("Pair", StringComparison.OrdinalIgnoreCase) || !key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            string number = key.Substring(4, key.Length - 4 - suffix.Length);
            return int.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out index) && index >= 1 && index <= 10;
        }

        /// <summary>
        /// 依固定鍵序寫回 ini，含最近使用的項目。
        /// </summary>
        public void Save(IList<string> keyOrder)
        {
            try
            {
                var builder = new StringBuilder();
                builder.Append("[Layout]");
                foreach (string key in keyOrder)
                {
                    if (_values.TryGetValue(key, out string value))
                    {
                        builder.Append("\r\n").Append(key).Append("=").Append(value);
                    }
                }
                for (int i = 0; i < _recentItems.Count; i++)
                {
                    builder.Append("\r\nRecent").Append(i + 1).Append("=").Append(_recentItems[i]);
                }
                for (int i = 0; i < _pairs.Count; i++)
                {
                    builder.Append("\r\nPair").Append(i + 1).Append("Audio=").Append(_pairs[i].Audio);
                    builder.Append("\r\nPair").Append(i + 1).Append("Lrc=").Append(_pairs[i].Lrc);
                }
                builder.Append("\r\n");
                File.WriteAllText(_path, builder.ToString());
            }
            catch
            {
                // ini 寫不到就放棄記住設定，不影響編輯。
            }
        }
    }
}
