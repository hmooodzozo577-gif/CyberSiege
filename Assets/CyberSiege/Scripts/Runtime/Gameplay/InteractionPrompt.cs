using UnityEngine;

namespace CyberSiege
{
    /// <summary>"E  Inspect device" bubble that follows the focused server on screen.</summary>
    public class InteractionPrompt : MonoBehaviour
    {
        public RectTransform root;
        public Camera worldCamera;

        ServerStation target;
        RectTransform canvasRect;

        public ServerStation Target => target;

        void Awake()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null) canvasRect = canvas.rootCanvas.transform as RectTransform;
            root.gameObject.SetActive(false);
        }

        public void Show(ServerStation station)
        {
            target = station;
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            Reposition();
        }

        public void Hide()
        {
            target = null;
            if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (target != null) Reposition();
        }

        void Reposition()
        {
            if (worldCamera == null || canvasRect == null || target == null) return;
            Vector3 screen = worldCamera.WorldToScreenPoint(target.PromptAnchor);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local))
                root.anchoredPosition = local;
        }
    }
}
