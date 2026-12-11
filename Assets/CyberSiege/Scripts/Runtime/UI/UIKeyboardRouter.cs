using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>
    /// Keyboard layer on top of the Input System UI module: Enter/Space submit the focused control,
    /// Tab/Shift+Tab cycle focus, arrows pick a default when nothing is focused, Esc goes to the top
    /// ModalScope first and otherwise to the scene's cancel action (e.g. pause in Gameplay).
    /// </summary>
    [RequireComponent(typeof(EventSystem))]
    public class UIKeyboardRouter : MonoBehaviour
    {
        /// <summary>Scene-level Esc action, set by the scene controller in Start.</summary>
        public static Action SceneCancel;

        public static UIKeyboardRouter Current { get; private set; }

        [Tooltip("Focused when an arrow key is pressed and nothing is selected (menus only).")]
        [OptionalReference] public Selectable sceneDefault;

        EventSystem es;
        GameObject lastSelected;
        GameObject lastValidInScope;
        int lastSubmitFrame = -1;
        readonly List<Selectable> buffer = new List<Selectable>();

        void Awake()
        {
            es = GetComponent<EventSystem>();
            Current = this;
            var module = GetComponent<InputSystemUIInputModule>();
            if (module != null)
            {
                if (module.actionsAsset == null) module.AssignDefaultActions();
                // Submit and Cancel are routed here so Enter and Space behave the same and Esc has one owner.
                module.submit = null;
                module.cancel = null;
            }
        }

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            SceneCancel = null;
        }

        void Update()
        {
            var sel = es.currentSelectedGameObject;
            KeepFocusInScope(ref sel);
            if (sel != lastSelected)
            {
                if (sel != null && lastSelected != null)
                {
                    var clips = AudioManager.Clips;
                    if (clips != null) AudioManager.PlaySfx(clips.uiMove, 0.5f);
                }
                lastSelected = sel;
            }

            var kb = Keyboard.current;
            if (kb == null || SceneRouter.IsLoading) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                HandleCancel();
                return;
            }

            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                Submit();
                return;
            }

            if (kb.tabKey.wasPressedThisFrame)
            {
                Cycle(kb.shiftKey.isPressed ? -1 : 1);
                return;
            }

            bool arrow = kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
                         kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame;
            if (arrow && (sel == null || !sel.activeInHierarchy)) FocusDefault();
        }

        void KeepFocusInScope(ref GameObject sel)
        {
            var top = ModalScope.Top;
            if (top == null || sel == null)
            {
                lastValidInScope = null;
                return;
            }
            if (top.Contains(sel))
            {
                lastValidInScope = sel;
                return;
            }
            if (lastValidInScope != null && lastValidInScope.activeInHierarchy && top.Contains(lastValidInScope))
                es.SetSelectedGameObject(lastValidInScope);
            else
                top.FocusDefault();
            sel = es.currentSelectedGameObject;
        }

        public static void HandleCancel()
        {
            var top = ModalScope.Top;
            if (top != null && top.HandleCancel()) return;
            SceneCancel?.Invoke();
        }

        void Submit()
        {
            if (Time.frameCount == lastSubmitFrame) return;
            var sel = es.currentSelectedGameObject;
            if (sel == null || !sel.activeInHierarchy) return;
            var s = sel.GetComponent<Selectable>();
            if (s == null || !s.IsInteractable()) return;
            lastSubmitFrame = Time.frameCount;
            ExecuteEvents.Execute(sel, new BaseEventData(es), ExecuteEvents.submitHandler);
        }

        public void FocusDefault()
        {
            var top = ModalScope.Top;
            if (top != null)
            {
                top.FocusDefault();
                return;
            }
            if (sceneDefault != null && sceneDefault.isActiveAndEnabled && sceneDefault.IsInteractable())
                es.SetSelectedGameObject(sceneDefault.gameObject);
        }

        void Cycle(int dir)
        {
            var top = ModalScope.Top;
            buffer.Clear();
            foreach (var s in Selectable.allSelectablesArray)
            {
                if (s == null || !s.IsInteractable() || s.navigation.mode == Navigation.Mode.None) continue;
                if (top != null && !top.Contains(s.gameObject)) continue;
                buffer.Add(s);
            }
            if (buffer.Count == 0) return;

            bool rtl = Loc.IsRtl;
            buffer.Sort((a, b) =>
            {
                Vector3 pa = a.transform.position, pb = b.transform.position;
                if (Mathf.Abs(pa.y - pb.y) > 4f) return pb.y.CompareTo(pa.y);
                return rtl ? pb.x.CompareTo(pa.x) : pa.x.CompareTo(pb.x);
            });

            var current = es.currentSelectedGameObject;
            int index = -1;
            for (int i = 0; i < buffer.Count; i++)
                if (buffer[i].gameObject == current) index = i;
            int next = index < 0 ? (dir > 0 ? 0 : buffer.Count - 1) : (index + dir + buffer.Count) % buffer.Count;
            es.SetSelectedGameObject(buffer[next].gameObject);
        }
    }
}
