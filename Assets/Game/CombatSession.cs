using System;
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

        /// <summary>上一关清层时的完整跨关快照（角色状态 + 局内资源）；首关为 null，按本关配置重建。</summary>
        private RunCarry _carry;
        private readonly GameConfig _config;

        public Shop Shop { get; } = Shop.CreateDefault();

        /// <summary>
        /// 新建一局：先把局外成长叠加到配置上，再按章节顺序载入第一关。
        /// startingWeaponId 是 Hub 选中的开局武器；为空时沿用 game.json 的默认武器。
        /// MetaBoosts.Apply 返回的是配置副本，覆盖 PlayerWeapon 不会改动基础内容。
        /// </summary>
        public CombatSession(ContentBundle content, MetaProgression meta, int seed, string startingWeaponId = null)
        {
            Content = content;
            Meta = meta;
            Seed = seed;
            _config = MetaBoosts.Apply(content.Config, meta, content.Progression);
            // 首关由 LevelBuilder 按 _config.Combat.PlayerWeapon 建武器；后续关仍走 RunCarry.WeaponId。
            if (!string.IsNullOrEmpty(startingWeaponId)) _config.Combat.PlayerWeapon = startingWeaponId;
            BuildOrder();
            LoadIndex(0);
        }

        /// <summary>
        /// 从存档恢复：沿用存档里的种子与编排序号，用跨关快照重建该关开局；
        /// 地图/敌人按种子重新生成，玩家与局内资源按快照恢复。
        /// 构造函数不向外抛异常，失败时由 <see cref="TryResume"/> 返回错误文本。
        /// </summary>
        private CombatSession(ContentBundle content, MetaProgression meta, int seed, int startLevelIndex,
            RunCarry carry, RunStats stats, List<(string Chapter, string Level)> order)
        {
            Content = content;
            Meta = meta;
            Seed = seed;
            Stats = stats ?? new RunStats();
            _config = MetaBoosts.Apply(content.Config, meta, content.Progression);
            _order.AddRange(order);
            // 必须在 LoadIndex 之前挂上快照：LevelBuilder 靠它重建蛇头/身体节/武器/金币/道具。
            _carry = carry;
            LoadIndex(startLevelIndex);
        }

        /// <summary>
        /// 无异常恢复入口：校验关卡序号后按存档种子与快照重建会话。
        /// 失败时 error 给出可读原因，session 为 null；调用方负责提示/删除坏档。
        /// </summary>
        public static bool TryResume(ContentBundle content, MetaProgression meta, int seed, int levelIndex,
            RunCarry carry, RunStats stats, out CombatSession session, out string error)
        {
            session = null;
            error = null;
            if (content?.Config == null)
            {
                error = "content is not loaded";
                return false;
            }
            if (carry == null)
            {
                error = "run save has no carry snapshot";
                return false;
            }

            var order = BuildOrder(content);
            if (levelIndex < 0 || levelIndex >= order.Count)
            {
                error = $"level index {levelIndex} is out of range 0..{order.Count - 1}";
                return false;
            }

            try
            {
                session = new CombatSession(content, meta, seed, levelIndex, carry, stats, order);
                return true;
            }
            catch (Exception ex)
            {
                error = $"cannot restore run: {ex.Message}";
                session = null;
                return false;
            }
        }

        /// <summary>该存档的编排序号是否落在当前章节编排内；供存档校验使用。</summary>
        public static bool IsLevelIndexValid(ContentBundle content, int levelIndex)
        {
            var count = BuildOrder(content).Count;
            return levelIndex >= 0 && levelIndex < count;
        }

        public ContentBundle Content { get; }
        public MetaProgression Meta { get; }

        /// <summary>本局统计；恢复时由存档注入，正常开局使用一份新的空统计。</summary>
        public RunStats Stats { get; set; } = new RunStats();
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

        /// <summary>当前章节在 chapters.json 里登记的结局文案 key；章节缺失时为 null。</summary>
        public string EndingKey
        {
            get
            {
                if (Content.Chapters.TryGet(ChapterId, out var chapter)) return chapter.EndingKey;
                return null;
            }
        }

        /// <summary>执行一次移动/攻击，并把击杀数、金币与剩余蛇身同步进本局统计。</summary>
        public CombatTurnResult Move(Direction direction)
        {
            var result = Engine.Move(direction);
            if (result.EnemyKilled) Stats.Kills++;
            Stats.RunGold = Run.RunGold;
            Stats.RemainingSegments = Run.Player.Body?.Count ?? 0;
            return result;
        }

        /// <summary>玩家按空格跳过本回合：不移动、不攻击，环境阶段照常结算。</summary>
        public CombatTurnResult Wait()
        {
            var result = Engine.Wait();
            Stats.RunGold = Run.RunGold;
            Stats.RemainingSegments = Run.Player.Body?.Count ?? 0;
            return result;
        }

        /// <summary>在关卡清空后调用：把完整角色状态拍成快照，前往下一张编排关卡。</summary>
        public bool TryAdvance()
        {
            if (Run.Status != RunStatus.Cleared || !HasNextLevel) return false;
            Stats.LevelsCleared++;
            _carry = RunCarry.Capture(Run);
            LoadIndex(_index + 1);
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>
        /// 调试/自动化专用：按 levelId 跳到本局编排里的某一关。
        /// 会先把当前角色状态拍成跨关快照，效果等同于从上一关正常推进到目标关；
        /// 正常游玩路径不调用这里。
        /// </summary>
        public bool TryGotoLevel(string levelId, out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(levelId))
            {
                error = "level id is empty";
                return false;
            }
            for (var i = 0; i < _order.Count; i++)
                if (string.Equals(_order[i].Level, levelId, StringComparison.Ordinal))
                    return TryGotoLevel(i, out error);
            error = $"unknown level '{levelId}'";
            return false;
        }

        /// <summary>
        /// 调试/自动化专用：按编排序号跳关。跳过的层数记入 LevelsCleared，
        /// 让结算显示与正常推进到该关时一致；随后用当前快照重建目标关。
        /// </summary>
        public bool TryGotoLevel(int index, out string error)
        {
            error = null;
            if (index < 0 || index >= _order.Count)
            {
                error = $"level index {index} out of range 0..{_order.Count - 1}";
                return false;
            }

            _carry = RunCarry.Capture(Run);
            Stats.LevelsCleared = Math.Max(Stats.LevelsCleared, index);
            LoadIndex(index);
            return true;
        }
#endif

        /// <summary>购买商店 offer：成功则扣掉局内金币并治疗蛇头。</summary>
        public bool TryBuy(string offerId, out string error) => Shop.TryBuy(offerId, Run, Stats, out error);

        /// <summary>按本局统计与存活状态生成结算结果。</summary>
        public RunSettlement Settle() => RunSettlement.From(Stats, Run.Status != RunStatus.Dead);

        /// <summary>沿 chapters.json 的 next 链展开关卡顺序；遇到终章或没有后继就停。</summary>
        private void BuildOrder()
        {
            _order.AddRange(BuildOrder(Content));
        }

        /// <summary>
        /// 只读地展开章节编排，供恢复校验复用；内容尚未加载时返回空列表。
        /// 章节顺序与 BuildOrder 完全一致，不在这里复制一份规则。
        /// </summary>
        private static List<(string Chapter, string Level)> BuildOrder(ContentBundle content)
        {
            var order = new List<(string, string)>();
            if (content?.Chapters == null) return order;

            var chapterId = "A";
            while (content.Chapters.TryGet(chapterId, out var chapter))
            {
                foreach (var levelId in chapter.Levels) order.Add((chapter.Id, levelId));
                if (chapter.IsFinal || chapter.Next.Count == 0) break;
                chapterId = chapter.Next[0];
            }
            return order;
        }

        /// <summary>载入指定序号的关卡，并把上一关的完整跨关快照带进新关卡。</summary>
        private void LoadIndex(int index)
        {
            _index = index;
            var entry = _order[index];
            ChapterId = entry.Chapter;
            LevelId = entry.Level;
            Content.Levels.TryGet(LevelId, out var level);
            // 跨关携带蛇头 HP/最大 HP、身体节当前/最大 HP 与装备、武器、金币、香蕉与道具；
            // 首关 _carry 为 null，沿用关卡配置。
            Run = LevelBuilder.Create(level, _config, Content.Weapons, Seed + index,
                Content.Equipment, Content.Items, Content.Units, _carry);
            // 新关卡的局内金币从快照恢复；先把 HUD/结算用的统计同步过来，
            // 免得第一次移动前显示成 0。
            Stats.RunGold = Run.RunGold;
            Stats.RemainingSegments = Run.Player.Body?.Count ?? 0;
            Engine = new TurnEngine(Run);
        }
    }
}
