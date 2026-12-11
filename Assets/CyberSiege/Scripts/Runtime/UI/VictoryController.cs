using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Victory screen: stars, score breakdown, next mission / replay / mission select.</summary>
    public class VictoryController : MonoBehaviour
    {
        public LocalizedLabel levelLabel;
        public StarRow stars;
        public LocalizedLabel rawValue;
        public LocalizedLabel timeBonusLabel;
        public LocalizedLabel timeBonusValue;
        public LocalizedLabel healthBonusValue;
        public LocalizedLabel totalValue;
        public LocalizedLabel statsLabel;
        public LocalizedLabel bestLabel;
        public LocalizedLabel campaignLabel;
        public Button nextButton;
        public LocalizedLabel nextLabel;
        public Button retryButton;
        public Button levelsButton;

        RoundResult result;
        bool lastLevel;

        void Awake()
        {
            nextButton.onClick.AddListener(Next);
            retryButton.onClick.AddListener(Retry);
            levelsButton.onClick.AddListener(() => SceneRouter.Load(SceneNames.LevelSelect));
        }

        void Start()
        {
            result = GameSession.LastResult;
            if (result == null || !result.victory)
            {
                // Scene opened directly (editor) without a finished round.
                SceneRouter.Load(SceneNames.MainMenu);
                return;
            }

            UIKeyboardRouter.SceneCancel = () => SceneRouter.Load(SceneNames.LevelSelect);
            var level = GameCatalog.Instance.GetLevel(result.levelNumber);
            lastLevel = result.levelNumber >= GameSession.LevelCount;
            levelLabel.SetKey("briefing.mission", result.levelNumber, new LocKey(level.titleKey));
            stars.SetStars(result.stars);
            rawValue.SetRaw(result.rawScore.ToString());
            timeBonusLabel.SetKey("victory.time_bonus", Mathf.FloorToInt(result.secondsRemaining + 1e-4f));
            timeBonusValue.SetRaw(result.timeBonus.ToString());
            healthBonusValue.SetRaw(result.healthBonus.ToString());
            totalValue.SetRaw(result.finalScore.ToString());
            statsLabel.SetKey("victory.stats", ScoreRules.FormatTime(result.secondsRemaining), ScoreRules.DisplayHealth(result.health), result.mistakes);
            bestLabel.gameObject.SetActive(result.newBestScore);
            if (lastLevel && result.campaignComplete)
                campaignLabel.SetKey("victory.campaign_done", result.campaignTotal);
            else if (result.unlockedNext)
                campaignLabel.SetKey("victory.unlocked", result.levelNumber + 1);
            else
                campaignLabel.SetRaw(string.Empty);
            nextLabel.SetKey(lastLevel ? "victory.back_levels" : "victory.next");

            var clips = AudioManager.Clips;
            if (clips != null)
            {
                AudioManager.StopMusic();
                AudioManager.PlaySfx(clips.victory);
                AudioManager.PlayMusicAfter(clips.musicMenu, 3f);
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(nextButton.gameObject);
        }

        void Next()
        {
            if (lastLevel)
            {
                SceneRouter.Load(SceneNames.LevelSelect);
                return;
            }
            GameSession.SelectedLevel = result.levelNumber + 1;
            SceneRouter.Load(SceneNames.Gameplay);
        }

        void Retry()
        {
            GameSession.SelectedLevel = result.levelNumber;
            SceneRouter.Load(SceneNames.Gameplay);
        }
    }
}
