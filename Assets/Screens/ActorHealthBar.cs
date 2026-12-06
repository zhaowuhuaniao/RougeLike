using System;
using System.Collections.Generic;
using Rougelike.Core.I18n;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 角色血条与 HP 数字，敌人与玩家蛇共用同一套画法：
    /// 血条贴在方格（Boss 为足迹）顶部，数字放在方格中心，白字 + 深色描边。
    /// 所有对象按稳定 key 对象池复用；每帧只更新位置、宽度、颜色与文案。
    /// </summary>
    public sealed class ActorHealthBar
    {
        /// <summary>一个角色的血条与数字；血条根节点和数字根节点各自独立定位。</summary>
        private sealed class Bar
        {
            /// <summary>动画层里的精灵 id（蛇头是 "head"，身体节是稳定 id 如 "body3"）。</summary>
            public string VisualId;

            /// <summary>当前排序层；身体节补位后离蛇头的序号会变，层数要跟着更新。</summary>
            public int Layer = int.MinValue;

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

        // —— 排序层 ——
        // 敌人沿用已验收的 3/4/5（血条）与 7/8（数字）。
        // 玩家按“层”整体上移：蛇头最高，身体节越靠后越低；同格重叠时最上面一节的数字完整可读。
        // 层数按 game.json 的 bodyLength 上限 20 预留（蛇头 + 19 节身体），最高层数字 27 < 覆盖层 50。
        private const int PlayerLayerCount = 20;
        private const int BorderOrder = 3;
        private const int BackgroundOrder = 4;
        private const int FillOrder = 5;
        private const int ShadowOrder = 7;
        private const int TextOrder = 8;

        /// <summary>玩家血条数字的最高 sortingOrder（蛇头）；伤害数字要再压它一层。</summary>
        public const int PlayerTopTextOrder = TextOrder + PlayerLayerCount - 1;

        /// <summary>敌人血条数字使用的 sortingOrder（敌人没有玩家那种逐节层数）；预警箭头必须高于它。</summary>
        public const int EnemyTopTextOrder = TextOrder;

        private readonly Dictionary<string, Bar> _bars = new Dictionary<string, Bar>(StringComparer.Ordinal);
        private readonly List<string> _seen = new List<string>();

        private Transform _parent;
        private Palette _palette;
        private ActorAnimator _actors;
        private Localization _localization;
        private Font _font;

        /// <summary>
        /// 保存父节点、调色板、角色动画器与本地化，并缓存内置字体；血条对象在首次 Apply 时才创建。
        /// </summary>
        public void Build(Transform parent, Palette palette, ActorAnimator actors, Localization localization)
        {
            _parent = parent;
            _palette = palette;
            _actors = actors;
            _localization = localization;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>每帧按存活的敌人、蛇头与身体节刷新血条；不在场的池对象全部隐藏。</summary>
        public void Render(RunState run)
        {
            if (run == null) return;
            _seen.Clear();

            RenderPlayer(run);
            RenderEnemies(run);

            foreach (var pair in _bars)
            {
                if (_seen.Contains(pair.Key)) continue;
                HideBar(pair.Value);
            }
        }

        /// <summary>蛇头与每个存活身体节各一条；蛇头死亡时玩家一侧整体隐藏。</summary>
        private void RenderPlayer(RunState run)
        {
            var player = run.Player;
            if (!player.IsAlive) return;

            // 蛇头层最高，保证它与身体节重叠时数字在最上面。
            Apply("player.head", "head", player.Position, 1, player.Hp, player.MaxHp,
                PlayerLayerCount - 1);

            var body = player.Body;
            if (body == null) return;
            for (var i = 0; i < body.Count; i++)
            {
                var segment = body.Segments[i];
                // 正常流程 RemoveDead 已清掉死节；这里再兜一层，避免残留血条。
                if (!segment.IsAlive) continue;
                // 第 0 节贴着蛇头，层数仅次于蛇头；越靠尾层数越低。
                var layer = Mathf.Max(0, PlayerLayerCount - 2 - i);
                // 身体精灵用 Segment 的稳定 id：补位时血条/数字跟着同一节滑到新格，
                // 不再按列表下标换目标（否则第 i 条血条会瞬间跳到另一节身上）。
                var visualId = _actors.BodyVisualId(segment);
                Apply("player." + visualId, visualId, segment.Position, 1,
                    segment.Hp, segment.MaxHp, layer);
            }
        }

        /// <summary>敌人血条的画法与改动前完全一致（含 Boss 2×2 足迹）。</summary>
        private void RenderEnemies(RunState run)
        {
            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                Apply(enemy.Id, enemy.Id, enemy.Position, Mathf.Max(1, enemy.Size),
                    enemy.Hp, enemy.MaxHp, 0);
            }
        }

        /// <summary>刷新一条血条：位置跟随精灵偏移，宽度/血量决定填充，文案走本地化。</summary>
        private void Apply(string key, string visualId, Cell cell, int size, float hp, float maxHp, int layer)
        {
            var bar = Ensure(key, visualId, layer);
            // 身体节补位后离蛇头的序号会变（层数跟着变），这里只在变化时重写 sortingOrder。
            if (bar.Layer != layer)
            {
                ApplyLayer(bar, layer);
                bar.Layer = layer;
            }
            // 同一稳定 id 的血条每次 Render 都显式恢复显示，避免上一帧隐藏后残留。
            bar.Root.SetActive(true);
            bar.LabelRoot.SetActive(true);
            var footprint = Mathf.Max(1, size);
            var offset = (footprint - 1) * 0.5f;
            bar.Width = footprint - SideMargin * 2f;
            // 血条中心 = 足迹中心 + (size/2 - TopMargin)：紧贴方格顶部内侧。
            bar.Center = new Vector3(
                cell.X + offset,
                cell.Y + offset + footprint * 0.5f - TopMargin,
                -0.3f);
            // 数字中心 = 足迹中心：1×1 是方格中心，2×2 是四个格子交汇点。
            bar.LabelCenter = new Vector3(cell.X + offset, cell.Y + offset, -0.3f);

            // 用当前视觉偏移摆放：移动补间刚开始时精灵还在旧格，血条/数字也留在旧格，
            // 下一帧 Tick 再一起走过去；攻击突进与受击抖动同理。
            var visualOffset = _actors.VisualOffset(bar.VisualId);
            bar.Root.transform.localPosition = bar.Center + visualOffset;
            bar.LabelRoot.transform.localPosition = bar.LabelCenter + visualOffset;
            // 1×1 的 8 字符按原宽度会跨出方格，这里只压缩横向、保持字高。
            var widthScale = footprint > 1 ? 1f : LabelWidthScale;
            bar.LabelRoot.transform.localScale = new Vector3(widthScale, 1f, 1f);

            // 描边用背景色，让浅色血条在粉色地板与白色网格线上有清晰边界。
            bar.Border.transform.localScale = new Vector3(
                bar.Width + BorderInset * 2f, BarHeight + BorderInset * 2f, 1f);
            bar.Background.transform.localScale = new Vector3(bar.Width, BarHeight, 1f);

            var ratio = maxHp > 0f ? Mathf.Clamp01(hp / maxHp) : 0f;
            bar.Fill.gameObject.SetActive(ratio > 0f);
            if (ratio > 0f)
            {
                var fillWidth = Mathf.Max(0.001f, bar.Width * ratio);
                bar.Fill.transform.localScale = new Vector3(fillWidth, BarHeight - FillInset * 2f, 1f);
                // 前景从左侧对齐：中心右移 (1 - ratio) * 宽度 / 2。
                bar.Fill.transform.localPosition = new Vector3(-bar.Width * (1f - ratio) * 0.5f, 0f, 0f);
                bar.Fill.color = Color.Lerp(_palette.Food, _palette.SnakeBody, ratio);
            }

            // 身体节的血量是 float（百分比加成可能产生 .5），用 "0.#" 保留小数又不显示多余的 .0。
            // 数字模板沿用 ui.enemy.hp 的「当前/最大」格式，玩家与敌人共用同一套显示。
            var text = _localization.T("ui.enemy.hp", FormatHp(hp), FormatHp(maxHp));
            if (bar.HpText != text)
            {
                bar.HpText = text;
                bar.Text.text = text;
                for (var i = 0; i < bar.Shadows.Length; i++) bar.Shadows[i].text = text;
            }

            if (!_seen.Contains(key)) _seen.Add(key);
        }

        /// <summary>每帧让血条/数字跟着精灵的移动、突进、抖动一起走。</summary>
        public void Tick()
        {
            foreach (var bar in _bars.Values)
            {
                if (!bar.Root.activeSelf) continue;
                var visualOffset = _actors.VisualOffset(bar.VisualId);
                bar.Root.transform.localPosition = bar.Center + visualOffset;
                bar.LabelRoot.transform.localPosition = bar.LabelCenter + visualOffset;
            }
        }

        /// <summary>死亡事件到达时立即隐藏该角色，不必等下一次 Render。</summary>
        public void Hide(string actorId)
        {
            if (string.IsNullOrEmpty(actorId)) return;
            if (!_bars.TryGetValue(actorId, out var bar)) return;
            HideBar(bar);
        }

        /// <summary>蛇头死亡：玩家与身体节的血条一起隐藏（不按单个身体节 id 处理）。</summary>
        public void HidePlayer()
        {
            foreach (var pair in _bars)
            {
                if (!pair.Key.StartsWith("player.", StringComparison.Ordinal)) continue;
                HideBar(pair.Value);
            }
        }

        /// <summary>
        /// 同时隐藏血条根节点与数字根节点；池对象保留，之后同一 key 再次出现时直接复用。
        /// </summary>
        private static void HideBar(Bar bar)
        {
            bar.Root.SetActive(false);
            bar.LabelRoot.SetActive(false);
        }

        /// <summary>
        /// 把 HP 转成显示文本，与 HpText 共用同一格式，保证血条内外的数字写法一致。
        /// </summary>
        private static string FormatHp(float value) => HpText.Format(value);

        /// <summary>身体节换位后重写血条与数字的 sortingOrder，保证越靠头的节压在越上面。</summary>
        private static void ApplyLayer(Bar bar, int layer)
        {
            bar.Border.sortingOrder = BorderOrder + layer;
            bar.Background.sortingOrder = BackgroundOrder + layer;
            bar.Fill.sortingOrder = FillOrder + layer;
            for (var i = 0; i < bar.Shadows.Length; i++)
            {
                var renderer = bar.Shadows[i].GetComponent<MeshRenderer>();
                if (renderer != null) renderer.sortingOrder = ShadowOrder + layer;
            }
            var textRenderer = bar.Text.GetComponent<MeshRenderer>();
            if (textRenderer != null) textRenderer.sortingOrder = TextOrder + layer;
        }

        /// <summary>
        /// 按 key 从池中取血条；首次出现时创建描边、背景、填充三层色块，以及数字的四个方向描边。
        /// </summary>
        private Bar Ensure(string key, string visualId, int layer)
        {
            if (_bars.TryGetValue(key, out var existing)) return existing;

            var bar = new Bar { VisualId = visualId };
            var root = new GameObject("hpbar." + key);
            root.transform.SetParent(_parent, false);
            bar.Root = root;

            var border = new GameObject("border");
            border.transform.SetParent(root.transform, false);
            bar.Border = border.AddComponent<SpriteRenderer>();
            bar.Border.sprite = SpriteFactory.White();
            bar.Border.sortingOrder = BorderOrder + layer;
            bar.Border.color = new Color(
                _palette.Background.r, _palette.Background.g, _palette.Background.b, 0.9f);

            var background = new GameObject("background");
            background.transform.SetParent(root.transform, false);
            bar.Background = background.AddComponent<SpriteRenderer>();
            bar.Background.sprite = SpriteFactory.White();
            bar.Background.sortingOrder = BackgroundOrder + layer;
            bar.Background.color = new Color(1f, 1f, 1f, 0.92f);

            var fill = new GameObject("fill");
            fill.transform.SetParent(root.transform, false);
            bar.Fill = fill.AddComponent<SpriteRenderer>();
            bar.Fill.sprite = SpriteFactory.White();
            bar.Fill.sortingOrder = FillOrder + layer;

            // 数字用独立的根节点，直接按“足迹中心”定位，不从血条位置回推。
            var label = new GameObject("hp-label." + key);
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
                bar.Shadows[i] = NewText(label.transform, "hp-outline-" + i, shadowColor, ShadowOrder + layer);
                bar.Shadows[i].transform.localPosition = outline[i];
            }
            bar.Text = NewText(label.transform, "hp-text", Color.white, TextOrder + layer);

            _bars[key] = bar;
            return bar;
        }

        /// <summary>
        /// 创建一个居中对齐、指定排序层的 TextMesh；字号与字符尺寸统一走本类常量。
        /// </summary>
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
