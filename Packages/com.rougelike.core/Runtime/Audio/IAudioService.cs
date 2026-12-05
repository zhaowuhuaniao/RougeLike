using System;
using System.Collections.Generic;

namespace Rougelike.Core.Audio
{
    /// <summary>
    /// 按已登记的 key 播放音频（"sfx.eat"、"music.board"）。key 声明在
    /// Content/keys.json 中；各实现负责把它们映射到音频片段。测试运行必须保持静音。
    /// </summary>
    public interface IAudioService
    {
        void PlayMusic(string key);
        void StopMusic();
        void PlaySfx(string key);
        float Volume { get; set; }
        bool Muted { get; }
        void SetMuted(bool muted);
    }

    /// <summary>供自动化运行使用：平台音频后端缺失时保持静音。</summary>
    public sealed class NullAudioService : IAudioService
    {
        public float Volume { get; set; } = 1f;
        public bool Muted { get; private set; }

        public void PlayMusic(string key) { }
        public void StopMusic() { }
        public void PlaySfx(string key) { }
        public void SetMuted(bool muted) => Muted = muted;
    }

    /// <summary>只记录被请求的 key 而不播放；供 --check 与 --simulate 使用。</summary>
    public sealed class RecordingAudioService : IAudioService
    {
        public readonly List<string> Music = new List<string>();
        public readonly List<string> Sfx = new List<string>();

        public float Volume { get; set; } = 1f;
        public bool Muted { get; private set; }

        public void PlayMusic(string key) { Music.Add(key); }
        public void StopMusic() { }
        public void PlaySfx(string key) { Sfx.Add(key); }
        public void SetMuted(bool muted) => Muted = muted;
    }
}
