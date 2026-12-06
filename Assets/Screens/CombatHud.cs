using Rougelike.Core.I18n;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>基于 Actor 的局内 HUD：三行文本 + Q/E 空技能槽；每个标签都是一个本地化 key。</summary>
    public sealed class CombatHud : MonoBehaviour
    {
        // 技能槽只做占位：固定尺寸、空槽边框、键位文字，不接任何技能数据。
        private const float SkillSlotWidth = 1.45f;
        private const float SkillSlotHeight = 0.9f;
        private const float SkillSlotGap = 0.18f;
        private const float SkillSlotBorder = 0.035f;
        private const float SkillSlotLabelSize = 0.055f;
        private const int SkillSlotOrder = 10;

        /// <summary>一个空技能槽：Root 是槽位中心，内部只有底色、四边边框和键位文字。</summary>
        private sealed class SkillSlot
        {
            public GameObject Root;
        }

        private Localization _localization;
        private TextMesh _status;
        private TextMesh _intent;
        private TextMesh _hint;
        private SkillSlot _skillQ;
        private SkillSlot _skillE;

        /// <summary>
        /// 创建 CombatHud 组件，挂到指定父节点后立即 Build，返回实例。
        /// </summary>
        public static CombatHud Create(Transform parent, Localization localization, int columns, int rows, Palette palette)
        {
            var go = new GameObject("CombatHud");
            if (parent != null) go.transform.SetParent(parent, false);
            var hud = go.AddComponent<CombatHud>();
            hud.Build(localization, columns, rows, palette);
            return hud;
        }

        /// <summary>
        /// 缓存本地化与字体，创建状态、意图、提示三行文本与 Q/E 空技能槽，
        /// 并按棋盘列数、行数排在棋盘上方。
        /// </summary>
        public void Build(Localization localization, int columns, int rows, Palette palette)
        {
            _localization = localization;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _status = NewText("status", font, palette.SnakeHead);
            _intent = NewText("intent", font, palette.Hazard);
            _hint = NewText("hint", font, palette.Food);

            var top = rows + 2.4f;
            _status.transform.localPosition = new Vector3(0f, top, 0f);
            _intent.transform.localPosition = new Vector3(0f, top - 0.7f, 0f);
            _hint.transform.localPosition = new Vector3(0f, top - 1.4f, 0f);

            _skillQ = BuildSkillSlot("skill_q", "ui.hud.skill.q", font, palette);
            _skillE = BuildSkillSlot("skill_e", "ui.hud.skill.e", font, palette);
            LayoutSkillSlots(columns, rows);
        }

        /// <summary>
        /// 按 RunState 刷新三行 HUD：关卡、血量、回合、武器冷却与行动点，敌人意图，以及死亡/清层提示。
        /// </summary>
        public void Render(RunState run, string chapterId, string levelId)
        {
            if (_status == null || run == null) return;

            // 关卡尺寸来自 levels.json，不同棋盘宽度下技能槽都要贴着右上角。
            LayoutSkillSlots(run.Board.Columns, run.Board.Rows);

            _status.text = string.Join("   ",
                _localization.T("ui.combat.level", $"{chapterId}-{levelId}"),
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
            else if (run.Status == RunStatus.Cleared) _hint.text = _localization.T("ui.combat.cleared");
            else _hint.text = "";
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
