using System.Collections.Generic;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.Game
{
    /// <summary>One playthrough: walks the chapter order A→B, keeps run stats and settles.</summary>
    public sealed class CombatSession
    {
        private readonly List<(string Chapter, string Level)> _order = new List<(string, string)>();
        private int _index;
        private int _carryHp = -1;
        private readonly GameConfig _config;

        public Shop Shop { get; } = Shop.CreateDefault();

        public CombatSession(ContentBundle content, MetaProgression meta, int seed)
        {
            Content = content;
            Meta = meta;
            Seed = seed;
            _config = MetaBoosts.Apply(content.Config, meta, content.Progression);
            BuildOrder();
            LoadIndex(0);
        }

        public ContentBundle Content { get; }
        public MetaProgression Meta { get; }
        public RunStats Stats { get; } = new RunStats();
        public RunState Run { get; private set; }
        public TurnEngine Engine { get; private set; }
        public string ChapterId { get; private set; }
        public string LevelId { get; private set; }
        public int Seed { get; }
        public int LevelIndex => _index;
        public int LevelCount => _order.Count;
        public bool HasNextLevel => _index + 1 < _order.Count;

        /// <summary>Cleared the last authored level: the run reached its ending.</summary>
        public bool IsAtEnding => Run.Status == RunStatus.Cleared && !HasNextLevel;

        public string EndingKey
        {
            get
            {
                if (Content.Chapters.TryGet(ChapterId, out var chapter)) return chapter.EndingKey;
                return null;
            }
        }

        public CombatTurnResult Move(Direction direction)
        {
            var result = Engine.Move(direction);
            if (result.EnemyKilled) Stats.Kills++;
            Stats.RunGold = Run.RunGold;
            Stats.RemainingSegments = Run.Player.Body?.Count ?? 0;
            return result;
        }

        /// <summary>Called when the level is cleared: moves to the next authored level.</summary>
        public bool TryAdvance()
        {
            if (Run.Status != RunStatus.Cleared || !HasNextLevel) return false;
            Stats.LevelsCleared++;
            _carryHp = Run.Player.Hp;
            LoadIndex(_index + 1);
            return true;
        }

        public bool TryBuy(string offerId, out string error) => Shop.TryBuy(offerId, Run, Stats, out error);

        public RunSettlement Settle() => RunSettlement.From(Stats, Run.Status != RunStatus.Dead);

        private void BuildOrder()
        {
            var chapterId = "A";
            while (Content.Chapters.TryGet(chapterId, out var chapter))
            {
                foreach (var levelId in chapter.Levels) _order.Add((chapter.Id, levelId));
                if (chapter.IsFinal || chapter.Next.Count == 0) break;
                chapterId = chapter.Next[0];
            }
        }

        private void LoadIndex(int index)
        {
            _index = index;
            var entry = _order[index];
            ChapterId = entry.Chapter;
            LevelId = entry.Level;
            Content.Levels.TryGet(LevelId, out var level);
            Run = LevelBuilder.Create(level, _config, Content.Weapons, Seed + index, _carryHp, Content.Equipment, Content.Items, Content.Units);
            Engine = new TurnEngine(Run);
        }
    }
}
