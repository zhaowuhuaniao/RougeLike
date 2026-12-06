using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>开场「点击开始」提示文字。</summary>
    public sealed class StartPrompt
    {
        private TextMesh _text;
        private int _width;
        private int _height;

        /// <summary>
        /// 创建居中的开场提示 TextMesh，排序压过场景内容，初始隐藏。
        /// </summary>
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
            // 排序 200：压过圆形蒙版（100），开场提示在光圈之上仍可见。
            if (renderer != null) renderer.sortingOrder = 200;
            go.SetActive(false);
        }

        /// <summary>
        /// 设置文案并显示在棋盘中心。
        /// </summary>
        public void Show(string text)
        {
            _text.text = text ?? string.Empty;
            _text.transform.position = new Vector3((_width - 1) * 0.5f, (_height - 1) * 0.5f, -2f);
            _text.gameObject.SetActive(true);
        }

        /// <summary>
        /// 隐藏开场提示文本。
        /// </summary>
        public void Hide()
        {
            if (_text != null) _text.gameObject.SetActive(false);
        }
    }
}
