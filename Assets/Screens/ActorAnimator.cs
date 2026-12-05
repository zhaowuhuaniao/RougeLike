using System;
using System.Collections.Generic;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 角色精灵的摆放、移动补间，以及攻击 / 受击反馈的编排。
    /// 本类只读 Model 状态：不修改 Actor 的位置、HP 或意图。
    /// </summary>
    public sealed class ActorAnimator
    {
        /// <summary>单个精灵的补间与反馈状态；按 id 复用，不随帧创建。</summary>
        private sealed class Entry
        {
            public SpriteRenderer Renderer;
            public Vector3 From;
            public Vector3 To;
            public Vector3 Scale = Vector3.one;
            public Color BaseColor;

            /// <summary>攻击突进、缩放、闪白与抖动的计时状态。</summary>
            public readonly ActorMotion Motion = new ActorMotion();

            /// <summary>有贴图的精灵不能靠 color 变白，命中时用一层白色方块闪一下。</summary>
            public SpriteRenderer FlashOverlay;
        }

        private const float MoveDuration = 0.16f;    // 移动补间
        private const float ArrowScale = 0.5f;       // 预警箭头大小（格）
        private const float ArrowScalePerCell = 0.1f; // Boss 每多占一格放大的量
        private const float ArrowAlpha = 0.6f;       // 预警箭头不透明度（压住数字时仍可读）
        private const float ArrowRise = 0.28f;       // 箭头中心在方格中心之上的偏移（格）
        private const float ArrowRisePerCell = 0.16f; // Boss 每多占一格上移的量

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly Dictionary<string, Vector3> _previous = new Dictionary<string, Vector3>(StringComparer.Ordinal);
        private readonly List<string> _seen = new List<string>();

        // 身体节按 Segment 实例分配稳定精灵 id：补位时同一个对象从旧格补间到新格，
        // 死亡节的 id 不再出现在 _seen 里，精灵按现有逻辑隐藏；映射保留但不再复用。
        private readonly Dictionary<Segment, string> _segmentIds = new Dictionary<Segment, string>();
        private int _nextBodyId;

        private Sprite _white;
        private Sprite _arrow;
        private Palette _palette;
        private SpriteLibrary _library;
        private Transform _parent;
        private string _playerId = "player";

        private float _tweenTime;
        private bool _tweening;

        /// <summary>本回合反馈动画（突进、闪白、抖动）的最晚结束时间。</summary>
        private float _effectUntil;

        /// <summary>移动补间或反馈动画是否仍在进行（GameBootstrap 据此缓存输入）。</summary>
        public bool IsAnimating => _tweening || Time.time < _effectUntil;

        public void Build(Palette palette, SpriteLibrary library)
        {
            _palette = palette;
            _library = library;
            _white = SpriteFactory.White();
            // 箭头用背景色描边，避免在浅色地板/白色网格线上“糊成一条线”。
            _arrow = SpriteFactory.Arrow(_palette?.Background ?? Color.black);
        }

        public void SetParent(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>记住每个精灵当前所在格，供下一次 Render 作为补间起点。</summary>
        public void Capture(RunState run)
        {
            _previous.Clear();
            Record("head", run.Player.Position);
            if (run.Player.Body != null)
                for (var i = 0; i < run.Player.Body.Count; i++)
                {
                    var segment = run.Player.Body.Segments[i];
                    Record(BodyVisualId(segment), segment.Position);
                }
            foreach (var enemy in run.Enemies)
                if (enemy.IsAlive) Record(enemy.Id, enemy.Position);
        }

        /// <summary>
        /// 身体节的稳定精灵 id：同一个 Segment 实例永远返回同一个 id（如 body3）。
        /// 新长出的节分配新 id；死亡节的映射保留，精灵由 Render 的 _seen 逻辑隐藏。
        /// 血条等表现层对象用同一个 id 跟随精灵的补间偏移。
        /// </summary>
        public string BodyVisualId(Segment segment)
        {
            if (segment == null) return string.Empty;
            if (_segmentIds.TryGetValue(segment, out var id)) return id;
            id = "body" + _nextBodyId++;
            _segmentIds[segment] = id;
            return id;
        }

        private void Record(string id, Cell cell)
        {
            _previous[id] = new Vector3(cell.X, cell.Y, -0.1f);
        }

        public void Render(RunState run, bool animate)
        {
            _seen.Clear();
            _playerId = run.Player.Id;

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
                    Place(BodyVisualId(segment), segment.Position, _palette.SnakeBody, 0.95f, bodySprite,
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
                Place(enemy.Id, enemy.Position, color, 0.8f * enemy.Size, null, offset);

                // 蓄力预警：水平居中，垂直方向让开方格中心的 HP 数字（普通 +0.26 格，
                // Boss +0.44 格），alpha 0.6；排序压过顶部血条、低于数字，所以三者都看得见。
                // 不蓄力时模型会清空方向，这里随之隐藏。
                if (enemy.TelegraphDirection.HasValue)
                {
                    var size = Mathf.Max(1, enemy.Size);
                    var arrow = Place("telegraph." + enemy.Id, enemy.Position, Color.white,
                        ArrowScale + ArrowScalePerCell * (size - 1), _arrow, offset,
                        TelegraphAngle(enemy.TelegraphDirection.Value),
                        ArrowRise + ArrowRisePerCell * (size - 1), sortingOrder: 6);
                    arrow.BaseColor = new Color(1f, 1f, 1f, ArrowAlpha);
                    arrow.Renderer.color = arrow.BaseColor;
                }
            }

            for (var i = 0; i < run.EnemyBullets.Count; i++)
                Place($"ebullet{i}", run.EnemyBullets[i].Position, _palette.Stairs, 0.35f, null);
            for (var i = 0; i < run.PlayerBullets.Count; i++)
                Place($"pbullet{i}", run.PlayerBullets[i].Position, _palette.SnakeHead, 0.3f, null);
            for (var i = 0; i < run.Drops.Count; i++)
                Place($"drop{i}", run.Drops[i].Position, _palette.Stairs, 0.5f, null);

            foreach (var pair in _entries)
            {
                if (_seen.Contains(pair.Key)) continue;
                pair.Value.Renderer.enabled = false;
                if (pair.Value.FlashOverlay != null) pair.Value.FlashOverlay.enabled = false;
            }

            FinishPlacement(animate);
        }

        /// <summary>
        /// 消费一条 Attack：攻击者朝目标格方向突进约 0.25 格再弹回，同时轻微缩放。
        /// 玩家攻击时蛇头与所有身体节使用同一位移，保证整条蛇一起撞出去。
        /// </summary>
        public void PlayAttack(CombatEvent combatEvent)
        {
            var now = Time.time;
            if (combatEvent.ActorId == _playerId)
            {
                if (!_entries.TryGetValue("head", out var head) || !head.Renderer.enabled) return;
                var direction = DirectionTo(head.To, combatEvent.To);
                for (var i = 0; i < _seen.Count; i++) StartLungeIfActor(_seen[i], direction, now);
                head.Motion.StartPunch(now);
            }
            else
            {
                if (!_entries.TryGetValue(combatEvent.ActorId ?? string.Empty, out var enemy) ||
                    !enemy.Renderer.enabled) return;
                enemy.Motion.StartAttack(DirectionTo(enemy.To, combatEvent.To), now);
            }

            _effectUntil = Mathf.Max(_effectUntil, now + ActorMotion.AttackSeconds);
        }

        /// <summary>
        /// 消费一条 Hit：目标闪白并抖动。连续命中直接重置计时，不排队。
        /// 玩家命中蛇头就闪头，命中身体节就闪对应格上的身体节。
        /// </summary>
        public void PlayHit(CombatEvent combatEvent)
        {
            if (combatEvent.Amount <= 0) return;
            var now = Time.time;

            if (combatEvent.ActorId == _playerId)
            {
                ApplyHit("head", now);
            }
            else if (string.Equals(combatEvent.ActorId, "player.body", StringComparison.Ordinal))
            {
                ApplyHitToBody(combatEvent.To, now);
            }
            else if (!string.IsNullOrEmpty(combatEvent.ActorId))
            {
                ApplyHit(combatEvent.ActorId, now);
            }

            _effectUntil = Mathf.Max(_effectUntil, now + ActorMotion.ShakeSeconds);
        }

        /// <summary>返回该精灵当前相对目标格的位置偏移（含移动补间、突进、抖动）。</summary>
        public Vector3 VisualOffset(string id)
        {
            if (string.IsNullOrEmpty(id)) return Vector3.zero;
            if (!_entries.TryGetValue(id, out var entry) || !entry.Renderer.enabled) return Vector3.zero;
            return entry.Renderer.transform.localPosition - entry.To;
        }

        public void Tick(float dt)
        {
            var now = Time.time;
            if (_tweening)
            {
                _tweenTime += dt;
                if (_tweenTime >= MoveDuration) _tweening = false;
            }

            var k = _tweening ? Mathf.Clamp01(_tweenTime / MoveDuration) : 1f;
            foreach (var entry in _entries.Values)
            {
                if (!entry.Renderer.enabled)
                {
                    // 父渲染器被隐藏时子物体不会跟着隐藏，这里同步关掉闪白层。
                    if (entry.FlashOverlay != null) entry.FlashOverlay.enabled = false;
                    continue;
                }
                // 移动补间与攻击/受击偏移叠加，互不覆盖，所以两种动画可以同帧存在。
                var position = Vector3.Lerp(entry.From, entry.To, k) + entry.Motion.Offset(now);
                entry.Renderer.transform.localPosition = position;
                entry.Renderer.transform.localScale = entry.Scale * entry.Motion.ScaleFactor(now);
                var flashing = entry.Motion.IsFlashing(now);
                entry.Renderer.color = flashing ? Color.white : entry.BaseColor;
                UpdateFlashOverlay(entry, flashing);
            }
        }

        /// <summary>给带贴图的精灵叠一层白色方块，做 0.12 秒闪白（色块精灵靠 color 就够）。</summary>
        private void UpdateFlashOverlay(Entry entry, bool flashing)
        {
            if (!flashing)
            {
                if (entry.FlashOverlay != null) entry.FlashOverlay.enabled = false;
                return;
            }

            // 纯白色块精灵改 color 就会变白，不需要覆盖层。
            if (entry.Renderer.sprite == _white) return;

            if (entry.FlashOverlay == null)
            {
                var go = new GameObject("flash");
                go.transform.SetParent(entry.Renderer.transform, false);
                go.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                var overlay = go.AddComponent<SpriteRenderer>();
                overlay.sprite = _white;
                overlay.color = new Color(1f, 1f, 1f, 0.85f);
                entry.FlashOverlay = overlay;
            }

            entry.FlashOverlay.sortingOrder = entry.Renderer.sortingOrder + 1;
            entry.FlashOverlay.enabled = true;
        }

        /// <summary>给玩家蛇头与身体节统一施加一次突进（同一位移量）。</summary>
        private void StartLungeIfActor(string id, Vector3 direction, float now)
        {
            if (id != "head" && !id.StartsWith("body", StringComparison.Ordinal)) return;
            if (!_entries.TryGetValue(id, out var entry) || !entry.Renderer.enabled) return;
            entry.Motion.StartLunge(direction, now);
        }

        private static Vector3 DirectionTo(Vector3 from, Cell? to)
        {
            if (!to.HasValue) return Vector3.zero;
            var delta = new Vector3(to.Value.X - from.x, to.Value.Y - from.y, 0f);
            return delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.zero;
        }

        private void ApplyHit(string id, float now)
        {
            if (!_entries.TryGetValue(id, out var entry) || !entry.Renderer.enabled) return;
            entry.Motion.StartHit(now);
        }

        /// <summary>命中身体节：按事件里的格子找到该格上的所有身体节（身体允许重叠）。</summary>
        private void ApplyHitToBody(Cell? cell, float now)
        {
            if (!cell.HasValue) return;
            foreach (var pair in _entries)
            {
                if (!pair.Key.StartsWith("body", StringComparison.Ordinal)) continue;
                var entry = pair.Value;
                if (!entry.Renderer.enabled) continue;
                if (Mathf.Abs(entry.To.x - cell.Value.X) > 0.01f) continue;
                if (Mathf.Abs(entry.To.y - cell.Value.Y) > 0.01f) continue;
                entry.Motion.StartHit(now);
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
            }

            if (animate) _tweenTime = 0f;
            _tweening = animate;
        }

        private Entry Place(string id, Cell cell, Color color, float scale, Sprite sprite, float offset = 0f,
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
            return entry;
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

        private static string PickupArtName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return string.Empty;
            var dot = itemId.LastIndexOf('.');
            return dot >= 0 ? itemId.Substring(dot + 1) : itemId;
        }
    }
}
