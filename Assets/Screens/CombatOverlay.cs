using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>供商店与局外面板使用的多行文本覆盖层；内容为空时隐藏。</summary>
    public sealed class CombatOverlay : MonoBehaviour
    {
        private TextMesh _text;

        /// <summary>
        /// 创建覆盖层组件、Build 后先以空内容隐藏，返回实例。
        /// </summary>
        public static CombatOverlay Create(Transform parent, int rows, Palette palette)
        {
            var go = new GameObject("CombatOverlay");
            if (parent != null) go.transform.SetParent(parent, false);
            var overlay = go.AddComponent<CombatOverlay>();
            overlay.Build(rows, palette);
            overlay.Show(null);
            return overlay;
        }

        /// <summary>
        /// 创建覆盖层 TextMesh，锚定在棋盘左上角，并把排序层压到战斗数字之上。
        /// </summary>
        public void Build(int rows, Palette palette)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("text");
            go.transform.SetParent(transform, false);
            _text = go.AddComponent<TextMesh>();
            _text.font = font;
            _text.fontSize = 64;
            _text.characterSize = 0.07f;
            _text.anchor = TextAnchor.UpperLeft;
            _text.alignment = TextAlignment.Left;
            _text.color = palette.Stairs;
            go.transform.localPosition = new Vector3(0.5f, rows - 0.5f, -0.2f);
            // 覆盖层要盖住新增的血条 / 伤害数字（它们用了更高的 sortingOrder）。
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = 50;
        }

        /// <summary>
        /// 显示给定文本；text 为空或 null 时隐藏整个对象，避免空文本仍占一层渲染。
        /// </summary>
        public void Show(string text)
        {
            if (_text == null) return;
            _text.text = text ?? string.Empty;
            _text.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }
    }
}
