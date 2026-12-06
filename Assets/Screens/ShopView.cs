using System.Collections.Generic;
using Rougelike.Core.I18n;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 商店覆盖面板：每条 offer 一行，显示名称、价格与治疗量，并支持鼠标命中。
    /// 视图只负责绘制与命中，真正的购买仍然回到 Game 层的 BuyOffer → CombatSession.TryBuy。
    /// 面板固定在棋盘内部，不压住上方 HUD 三行文字与 Q/E 技能槽。
    /// </summary>
    public sealed class ShopView : MonoBehaviour
    {
        // 面板尺寸按 15×9 棋盘设计：宽 9.4、高 5.2，居中后上下仍各留出棋盘空间。
        private const float PanelWidth = 9.4f;
        private const float PanelHeight = 5.2f;
        private const float PanelBorder = 0.08f;
        private const float RowWidth = 8.6f;
        private const float RowHeight = 0.92f;
        private const float RowGap = 0.16f;
        private const float RowInset = 0.08f;
        private const float TextInset = 0.22f;

        // 覆盖层原有排序是 50；商店面板与行都压在 50 之上，但仍低于光圈（100）。
        private const int PanelOrder = 60;
        private const int RowBorderOrder = 61;
        private const int RowFillOrder = 62;
        private const int TextOrder = 63;

        /// <summary>一条 offer 的显示对象：底、边框、主文字与右侧状态文字。</summary>
        private sealed class Row
        {
            public GameObject Root;
            public SpriteRenderer Fill;
            public TextMesh Label;
            public TextMesh Status;
        }

        private Localization _localization;
        private Palette _palette;
        private Font _font;
        private Shop _shop;
        private RunStats _stats;
        private RunState _run;
        private TextMesh _title;
        private TextMesh _gold;
        private TextMesh _feedback;
        private readonly List<Row> _rows = new List<Row>();
        private Vector3 _panelCenter;
        private float _firstRowY;

        /// <summary>最近一次显示的反馈文字，供 --shot 与调试接口断言。</summary>
        public string FeedbackText { get; private set; }

        /// <summary>面板顶部世界坐标；--shot 用它确认没有盖住上方 HUD。</summary>
        public float PanelTop => transform.TransformPoint(
            new Vector3(_panelCenter.x, _panelCenter.y + PanelHeight * 0.5f, 0f)).y;

        /// <summary>面板底部世界坐标；--shot 用它确认面板完整落在视口内。</summary>
        public float PanelBottom => transform.TransformPoint(
            new Vector3(_panelCenter.x, _panelCenter.y - PanelHeight * 0.5f, 0f)).y;

        /// <summary>创建商店面板并立即 Build，返回实例。</summary>
        public static ShopView Create(Transform parent, Shop shop, RunStats stats, RunState run,
            int columns, int rows, Palette palette, Localization localization)
        {
            var go = new GameObject("ShopView");
            if (parent != null) go.transform.SetParent(parent, false);
            var view = go.AddComponent<ShopView>();
            view.Build(shop, stats, run, columns, rows, palette, localization);
            return view;
        }

        /// <summary>
        /// 缓存数据并搭建面板：底板、标题、金币行、每条 offer 的行与底部提示。
        /// 所有文案都从 ui.csv 取，代码里不写死商店文字。
        /// </summary>
        public void Build(Shop shop, RunStats stats, RunState run, int columns, int rows,
            Palette palette, Localization localization)
        {
            _shop = shop;
            _stats = stats;
            _run = run;
            _palette = palette ?? new Palette();
            _localization = localization ?? new Localization();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 面板居中在棋盘上，四周都留出格子；顶边远低于 HUD，底边不会越出棋盘。
            _panelCenter = new Vector3((columns - 1) * 0.5f, (rows - 1) * 0.5f, 0f);

            var border = NewSprite("panel_border", transform, _palette.Wall, PanelOrder);
            border.transform.localPosition = _panelCenter;
            border.transform.localScale = new Vector3(PanelWidth + PanelBorder * 2f, PanelHeight + PanelBorder * 2f, 1f);

            var panel = NewSprite("panel", transform, _palette.Open, PanelOrder + 1);
            panel.transform.localPosition = _panelCenter;
            panel.transform.localScale = new Vector3(PanelWidth, PanelHeight, 1f);

            _title = NewText("title", transform, 0.085f, _palette.SnakeHead,
                TextAnchor.MiddleCenter, TextAlignment.Center);
            _title.transform.localPosition = new Vector3(_panelCenter.x, _panelCenter.y + 1.95f, -0.2f);
            _title.text = _localization.T("ui.shop.title");

            _gold = NewText("gold", transform, 0.055f, _palette.Stairs,
                TextAnchor.MiddleCenter, TextAlignment.Center);
            _gold.transform.localPosition = new Vector3(_panelCenter.x, _panelCenter.y + 1.38f, -0.2f);

            // 两行 offer 从标题下方开始向下排；行高固定，行与行之间留 0.16 格。
            _firstRowY = _panelCenter.y + 0.42f;
            if (_shop != null)
            {
                for (var i = 0; i < _shop.Offers.Count; i++) _rows.Add(BuildRow(i));
            }

            _feedback = NewText("feedback", transform, 0.045f, _palette.Stairs,
                TextAnchor.MiddleCenter, TextAlignment.Center);
            _feedback.transform.localPosition = new Vector3(_panelCenter.x, _panelCenter.y - 1.78f, -0.2f);

            Render(_shop, _stats, _run);
            ShowDefaultHint();
        }

        /// <summary>
        /// 按当前金币与生命刷新金币行、每条 offer 的文字与颜色。
        /// 买不起或生命已满的行会变灰，并在右侧显示对应的原因提示。
        /// </summary>
        public void Render(Shop shop, RunStats stats, RunState run)
        {
            if (shop != null) _shop = shop;
            if (stats != null) _stats = stats;
            if (run != null) _run = run;

            if (_gold != null) _gold.text = _localization.T("ui.shop.hint", _stats?.RunGold ?? 0);
            if (_shop == null) return;

            for (var i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                if (i >= _shop.Offers.Count)
                {
                    row.Root.SetActive(false);
                    continue;
                }

                row.Root.SetActive(true);
                var offer = _shop.Offers[i];
                var name = _localization.T(offer.NameKey);
                var line = _localization.T("ui.shop.line", name, offer.Price, offer.Heal);
                row.Label.text = _localization.T("ui.shop.row", i + 1, line);

                var enabled = CanBuy(i);
                var statusKey = StatusKey(i);
                row.Status.text = _localization.T(statusKey);
                row.Label.color = enabled ? _palette.SnakeHead : _palette.Wall;
                row.Status.color = statusKey == "ui.shop.disabled.full"
                    ? _palette.Hazard
                    : statusKey == "ui.shop.disabled.gold" ? _palette.Food : _palette.Stairs;
                row.Fill.color = enabled
                    ? _palette.Open
                    : Color.Lerp(_palette.Open, _palette.Background, 0.55f);
            }
        }

        /// <summary>当前 offer 是否可买：金币够且生命未满。</summary>
        public bool IsOfferEnabled(int index) => index >= 0 && index < _rows.Count && CanBuy(index);

        /// <summary>第 index 行中心的世界坐标，供 --shot 模拟一次“屏幕→世界”的真实点击。</summary>
        public Vector3 OfferWorld(int index)
        {
            if (index < 0 || index >= _rows.Count) return _panelCenter;
            return _rows[index].Root.transform.position;
        }

        /// <summary>第 index 行的主文字，供 --shot 日志确认名称、价格与治疗量都显示了。</summary>
        public string OfferText(int index)
        {
            if (index < 0 || index >= _rows.Count) return string.Empty;
            return _rows[index].Label.text;
        }

        /// <summary>第 index 行右侧的状态文字，供 --shot 日志确认灰态原因。</summary>
        public string OfferStatus(int index)
        {
            if (index < 0 || index >= _rows.Count) return string.Empty;
            return _rows[index].Status.text;
        }

        /// <summary>
        /// 世界坐标命中测试：返回鼠标落在第几条 offer 上，空白处返回 -1。
        /// 只做几何判定，不读鼠标，屏幕→世界换算仍留在 Game 层。
        /// </summary>
        public int HitTest(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            for (var i = 0; i < _rows.Count; i++)
            {
                var center = _rows[i].Root.transform.localPosition;
                if (Mathf.Abs(local.x - center.x) <= RowWidth * 0.5f &&
                    Mathf.Abs(local.y - center.y) <= RowHeight * 0.5f)
                    return i;
            }
            return -1;
        }

        /// <summary>恢复默认底部提示（打开商店或没有新消息时使用）。</summary>
        public void ShowDefaultHint() => ShowFeedback(_localization.T("ui.shop.panel.hint"), _palette.Stairs);

        /// <summary>在底部显示一条反馈（购买成功、金币不足、生命已满等），不阻塞输入。</summary>
        public void ShowFeedback(string text, Color color)
        {
            FeedbackText = text ?? string.Empty;
            if (_feedback == null) return;
            _feedback.text = FeedbackText;
            _feedback.color = color;
        }

        /// <summary>计算第 index 条 offer 的可买状态；没有会话/统计时一律视为不可买。</summary>
        private bool CanBuy(int index)
        {
            if (_shop == null || index < 0 || index >= _shop.Offers.Count) return false;
            if (_stats == null || _run == null) return false;
            var offer = _shop.Offers[index];
            // 生命已满时治疗不会产生效果，界面直接禁止购买，避免白花金币。
            if (_run.Player.Hp >= _run.Player.MaxHp - 0.0001f) return false;
            return _stats.RunGold >= offer.Price;
        }

        /// <summary>根据金币与生命给出右侧状态 key；优先解释“生命已满”。</summary>
        private string StatusKey(int index)
        {
            if (_run != null && _run.Player.Hp >= _run.Player.MaxHp - 0.0001f)
                return "ui.shop.disabled.full";
            if (_shop == null || index < 0 || index >= _shop.Offers.Count) return "ui.shop.disabled.gold";
            if (_stats == null || _stats.RunGold < _shop.Offers[index].Price)
                return "ui.shop.disabled.gold";
            return "ui.shop.click";
        }

        /// <summary>创建一行 offer：边框、底色、左侧主文字与右侧状态文字。</summary>
        private Row BuildRow(int index)
        {
            var row = new Row { Root = new GameObject("offer_" + index) };
            row.Root.transform.SetParent(transform, false);
            row.Root.transform.localPosition = new Vector3(_panelCenter.x, RowY(index), 0f);

            var border = NewSprite("border", row.Root.transform, _palette.Wall, RowBorderOrder);
            border.transform.localScale = new Vector3(RowWidth, RowHeight, 1f);
            row.Fill = NewSprite("fill", row.Root.transform, _palette.Open, RowFillOrder);
            row.Fill.transform.localScale = new Vector3(
                RowWidth - RowInset * 2f, RowHeight - RowInset * 2f, 1f);

            row.Label = NewText("label", row.Root.transform, 0.05f, _palette.SnakeHead,
                TextAnchor.MiddleLeft, TextAlignment.Left);
            row.Label.transform.localPosition = new Vector3(-RowWidth * 0.5f + TextInset, 0f, -0.2f);

            row.Status = NewText("status", row.Root.transform, 0.04f, _palette.Stairs,
                TextAnchor.MiddleRight, TextAlignment.Right);
            row.Status.transform.localPosition = new Vector3(RowWidth * 0.5f - TextInset, 0f, -0.2f);
            return row;
        }

        /// <summary>第 index 行的本地 y：从第一行向下按行高与间距排列。</summary>
        private float RowY(int index) => _firstRowY - index * (RowHeight + RowGap);

        /// <summary>创建一个使用共用白色精灵的 SpriteRenderer，统一设置颜色与排序层。</summary>
        private SpriteRenderer NewSprite(string name, Transform parent, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFactory.White();
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <summary>创建 TextMesh，统一字体、字号、对齐与排序层。</summary>
        private TextMesh NewText(string name, Transform parent, float size, Color color,
            TextAnchor anchor, TextAlignment alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMesh>();
            text.font = _font;
            text.fontSize = 64;
            text.characterSize = size;
            text.anchor = anchor;
            text.alignment = alignment;
            text.color = color;
            text.text = string.Empty;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = TextOrder;
            return text;
        }
    }
}
