using System;
using Rougelike.Core.Audio;
using UnityEngine;

namespace Rougelike.Core.Unity
{
    /// <summary>按 key 播放音频：游戏传入解析器，由本类持有 AudioSource。</summary>
    public sealed class UnityAudioService : IAudioService, IDisposable
    {
        private readonly Func<string, AudioClip> _resolve;
        private readonly AudioSource _music;
        private readonly AudioSource _sfx;
        private readonly GameObject _host;
        private bool _muted;

        /// <summary>
        /// 建一个宿主 GameObject，挂两个 AudioSource（音乐循环、音效单发）。
        /// resolve 负责把数据里的 key 映射成 AudioClip；允许为 null（静默降级）。
        /// parent 非空时挂到指定节点下，避免在场景根堆垃圾。
        /// </summary>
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

        /// <summary>整体音量（0..1），同时作用于音乐与音效；设置时钳制到合法范围。</summary>
        public float Volume
        {
            get => _music.volume;
            set
            {
                _music.volume = Mathf.Clamp01(value);
                _sfx.volume = Mathf.Clamp01(value);
            }
        }

        /// <summary>当前是否静音（只反映本服务自己的开关，不读全局 AudioListener）。</summary>
        public bool Muted => _muted;

        /// <summary>切换静音；静音时顺带停掉音乐，见 ApplyMute 的说明。</summary>
        public void SetMuted(bool muted)
        {
            _muted = muted;
            ApplyMute();
        }

        /// <summary>
        /// 播放背景音乐：解析不到 clip 就静默跳过（缺资源不该让游戏崩）；
        /// 同一首已在播放时直接返回，避免每帧调用都把曲子重头开始。
        /// </summary>
        public void PlayMusic(string key)
        {
            var clip = _resolve(key);
            if (clip == null) return;
            if (_music.clip == clip && _music.isPlaying) return;
            _music.clip = clip;
            _music.Play();
        }

        /// <summary>停止背景音乐；再播需要重新调用 PlayMusic。</summary>
        public void StopMusic() => _music.Stop();

        /// <summary>
        /// 播放一次性音效：用 PlayOneShot 让多声重叠，不打断当前音效；
        /// 解析不到 clip 时同样静默跳过。
        /// </summary>
        public void PlaySfx(string key)
        {
            var clip = _resolve(key);
            if (clip == null) return;
            _sfx.PlayOneShot(clip, Mathf.Clamp01(_sfx.volume));
        }

        /// <summary>
        /// 把静音开关同步到两个 AudioSource；静音时额外停止音乐。
        /// 注意取消静音不会自动续播音乐，需要宿主重新 PlayMusic。
        /// </summary>
        private void ApplyMute()
        {
            _music.mute = _muted;
            _sfx.mute = _muted;
            if (_muted) _music.Stop();
        }

        /// <summary>销毁宿主 GameObject，两个 AudioSource 随它一起释放。</summary>
        public void Dispose()
        {
            if (_host != null) UnityEngine.Object.Destroy(_host);
        }
    }
}
