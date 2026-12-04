using System;

namespace Rougelike.Model
{
    /// <summary>
    /// Deterministic xorshift RNG so a seed reproduces a run exactly, in the Editor and in
    /// the CLI. Never use UnityEngine.Random inside Model.
    /// </summary>
    public sealed class RandomSource
    {
        private uint _state;

        public RandomSource(int seed)
        {
            _state = seed == 0 ? 0x9E3779B9u : (uint)seed;
            // Warm up so nearby seeds do not produce correlated first draws.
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

        /// <summary>Uniform in [0, maxExclusive).</summary>
        public int Next(int maxExclusive)
            => maxExclusive <= 0 ? 0 : (int)(NextUInt() % (uint)maxExclusive);

        /// <summary>Inclusive range [min, max].</summary>
        public int Range(int min, int maxInclusive)
            => maxInclusive <= min ? min : min + Next(maxInclusive - min + 1);

        public bool Chance(double probability)
            => probability > 0 && NextUInt() / (double)uint.MaxValue < probability;

        public T Pick<T>(System.Collections.Generic.IReadOnlyList<T> items)
            => items == null || items.Count == 0 ? default : items[Next(items.Count)];
    }
}
