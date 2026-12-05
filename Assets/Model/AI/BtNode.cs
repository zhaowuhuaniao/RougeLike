using System;
using System.Collections.Generic;

namespace Rougelike.Model.Ai
{
    /// <summary>One decision-tree node. Tick is a pure evaluation: no Running, no stored state.</summary>
    public abstract class BtNode
    {
        public abstract bool Tick(BtContext context, out Intent intent);
    }

    /// <summary>Left to right; first success wins. All failing means failure.</summary>
    public sealed class SelectorNode : BtNode
    {
        private readonly IReadOnlyList<BtNode> _children;

        public SelectorNode(IReadOnlyList<BtNode> children)
        {
            _children = children ?? Array.Empty<BtNode>();
        }

        public override bool Tick(BtContext context, out Intent intent)
        {
            foreach (var child in _children)
                if (child.Tick(context, out intent)) return true;
            intent = Intent.None;
            return false;
        }
    }

    /// <summary>All children must succeed; a failure aborts and clears the intent.</summary>
    public sealed class SequenceNode : BtNode
    {
        private readonly IReadOnlyList<BtNode> _children;

        public SequenceNode(IReadOnlyList<BtNode> children)
        {
            _children = children ?? Array.Empty<BtNode>();
        }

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

    /// <summary>Reads a registered predicate; never produces an intent.</summary>
    public sealed class ConditionNode : BtNode
    {
        private readonly Func<BtContext, bool> _predicate;

        public ConditionNode(Func<BtContext, bool> predicate, string predicateId = null)
        {
            _predicate = predicate;
            PredicateId = predicateId;
        }

        public string PredicateId { get; }

        public override bool Tick(BtContext context, out Intent intent)
        {
            intent = Intent.None;
            return _predicate != null && _predicate(context);
        }
    }

    /// <summary>Produces the intent for a registered skill.</summary>
    public sealed class ActionNode : BtNode
    {
        private readonly Func<BtContext, Intent> _decide;

        public ActionNode(string skillId, Func<BtContext, Intent> decide)
        {
            SkillId = skillId;
            _decide = decide;
        }

        public string SkillId { get; }

        public override bool Tick(BtContext context, out Intent intent)
        {
            intent = _decide != null ? _decide(context) : Intent.Idle(SkillId);
            return true;
        }
    }

    public sealed class WeightedChild
    {
        public WeightedChild(BtNode node, int weight)
        {
            Node = node;
            Weight = Math.Max(1, weight);
        }

        public BtNode Node { get; }
        public int Weight { get; }
    }

    /// <summary>One weighted roll on the context's per-enemy stream, then evaluates the chosen child.</summary>
    public sealed class WeightedRandomNode : BtNode
    {
        private readonly IReadOnlyList<WeightedChild> _children;

        public WeightedRandomNode(IReadOnlyList<WeightedChild> children)
        {
            _children = children ?? Array.Empty<WeightedChild>();
        }

        public override bool Tick(BtContext context, out Intent intent)
        {
            intent = Intent.None;
            if (_children.Count == 0) return false;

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

    /// <summary>Fails while the skill's cooldown is still counting down; otherwise evaluates the child.</summary>
    public sealed class CooldownGateNode : BtNode
    {
        private readonly BtNode _child;

        public CooldownGateNode(string skillId, BtNode child)
        {
            SkillId = skillId;
            _child = child;
        }

        public string SkillId { get; }

        public override bool Tick(BtContext context, out Intent intent)
        {
            intent = Intent.None;
            if (context.Cooldown(SkillId) > 0) return false;
            return _child != null && _child.Tick(context, out intent);
        }
    }

    /// <summary>Fails when the skill already ran N turns in a row; otherwise evaluates the child.</summary>
    public sealed class MaxConsecutiveNode : BtNode
    {
        private readonly BtNode _child;

        public MaxConsecutiveNode(string skillId, BtNode child)
        {
            SkillId = skillId;
            _child = child;
        }

        public string SkillId { get; }

        public override bool Tick(BtContext context, out Intent intent)
        {
            intent = Intent.None;
            if (!SkillRegistry.TryGet(SkillId, out var def) || def.MaxConsecutive <= 0) return false;
            if (context.Consecutive(SkillId) >= def.MaxConsecutive) return false;
            return _child != null && _child.Tick(context, out intent);
        }
    }

    public static class BtRunner
    {
        /// <summary>Runs one full evaluation. A failing tree yields an idle intent.</summary>
        public static Intent Tick(BtNode root, BtContext context)
            => root != null && root.Tick(context, out var intent) ? intent : Intent.None;
    }
}
