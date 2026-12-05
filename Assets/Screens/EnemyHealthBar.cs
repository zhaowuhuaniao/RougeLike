using System;
using System.Collections.Generic;
using Rougelike.Core.I18n;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 敌人血条与 HP 数字。所有对象按敌人 id 对象池复用：
    /// 血条贴在方格（Boss 为足迹）顶部，数字根节点放在足迹中心，白字 + 深色描边。
    /// </summary>
    public sealed class EnemyHealthBar
    {
        /// <summary>一只敌人的血条与数字；血条根节点和数字根节点各自独立定位。</summary>
        private sealed class Bar
        {
            public string Id;
            public GameObject Root;
            public SpriteRenderer Border;
            public SpriteRenderer Background;
            public SpriteRenderer Fill;
            public GameObject LabelRoot;
            public TextMesh[] Shadows = Array.Empty<TextMesh>();
            public TextMesh Text;
            public float Width;
            public Vector3 Center;
            public Vector3 LabelCenter;
            public string HpText = string.Empty;
        }

        private const float BarHeight = 0.12f;     // 血条高度（格）
        private const float TopMargin = 0.06f;     // 血条中心距足迹顶边的距离
        private const float SideMargin = 0.03f;    // 左右留白，避免压到格子边框
        private const float BorderInset = 0.012f;  // 描边比背景大一圈
        private const float FillInset = 0.02f;     // 前景比背景矮一点，形成底色边
        private const int TextFontSize = 32;
        private const float TextCharacterSize = 0.1f; // 字高约 0.32 格，960×720 下清晰可读
        private const float OutlineOffset = 0.028f;   // 深色描边相对主文字的偏移（格）
        private const float LabelWidthScale = 0.68f;  // 1×1 时横向压缩，让 8 个字符不跨格线

        private readonly Dictionary<string, Bar> _bars = new Dictionary<string, Bar>(StringComparer.Ordinal);
        private readonly List<string> _seen = new List<string>();

        private Transform _parent;
        private Palette _palette;
        private ActorAnimator _actors;
        private Localization _localization;
        private Font _font;

        public void Build(Transform parent, Palette palette, ActorAnimator actors, Localization localization)
        {
            _parent = parent;
            _palette = palette;
            _actors = actors;
            _localization = localization;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>每帧按存活敌人刷新血条；死亡或不在场的敌人隐藏其池对象。</summary>
        public void Render(RunState run)
        {
            if (run == null) return;
            _seen.Clear();

            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive) continue;

                var bar = Ensure(enemy);
                var size = Mathf.Max(1, enemy.Size);
                var offset = (size - 1) * 0.5f;
                bar.Width = size - SideMargin * 2f;
                // 血条中心 = 足迹中心 + (size/2 - TopMargin)：紧贴方格顶部内侧。
                bar.Center = new Vector3(
                    enemy.Position.X + offset,
                    enemy.Position.Y + offset + size * 0.5f - TopMargin,
                    -0.3f);
                // 数字中心 = 足迹中心：1×1 是方格中心，2×2 是四个格子交汇点。
                bar.LabelCenter = new Vector3(
                    enemy.Position.X + offset,
                    enemy.Position.Y + offset,
                    -0.3f);

                // 用当前视觉偏移摆放：移动补间刚开始时精灵还在旧格，血条/数字也留在旧格，
                // 下一帧 Tick 再一起走过去，避免它们比敌人快一格。
                var visualOffset = _actors.VisualOffset(bar.Id);
                bar.Root.transform.localPosition = bar.Center + visualOffset;
                bar.LabelRoot.transform.localPosition = bar.LabelCenter + visualOffset;
                // 1×1 的 8 字符按原宽度会跨出方格，这里只压缩横向、保持字高。
                var widthScale = size > 1 ? 1f : LabelWidthScale;
                bar.LabelRoot.transform.localScale = new Vector3(widthScale, 1f, 1f);

                // 描边用背景色，让浅色血条在粉色地板与白色网格线上有清晰边界。
                bar.Border.transform.localScale = new Vector3(
                    bar.Width + BorderInset * 2f, BarHeight + BorderInset * 2f, 1f);
                bar.Background.transform.localScale = new Vector3(bar.Width, BarHeight, 1f);

                var ratio = enemy.MaxHp > 0 ? Mathf.Clamp01((float)enemy.Hp / enemy.MaxHp) : 0f;
                bar.Fill.gameObject.SetActive(ratio > 0f);
                if (ratio > 0f)
                {
                    var fillWidth = Mathf.Max(0.001f, bar.Width * ratio);
                    bar.Fill.transform.localScale = new Vector3(fillWidth, BarHeight - FillInset * 2f, 1f);
                    // 前景从左侧对齐：中心右移 (1 - ratio) * 宽度 / 2。
                    bar.Fill.transform.localPosition = new Vector3(-bar.Width * (1f - ratio) * 0.5f, 0f, 0f);
                    bar.Fill.color = Color.Lerp(_palette.Food, _palette.SnakeBody, ratio);
                }

                var text = _localization.T("ui.enemy.hp", enemy.Hp, enemy.MaxHp);
                if (bar.HpText != text)
                {
                    bar.HpText = text;
                    bar.Text.text = text;
                    for (var i = 0; i < bar.Shadows.Length; i++) bar.Shadows[i].text = text;
                }
                _seen.Add(enemy.Id);
            }

            foreach (var pair in _bars)
            {
                if (_seen.Contains(pair.Key)) continue;
                pair.Value.Root.SetActive(false);
                pair.Value.LabelRoot.SetActive(false);
            }
        }

        /// <summary>每帧让血条/数字跟着敌人精灵的移动/突进/抖动一起走。</summary>
        public void Tick()
        {
            foreach (var bar in _bars.Values)
            {
                if (!bar.Root.activeSelf) continue;
                var visualOffset = _actors.VisualOffset(bar.Id);
                bar.Root.transform.localPosition = bar.Center + visualOffset;
                bar.LabelRoot.transform.localPosition = bar.LabelCenter + visualOffset;
            }
        }

        /// <summary>死亡事件到达时立即隐藏，不必等下一次 Render。</summary>
        public void Hide(string actorId)
        {
            if (string.IsNullOrEmpty(actorId)) return;
            if (!_bars.TryGetValue(actorId, out var bar)) return;
            bar.Root.SetActive(false);
            bar.LabelRoot.SetActive(false);
        }

        private Bar Ensure(Actor enemy)
        {
            if (_bars.TryGetValue(enemy.Id, out var existing)) return existing;

            var bar = new Bar { Id = enemy.Id };
            var root = new GameObject("hpbar." + enemy.Id);
            root.transform.SetParent(_parent, false);
            bar.Root = root;

            var border = new GameObject("border");
            border.transform.SetParent(root.transform, false);
            bar.Border = border.AddComponent<SpriteRenderer>();
            bar.Border.sprite = SpriteFactory.White();
            bar.Border.sortingOrder = 3;
            bar.Border.color = new Color(
                _palette.Background.r, _palette.Background.g, _palette.Background.b, 0.9f);

            var background = new GameObject("background");
            background.transform.SetParent(root.transform, false);
            bar.Background = background.AddComponent<SpriteRenderer>();
            bar.Background.sprite = SpriteFactory.White();
            bar.Background.sortingOrder = 4;
            bar.Background.color = new Color(1f, 1f, 1f, 0.92f);

            var fill = new GameObject("fill");
            fill.transform.SetParent(root.transform, false);
            bar.Fill = fill.AddComponent<SpriteRenderer>();
            bar.Fill.sprite = SpriteFactory.White();
            bar.Fill.sortingOrder = 5;

            // 数字用独立的根节点，直接按“足迹中心”定位，不从血条位置回推。
            var label = new GameObject("hp-label." + enemy.Id);
            label.transform.SetParent(_parent, false);
            bar.LabelRoot = label;

            bar.Shadows = new TextMesh[4];
            var shadowColor = new Color(
                _palette.Background.r, _palette.Background.g, _palette.Background.b, 0.95f);
            var outline = new[]
            {
                new Vector3(OutlineOffset, 0f, 0f),
                new Vector3(-OutlineOffset, 0f, 0f),
                new Vector3(0f, OutlineOffset, 0f),
                new Vector3(0f, -OutlineOffset, 0f)
            };
            for (var i = 0; i < outline.Length; i++)
            {
                bar.Shadows[i] = NewText(label.transform, "hp-outline-" + i, shadowColor, 7);
                bar.Shadows[i].transform.localPosition = outline[i];
            }
            bar.Text = NewText(label.transform, "hp-text", Color.white, 8);

            _bars[enemy.Id] = bar;
            return bar;
        }

        private TextMesh NewText(Transform parent, string name, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMesh>();
            text.font = _font;
            text.fontSize = TextFontSize;
            text.characterSize = TextCharacterSize;
            text.fontStyle = FontStyle.Normal;
            // 数字与 4 个描边层都必须居中对齐，否则描边会偏到文字一侧。
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            text.text = string.Empty;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = sortingOrder;
            return text;
        }
    }
}
