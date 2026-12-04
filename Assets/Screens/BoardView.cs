using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// Draws one board. It reads a SnakeRun and never changes it: every rule lives in
    /// Rougelike.Model, which has no reference to UnityEngine.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        private Sprite _sprite;
        private SpriteRenderer[] _renderers;
        private int _columns;
        private int _rows;
        private float _cellSize = 1f;
        private Palette _palette;

        public static BoardView Create(SnakeRun run, Palette palette, Transform parent, float cellSize = 1f)
        {
            var go = new GameObject("BoardView");
            if (parent != null) go.transform.SetParent(parent, false);
            var view = go.AddComponent<BoardView>();
            view.Build(run.Board.Columns, run.Board.Rows, palette, cellSize);
            return view;
        }

        public void Build(int columns, int rows, Palette palette, float cellSize)
        {
            _columns = columns;
            _rows = rows;
            _palette = palette;
            _cellSize = cellSize;
            _sprite = WhiteSprite();
            _renderers = new SpriteRenderer[columns * rows];

            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    var cell = new GameObject($"cell_{x}_{y}");
                    cell.transform.SetParent(transform, false);
                    cell.transform.localPosition = new Vector3(x * cellSize, y * cellSize, 0f);
                    cell.transform.localScale = Vector3.one * (cellSize * 0.94f);
                    var sr = cell.AddComponent<SpriteRenderer>();
                    sr.sprite = _sprite;
                    sr.sortingOrder = 0;
                    _renderers[y * columns + x] = sr;
                }
            }
        }

        public void Render(SnakeRun run)
        {
            if (_renderers == null || run == null) return;
            var body = run.Body;
            var head = run.Head;

            for (var y = 0; y < _rows; y++)
            {
                for (var x = 0; x < _columns; x++)
                {
                    var cell = new Cell(x, y);
                    _renderers[y * _columns + x].color = ColorFor(run, cell, head, body);
                }
            }
        }

        private Color ColorFor(SnakeRun run, Cell cell, Cell head, System.Collections.Generic.LinkedList<Cell> body)
        {
            if (run.Board.IsWall(cell)) return _palette.Wall;
            if (run.IsHazard(cell)) return _palette.Hazard;
            if (run.StairsOpen && cell == run.Stairs) return _palette.Stairs;
            if (cell == run.Food) return _palette.Food;
            if (cell == head) return _palette.SnakeHead;
            foreach (var part in body)
                if (part == cell) return _palette.SnakeBody;
            return _palette.Open;
        }

        /// <summary>Frame the board with the scene camera; both the game and --shot use this.</summary>
        public void ConfigureCamera(Camera camera)
        {
            if (camera == null) return;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = _palette?.Background ?? Color.black;
            camera.transform.position = new Vector3((_columns - 1) * _cellSize * 0.5f, (_rows - 1) * _cellSize * 0.5f + 1.6f, -10f);
            camera.orthographicSize = _rows * _cellSize * 0.5f + 2.0f;
        }

        public void SetVisible(bool visible)
        {
            if (_renderers == null) return;
            foreach (var renderer in _renderers)
                if (renderer != null) renderer.enabled = visible;
        }

        private static Sprite WhiteSprite()
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                name = "BoardView.White"
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}
