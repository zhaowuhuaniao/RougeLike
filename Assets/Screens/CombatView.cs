using System.Collections.Generic;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// Draws the actor-based run: background art, wall blocks, snake head/body sprites,
    /// item pickups, enemies and bullets. Reads RunState only.
    /// </summary>
    public sealed class CombatView : MonoBehaviour
    {
        private SpriteRenderer[] _cells;
        private readonly List<SpriteRenderer> _actors = new List<SpriteRenderer>();
        private SpriteRenderer _background;
        private int _width;
        private int _height;
        private Palette _palette;
        private Sprite _white;
        private SpriteLibrary _library;

        public static CombatView Create(Transform parent, RunState run, Palette palette, SpriteLibrary library)
        {
            var go = new GameObject("CombatView");
            if (parent != null) go.transform.SetParent(parent, false);
            var view = go.AddComponent<CombatView>();
            view.Build(run.Board.Columns, run.Board.Rows, palette, library);
            view.Render(run);
            return view;
        }

        public void Build(int width, int height, Palette palette, SpriteLibrary library)
        {
            _width = width;
            _height = height;
            _palette = palette;
            _library = library;
            _white = SpriteFactory.White();

            var backgroundSprite = library?.Get("sprites.bg");
            if (backgroundSprite != null)
            {
                var go = new GameObject("background");
                go.transform.SetParent(transform, false);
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
                    cell.transform.SetParent(transform, false);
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
            if (run == null || _cells == null) return;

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

            var index = 0;
            var headSprite = _library?.Get(SpriteLibrary.HeadKey(run.Player.Facing));
            Place(ref index, run.Player.Position, _palette.SnakeHead, 1f, headSprite);

            if (run.Player.Body != null)
            {
                var bodySprite = _library?.Get("sprites.snake_body");
                foreach (var segment in run.Player.Body.Segments)
                    Place(ref index, segment.Position, _palette.SnakeBody, 0.95f, bodySprite);
            }

            foreach (var pickup in run.Pickups)
            {
                var sprite = _library?.Get("sprites." + PickupArtName(pickup.ItemId));
                Place(ref index, pickup.Position, _palette.Stairs, 0.9f, sprite);
            }

            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                var color = enemy.IsCharging ? _palette.Hazard : _palette.Food;
                Place(ref index, enemy.Position, color, 0.8f, null);
            }

            foreach (var bullet in run.EnemyBullets)
                Place(ref index, bullet.Position, _palette.Stairs, 0.35f, null);
            foreach (var bullet in run.PlayerBullets)
                Place(ref index, bullet.Position, _palette.SnakeHead, 0.3f, null);
            foreach (var drop in run.Drops)
                Place(ref index, drop.Position, _palette.Stairs, 0.5f, null);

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

        private static string PickupArtName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return string.Empty;
            var dot = itemId.LastIndexOf('.');
            return dot >= 0 ? itemId.Substring(dot + 1) : itemId;
        }

        private void Place(ref int index, Cell cell, Color color, float scale, Sprite sprite)
        {
            var sr = index < _actors.Count ? _actors[index] : NewActor();
            index++;
            sr.enabled = true;
            sr.sprite = sprite ?? _white;
            sr.color = sprite != null ? Color.white : color;
            sr.transform.localPosition = new Vector3(cell.X, cell.Y, -0.1f);
            sr.transform.localScale = Vector3.one * scale;
        }

        private SpriteRenderer NewActor()
        {
            var go = new GameObject($"actor_{_actors.Count}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _white;
            sr.sortingOrder = 1;
            _actors.Add(sr);
            return sr;
        }
    }
}
