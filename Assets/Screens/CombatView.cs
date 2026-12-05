using System;
using System.Collections.Generic;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// Draws the run and animates one turn: sprites tween from their previous cells to
    /// the new ones, attacks flash the target, and level changes fade through black.
    /// </summary>
    public sealed class CombatView : MonoBehaviour
    {
        private sealed class Entry
        {
            public SpriteRenderer Renderer;
            public Vector3 From;
            public Vector3 To;
            public Color BaseColor;
            public float FlashUntil;
            public float PunchUntil;
            public Vector3 Scale = Vector3.one;
        }

        private const float MoveDuration = 0.16f;
        private const float FlashDuration = 0.16f;
        private const float PunchDuration = 0.1f;
        private const float FadeDuration = 0.22f;

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly Dictionary<string, Vector3> _previous = new Dictionary<string, Vector3>(StringComparer.Ordinal);
        private readonly List<string> _seen = new List<string>();

        private SpriteRenderer[] _cells;
        private SpriteRenderer _background;
        private SpriteRenderer _fade;
        private int _width;
        private int _height;
        private Palette _palette;
        private Sprite _white;
        private SpriteLibrary _library;

        private float _tweenTime;
        private bool _tweening;
        private float _fadeTime;
        private int _fadeDirection;
        private Action _onFaded;

        public static CombatView Create(Transform parent, RunState run, Palette palette, SpriteLibrary library)
        {
            var go = new GameObject("CombatView");
            if (parent != null) go.transform.SetParent(parent, false);
            var view = go.AddComponent<CombatView>();
            view.Build(run.Board.Columns, run.Board.Rows, palette, library);
            view.Render(run, animate: false);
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

            var fadeGo = new GameObject("fade");
            fadeGo.transform.SetParent(transform, false);
            _fade = fadeGo.AddComponent<SpriteRenderer>();
            _fade.sprite = _white;
            _fade.color = new Color(0f, 0f, 0f, 0f);
            _fade.sortingOrder = 100;
            fadeGo.transform.position = new Vector3((width - 1) * 0.5f, (height - 1) * 0.5f, -1f);
            fadeGo.transform.localScale = new Vector3(60f, 60f, 1f);
        }

        /// <summary>Remembers where every sprite is, so the next Render can animate from it.</summary>
        public void Capture(RunState run)
        {
            _previous.Clear();
            Record(run, "head", run.Player.Position);
            if (run.Player.Body != null)
                for (var i = 0; i < run.Player.Body.Count; i++)
                    Record(run, $"body{i}", run.Player.Body.Segments[i].Position);
            foreach (var enemy in run.Enemies)
                if (enemy.IsAlive) Record(run, $"enemy{enemy.Id}", enemy.Position);
        }

        private void Record(RunState run, string id, Cell cell)
        {
            _previous[id] = new Vector3(cell.X, cell.Y, -0.1f);
        }

        public void Render(RunState run, bool animate = true)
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

            _seen.Clear();
            if (run.PortalOpen) Place("portal", run.Portal.Value, _palette.Stairs, 0.9f, null);
            var headSprite = _library?.Get(SpriteLibrary.HeadKey(run.Player.Facing));
            Place("head", run.Player.Position, _palette.SnakeHead, 1f, headSprite);

            if (run.Player.Body != null)
            {
                var bodySprite = _library?.Get("sprites.snake_body");
                for (var i = 0; i < run.Player.Body.Count; i++)
                    Place($"body{i}", run.Player.Body.Segments[i].Position, _palette.SnakeBody, 0.95f, bodySprite);
            }

            for (var i = 0; i < run.Pickups.Count; i++)
            {
                var pickup = run.Pickups[i];
                var sprite = _library?.Get("sprites." + PickupArtName(pickup.ItemId));
                Place($"pickup{i}", pickup.Position, _palette.Stairs, 0.9f, sprite);
            }

            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                var color = enemy.IsCharging ? _palette.Hazard : _palette.Food;
                Place($"enemy{enemy.Id}", enemy.Position, color, 0.8f, null);
            }

            for (var i = 0; i < run.EnemyBullets.Count; i++)
                Place($"ebullet{i}", run.EnemyBullets[i].Position, _palette.Stairs, 0.35f, null);
            for (var i = 0; i < run.PlayerBullets.Count; i++)
                Place($"pbullet{i}", run.PlayerBullets[i].Position, _palette.SnakeHead, 0.3f, null);
            for (var i = 0; i < run.Drops.Count; i++)
                Place($"drop{i}", run.Drops[i].Position, _palette.Stairs, 0.5f, null);

            foreach (var pair in _entries)
                if (!_seen.Contains(pair.Key)) pair.Value.Renderer.enabled = false;

            FinishPlacement(animate);
        }

        /// <summary>Quick punch + flash on the bumped enemy, and a punch on the head.</summary>
        public void PlayAttack(Actor target)
        {
            if (target != null && _entries.TryGetValue($"enemy{target.Id}", out var enemy))
                enemy.FlashUntil = Time.time + FlashDuration;
            if (_entries.TryGetValue("head", out var head))
                head.PunchUntil = Time.time + PunchDuration;
        }

        public void FadeOut(Action onBlack)
        {
            _onFaded = onBlack;
            _fadeDirection = 1;
            _fadeTime = 0f;
        }

        public void FadeIn()
        {
            _fadeDirection = -1;
            _fadeTime = 0f;
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;

            if (_tweening)
            {
                _tweenTime += dt;
                var k = Mathf.Clamp01(_tweenTime / MoveDuration);
                foreach (var entry in _entries.Values)
                {
                    if (!entry.Renderer.enabled) continue;
                    entry.Renderer.transform.localPosition = Vector3.Lerp(entry.From, entry.To, k);
                    var punch = entry.PunchUntil > Time.time ? 1.12f : 1f;
                    entry.Renderer.transform.localScale = entry.Scale * punch;
                }
                if (k >= 1f) _tweening = false;
            }

            foreach (var entry in _entries.Values)
            {
                entry.Renderer.color = entry.FlashUntil > Time.time ? Color.white : entry.BaseColor;
                if (entry.Renderer.name == "portal" && entry.Renderer.enabled)
                {
                    var pulse = 0.85f + 0.08f * Mathf.Sin(Time.time * 6f);
                    entry.Renderer.transform.localScale = Vector3.one * pulse;
                }
            }

            if (_fadeDirection != 0 && _fade != null)
            {
                _fadeTime += dt;
                var k = Mathf.Clamp01(_fadeTime / FadeDuration);
                var alpha = _fadeDirection > 0 ? k : 1f - k;
                _fade.color = new Color(0f, 0f, 0f, alpha);
                if (k >= 1f)
                {
                    var direction = _fadeDirection;
                    _fadeDirection = 0;
                    if (direction > 0)
                    {
                        var callback = _onFaded;
                        _onFaded = null;
                        callback?.Invoke();
                    }
                }
            }
        }

        private void FinishPlacement(bool animate)
        {
            foreach (var pair in _entries)
            {
                var entry = pair.Value;
                if (!entry.Renderer.enabled) continue;
                entry.From = entry.Renderer.transform.localPosition;
                if (!animate || !_previous.TryGetValue(pair.Key, out var from)) entry.From = entry.To;
                else entry.From = from;
                entry.Renderer.transform.localPosition = entry.From;
                entry.BaseColor = entry.Renderer.color;
            }

            if (animate) _tweenTime = 0f;
            _tweening = animate;
        }

        private void Place(string id, Cell cell, Color color, float scale, Sprite sprite)
        {
            if (!_entries.TryGetValue(id, out var entry))
            {
                var go = new GameObject(id);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _white;
                sr.sortingOrder = 1;
                entry = new Entry { Renderer = sr };
                _entries[id] = entry;
            }

            entry.Renderer.enabled = true;
            entry.Renderer.sprite = sprite ?? _white;
            entry.BaseColor = sprite != null ? Color.white : color;
            entry.Renderer.color = entry.BaseColor;
            entry.To = new Vector3(cell.X, cell.Y, -0.1f);
            entry.Scale = Vector3.one * scale;
            entry.Renderer.transform.localScale = entry.Scale;
            _seen.Add(id);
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
    }
}
