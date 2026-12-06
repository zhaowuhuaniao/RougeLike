using Rougelike.Core.I18n;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>设置面板上一次鼠标命中的元素；None 表示点在空白处。</summary>
    public enum SettingsAction
    {
        None,
        /// <summary>点击「-」：主音量减一档。</summary>
        VolumeDown,
        /// <summary>点击「+」：主音量加一档。</summary>
        VolumeUp,
        /// <summary>点击音量条：按点击位置直接设定音量。</summary>
        VolumeBar,
        /// <summary>点击静音开关：切换静音。</summary>
        Mute,
        /// <summary>点击「返回」：关闭设置面板。</summary>
        Back
    }

    /// <summary>一次命中的结果：动作 + 点击音量条时算出的目标音量（0..100）。</summary>
    public readonly struct SettingsHit
    {
        /// <summary>命中的控件。</summary>
        public SettingsAction Action { get; }
        /// <summary>点击音量条时的目标音量；其他动作返回 -1。</summary>
        public int Volume { get; }

        /// <summary>创建一个命中结果。</summary>
        public SettingsHit(SettingsAction action, int volume = -1)
        {
            Action = action;
            Volume = volume;
        }
    }

    /// <summary>
    /// 设置覆盖面板：主音量（-/+/点击条）、静音开关与返回按钮。
    /// 和 HubView 一样，这一层只负责摆放纯色块与命中判定，不读鼠标、不改存档；
    /// 真正的音量生效与 profile 落盘由 Game 层的 GameBootstrap 负责。
    /// </summary>
    public sealed class SettingsView : MonoBehaviour
    {
        private const float PanelWidth = 10f;
        private const float PanelHeight = 6f;
        private const float PanelBorder = 0.06f;

        // 音量行：两边是 - / +，中间是可按位置取值的音量条。
        private const float VolumeLabelY = 1.35f;
        private const float VolumeRowY = 0.55f;
        private const float StepButtonWidth = 1.0f;
        private const float StepButtonHeight = 0.8f;
        private const float StepButtonX = 3.9f;
        private const float BarWidth = 5.4f;
        private const float BarHeight = 0.34f;
        private const float BarLeft = -BarWidth * 0.5f;

        // 静音开关与返回按钮上下排列；返回在面板底部。
        private const float MuteY = -0.65f;
        private const float MuteWidth = 5.6f;
        private const float MuteHeight = 0.9f;
        private const float BackY = -1.9f;
        private const float BackWidth = 4.0f;
        private const float BackHeight = 0.9f;

        // 排序层压在 Hub 之上：Hub 最高是 TextOrder=10，这里从 30 起。
        private const int DimOrder = 30;
        private const int PanelOrder = 31;
        private const int BarOrder = 32;
        private const int ButtonFillOrder = 33;
        private const int TextOrder = 34;

        private Palette _palette;
        private Localization _localization;
        private Font _font;
        private TextMesh _title;
        private TextMesh _volumeLabel;
        private TextMesh _minusLabel;
        private TextMesh _plusLabel;
        private TextMesh _muteLabel;
        private TextMesh _backLabel;
        private TextMesh _hint;
        private SpriteRenderer _barFill;
        private SpriteRenderer _muteFill;
        private int _volume = 100;
        private bool _muted;
        private Vector3 _barCenter = new Vector3(0f, VolumeRowY, 0f);

        /// <summary>当前显示的音量 0..100，供调试接口与 --shot 断言。</summary>
        public int Volume => _volume;

        /// <summary>当前显示的静音状态，供调试接口与 --shot 断言。</summary>
        public bool Muted => _muted;

        /// <summary>「-」按钮中心的世界坐标，供 --shot 模拟真实点击。</summary>
        public Vector3 MinusButtonWorld => transform.TransformPoint(new Vector3(-StepButtonX, VolumeRowY, 0f));

        /// <summary>「+」按钮中心的世界坐标。</summary>
        public Vector3 PlusButtonWorld => transform.TransformPoint(new Vector3(StepButtonX, VolumeRowY, 0f));

        /// <summary>音量条中心的世界坐标；点在正中间应得到 50%。</summary>
        public Vector3 VolumeBarWorld => transform.TransformPoint(_barCenter);

        /// <summary>静音开关中心的世界坐标。</summary>
        public Vector3 MuteButtonWorld => transform.TransformPoint(new Vector3(0f, MuteY, 0f));

        /// <summary>返回按钮中心的世界坐标。</summary>
        public Vector3 BackButtonWorld => transform.TransformPoint(new Vector3(0f, BackY, 0f));

        /// <summary>音量行文字，供 --shot 日志确认显示了百分比。</summary>
        public string VolumeText => _volumeLabel != null ? _volumeLabel.text : string.Empty;

        /// <summary>静音行文字，供 --shot 日志确认显示了开/关。</summary>
        public string MuteText => _muteLabel != null ? _muteLabel.text : string.Empty;

        /// <summary>返回按钮文字，供 --shot 日志确认按钮存在。</summary>
        public string BackText => _backLabel != null ? _backLabel.text : string.Empty;

        /// <summary>创建设置面板并立即 Build，返回实例。</summary>
        public static SettingsView Create(Transform parent, Palette palette, Localization localization)
        {
            var go = new GameObject("SettingsView");
            if (parent != null) go.transform.SetParent(parent, false);
            var view = go.AddComponent<SettingsView>();
            view.Build(palette, localization);
            return view;
        }

        /// <summary>
        /// 搭建纯色遮罩、面板与所有控件；文字全部来自 ui.csv，不在代码里写死。
        /// </summary>
        public void Build(Palette palette, Localization localization)
        {
            _palette = palette ?? new Palette();
            _localization = localization ?? new Localization();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 半透明遮罩盖住整个视口，既压暗背景，也让面板看起来是独立一层。
            var dim = NewSprite("dim", transform, new Color(0f, 0f, 0f, 0.55f), DimOrder);
            dim.transform.localScale = new Vector3(40f, 30f, 1f);

            var panel = NewSprite("panel", transform, _palette.Open, PanelOrder);
            panel.transform.localScale = new Vector3(PanelWidth, PanelHeight, 1f);
            BuildPanelBorder();

            _title = NewText("title", transform, 0.16f, _palette.SnakeHead, TextAnchor.MiddleCenter);
            _title.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            _title.text = _localization.T("ui.settings.title");

            // 音量标题单独一行，避免和左右按钮挤在一起。
            _volumeLabel = NewText("volume", transform, 0.1f, _palette.SnakeHead, TextAnchor.MiddleCenter);
            _volumeLabel.transform.localPosition = new Vector3(0f, VolumeLabelY, 0f);

            // 音量条背景与已填充部分；填充宽度随音量伸缩，锚点在左边。
            var barBack = NewSprite("bar_back", transform, _palette.Wall, BarOrder);
            barBack.transform.localPosition = _barCenter;
            barBack.transform.localScale = new Vector3(BarWidth, BarHeight, 1f);
            _barFill = NewSprite("bar_fill", transform, _palette.SnakeHead, BarOrder + 1);
            _barFill.transform.localPosition = _barCenter;

            // 「-」「+」是真正可点的按钮，标题里也写了（- / +），键盘左右键等价。
            BuildSmallButton("minus", "ui.settings.minus", -StepButtonX, VolumeRowY,
                StepButtonWidth, StepButtonHeight, _palette.Food, out _minusLabel);
            BuildSmallButton("plus", "ui.settings.plus", StepButtonX, VolumeRowY,
                StepButtonWidth, StepButtonHeight, _palette.SnakeHead, out _plusLabel);

            // 静音开关：整行按钮，文字直接显示「静音：开/关」。
            _muteFill = NewSprite("mute_fill", transform, _palette.Wall, ButtonFillOrder);
            _muteFill.transform.localPosition = new Vector3(0f, MuteY, 0f);
            _muteFill.transform.localScale = new Vector3(MuteWidth, MuteHeight, 1f);
            var muteInner = NewSprite("mute_inner", transform, _palette.Open, ButtonFillOrder + 1);
            muteInner.transform.localPosition = new Vector3(0f, MuteY, 0f);
            muteInner.transform.localScale = new Vector3(MuteWidth - 0.12f, MuteHeight - 0.12f, 1f);
            _muteLabel = NewText("mute_label", transform, 0.11f, _palette.SnakeHead, TextAnchor.MiddleCenter);
            _muteLabel.transform.localPosition = new Vector3(0f, MuteY, 0f);

            // 返回按钮沿用手动按钮的样式；Esc 与它等价。
            BuildSmallButton("back", "ui.settings.back", 0f, BackY,
                BackWidth, BackHeight, _palette.Stairs, out _backLabel);

            _hint = NewText("hint", transform, 0.05f, _palette.Wall, TextAnchor.MiddleCenter);
            _hint.transform.localPosition = new Vector3(0f, -2.72f, 0f);
            _hint.text = _localization.T("ui.settings.hint");

            Render(100, false);
        }

        /// <summary>
        /// 刷新文字与音量条填充。Game 层在打开面板和每次修改后调用，
        /// 面板自身不保存音量与静音，只负责显示传入的值。
        /// </summary>
        public void Render(int volume, bool muted)
        {
            _volume = Mathf.Clamp(volume, 0, 100);
            _muted = muted;

            if (_volumeLabel != null)
                _volumeLabel.text = _localization.T("ui.settings.volume", _volume);
            if (_muteLabel != null)
                _muteLabel.text = _localization.T(_muted ? "ui.settings.mute.on" : "ui.settings.mute.off");

            // 填充宽度按音量比例伸缩，并从左端对齐；0 时缩到不可见但仍保留对象。
            if (_barFill != null)
            {
                var width = BarWidth * (_volume / 100f);
                _barFill.transform.localScale = new Vector3(width, BarHeight - 0.06f, 1f);
                _barFill.transform.localPosition = new Vector3(BarLeft + width * 0.5f, VolumeRowY, 0f);
                _barFill.enabled = width > 0.001f;
            }

            // 静音时把开关底色压暗，除了文字之外还能一眼看出状态。
            if (_muteFill != null)
                _muteFill.color = _muted
                    ? Color.Lerp(_palette.Open, _palette.Background, 0.55f)
                    : _palette.Wall;
        }

        /// <summary>
        /// 世界坐标命中测试：先判四个按钮，再判音量条；音量条按点击位置换算成 0..100。
        /// 只做几何判定，不读鼠标，屏幕→世界换算仍留在 Game 层。
        /// </summary>
        public SettingsHit HitTest(Vector3 world)
        {
            var local = transform.InverseTransformPoint(world);
            if (Inside(local, -StepButtonX, VolumeRowY, StepButtonWidth, StepButtonHeight))
                return new SettingsHit(SettingsAction.VolumeDown);
            if (Inside(local, StepButtonX, VolumeRowY, StepButtonWidth, StepButtonHeight))
                return new SettingsHit(SettingsAction.VolumeUp);
            if (Inside(local, 0f, MuteY, MuteWidth, MuteHeight))
                return new SettingsHit(SettingsAction.Mute);
            if (Inside(local, 0f, BackY, BackWidth, BackHeight))
                return new SettingsHit(SettingsAction.Back);
            if (Inside(local, _barCenter.x, _barCenter.y, BarWidth, BarHeight + 0.24f))
            {
                // 点在音量条左右端之外已被矩形排除；这里把局部 x 线性映射到 0..100。
                var ratio = Mathf.Clamp01((local.x - BarLeft) / BarWidth);
                return new SettingsHit(SettingsAction.VolumeBar, Mathf.RoundToInt(ratio * 100f));
            }
            return new SettingsHit(SettingsAction.None);
        }

        /// <summary>判断本地坐标是否落在指定矩形内。</summary>
        private static bool Inside(Vector3 local, float centerX, float centerY, float width, float height)
        {
            return Mathf.Abs(local.x - centerX) <= width * 0.5f &&
                   Mathf.Abs(local.y - centerY) <= height * 0.5f;
        }

        /// <summary>
        /// 创建一个小按钮：底色块、内嵌亮块与居中文字，返回按钮文字对象。
        /// </summary>
        private void BuildSmallButton(string name, string labelKey, float x, float y,
            float width, float height, Color labelColor, out TextMesh label)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(x, y, 0f);

            var fill = NewSprite("fill", root.transform, _palette.Wall, ButtonFillOrder);
            fill.transform.localScale = new Vector3(width, height, 1f);
            var inner = NewSprite("inner", root.transform, _palette.Open, ButtonFillOrder + 1);
            inner.transform.localScale = new Vector3(width - 0.12f, height - 0.12f, 1f);

            label = NewText("label", root.transform, 0.1f, labelColor, TextAnchor.MiddleCenter);
            label.text = _localization.T(labelKey);
        }

        /// <summary>创建面板四条细边框，让面板和遮罩之间有清晰分界。</summary>
        private void BuildPanelBorder()
        {
            var halfW = PanelWidth * 0.5f;
            var halfH = PanelHeight * 0.5f;
            var top = NewSprite("border_top", transform, _palette.Wall, PanelOrder + 1);
            top.transform.localPosition = new Vector3(0f, halfH, 0f);
            top.transform.localScale = new Vector3(PanelWidth, PanelBorder, 1f);
            var bottom = NewSprite("border_bottom", transform, _palette.Wall, PanelOrder + 1);
            bottom.transform.localPosition = new Vector3(0f, -halfH, 0f);
            bottom.transform.localScale = new Vector3(PanelWidth, PanelBorder, 1f);
            var left = NewSprite("border_left", transform, _palette.Wall, PanelOrder + 1);
            left.transform.localPosition = new Vector3(-halfW, 0f, 0f);
            left.transform.localScale = new Vector3(PanelBorder, PanelHeight, 1f);
            var right = NewSprite("border_right", transform, _palette.Wall, PanelOrder + 1);
            right.transform.localPosition = new Vector3(halfW, 0f, 0f);
            right.transform.localScale = new Vector3(PanelBorder, PanelHeight, 1f);
        }

        /// <summary>创建使用共用白色精灵的 SpriteRenderer，统一设置颜色与排序层。</summary>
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

        /// <summary>创建居中显示的文字，统一字体、字号与排序层。</summary>
        private TextMesh NewText(string name, Transform parent, float size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMesh>();
            text.font = _font;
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
