using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Main menu: start, continue, how to play, settings, credits and quit (with confirmation).</summary>
    public class MainMenuController : MonoBehaviour
    {
        public Button startButton;
        public Button continueButton;
        public Button howToButton;
        public Button settingsButton;
        public Button creditsButton;
        public Button quitButton;
        public LocalizedLabel continueLabel;
        public LocalizedLabel campaignLabel;
        public GameObject howToRoot;
        public Button howToClose;
        public GameObject creditsRoot;
        public Button creditsClose;
        public ConfirmDialog confirm;

        void Awake()
        {
            startButton.onClick.AddListener(() => SceneRouter.Load(SceneNames.LevelSelect));
            continueButton.onClick.AddListener(Continue);
            howToButton.onClick.AddListener(() => howToRoot.SetActive(true));
            howToClose.onClick.AddListener(() => howToRoot.SetActive(false));
            creditsButton.onClick.AddListener(() => creditsRoot.SetActive(true));
            creditsClose.onClick.AddListener(() => creditsRoot.SetActive(false));
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(AskQuit);
            howToRoot.SetActive(false);
            creditsRoot.SetActive(false);
        }

        void Start()
        {
            UIKeyboardRouter.SceneCancel = AskQuit;
            int level = GameSession.ContinueLevel;
            continueLabel.SetKey("menu.continue", level);
            campaignLabel.SetKey("menu.campaign_total", ProgressRules.CampaignTotal(GameSession.Progress));
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }

        void Continue()
        {
            GameSession.SelectedLevel = GameSession.ContinueLevel;
            SceneRouter.Load(SceneNames.Gameplay);
        }

        void OpenSettings()
        {
            GameSession.SettingsReturnScene = SceneNames.MainMenu;
            SceneRouter.Load(SceneNames.Settings);
        }

        void AskQuit()
        {
            if (confirm.IsOpen) return;
            confirm.Show("confirm.quit_title", "confirm.quit_body", QuitGame);
        }

        static void QuitGame()
        {
            Debug.Log("[CyberSiege] Quit confirmed from the main menu");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
