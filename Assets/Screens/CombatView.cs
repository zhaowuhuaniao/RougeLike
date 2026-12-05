using System.Collections.Generic;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// Draws the actor-based run: floor/walls once, then a pooled set of blocks for the
    /// snake head, body segments, enemies and bullets. Reads RunState only.
    /// </summary>
    public sealed class CombatView : MonoBehaviour
    {
        private SpriteRenderer[] _cells;
        private readonly List<SpriteRenderer> _actors = new List<SpriteRenderer>();
        private int _width;
        private int _height;
        private Palette _palette;
        private Sprite _sprite;

        public static CombatView Create(Transform parent, RunState run, Palette palette)
        {
            var go = new GameObject("CombatView");
            if (parent != null) go.transform.SetParent(parent, false);
            var view = go.AddComponent<CombatView>();
            view.Build(run.Board.Columns, run.Board.Rows, palette);
            view.Render(run);
            return view;
        }

        public void Build(int width, int height, Palette palette)
        {
            _width = width;
            _height = height;
            _palette = palette;
            _sprite = SpriteFactory.White();
            _cells = new SpriteRenderer[width * height];

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var cell = new GameObject($"cell_{x}_{y}");
                    cell.transform.SetParent(transform, false);
                    cell.transform.localPosition = new Vector3(x, y, 0f);
                    cell.transform.localScale = Vector3.one * 0.96f;
                    var sr = cell.AddComponent<SpriteRenderer>();
                    sr.sprite = _sprite;
                    sr.sortingOrder = 0;
                    _cells[y * width + x] = sr;
                }
            }
        }

        public void Render(RunState run)
        {
            if (run == null || _cells == null) return;

            for (var y = 0; y < _height; y++)
            {
                for (var x = 0; x < _width; x++)
                {
                    var cell = new Cell(x, y);
                    _cells[y * _width + x].color = run.Board.IsWall(cell) ? _palette.Wall : _palette.Open;
                }
            }

            var index = 0;
            Place(ref index, run.Player.Position, _palette.SnakeHead, 0.85f);

            if (run.Player.Body != null)
            {
                foreach (var segment in run.Player.Body.Segments)
                    Place(ref index, segment.Position, _palette.SnakeBody, 0.62f);
            }

            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                var color = enemy.IsCharging ? _palette.Hazard : _palette.Food;
                Place(ref index, enemy.Position, color, 0.8f);
            }

            foreach (var bullet in run.EnemyBullets)
                Place(ref index, bullet.Position, _palette.Stairs, 0.35f);

            for (var i = index; i < _actors.Count; i++)
                _actors[i].enabled = false;
        }

        public void ConfigureCamera(Camera camera)
        {
            if (camera == null) return;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = _palette?.Background ?? Color.black;
            camera.transform.position = new Vector3((_width - 1) * 0.5f, (_height - 1) * 0.5f + 1.6f, -10f);
            camera.orthographicSize = _height * 0.5f + 2.0f;
        }

        private void Place(ref int index, Cell cell, Color color, float scale)
        {
            var sr = index < _actors.Count ? _actors[index] : NewActor();
            index++;
            sr.enabled = true;
            sr.color = color;
            sr.transform.localPosition = new Vector3(cell.X, cell.Y, -0.1f);
            sr.transform.localScale = Vector3.one * scale;
        }

        private SpriteRenderer NewActor()
        {
            var go = new GameObject($"actor_{_actors.Count}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _sprite;
            sr.sortingOrder = 1;
            _actors.Add(sr);
            return sr;
        }
    }
}
