using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace LrcSyncEditor.UI
{
    public sealed class PreviewControl
    {
        private static readonly Regex TimeTokenRegex = new Regex(@"\[\d+:\d{1,2}(?:[.:]\d{1,3})?\]");

        private readonly RichTextBox _textBox;
        private string[] _editorLines = new string[0];
        private double _secondsWithOffset;
        private int _previewCurrentLine = -2;
        private int _sourceSignature;

        public PreviewControl(RichTextBox textBox)
        {
            _textBox = textBox;
        }


        /// <summary>
        /// 餵入最新編輯器行與含 offset 的播放秒數。
        /// </summary>
        public void SetSource(string[] editorLines, double secondsWithOffset)
        {
            _editorLines = editorLines;
            _secondsWithOffset = secondsWithOffset;
        }

        public void Update()
        {
            Update(false);
        }

        public void Update(bool force)
        {
            if (!_textBox.Visible) return;
            int current = CurrentLine();
            int signature = SourceSignature();
            bool sourceChanged = signature != _sourceSignature;
            _sourceSignature = signature;
            if (!force && !sourceChanged && current == _previewCurrentLine) return;
            _previewCurrentLine = current;

            string[] lines = _editorLines;
            var display = new string[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                display[i] = Regex.IsMatch(lines[i], @"^\s*\[[A-Za-z#]+:.*\]\s*$") ? string.Empty : TimeTokenRegex.Replace(lines[i], string.Empty).Trim();
            }
            // 上下補空行，第一行與最後一行也能捲到垂直中間。
            int lineHeight = Math.Max(1, (int)Math.Ceiling(_textBox.Font.GetHeight()) + 2);
            int pad = Math.Max(1, _textBox.ClientSize.Height / lineHeight / 2);
            string padding = new string('\n', pad);
            string text = padding + string.Join("\n", display) + padding;
            if (_textBox.Text.Replace("\r\n", "\n") != text)
            {
                _textBox.Text = text;
            }
            _textBox.SelectAll();
            _textBox.SelectionAlignment = HorizontalAlignment.Center;
            _textBox.SelectionColor = Color.Black;
            if (current >= 0 && current < display.Length)
            {
                int start = pad;
                for (int i = 0; i < current; i++)
                {
                    start += display[i].Length + 1;
                }
                _textBox.Select(start, display[current].Length);
                _textBox.SelectionColor = SystemColors.Highlight;
                _textBox.Select(start, 0);
                CenterLine(pad + current);
            }
            else
            {
                _textBox.Select(0, 0);
            }
        }

        private int SourceSignature()
        {
            unchecked
            {
                int hash = _editorLines.Length;
                foreach (string line in _editorLines)
                {
                    hash = hash * 31 + (line == null ? 0 : line.GetHashCode());
                }
                return hash;
            }
        }

        private int CurrentLine()
        {
            double seconds = _secondsWithOffset;
            string[] lines = _editorLines;
            int current = -1;
            double best = -1.0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (TryParseLineTime(lines[i], out double time) && time <= seconds && time >= best)
                {
                    best = time;
                    current = i;
                }
            }
            return current;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);


        /// <summary>
        /// 把預覽目前行捲到垂直中間 (EM_LINESCROLL)，不論該行有沒有時間碼，靠近頭尾時捲到極限為止。
        /// </summary>
        private void CenterLine(int line)
        {
            const int EM_GETFIRSTVISIBLELINE = 0x00CE;
            const int EM_LINESCROLL = 0x00B6;
            int lineHeight = Math.Max(1, (int)Math.Ceiling(_textBox.Font.GetHeight()) + 2);
            int visibleLines = Math.Max(1, _textBox.ClientSize.Height / lineHeight);
            int firstVisible = (int)SendMessage(_textBox.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
            int delta = line - firstVisible - visibleLines / 2;
            if (delta != 0)
            {
                SendMessage(_textBox.Handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)delta);
            }
        }

        private static bool TryParseLineTime(string line, out double seconds)
        {
            seconds = 0.0;
            Match match = Regex.Match(line ?? string.Empty, @"\[(\d+):(\d{1,2})(?:[.:](\d{1,3}))?\]");
            if (!match.Success) return false;
            seconds = int.Parse(match.Groups[1].Value) * 60.0 + int.Parse(match.Groups[2].Value);
            if (match.Groups[3].Success)
            {
                string fraction = match.Groups[3].Value.PadRight(3, '0');
                seconds += int.Parse(fraction) / 1000.0;
            }
            return true;
        }
    }
}
