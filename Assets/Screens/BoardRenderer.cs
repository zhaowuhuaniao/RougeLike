using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>棋盘背景与墙/地板格子的渲染。</summary>
    public sealed class BoardRenderer
    {
        private SpriteRenderer[] _cells;
        private SpriteRenderer _background;
        private int _width;
        private int _height;
        private Palette _palette;
        private Sprite _white;

        public void Build(Transform parent, int width, int height, Palette palette, SpriteLibrary library)
        {
            _width = width;
            _height = height;
            _palette = palette;
            _white = SpriteFactory.White();

            var backgroundSprite = library?.Get("sprites.bg");
            if (backgroundSprite != null)
            {
                var go = new GameObject("background");
                go.transform.SetParent(parent, false);
                _background = go.AddComponent<SpriteRenderer>();
                _background.sprite = backgroundSprite;
                _background.sortingOrder = -2;
                var size = backgroundSprite.bounds.size;
                _background.transform.position = new Vector3((width - 1) * 0.5f, (height - 1) * 0.5f, 0f);
                _background.transform.localScale = new Vector3(
                    size.x > 0 ? width / size.x : 1f,
                    size.y > 0 ? height / size.y : 1f,
                    1f);
            }

            _cells = new SpriteRenderer[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var cell = new GameObject($"cell_{x}_{y}");
                    cell.transform.SetParent(parent, false);
                    cell.transform.localPosition = new Vector3(x, y, 0f);
                    cell.transform.localScale = Vector3.one * 0.96f;
                    var sr = cell.AddComponent<SpriteRenderer>();
                    sr.sprite = _white;
                    sr.sortingOrder = 0;
                    _cells[y * width + x] = sr;
                }
            }
        }

        public void Render(RunState run)
        {
            for (var y = 0; y < _height; y++)
            {
                for (var x = 0; x < _width; x++)
                {
                    var cell = new Cell(x, y);
                    var sr = _cells[y * _width + x];
                    var wall = run.Board.IsWall(cell);
                    sr.enabled = wall || _background == null;
                    if (sr.enabled) sr.color = wall ? _palette.Wall : _palette.Open;
                }
            }
        }
    }
}
