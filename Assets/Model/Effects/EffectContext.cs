using System;

namespace Rougelike.Model
{
    /// <summary>
    /// 一次效果结算的上下文。字段都是可选的，由调用方按需填充：
    /// 道具使用会填 Run/Source/Target/Item/Turn/Random，武器命中会再填 Weapon/HitIndex/Emit。
    /// 所有随机判定只能用这里的 <see cref="Random"/>，保证可复现。
    /// </summary>
    public sealed class EffectContext
    {
        /// <summary>可选事件出口；Damage 等会“发生伤害”的 Handler 用它补 Hit 事件，道具结算等不带事件的场景留 null。</summary>
        public readonly Action<CombatEvent> Emit;

        /// <summary>不产生战斗事件的上下文（道具、测试等）。</summary>
        public EffectContext()
        {
        }

        /// <summary>带事件出口的上下文；emit 为 null 时等价于不带事件。</summary>
        public EffectContext(Action<CombatEvent> emit)
        {
            Emit = emit;
        }

        /// <summary>当前局状态；大多数 Handler 需要从这里找玩家/敌人/棋盘。</summary>
        public RunState Run;

        /// <summary>效果来源（道具/武器的拥有者）。</summary>
        public Actor Source;

        /// <summary>本次效果的主目标。</summary>
        public Actor Target;

        /// <summary>本次效果涉及的格子；<see cref="EffectTarget.Cell"/> 用它解析角色。</summary>
        public Cell? Cell;

        /// <summary>触发效果的道具定义；武器/状态触发时可以为空。</summary>
        public ItemDef Item;

        /// <summary>触发效果的武器定义；道具触发时可以为空。</summary>
        public WeaponDef Weapon;

        /// <summary>当前回合数，供回合类效果判断。</summary>
        public int Turn;

        /// <summary>随机源；概率判定与随机目标都只能用它。</summary>
        public RandomSource Random;

        /// <summary>多段命中的序号（0 起）；单次结算时为 0。</summary>
        public int HitIndex;
    }
}
