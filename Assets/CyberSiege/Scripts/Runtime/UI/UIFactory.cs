using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    public enum FontKind
    {
        Regular,
        Bold,
        Mono
    }

    /// <summary>
    /// Builds consistently styled uGUI elements. The editor scene builder uses it to author the scenes
    /// (which stay editable by hand afterwards) and the HUD uses it for rows created at runtime.
    /// </summary>
    public static class UIFactory
    {
        public static readonly Color TextColor = Hex("F3F7FC");
        public static readonly Color TextDim = Hex("9FB3C8");
        public static readonly Color Cyan = Hex("3FB8E9");
        public static readonly Color CyanLight = Hex("8FE0FF");
        public static readonly Color Coral = Hex("FF646D");
        public static readonly Color Green = Hex("4EE6A3");
        public static readonly Color Amber = Hex("FFC857");
        public static readonly Color Background = Hex("0B1222");
        public static readonly Color PanelColor = Hex("12243C");

        public static UISkin Skin;
        public static FontSet Fonts;

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex.TrimStart('#'), out var c);
            return c;
        }

        public static void Use(GameCatalog catalog)
        {
            Skin = catalog.ui;
            Fonts = catalog.fonts;
        }

        public static bool EnsureSkin()
        {
            if (Skin != null && Fonts != null && Fonts.regular != null) return true;
            var c = GameCatalog.Instance;
            if (c == null) return false;
            Use(c);
            return true;
        }

        public static Font GetFont(FontKind kind)
        {
            switch (kind)
            {
                case FontKind.Bold: return Fonts.bold != null ? Fonts.bold : Fonts.regular;
                case FontKind.Mono: return Fonts.mono != null ? Fonts.mono : Fonts.bold;
                default: return Fonts.regular;
            }
        }

        // ---- rect helpers ------------------------------------------------------------------------
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            if (parent != null) rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Fill(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        // ---- primitives --------------------------------------------------------------------------
        public static Image Image(Transform parent, string name, Sprite sprite, Color color, bool sliced = false, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.raycastTarget = raycast;
            if (!sliced && sprite != null) img.preserveAspect = true;
            return img;
        }

        public static Image Panel(Transform parent, string name, Sprite sprite)
        {
            var img = Image(parent, name, sprite, Color.white, true, true);
            return img;
        }

        public static Image Dim(Transform parent, float alpha = 0.78f)
        {
            var img = Image(parent, "Dim", Skin.white, new Color(0.02f, 0.04f, 0.09f, alpha), false, true);
            img.preserveAspect = false;
            Fill(img.rectTransform);
            return img;
        }

        public static LocalizedLabel Label(Transform parent, string name, string key, int size, Color color,
            FontKind font = FontKind.Regular, TextAlign align = TextAlign.Start, TextVAlign valign = TextVAlign.Middle, bool wrap = false)
        {
            var rt = Rect(name, parent);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = GetFont(font);
            text.fontSize = size;
            text.color = color;
            text.supportRichText = false;
            text.raycastTarget = false;
            text.lineSpacing = 1.1f;
            text.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = LocalizedLabel.ResolveAlignment(align, valign, false);
            text.text = string.IsNullOrEmpty(key) ? string.Empty : Loc.Get(key);
            var label = rt.gameObject.AddComponent<LocalizedLabel>();
            label.key = key;
            label.align = align;
            label.verticalAlign = valign;
            label.wrap = wrap;
            return label;
        }

        public static LayoutElement LE(Component c, float prefW = -1, float prefH = -1, float flexW = -1, float flexH = -1)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = prefW;
            le.preferredHeight = prefH;
            le.flexibleWidth = flexW;
            le.flexibleHeight = flexH;
            if (prefW >= 0) le.minWidth = prefW;
            if (prefH >= 0) le.minHeight = prefH;
            return le;
        }

        public static VerticalLayoutGroup VLayout(GameObject go, float spacing, RectOffset padding, TextAnchor align, bool controlWidth = true, bool expandWidth = true)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding ?? new RectOffset();
            v.childAlignment = align;
            v.childControlWidth = controlWidth;
            v.childControlHeight = true;
            v.childForceExpandWidth = expandWidth;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HLayout(GameObject go, float spacing, RectOffset padding, TextAnchor align, bool mirror = true)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = padding ?? new RectOffset();
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            if (mirror) Mirror(go, false, true, false);
            return h;
        }

        public static RtlMirror Mirror(GameObject go, bool rect, bool layout, bool flipIcon)
        {
            var m = go.GetComponent<RtlMirror>();
            if (m == null) m = go.AddComponent<RtlMirror>();
            m.mirrorRect = rect;
            m.mirrorLayout = layout;
            m.flipIcon = flipIcon;
            return m;
        }

        public static RectOffset Pad(int all) => new RectOffset(all, all, all, all);

        public static RectOffset Pad(int horizontal, int vertical) => new RectOffset(horizontal, horizontal, vertical, vertical);

        // ---- controls ----------------------------------------------------------------------------
        static void StyleSelectable(Selectable s, Image target)
        {
            s.targetGraphic = target;
            s.transition = Selectable.Transition.SpriteSwap;
            s.spriteState = new SpriteState
            {
                highlightedSprite = Skin.btnHover,
                pressedSprite = Skin.btnPressed,
                selectedSprite = Skin.btnFocus,
                disabledSprite = Skin.btnDisabled
            };
            s.gameObject.AddComponent<SelectOnHover>();
        }

        public static Button Button(Transform parent, string name, string key, Sprite icon, int fontSize = 20, float height = 52f, bool back = false)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(260, height);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Skin.btnNormal;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            var b = rt.gameObject.AddComponent<Button>();
            StyleSelectable(b, img);
            HLayout(rt.gameObject, 10, new RectOffset(16, 16, 4, 4), TextAnchor.MiddleCenter);
            Image ic = null;
            if (icon != null)
            {
                ic = Image(rt, "Icon", icon, Color.white);
                LE(ic, 32, 32);
                if (back) Mirror(ic.gameObject, false, false, true);
            }
            var label = Label(rt, "Label", key, fontSize, TextColor, FontKind.Bold, TextAlign.Center);
            LE(label, -1, height - 8);
            var dim = rt.gameObject.AddComponent<DisabledDim>();
            dim.target = b;
            dim.graphics = ic != null ? new Graphic[] { label.Text, ic } : new Graphic[] { label.Text };
            rt.gameObject.AddComponent<UIButtonSound>().isBack = back;
            LE(b, -1, height);
            return b;
        }

        public static Button IconButton(Transform parent, string name, Sprite icon, float size)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(size, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Skin.btnNormal;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            var b = rt.gameObject.AddComponent<Button>();
            StyleSelectable(b, img);
            var ic = Image(rt, "Icon", icon, Color.white);
            Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32, 32));
            rt.gameObject.AddComponent<UIButtonSound>();
            LE(b, size, size);
            return b;
        }

        public static Slider Slider(Transform parent, string name, float width)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(width, 32);
            LE(rt, width, 32);
            // The background and handle must be raycast targets, otherwise the mouse cannot press or drag the slider.
            var bg = Image(rt, "Background", Skin.barBg, Color.white, sliced: true, raycast: true);
            Fill(bg.rectTransform, 0, 0, 9, 9);
            var fillArea = Rect("Fill Area", rt);
            Fill(fillArea, 5, 5, 13, 13);
            var fill = Image(fillArea, "Fill", Skin.barFill, Cyan, true);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = Rect("Handle Slide Area", rt);
            Fill(handleArea, 8, 8, 0, 0);
            var handle = Image(handleArea, "Handle", Skin.sliderHandle, Color.white, raycast: true);
            handle.preserveAspect = false;
            handle.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(16, 0);
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.transition = Selectable.Transition.ColorTint;
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = new Color(0.75f, 0.82f, 0.9f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = CyanLight;
            colors.selectedColor = Amber;
            colors.disabledColor = new Color(0.4f, 0.4f, 0.45f);
            s.colors = colors;
            rt.gameObject.AddComponent<SelectOnHover>();
            return s;
        }

        public static Toggle Toggle(Transform parent, string name)
        {
            var rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(40, 40);
            LE(rt, 40, 40);
            // The box is the click target of the toggle, so it must receive raycasts.
            var box = Image(rt, "Box", Skin.toggleBox, Color.white, sliced: true, raycast: true);
            Fill(box.rectTransform);
            var check = Image(box.rectTransform, "Check", Skin.toggleCheck, Color.white);
            check.preserveAspect = false;
            Fill(check.rectTransform, 4, 4, 4, 4);
            var t = rt.gameObject.AddComponent<Toggle>();
            t.targetGraphic = box;
            t.graphic = check;
            t.isOn = false;
            t.transition = Selectable.Transition.ColorTint;
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = new Color(0.8f, 0.85f, 0.92f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = CyanLight;
            colors.selectedColor = Amber;
            t.colors = colors;
            rt.gameObject.AddComponent<SelectOnHover>();
            return t;
        }

        public static Canvas Canvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            scaler.referencePixelsPerUnit = 100f;
            return canvas;
        }

        public static ModalScope Modal(GameObject root, Selectable defaultSelection, bool deactivateOnCancel = true)
        {
            var m = root.GetComponent<ModalScope>();
            if (m == null) m = root.AddComponent<ModalScope>();
            m.defaultSelection = defaultSelection;
            m.deactivateOnCancel = deactivateOnCancel;
            return m;
        }
    }
}
