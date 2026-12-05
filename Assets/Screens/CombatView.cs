using System;
using System.Collections.Generic;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// Draws the run and animates one turn: sprites tween from their previous cells to the
    /// new ones, attacks flash the target, and level changes use a circular iris mask
    /// (black outside, visible circle in the middle) that shrinks and then grows back.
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
        private const float IrisDuration = 0.35f;
        private const int IrisSegments = 96;

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly Dictionary<string, Vector3> _previous = new Dictionary<string, Vector3>(StringComparer.Ordinal);
        private readonly List<string> _seen = new List<string>();

        private SpriteRenderer[] _cells;
        private SpriteRenderer _background;
        private int _width;
        private int _height;
        private Palette _palette;
        private Sprite _white;
        private SpriteLibrary _library;

        private Mesh _irisMesh;
        private MeshRenderer _irisRenderer;
        private Vector3[] _irisVertices;
        private int[] _irisTriangles;
        private Color[] _irisColors;
        private float _irisRadius = 1.3f;
        private int _irisDirection;
        private float _irisTime;
        private float _irisStart = 1.3f;
        private Action _onIrisClosed;
        private TextMesh _prompt;

        private float _tweenTime;
        private bool _tweening;

        /// <summary>True while a move tween is still running (used to buffer the next input).</summary>
        public bool IsAnimating => _tweening;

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

            BuildIris(width, height);
        }

        private void BuildIris(int width, int height)
        {
            var go = new GameObject("iris");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3((width - 1) * 0.5f, (height - 1) * 0.5f, -1f);
            go.transform.localScale = new Vector3(60f, 60f, 1f);

            var filter = go.AddComponent<MeshFilter>();
            _irisRenderer = go.AddComponent<MeshRenderer>();
            var shader = Shader.Find("Sprites/Default");
            var material = shader != null ? new Material(shader) : null;
            if (material != null) _irisRenderer.material = material;
            _irisRenderer.sortingOrder = 100;

            _irisMesh = new Mesh { name = "iris-mesh" };
            filter.sharedMesh = _irisMesh;
            _irisVertices = new Vector3[(IrisSegments + 1) * 2];
            _irisColors = new Color[_irisVertices.Length];
            for (var i = 0; i < _irisColors.Length; i++) _irisColors[i] = Color.black;
            _irisTriangles = new int[IrisSegments * 6];
            for (var i = 0; i < IrisSegments; i++)
            {
                var v = i * 2;
                var t = i * 6;
                _irisTriangles[t] = v;
                _irisTriangles[t + 1] = v + 2;
                _irisTriangles[t + 2] = v + 1;
                _irisTriangles[t + 3] = v + 1;
                _irisTriangles[t + 4] = v + 2;
                _irisTriangles[t + 5] = v + 3;
            }
            _irisMesh.vertices = _irisVertices;
            _irisMesh.triangles = _irisTriangles;
            _irisMesh.colors = _irisColors;
            RebuildIris(1.3f);
        }

        private void RebuildIris(float radius)
        {
            if (_irisMesh == null) return;
            _irisRadius = Mathf.Clamp(radius, 0f, 1.3f);
            var inner = _irisRadius;
            var outer = 1.3f;
            for (var i = 0; i <= IrisSegments; i++)
            {
                var angle = Mathf.PI * 2f * i / IrisSegments;
                var cos = Mathf.Cos(angle);
                var sin = Mathf.Sin(angle);
                _irisVertices[i * 2] = new Vector3(cos * inner, sin * inner, 0f);
                _irisVertices[i * 2 + 1] = new Vector3(cos * outer, sin * outer, 0f);
            }
            _irisMesh.vertices = _irisVertices;
            _irisMesh.colors = _irisColors;
            _irisMesh.RecalculateBounds();
        }

        /// <summary>Remembers where every sprite is, so the next Render can animate from it.</summary>
        public void Capture(RunState run)
        {
            _previous.Clear();
            Record("head", run.Player.Position);
            if (run.Player.Body != null)
                for (var i = 0; i < run.Player.Body.Count; i++)
                    Record($"body{i}", run.Player.Body.Segments[i].Position);
            foreach (var enemy in run.Enemies)
                if (enemy.IsAlive) Record($"enemy{enemy.Id}", enemy.Position);
        }

        private void Record(string id, Cell cell)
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
                var offset = (enemy.Size - 1) * 0.5f;
                Place($"enemy{enemy.Id}", enemy.Position, color, 0.8f * enemy.Size, null, offset);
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

        /// <summary>Circular iris: the visible circle shrinks to nothing, then calls back.</summary>
        public void FadeOut(Action onBlack)
        {
            _onIrisClosed = onBlack;
            _irisStart = _irisRadius;
            _irisDirection = 1;
            _irisTime = 0f;
        }

        /// <summary>Circular iris: the visible circle grows back to the full screen.</summary>
        public void FadeIn()
        {
            _irisStart = _irisRadius;
            _irisDirection = -1;
            _irisTime = 0f;
        }

/// <summary>Centered "click to start" prompt drawn above the closed iris.</summary>
        public void ShowStartPrompt(string text)
        {
            if (_prompt == null)
            {
                var go = new GameObject("start-prompt");
                go.transform.SetParent(transform, false);
                _prompt = go.AddComponent<TextMesh>();
                _prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _prompt.fontSize = 80;
                _prompt.characterSize = 0.12f;
                _prompt.anchor = TextAnchor.MiddleCenter;
                _prompt.alignment = TextAlignment.Center;
                _prompt.color = Color.white;
                var renderer = go.GetComponent<MeshRenderer>();
                if (renderer != null) renderer.sortingOrder = 200;
            }
            _prompt.text = text ?? string.Empty;
            _prompt.transform.position = new Vector3((_width - 1) * 0.5f, (_height - 1) * 0.5f, -2f);
            _prompt.gameObject.SetActive(true);
        }

        public void HideStartPrompt()
        {
            if (_prompt != null) _prompt.gameObject.SetActive(false);
        }

        public void ShowIris(float radius)
        {
            RebuildIris(radius);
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
                entry.Renderer.color = entry.FlashUntil > Time.time ? Color.white : entry.BaseColor;

            if (_irisDirection != 0)
            {
                _irisTime += dt;
                var k = Mathf.Clamp01(_irisTime / IrisDuration);
                var radius = _irisDirection > 0
                    ? Mathf.Lerp(_irisStart, 0f, k)
                    : Mathf.Lerp(_irisStart, 1.3f, k);
                RebuildIris(radius);
                if (k >= 1f)
                {
                    var direction = _irisDirection;
                    _irisDirection = 0;
                    if (direction > 0)
                    {
                        var callback = _onIrisClosed;
                        _onIrisClosed = null;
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

        private void Place(string id, Cell cell, Color color, float scale, Sprite sprite, float offset = 0f)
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
            entry.To = new Vector3(cell.X + offset, cell.Y + offset, -0.1f);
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
            var halfHeight = camera.orthographicSize;
            var halfWidth = halfHeight * camera.aspect;
            var diagonal = Mathf.Sqrt(halfHeight * halfHeight + halfWidth * halfWidth);
            var scale = diagonal * 1.1f / 1.3f;
            var iris = transform.Find("iris");
            if (iris != null)
            {
                iris.position = new Vector3(camera.transform.position.x, camera.transform.position.y, -1f);
                iris.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private static string PickupArtName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return string.Empty;
            var dot = itemId.LastIndexOf('.');
            return dot >= 0 ? itemId.Substring(dot + 1) : itemId;
        }
    }
}
