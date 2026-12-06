namespace Rougelike.Model
{
    /// <summary>一次道具获取的结果；失败时 Error 说明原因，调用方据此决定是否保留地板上的掉落物。</summary>
    public sealed class ItemAcquireResult
    {
        /// <summary>是否成功获取并处理。</summary>
        public bool Success;

        /// <summary>失败原因；成功时为 null。</summary>
        public string Error;

        /// <summary>对应的道具定义；未知道具时为 null。</summary>
        public ItemDef Def;

        /// <summary>本次使用的模式。</summary>
        public ItemUseMode UseMode;

        /// <summary>本次请求的数量。</summary>
        public int Count;

        /// <summary>实际执行的效果条数（概率未命中/无效果时为 0）。</summary>
        public int AppliedEffects;

        /// <summary>构造成功结果。</summary>
        public static ItemAcquireResult Ok(ItemDef def, ItemUseMode useMode, int count, int appliedEffects)
        {
            return new ItemAcquireResult
            {
                Success = true, Def = def, UseMode = useMode, Count = count, AppliedEffects = appliedEffects
            };
        }

        /// <summary>构造失败结果。</summary>
        public static ItemAcquireResult Fail(string error)
        {
            return new ItemAcquireResult { Success = false, Error = error };
        }
    }

    /// <summary>
    /// 道具获取的唯一入口。把“拾取→按模式执行 effects”从 <see cref="TurnEngine"/> 里拆出来，
    /// 以后商店/掉落/背包都走同一条路径。
    /// </summary>
    public static class ItemService
    {
        /// <summary>
        /// 获取 count 个指定道具。AutoUse 立即执行 OnPickup+OnUse；Passive 只登记永久攻击道具
        /// 并执行 OnPickup；Inventory 目前未实现背包，返回明确失败而不是悄悄吞掉道具。
        /// 消耗品（AutoUse）不写入 ItemCounts，保持现有规则。
        /// </summary>
        public static ItemAcquireResult Acquire(RunState run, string itemId, int count = 1)
        {
            if (run == null) return ItemAcquireResult.Fail("run is required");
            if (count <= 0) return ItemAcquireResult.Fail("count must be >= 1");
            if (string.IsNullOrEmpty(itemId)) return ItemAcquireResult.Fail("itemId is required");
            if (run.Items == null || !run.Items.TryGet(itemId, out var def) || def == null)
                return ItemAcquireResult.Fail($"unknown item '{itemId}'");

            var context = CreateContext(run, def);
            var applied = 0;
            switch (def.UseMode)
            {
                case ItemUseMode.AutoUse:
                    for (var i = 0; i < count; i++)
                    {
                        applied += EffectService.Trigger(EffectTrigger.OnPickup, def.Effects, context);
                        applied += EffectService.Trigger(EffectTrigger.OnUse, def.Effects, context);
                    }
                    return ItemAcquireResult.Ok(def, def.UseMode, count, applied);

                case ItemUseMode.Passive:
                    for (var i = 0; i < count; i++)
                    {
                        // 只有带永久攻击效果的道具进入跨关库存；其余被动效果不写 ItemCounts。
                        if (def.PermanentAttackBonus > 0) run.AddItem(itemId);
                        applied += EffectService.Trigger(EffectTrigger.OnPickup, def.Effects, context);
                    }
                    return ItemAcquireResult.Ok(def, def.UseMode, count, applied);

                case ItemUseMode.Inventory:
                    // 背包/掉落入包不在本砖范围；返回失败让掉落物留在地上，避免无声消失。
                    return ItemAcquireResult.Fail(
                        $"item '{itemId}' uses inventory mode, which is not implemented");

                default:
                    return ItemAcquireResult.Fail($"item '{itemId}' has unknown useMode {(int)def.UseMode}");
            }
        }

        /// <summary>
        /// 构造道具效果上下文。随机源由“局种子 + 回合 + 道具 id”派生，独立于战斗随机流，
        /// 因此道具效果不会扰动模拟基线，也仍可复现。
        /// </summary>
        private static EffectContext CreateContext(RunState run, ItemDef def)
        {
            return new EffectContext
            {
                Run = run,
                Source = run.Player,
                Target = run.Player,
                Cell = run.Player != null ? run.Player.Position : (Cell?)null,
                Item = def,
                Weapon = run.PlayerWeapon != null ? run.PlayerWeapon.Def : null,
                Turn = run.Turn,
                Random = new RandomSource(SeedFor(run, def)),
                HitIndex = 0
            };
        }

        /// <summary>由局种子/回合/道具 id 生成稳定的整数种子（不用字符串哈希，避免进程间随机化）。</summary>
        private static int SeedFor(RunState run, ItemDef def)
        {
            var hash = 17;
            if (!string.IsNullOrEmpty(def.Id))
                foreach (var c in def.Id) hash = unchecked(hash * 31 + c);
            return unchecked(run.Seed * 486187739 + run.Turn * 397 + hash);
        }
    }
}
