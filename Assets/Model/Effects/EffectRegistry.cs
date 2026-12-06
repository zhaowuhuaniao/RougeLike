using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 效果类型 → Handler 的注册表。内置 Handler 在静态构造里显式注册，不使用反射，
    /// 这样 Unity 裁剪（IL2CPP）和命令行都能稳定拿到同一份实现。
    /// </summary>
    public sealed class EffectRegistry
    {
        private readonly Dictionary<string, IEffectHandler> _handlers =
            new Dictionary<string, IEffectHandler>(StringComparer.OrdinalIgnoreCase);

        private static readonly EffectRegistry _default;

        /// <summary>静态初始化只做一次：按固定顺序登记五个内置 Handler。</summary>
        static EffectRegistry()
        {
            _default = new EffectRegistry();
            _default.Register(new DamageEffectHandler());
            _default.Register(new HealEffectHandler());
            _default.Register(new StatEffectHandler());
            _default.Register(new GrantActionEffectHandler());
            _default.Register(new GrowBodyEffectHandler());
        }

        /// <summary>游戏与自检默认使用的注册表。</summary>
        public static EffectRegistry Default => _default;

        /// <summary>空注册表；测试可以自行登记只属于该测试的 Handler。</summary>
        public EffectRegistry() { }

        /// <summary>登记一个 Handler；类型名为空或重复时抛异常，避免后注册的悄悄覆盖前者。</summary>
        public void Register(IEffectHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (string.IsNullOrWhiteSpace(handler.Type))
                throw new ArgumentException("effect handler type is required", nameof(handler));
            if (_handlers.ContainsKey(handler.Type))
                throw new ArgumentException($"effect handler '{handler.Type}' is already registered", nameof(handler));
            _handlers[handler.Type] = handler;
        }

        /// <summary>按类型查找；未注册返回 false，不抛异常。</summary>
        public bool TryGet(string type, out IEffectHandler handler)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                handler = null;
                return false;
            }
            return _handlers.TryGetValue(type, out handler);
        }

        /// <summary>按类型查找；未注册时抛 <see cref="EffectException"/>，绝不静默跳过。</summary>
        public IEffectHandler Get(string type)
        {
            if (TryGet(type, out var handler)) return handler;
            throw new EffectException($"unregistered effect type '{type}'");
        }

        /// <summary>已登记的全部类型名，按字典枚举顺序；仅供诊断/自检使用。</summary>
        public IEnumerable<string> Types => _handlers.Keys;
    }
}
