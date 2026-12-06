namespace Rougelike.Model
{
    /// <summary>
    /// 内置效果类型名。JSON 的 effects[].type 与 Handler 的 <see cref="IEffectHandler.Type"/>
    /// 必须用同一套字符串；集中在这里可以避免各处手写拼错。
    /// </summary>
    public static class EffectTypes
    {
        /// <summary>造成伤害。</summary>
        public const string Damage = "damage";
        /// <summary>治疗。</summary>
        public const string Heal = "heal";
        /// <summary>修改属性（当前支持 attack）。</summary>
        public const string Stat = "stat";
        /// <summary>增加额外行动回合。</summary>
        public const string GrantAction = "grant-action";
        /// <summary>在尾部增加身体节。</summary>
        public const string GrowBody = "grow-body";
    }
}
