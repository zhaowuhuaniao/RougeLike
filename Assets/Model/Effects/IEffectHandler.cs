namespace Rougelike.Model
{
    /// <summary>
    /// 单个效果类型的执行器。注册进 <see cref="EffectRegistry"/> 后，数据里的 type 就能找到它。
    /// </summary>
    public interface IEffectHandler
    {
        /// <summary>类型名，必须与 JSON effects[].type 一致（登记时忽略大小写）。</summary>
        string Type { get; }

        /// <summary>
        /// 当前上下文是否具备执行条件（例如长身体需要玩家有蛇身）。
        /// 返回 false 时 <see cref="EffectService"/> 会抛明确异常，不会静默跳过。
        /// </summary>
        bool CanApply(EffectDef effect, EffectContext context);

        /// <summary>执行效果；数据错误时抛 <see cref="EffectException"/>。</summary>
        void Apply(EffectDef effect, EffectContext context);
    }
}
