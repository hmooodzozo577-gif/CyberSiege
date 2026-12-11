using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>One mission card on the level select screen (locked / available / completed).</summary>
    public class LevelCardView : MonoBehaviour
    {
        public Button button;
        public Image thumbnail;
        public GameObject lockOverlay;
        public Image statusIcon;
        public LocalizedLabel levelLabel;
        public LocalizedLabel titleLabel;
        public LocalizedLabel challengeLabel;
        public LocalizedLabel statusLabel;
        public LocalizedLabel bestLabel;
        public StarRow stars;

        public int LevelNumber { get; private set; }

        public void Bind(LevelDefinition level, LevelProgress progress, bool unlocked)
        {
            var skin = GameCatalog.Instance.ui;
            LevelNumber = level.levelNumber;
            if (level.thumbnail != null) thumbnail.sprite = level.thumbnail;
            levelLabel.SetKey("levels.level_n", level.levelNumber);
            titleLabel.SetKey(level.titleKey);
            challengeLabel.SetKey(unlocked ? level.challengeKey : "levels.locked_hint");
            bool completed = progress != null && progress.completed;
            if (!unlocked)
            {
                statusLabel.SetKey("levels.locked");
                statusLabel.SetColor(UIFactory.TextDim);
                statusIcon.sprite = skin.iconLock;
                statusIcon.color = UIFactory.TextDim;
            }
            else if (completed)
            {
                statusLabel.SetKey("levels.completed");
                statusLabel.SetColor(UIFactory.Green);
                statusIcon.sprite = skin.iconCheck;
                statusIcon.color = UIFactory.Green;
            }
            else
            {
                statusLabel.SetKey("levels.available");
                statusLabel.SetColor(UIFactory.Cyan);
                statusIcon.sprite = skin.iconPlay;
                statusIcon.color = UIFactory.Cyan;
            }

            stars.SetStars(progress != null ? progress.bestStars : 0);
            if (completed) bestLabel.SetKey("levels.best", progress.bestScore);
            else bestLabel.SetKey("levels.no_best");
            lockOverlay.SetActive(!unlocked);
            button.interactable = unlocked;
        }
    }
}
