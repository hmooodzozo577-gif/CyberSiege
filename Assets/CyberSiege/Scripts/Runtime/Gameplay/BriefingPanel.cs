using System;
using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Pre-round briefing by the operations assistant. The timer starts only on "Start Mission".</summary>
    public class BriefingPanel : MonoBehaviour
    {
        public GameObject root;
        public ModalScope scope;
        public LocalizedLabel missionLabel;
        public LocalizedLabel factsLabel;
        public LocalizedLabel objectiveLabel;
        public LocalizedLabel assistantLabel;
        public LocalizedLabel rulesLabel;
        public LocalizedLabel tutorialLabel;
        public LocalizedLabel controlsLabel;
        public Button startButton;
        public Button backButton;

        Action onStart;
        Action onBack;
        bool wired;

        public bool IsOpen => root != null && root.activeSelf;

        void Wire()
        {
            if (wired) return;
            wired = true;
            startButton.onClick.AddListener(() => onStart?.Invoke());
            backButton.onClick.AddListener(() => onBack?.Invoke());
            scope.onCancel = () => onBack?.Invoke();
            scope.defaultSelection = startButton;
        }

        public void Show(LevelDefinition level, Action start, Action back)
        {
            Wire();
            onStart = start;
            onBack = back;
            missionLabel.SetKey("briefing.mission", level.levelNumber, new LocKey(level.titleKey));
            factsLabel.SetKey("briefing.facts", Mathf.RoundToInt(level.timeLimit), level.startEnergy, level.targets.Count);
            objectiveLabel.SetKey(level.objectiveKey);
            assistantLabel.SetKey(level.briefingKey);
            rulesLabel.SetKey("briefing.rules");
            controlsLabel.SetKey("briefing.controls");
            tutorialLabel.gameObject.SetActive(level.levelNumber == 1);
            if (level.levelNumber == 1) tutorialLabel.SetKey("briefing.tutorial");
            root.SetActive(true);
            scope.FocusDefault();
        }

        public void Hide()
        {
            root.SetActive(false);
        }
    }
}
