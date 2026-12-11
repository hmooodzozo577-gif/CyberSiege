using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    public enum TextAlign
    {
        Start,
        Center,
        End
    }

    public enum TextVAlign
    {
        Top,
        Middle,
        Bottom
    }

    /// <summary>
    /// Text wrapper used by every label. Resolves a localization key (or raw text), re-renders on language change,
    /// maps logical Start/End alignment to Left/Right for LTR/RTL, and for Arabic performs shaping,
    /// line wrapping in logical order, then bidi reordering per line.
    /// </summary>
    [RequireComponent(typeof(Text))]
    [DisallowMultipleComponent]
    public class LocalizedLabel : MonoBehaviour
    {
        public string key;
        [TextArea] public string rawText;
        public TextAlign align = TextAlign.Start;
        public TextVAlign verticalAlign = TextVAlign.Middle;
        public bool wrap;

        static TextGenerator generator;

        Text text;
        object[] args;
        float lastWidth = -1f;
        bool refreshing;
        bool pendingRefresh;

        public Text Text
        {
            get
            {
                if (text == null) text = GetComponent<Text>();
                return text;
            }
        }

        public string LogicalText
        {
            get
            {
                if (!string.IsNullOrEmpty(key))
                    return args != null && args.Length > 0 ? Loc.Format(key, args) : Loc.Get(key);
                return rawText ?? string.Empty;
            }
        }

        public string DisplayedText => Text.text;

        void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
        }

        public void SetKey(string newKey, params object[] newArgs)
        {
            key = newKey;
            args = newArgs;
            rawText = null;
            Refresh();
        }

        public void SetRaw(string value)
        {
            if (string.IsNullOrEmpty(key) && rawText == value && args == null && lastWidth >= 0f) return;
            key = null;
            args = null;
            rawText = value;
            Refresh();
        }

        public void SetColor(Color c) => Text.color = c;

        public void Refresh()
        {
            if (refreshing) return;
            refreshing = true;
            try
            {
                var t = Text;
                bool rtl = Loc.IsRtl;
                t.alignment = ResolveAlignment(align, verticalAlign, rtl);
                string logical = LogicalText;
                if (RtlTextLayout.NeedsProcessing(logical, rtl))
                {
                    t.horizontalOverflow = HorizontalWrapMode.Overflow;
                    t.text = RtlTextLayout.Process(logical, rtl, wrap ? (System.Func<string, List<string>>)BreakLines : null);
                }
                else
                {
                    t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
                    t.text = logical;
                }
                lastWidth = t.rectTransform.rect.width;
            }
            finally
            {
                refreshing = false;
            }
        }

        // Width changes arrive during uGUI's layout pass; re-wrapping is deferred to LateUpdate so the
        // label never marks itself dirty while the canvas is rebuilding.
        void OnRectTransformDimensionsChange()
        {
            if (!isActiveAndEnabled || refreshing || !wrap) return;
            float w = Text.rectTransform.rect.width;
            if (Mathf.Abs(w - lastWidth) > 0.5f) pendingRefresh = true;
        }

        void LateUpdate()
        {
            if (!pendingRefresh) return;
            pendingRefresh = false;
            Refresh();
        }

        /// <summary>Uses the Text's own generator settings to find line breaks on the shaped logical string.</summary>
        List<string> BreakLines(string shaped)
        {
            var result = new List<string>();
            var t = Text;
            float width = t.rectTransform.rect.width;
            foreach (var para in shaped.Split('\n'))
            {
                if (width <= 1f || para.Length == 0 || t.font == null)
                {
                    result.Add(para);
                    continue;
                }

                if (generator == null) generator = new TextGenerator();
                var settings = t.GetGenerationSettings(new Vector2(width, 100000f));
                settings.horizontalOverflow = HorizontalWrapMode.Wrap;
                settings.verticalOverflow = VerticalWrapMode.Overflow;
                settings.richText = false;
                settings.resizeTextForBestFit = false;
                settings.generateOutOfBounds = true;
                settings.updateBounds = false;
                generator.Populate(para, settings);
                var lines = generator.lines;
                if (lines == null || lines.Count <= 1)
                {
                    result.Add(para);
                    continue;
                }

                for (int i = 0; i < lines.Count; i++)
                {
                    int start = Mathf.Clamp(lines[i].startCharIdx, 0, para.Length);
                    int end = i + 1 < lines.Count ? Mathf.Clamp(lines[i + 1].startCharIdx, start, para.Length) : para.Length;
                    if (end > start) result.Add(para.Substring(start, end - start));
                }
            }
            return result;
        }

        public static TextAnchor ResolveAlignment(TextAlign h, TextVAlign v, bool rtl)
        {
            int col;
            if (h == TextAlign.Center) col = 1;
            else if (h == TextAlign.Start) col = rtl ? 2 : 0;
            else col = rtl ? 0 : 2;
            int row = v == TextVAlign.Top ? 0 : (v == TextVAlign.Middle ? 1 : 2);
            return (TextAnchor)(row * 3 + col);
        }
    }
}
