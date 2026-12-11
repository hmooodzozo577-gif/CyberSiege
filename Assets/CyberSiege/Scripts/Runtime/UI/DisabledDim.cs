using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Dims the labels/icons of a disabled control so the disabled state is readable without colour alone.</summary>
    public class DisabledDim : MonoBehaviour
    {
        public Selectable target;
        public Graphic[] graphics;
        [Range(0f, 1f)] public float disabledAlpha = 0.45f;

        bool? last;

        void LateUpdate()
        {
            if (target == null) return;
            bool on = target.IsInteractable();
            if (last == on) return;
            last = on;
            foreach (var g in graphics)
            {
                if (g == null) continue;
                var c = g.color;
                c.a = on ? 1f : disabledAlpha;
                g.color = c;
            }
        }
    }
}
