using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>开场「点击开始」提示文字。</summary>
    public sealed class StartPrompt
    {
        private TextMesh _text;
        private int _width;
        private int _height;

        public void Build(Transform parent, int width, int height)
        {
            _width = width;
            _height = height;

            var go = new GameObject("start-prompt");
            go.transform.SetParent(parent, false);
            _text = go.AddComponent<TextMesh>();
            _text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.fontSize = 80;
            _text.characterSize = 0.12f;
            _text.anchor = TextAnchor.MiddleCenter;
            _text.alignment = TextAlignment.Center;
            _text.color = Color.white;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = 200;
            go.SetActive(false);
        }

        public void Show(string text)
        {
            _text.text = text ?? string.Empty;
            _text.transform.position = new Vector3((_width - 1) * 0.5f, (_height - 1) * 0.5f, -2f);
            _text.gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (_text != null) _text.gameObject.SetActive(false);
        }
    }
}
