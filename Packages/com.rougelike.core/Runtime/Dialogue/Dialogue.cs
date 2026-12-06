using System;
using System.Collections.Generic;

namespace Rougelike.Core.Dialogue
{
    /// <summary>一句台词：谁在说话（一个本地化 key）以及说了什么（一个本地化 key）。</summary>
    public sealed class DialogueLine
    {
        public string SpeakerKey;
        public string TextKey;
    }

    /// <summary>一段有序对话：id 标识剧本，Lines 按播放顺序存放。</summary>
    public sealed class DialogueScript
    {
        public string Id;
        public readonly List<DialogueLine> Lines = new List<DialogueLine>();

        /// <summary>用 id 与台词序列构造剧本；传入 null 序列时得到空剧本。</summary>
        public DialogueScript(string id, IEnumerable<DialogueLine> lines)
        {
            Id = id;
            if (lines != null) Lines.AddRange(lines);
        }
    }

    /// <summary>
    /// 最小化的逐行对话状态机。它只持有 key；表现层通过 Localization.T 解析 key，
    /// 因此文本永远不会出现在代码里。
    /// </summary>
    public sealed class DialogueRunner
    {
        private DialogueScript _script;
        private int _index;

        public bool IsPlaying => _script != null;
        public DialogueScript Script => _script;
        public int Index => _index;
        public bool IsFinished => _script == null || _index >= _script.Lines.Count;

        /// <summary>开始播放一段剧本：索引归零；null 剧本直接拒绝。</summary>
        public void Play(DialogueScript script)
        {
            _script = script ?? throw new ArgumentNullException(nameof(script));
            _index = 0;
        }

        public DialogueLine Current
            => _script != null && _index >= 0 && _index < _script.Lines.Count ? _script.Lines[_index] : null;

        /// <summary>
        /// 前进一行；越过最后一行时结束并复位。没有在播放时返回 false。
        /// </summary>
        public bool Advance()
        {
            if (_script == null) return false;
            _index++;
            if (_index >= _script.Lines.Count)
            {
                _script = null;
                _index = 0;
                return false;
            }
            return true;
        }

        /// <summary>立即中止当前剧本并清空索引。</summary>
        public void Stop()
        {
            _script = null;
            _index = 0;
        }
    }
}
