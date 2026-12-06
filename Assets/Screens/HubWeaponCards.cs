using System;
using System.Collections.Generic;
using System.Text;
using Rougelike.Core.I18n;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// Hub 的三张武器卡：每张显示武器名称 + 一行简短描述，选中卡用亮色边框与底部色条标记。
    /// 这一层只负责摆放、绘制与命中，选中 id 与 profile 落盘由 Game 层维护；
    /// 卡片文案全部取自 <see cref="WeaponDef.NameKey"/> / <see cref="WeaponDef.DescKey"/>，不写死文字。
    /// </summary>
    public sealed class HubWeaponCards : MonoBehaviour
    {
        /// <summary>卡片尺寸与间距；三张卡横排在标题下方、按钮上方。</summary>
        public const float CardWidth = 3.7f;
        public const float CardHeight = 0.95f;
        private const float CardGap = 0.25f;
        private const float CardCenterY = 2.05f;
        private const float BorderWidth = 0.07f;
        private const float SelectionBarHeight = 0.08f;
        private const float TextInset = 0.18f;

        // 字号沿用 Hub 的小字规格：名称 0.05、描述 0.026；描述严格只占一行，超长截断。
        private const float NameSize = 0.05f;
        private const float DescriptionSize = 0.026f;
        private const int MaxDescriptionLines = 1;

        // 卡片整体压在 Hub 面板之上、按钮文字之下；三张卡之间互不重叠。
        private const int CardBorderOrder = 12;
        private const int CardFillOrder = 13;
        private const int CardBarOrder = 14;
        private const int CardTextOrder = 15;

        // TextMesh 的 fontSize 固定 80；经验换算：1 个单位字号约等于 8 个世界单位行高，
        // 宽字符（中日韩）按 1 个行高、窄字符（ASCII）按 0.55 个行高估算，用于换行。
        private const float LineHeightPerSize = 8f;
        private const float WideCharRatio = 1f;
        private const float NarrowCharRatio = 0.55f;
        private const float SpaceRatio = 0.3f;

        /// <summary>一张卡的显示对象：底、边框、底部选中条、名称与描述。</summary>
        private sealed class Card
        {
            public string Id;
            public GameObject Root;
            public SpriteRenderer Border;
            public SpriteRenderer Fill;
            public SpriteRenderer SelectionBar;
            public TextMesh Name;
            public TextMesh Description;
        }

        private readonly List<Card> _cards = new List<Card>();
        private Palette _palette;
        private Localization _localization;
        private Font _font;
        private GameObject _content;
        private string _selectedId;

        /// <summary>当前高亮的武器 id；没有卡时为 null。</summary>
        public string SelectedWeaponId => _selectedId;

        /// <summary>当前建立的卡片数量。</summary>
        public int Count => _cards.Count;

        /// <summary>创建卡片容器并立即 Build，返回实例。</summary>
        public static HubWeaponCards Create(Transform parent, Palette palette, Localization localization)
        {
            var go = new GameObject("HubWeaponCards");
            if (parent != null) go.transform.SetParent(parent, false);
            var cards = go.AddComponent<HubWeaponCards>();
            cards.Build(palette, localization);
            return cards;
        }

        /// <summary>缓存调色板/文案表，并建立卡片父节点；卡片本身由 SetWeapons 按内容创建。</summary>
        public void Build(Palette palette, Localization localization)
        {
            _palette = palette ?? new Palette();
            _localization = localization ?? new Localization();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _content = new GameObject("content");
            _content.transform.SetParent(transform, false);
        }

        /// <summary>
        /// 按传入顺序建立三张卡（数量由调用方决定，Hub 固定传三把可选武器），
        /// 并立即按 selectedWeaponId 刷新选中态。重建时先清掉旧卡，避免重复点击后叠层。
        /// </summary>
        public void SetWeapons(IReadOnlyList<WeaponDef> weapons, string selectedWeaponId)
        {
            ClearCards();
            _selectedId = selectedWeaponId;
            if (weapons == null || weapons.Count == 0) return;

            // 三张卡整体居中：总宽 = 卡宽 * 张数 + 间距 * (张数 - 1)。
            var totalWidth = weapons.Count * CardWidth + (weapons.Count - 1) * CardGap;
            var startX = -totalWidth * 0.5f + CardWidth * 0.5f;
            for (var i = 0; i < weapons.Count; i++)
            {
                var def = weapons[i];
                if (def == null || string.IsNullOrEmpty(def.Id)) continue;
                _cards.Add(BuildCard(def, startX + i * (CardWidth + CardGap)));
            }

            ApplySelection();
        }

        /// <summary>只切换高亮，不重建卡片；Game 层点击卡片后调用。</summary>
        public void SetSelectedWeapon(string weaponId)
        {
            _selectedId = weaponId;
            ApplySelection();
        }

        /// <summary>
        /// 卡片命中测试：返回鼠标落在哪把武器上，空白处返回 null。
        /// 这是 HubView.HitTest 判定 <see cref="HubAction.Weapon"/> 后取武器 id 的接口。
        /// </summary>
        public string HitTest(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            for (var i = 0; i < _cards.Count; i++)
            {
                var center = _cards[i].Root.transform.localPosition;
                if (Mathf.Abs(local.x - center.x) <= CardWidth * 0.5f &&
                    Mathf.Abs(local.y - center.y) <= CardHeight * 0.5f)
                    return _cards[i].Id;
            }
            return null;
        }

        /// <summary>第 index 张卡中心的世界坐标，供 --shot 模拟一次真实点击。</summary>
        public Vector3 CardWorld(int index)
        {
            if (index < 0 || index >= _cards.Count) return transform.position;
            return _cards[index].Root.transform.position;
        }

        /// <summary>第 index 张卡的武器 id；越界返回 null。</summary>
        public string CardId(int index)
        {
            return index >= 0 && index < _cards.Count ? _cards[index].Id : null;
        }

        /// <summary>第 index 张卡显示的名称 + 描述，供 --shot 日志确认文案来自 ui.csv。</summary>
        public string CardText(int index)
        {
            if (index < 0 || index >= _cards.Count) return string.Empty;
            var card = _cards[index];
            return $"{card.Name.text} | {card.Description.text.Replace('\n', '/')}";
        }

        /// <summary>按当前选中 id 刷新边框、底色、底部色条与文字颜色。</summary>
        private void ApplySelection()
        {
            foreach (var card in _cards)
            {
                var selected = string.Equals(card.Id, _selectedId, StringComparison.Ordinal);
                // 选中卡：亮色边框 + 亮色底部色条 + 略提亮的底色；未选中卡保持面板同色。
                card.Border.color = selected ? _palette.SnakeHead : _palette.Wall;
                card.Fill.color = selected
                    ? Color.Lerp(_palette.Open, _palette.SnakeHead, 0.16f)
                    : _palette.Open;
                card.SelectionBar.color = selected ? _palette.SnakeHead : _palette.Wall;
                card.Name.color = selected ? _palette.SnakeHead : _palette.Stairs;
                card.Description.color = selected ? _palette.Stairs : _palette.Wall;
            }
        }

        /// <summary>建立一张卡：外边框、内底、底部选中条、名称与已换行的描述。</summary>
        private Card BuildCard(WeaponDef def, float x)
        {
            var card = new Card
            {
                Id = def.Id,
                Root = new GameObject("weapon_" + def.Id)
            };
            card.Root.transform.SetParent(_content.transform, false);
            card.Root.transform.localPosition = new Vector3(x, CardCenterY, 0f);

            card.Border = NewSprite("border", card.Root.transform, _palette.Wall, CardBorderOrder);
            card.Border.transform.localScale = new Vector3(CardWidth, CardHeight, 1f);

            card.Fill = NewSprite("fill", card.Root.transform, _palette.Open, CardFillOrder);
            card.Fill.transform.localScale = new Vector3(
                CardWidth - BorderWidth * 2f, CardHeight - BorderWidth * 2f, 1f);

            // 底部色条紧贴内底的下沿；选中时变亮，是除边框外的第二重选中提示。
            card.SelectionBar = NewSprite("selection_bar", card.Root.transform, _palette.Wall, CardBarOrder);
            card.SelectionBar.transform.localPosition = new Vector3(
                0f, -CardHeight * 0.5f + BorderWidth + SelectionBarHeight * 0.5f, 0f);
            card.SelectionBar.transform.localScale = new Vector3(
                CardWidth - BorderWidth * 2f, SelectionBarHeight, 1f);

            card.Name = NewText("name", card.Root.transform, NameSize, _palette.Stairs);
            card.Name.transform.localPosition = new Vector3(0f, 0.2f, -0.2f);
            card.Name.text = _localization.T(def.NameKey);

            card.Description = NewText("description", card.Root.transform, DescriptionSize, _palette.Wall);
            card.Description.transform.localPosition = new Vector3(0f, -0.24f, -0.2f);
            card.Description.text = WrapDescription(_localization.T(def.DescKey));
            return card;
        }

        /// <summary>清掉旧卡对象；编辑器截图/批量模式下必须用 DestroyImmediate，否则会报错。</summary>
        private void ClearCards()
        {
            foreach (var card in _cards)
            {
                if (card.Root == null) continue;
                // 先隐藏再销毁：Destroy 在播放模式是帧末生效，避免同一帧新旧卡叠在一起。
                card.Root.SetActive(false);
                if (Application.isPlaying) Destroy(card.Root);
                else DestroyImmediate(card.Root);
            }
            _cards.Clear();
        }

        /// <summary>
        /// 把描述按卡片可用宽度折成最多一行；超出的部分截断并补 ui.hub.weapon.more（省略号）。
        /// 换行完全按传入文案计算，中文按宽字符、英文/数字按窄字符估算，不硬编码任何描述。
        /// </summary>
        private string WrapDescription(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var maxWidth = CardWidth - TextInset * 2f;
            var lines = new List<string>();
            var current = new StringBuilder();
            var currentWidth = 0f;

            for (var i = 0; i < text.Length;)
            {
                if (text[i] == '\n')
                {
                    FlushLine(lines, current);
                    currentWidth = 0f;
                    i++;
                    continue;
                }

                // 按“空格”或“非空格连续串”切词：英文按词换行，中文整段没有空格，
                // 会落到下面的逐字拆分分支里。
                var isSpace = text[i] == ' ';
                var start = i;
                while (i < text.Length && text[i] != '\n' && (text[i] == ' ') == isSpace) i++;
                var token = text.Substring(start, i - start);
                var tokenWidth = Measure(token);

                if (isSpace)
                {
                    // 行首不保留空格；行中保留一个空格参与宽度计算。
                    if (current.Length > 0)
                    {
                        current.Append(' ');
                        currentWidth += tokenWidth;
                    }
                    continue;
                }

                if (current.Length > 0 && currentWidth + tokenWidth > maxWidth)
                {
                    FlushLine(lines, current);
                    currentWidth = 0f;
                }

                if (tokenWidth <= maxWidth)
                {
                    current.Append(token);
                    currentWidth += tokenWidth;
                }
                else
                {
                    AppendChars(token, maxWidth, lines, current, ref currentWidth);
                }
            }
            FlushLine(lines, current);

            if (lines.Count == 0) return string.Empty;
            if (lines.Count <= MaxDescriptionLines) return string.Join("\n", lines);

            // 只保留允许的行数；最后一行按剩余宽度截断并补省略号。
            var kept = lines.GetRange(0, MaxDescriptionLines);
            kept[MaxDescriptionLines - 1] = FitWithEllipsis(kept[MaxDescriptionLines - 1], maxWidth);
            return string.Join("\n", kept);
        }

        /// <summary>把一个超长词（中文长句/超长英文单词）逐字塞进当前行，越界就换行。</summary>
        private void AppendChars(string token, float maxWidth, List<string> lines,
            StringBuilder current, ref float currentWidth)
        {
            foreach (var c in token)
            {
                var width = CharWidth(c);
                if (current.Length > 0 && currentWidth + width > maxWidth)
                {
                    FlushLine(lines, current);
                    currentWidth = 0f;
                }
                current.Append(c);
                currentWidth += width;
            }
        }

        /// <summary>把当前行收进结果并清空；空行不写入，避免描述开头/结尾多出空行。</summary>
        private static void FlushLine(List<string> lines, StringBuilder current)
        {
            if (current.Length == 0) return;
            lines.Add(current.ToString().TrimEnd());
            current.Clear();
        }

        /// <summary>最后一行按宽度截断，并补上本地化的省略号；省略号宽度也计入预算。</summary>
        private string FitWithEllipsis(string line, float maxWidth)
        {
            var suffix = _localization.T("ui.hub.weapon.more");
            var suffixWidth = Measure(suffix);
            var width = 0f;
            var cut = 0;
            while (cut < line.Length)
            {
                var next = width + CharWidth(line[cut]);
                if (next + suffixWidth > maxWidth) break;
                width = next;
                cut++;
            }
            return line.Substring(0, cut).TrimEnd() + suffix;
        }

        /// <summary>估算一段文字的宽度：宽字符 1 个行高、窄字符 0.55 个行高。</summary>
        private static float Measure(string text)
        {
            var width = 0f;
            if (string.IsNullOrEmpty(text)) return width;
            foreach (var c in text) width += CharWidth(c);
            return width;
        }

        /// <summary>单个字符的估算宽度；空格按 0.3 个行高，给换行留出安全余量。</summary>
        private static float CharWidth(char c)
        {
            var lineHeight = DescriptionSize * LineHeightPerSize;
            if (c == ' ') return lineHeight * SpaceRatio;
            return lineHeight * (IsWide(c) ? WideCharRatio : NarrowCharRatio);
        }

        /// <summary>是否为宽字符（CJK、全角标点）；这类字符在等宽估算里按 1 个行高计算。</summary>
        private static bool IsWide(char c)
        {
            return c >= 0x2E80;
        }

        /// <summary>创建使用共用白色精灵的 SpriteRenderer，统一设置颜色与排序层。</summary>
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

        /// <summary>创建卡片文字：居中、固定字号与排序层。</summary>
        private TextMesh NewText(string name, Transform parent, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMesh>();
            text.font = _font;
            text.fontSize = 80;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            text.text = string.Empty;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = CardTextOrder;
            return text;
        }
    }
}
