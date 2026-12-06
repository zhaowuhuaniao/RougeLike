#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.IO;
using Rougelike.Core.I18n;
using Rougelike.Core.Unity;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 开发期“鼠标悬停查看目标信息”的工具提示。只做两件事：根据传入的
    /// RunState + 格子解析悬停目标并拼文字，然后把纯色背景与 TextMesh
    /// 画在指定锚点附近。它不读鼠标、不读 CombatSession，开关与格子换算
    /// 全部留在 Game 层（GameBootstrap）。
    /// 发行版由 #if 整文件剔除；调用处也必须同样包裹。
    /// </summary>
    public sealed class DebugHoverTooltip : MonoBehaviour
    {
        // 血条数字最高到 ActorHealthBar.PlayerTopTextOrder（27）、伤害数字 28，
        // 商店/局外覆盖层是 50。工具提示取 39–41：压住战斗数字，又不盖商店。
        private const int BorderOrder = 39;
        private const int BackgroundOrder = 40;
        private const int TextOrder = 41;

        private const float Padding = 0.16f;       // 文字到背景边缘的留白（格）
        private const float BoxBorder = 0.035f;    // 背景外圈描边宽度（格）
        private const float OffsetX = 0.6f;        // 默认放在鼠标右上方
        private const float OffsetY = 0.4f;
        private const float EdgeMargin = 0.4f;     // 翻转 / 贴边时与棋盘边缘留的距离
        private const int TextFontSize = 48;
        private const float TextCharacterSize = 0.08f;

        private readonly List<string> _lines = new List<string>();

        private Localization _localization;
        private SpriteRenderer _border;
        private SpriteRenderer _background;
        private TextMesh _text;
        private MeshRenderer _textRenderer;

        /// <summary>创建工具提示；Localization 可为空，空时像 CombatView 一样读 ui.csv 兜底。</summary>
        public static DebugHoverTooltip Create(Transform parent, Palette palette, Localization localization = null)
        {
            var go = new GameObject("DebugHoverTooltip");
            if (parent != null) go.transform.SetParent(parent, false);
            var tooltip = go.AddComponent<DebugHoverTooltip>();
            tooltip.Build(palette, localization);
            tooltip.Hide();
            return tooltip;
        }

        /// <summary>
        /// 创建描边与半透明背景两块色块、一个文本节点，并缓存本地化；调色板为空时用默认色。
        /// </summary>
        private void Build(Palette palette, Localization localization)
        {
            var colors = palette ?? new Palette();
            _localization = localization ?? LoadLocalization();

            _border = NewSprite("border", BorderOrder);
            _border.color = new Color(colors.Stairs.r, colors.Stairs.g, colors.Stairs.b, 0.95f);

            _background = NewSprite("background", BackgroundOrder);
            // 深色半透明底：即使在粉色地板或白色网格线上也能看清白字。
            _background.color = new Color(0.04f, 0.05f, 0.09f, 0.94f);

            var textGo = new GameObject("text");
            textGo.transform.SetParent(transform, false);
            _text = textGo.AddComponent<TextMesh>();
            _text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.fontSize = TextFontSize;
            _text.characterSize = TextCharacterSize;
            _text.anchor = TextAnchor.UpperLeft;
            _text.alignment = TextAlignment.Left;
            _text.color = Color.white;
            _text.text = string.Empty;
            _textRenderer = textGo.GetComponent<MeshRenderer>();
            if (_textRenderer != null) _textRenderer.sortingOrder = TextOrder;
        }

        /// <summary>
        /// 创建一个白色色块精灵并设置排序层，供描边和背景复用。
        /// </summary>
        private SpriteRenderer NewSprite(string name, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFactory.White();
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <summary>
        /// 外部没有传入 Localization 时，直接读 Content 的 ui.csv 兜底。
        /// </summary>
        private static Localization LoadLocalization()
        {
            var localization = new Localization();
            var path = ContentPaths.I18n("ui.csv");
            if (File.Exists(path)) localization.LoadCsv(File.ReadAllText(path));
            return localization;
        }

        /// <summary>
        /// 按优先级解析并显示：蛇头 → 身体节（同格取最靠头的编号）→ 敌人
        /// （Boss 足迹的任意一格）→ 拾取物 → 传送门。没有目标时自动隐藏并返回 false。
        /// </summary>
        public bool Show(RunState run, Cell cell, Vector3 anchor)
        {
            if (run == null || !Compose(run, cell))
            {
                Hide();
                return false;
            }

            var nextText = string.Join("\n", _lines);
            // 只有目标或数值变化时才重建 TextMesh；每帧只跟随鼠标改位置。
            if (_text.text != nextText) _text.text = nextText;
            // 先摆到原点量尺寸，再整体移到锚点，避免读取到上一帧的位置。
            transform.position = Vector3.zero;
            _text.transform.localPosition = new Vector3(Padding, -Padding, 0f);
            SetVisible(true);

            var textSize = _textRenderer != null ? _textRenderer.bounds.size : Vector3.zero;
            if (textSize.x <= 0.01f || textSize.y <= 0.01f)
            {
                // TextMesh 在极少数情况下要等到下一次渲染才有 bounds；退化成一个
                // 能装下最长一行的估算框，避免画出零尺寸背景。
                var longest = 0;
                for (var i = 0; i < _lines.Count; i++)
                    if (_lines[i].Length > longest) longest = _lines[i].Length;
                textSize = new Vector3(Mathf.Max(2f, longest * 0.17f), _lines.Count * 0.42f, 0f);
            }

            var width = textSize.x + Padding * 2f;
            var height = textSize.y + Padding * 2f;

            // 默认在鼠标右上方；贴边时翻到另一侧，保证信息不被摄像机裁掉。
            var x = anchor.x;
            var y = anchor.y;
            var right = run.Board.Columns - 1 + 0.5f - EdgeMargin;
            var bottom = -0.5f + EdgeMargin;
            if (x + width > right) x = anchor.x - OffsetX - width;
            if (y - height < bottom) y = anchor.y - OffsetY + height;
            x = Mathf.Clamp(x, -0.5f + EdgeMargin, Mathf.Max(-0.5f + EdgeMargin, right - width));

            transform.position = new Vector3(x, y, 0f);
            _border.transform.localPosition = new Vector3(width * 0.5f, -height * 0.5f, 0f);
            _border.transform.localScale = new Vector3(width + BoxBorder * 2f, height + BoxBorder * 2f, 1f);
            _background.transform.localPosition = new Vector3(width * 0.5f, -height * 0.5f, 0f);
            _background.transform.localScale = new Vector3(width, height, 1f);
            return true;
        }

        /// <summary>
        /// 隐藏提示，但保留对象与文本，供下次悬停复用。
        /// </summary>
        public void Hide() => SetVisible(false);

        /// <summary>
        /// 统一开关描边、背景与文字三个渲染器，避免只隐藏其中一层留下残影。
        /// </summary>
        private void SetVisible(bool visible)
        {
            if (_border != null) _border.enabled = visible;
            if (_background != null) _background.enabled = visible;
            if (_textRenderer != null) _textRenderer.enabled = visible;
        }

        /// <summary>拼出当前格子的信息行；返回 false 表示该格没有可悬停目标。</summary>
        private bool Compose(RunState run, Cell cell)
        {
            _lines.Clear();
            var player = run.Player;

            // 1. 蛇头优先；身体节与蛇头重叠时永远先显示蛇头。
            if (player.IsAlive && player.Position == cell)
            {
                _lines.Add(L("ui.debug.head"));
                _lines.Add(HpLine(player.Hp, player.MaxHp));
                _lines.Add(PositionLine(player.Position));
                _lines.Add(L("ui.debug.facing", DirectionName(player.Facing)));
                _lines.Add(L("ui.combat.weapon", WeaponName(run.PlayerWeapon),
                    run.PlayerWeapon?.CooldownRemaining ?? 0));
                _lines.Add(ItemsLine(run));
                return true;
            }

            // 2. 身体节：编号 0 紧贴蛇头，同格重叠时取编号最小的那一节。
            var body = player.Body;
            if (body != null)
            {
                for (var i = 0; i < body.Count; i++)
                {
                    var segment = body.Segments[i];
                    if (!segment.IsAlive || segment.Position != cell) continue;
                    _lines.Add(L("ui.debug.body", i));
                    _lines.Add(HpLine(segment.Hp, segment.MaxHp));
                    _lines.Add(PositionLine(segment.Position));
                    _lines.Add(L("ui.debug.facing", DirectionName(segment.Facing)));
                    _lines.Add(L("ui.debug.equipment",
                        string.IsNullOrEmpty(segment.EquipmentId) ? "-" : segment.EquipmentId));
                    _lines.Add(ItemsLine(run));
                    return true;
                }
            }

            // 3. 敌人：Occupies 覆盖 Boss 的 2×2 足迹，鼠标落在任意一格都命中。
            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive || !enemy.Occupies(cell)) continue;
                _lines.Add(enemy.IsBoss
                    ? L("ui.debug.enemy.boss", enemy.Id)
                    : L("ui.debug.enemy", enemy.Id));
                _lines.Add(HpLine(enemy.Hp, enemy.MaxHp));
                _lines.Add(PositionLine(enemy.Position));
                _lines.Add(L("ui.debug.intent", enemy.Intent.ToString().ToLowerInvariant()));
                _lines.Add(L("ui.debug.charge", enemy.ChargeRemaining));
                _lines.Add(L("ui.debug.recover", enemy.RecoverTurns));
                _lines.Add(L("ui.debug.telegraph", DirectionName(enemy.TelegraphDirection)));
                _lines.Add(L("ui.debug.weapon", WeaponName(enemy.Weapon)));
                return true;
            }

            // 4. 地上的道具：显示 id 与本地化名称。
            foreach (var pickup in run.Pickups)
            {
                if (pickup.Position != cell) continue;
                var localizedName = PickupName(run, pickup.ItemId);
                _lines.Add(string.IsNullOrEmpty(localizedName)
                    ? L("ui.debug.pickup", pickup.ItemId)
                    : L("ui.debug.pickup.name", pickup.ItemId, localizedName));
                _lines.Add(PositionLine(pickup.Position));
                return true;
            }

            // 4.5 地上的武器：显示武器名称（悬停房间里的三角即可确认是哪一把）。
            foreach (var weapon in run.WeaponPickups)
            {
                if (weapon.Position != cell) continue;
                _lines.Add(L("ui.debug.weaponPickup", PickupWeaponName(run, weapon.WeaponId), weapon.WeaponId));
                _lines.Add(PositionLine(weapon.Position));
                return true;
            }

            // 5. 传送门最后，避免清层后盖住仍站在门上的单位 / 道具信息。
            if (run.Portal.HasValue && run.Portal.Value == cell)
            {
                _lines.Add(L("ui.debug.portal", cell.X, cell.Y));
                return true;
            }

            return false;
        }

        /// <summary>
        /// 拼出「当前/最大」血量一行。
        /// </summary>
        private string HpLine(float hp, float maxHp)
            => L("ui.combat.hp", FormatHp(hp), FormatHp(maxHp));

        /// <summary>
        /// 拼出格子坐标一行。
        /// </summary>
        private string PositionLine(Cell cell) => L("ui.debug.position", cell.X, cell.Y);

        /// <summary>
        /// 查道具定义并返回本地化名称；查不到或没有名称 key 时退回道具 id。
        /// </summary>
        private string ItemName(RunState run, string itemId)
        {
            if (run.Items == null || !run.Items.TryGet(itemId, out var def) || def == null ||
                string.IsNullOrEmpty(def.NameKey)) return itemId;
            return L(def.NameKey);
        }

        /// <summary>
        /// 拼出玩家已获得道具的一行：按数量 &gt; 0 枚举 ItemCounts，
        /// 名称走 ItemDef.NameKey 本地化，多项用 ui.debug.items.separator 连接；
        /// 一件都没有时显示 ui.debug.items.none。只读状态，不改 RunState。
        /// </summary>
        private string ItemsLine(RunState run)
        {
            var entryList = string.Empty;
            if (run.ItemCounts != null)
            {
                foreach (var pair in run.ItemCounts)
                {
                    if (pair.Value <= 0) continue;
                    if (entryList.Length > 0) entryList += L("ui.debug.items.separator");
                    entryList += L("ui.debug.items.entry", ItemName(run, pair.Key), pair.Value);
                }
            }
            return entryList.Length == 0
                ? L("ui.debug.items.none")
                : L("ui.debug.items", entryList);
        }

        /// <summary>
        /// 查道具定义并返回本地化名称；查不到或没有名称 key 时返回 null，由调用方退回显示 id。
        /// </summary>
        private string PickupName(RunState run, string itemId)
        {
            if (run.Items == null || !run.Items.TryGet(itemId, out var def) || def == null ||
                string.IsNullOrEmpty(def.NameKey)) return null;
            return L(def.NameKey);
        }

        /// <summary>把地上武器 id 解析成本地化名称；武器表缺失或没有名称 key 时退回 id。</summary>
        private string PickupWeaponName(RunState run, string weaponId)
        {
            if (run.Weapons != null && run.Weapons.TryGet(weaponId, out var def) &&
                def != null && !string.IsNullOrEmpty(def.NameKey))
                return L(def.NameKey);
            return weaponId;
        }

        /// <summary>
        /// 返回武器本地化名称；没有武器时返回 "-"，没有名称 key 时退回武器 id。
        /// </summary>
        private string WeaponName(WeaponState weapon)
        {
            if (weapon?.Def == null) return "-";
            var key = weapon.Def.NameKey;
            return string.IsNullOrEmpty(key) ? weapon.Def.Id : L(key);
        }

        /// <summary>
        /// 把可空方向映射成 ui.debug.dir.* 文案；没有方向时显示 none。
        /// </summary>
        private string DirectionName(Direction? direction)
        {
            if (!direction.HasValue) return L("ui.debug.none");
            switch (direction.Value)
            {
                case Direction.Up: return L("ui.debug.dir.up");
                case Direction.Down: return L("ui.debug.dir.down");
                case Direction.Left: return L("ui.debug.dir.left");
                default: return L("ui.debug.dir.right");
            }
        }

        /// <summary>
        /// 本地化查询的简写，统一走当前 Localization。
        /// </summary>
        private string L(string key, params object[] args) => _localization.T(key, args);

        /// <summary>
        /// 把 HP 转成显示文本，与血条数字保持同一格式。
        /// </summary>
        private static string FormatHp(float value) => HpText.Format(value);
    }
}
#endif
