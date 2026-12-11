using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Pause overlay: resume, restart (confirm), shared settings (no progress reset), leave (confirm).</summary>
    public class PauseMenu : MonoBehaviour
    {
        public GameObject root;
        public ModalScope scope;
        public Button resumeButton;
        public Button restartButton;
        public Button settingsButton;
        public Button quitButton;
        public SettingsPanel settings;
        public ConfirmDialog confirm;

        GameplayController game;

        public bool IsOpen => root != null && root.activeSelf;

        public void Init(GameplayController owner)
        {
            game = owner;
            resumeButton.onClick.AddListener(game.ResumeFromPause);
            restartButton.onClick.AddListener(() => confirm.Show("confirm.restart_title", "confirm.restart_body", game.Restart));
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(() => confirm.Show("confirm.leave_title", "confirm.leave_body", game.QuitToLevels));
            scope.onCancel = game.ResumeFromPause;
            scope.defaultSelection = resumeButton;
            settings.onBack = settings.Close;
            root.SetActive(false);
        }

        public void OpenSettings()
        {
            settings.Open(false);
        }

        public void Show()
        {
            root.SetActive(true);
            scope.FocusDefault();
        }

        public void Hide()
        {
            if (settings.IsOpen) settings.Close();
            if (confirm.IsOpen) confirm.Hide();
            root.SetActive(false);
        }
    }
}
