using System;

namespace Rougelike.Model
{
    /// <summary>
    /// 长身体效果：沿用旧的尾巴追加逻辑（位置/朝向取当前蛇尾，血量取关卡 SegmentHp）。
    /// 没有蛇身的角色无法执行，CanApply 返回 false 让调用方看到明确错误。
    /// </summary>
    public sealed class GrowBodyEffectHandler : IEffectHandler
    {
        public string Type => EffectTypes.GrowBody;

        public bool CanApply(EffectDef effect, EffectContext context)
            => context?.Run?.Player?.Body != null;

        public void Apply(EffectDef effect, EffectContext context)
        {
            var body = context.Run.Player.Body;
            var tailPosition = context.Run.Player.Position;
            var tailFacing = context.Run.Player.Facing;
            if (body.Count > 0)
            {
                tailPosition = body.Tail;
                tailFacing = body.Segments[body.Count - 1].Facing;
            }
            // 与旧 GrowBody 一致：关卡配置缺失时退回 8f；amount 至少按 1 节执行。
            var segmentHp = context.Run.Combat != null ? context.Run.Combat.SegmentHp : 8f;
            for (var i = 0; i < Math.Max(1, effect.Amount); i++)
                body.Grow(tailPosition, tailFacing, segmentHp);
        }
    }
}
