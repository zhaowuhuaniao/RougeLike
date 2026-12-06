using System;
using System.Collections.Generic;
using System.IO;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 在运行时从内容目录加载 PNG 美术资源（无需维护导入设置）。
    /// key 取自 Content/keys.json 中登记的注册名，例如 "sprites.snake_head_up"
    /// 对应 Content/art/snake_head_up.png。
    /// </summary>
    public sealed class SpriteLibrary
    {
        private readonly string _artRoot;
        private readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>(StringComparer.Ordinal);

        /// <summary>
        /// 记录美术资源根目录；所有 PNG 都相对该目录按 key 查找。
        /// </summary>
        public SpriteLibrary(string artRoot)
        {
            _artRoot = artRoot;
        }

        /// <summary>
        /// 按 key 加载并缓存精灵；文件不存在或解码失败时缓存 null，避免每帧重复磁盘 IO。
        /// </summary>
        public Sprite Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_cache.TryGetValue(key, out var cached)) return cached;

            var file = key.StartsWith("sprites.", StringComparison.Ordinal) ? key.Substring("sprites.".Length) : key;
            var path = Path.Combine(_artRoot, file + ".png");
            Sprite sprite = null;
            if (File.Exists(path))
            {
                try
                {
                    // PPU 取贴图宽度，使一张 PNG 正好占 1 个世界单位（1 格），与色块视图的格子尺寸对齐。
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                    texture.LoadImage(File.ReadAllBytes(path));
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), texture.width);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SpriteLibrary] cannot load {path}: {ex.Message}");
                }
            }

            _cache[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// 把朝向映射成四张蛇头贴图的 key，缺图时由调用方退回色块。
        /// </summary>
        public static string HeadKey(Direction facing)
        {
            switch (facing)
            {
                case Direction.Up: return "sprites.snake_head_up";
                case Direction.Down: return "sprites.snake_head_down";
                case Direction.Left: return "sprites.snake_head_left";
                default: return "sprites.snake_head_right";
            }
        }
    }
}
