using System.Globalization;

namespace Rougelike.Screens
{
    /// <summary>
    /// HP 数字的显示格式：整数不带小数点（25），带小数的保留 1 位（52.5）。
    /// 只用于表现层与调试文本，不参与规则结算；规则里的 MaxHp 仍是完整 float。
    /// </summary>
    public static class HpText
    {
        /// <summary>
        /// 用不变文化格式化 HP，避免不同区域设置把小数点显示成逗号。
        /// </summary>
        public static string Format(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
