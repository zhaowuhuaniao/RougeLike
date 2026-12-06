using Rougelike.Core.I18n;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>开局房间里的按钮命中结果；None 表示点在空白处。</summary>
    public enum HubAction
    {
        None,
        Start,
        Exit
    }

    /// <summary>
    /// 回开局房间时展示的本局结算快照。Game 层在销毁关卡视图前把统计拷进来，
    /// Hub 只读这份快照，不访问已经结束的会话。
    /// </summary>
    public readonly struct HubResult
    {
        /// <summary>记录标题文案 key、到达层数、击杀数与局内金币。</summary>
        public HubResult(string titleKey, int levelReached, int kills, int runGold)
        {
            TitleKey = titleKey;
            LevelReached = levelReached;
            Kills = kills;
            RunGold = runGold;
        }

        /// <summary>结算标题的文案 key（ui.hub.result.dead / clear / quit）。</summary>
        public string TitleKey { get; }

        /// <summary>本局到达的层数，从 1 开始。</summary>
        public int LevelReached { get; }

        /// <summary>本局累计击杀数。</summary>
        public int Kills { get; }

        /// <summary>本局结束时手里的金币。</summary>
        public int RunGold { get; }
    }

    /// <summary>
    /// 开局房间（Hub）：一块纯色面板 + 标题 +「开始游戏」/「退出游戏」两个按钮，
    /// 有本局结算时在按钮下方补一个标题加三行统计的结算块。
    /// 这一层只负责摆放和命中判定，不读鼠标、不改游戏状态；Game 层把屏幕坐标
    /// 换算成世界坐标后调用 HitTest，避免 Screens 反向依赖输入设备。
    /// </summary>
    public sealed class HubView : MonoBehaviour
    {
        private const float PanelWidth = 12f;
        private const float PanelHeight = 7f;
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
        private TextMesh _hint;
        // 房间底部的操作提示分两行：一行放移动/攻击/跳过，一行放商店与悬停。
        private TextMesh _controls;
        private TextMesh _controls2;
        private TextMesh _resultTitle;
        private TextMesh[] _resultRows;

        // 两个按钮在 HubView 本地坐标里的中心，命中判定直接和它们比较。
        private Vector3 _startCenter;
        private Vector3 _exitCenter;
        // 结算块出现时按钮要上移让出空间，因此保留按钮根对象随时改位置。
        private GameObject _startRoot;
        private GameObject _exitRoot;

        /// <summary>开始按钮的世界坐标，供 --shot 模拟一次“屏幕→世界”的真实点击换算。</summary>
        public Vector3 StartButtonWorld => transform.TransformPoint(_startCenter);

        /// <summary>退出按钮的世界坐标，供 --shot 验证按钮可点。</summary>
        public Vector3 ExitButtonWorld => transform.TransformPoint(_exitCenter);

        /// <summary>
        /// 创建 HubView 组件并立即 Build，返回实例。
        /// </summary>
        public static HubView Create(Transform parent, Palette palette, Localization localization)
        {
            var go = new GameObject("HubView");
            if (parent != null) go.transform.SetParent(parent, false);
            var hub = go.AddComponent<HubView>();
            hub.Build(palette, localization);
            return hub;
        }

        /// <summary>
        /// 搭建纯色底板与两个按钮；所有文字都来自 ui.csv，不在代码里写死。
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

            _title = NewText("title", transform, font, 0.2f, _palette.SnakeHead, TextAnchor.MiddleCenter);
            _title.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            _title.text = _localization.T("ui.hub.title");

            _startCenter = BuildButton("start", "ui.hub.start", 0.55f, _palette.SnakeHead, font, out _startRoot);
            _exitCenter = BuildButton("exit", "ui.hub.exit", -1.15f, _palette.Food, font, out _exitRoot);

            _hint = NewText("hint", transform, font, 0.07f, _palette.Wall, TextAnchor.MiddleCenter);
            _hint.transform.localPosition = new Vector3(0f, -2.15f, 0f);
            _hint.text = _localization.T("ui.hub.hint");

            // 操作提示放在 Enter/Esc 提示下方，分两行避免超出 12 格宽的面板。
            _controls = NewText("controls", transform, font, 0.052f, _palette.Stairs, TextAnchor.MiddleCenter);
            _controls.transform.localPosition = new Vector3(0f, -2.68f, 0f);
            _controls.text = _localization.T("ui.hub.hint.controls");
            _controls2 = NewText("controls2", transform, font, 0.052f, _palette.Stairs, TextAnchor.MiddleCenter);
            _controls2.transform.localPosition = new Vector3(0f, -3.08f, 0f);
            _controls2.text = _localization.T("ui.hub.hint.controls2");

            // 死亡/结局/主动退出回到房间时，用按钮下方这一块显示本局结算。
            _resultTitle = NewText("result_title", transform, font, 0.09f, _palette.SnakeHead, TextAnchor.MiddleCenter);
            _resultTitle.transform.localPosition = new Vector3(0f, -1.35f, 0f);
            _resultRows = new[]
            {
                NewText("result_level", transform, font, 0.06f, _palette.Stairs, TextAnchor.MiddleCenter),
                NewText("result_kills", transform, font, 0.06f, _palette.Stairs, TextAnchor.MiddleCenter),
                NewText("result_gold", transform, font, 0.06f, _palette.Stairs, TextAnchor.MiddleCenter)
            };
            _resultRows[0].transform.localPosition = new Vector3(0f, -2.05f, 0f);
            _resultRows[1].transform.localPosition = new Vector3(0f, -2.6f, 0f);
            _resultRows[2].transform.localPosition = new Vector3(0f, -3.15f, 0f);
            // 首次启动还没有本局：先隐藏整块，只显示标题、按钮和键盘提示。
            ShowResult(null);
        }

        /// <summary>
        /// 显示或隐藏本局结算块。传 null 时收起标题与三行统计，并恢复底部提示；
        /// 传快照时把标题和「到达层数 / 击杀 / 局内金币」一起显示，提示暂时让位。
        /// </summary>
        public void ShowResult(HubResult? result)
        {
            var hasResult = result.HasValue;
            // 有结算块时把两个按钮上移，给标题和三行统计让出面板下半部。
            ApplyLayout(hasResult);
            if (_resultTitle != null)
            {
                _resultTitle.text = hasResult ? _localization.T(result.Value.TitleKey) : string.Empty;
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

                foreach (var row in _resultRows)
                {
                    if (!hasResult) row.text = string.Empty;
                    row.gameObject.SetActive(hasResult);
                }
            }

            if (_hint != null) _hint.gameObject.SetActive(!hasResult);
            if (_controls != null) _controls.gameObject.SetActive(!hasResult);
            if (_controls2 != null) _controls2.gameObject.SetActive(!hasResult);
        }

        /// <summary>
        /// 按是否显示结算块摆放按钮：无结算时保持原来的上下位置；
        /// 有结算时整体上移，让标题与三行统计都落在面板内且不压住按钮。
        /// </summary>
        private void ApplyLayout(bool hasResult)
        {
            _startCenter = new Vector3(0f, hasResult ? 0.9f : 0.55f, 0f);
            _exitCenter = new Vector3(0f, hasResult ? -0.4f : -1.15f, 0f);
            if (_startRoot != null) _startRoot.transform.localPosition = _startCenter;
            if (_exitRoot != null) _exitRoot.transform.localPosition = _exitCenter;
        }

        /// <summary>
        /// 世界坐标命中测试：返回鼠标落在哪个按钮上，供 Game 层决定开始还是退出。
        /// </summary>
        public HubAction HitTest(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            if (Inside(local, _startCenter)) return HubAction.Start;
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
