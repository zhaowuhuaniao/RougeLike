using System;
using System.Collections.Generic;

namespace Rougelike.Model.Ai
{
    /// <summary>一个决策树节点。Tick 是纯求值：没有 Running，也不保存状态。</summary>
    public abstract class BtNode
    {
        /// <summary>求值一次：成功时用 intent 返回要执行的意图，失败时 intent 无意义。</summary>
        public abstract bool Tick(BtContext context, out Intent intent);
    }

    /// <summary>从左到右；第一个成功者胜出。全部失败即为失败。</summary>
    public sealed class SelectorNode : BtNode
    {
        private readonly IReadOnlyList<BtNode> _children;

        /// <summary>构造选择节点；children 为 null 时按空列表处理（恒失败）。</summary>
        public SelectorNode(IReadOnlyList<BtNode> children)
        {
            _children = children ?? Array.Empty<BtNode>();
        }

        /// <summary>从左到右求值，第一个成功的子节点即为结果；全失败时返回 false 与 None。</summary>
        public override bool Tick(BtContext context, out Intent intent)
        {
            foreach (var child in _children)
                if (child.Tick(context, out intent)) return true;
            intent = Intent.None;
            return false;
        }
    }

    /// <summary>所有子节点都必须成功；任一失败即中止并清空意图。</summary>
    public sealed class SequenceNode : BtNode
    {
        private readonly IReadOnlyList<BtNode> _children;

        /// <summary>构造顺序节点；children 为 null 时按空列表处理（空序列视为成功）。</summary>
        public SequenceNode(IReadOnlyList<BtNode> children)
        {
            _children = children ?? Array.Empty<BtNode>();
        }

        /// <summary>
        /// 逐个求值；任一子节点失败即整体失败并清空意图。
        /// 成功时取最后一个带 SkillId 的意图——条件节点不产生意图，不会覆盖动作。
        /// </summary>
        public override bool Tick(BtContext context, out Intent intent)
        {
            var result = Intent.None;
            foreach (var child in _children)
            {
                if (!child.Tick(context, out var childIntent))
                {
                    intent = Intent.None;
                    return false;
                }
                if (!string.IsNullOrEmpty(childIntent.SkillId)) result = childIntent;
            }
            intent = result;
            return true;
        }
    }

    /// <summary>读取一个已注册的谓词；从不产生意图。</summary>
    public sealed class ConditionNode : BtNode
    {
        private readonly Func<BtContext, bool> _predicate;

        /// <summary>绑定谓词函数；predicateId 只用于调试/报错定位，可为 null。</summary>
        public ConditionNode(Func<BtContext, bool> predicate, string predicateId = null)
        {
            _predicate = predicate;
            PredicateId = predicateId;
        }

        public string PredicateId { get; }

        /// <summary>只判真伪，从不产生意图；predicate 为 null 时按失败处理。</summary>
        public override bool Tick(BtContext context, out Intent intent)
        {
            intent = Intent.None;
            return _predicate != null && _predicate(context);
        }
    }

    /// <summary>为已注册的技能产生意图。</summary>
    public sealed class ActionNode : BtNode
    {
        private readonly Func<BtContext, Intent> _decide;

        /// <summary>绑定技能 id 与其决策函数（由 SkillRegistry 提供）。</summary>
        public ActionNode(string skillId, Func<BtContext, Intent> decide)
        {
            SkillId = skillId;
            _decide = decide;
        }

        public string SkillId { get; }

        /// <summary>调用决策函数产生意图；决策函数缺失时退化为该技能的 idle 意图。</summary>
        public override bool Tick(BtContext context, out Intent intent)
        {
            intent = _decide != null ? _decide(context) : Intent.Idle(SkillId);
            return true;
        }
    }

    /// <summary>加权随机节点的一个分支：子节点 + 相对权重（至少 1）。</summary>
    public sealed class WeightedChild
    {
        /// <summary>构造分支；权重小于 1 时按 1 处理，避免零权重/负权重破坏抽取。</summary>
        public WeightedChild(BtNode node, int weight)
        {
            Node = node;
            Weight = Math.Max(1, weight);
        }

        public BtNode Node { get; }
        public int Weight { get; }
    }

    /// <summary>在上下文的“每敌人”随机流上做一次加权抽取，然后求值被选中的子节点。</summary>
    public sealed class WeightedRandomNode : BtNode
    {
        private readonly IReadOnlyList<WeightedChild> _children;

        /// <summary>构造加权随机节点；children 为 null 时按空列表处理（恒失败）。</summary>
        public WeightedRandomNode(IReadOnlyList<WeightedChild> children)
        {
            _children = children ?? Array.Empty<WeightedChild>();
        }

        /// <summary>
        /// 按权重和 roll 一次 [0,total)，再按顺序扣减权重选出分支；被选中的子节点失败
        /// 时整体失败（不重抽），保证“抽中谁就是谁”，决策可复现。
        /// </summary>
        public override bool Tick(BtContext context, out Intent intent)
        {
            intent = Intent.None;
            if (_children.Count == 0) return false;

            // 权重和至少为 1（构造时已钳制）；随机流来自 BtContext，按敌人/回合隔离。
            var total = 0;
            foreach (var child in _children) total += child.Weight;
            var roll = context.Random.Next(Math.Max(1, total));
            foreach (var child in _children)
            {
                roll -= child.Weight;
                if (roll < 0) return child.Node.Tick(context, out intent);
            }
            return _children[_children.Count - 1].Node.Tick(context, out intent);
        }
    }

    /// <summary>技能冷却仍在倒计时时失败；否则求值子节点。</summary>
    public sealed class CooldownGateNode : BtNode
    {
        private readonly BtNode _child;

        /// <summary>绑定技能 id 与受门控影响的子节点。</summary>
        public CooldownGateNode(string skillId, BtNode child)
        {
            SkillId = skillId;
            _child = child;
        }

        public string SkillId { get; }

        /// <summary>冷却未结束时直接失败且不产生意图；冷却结束才求值子节点。</summary>
        public override bool Tick(BtContext context, out Intent intent)
        {
            intent = Intent.None;
            if (context.Cooldown(SkillId) > 0) return false;
            return _child != null && _child.Tick(context, out intent);
        }
    }

    /// <summary>技能已连续执行 N 回合时失败；否则求值子节点。</summary>
    public sealed class MaxConsecutiveNode : BtNode
    {
        private readonly BtNode _child;

        /// <summary>绑定技能 id 与受门控影响的子节点。</summary>
        public MaxConsecutiveNode(string skillId, BtNode child)
        {
            SkillId = skillId;
            _child = child;
        }

        public string SkillId { get; }

        /// <summary>
        /// 技能未注册、未配置连续上限，或已达上限时失败；否则求值子节点。
        /// 计数由引擎在每次实际触发后写入，这里只读。
        /// </summary>
        public override bool Tick(BtContext context, out Intent intent)
        {
            intent = Intent.None;
            if (!SkillRegistry.TryGet(SkillId, out var def) || def.MaxConsecutive <= 0) return false;
            if (context.Consecutive(SkillId) >= def.MaxConsecutive) return false;
            return _child != null && _child.Tick(context, out intent);
        }
    }

    /// <summary>行为树的固定入口：把“根为空 / 整棵树失败”统一收敛为 idle 意图。</summary>
    public static class BtRunner
    {
        /// <summary>执行一次完整求值。树失败时得到 idle 意图。</summary>
        public static Intent Tick(BtNode root, BtContext context)
            => root != null && root.Tick(context, out var intent) ? intent : Intent.None;
    }
}
