using UnityEngine;

namespace CyberSiege
{
    /// <summary>Settings scene: shows the shared panel with "Reset progress" and returns to the scene that opened it.</summary>
    public class SettingsSceneController : MonoBehaviour
    {
        public SettingsPanel panel;

        void Start()
        {
            panel.onBack = Back;
            panel.Open(true);
            UIKeyboardRouter.SceneCancel = Back;
        }

        void Back()
        {
            GameSession.SaveSettings();
            string target = GameSession.SettingsReturnScene;
            if (string.IsNullOrEmpty(target) || target == SceneNames.Settings || target == SceneNames.Gameplay)
                target = SceneNames.MainMenu;
            SceneRouter.Load(target);
        }
    }
}
