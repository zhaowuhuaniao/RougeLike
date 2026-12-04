using Rougelike.Model;
using Rougelike.Model.Content;
using Rougelike.Screens;
using UnityEngine;

namespace Rougelike.Bootstrap
{
    /// <summary>
    /// One playable session: Model state plus the view that draws it. The view never
    /// mutates the run; all input goes through Step/TryNextLevel.
    /// </summary>
    public sealed class GameSession
    {
        public GameSession(ContentBundle content, Palette palette, int seed)
        {
            Content = content;
            Palette = palette;
            Seed = seed;
            Level = 1;
            Run = LevelGenerator.CreateRun(content.Config, seed);
        }

        public ContentBundle Content { get; }
        public Palette Palette { get; }
        public SnakeRun Run { get; private set; }
        public BoardView View { get; private set; }
        public int Seed { get; private set; }
        public int Level { get; private set; }

        public static GameSession Create(ContentBundle content, Palette palette, int seed, Transform parent, Camera camera)
        {
            var session = new GameSession(content, palette, seed);
            session.AttachView(parent, camera);
            return session;
        }

        public void AttachView(Transform parent, Camera camera)
        {
            View = BoardView.Create(Run, Palette, parent);
            View.Render(Run);
            if (camera != null) View.ConfigureCamera(camera);
        }

        public TurnResult Step(Direction direction)
        {
            if (Run.Status != RunStatus.Playing) return default;
            var result = Run.Step(direction);
            if (View != null) View.Render(Run);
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
            View = BoardView.Create(Run, Palette, null);
            View.Render(Run);
        }
    }
}
