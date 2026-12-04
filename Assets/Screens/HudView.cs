using Rougelike.Core.I18n;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// HUD text. Every string is a localization key looked up in ui.csv; no literal UI
    /// text lives here. Uses world-space TextMesh so --shot can render it without a Canvas.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        private TextMesh _status;
        private TextMesh _hint;
        private Localization _localization;
        private int _rows;

        public static HudView Create(Localization localization, int rows, Palette palette, Transform parent)
        {
            var go = new GameObject("HudView");
            if (parent != null) go.transform.SetParent(parent, false);
            var view = go.AddComponent<HudView>();
            view.Build(localization, rows, palette);
            return view;
        }

        public void Build(Localization localization, int rows, Palette palette)
        {
            _localization = localization;
            _rows = rows;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _status = NewText("status", font, palette.SnakeHead);
            _hint = NewText("hint", font, palette.Food);
        }

        public void Render(SnakeRun run, int level)
        {
            if (_status == null || run == null || _localization == null) return;

            var statusKey = run.Status switch
            {
                RunStatus.Dead => "ui.status.dead",
                RunStatus.Cleared => "ui.status.cleared",
                _ => "ui.status.playing"
            };

            _status.text = string.Join("   ",
                _localization.T("ui.hud.level", level),
                _localization.T("ui.hud.turn", run.TurnCount),
                _localization.T("ui.hud.food", run.FoodEaten, run.Config.FoodToDescend),
                _localization.T(statusKey));

            if (run.Status == RunStatus.Playing)
            {
                _hint.text = _localization.T("ui.title");
                return;
            }

            var reasonKey = "ui.death." + run.Cause.ToString().ToLowerInvariant();
            var reason = run.Cause == DeathCause.None ? string.Empty : _localization.T(reasonKey);
            var hintKey = run.Status == RunStatus.Cleared ? "ui.hint.next" : "ui.hint.restart";
            _hint.text = string.IsNullOrEmpty(reason) ? _localization.T(hintKey) : $"{reason}   {_localization.T(hintKey)}";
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

        public void Layout(float boardTopY)
        {
            if (_status != null) _status.transform.localPosition = new Vector3(0f, boardTopY + 1.9f, 0f);
            if (_hint != null) _hint.transform.localPosition = new Vector3(0f, boardTopY + 1.05f, 0f);
        }
    }
}
