using System.Collections.Generic;
using Rougelike.Model;
using Rougelike.Model.Content;

namespace Rougelike.Game
{
    /// <summary>一次完整游玩：沿章节顺序 A→B 推进，记录本局统计并结算。</summary>
    public sealed class CombatSession
    {
        private readonly List<(string Chapter, string Level)> _order = new List<(string, string)>();
        private int _index;
        private int _carryHp = -1;

        /// <summary>上一关清层时的蛇身快照；首关为 null，按本关配置重建。</summary>
        private BodyCarry _carryBody;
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

        /// <summary>已通关最后一张编排关卡：本局抵达结局。</summary>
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

        /// <summary>玩家按 E 跳过本回合：不移动、不攻击，环境阶段照常结算。</summary>
        public CombatTurnResult Wait()
        {
            var result = Engine.Wait();
            Stats.RunGold = Run.RunGold;
            Stats.RemainingSegments = Run.Player.Body?.Count ?? 0;
            return result;
        }

        /// <summary>在关卡清空后调用：前往下一张编排关卡。</summary>
        public bool TryAdvance()
        {
            if (Run.Status != RunStatus.Cleared || !HasNextLevel) return false;
            Stats.LevelsCleared++;
            _carryHp = Run.Player.Hp;
            _carryBody = BodyCarry.Capture(Run.Player.Body);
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
            // 跨关携带总长度与各节装备；首关 _carryBody 为 null，沿用关卡配置。
            Run = LevelBuilder.Create(level, _config, Content.Weapons, Seed + index, _carryHp,
                Content.Equipment, Content.Items, Content.Units,
                _carryBody?.BodyLength ?? -1, _carryBody?.Equipment);
            Engine = new TurnEngine(Run);
        }
    }
}
