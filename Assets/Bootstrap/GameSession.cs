using Rougelike.Core.I18n;
using Rougelike.Model;
using Rougelike.Model.Content;
using Rougelike.Screens;
using UnityEngine;

namespace Rougelike.Bootstrap
{
    /// <summary>
    /// One playable session: Model state plus the views that draw it. Views never mutate
    /// the run; all input goes through Step/Restart/TryNextLevel.
    /// </summary>
    public sealed class GameSession
    {
        private Transform _parent;
        private Localization _localization;

        public GameSession(ContentBundle content, Palette palette, Localization localization, int seed)
        {
            Content = content;
            Palette = palette;
            _localization = localization;
            Seed = seed;
            Level = 1;
            Run = LevelGenerator.CreateRun(content.Config, seed);
        }

        public ContentBundle Content { get; }
        public Palette Palette { get; }
        public SnakeRun Run { get; private set; }
        public BoardView View { get; private set; }
        public HudView Hud { get; private set; }
        public int Seed { get; private set; }
        public int Level { get; private set; }

        public static GameSession Create(ContentBundle content, Palette palette, Localization localization, int seed,
            Transform parent, Camera camera)
        {
            var session = new GameSession(content, palette, localization, seed);
            session.AttachView(parent, camera);
            return session;
        }

        public void AttachView(Transform parent, Camera camera)
        {
            _parent = parent;
            View = BoardView.Create(Run, Palette, parent);
            Hud = HudView.Create(_localization, Run.Board.Rows, Palette, parent);
            if (camera != null) View.ConfigureCamera(camera);
            RenderAll();
        }

        public TurnResult Step(Direction direction)
        {
            if (Run.Status != RunStatus.Playing) return default;
            var result = Run.Step(direction);
            RenderAll();
            return result;
        }

        /// <summary>New run, same difficulty; advances the seed so a restart is a new board.</summary>
        public void Restart()
        {
            Seed++;
            Level = 1;
            Rebuild();
        }

        /// <summary>Called when the player steps on the open stairs: next level, same run.</summary>
        public bool TryNextLevel()
        {
            if (Run.Status != RunStatus.Cleared) return false;
            Seed++;
            Level++;
            Rebuild();
            return true;
        }

        private void Rebuild()
        {
            Run = LevelGenerator.CreateRun(Content.Config, Seed);
            if (View != null) Object.Destroy(View.gameObject);
            if (Hud != null) Object.Destroy(Hud.gameObject);
            View = BoardView.Create(Run, Palette, _parent);
            Hud = HudView.Create(_localization, Run.Board.Rows, Palette, _parent);
            RenderAll();
        }

        private void RenderAll()
        {
            View?.Render(Run);
            if (Hud != null)
            {
                Hud.Layout(Run.Board.Rows);
                Hud.Render(Run, Level);
            }
        }
    }
}
