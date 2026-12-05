using System;
using System.Collections.Generic;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>角色精灵的摆放、移动补间、攻击闪白与缩放反馈。</summary>
    public sealed class ActorAnimator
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

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly Dictionary<string, Vector3> _previous = new Dictionary<string, Vector3>(StringComparer.Ordinal);
        private readonly List<string> _seen = new List<string>();

        private Sprite _white;
        private Sprite _arrow;
        private Palette _palette;
        private SpriteLibrary _library;
        private float _tweenTime;
        private bool _tweening;

        public bool IsAnimating => _tweening;

        public void Build(Palette palette, SpriteLibrary library)
        {
            _palette = palette;
            _library = library;
            _white = SpriteFactory.White();
            // 箭头用背景色描边，避免在浅色地板/白色网格线上“糊成一条线”。
            _arrow = SpriteFactory.Arrow(_palette?.Background ?? Color.black);
        }

        /// <summary>记住每个精灵当前所在格，供下一次 Render 作为补间起点。</summary>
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

        public void Render(RunState run, bool animate)
        {
            _seen.Clear();
            if (run.PortalOpen) Place("portal", run.Portal.Value, _palette.Stairs, 0.9f, null);
            var headSprite = _library?.Get(SpriteLibrary.HeadKey(run.Player.Facing));
            // 蛇头贴图本身已经区分四向，这里固定 0° 旋转，避免再被旋转一次。
            Place("head", run.Player.Position, _palette.SnakeHead, 1f, headSprite, angle: 0f);

            if (run.Player.Body != null)
            {
                var bodySprite = _library?.Get("sprites.snake_body");
                for (var i = 0; i < run.Player.Body.Count; i++)
                {
                    var segment = run.Player.Body.Segments[i];
                    // 身体贴图默认朝右，按该节自己的 Facing 旋转；模型在移动时
                    // 已写好新朝向，这里在同一帧立刻旋转，补间只负责位置，不会错位。
                    Place($"body{i}", segment.Position, _palette.SnakeBody, 0.95f, bodySprite,
                        angle: FacingAngle(segment.Facing));
                }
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

                // 蓄力预警：敌人中心 + 0.9 * size 的高度画一个四向箭头。
                // chevron 贴图的质心就是贴图中心，旋转围绕该中心，四向都不会偏向一侧。
                // 同一帧按当前 TelegraphDirection 摆放/旋转；不蓄力时不会进 _seen，随即隐藏。
                if (enemy.TelegraphDirection.HasValue)
                {
                    Place($"telegraph{enemy.Id}", enemy.Position, Color.white, 0.7f * enemy.Size, _arrow,
                        offset, TelegraphAngle(enemy.TelegraphDirection.Value), 0.9f * enemy.Size, sortingOrder: 2);
                }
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

        public void PlayAttack(Actor target)
        {
            if (target != null && _entries.TryGetValue($"enemy{target.Id}", out var enemy))
                enemy.FlashUntil = Time.time + FlashDuration;
            if (_entries.TryGetValue("head", out var head))
                head.PunchUntil = Time.time + PunchDuration;
        }

        public void Tick(float dt)
        {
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

        private void Place(string id, Cell cell, Color color, float scale, Sprite sprite, float offset = 0f,
            float angle = 0f, float verticalOffset = 0f, int sortingOrder = 1)
        {
            if (!_entries.TryGetValue(id, out var entry))
            {
                var go = new GameObject(id);
                go.transform.SetParent(_parent, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _white;
                sr.sortingOrder = sortingOrder;
                entry = new Entry { Renderer = sr };
                _entries[id] = entry;
            }

            // 排序值每帧一起写入，避免同一敌人换用途时被旧的排序层盖住。
            entry.Renderer.sortingOrder = sortingOrder;
            entry.Renderer.enabled = true;
            entry.Renderer.sprite = sprite ?? _white;
            entry.BaseColor = sprite != null ? Color.white : color;
            entry.Renderer.color = entry.BaseColor;
            entry.To = new Vector3(cell.X + offset, cell.Y + offset + verticalOffset, -0.1f);
            entry.Scale = Vector3.one * scale;
            entry.Renderer.transform.localScale = entry.Scale;
            // 旋转立即写入（补间 Tick 只改位置与缩放），所以朝向和移动同帧生效。
            entry.Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            _seen.Add(id);
        }

        /// <summary>身体贴图默认朝右，按朝向换算绕 Z 轴的旋转角。</summary>
        private static float FacingAngle(Direction facing)
        {
            switch (facing)
            {
                case Direction.Up: return 90f;
                case Direction.Left: return 180f;
                case Direction.Down: return -90f;
                default: return 0f;
            }
        }

        /// <summary>箭头贴图默认朝上，按预警方向换算绕 Z 轴的旋转角。</summary>
        private static float TelegraphAngle(Direction direction)
        {
            switch (direction)
            {
                case Direction.Right: return -90f;
                case Direction.Down: return 180f;
                case Direction.Left: return 90f;
                default: return 0f;
            }
        }

        private Transform _parent;

        public void SetParent(Transform parent)
        {
            _parent = parent;
        }

        private static string PickupArtName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return string.Empty;
            var dot = itemId.LastIndexOf('.');
            return dot >= 0 ? itemId.Substring(dot + 1) : itemId;
        }
    }
}
