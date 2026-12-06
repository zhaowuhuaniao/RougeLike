using System;

namespace Rougelike.Model
{
    /// <summary>
    /// 效果系统的数据/上下文错误。用它而不是静默 return，让内容错误在 --check 或自检里暴露出来。
    /// </summary>
    public sealed class EffectException : Exception
    {
        /// <summary>带错误文本构造。</summary>
        public EffectException(string message) : base(message) { }

        /// <summary>带错误文本与内部异常构造。</summary>
        public EffectException(string message, Exception inner) : base(message, inner) { }
    }
}
