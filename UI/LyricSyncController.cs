using LrcSyncEditor.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace LrcSyncEditor.UI
{
    public sealed class LyricSyncController
    {
        /// <summary>
        /// 主表單提供的環境與回呼。
        /// </summary>
        public sealed class Host
        {
            public Func<LrcDocument> GetDocument;
            public Action<LrcDocument> SetDocument;
            public TimelineControl Timeline;
            public Func<double> GetPlaybackSeconds;
            public Func<bool> GetAutoSnap;
            public Func<int> GetAlignMode;
            public Func<double> GetSnapToleranceMs;
            public Func<double> GetEmptyEndThreshold;
            public Func<double> GetNearestRangeMs;
            public Func<float[]> GetVocalCurve;
            public Func<double> GetCurveReadySeconds;
            public Func<LyricClip, double, double> ClampClipTime;
            public Func<Snapshot> CaptureSnapshot;
            public Action<Snapshot> RecordUndo;
            public Action PushUndo;
            public Action<bool> SetDirty;
            public Action<string> SetStatus;
            public Action UpdateTitle;
            public Action<LyricClip> OnClipSelected;

            public LrcDocument Document
            {
                get { return GetDocument(); }
                set { SetDocument(value); }
            }

            public double PlaybackSeconds
            {
                get { return GetPlaybackSeconds(); }
            }

            public bool AutoSnap { get { return GetAutoSnap(); } }
            public int AlignMode { get { return GetAlignMode(); } }
            public double SnapToleranceMs
            {
                get { return GetSnapToleranceMs(); }
            }
            public double EmptyEndThreshold
            {
                get { return GetEmptyEndThreshold(); }
            }
            public double NearestRangeMs
            {
                get { return GetNearestRangeMs(); }
            }
            public float[] VocalCurve
            {
                get { return GetVocalCurve(); }
            }
            public double CurveReadySeconds
            {
                get { return GetCurveReadySeconds(); }
            }
        }

        private static readonly Regex TimeTokenRegex = new Regex(@"\[\d+:\d{1,2}(?:[.:]\d{1,3})?\]");

        private readonly TextBox _editor;
        private readonly Host _host;
        private bool _updatingText;
        private bool _syncingSelection;

        /// <summary>文字區是否有未套用的修改。</summary>
        public bool IsDirty { get; set; }

        public LyricSyncController(TextBox editor, Host host)
        {
            _editor = editor;
            _host = host;
        }

        /// <summary>
        /// 程式設定文字區全文，不觸發未套用旗標。
        /// </summary>
        public void SetEditorText(string text)
        {
            _updatingText = true;
            try
            {
                _editor.Text = text;
            }
            finally
            {
                _updatingText = false;
            }
        }

        private sealed class PendingSnap
        {
            public int LineIndex;
            public double OriginalSeconds;
            public bool IsEmptyLine;
        }

        private readonly List<PendingSnap> _pendingSnaps =
            new List<PendingSnap>();

        public void RefreshLyricEditorText(bool force)
        {
            if (IsDirty && !force) return;
            _updatingText = true;
            try
            {
                _editor.Text = _host.Document == null ? string.Empty : _host.Document.GetText();
            }
            finally
            {
                _updatingText = false;
            }
            IsDirty = false;
            SelectLyricEditorLine(_host.Timeline.SelectedClip);
        }


        public void UpdateLyricEditorToken(LyricClip clip)
        {
            if (clip == null) return;
            string[] lines = _editor.Lines;
            if (clip.LineIndex < 0 || clip.LineIndex >= lines.Length) return;
            string line = lines[clip.LineIndex];
            MatchCollection matches = TimeTokenRegex.Matches(line);
            if (clip.TokenIndex < 0 || clip.TokenIndex >= matches.Count) return;
            Match match = matches[clip.TokenIndex];
            string token = LrcDocument.FormatToken(clip.Time);
            if (match.Value == token) return;
            if (IsDirty && TimeTokenRegex.Replace(line, string.Empty) != clip.Text) return;
            int lineStart = _editor.GetFirstCharIndexFromLine(clip.LineIndex);
            if (lineStart < 0) return;
            int replaceStart = lineStart + match.Index;
            int selectionStart = _editor.SelectionStart;
            int selectionLength = _editor.SelectionLength;
            int delta = token.Length - match.Length;
            _updatingText = true;
            try
            {
                _editor.Select(replaceStart, match.Length);
                _editor.SelectedText = token;
            }
            finally
            {
                _updatingText = false;
            }

            if (selectionStart == lineStart && selectionLength == line.Length)
            {
                _editor.Select(lineStart, line.Length + delta);
            }
            else
            {
                int newStart = selectionStart;
                if (selectionStart >= replaceStart + match.Length)
                {
                    newStart += delta;
                }
                else if (selectionStart > replaceStart)
                {
                    newStart = replaceStart;
                }
                int newLength = selectionLength;
                if (selectionStart < replaceStart && selectionStart + selectionLength > replaceStart + match.Length)
                {
                    newLength += delta;
                }
                int maxLength = _editor.TextLength - newStart;
                _editor.Select(newStart, Math.Max(0, Math.Min(newLength, maxLength)));
            }
        }

        /// <summary>
        /// 全部歌詞片段時間碼即時寫回文字編輯區。
        /// </summary>
        public void UpdateAllLyricEditorTokens()
        {
            if (_host.Document == null) return;
            foreach (LyricClip clip in _host.Document.Clips)
            {
                UpdateLyricEditorToken(clip);
            }
            SelectLyricEditorLine(_host.Timeline.SelectedClip);
        }

        public void RefreshLyricEditorDirtyFlag()
        {
            if (_host.Document == null) return;
            string editor = _editor.Text.Replace("\r\n", "\n");
            string current = _host.Document.GetText().Replace("\r\n", "\n");
            IsDirty = editor != current;
            _host.UpdateTitle();
        }

        public void OnLyricEditorTextChanged(object sender, EventArgs e)
        {
            if (_updatingText) return;
            if (!IsDirty)
            {
                IsDirty = true;
                _host.UpdateTitle();
                _host.SetStatus(Strings.T("StatusLyricTextChangedClickSaveApply"));
            }
        }

        /// <summary>
        /// 上方選取歌詞時，文字區跳到該行並反白整行。
        /// </summary>
        public void SelectLyricEditorLine(LyricClip clip)
        {
            if (_syncingSelection || clip == null) return;
            string[] lines = _editor.Lines;
            if (clip.LineIndex < 0 || clip.LineIndex >= lines.Length) return;
            int start = _editor.GetFirstCharIndexFromLine(clip.LineIndex);
            if (start < 0) return;
            _syncingSelection = true;
            try
            {
                _editor.Select(start, lines[clip.LineIndex].Length);
                _editor.ScrollToCaret();
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        public void HighlightEditorLine(int line, LyricClip fallback)
        {
            string[] lines = _editor.Lines;
            if (line < 0 || line >= lines.Length)
            {
                if (fallback != null)
                {
                    _host.Timeline.SelectedClip = fallback;
                    _host.Timeline.EnsureVisible(fallback.Time);
                    _host.OnClipSelected(fallback);
                }
                return;
            }
            foreach (LyricClip clip in _host.Document.Clips)
            {
                if (clip.LineIndex != line) continue;
                _host.Timeline.SelectedClip = clip;
                _host.Timeline.EnsureVisible(clip.Time);
                _host.OnClipSelected(clip);
                return;
            }
            int start = _editor.GetFirstCharIndexFromLine(line);
            if (start < 0) return;
            _syncingSelection = true;
            try
            {
                _editor.Select(start, lines[line].Length);
                _editor.ScrollToCaret();
            }
            finally
            {
                _syncingSelection = false;
            }
        }

        /// <summary>
        /// 文字區游標移動時，上方歌詞片段選取跟隨同一行。
        /// </summary>
        public void OnLyricEditorCursorMoved()
        {
            if (_syncingSelection || _host.Document == null) return;
            int line = _editor.GetLineFromCharIndex(_editor.SelectionStart);
            foreach (LyricClip clip in _host.Document.Clips)
            {
                if (clip.LineIndex != line) continue;
                if (_host.Timeline.SelectedClip == clip) return;
                _syncingSelection = true;
                try
                {
                    _host.Timeline.SelectedClip = clip;
                    _host.OnClipSelected(clip);
                    _host.Timeline.EnsureVisible(clip.Time);
                }
                finally
                {
                    _syncingSelection = false;
                }
                return;
            }
        }

        public bool ApplyLyricEditorText()
        {
            return ApplyLyricEditorText(true);
        }

        public bool ApplyLyricEditorText(bool recordUndo)
        {
            if (_host.Document == null) _host.Document = LrcDocument.CreateNew();
            string text = _editor.Text;
            string normalized = text.Replace("\r\n", "\n");
            string current = _host.Document.GetText().Replace("\r\n", "\n");
            if (normalized == current)
            {
                IsDirty = false;
                _host.SetStatus(Strings.T("StatusLyricTextHasChanged"));
                return true;
            }

            int cursorLine = _editor.GetLineFromCharIndex(_editor.SelectionStart);
            string[] editorLines = _editor.Lines;
            string cursorText = cursorLine >= 0 && cursorLine < editorLines.Length ? editorLines[cursorLine] : string.Empty;
            if (recordUndo) _host.PushUndo();
            _host.Document.ReplaceText(text);
            _host.Timeline.Clips = _host.Document.Clips;
            IsDirty = false;
            _host.SetDirty(true);

            _host.Timeline.SelectedClip = null;
            RefreshLyricEditorText(true);
            LyricClip selected = FindClipForEditorLine(cursorText);
            if (selected == null && _host.Document.Clips.Count > 0)
            {
                selected = _host.Document.Clips[0];
            }
            _host.Timeline.SelectedClip = selected;
            _host.OnClipSelected(selected);
            _host.Timeline.Invalidate();
            int clipsCount = _host.Document.Clips.Count;
            _host.SetStatus(_host.Document.FilePath == null ? Strings.Format("StatusApplied0LyricLinesSaved", clipsCount) : Strings.Format("StatusApplied0LyricLinesVersionBackup", clipsCount));
            return true;
        }

        /// <summary>
        /// 套用排序後，以套用前游標行的時間碼與歌詞文字找回對應歌詞片段。
        /// </summary>
        private LyricClip FindClipForEditorLine(string editorLine)
        {
            if (string.IsNullOrEmpty(editorLine)) return null;
            Match match = Regex.Match(editorLine, @"\[(\d+):(\d{1,2})(?:[.:](\d{1,3}))?\]");
            if (!match.Success) return null;
            double seconds = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) * 60.0 + int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
            if (match.Groups[3].Success)
            {
                string digits = match.Groups[3].Value;
                seconds += int.Parse(digits, CultureInfo.InvariantCulture) / Math.Pow(10, digits.Length);
            }
            string lyricText = Regex.Replace(editorLine, @"\[\d+:\d{1,2}(?:[.:]\d{1,3})?\]", string.Empty);
            foreach (LyricClip clip in _host.Document.Clips)
            {
                if (Math.Abs(clip.Time - seconds) < 0.0005 && clip.Text == lyricText)
                {
                    return clip;
                }
            }
            // 文字剛改過、與歌詞片段不一致時，退而以時間碼對應。
            foreach (LyricClip clip in _host.Document.Clips)
            {
                if (Math.Abs(clip.Time - seconds) < 0.0005) return clip;
            }
            return null;
        }

        public void SyncSelectedLyricLine()
        {
            if (_host.Document == null) _host.Document = LrcDocument.CreateNew();
            string[] lines = _editor.Lines;
            if (lines.Length == 0) return;
            int line = _editor.GetLineFromCharIndex(_editor.SelectionStart);
            if (line < 0 || line >= lines.Length) return;

            double targetSeconds = _host.PlaybackSeconds;
            string snapInfo = string.Empty;
            LyricClip clip = null;
            foreach (LyricClip candidate in _host.Document.Clips)
            {
                if (candidate.LineIndex == line && candidate.TokenIndex == 0)
                {
                    clip = candidate;
                    break;
                }
            }

            if (clip != null && IsDirty && TimeTokenRegex.Replace(lines[line], string.Empty) != clip.Text)
            {
                clip = null;
            }

            bool isEmptyLine = string.IsNullOrWhiteSpace(TimeTokenRegex.Replace(lines[line], string.Empty));
            if (_host.AutoSnap && isEmptyLine)
            {
                targetSeconds = SnapToVocalEnd(targetSeconds, out snapInfo);
                if (_host.VocalCurve == null || targetSeconds > _host.CurveReadySeconds)
                {
                    QueuePendingSnap(line, targetSeconds, true);
                }
            }
            else if (_host.AutoSnap)
            {
                double originalSeconds = targetSeconds;
                targetSeconds = SnapToMdxRise(targetSeconds, out snapInfo);
                if (_host.VocalCurve == null || originalSeconds > _host.CurveReadySeconds)
                {
                    QueuePendingSnap(line, originalSeconds, false);
                }
            }

            double appliedSeconds = clip != null ? _host.ClampClipTime(clip, targetSeconds) : targetSeconds;
            string token = LrcDocument.FormatToken(appliedSeconds);
            var timeToken = new Regex(@"\[\d+:\d{1,2}(?:[.:]\d{1,3})?\]");
            if (timeToken.IsMatch(lines[line]))
            {
                lines[line] = timeToken.Replace(lines[line], token, 1);
            }
            else if (Regex.IsMatch(lines[line], @"^\s*\[[A-Za-z#]+:.*\]\s*$"))
            {
                _host.SetStatus(Strings.T("StatusCaretTagLineSelectLyricLine"));
                return;
            }
            else if (string.IsNullOrWhiteSpace(lines[line]))
            {
                lines[line] = token + " ";
            }
            else
            {
                lines[line] = token + lines[line];
            }

            Snapshot beforeSync = _host.CaptureSnapshot();
            int lineStart = _editor.GetFirstCharIndexFromLine(line);
            if (lineStart < 0) return;
            int oldLineLength = _editor.Lines[line].Length;
            _updatingText = true;
            try
            {
                _editor.Select(lineStart, oldLineLength);
                _editor.SelectedText = lines[line];
            }
            finally
            {
                _updatingText = false;
            }

            _host.RecordUndo(beforeSync);
            LyricClip nextClip = null;
            if (clip != null)
            {
                clip.Time = appliedSeconds;
                clip.DeltaMs = null;
                clip.NeedsReview = false;
                _host.SetDirty(true);
                _host.Timeline.Invalidate();
                nextClip = clip;
            }
            RefreshLyricEditorDirtyFlag();

            if (clip == null)
            {
                int syncedStart = _editor.GetFirstCharIndexFromLine(line);
                if (syncedStart >= 0)
                {
                    _editor.Select(syncedStart, lines[line].Length);
                }
                ApplyLyricEditorText(false);
                nextClip = _host.Timeline.SelectedClip;
            }

            if (nextClip != null)
            {
                HighlightEditorLine(nextClip.LineIndex + 1, nextClip);
            }

            _host.SetStatus(clip != null ? Strings.Format("StatusSelectedLineSynced01Lyric", LrcDocument.FormatTime(appliedSeconds), snapInfo) : Strings.Format("StatusSelectedLineSynced01Lyric2", LrcDocument.FormatTime(appliedSeconds), snapInfo));
        }

        public void AlignAllToMdxLine()
        {
            AlignToMdxLine(false);
        }


        public void AlignSelectedToMdxLine()
        {
            AlignToMdxLine(true);
        }

        private void AlignToMdxLine(bool selectedOnly)
        {
            if (IsDirty) ApplyLyricEditorText();
            if (_host.Document == null || _host.Document.Clips.Count == 0)
            {
                _host.SetStatus(Strings.T("StatusThereLyricLinesAlign"));
                return;
            }
            if (_host.VocalCurve == null || _host.VocalCurve.Length == 0)
            {
                _host.SetStatus(Strings.T("StatusMDXCurveReadyLoadAudioFirst"));
                return;
            }
            HashSet<LyricClip> selected = null;
            if (selectedOnly)
            {
                selected = new HashSet<LyricClip>(_host.Timeline.SelectedClips);
                if (selected.Count == 0 && _host.Timeline.SelectedClip != null)
                {
                    selected.Add(_host.Timeline.SelectedClip);
                }
                if (selected.Count == 0)
                {
                    _host.SetStatus(Strings.T("StatusLyricLineSelectedSelectClickLine"));
                    return;
                }
            }
            double toleranceMs = _host.SnapToleranceMs;
            int alignMode = _host.AlignMode;
            Snapshot before = _host.CaptureSnapshot();
            int aligned;
            int skipped;
            if (selectedOnly)
            {
                CurveAligner.AlignSelectedToRise(_host.VocalCurve, _host.Document.Clips, selected, alignMode, toleranceMs / 1000.0, _host.EmptyEndThreshold, _host.CurveReadySeconds, _host.NearestRangeMs / 1000.0, out aligned, out skipped);
            }
            else
            {
                CurveAligner.AlignAllToRise(_host.VocalCurve, _host.Document.Clips, alignMode, toleranceMs / 1000.0, _host.EmptyEndThreshold, _host.CurveReadySeconds, _host.NearestRangeMs / 1000.0, out aligned, out skipped);
            }
            if (aligned > 0)
            {
                _host.RecordUndo(before);
                _host.SetDirty(true);
            }
            _host.Timeline.Invalidate();
            UpdateAllLyricEditorTokens();
            RefreshLyricEditorDirtyFlag();

            string actionName = selectedOnly ? Strings.T("ButtonAutoAlign") : Strings.T("ButtonAlignAll");
            _host.SetStatus(Strings.Format("Status0Done1Aligned2Skipped", actionName, aligned, skipped));
        }


        private double SnapToVocalEnd(double targetSeconds, out string snapInfo)
        {
            if (_host.VocalCurve == null || _host.VocalCurve.Length == 0)
            {
                snapInfo = Strings.T("TextMDXCurveReadyDidSnapVocal");
                return targetSeconds;
            }
            if (targetSeconds > _host.CurveReadySeconds)
            {
                snapInfo = Strings.T("TextMDXReadyHereDidSnap");
                return targetSeconds;
            }
            double threshold = _host.EmptyEndThreshold;
            double toleranceMs = _host.SnapToleranceMs;
            double end = CurveAligner.FindVocalEnd(_host.VocalCurve, targetSeconds, toleranceMs / 1000.0, threshold);
            if (double.IsNaN(end))
            {
                snapInfo = Strings.Format("TextCurveDoesReachThreshold00", toleranceMs, threshold);
                return targetSeconds;
            }
            snapInfo = Strings.Format("TextSnappedVocalEndThreshold00", threshold, Math.Round((end - targetSeconds) * 1000.0));
            return end;
        }

        private double SnapToMdxRise(double targetSeconds, out string snapInfo)
        {
            if (_host.VocalCurve == null || _host.VocalCurve.Length == 0 || targetSeconds > _host.CurveReadySeconds)
            {
                snapInfo = Strings.T("TextMDXReadyHereWaitingSnap");
                return targetSeconds;
            }
            int mode = _host.AlignMode;
            double toleranceMs = mode == 2 ? _host.NearestRangeMs : _host.SnapToleranceMs;
            double rise;
            if (mode == 2) rise = CurveAligner.FindNearestRise(_host.VocalCurve, targetSeconds, toleranceMs / 1000.0);
            else if (mode == 1) rise = CurveAligner.FindRise(_host.VocalCurve, targetSeconds, targetSeconds + _host.NearestRangeMs / 1000.0, false);
            else rise = CurveAligner.FindRise(_host.VocalCurve, targetSeconds - _host.NearestRangeMs / 1000.0, targetSeconds, true);
            string modeName = mode == 2 ? Strings.T("TextNearestLine") : mode == 1 ? Strings.T("LabelAfterLine") : Strings.T("LabelBeforeLine");
            if (double.IsNaN(rise) || Math.Abs(rise - targetSeconds) * 1000.0 > toleranceMs)
            {
                snapInfo = Strings.Format("TextRiseFound0Within10", modeName, toleranceMs);
                return targetSeconds;
            }
            snapInfo = Strings.Format("TextSnapped0Error100", modeName, Math.Round((rise - targetSeconds) * 1000.0));
            return rise;
        }

        private void QueuePendingSnap(int lineIndex, double originalSeconds, bool isEmptyLine)
        {
            _pendingSnaps.RemoveAll(item => item.LineIndex == lineIndex);
            _pendingSnaps.Add(new PendingSnap
            {
                LineIndex = lineIndex,
                OriginalSeconds = originalSeconds,
                IsEmptyLine = isEmptyLine
            });
        }

        public void ProcessPendingSnaps()
        {
            if (_pendingSnaps.Count == 0 || _host.Document == null) return;
            for (int i = _pendingSnaps.Count - 1; i >= 0; i--)
            {
                PendingSnap pending = _pendingSnaps[i];
                if (pending.OriginalSeconds + _host.NearestRangeMs / 1000.0 > _host.CurveReadySeconds) continue;

                _pendingSnaps.RemoveAt(i);
                LyricClip clip = null;
                foreach (LyricClip candidate in _host.Document.Clips)
                {
                    if (candidate.LineIndex == pending.LineIndex)
                    {
                        clip = candidate;
                        break;
                    }
                }
                if (clip == null) continue;
                double snapped = pending.IsEmptyLine ? SnapToVocalEnd(pending.OriginalSeconds, out string snapInfo) : SnapToMdxRise(pending.OriginalSeconds, out snapInfo);
                if (Math.Abs(snapped - clip.Time) < 1e-9)
                {
                    _host.SetStatus(Strings.Format("StatusLine0CurveComputed1", pending.LineIndex + 1, snapInfo));
                    continue;
                }
                clip.Time = _host.ClampClipTime(clip, snapped);
                clip.DeltaMs = (clip.Time - pending.OriginalSeconds) * 1000.0;
                _host.SetDirty(true);
                _host.Timeline.Invalidate();
                UpdateAllLyricEditorTokens();
                _host.SetStatus(Strings.Format("StatusLine0Snapped1", pending.LineIndex + 1, snapInfo));
            }
        }
    }
}
