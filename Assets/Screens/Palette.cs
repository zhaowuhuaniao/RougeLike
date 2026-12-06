using System;
using Rougelike.Core.Json;
using J = Rougelike.Core.Json.Json;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 颜色来自 Content/data/palette.json，使美术方向保持为数据，并让
    /// tools/sync-palette 之后能把同一张表推给其他工具。
    /// </summary>
    public sealed class Palette
    {
        public Color Background = new Color32(0x12, 0x14, 0x1C, 0xFF);
        public Color Open = new Color32(0x1E, 0x22, 0x30, 0xFF);
        public Color Wall = new Color32(0x3A, 0x40, 0x55, 0xFF);
        public Color SnakeHead = new Color32(0x7C, 0xFF, 0xB2, 0xFF);
        public Color SnakeBody = new Color32(0x3D, 0xDC, 0x84, 0xFF);
        public Color Food = new Color32(0xFF, 0x5D, 0x5D, 0xFF);
        public Color Stairs = new Color32(0x5D, 0xA9, 0xFF, 0xFF);
        public Color Hazard = new Color32(0xB0, 0x61, 0xFF, 0xFF);

        /// <summary>
        /// 从 palette.json 文本解析颜色；缺失或无法解析的字段保留默认色，空白输入直接返回默认调色板。
        /// </summary>
        public static Palette Load(string json)
        {
            var palette = new Palette();
            if (string.IsNullOrWhiteSpace(json)) return palette;
            var root = J.ParseObject(json);
            palette.Background = Read(root, "background", palette.Background);
            palette.Open = Read(root, "open", palette.Open);
            palette.Wall = Read(root, "wall", palette.Wall);
            palette.SnakeHead = Read(root, "snakeHead", palette.SnakeHead);
            palette.SnakeBody = Read(root, "snakeBody", palette.SnakeBody);
            palette.Food = Read(root, "food", palette.Food);
            palette.Stairs = Read(root, "stairs", palette.Stairs);
            palette.Hazard = Read(root, "hazard", palette.Hazard);
            return palette;
        }

        /// <summary>
        /// 解析单个 HTML 颜色字符串；解析失败时返回 fallback。
        /// </summary>
        private static Color Read(JsonObject root, string key, Color fallback)
            => ColorUtility.TryParseHtmlString(root.GetString(key), out var color) ? color : fallback;
    }
}
