using System;
using System.Collections.Generic;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;

namespace Rougelike.Model.Ai
{
    /// <summary>Named behavior trees parsed from Content/data/behaviors.json.</summary>
    public sealed class BehaviorLibrary
    {
        private readonly Dictionary<string, BtNode> _trees = new Dictionary<string, BtNode>(StringComparer.Ordinal);
        private readonly List<string> _ids = new List<string>();

        public bool TryGet(string id, out BtNode tree)
            => _trees.TryGetValue(id ?? string.Empty, out tree);

        public bool Contains(string id) => !string.IsNullOrEmpty(id) && _trees.ContainsKey(id);

        public IReadOnlyList<string> Ids => _ids;

        public int Count => _trees.Count;

        public static BehaviorLibrary Load(string json, out List<string> errors)
        {
            errors = new List<string>();
            var library = new BehaviorLibrary();
            JsonObject root;
            try
            {
                root = J.ParseObject(json);
            }
            catch (Exception ex)
            {
                errors.Add($"behaviors.json: {ex.Message}");
                return library;
            }

            var trees = root?.GetArray("trees");
            if (trees == null)
            {
                errors.Add("behaviors.json: missing 'trees' array");
                return library;
            }

            var roots = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
            foreach (var entry in trees)
            {
                if (entry is not JsonObject tree) continue;
                var id = tree.GetString("id");
                if (string.IsNullOrEmpty(id))
                {
                    errors.Add("behaviors.json: a tree is missing 'id'");
                    continue;
                }
                if (roots.ContainsKey(id))
                {
                    errors.Add($"behaviors.json: duplicate tree id '{id}'");
                    continue;
                }
                var node = tree.GetObject("root");
                if (node == null)
                {
                    errors.Add($"behaviors.json: tree '{id}' is missing 'root'");
                    continue;
                }
                roots[id] = node;
                library._ids.Add(id);
            }

            var state = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var id in library._ids)
                library._trees[id] = ResolveTree(id, roots, state, errors, library._trees);

            return library;
        }

        private static BtNode ResolveTree(string id, Dictionary<string, JsonObject> roots,
            Dictionary<string, int> state, List<string> errors, Dictionary<string, BtNode> resolved)
        {
            if (state.TryGetValue(id, out var value))
            {
                if (value == 2) return resolved.TryGetValue(id, out var done) ? done : null;
                if (value == 1)
                {
                    errors.Add($"behaviors.json: reference cycle at tree '{id}'");
                    return null;
                }
            }

            if (!roots.TryGetValue(id, out var root))
            {
                errors.Add($"behaviors.json: unknown tree '{id}'");
                return null;
            }

            state[id] = 1;
            var node = ParseNode(root, $"tree '{id}'", roots, state, errors, resolved);
            state[id] = 2;
            resolved[id] = node;
            return node;
        }

        private static BtNode ParseNode(JsonObject node, string path, Dictionary<string, JsonObject> roots,
            Dictionary<string, int> state, List<string> errors, Dictionary<string, BtNode> resolved)
        {
            var type = node.GetString("type");
            switch (type)
            {
                case "selector":
                case "sequence":
                {
                    var children = node.GetArray("children");
                    if (children == null || children.Count == 0)
                    {
                        errors.Add($"{path}: {type} needs a non-empty 'children' array");
                        return null;
                    }
                    var parsed = new List<BtNode>();
                    for (var i = 0; i < children.Count; i++)
                    {
                        if (children[i] is not JsonObject child)
                        {
                            errors.Add($"{path}: children[{i}] is not an object");
                            continue;
                        }
                        var childNode = ParseNode(child, $"{path}.children[{i}]", roots, state, errors, resolved);
                        if (childNode != null) parsed.Add(childNode);
                    }
                    if (parsed.Count == 0) return null;
                    return type == "selector" ? new SelectorNode(parsed) : (BtNode)new SequenceNode(parsed);
                }

                case "condition":
                {
                    var predicate = node.GetString("predicate");
                    if (string.IsNullOrEmpty(predicate))
                    {
                        errors.Add($"{path}: condition needs 'predicate'");
                        return null;
                    }
                    if (!BtPredicateRegistry.TryGet(predicate, out var fn))
                    {
                        errors.Add($"{path}: unknown predicate '{predicate}'");
                        return null;
                    }
                    return new ConditionNode(fn, predicate);
                }

                case "action":
                {
                    var skill = node.GetString("skill");
                    if (string.IsNullOrEmpty(skill))
                    {
                        errors.Add($"{path}: action needs 'skill'");
                        return null;
                    }
                    if (!SkillRegistry.TryGet(skill, out var def))
                    {
                        errors.Add($"{path}: unknown skill '{skill}'");
                        return null;
                    }
                    return new ActionNode(skill, def.Decide);
                }

                case "weighted":
                {
                    var children = node.GetArray("children");
                    if (children == null || children.Count == 0)
                    {
                        errors.Add($"{path}: weighted needs a non-empty 'children' array");
                        return null;
                    }
                    var weighted = new List<WeightedChild>();
                    for (var i = 0; i < children.Count; i++)
                    {
                        if (children[i] is not JsonObject child)
                        {
                            errors.Add($"{path}: children[{i}] is not an object");
                            continue;
                        }
                        var weight = child.GetInt("weight", 0);
                        if (weight <= 0) errors.Add($"{path}: children[{i}].weight must be >= 1");
                        var childNode = child.GetObject("node");
                        if (childNode == null)
                        {
                            errors.Add($"{path}: children[{i}] is missing 'node'");
                            continue;
                        }
                        var parsed = ParseNode(childNode, $"{path}.children[{i}]", roots, state, errors, resolved);
                        if (parsed != null) weighted.Add(new WeightedChild(parsed, weight));
                    }
                    return weighted.Count == 0 ? null : new WeightedRandomNode(weighted);
                }

                case "cooldownGate":
                case "maxConsecutive":
                {
                    var skill = node.GetString("skill");
                    if (string.IsNullOrEmpty(skill))
                    {
                        errors.Add($"{path}: {type} needs 'skill'");
                        return null;
                    }
                    if (!SkillRegistry.Contains(skill))
                    {
                        errors.Add($"{path}: unknown skill '{skill}'");
                        return null;
                    }
                    var child = node.GetObject("child");
                    if (child == null)
                    {
                        errors.Add($"{path}: {type} needs 'child'");
                        return null;
                    }
                    var parsed = ParseNode(child, $"{path}.child", roots, state, errors, resolved);
                    if (parsed == null) return null;
                    return type == "cooldownGate"
                        ? (BtNode)new CooldownGateNode(skill, parsed)
                        : new MaxConsecutiveNode(skill, parsed);
                }

                case "ref":
                {
                    var target = node.GetString("tree");
                    if (string.IsNullOrEmpty(target))
                    {
                        errors.Add($"{path}: ref needs 'tree'");
                        return null;
                    }
                    if (!roots.ContainsKey(target))
                    {
                        errors.Add($"{path}: ref to unknown tree '{target}'");
                        return null;
                    }
                    return ResolveTree(target, roots, state, errors, resolved);
                }

                default:
                    errors.Add($"{path}: unknown node type '{type}'");
                    return null;
            }
        }
    }
}
