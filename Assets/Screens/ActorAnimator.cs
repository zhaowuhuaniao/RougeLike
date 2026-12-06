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
        // 预警必须压在敌人血条（3..5）与 HP 数字（7/8）之上，否则 2×2 Boss 的
        // HP 文字会盖住箭头底部；仍低于伤害数字（28）与覆盖层（50）。
        private const int TelegraphOrder = 9;

        // 地上武器三角：大小约 0.6 格，排序高于地板（0）、低于 HUD（技能槽 10 起）与蛇头（2）。
        private const float WeaponPickupScale = 0.6f;
        private const int WeaponPickupOrder = 1;

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly Dictionary<string, Vector3> _previous = new Dictionary<string, Vector3>(StringComparer.Ordinal);
        private readonly List<string> _seen = new List<string>();

        // 身体节按 Segment 实例分配稳定精灵 id：补位时同一个对象从旧格补间到新格，
        // 死亡节的 id 不再出现在 _seen 里，精灵按现有逻辑隐藏；映射保留但不再复用。
        private readonly Dictionary<Segment, string> _segmentIds = new Dictionary<Segment, string>();
        private int _nextBodyId;

        private Sprite _white;
        private Sprite _arrow;
        private Sprite _triangle;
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

        /// <summary>
        /// 准备调色板、贴图库与两个共用精灵：1×1 白块，以及按背景色描边的预警箭头。
        /// 在 SetParent 之后、首次 Render 之前调用一次。
        /// </summary>
        public void Build(Palette palette, SpriteLibrary library)
        {
            _palette = palette;
            _library = library;
            _white = SpriteFactory.White();
            // 箭头用背景色描边，避免在浅色地板/白色网格线上“糊成一条线”。
            _arrow = SpriteFactory.Arrow(_palette?.Background ?? Color.black);
            // 地上武器用同一个白色三角，按序号染成红/蓝两色，表示两把可交换武器。
            _triangle = SpriteFactory.Triangle();
        }

        /// <summary>
        /// 指定所有精灵的挂载父节点；精灵按 id 直接挂在父节点下，随父节点整体移动。
        /// </summary>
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
                if (enemy.IsAlive)
                    // 敌人精灵的目标点是“足迹中心”：1×1 无偏移，2×2 Boss 偏移 +0.5。
                    // 补间起点必须用同一个中心点，否则每次 Render 都会先从锚点跳到中心，
                    // 看起来像每回合都被打了一下（Boss 受击抖动的来源）。
                    RecordCenter(enemy.Id, enemy.Position, (enemy.Size - 1) * 0.5f);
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

        /// <summary>
        /// 把某个精灵当前所在格写入 _previous，作为下一次 Render 的补间起点。
        /// </summary>
        private void Record(string id, Cell cell)
        {
            _previous[id] = new Vector3(cell.X, cell.Y, -0.1f);
        }

        /// <summary>
        /// 记录一个以足迹中心为目标的精灵位置：offset 与 Place 的 footprint 偏移一致，
        /// 多格单位因此不会再从锚点滑向中心。
        /// </summary>
        private void RecordCenter(string id, Cell cell, float offset)
        {
            _previous[id] = new Vector3(cell.X + offset, cell.Y + offset, -0.1f);
        }

        /// <summary>
        /// 按 RunState 摆放全部精灵：传送门、蛇头与身体节、拾取物、敌人与预警箭头、子弹、掉落。
        /// animate 为 true 时从 Capture 记录的旧格补间到新格，否则直接落位；本帧没出现的池对象一律隐藏。
        /// </summary>
        public void Render(RunState run, bool animate)
        {
            _seen.Clear();
            _playerId = run.Player.Id;

            if (run.PortalOpen) Place("portal", run.Portal.Value, _palette.Stairs, 0.9f, null, sortingOrder: 2);
            var headSprite = _library?.Get(SpriteLibrary.HeadKey(run.Player.Facing));
            // 蛇头贴图本身已经区分四向，这里固定 0° 旋转，避免再被旋转一次。
            Place("head", run.Player.Position, _palette.SnakeHead, 1f, headSprite, angle: 0f, sortingOrder: 2);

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
                var sprite = _library?.Get(PickupArtKey(run, pickup.ItemId));
                // 拾取物没有专用贴图时退回传送门蓝色块，保证在任何地板上都看得见。
                Place($"pickup{i}", pickup.Position, _palette.Stairs, 0.9f, sprite);
            }

            // 地上的武器：每把画一个约 0.6 格的三角，红/蓝交替。
            // 排序高于地板、低于 HUD 与蛇头，玩家站在武器格上时仍能看见蛇头。
            for (var i = 0; i < run.WeaponPickups.Count; i++)
            {
                var pickup = run.WeaponPickups[i];
                var color = i % 2 == 0 ? _palette.Food : _palette.Stairs;
                var entry = Place($"weapon_pickup{i}", pickup.Position, color, WeaponPickupScale, _triangle,
                    sortingOrder: WeaponPickupOrder);
                // 三角是白色贴图，Place 默认按“有贴图 = 白色”处理；这里显式改回红/蓝。
                entry.BaseColor = color;
                entry.Renderer.color = color;
            }

            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive) continue;
                // 三种可读状态：蓄力紫、后摇冷灰、其余待机红。后摇只靠 HUD 文字提示
                // 太容易错过，棋盘上的色块也必须能看出这 3 个阶段不能行动。
                var color = enemy.IsCharging ? _palette.Hazard
                    : enemy.Intent == EnemyIntent.Recover ? _palette.Wall
                    : _palette.Food;
                var offset = (enemy.Size - 1) * 0.5f;
                Place(enemy.Id, enemy.Position, color, 0.8f * enemy.Size, null, offset);

                // 蓄力预警：水平居中，垂直方向让开方格中心的 HP 数字（普通 +0.26 格，
                // Boss +0.44 格），alpha 0.6；TelegraphOrder 已高于血条与 HP 数字，
                // 2×2 Boss 的箭头不会被色块/血条/数字盖住。
                // 不蓄力时模型会清空方向，这里随之隐藏。
                if (enemy.TelegraphDirection.HasValue)
                {
                    var size = Mathf.Max(1, enemy.Size);
                    var arrow = Place("telegraph." + enemy.Id, enemy.Position, Color.white,
                        ArrowScale + ArrowScalePerCell * (size - 1), _arrow, offset,
                        TelegraphAngle(enemy.TelegraphDirection.Value),
                        ArrowRise + ArrowRisePerCell * (size - 1), sortingOrder: TelegraphOrder);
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

        /// <summary>
        /// 推进移动补间计时，并把位置、缩放与颜色写回每个精灵；父渲染器隐藏时同步关掉闪白层。
        /// </summary>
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

        /// <summary>
        /// 求出从精灵目标格指向事件目标格的单位方向；同格或没有目标格时返回零向量，只播放缩放不突进。
        /// </summary>
        private static Vector3 DirectionTo(Vector3 from, Cell? to)
        {
            if (!to.HasValue) return Vector3.zero;
            var delta = new Vector3(to.Value.X - from.x, to.Value.Y - from.y, 0f);
            return delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.zero;
        }

        /// <summary>
        /// 对指定精灵触发一次受击反馈；精灵不存在或已隐藏时直接忽略。
        /// </summary>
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

        /// <summary>
        /// 结算本次摆放：确定每个精灵的补间起点、写入起始位置，并启动或停止补间计时。
        /// </summary>
        private void FinishPlacement(bool animate)
        {
            foreach (var pair in _entries)
            {
                var entry = pair.Value;
                if (!entry.Renderer.enabled) continue;
                entry.From = entry.Renderer.transform.localPosition;
                // 没有记录过起点（新生成或直接落位）时把起点设成终点，避免精灵从原点飞过来。
                if (!animate || !_previous.TryGetValue(pair.Key, out var from)) entry.From = entry.To;
                else entry.From = from;
                entry.Renderer.transform.localPosition = entry.From;
            }

            if (animate) _tweenTime = 0f;
            _tweening = animate;
        }

        /// <summary>
        /// 按 id 取得或创建精灵，并写入本帧的排序层、颜色、贴图、位置、缩放与旋转。
        /// id 记入 _seen，表示本帧可见；之后统一隐藏没被再次 Place 的旧对象。
        /// </summary>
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

        /// <summary>
        /// 拾取物的贴图 key：优先用道具定义登记的 IconKey（如 sprites.item_favicon），
        /// 只有没登记 IconKey 的旧道具才回退到按 id 拼名字的规则（如 sprites.apple）。
        /// 返回的 key 可能指向不存在的图，由 Place 退回色块，不会崩。
        /// </summary>
        private string PickupArtKey(RunState run, string itemId)
        {
            ItemDef def = null;
            if (run.Items != null) run.Items.TryGet(itemId, out def);
            if (def != null && !string.IsNullOrEmpty(def.IconKey)) return def.IconKey;
            return "sprites." + PickupArtName(itemId);
        }

        /// <summary>
        /// 把道具 id（如 item.apple）映射成贴图名：取最后一个点之后的部分，找不到点时原样返回。
        /// </summary>
        private static string PickupArtName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return string.Empty;
            var dot = itemId.LastIndexOf('.');
            return dot >= 0 ? itemId.Substring(dot + 1) : itemId;
        }
    }
}
