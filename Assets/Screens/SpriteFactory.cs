using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>色块美术视图共用的 1x1 白色精灵，以及运行时生成的预警箭头。</summary>
    public static class SpriteFactory
    {
        private static Sprite _white;
        private static Sprite _arrow;
        private static Color _arrowOutline;
        private static Sprite _triangle;

        /// <summary>
        /// 返回共用的 1×1 白色精灵；首次调用时创建并缓存，后续所有色块视图复用同一张。
        /// </summary>
        public static Sprite White()
        {
            if (_white != null) return _white;
            // Point 过滤：色块放大后保持硬边，不被双线性插值抹成半透明。
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                name = "SpriteFactory.White"
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            _white = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return _white;
        }

        /// <summary>
        /// 运行时生成一个朝上的白色 chevron（对称箭头）贴图，并带一圈背景色描边。
        /// 形状质心正好在贴图中心，因此旋转到 ↑↓←→ 时视觉重心都落在同一个锚点上，
        /// 不会像“箭头 + 长箭杆”那样偏向指向轴的一侧；也不依赖字体字形。
        /// </summary>
        public static Sprite Arrow(Color outline)
        {
            if (_arrow != null && _arrowOutline == outline) return _arrow;

            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                name = "SpriteFactory.Arrow"
            };

            var pixels = new Color[size * size];
            var clear = new Color(0f, 0f, 0f, 0f);
            for (var i = 0; i < pixels.Length; i++) pixels[i] = clear;

            // 两条斜臂在 (8,12) 交汇，末端落在 (2,4)/(14,4)；整体关于 x=8 对称，
            // 3 像素厚的质心正好在 (8,8)，也就是贴图中心。
            for (var x = 2; x <= 14; x++)
            {
                var centerY = x <= 8 ? 4f + (x - 2) * (8f / 6f) : 4f + (14 - x) * (8f / 6f);
                var middle = Mathf.RoundToInt(centerY);
                for (var dy = -1; dy <= 1; dy++)
                {
                    var y = middle + dy;
                    if (x < 0 || x >= size || y < 0 || y >= size) continue;
                    pixels[y * size + x] = Color.white;
                }
            }

            // 1 像素背景色描边：避免白色箭头与浅色地板或背景里的白色网格线连成一条。
            var outlined = (Color[])pixels.Clone();
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    if (pixels[y * size + x].a > 0f) continue;
                    var nearArrow = false;
                    for (var oy = -1; oy <= 1 && !nearArrow; oy++)
                    {
                        for (var ox = -1; ox <= 1 && !nearArrow; ox++)
                        {
                            var nx = x + ox;
                            var ny = y + oy;
                            if (nx < 0 || nx >= size || ny < 0 || ny >= size) continue;
                            if (pixels[ny * size + nx].a > 0f) nearArrow = true;
                        }
                    }
                    if (nearArrow) outlined[y * size + x] = outline;
                }
            }

            texture.SetPixels(outlined);
            texture.Apply();
            _arrow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _arrowOutline = outline;
            return _arrow;
        }

        /// <summary>
        /// 返回共用的白色实心三角形（尖朝上），用于开局房间地上的武器。
        /// 只生成一张贴图，调用方用 SpriteRenderer.color 染成红/蓝等不同颜色。
        /// </summary>
        public static Sprite Triangle()
        {
            if (_triangle != null) return _triangle;

            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                name = "SpriteFactory.Triangle"
            };

            var pixels = new Color[size * size];
            var clear = new Color(0f, 0f, 0f, 0f);
            for (var i = 0; i < pixels.Length; i++) pixels[i] = clear;

            // 底边贴 y=1、顶点落在 y=size-2，尖朝上且左右对称；质心仍在贴图中心附近。
            var centerX = (size - 1) * 0.5f;
            for (var y = 1; y <= size - 2; y++)
            {
                var t = (y - 1) / (float)(size - 3); // 0 = 底边，1 = 顶点
                var half = Mathf.RoundToInt((1f - t) * (size * 0.5f - 1f));
                for (var dx = -half; dx <= half; dx++)
                {
                    var x = Mathf.RoundToInt(centerX + dx);
                    if (x < 0 || x >= size) continue;
                    pixels[y * size + x] = Color.white;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            _triangle = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return _triangle;
        }
    }
}
