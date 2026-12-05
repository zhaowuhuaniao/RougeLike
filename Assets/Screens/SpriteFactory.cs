using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>Shared 1x1 white sprite used by the block-art views.</summary>
    public static class SpriteFactory
    {
        private static Sprite _white;

        public static Sprite White()
        {
            if (_white != null) return _white;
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
    }
}
