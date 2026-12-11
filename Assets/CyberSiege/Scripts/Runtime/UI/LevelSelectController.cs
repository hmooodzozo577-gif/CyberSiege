using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Three mission cards; locked cards cannot be chosen.</summary>
    public class LevelSelectController : MonoBehaviour
    {
        public LevelCardView[] cards;
        public Button backButton;
        public LocalizedLabel campaignLabel;

        void Awake()
        {
            backButton.onClick.AddListener(Back);
            foreach (var card in cards)
            {
                var c = card;
                c.button.onClick.AddListener(() => Select(c.LevelNumber));
            }
        }

        void Start()
        {
            UIKeyboardRouter.SceneCancel = Back;
            Refresh();
        }

        public void Refresh()
        {
            var catalog = GameCatalog.Instance;
            var p = GameSession.Progress;
            Selectable focus = null;
            for (int i = 0; i < cards.Length; i++)
            {
                bool unlocked = ProgressRules.IsUnlocked(p, i + 1);
                cards[i].Bind(catalog.GetLevel(i + 1), p.levels[i], unlocked);
                if (unlocked) focus = cards[i].button;
            }
            // Prefer the first unlocked mission that is not completed yet; otherwise the last unlocked one.
            for (int i = 0; i < cards.Length; i++)
            {
                if (!ProgressRules.IsUnlocked(p, i + 1) || p.levels[i].completed) continue;
                focus = cards[i].button;
                break;
            }
            campaignLabel.SetKey("menu.campaign_total", ProgressRules.CampaignTotal(p));
            if (EventSystem.current != null && focus != null) EventSystem.current.SetSelectedGameObject(focus.gameObject);
        }

        void Select(int level)
        {
            if (!ProgressRules.IsUnlocked(GameSession.Progress, level)) return;
            GameSession.SelectedLevel = level;
            SceneRouter.Load(SceneNames.Gameplay);
        }

        void Back() => SceneRouter.Load(SceneNames.MainMenu);
    }
}
