using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>
    /// HUD: level, MM:SS timer (amber when critical), numeric + bar health, score, protection energy,
    /// secured count, objectives list, "awaiting new alerts" banner and short toasts.
    /// Discrete changes arrive through RoundState events; time/health are polled and only redrawn on change.
    /// </summary>
    public class HudView : MonoBehaviour
    {
        public LocalizedLabel levelLabel;
        public LocalizedLabel levelTitleLabel;
        public LocalizedLabel timeValue;
        public Image timeIcon;
        public LocalizedLabel healthValue;
        public Image healthFill;
        public LocalizedLabel scoreValue;
        public LocalizedLabel energyValue;
        public LocalizedLabel securedValue;
        public Button pauseButton;
        public RectTransform objectivesList;
        public GameObject awaitingBanner;
        public LocalizedLabel toastLabel;
        public CanvasGroup toastGroup;
        public MinimapView minimap;

        sealed class Row
        {
            public RoundTarget Target;
            public Image Icon;
            public LocalizedLabel State;
            public TargetState Shown = (TargetState)(-1);
        }

        readonly List<Row> rows = new List<Row>();
        GameplayController game;
        int shownSeconds = -1;
        int shownHealth = -1;
        bool shownCritical;
        float toastUntil;

        public void Bind(GameplayController controller)
        {
            game = controller;
            var round = game.Round;
            round.TargetActivated += OnTargetChanged;
            round.TargetSecured += OnTargetChanged;
            round.ActionResolved += OnActionResolved;
            Loc.LanguageChanged += OnLanguageChanged;
            pauseButton.onClick.AddListener(game.OpenPause);
            var nav = pauseButton.navigation;
            nav.mode = Navigation.Mode.None;
            pauseButton.navigation = nav;
            levelLabel.SetKey("hud.level", round.LevelNumber, GameSession.LevelCount);
            levelTitleLabel.SetKey(game.Level.titleKey);
            BuildObjectives();
            toastGroup.alpha = 0f;
            RefreshAll();
        }

        void OnDestroy()
        {
            Loc.LanguageChanged -= OnLanguageChanged;
            if (game == null || game.Round == null) return;
            game.Round.TargetActivated -= OnTargetChanged;
            game.Round.TargetSecured -= OnTargetChanged;
            game.Round.ActionResolved -= OnActionResolved;
        }

        void BuildObjectives()
        {
            UIFactory.EnsureSkin();
            var skin = UIFactory.Skin;
            var targets = new List<RoundTarget>(game.Round.Targets);
            targets.Sort((a, b) => string.CompareOrdinal(a.ServerId, b.ServerId));
            foreach (var t in targets)
            {
                var rowRt = UIFactory.Rect("Objective_" + t.ServerId, objectivesList);
                UIFactory.HLayout(rowRt.gameObject, 6, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
                UIFactory.LE(rowRt, -1, 34);
                var icon = UIFactory.Image(rowRt, "Icon", skin.statusStable, Color.white);
                UIFactory.LE(icon, 32, 32);
                var col = UIFactory.Rect("Text", rowRt);
                UIFactory.VLayout(col.gameObject, 0, new RectOffset(), TextAnchor.MiddleLeft);
                UIFactory.LE(col, -1, 34, 1);
                var id = UIFactory.Label(col, "Id", null, 14, UIFactory.TextColor, FontKind.Bold);
                id.SetRaw(t.ServerId);
                UIFactory.LE(id, -1, 17);
                var state = UIFactory.Label(col, "State", null, 13, UIFactory.TextDim);
                UIFactory.LE(state, -1, 16);
                rows.Add(new Row { Target = t, Icon = icon, State = state });
            }
        }

        public void RefreshAll()
        {
            if (game == null) return;
            var r = game.Round;
            scoreValue.SetRaw(r.RawScore.ToString());
            energyValue.SetRaw(r.Energy + "/" + r.StartEnergy);
            securedValue.SetRaw(r.SecuredCount + "/" + r.TotalTargets);
            foreach (var row in rows) row.Shown = (TargetState)(-1);
            RefreshRows();
            shownSeconds = -1;
            shownHealth = -1;
            ApplyFillOrigin();
        }

        void RefreshRows()
        {
            var skin = UIFactory.Skin;
            foreach (var row in rows)
            {
                var s = row.Target.State;
                if (s == row.Shown) continue;
                row.Shown = s;
                switch (s)
                {
                    case TargetState.Active:
                        row.Icon.sprite = skin.statusAlert;
                        row.State.SetKey("hud.state_alert");
                        row.State.SetColor(UIFactory.Coral);
                        break;
                    case TargetState.Secured:
                        row.Icon.sprite = skin.statusSecured;
                        row.State.SetKey("hud.state_secured");
                        row.State.SetColor(UIFactory.Green);
                        break;
                    default:
                        row.Icon.sprite = skin.statusStable;
                        row.State.SetKey("hud.state_standby");
                        row.State.SetColor(UIFactory.TextDim);
                        break;
                }
            }
        }

        void OnTargetChanged(RoundTarget t)
        {
            RefreshRows();
            securedValue.SetRaw(game.Round.SecuredCount + "/" + game.Round.TotalTargets);
        }

        void OnActionResolved(ActionResult r)
        {
            scoreValue.SetRaw(game.Round.RawScore.ToString());
            energyValue.SetRaw(game.Round.Energy + "/" + game.Round.StartEnergy);
        }

        void OnLanguageChanged()
        {
            ApplyFillOrigin();
        }

        void ApplyFillOrigin()
        {
            healthFill.fillOrigin = Loc.IsRtl ? (int)Image.OriginHorizontal.Right : (int)Image.OriginHorizontal.Left;
        }

        public void ShowToast(string key, params object[] args)
        {
            toastLabel.SetKey(key, args);
            toastUntil = Time.unscaledTime + 2.6f;
            toastGroup.alpha = 1f;
        }

        void Update()
        {
            if (game == null) return;
            var r = game.Round;

            int seconds = Mathf.CeilToInt(Mathf.Max(0f, r.TimeRemaining) - 1e-4f);
            bool critical = r.Started && r.TimeRemaining <= RoundRules.CriticalTimeSeconds;
            if (seconds != shownSeconds || critical != shownCritical)
            {
                shownSeconds = seconds;
                shownCritical = critical;
                timeValue.SetRaw(ScoreRules.FormatTime(r.TimeRemaining));
                var c = critical ? UIFactory.Amber : UIFactory.TextColor;
                timeValue.SetColor(c);
                timeIcon.color = critical ? UIFactory.Amber : UIFactory.Cyan;
            }
            if (critical && !GameSession.Settings.reduceFlashing && !game.IsPaused)
            {
                float a = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.time * 4f));
                var tc = timeValue.Text.color;
                tc.a = a;
                timeValue.Text.color = tc;
            }

            int health = ScoreRules.DisplayHealth(r.Health);
            if (health != shownHealth)
            {
                shownHealth = health;
                healthValue.SetRaw(health + "%");
                healthFill.fillAmount = Mathf.Clamp01(r.Health / RoundRules.StartHealth);
                healthFill.color = r.Health > 50f ? UIFactory.Green : (r.Health > 25f ? UIFactory.Amber : UIFactory.Coral);
            }

            bool waiting = r.IsAwaitingAlerts;
            if (awaitingBanner.activeSelf != waiting) awaitingBanner.SetActive(waiting);

            if (toastGroup.alpha > 0f && Time.unscaledTime > toastUntil)
                toastGroup.alpha = Mathf.Max(0f, toastGroup.alpha - Time.unscaledDeltaTime * 2f);
        }
    }
}
