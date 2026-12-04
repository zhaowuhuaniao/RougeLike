using System;
using System.Collections.Generic;

namespace Rougelike.Core.Audio
{
    /// <summary>
    /// Audio by registered key ("sfx.eat", "music.board"). Keys are declared in
    /// Content/keys.json; implementations map them to clips. Test runs must stay silent.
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

    /// <summary>Used by automated runs so a missing platform audio backend stays silent.</summary>
    public sealed class NullAudioService : IAudioService
    {
        public float Volume { get; set; } = 1f;
        public bool Muted { get; private set; }

        public void PlayMusic(string key) { }
        public void StopMusic() { }
        public void PlaySfx(string key) { }
        public void SetMuted(bool muted) => Muted = muted;
    }

    /// <summary>Records requested keys instead of playing them; used by --check and --simulate.</summary>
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
