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

    public sealed class DialogueScript
    {
        public string Id;
        public readonly List<DialogueLine> Lines = new List<DialogueLine>();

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

        public void Play(DialogueScript script)
        {
            _script = script ?? throw new ArgumentNullException(nameof(script));
            _index = 0;
        }

        public DialogueLine Current
            => _script != null && _index >= 0 && _index < _script.Lines.Count ? _script.Lines[_index] : null;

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

        public void Stop()
        {
            _script = null;
            _index = 0;
        }
    }
}
