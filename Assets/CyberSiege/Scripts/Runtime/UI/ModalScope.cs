using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>
    /// Marks a dialog/panel as the current input scope. While open it receives Esc (onCancel), keeps keyboard
    /// focus inside itself (UIKeyboardRouter) and, when closed, restores the selection that was active before -
    /// so a key press in a dialog never falls through to a gameplay command.
    /// </summary>
    public class ModalScope : MonoBehaviour
    {
        static readonly List<ModalScope> Stack = new List<ModalScope>();

        public Selectable defaultSelection;
        public bool deactivateOnCancel = true;
        public bool restoreSelectionOnClose = true;

        /// <summary>Set by the owning controller; when null and deactivateOnCancel is set, Esc closes the scope.</summary>
        public Action onCancel;

        GameObject previousSelection;

        public static ModalScope Top => Stack.Count > 0 ? Stack[Stack.Count - 1] : null;
        public static int OpenCount => Stack.Count;

        void OnEnable()
        {
            Stack.Remove(this);
            Stack.Add(this);
            var es = EventSystem.current;
            previousSelection = es != null ? es.currentSelectedGameObject : null;
            if (previousSelection != null && previousSelection.transform.IsChildOf(transform)) previousSelection = null;
            FocusDefault();
        }

        void OnDisable()
        {
            bool wasTop = Top == this;
            Stack.Remove(this);
            if (!wasTop || !restoreSelectionOnClose) return;
            var es = EventSystem.current;
            if (es == null) return;
            if (previousSelection != null && previousSelection.activeInHierarchy)
            {
                es.SetSelectedGameObject(previousSelection);
            }
            else if (Top != null)
            {
                Top.FocusDefault();
            }
            else
            {
                es.SetSelectedGameObject(null);
            }
        }

        public bool Contains(GameObject go) => go != null && go.transform.IsChildOf(transform);

        public void FocusDefault()
        {
            var es = EventSystem.current;
            if (es == null) return;
            var target = defaultSelection;
            if (target == null || !target.isActiveAndEnabled || !target.IsInteractable())
            {
                target = null;
                foreach (var s in GetComponentsInChildren<Selectable>())
                {
                    if (!s.isActiveAndEnabled || !s.IsInteractable() || s.navigation.mode == Navigation.Mode.None) continue;
                    target = s;
                    break;
                }
            }
            es.SetSelectedGameObject(target != null ? target.gameObject : null);
        }

        public bool HandleCancel()
        {
            if (onCancel != null)
            {
                onCancel();
                return true;
            }
            if (deactivateOnCancel)
            {
                gameObject.SetActive(false);
                return true;
            }
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Stack.Clear();
    }
}
