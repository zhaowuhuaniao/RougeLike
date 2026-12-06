using System;

namespace Rougelike.Model
{
    /// <summary>
    /// 确定性 xorshift 随机数生成器：同一颗种子在编辑器和
    /// 命令行里都能精确复现同一局。Model 内绝不使用 UnityEngine.Random。
    /// </summary>
    public sealed class RandomSource
    {
        private uint _state;

        /// <summary>
        /// 用种子初始化 xorshift 状态；种子 0 会换成固定非零常量，
        /// 因为 xorshift 的全零状态永远抽不出数。
        /// </summary>
        public RandomSource(int seed)
        {
            _state = seed == 0 ? 0x9E3779B9u : (uint)seed;
            // 预热，避免相邻的种子产生相关的首次抽取。
            for (var i = 0; i < 4; i++) NextUInt();
        }

        /// <summary>推进一次 xorshift32，返回 32 位无符号随机数；所有抽样都从这里出发。</summary>
        public uint NextUInt()
        {
            var x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// <summary>在 [0, maxExclusive) 区间内均匀分布。</summary>
        public int Next(int maxExclusive)
            => maxExclusive <= 0 ? 0 : (int)(NextUInt() % (uint)maxExclusive);

        /// <summary>闭区间 [min, max]。</summary>
        public int Range(int min, int maxInclusive)
            => maxInclusive <= min ? min : min + Next(maxInclusive - min + 1);

        /// <summary>按概率判定：probability 不大于 0 恒为 false；取值越大越容易命中。</summary>
        public bool Chance(double probability)
            => probability > 0 && NextUInt() / (double)uint.MaxValue < probability;

        /// <summary>从列表里随机取一项；列表为空或为 null 时返回 default（引用类型即 null）。</summary>
        public T Pick<T>(System.Collections.Generic.IReadOnlyList<T> items)
            => items == null || items.Count == 0 ? default : items[Next(items.Count)];
    }
}
