using LrcSyncEditor.Audio;
using LrcSyncEditor.Core;
using System;
using System.Collections.Generic;

namespace LrcSyncEditor.UI
{
    public sealed class PlaybackController
    {
        /// <summary>
        /// 主表單提供的環境與回呼。
        /// </summary>
        public sealed class Host
        {
            public WaveOutPlayer Player;
            public TimelineControl Timeline;
            public Func<AudioBuffer> GetAudio;
            public Func<IList<LyricClip>> GetClips;
            public Action<string> SetStatus;
            public Action UpdatePreview;
            public Action<bool> SetPlayPauseText;
            public Action<string> SetTimeText;

            public AudioBuffer Audio { get { return GetAudio(); } }
            public IList<LyricClip> Clips
            {
                get { return GetClips(); }
            }
        }

        private readonly Host _host;
        private double _lastScrubSeconds = double.NaN;
        private int _lastScrubTick;
        private bool _scrubActive;
        private bool _resumeAfterScrub;

        public PlaybackController(Host host)
        {
            _host = host;
        }

        public void PlayPlayback()
        {
            if (_host.Audio == null)
            {
                _host.SetStatus(Strings.T("StatusAudioFileLoaded"));
                return;
            }
            if (_host.Player.IsPlaying && !_host.Player.IsPaused) return;
            TogglePlayPause();
        }

        public void PausePlayback()
        {
            if (_host.Player.IsPlaying && !_host.Player.IsPaused)
            {
                _host.Player.Pause();
                UpdatePlaybackButtons();
            }
        }

        public void SeekToNeighborClip(bool next)
        {
            if (_host.Audio == null) return;
            double current = CurrentSeconds;
            double target = next ? _host.Audio.DurationSeconds : 0.0;
            bool found = false;
            foreach (LyricClip clip in _host.Clips)
            {
                if (next && clip.Time > current + 0.05 && (!found || clip.Time < target))
                {
                    target = clip.Time;
                    found = true;
                }
                if (!next && clip.Time < current - 0.05 && (!found || clip.Time > target))
                {
                    target = clip.Time;
                    found = true;
                }
            }
            SeekTo(target);
            _host.Timeline.EnsureVisible(target);
        }

        public double CurrentSeconds
        {
            get
            {
                return _host.Player.IsPlaying ? _host.Player.PositionSeconds : _host.Timeline.PlayheadTime;
            }
        }

        public void UpdatePlaybackButtons()
        {
            bool playing = _host.Player.IsPlaying && !_host.Player.IsPaused;
            _host.SetPlayPauseText(playing);
        }

        public void UpdatePlaybackTimeLabel()
        {
            _host.SetTimeText(LrcDocument.FormatTime(CurrentSeconds));
        }

        public void TogglePlayPause()
        {
            if (_host.Audio == null)
            {
                _host.SetStatus(Strings.T("StatusAudioFileLoaded"));
                return;
            }
            if (_host.Player.IsPlaying && !_host.Player.IsPaused)
            {
                _host.Player.Pause();
                UpdatePlaybackButtons();
            }
            else if (_host.Player.IsPaused)
            {
                _host.Player.Resume();
                UpdatePlaybackButtons();
            }
            else
            {
                double start = _host.Timeline.PlayheadTime;
                if (start >= _host.Audio.DurationSeconds - 0.05) start = 0.0;
                _scrubActive = false;
                _host.Player.PlayFrom(start);
                UpdatePlaybackButtons();
            }
        }

        public void StopPlayback()
        {
            if (_host.Player.IsPlaying)
            {
                _host.Timeline.PlayheadTime = _host.Player.PositionSeconds;
            }
            _host.Player.Stop();
            UpdatePlaybackButtons();
            UpdatePlaybackTimeLabel();
        }

        public void SeekTo(double seconds)
        {
            if (_host.Audio == null) return;
            seconds = Math.Max(0.0, Math.Min(_host.Audio.DurationSeconds, seconds));
            _host.Timeline.PlayheadTime = seconds;
            if (_host.Player.IsPlaying && !_host.Player.IsPaused)
            {
                _host.Player.PlayFrom(seconds);
            }
            else if (_host.Player.IsPaused)
            {
                _host.Player.Stop();
                UpdatePlaybackButtons();
                _host.Timeline.PlayheadTime = seconds;
            }
            UpdatePlaybackTimeLabel();
        }

        public void ScrubTo(double seconds)
        {
            if (_host.Audio == null) return;
            seconds = Math.Max(0.0, Math.Min(_host.Audio.DurationSeconds, seconds));
            _host.Timeline.PlayheadTime = seconds;
            UpdatePlaybackTimeLabel();
            int tick = Environment.TickCount;
            if (!double.IsNaN(_lastScrubSeconds) && Math.Abs(seconds - _lastScrubSeconds) < 0.02 && tick - _lastScrubTick < 50) return;

            _lastScrubSeconds = seconds;
            _lastScrubTick = tick;
            if (!_scrubActive)
            {
                // 拖動開始時若正在播放，放開後從新位置續播，原本暫停或停止則維持不播。
                _resumeAfterScrub = _host.Player.IsPlaying && !_host.Player.IsPaused;
            }
            _scrubActive = true;
            _host.Player.PlayFrom(seconds, 0.07);
            UpdatePlaybackButtons();
        }

        /// <summary>
        /// 時間軸拖動放開時原本播放中則從新位置續播。
        /// </summary>
        public void OnSeekEnded()
        {
            if (!_resumeAfterScrub) return;
            _resumeAfterScrub = false;
            _scrubActive = false;
            double seconds = double.IsNaN(_lastScrubSeconds) ? _host.Timeline.PlayheadTime : _lastScrubSeconds;
            _host.Player.PlayFrom(seconds);
            UpdatePlaybackButtons();
            UpdatePlaybackTimeLabel();
        }

        public void SeekRelative(double deltaSeconds)
        {
            double current = _host.Player.IsPlaying ? _host.Player.PositionSeconds : _host.Timeline.PlayheadTime;
            SeekTo(current + deltaSeconds);
            _host.Timeline.EnsureVisible(_host.Timeline.PlayheadTime);
        }

        public void OnTimerTick()
        {
            UpdatePlaybackTimeLabel();
            _host.UpdatePreview();
            if (!_host.Player.IsPlaying || _host.Player.IsPaused) return;
            double position = _host.Player.PositionSeconds;
            // 試聽小格只發聲，播放游標停在拖動位置不跟著走。
            if (!_scrubActive) _host.Timeline.PlayheadTime = position;
            if (position > _host.Timeline.ViewStart + _host.Timeline.VisibleSeconds)
            {
                _host.Timeline.ViewStart = position - _host.Timeline.VisibleSeconds * 0.1;
            }
            if (_scrubActive && _host.Player.HasFinished && !_resumeAfterScrub)
            {
                _scrubActive = false;
                _host.Player.Stop();
                _host.Timeline.PlayheadTime = _lastScrubSeconds;
                UpdatePlaybackButtons();
                UpdatePlaybackTimeLabel();
            }
            else if (_host.Player.HasFinished || (_host.Audio != null && position >= _host.Audio.DurationSeconds - 0.02))
            {
                _host.Player.Stop();
                UpdatePlaybackButtons();
                if (_host.Audio != null) _host.Timeline.PlayheadTime = _host.Audio.DurationSeconds;
                UpdatePlaybackTimeLabel();
            }
        }
    }
}
