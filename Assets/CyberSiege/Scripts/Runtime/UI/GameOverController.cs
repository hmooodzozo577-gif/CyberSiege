using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Failure screen: reason, secured targets, raw points (no bonuses), retry / mission select / main menu.</summary>
    public class GameOverController : MonoBehaviour
    {
        public LocalizedLabel levelLabel;
        public LocalizedLabel reasonLabel;
        public LocalizedLabel securedLabel;
        public LocalizedLabel rawLabel;
        public Button retryButton;
        public Button levelsButton;
        public Button menuButton;

        RoundResult result;

        void Awake()
        {
            retryButton.onClick.AddListener(Retry);
            levelsButton.onClick.AddListener(() => SceneRouter.Load(SceneNames.LevelSelect));
            menuButton.onClick.AddListener(() => SceneRouter.Load(SceneNames.MainMenu));
        }

        void Start()
        {
            result = GameSession.LastResult;
            if (result == null || result.victory)
            {
                SceneRouter.Load(SceneNames.MainMenu);
                return;
            }

            UIKeyboardRouter.SceneCancel = () => SceneRouter.Load(SceneNames.LevelSelect);
            var level = GameCatalog.Instance.GetLevel(result.levelNumber);
            levelLabel.SetKey("briefing.mission", result.levelNumber, new LocKey(level.titleKey));
            reasonLabel.SetKey(result.outcome == RoundOutcome.DefeatHealth ? "gameover.reason_health" : "gameover.reason_time");
            securedLabel.SetKey("gameover.secured", result.secured, result.total);
            rawLabel.SetKey("gameover.raw", result.rawScore);

            var clips = AudioManager.Clips;
            if (clips != null)
            {
                AudioManager.StopMusic();
                AudioManager.PlaySfx(clips.defeat);
                AudioManager.PlayMusicAfter(clips.musicMenu, 3f);
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(retryButton.gameObject);
        }

        void Retry()
        {
            GameSession.SelectedLevel = result.levelNumber;
            SceneRouter.Load(SceneNames.Gameplay);
        }
    }
}
