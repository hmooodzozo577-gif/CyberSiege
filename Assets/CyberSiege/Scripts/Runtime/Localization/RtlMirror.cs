using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>
    /// Mirrors UI layout for right-to-left languages: flips anchors/pivot/position horizontally, reverses
    /// horizontal layout groups and can flip directional icons (arrows). World space and the minimap are never mirrored.
    /// The values captured on Awake are the authored LTR layout.
    /// </summary>
    [DisallowMultipleComponent]
    public class RtlMirror : MonoBehaviour
    {
        public bool mirrorRect;
        public bool mirrorLayout = true;
        public bool flipIcon;

        bool captured;
        Vector2 anchorMin, anchorMax, pivot, position;
        TextAnchor layoutAlignment;
        float scaleX;

        void Awake() => Capture();

        void OnEnable()
        {
            Loc.LanguageChanged += Apply;
            Apply();
        }

        void OnDisable() => Loc.LanguageChanged -= Apply;

        void Capture()
        {
            if (captured) return;
            captured = true;
            var rt = transform as RectTransform;
            if (rt != null)
            {
                anchorMin = rt.anchorMin;
                anchorMax = rt.anchorMax;
                pivot = rt.pivot;
                position = rt.anchoredPosition;
            }
            var h = GetComponent<HorizontalLayoutGroup>();
            if (h != null) layoutAlignment = h.childAlignment;
            scaleX = Mathf.Abs(transform.localScale.x);
        }

        public void Apply()
        {
            Capture();
            bool rtl = Loc.IsRtl;
            var rt = transform as RectTransform;
            if (mirrorRect && rt != null)
            {
                rt.anchorMin = rtl ? new Vector2(1f - anchorMax.x, anchorMin.y) : anchorMin;
                rt.anchorMax = rtl ? new Vector2(1f - anchorMin.x, anchorMax.y) : anchorMax;
                rt.pivot = rtl ? new Vector2(1f - pivot.x, pivot.y) : pivot;
                rt.anchoredPosition = rtl ? new Vector2(-position.x, position.y) : position;
            }

            if (mirrorLayout)
            {
                var h = GetComponent<HorizontalLayoutGroup>();
                if (h != null)
                {
                    h.reverseArrangement = rtl;
                    h.childAlignment = rtl ? MirrorAnchor(layoutAlignment) : layoutAlignment;
                }
            }

            if (flipIcon)
            {
                var s = transform.localScale;
                transform.localScale = new Vector3(rtl ? -scaleX : scaleX, s.y, s.z);
            }
        }

        static TextAnchor MirrorAnchor(TextAnchor a)
        {
            int i = (int)a;
            int row = i / 3;
            int col = i % 3;
            return (TextAnchor)(row * 3 + (2 - col));
        }
    }
}
