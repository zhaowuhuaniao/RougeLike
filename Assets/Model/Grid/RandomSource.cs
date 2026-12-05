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

        public RandomSource(int seed)
        {
            _state = seed == 0 ? 0x9E3779B9u : (uint)seed;
            // 预热，避免相邻的种子产生相关的首次抽取。
            for (var i = 0; i < 4; i++) NextUInt();
        }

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

        public bool Chance(double probability)
            => probability > 0 && NextUInt() / (double)uint.MaxValue < probability;

        public T Pick<T>(System.Collections.Generic.IReadOnlyList<T> items)
            => items == null || items.Count == 0 ? default : items[Next(items.Count)];
    }
}
