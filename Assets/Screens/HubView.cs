using Rougelike.Core.I18n;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>开局房间里的按钮/武器卡命中结果；None 表示点在空白处。</summary>
    public enum HubAction
    {
        None,
        Start,
        Continue,
        Settings,
        Exit,
        /// <summary>点在三张武器卡之一上；具体武器 id 由 <see cref="HubView.HitTestWeapon"/> 返回。</summary>
        Weapon
    }

    /// <summary>
    /// 开局房间（Hub）：一块纯色面板 + 标题 + 三张武器卡 +「开始游戏」/「继续游戏」等按钮，
    /// 有本局结算时在按钮下方补一个标题加三行统计的结算块。
    /// 这一层只负责摆放和命中判定，不读鼠标、不改游戏状态；Game 层把屏幕坐标
    /// 换算成世界坐标后调用 HitTest，避免 Screens 反向依赖输入设备。
    /// </summary>
    public sealed partial class HubView : MonoBehaviour
    {
        private const float PanelWidth = 12f;
        private const float PanelHeight = 8.8f;
        private const float PanelBorder = 0.06f;
        private const float ButtonWidth = 4.6f;
        private const float ButtonHeight = 1.0f;
        private const float ButtonInset = 0.06f;
        private const float CameraSize = 5.6f;

        // 背景、面板、按钮、文字各用一层固定 sortingOrder，避免和战斗画面残留对象抢层。
        private const int BackdropOrder = -40;
        private const int PanelOrder = -20;
        private const int ButtonOrder = -10;
        private const int TextOrder = 10;

        private Palette _palette;
        private Localization _localization;
        private TextMesh _title;
        private TextMesh _weaponLabel;
        private HubWeaponCards _weaponCards;
        private TextMesh _hint;
        // 房间底部的操作提示分两行：一行放移动/攻击/跳过，一行放商店与悬停。
        private TextMesh _controls;
        private TextMesh _controls2;
        private TextMesh _resultTitle;
        private TextMesh[] _resultRows;

        // 四个按钮在 HubView 本地坐标里的中心，命中判定直接和它们比较。
        private Vector3 _startCenter;
        private Vector3 _continueCenter;
        private Vector3 _settingsCenter;
        private Vector3 _exitCenter;
        // 结算块出现时按钮要上移让出空间，因此保留按钮根对象随时改位置。
        private GameObject _startRoot;
        private GameObject _continueRoot;
        private GameObject _settingsRoot;
        private GameObject _exitRoot;
        // 继续按钮只在 run 存档存在时显示；隐藏时也不参与 HitTest。
        private bool _hasContinue;
        private bool _hasResult;

        /// <summary>开始按钮的世界坐标，供 --shot 模拟一次“屏幕→世界”的真实点击换算。</summary>
        public Vector3 StartButtonWorld => transform.TransformPoint(_startCenter);

        /// <summary>继续按钮的世界坐标；隐藏时仍是合法坐标，供截图检查确认它点不中。</summary>
        public Vector3 ContinueButtonWorld => transform.TransformPoint(_continueCenter);

        /// <summary>设置按钮的世界坐标，供 --shot 模拟一次“屏幕→世界”的真实点击。</summary>
        public Vector3 SettingsButtonWorld => transform.TransformPoint(_settingsCenter);

        /// <summary>退出按钮的世界坐标，供 --shot 验证按钮可点。</summary>
        public Vector3 ExitButtonWorld => transform.TransformPoint(_exitCenter);

        /// <summary>创建 HubView 组件并立即 Build，返回实例。</summary>
        public static HubView Create(Transform parent, Palette palette, Localization localization)
        {
            var go = new GameObject("HubView");
            if (parent != null) go.transform.SetParent(parent, false);
            var hub = go.AddComponent<HubView>();
            hub.Build(palette, localization);
            return hub;
        }

        /// <summary>
        /// 搭建纯色底板、标题、三张武器卡与按钮；所有文字都来自 ui.csv，不在代码里写死。
        /// 卡片由 Game 层在 ShowHub 时用 SetWeapons 填入，确保素材/文案仍由数据决定。
        /// </summary>
        public void Build(Palette palette, Localization localization)
        {
            _palette = palette ?? new Palette();
            _localization = localization ?? new Localization();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 底板比视口大，摄像机怎么缩放都不会露出场景外的空白。
            var backdrop = NewSprite("backdrop", transform, _palette.Background, BackdropOrder);
            backdrop.transform.localScale = new Vector3(40f, 30f, 1f);

            var panel = NewSprite("panel", transform, _palette.Open, PanelOrder);
            panel.transform.localScale = new Vector3(PanelWidth, PanelHeight, 1f);
            BuildPanelBorder(PanelWidth, PanelHeight);

            _title = NewText("title", transform, font, 0.15f, _palette.SnakeHead, TextAnchor.MiddleCenter);
            _title.transform.localPosition = new Vector3(0f, 3.72f, 0f);
            _title.text = _localization.T("ui.hub.title");

            // 标题与三张卡之间的小标题，说明这一排是开局武器选择。
            _weaponLabel = NewText("weapon_label", transform, font, 0.055f, _palette.Stairs, TextAnchor.MiddleCenter);
            _weaponLabel.transform.localPosition = new Vector3(0f, 2.92f, 0f);
            _weaponLabel.text = _localization.T("ui.hub.weapon");
            _weaponCards = HubWeaponCards.Create(transform, _palette, _localization);

            _startCenter = BuildButton("start", "ui.hub.start", 0.2f, _palette.SnakeHead, font, out _startRoot);
            // 继续按钮默认隐藏；有 run 存档时由 Game 层调用 ShowContinue(true) 显示并前移。
            _continueCenter = BuildButton("continue", "ui.hub.continue", -0.95f, _palette.Stairs, font, out _continueRoot);
            _continueRoot.SetActive(false);
            // 设置入口与退出并排放在最下面一行；具体位置由 ApplyLayout 按有无结算块/继续按钮统一摆放。
            _settingsCenter = BuildButton("settings", "ui.hub.settings", -1.6f, _palette.Stairs, font, out _settingsRoot);
            _exitCenter = BuildButton("exit", "ui.hub.exit", -1.6f, _palette.Food, font, out _exitRoot);

            _hint = NewText("hint", transform, font, 0.07f, _palette.Wall, TextAnchor.MiddleCenter);
            _hint.transform.localPosition = new Vector3(0f, -2.85f, 0f);
            _hint.text = _localization.T("ui.hub.hint");

            // 操作提示放在 Enter/Esc 提示下方，分两行避免超出 12 格宽的面板。
            _controls = NewText("controls", transform, font, 0.052f, _palette.Stairs, TextAnchor.MiddleCenter);
            _controls.transform.localPosition = new Vector3(0f, -3.45f, 0f);
            _controls.text = _localization.T("ui.hub.hint.controls");
            _controls2 = NewText("controls2", transform, font, 0.052f, _palette.Stairs, TextAnchor.MiddleCenter);
            _controls2.transform.localPosition = new Vector3(0f, -3.85f, 0f);
            _controls2.text = _localization.T("ui.hub.hint.controls2");

            // 死亡/结局/主动退出回到房间时，用按钮下方这一块显示本局结算。
            _resultTitle = NewText("result_title", transform, font, 0.07f, _palette.SnakeHead, TextAnchor.MiddleCenter);
            _resultRows = new[]
            {
                NewText("result_level", transform, font, 0.035f, _palette.Stairs, TextAnchor.MiddleCenter),
                NewText("result_kills", transform, font, 0.035f, _palette.Stairs, TextAnchor.MiddleCenter),
                NewText("result_gold", transform, font, 0.035f, _palette.Stairs, TextAnchor.MiddleCenter)
            };
            // 首次启动还没有本局：先隐藏整块，只显示标题、武器卡与按钮。
            ShowResult(null);
        }

        /// <summary>
        /// 显示或隐藏「继续游戏」按钮。没有 run 存档时必须隐藏，且 HitTest 不能命中，
        /// 否则玩家会点到一个没有存档可读的按钮。
        /// </summary>
        public void ShowContinue(bool visible)
        {
            _hasContinue = visible;
            if (_continueRoot != null) _continueRoot.SetActive(visible);
            ApplyLayout(_hasResult, visible);
        }

        /// <summary>
        /// 在底部提示位显示一条一次性消息（例如坏档提示）；传 null 恢复常规 Enter/Esc 提示。
        /// 只有回 Hub 的路径会调用，不影响关卡内 HUD。
        /// </summary>
        public void ShowNotice(string text)
        {
            if (_hint == null) return;
            if (string.IsNullOrEmpty(text))
            {
                // 没有一次性消息时恢复常规提示；有结算块时提示行仍然让位。
                _hint.text = _localization.T("ui.hub.hint");
                _hint.gameObject.SetActive(!_hasResult);
                return;
            }
            _hint.text = text;
            _hint.gameObject.SetActive(true);
        }

        /// <summary>
        /// 显示或隐藏本局结算块。传 null 时收起标题与三行统计，并恢复底部提示；
        /// 传快照时把标题和「到达层数 / 击杀 / 局内金币」一起显示，提示暂时让位。
        /// </summary>
        public void ShowResult(HubResult? result)
        {
            var hasResult = result.HasValue;
            _hasResult = hasResult;
            // 有结算块时把按钮上移，给标题和三行统计让出面板下半部；
            // 有继续按钮时三个按钮按固定间距排开。
            ApplyLayout(hasResult, _hasContinue);

            // 结算块的位置随「继续游戏」是否出现而变：有继续时整体再下移一格，
            // 避免三/四个按钮和结算三行挤在一起。
            var titleY = _hasContinue ? -3.1f : -2.75f;
            if (_resultTitle != null)
            {
                _resultTitle.text = hasResult ? _localization.T(result.Value.TitleKey) : string.Empty;
                _resultTitle.transform.localPosition = new Vector3(0f, titleY, 0f);
                _resultTitle.gameObject.SetActive(hasResult);
            }

            if (_resultRows != null)
            {
                if (hasResult)
                {
                    var snapshot = result.Value;
                    _resultRows[0].text = _localization.T("ui.hub.result.level", snapshot.LevelReached);
                    _resultRows[1].text = _localization.T("ui.hub.result.kills", snapshot.Kills);
                    _resultRows[2].text = _localization.T("ui.hub.result.gold", snapshot.RunGold);
                }
                else
                {
                    foreach (var row in _resultRows) row.text = string.Empty;
                }

                for (var i = 0; i < _resultRows.Length; i++)
                {
                    _resultRows[i].transform.localPosition = new Vector3(0f, titleY - 0.45f - i * 0.3f, 0f);
                    _resultRows[i].gameObject.SetActive(hasResult);
                }
            }

            if (_hint != null) _hint.gameObject.SetActive(!hasResult);
            // 三个按钮同时出现时底部空间不够，两行操作提示让位，只保留 Enter/Esc 提示。
            if (_controls != null) _controls.gameObject.SetActive(!hasResult && !_hasContinue);
            if (_controls2 != null) _controls2.gameObject.SetActive(!hasResult && !_hasContinue);
        }

        /// <summary>
        /// 按是否显示结算块与继续按钮摆放按钮：
        /// 上方保持开始/继续的纵向位置，最下面一行左右并排放「设置」与「退出」，
        /// 这样标题、武器卡与按钮之间不会互相压字。
        /// </summary>
        private void ApplyLayout(bool hasResult, bool hasContinue)
        {
            if (hasContinue)
            {
                _startCenter = new Vector3(0f, 0.2f, 0f);
                _continueCenter = new Vector3(0f, -0.95f, 0f);
                _settingsCenter = new Vector3(-2.55f, -2.15f, 0f);
                _exitCenter = new Vector3(2.55f, -2.15f, 0f);
            }
            else
            {
                _startCenter = new Vector3(0f, 0.2f, 0f);
                _continueCenter = new Vector3(0f, 1.2f, 0f);
                _settingsCenter = new Vector3(-2.55f, -1.6f, 0f);
                _exitCenter = new Vector3(2.55f, -1.6f, 0f);
            }

            if (_startRoot != null) _startRoot.transform.localPosition = _startCenter;
            if (_continueRoot != null)
            {
                _continueRoot.transform.localPosition = _continueCenter;
                _continueRoot.SetActive(hasContinue);
            }
            if (_settingsRoot != null) _settingsRoot.transform.localPosition = _settingsCenter;
            if (_exitRoot != null) _exitRoot.transform.localPosition = _exitCenter;

            // 三个按钮同时出现时底部空间不够，两行操作提示让位；Enter/Esc 提示也随之下移。
            if (_controls != null) _controls.gameObject.SetActive(!hasResult && !hasContinue);
            if (_controls2 != null) _controls2.gameObject.SetActive(!hasResult && !hasContinue);
            if (_hint != null)
                _hint.transform.localPosition = new Vector3(0f, hasContinue ? -3.15f : -2.85f, 0f);
        }

        /// <summary>
        /// 世界坐标命中测试：先判三张武器卡，再判按钮。
        /// 点在卡片上返回 <see cref="HubAction.Weapon"/>，具体 id 由 HitTestWeapon 再取一次。
        /// 继续按钮隐藏时不参与命中。
        /// </summary>
        public HubAction HitTest(Vector3 world)
        {
            if (_weaponCards != null && _weaponCards.HitTest(world) != null) return HubAction.Weapon;

            var local = transform.InverseTransformPoint(world);
            if (Inside(local, _startCenter)) return HubAction.Start;
            if (_hasContinue && Inside(local, _continueCenter)) return HubAction.Continue;
            if (Inside(local, _settingsCenter)) return HubAction.Settings;
            if (Inside(local, _exitCenter)) return HubAction.Exit;
            return HubAction.None;
        }

        /// <summary>
        /// 把摄像机对准房间中心并清成调色板背景色；进入关卡时再由 CombatView 重设。
        /// </summary>
        public void ConfigureCamera(Camera camera)
        {
            if (camera == null) return;
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = _palette?.Background ?? Color.black;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.orthographicSize = CameraSize;
        }

        /// <summary>
        /// 判断本地坐标是否落在以 center 为中心、ButtonWidth × ButtonHeight 的矩形内。
        /// </summary>
        private static bool Inside(Vector3 local, Vector3 center)
        {
            return Mathf.Abs(local.x - center.x) <= ButtonWidth * 0.5f &&
                   Mathf.Abs(local.y - center.y) <= ButtonHeight * 0.5f;
        }

        /// <summary>
        /// 创建面板四条细边框，让纯色面板和背景之间有清晰的分界。
        /// </summary>
        private void BuildPanelBorder(float width, float height)
        {
            var halfW = width * 0.5f;
            var halfH = height * 0.5f;
            var top = NewSprite("border_top", transform, _palette.Wall, PanelOrder + 1);
            top.transform.localPosition = new Vector3(0f, halfH, 0f);
            top.transform.localScale = new Vector3(width, PanelBorder, 1f);
            var bottom = NewSprite("border_bottom", transform, _palette.Wall, PanelOrder + 1);
            bottom.transform.localPosition = new Vector3(0f, -halfH, 0f);
            bottom.transform.localScale = new Vector3(width, PanelBorder, 1f);
            var left = NewSprite("border_left", transform, _palette.Wall, PanelOrder + 1);
            left.transform.localPosition = new Vector3(-halfW, 0f, 0f);
            left.transform.localScale = new Vector3(PanelBorder, height, 1f);
            var right = NewSprite("border_right", transform, _palette.Wall, PanelOrder + 1);
            right.transform.localPosition = new Vector3(halfW, 0f, 0f);
            right.transform.localScale = new Vector3(PanelBorder, height, 1f);
        }

        /// <summary>
        /// 创建一个按钮：底色块 + 内嵌亮块 + 居中文字，返回按钮中心本地坐标。
        /// root 回传给调用方，结算块出现时可以整体上移按钮。
        /// </summary>
        private Vector3 BuildButton(string name, string labelKey, float y, Color labelColor, Font font, out GameObject root)
        {
            root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, y, 0f);

            var fill = NewSprite("fill", root.transform, _palette.Wall, ButtonOrder);
            fill.transform.localScale = new Vector3(ButtonWidth, ButtonHeight, 1f);
            var inner = NewSprite("inner", root.transform, _palette.Open, ButtonOrder + 1);
            inner.transform.localScale = new Vector3(
                ButtonWidth - ButtonInset * 2f, ButtonHeight - ButtonInset * 2f, 1f);

            var label = NewText("label", root.transform, font, 0.13f, labelColor, TextAnchor.MiddleCenter);
            label.text = _localization.T(labelKey);
            return new Vector3(0f, y, 0f);
        }

        /// <summary>
        /// 创建使用共用白色精灵的 SpriteRenderer，统一设置颜色与排序层。
        /// </summary>
        private SpriteRenderer NewSprite(string name, Transform parent, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFactory.White();
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <summary>
        /// 创建居中显示的文字，供标题、按钮和提示行复用。
        /// </summary>
        private TextMesh NewText(string name, Transform parent, Font font, float size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = 80;
            text.characterSize = size;
            text.anchor = anchor;
            text.alignment = TextAlignment.Center;
            text.color = color;
            text.text = string.Empty;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = TextOrder;
            return text;
        }
    }
}
