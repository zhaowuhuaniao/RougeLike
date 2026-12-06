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
        /// <summary>循环播放一条音乐；同 key 重复调用由实现决定是否重头。</summary>
        void PlayMusic(string key);
        /// <summary>停止当前音乐。</summary>
        void StopMusic();
        /// <summary>播放一次性音效；测试实现必须静音或只记录。</summary>
        void PlaySfx(string key);
        /// <summary>全局音量，0..1。</summary>
        float Volume { get; set; }
        /// <summary>当前是否静音。</summary>
        bool Muted { get; }
        /// <summary>切换静音；自动化运行默认静音。</summary>
        void SetMuted(bool muted);
    }

    /// <summary>供自动化运行使用：平台音频后端缺失时保持静音。</summary>
    public sealed class NullAudioService : IAudioService
    {
        public float Volume { get; set; } = 1f;
        public bool Muted { get; private set; }

        /// <summary>空实现：不播放音乐。</summary>
        public void PlayMusic(string key) { }
        /// <summary>空实现：没有音乐需要停止。</summary>
        public void StopMusic() { }
        /// <summary>空实现：不播放音效。</summary>
        public void PlaySfx(string key) { }
        /// <summary>只记录静音状态，不做任何播放。</summary>
        public void SetMuted(bool muted) => Muted = muted;
    }

    /// <summary>只记录被请求的 key 而不播放；供 --check 与 --simulate 使用。</summary>
    public sealed class RecordingAudioService : IAudioService
    {
        public readonly List<string> Music = new List<string>();
        public readonly List<string> Sfx = new List<string>();

        public float Volume { get; set; } = 1f;
        public bool Muted { get; private set; }

        /// <summary>记录被请求的音乐 key，供检查断言。</summary>
        public void PlayMusic(string key) { Music.Add(key); }
        /// <summary>停止音乐不产生记录。</summary>
        public void StopMusic() { }
        /// <summary>记录被请求的音效 key，供检查断言。</summary>
        public void PlaySfx(string key) { Sfx.Add(key); }
        /// <summary>只记录静音状态，播放请求仍会被记录。</summary>
        public void SetMuted(bool muted) => Muted = muted;
    }
}
