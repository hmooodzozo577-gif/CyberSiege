using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Hovering with the mouse moves keyboard focus too, so there is never a second highlighted control.</summary>
    [RequireComponent(typeof(Selectable))]
    public class SelectOnHover : MonoBehaviour, IPointerEnterHandler
    {
        public void OnPointerEnter(PointerEventData eventData)
        {
            var s = GetComponent<Selectable>();
            if (s == null || !s.IsInteractable() || EventSystem.current == null) return;
            var top = ModalScope.Top;
            if (top != null && !top.Contains(gameObject)) return;
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
