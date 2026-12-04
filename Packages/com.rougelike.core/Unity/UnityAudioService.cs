using System;
using Rougelike.Core.Audio;
using UnityEngine;

namespace Rougelike.Core.Unity
{
    /// <summary>Audio by key: the game hands in a resolver, this class owns the AudioSources.</summary>
    public sealed class UnityAudioService : IAudioService, IDisposable
    {
        private readonly Func<string, AudioClip> _resolve;
        private readonly AudioSource _music;
        private readonly AudioSource _sfx;
        private readonly GameObject _host;
        private bool _muted;

        public UnityAudioService(Func<string, AudioClip> resolve, bool muted, Transform parent = null)
        {
            _resolve = resolve ?? (_ => null);
            _host = new GameObject("Audio (Rougelike.Core)");
            if (parent != null) _host.transform.SetParent(parent, false);
            _music = _host.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _sfx = _host.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _muted = muted;
            ApplyMute();
        }

        public float Volume
        {
            get => _music.volume;
            set
            {
                _music.volume = Mathf.Clamp01(value);
                _sfx.volume = Mathf.Clamp01(value);
            }
        }

        public bool Muted => _muted;

        public void SetMuted(bool muted)
        {
            _muted = muted;
            ApplyMute();
        }

        public void PlayMusic(string key)
        {
            var clip = _resolve(key);
            if (clip == null) return;
            if (_music.clip == clip && _music.isPlaying) return;
            _music.clip = clip;
            _music.Play();
        }

        public void StopMusic() => _music.Stop();

        public void PlaySfx(string key)
        {
            var clip = _resolve(key);
            if (clip == null) return;
            _sfx.PlayOneShot(clip, Mathf.Clamp01(_sfx.volume));
        }

        private void ApplyMute()
        {
            _music.mute = _muted;
            _sfx.mute = _muted;
            if (_muted) _music.Stop();
        }

        public void Dispose()
        {
            if (_host != null) UnityEngine.Object.Destroy(_host);
        }
    }
}
