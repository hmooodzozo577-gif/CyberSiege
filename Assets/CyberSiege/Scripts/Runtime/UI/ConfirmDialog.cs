using System;
using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Reusable confirmation dialog. The safe choice (Cancel) has the initial focus.</summary>
    public class ConfirmDialog : MonoBehaviour
    {
        public GameObject root;
        public ModalScope scope;
        public LocalizedLabel titleLabel;
        public LocalizedLabel bodyLabel;
        public Button confirmButton;
        public Button cancelButton;

        Action onConfirm;
        Action onCancel;
        bool wired;

        public bool IsOpen => root != null && root.activeSelf;

        void Awake() => Wire();

        void Wire()
        {
            if (wired) return;
            wired = true;
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(Cancel);
            scope.onCancel = Cancel;
            scope.defaultSelection = cancelButton;
        }

        public void Show(string titleKey, string bodyKey, Action confirm, Action cancel = null)
        {
            Wire();
            titleLabel.SetKey(titleKey);
            bodyLabel.SetKey(bodyKey);
            onConfirm = confirm;
            onCancel = cancel;
            root.SetActive(true);
        }

        public void Hide()
        {
            onConfirm = null;
            onCancel = null;
            if (root != null) root.SetActive(false);
        }

        void Confirm()
        {
            var a = onConfirm;
            Hide();
            a?.Invoke();
        }

        void Cancel()
        {
            var a = onCancel;
            Hide();
            a?.Invoke();
        }
    }
}
