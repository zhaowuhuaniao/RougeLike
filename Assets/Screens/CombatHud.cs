using System.Collections.Generic;
using Rougelike.Core.I18n;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>基于 Actor 的局内 HUD：三行文本 + Q/E 空技能槽 + 右上角已获得道具栏；每个标签都是一个本地化 key。</summary>
    public sealed class CombatHud : MonoBehaviour
    {
        // 技能槽只做占位：固定尺寸、空槽边框、键位文字，不接任何技能数据。
        private const float SkillSlotWidth = 1.45f;
        private const float SkillSlotHeight = 0.9f;
        private const float SkillSlotGap = 0.18f;
        private const float SkillSlotBorder = 0.035f;
        private const float SkillSlotLabelSize = 0.055f;
        private const int SkillSlotOrder = 10;

        // 关卡内右上角的退出按钮：位置跟着棋盘尺寸走，点击由 Game 层统一转交。
        private const float ExitButtonWidth = 1.7f;
        private const float ExitButtonHeight = 0.62f;
        private const float ExitButtonInset = 0.05f;
        private const int ExitButtonOrder = 12;

        // 道具栏：右上角横向排开，图标约 0.6 格，数量角标压在图标右下。
        private const float ItemIconSize = 0.62f;
        private const float ItemIconGap = 0.18f;
        // 道具栏贴在棋盘上沿与 Q/E 技能槽之间：状态行和退出按钮占了更上面的位置。
        private const float ItemRowOffsetY = 0.03f;   // 相对棋盘顶边的行高
        private const float ItemCountOffsetX = 0.17f;
        private const float ItemCountOffsetY = -0.18f;
        private const float ItemCountSize = 0.04f;
        private const float ItemBadgeWidth = 0.28f;
        private const float ItemBadgeHeight = 0.19f;
        // 道具栏压住技能槽（10）与战斗数字，但低于覆盖层（50），所以商店/局外画面仍能盖住它。
        private const int ItemOrder = 20;

        /// <summary>一个空技能槽：Root 是槽位中心，内部只有底色、四边边框和键位文字。</summary>
        private sealed class SkillSlot
        {
            public GameObject Root;
        }

        /// <summary>一个已获得道具的显示项：图标 + 数量角标；数量为 0 时整项隐藏。</summary>
        private sealed class ItemEntry
        {
            public GameObject Root;
            public SpriteRenderer Icon;
            public TextMesh Count;
        }

        private Localization _localization;
        private Palette _palette;
        private SpriteLibrary _sprites;
        private Font _font;
        private TextMesh _status;
        private TextMesh _intent;
        private TextMesh _hint;
        // 第一关进入时的一次性提示：显示在棋盘上方、HUD 三行与技能槽下方，不挡输入。
        private TextMesh _tip;
        private float _tipTimer;
        private SkillSlot _skillQ;
        private SkillSlot _skillE;
        private GameObject _exitRoot;
        private Vector3 _exitCenter;
        private readonly List<ItemEntry> _itemEntries = new List<ItemEntry>();

        /// <summary>
        /// 创建 CombatHud 组件，挂到指定父节点后立即 Build，返回实例。
        /// sprites 可为空：为空或读不到贴图时道具图标退回纯色块，不会崩。
        /// </summary>
        public static CombatHud Create(Transform parent, Localization localization, int columns, int rows, Palette palette,
            SpriteLibrary sprites = null)
        {
            var go = new GameObject("CombatHud");
            if (parent != null) go.transform.SetParent(parent, false);
            var hud = go.AddComponent<CombatHud>();
            hud.Build(localization, columns, rows, palette, sprites);
            return hud;
        }

        /// <summary>
        /// 缓存本地化、调色板与贴图库，创建状态、意图、提示三行文本与 Q/E 空技能槽，
        /// 并按棋盘列数、行数排在棋盘上方。
        /// </summary>
        public void Build(Localization localization, int columns, int rows, Palette palette, SpriteLibrary sprites = null)
        {
            _localization = localization;
            _palette = palette;
            _sprites = sprites;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _status = NewText("status", _font, palette.SnakeHead);
            _intent = NewText("intent", _font, palette.Hazard);
            _hint = NewText("hint", _font, palette.Food);

            var top = rows + 2.4f;
            _status.transform.localPosition = new Vector3(0f, top, 0f);
            _intent.transform.localPosition = new Vector3(0f, top - 0.7f, 0f);
            _hint.transform.localPosition = new Vector3(0f, top - 1.4f, 0f);

            // 提示行夹在棋盘上沿与 Q/E 技能槽之间：top-1.95 对应 rows+0.45，不压住任何 HUD。
            _tip = NewText("tip", _font, palette.Food);
            _tip.characterSize = 0.055f;
            _tip.transform.localPosition = new Vector3(0f, rows + 0.45f, 0f);
            HideTip();

            _skillQ = BuildSkillSlot("skill_q", "ui.hud.skill.q", _font, palette);
            _skillE = BuildSkillSlot("skill_e", "ui.hud.skill.e", _font, palette);
            LayoutSkillSlots(columns, rows);
            _exitRoot = BuildExitButton(_font, palette);
            LayoutExitButton(columns, rows);
        }

        /// <summary>
        /// 按 RunState 刷新三行 HUD：关卡、血量、回合、武器冷却与行动点，敌人意图，以及死亡/清层提示。
        /// </summary>
        public void Render(RunState run, string chapterId, string levelId, string endingText = null)
        {
            if (_status == null || run == null) return;

            // 关卡尺寸来自 levels.json，不同棋盘宽度下技能槽与道具栏都要贴着右上角。
            LayoutSkillSlots(run.Board.Columns, run.Board.Rows);
            LayoutExitButton(run.Board.Columns, run.Board.Rows);
            RenderItems(run);

            // 开局房间不显示章节-关卡编号，改用“序章”标题；
            // 武器仍沿用同一条 ui.combat.weapon 文案显示当前武器名。
            // 房间只有 12 列，状态行比正式关卡更挤：整行略缩小并收紧分隔，
            // 避免右端“行动”被退出按钮压住。
            var inRoom = chapterId == "room";
            _status.characterSize = inRoom ? 0.065f : 0.08f;
            var levelText = inRoom
                ? _localization.T("ui.room.title")
                : _localization.T("ui.combat.level", $"{chapterId}-{levelId}");
            _status.text = string.Join(inRoom ? "  " : "   ",
                levelText,
                _localization.T("ui.combat.hp", HpText.Format(run.Player.Hp), HpText.Format(run.Player.MaxHp)),
                _localization.T("ui.combat.turn", run.Turn),
                _localization.T("ui.combat.weapon", _localization.T(run.PlayerWeapon?.Def.NameKey ?? "-"), run.PlayerWeapon?.CooldownRemaining ?? 0),
                _localization.T("ui.combat.actions", run.ActionsLeft, run.ActionsPerTurn));

            var intents = "";
            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                if (intents.Length > 0) intents += " ";
                intents += _localization.T("ui.intent." + enemy.Intent.ToString().ToLowerInvariant());
            }
            // 跳过提示放到第二行末尾：状态行在 960×720 下已经排满，再往后会被裁掉。
            var skip = run.Status == RunStatus.Playing
                ? "   " + _localization.T("ui.combat.skip")
                : string.Empty;
            _intent.text = _localization.T("ui.combat.intents", intents) + skip;

            if (run.Status == RunStatus.Dead) _hint.text = _localization.T("ui.combat.dead");
            else if (run.Status == RunStatus.Cleared)
                // 终章清层没有下一关，不能再提示“走进传送门”；改显示结局文本。
                _hint.text = string.IsNullOrEmpty(endingText)
                    ? _localization.T("ui.combat.cleared")
                    : _localization.T("ui.combat.ending", endingText);
            else _hint.text = "";
        }

        /// <summary>显示一次性提示；seconds 秒后自动隐藏，期间不拦任何输入。</summary>
        public void ShowTip(string text, float seconds)
        {
            if (_tip == null) return;
            _tip.text = text ?? string.Empty;
            _tip.gameObject.SetActive(!string.IsNullOrEmpty(text));
            _tipTimer = seconds > 0f ? seconds : 0f;
        }

        /// <summary>立即收起一次性提示。</summary>
        public void HideTip()
        {
            _tipTimer = 0f;
            if (_tip == null) return;
            _tip.text = string.Empty;
            _tip.gameObject.SetActive(false);
        }

        /// <summary>当前提示文字，供 --shot 与调试检查确认新手提示确实显示过。</summary>
        public string TipText => _tip != null ? _tip.text : string.Empty;

        /// <summary>计时器只在提示可见时推进；用 unscaledDeltaTime，暂停/慢动作下也按真实秒数消失。</summary>
        private void Update()
        {
            if (_tipTimer <= 0f) return;
            _tipTimer -= Time.unscaledDeltaTime;
            if (_tipTimer <= 0f) HideTip();
        }

        /// <summary>
        /// 创建一个空技能槽：半透明底色 + 四条边框 + 键位文字。
        /// 槽位不挂任何技能数据，只负责把 Q/E 预留键位显示出来。
        /// </summary>
        private SkillSlot BuildSkillSlot(string name, string labelKey, Font font, Palette palette)
        {
            var slot = new SkillSlot { Root = new GameObject(name) };
            slot.Root.transform.SetParent(transform, false);

            // 空槽底色比 HUD 背景亮一档，让人看出这是一个可放入技能的凹槽。
            var fillColor = palette.Open;
            fillColor.a = 0.9f;
            var fill = NewSprite("fill", slot.Root.transform, fillColor, SkillSlotOrder);
            fill.transform.localScale = new Vector3(
                SkillSlotWidth - SkillSlotBorder * 2f,
                SkillSlotHeight - SkillSlotBorder * 2f, 1f);

            // 四条边用 1×1 白色精灵拉成细长条，不依赖九宫格或额外贴图。
            var innerHeight = SkillSlotHeight - SkillSlotBorder * 2f;
            var top = SkillSlotHeight * 0.5f - SkillSlotBorder * 0.5f;
            var left = SkillSlotWidth * 0.5f - SkillSlotBorder * 0.5f;
            var topBorder = NewSprite("border_top", slot.Root.transform, palette.Wall, SkillSlotOrder + 1);
            topBorder.transform.localPosition = new Vector3(0f, top, 0f);
            topBorder.transform.localScale = new Vector3(SkillSlotWidth, SkillSlotBorder, 1f);
            var bottom = NewSprite("border_bottom", slot.Root.transform, palette.Wall, SkillSlotOrder + 1);
            bottom.transform.localPosition = new Vector3(0f, -top, 0f);
            bottom.transform.localScale = new Vector3(SkillSlotWidth, SkillSlotBorder, 1f);
            var leftBorder = NewSprite("border_left", slot.Root.transform, palette.Wall, SkillSlotOrder + 1);
            leftBorder.transform.localPosition = new Vector3(-left, 0f, 0f);
            leftBorder.transform.localScale = new Vector3(SkillSlotBorder, innerHeight, 1f);
            var rightBorder = NewSprite("border_right", slot.Root.transform, palette.Wall, SkillSlotOrder + 1);
            rightBorder.transform.localPosition = new Vector3(left, 0f, 0f);
            rightBorder.transform.localScale = new Vector3(SkillSlotBorder, innerHeight, 1f);

            var labelGo = new GameObject("label");
            labelGo.transform.SetParent(slot.Root.transform, false);
            var label = labelGo.AddComponent<TextMesh>();
            label.font = font;
            label.fontSize = 64;
            label.characterSize = SkillSlotLabelSize;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = palette.SnakeHead;
            label.text = _localization.T(labelKey);
            var renderer = labelGo.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = SkillSlotOrder + 2;

            return slot;
        }

        /// <summary>
        /// 把 Q/E 两个槽排在 HUD 底行右侧：右边缘贴棋盘右边缘，Q 在左、E 在右。
        /// 行数、列数来自当前关卡，换棋盘尺寸时槽位跟着走。
        /// </summary>
        private void LayoutSkillSlots(int columns, int rows)
        {
            if (_skillQ == null || _skillE == null) return;

            var y = rows + 2.4f - 1.4f;
            var right = columns - 0.5f;
            var left = right - (SkillSlotWidth * 2f + SkillSlotGap);
            _skillQ.Root.transform.localPosition = new Vector3(left + SkillSlotWidth * 0.5f, y, 0f);
            _skillE.Root.transform.localPosition = new Vector3(left + SkillSlotWidth * 1.5f + SkillSlotGap, y, 0f);
        }

        /// <summary>
        /// 创建右上角退出按钮：底色块 + 内嵌亮块 +「退出」文字。
        /// 按钮只做外观与命中，真正的「放弃本局回开局房间」由 Game 层统一处理。
        /// </summary>
        private GameObject BuildExitButton(Font font, Palette palette)
        {
            var root = new GameObject("exit_button");
            root.transform.SetParent(transform, false);

            var fill = NewSprite("fill", root.transform, palette.Hazard, ExitButtonOrder);
            fill.transform.localScale = new Vector3(ExitButtonWidth, ExitButtonHeight, 1f);
            var inner = NewSprite("inner", root.transform, palette.Wall, ExitButtonOrder + 1);
            inner.transform.localScale = new Vector3(
                ExitButtonWidth - ExitButtonInset * 2f,
                ExitButtonHeight - ExitButtonInset * 2f, 1f);

            var labelGo = new GameObject("label");
            labelGo.transform.SetParent(root.transform, false);
            var label = labelGo.AddComponent<TextMesh>();
            label.font = font;
            label.fontSize = 64;
            label.characterSize = 0.06f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
            label.text = _localization.T("ui.hud.exit");
            var renderer = labelGo.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = ExitButtonOrder + 2;

            return root;
        }

        /// <summary>
        /// 把退出按钮放在棋盘右上角、状态行下方、Q/E 技能槽上方；
        /// 行数、列数来自当前关卡，换棋盘尺寸时按钮跟着走。
        /// </summary>
        private void LayoutExitButton(int columns, int rows)
        {
            if (_exitRoot == null) return;
            _exitCenter = new Vector3(columns - 0.95f, rows + 1.95f, 0f);
            _exitRoot.transform.localPosition = _exitCenter;
        }

        /// <summary>退出按钮中心的世界坐标，供 --shot 模拟一次“屏幕→世界”的真实点击。</summary>
        public Vector3 ExitButtonWorld => _exitRoot != null ? _exitRoot.transform.position : Vector3.zero;

        /// <summary>退出按钮左边缘的本地 x 坐标；道具栏据此把图标排在按钮左侧，避免互相遮挡。</summary>
        public float ExitButtonLeft => _exitCenter.x - ExitButtonWidth * 0.5f;

        /// <summary>
        /// 世界坐标命中测试：鼠标是否落在右上角退出按钮内。
        /// </summary>
        public bool HitExit(Vector3 world)
        {
            if (_exitRoot == null) return false;
            var local = transform.InverseTransformPoint(world);
            return Mathf.Abs(local.x - _exitCenter.x) <= ExitButtonWidth * 0.5f &&
                   Mathf.Abs(local.y - _exitCenter.y) <= ExitButtonHeight * 0.5f;
        }

        /// <summary>
        /// 刷新右上角道具栏：只显示 RunState.ItemCounts 里数量 &gt; 0 的道具，
        /// 多出来的显示项隐藏起来留给下一次拾取复用。
        /// </summary>
        private void RenderItems(RunState run)
        {
            var shown = 0;
            if (run.ItemCounts != null)
            {
                // ItemCounts 是按 id 排序的，横向顺序在多次刷新之间保持稳定。
                foreach (var pair in run.ItemCounts)
                {
                    if (pair.Value <= 0) continue;
                    if (shown >= _itemEntries.Count) _itemEntries.Add(BuildItemEntry());
                    var entry = _itemEntries[shown];
                    entry.Root.SetActive(true);
                    PaintItem(entry, run, pair.Key, pair.Value);
                    shown++;
                }
            }

            for (var i = shown; i < _itemEntries.Count; i++) _itemEntries[i].Root.SetActive(false);
            LayoutItems(shown, run.Board.Columns, run.Board.Rows);
        }

        /// <summary>
        /// 给一个道具显示项换图标与数量：图标走 ItemDef.IconKey → SpriteLibrary，
        /// 贴图缺失时用纯色块占位，数量文字是共用的 ui.item.count 文案。
        /// </summary>
        private void PaintItem(ItemEntry entry, RunState run, string itemId, int count)
        {
            ItemDef def = null;
            if (run.Items != null) run.Items.TryGet(itemId, out def);
            var iconKey = def != null ? def.IconKey : null;
            var sprite = string.IsNullOrEmpty(iconKey) ? null : _sprites?.Get(iconKey);

            if (sprite != null)
            {
                entry.Icon.sprite = sprite;
                entry.Icon.color = Color.white;
            }
            else
            {
                // 没有贴图也要能看出“获得了东西”，用调色板里的食物色纯色块占位。
                entry.Icon.sprite = SpriteFactory.White();
                entry.Icon.color = _palette != null ? _palette.Food : Color.magenta;
            }
            entry.Icon.transform.localScale = new Vector3(ItemIconSize, ItemIconSize, 1f);
            entry.Count.text = _localization.T("ui.item.count", count);
        }

        /// <summary>
        /// 创建一行道具显示项：图标、右下角深色数量角标、角标文字。
        /// 数量文字带深色底，叠在图标右下角时也能读清。
        /// </summary>
        private ItemEntry BuildItemEntry()
        {
            var entry = new ItemEntry { Root = new GameObject("item") };
            entry.Root.transform.SetParent(transform, false);

            entry.Icon = NewSprite("icon", entry.Root.transform, Color.white, ItemOrder);

            var badge = NewSprite("count_bg", entry.Root.transform,
                new Color(0.04f, 0.05f, 0.09f, 0.88f), ItemOrder + 1);
            badge.transform.localPosition = new Vector3(ItemCountOffsetX, ItemCountOffsetY, 0f);
            badge.transform.localScale = new Vector3(ItemBadgeWidth, ItemBadgeHeight, 1f);

            var labelGo = new GameObject("count");
            labelGo.transform.SetParent(entry.Root.transform, false);
            entry.Count = labelGo.AddComponent<TextMesh>();
            entry.Count.font = _font;
            entry.Count.fontSize = 64;
            entry.Count.characterSize = ItemCountSize;
            entry.Count.anchor = TextAnchor.MiddleCenter;
            entry.Count.alignment = TextAlignment.Center;
            entry.Count.color = _palette != null ? _palette.SnakeHead : Color.white;
            entry.Count.text = string.Empty;
            // 角标文字压在图标右下的角标底上，排序层比底再高一档。
            entry.Count.transform.localPosition = new Vector3(ItemCountOffsetX, ItemCountOffsetY, 0f);
            var renderer = labelGo.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = ItemOrder + 2;
            return entry;
        }

        /// <summary>
        /// 把道具图标横向排在右上角：右边缘贴棋盘右边缘，向左扩展；
        /// 行高夹在棋盘上沿与 Q/E 技能槽之间，不盖技能槽、状态行或退出按钮。
        /// </summary>
        private void LayoutItems(int count, int columns, int rows)
        {
            if (count <= 0) return;
            var right = columns - 0.5f;
            var rowWidth = count * ItemIconSize + (count - 1) * ItemIconGap;
            var left = right - rowWidth;
            var y = rows + ItemRowOffsetY;
            for (var i = 0; i < count; i++)
            {
                var x = left + ItemIconSize * 0.5f + i * (ItemIconSize + ItemIconGap);
                _itemEntries[i].Root.transform.localPosition = new Vector3(x, y, 0f);
            }
        }

        /// <summary>
        /// 创建一个使用共用白色精灵的 SpriteRenderer，统一设置颜色与排序层。
        /// </summary>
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

        /// <summary>
        /// 创建左对齐、挂在 HUD 节点下的 TextMesh，供三行文本共用。
        /// </summary>
        private TextMesh NewText(string name, Font font, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = 64;
            text.characterSize = 0.08f;
            // 左上对齐：三行文本按 Build 里的固定 y 偏移向下排，不随文字长度抖动。
            text.anchor = TextAnchor.UpperLeft;
            text.alignment = TextAlignment.Left;
            text.color = color;
            text.text = string.Empty;
            return text;
        }
    }
}
