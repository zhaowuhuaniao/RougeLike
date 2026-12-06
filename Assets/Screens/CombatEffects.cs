using System;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 一次性战斗反馈：远程开火的弹道线段，以及受击时上飘的伤害数字。
    /// 全部按固定槽位复用（弹道 16 条、数字 1 个），每帧不创建 GameObject。
    /// </summary>
    public sealed class CombatEffects
    {
        /// <summary>
        /// 一条弹道线段的池对象；Active 标记该槽位本帧是否仍在播放。
        /// </summary>
        private sealed class Trail
        {
            public SpriteRenderer Renderer;
            public Color BaseColor;
            public Vector3 From;
            public Vector3 To;
            public float Start;
            public bool Active;
        }

        // —— 手感参数 ——
        private const int TrailSlots = 16;
        private const float TrailSeconds = 0.14f;       // 弹道存在时间
        private const float TrailGrowPortion = 0.65f;   // 前 65% 生长，后 35% 淡出
        private const float TrailThickness = 0.07f;     // 弹道粗细（格）
        private const float DamageSeconds = 0.55f;      // 伤害数字停留时间
        private const float DamageRise = 0.5f;          // 伤害数字上飘高度（格）

        private readonly Trail[] _trails = new Trail[TrailSlots];
        private int _nextSlot;
        private float _trailUntil;

        private Transform _parent;
        private Palette _palette;
        private Sprite _white;
        private TextMesh _damageText;
        private Vector3 _damageCell;
        private float _damageStart = -1f;

        /// <summary>弹道是否仍在播放（伤害数字不阻塞输入）。</summary>
        public bool IsAnimating => Time.time < _trailUntil;

        /// <summary>
        /// 缓存父节点、调色板与白块精灵，并创建一个可复用的伤害数字 TextMesh，初始隐藏。
        /// </summary>
        public void Build(Transform parent, Palette palette)
        {
            _parent = parent;
            _palette = palette;
            _white = SpriteFactory.White();

            // 伤害数字只占一个 TextMesh 槽位，新数字直接覆盖旧数字。
            var go = new GameObject("damage-number");
            go.transform.SetParent(parent, false);
            _damageText = go.AddComponent<TextMesh>();
            _damageText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _damageText.fontSize = 32;
            _damageText.characterSize = 0.09f;
            _damageText.anchor = TextAnchor.MiddleCenter;
            _damageText.alignment = TextAlignment.Center;
            _damageText.color = Color.white;
            _damageText.text = string.Empty;
            var renderer = go.GetComponent<MeshRenderer>();
            // 伤害数字要压在全部血条数字之上（玩家蛇头血条最高到 ActorHealthBar.PlayerTopTextOrder），
            // 否则玩家受击时新刷新的 HP 数字会盖住“-N”反馈；仍低于商店/局外覆盖层 50。
            if (renderer != null) renderer.sortingOrder = ActorHealthBar.PlayerTopTextOrder + 1;
            go.SetActive(false);
        }

        /// <summary>从开火格到瞄准格画一条短暂弹道；颜色区分玩家与敌人。</summary>
        public void AddShot(Cell from, Cell toward, bool fromPlayer)
        {
            var fromPosition = new Vector3(from.X, from.Y, -0.2f);
            var toPosition = new Vector3(toward.X, toward.Y, -0.2f);
            if ((toPosition - fromPosition).sqrMagnitude < 0.01f) return;

            var slot = _nextSlot;
            _nextSlot = (_nextSlot + 1) % TrailSlots;
            var trail = _trails[slot];
            if (trail == null)
            {
                trail = new Trail();
                var go = new GameObject("shot-trail-" + slot);
                go.transform.SetParent(_parent, false);
                trail.Renderer = go.AddComponent<SpriteRenderer>();
                trail.Renderer.sprite = _white;
                trail.Renderer.sortingOrder = 4;
                trail.Renderer.enabled = false;
                _trails[slot] = trail;
            }

            trail.Active = true;
            trail.From = fromPosition;
            trail.To = toPosition;
            trail.Start = Time.time;
            trail.BaseColor = fromPlayer ? _palette.SnakeHead : _palette.Hazard;
            trail.Renderer.color = trail.BaseColor;
            trail.Renderer.enabled = true;
            _trailUntil = Mathf.Max(_trailUntil, Time.time + TrailSeconds);
        }

        /// <summary>受击伤害数字：在命中格上飘并淡出，同一时间只保留最新一个。</summary>
        public void ShowDamage(Cell? cell, int amount)
        {
            if (!cell.HasValue || amount <= 0) return;
            _damageCell = new Vector3(cell.Value.X, cell.Value.Y + 0.15f, -0.4f);
            _damageStart = Time.time;
            _damageText.text = "-" + amount;
            var color = _damageText.color;
            color.a = 1f;
            _damageText.color = color;
            _damageText.gameObject.SetActive(true);
        }

        /// <summary>
        /// 推进所有弹道与伤害数字的动画；到期的槽位关闭渲染或隐藏对象。
        /// </summary>
        public void Tick()
        {
            var now = Time.time;
            for (var i = 0; i < _trails.Length; i++)
            {
                var trail = _trails[i];
                if (trail == null || !trail.Active) continue;

                var k = (now - trail.Start) / TrailSeconds;
                if (k >= 1f)
                {
                    trail.Active = false;
                    trail.Renderer.enabled = false;
                    continue;
                }

                // 线段从开火格生长到瞄准格：先飞出去，再整体淡出。
                var grow = Mathf.Clamp01(k / TrailGrowPortion);
                var tip = Vector3.Lerp(trail.From, trail.To, grow);
                var delta = tip - trail.From;
                var length = delta.magnitude;
                if (length < 0.01f)
                {
                    trail.Renderer.enabled = false;
                    continue;
                }

                trail.Renderer.transform.localPosition = trail.From + delta * 0.5f;
                trail.Renderer.transform.localScale = new Vector3(length, TrailThickness, 1f);
                trail.Renderer.transform.localRotation =
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                // 生长阶段保持不透明，最后 35% 线性淡出，收尾不突兀。
                var alpha = k < TrailGrowPortion ? 1f : 1f - (k - TrailGrowPortion) / (1f - TrailGrowPortion);
                var color = trail.BaseColor;
                color.a = alpha;
                trail.Renderer.color = color;
            }

            if (_damageStart < 0f) return;
            var numberK = (now - _damageStart) / DamageSeconds;
            if (numberK >= 1f)
            {
                _damageStart = -1f;
                _damageText.gameObject.SetActive(false);
                return;
            }

            _damageText.transform.localPosition = _damageCell + new Vector3(0f, DamageRise * numberK, 0f);
            var numberColor = _damageText.color;
            numberColor.a = 1f - Mathf.Clamp01((numberK - 0.5f) / 0.5f);
            _damageText.color = numberColor;
        }
    }
}
