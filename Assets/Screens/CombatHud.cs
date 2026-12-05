using Rougelike.Core.I18n;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>基于 Actor 的局内文本 HUD；每个标签都是一个本地化 key。</summary>
    public sealed class CombatHud : MonoBehaviour
    {
        private Localization _localization;
        private TextMesh _status;
        private TextMesh _intent;
        private TextMesh _hint;

        public static CombatHud Create(Transform parent, Localization localization, int rows, Palette palette)
        {
            var go = new GameObject("CombatHud");
            if (parent != null) go.transform.SetParent(parent, false);
            var hud = go.AddComponent<CombatHud>();
            hud.Build(localization, rows, palette);
            return hud;
        }

        public void Build(Localization localization, int rows, Palette palette)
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
        }

        public void Render(RunState run, string chapterId, string levelId)
        {
            if (_status == null || run == null) return;

            _status.text = string.Join("   ",
                _localization.T("ui.combat.level", $"{chapterId}-{levelId}"),
                _localization.T("ui.combat.hp", HpText.Format(run.Player.Hp), HpText.Format(run.Player.MaxHp)),
                _localization.T("ui.combat.turn", run.Turn),
                _localization.T("ui.combat.weapon", _localization.T(run.PlayerWeapon?.Def.NameKey ?? "-"), run.PlayerWeapon?.CooldownRemaining ?? 0),
                _localization.T("ui.combat.actions", run.ActionsLeft, 1 + (run.ExtraActionTurns > 0 ? 1 : 0)));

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

        private TextMesh NewText(string name, Font font, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var text = go.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = 64;
            text.characterSize = 0.08f;
            text.anchor = TextAnchor.UpperLeft;
            text.alignment = TextAlignment.Left;
            text.color = color;
            text.text = string.Empty;
            return text;
        }
    }
}
