using System;
using System.Collections.Generic;

namespace Rougelike.Core.Dialogue
{
    /// <summary>A single line: who speaks (a localization key) and what they say (a localization key).</summary>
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
    /// Minimal line-by-line dialogue state machine. It holds keys only; the screen layer
    /// resolves them through Localization.T so text never lives in code.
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
