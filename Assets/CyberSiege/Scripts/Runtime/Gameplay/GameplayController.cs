using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberSiege
{
    /// <summary>
    /// Orchestrates one round in the shared server room: loads the selected LevelDefinition into a RoundState,
    /// drives the briefing -> play -> end flow, interaction focus (nearest active server within 1.25 units with
    /// line of sight), inspection, pause and the hand-off to the Victory / GameOver scenes.
    /// </summary>
    public class GameplayController : MonoBehaviour
    {
        public enum Phase
        {
            Briefing,
            Playing,
            Ending
        }

        [Header("World")]
        public PlayerController player;
        public Transform serversRoot;
        public Camera worldCamera;

        [Header("UI")]
        public HudView hud;
        public MinimapView minimap;
        public InspectionPanel inspection;
        public BriefingPanel briefing;
        public PauseMenu pause;
        public InteractionPrompt prompt;
        public EndBanner endBanner;

        [Header("Tuning")]
        public float resultsDelay = 1.8f;

        readonly Dictionary<string, ServerStation> stations = new Dictionary<string, ServerStation>();
        readonly List<InteractionCandidate> candidates = new List<InteractionCandidate>();
        readonly List<ServerStation> candidateStations = new List<ServerStation>();
        int lastCriticalSecond = -1;
        ServerStation inspectedStation;

        public Phase CurrentPhase { get; private set; } = Phase.Briefing;
        public RoundState Round { get; private set; }
        public LevelDefinition Level { get; private set; }
        public RoomMap Map { get; private set; }
        public bool IsPaused { get; private set; }
        public ServerStation FocusedStation { get; private set; }
        public RoundResult PendingResult { get; private set; }
        public IReadOnlyDictionary<string, ServerStation> Stations => stations;

        void Awake()
        {
            var catalog = GameCatalog.Instance;
            int n = Mathf.Clamp(GameSession.SelectedLevel, 1, GameSession.LevelCount);
            if (!ProgressRules.IsUnlocked(GameSession.Progress, n)) n = GameSession.ContinueLevel;
            GameSession.SelectedLevel = n;
            Level = catalog.GetLevel(n);
            Map = RoomMap.Parse(Level.roomMap.text);
            Round = new RoundState(LevelLoader.BuildConfig(Level, catalog));
            Round.TargetActivated += OnTargetActivated;
            Round.TargetSecured += OnTargetSecured;
            Round.Ended += OnRoundEnded;

            foreach (var s in serversRoot.GetComponentsInChildren<ServerStation>(true))
            {
                stations[s.serverId] = s;
                s.ConfigureDecor();
            }
            foreach (var t in Round.Targets)
            {
                if (stations.TryGetValue(t.ServerId, out var st)) st.ConfigureTarget(TargetState.Stable);
                else Debug.LogError($"[Gameplay] Level {n} references {t.ServerId}, which is not on the room map.");
            }
        }

        void Start()
        {
            UIKeyboardRouter.SceneCancel = HandleSceneCancel;
            var targetStations = new List<ServerStation>();
            foreach (var t in Round.Targets)
                if (stations.TryGetValue(t.ServerId, out var st)) targetStations.Add(st);
            hud.Bind(this);
            minimap.Build(Map, targetStations, player.transform);
            inspection.Init(this);
            pause.Init(this);
            player.Teleport(new Vector2(Map.Start.x + 0.5f, Map.Start.y + 0.3f));
            player.ControlEnabled = false;
            prompt.Hide();
            briefing.Show(Level, StartMission, QuitToLevels);
        }

        public void StartMission()
        {
            if (CurrentPhase != Phase.Briefing) return;
            briefing.Hide();
            CurrentPhase = Phase.Playing;
            Round.Begin();
            hud.RefreshAll();
        }

        void Update()
        {
            if (CurrentPhase == Phase.Playing && !IsPaused) Round.Tick(Time.deltaTime);

            bool canAct = CurrentPhase == Phase.Playing && !IsPaused && !Round.IsOver && !inspection.IsOpen;
            player.ControlEnabled = canAct;
            player.Inspecting = inspection.IsOpen;
            UpdateFocus(canAct);
            if (canAct && FocusedStation != null && GameInput.InteractPressed) OpenInspection(FocusedStation);
            UpdateCriticalTick();
        }

        void UpdateFocus(bool canAct)
        {
            ServerStation best = null;
            if (canAct)
            {
                candidates.Clear();
                candidateStations.Clear();
                foreach (var t in Round.Targets)
                {
                    if (t.State != TargetState.Active || !stations.TryGetValue(t.ServerId, out var st)) continue;
                    candidates.Add(new InteractionCandidate { Id = st.serverId, Center = st.Center, Cell = st.cell });
                    candidateStations.Add(st);
                }
                int i = InteractionRules.SelectNearest(player.InteractionPoint, candidates, RoundRules.InteractionRange, Map);
                if (i >= 0) best = candidateStations[i];
            }
            FocusedStation = best;
            if (best != null) prompt.Show(best);
            else prompt.Hide();
            player.SetInReach(best != null);
            UpdateScan();
        }

        /// <summary>The scan beam runs on the inspected rack only while its panel is open.</summary>
        void UpdateScan()
        {
            if (inspectedStation == null) return;
            if (inspection.IsOpen && inspectedStation.State == TargetState.Active) return;
            inspectedStation.ShowScan(false);
            inspectedStation = null;
        }

        public bool OpenInspection(ServerStation station)
        {
            if (station == null || CurrentPhase != Phase.Playing || IsPaused || Round.IsOver || inspection.IsOpen) return false;
            var target = Round.FindTarget(station.serverId);
            if (target == null || target.State != TargetState.Active) return false;
            player.Inspecting = true;
            player.FaceTowards(station.Center);
            prompt.Hide();
            inspection.Open(target, station.Center.x >= Map.Width / 2f);
            inspectedStation = station;
            station.ShowScan(true);
            var clips = AudioManager.Clips;
            if (clips != null) AudioManager.PlaySfx(clips.inspectOpen);
            return true;
        }

        public ActionResult SubmitAction(string serverId, string actionId)
        {
            if (IsPaused || CurrentPhase != Phase.Playing)
                return new ActionResult { Type = ActionResultType.RoundOver, TargetId = serverId, ActionId = actionId };
            var result = Round.TryApplyAction(serverId, actionId);
            if (result.Type == ActionResultType.Wrong && stations.TryGetValue(serverId, out var st)) st.FlashError();
            return result;
        }

        void OnTargetActivated(RoundTarget t)
        {
            if (stations.TryGetValue(t.ServerId, out var st)) st.SetState(TargetState.Active);
            var clips = AudioManager.Clips;
            if (clips != null) AudioManager.PlaySfx(clips.alert, 0.8f);
            if (t.SpawnTime > 0f) hud.ShowToast("hud.toast_alert", t.ServerId);
        }

        void OnTargetSecured(RoundTarget t)
        {
            if (stations.TryGetValue(t.ServerId, out var st)) st.SetState(TargetState.Secured);
            var clips = AudioManager.Clips;
            if (clips != null) AudioManager.PlaySfx(clips.securedPing, 0.7f);
            hud.ShowToast("hud.toast_secured", t.ServerId);
        }

        void OnRoundEnded(RoundOutcome outcome)
        {
            CurrentPhase = Phase.Ending;
            player.ControlEnabled = false;
            prompt.Hide();
            var result = RoundResult.FromRound(Round);
            var progress = GameSession.Progress;
            var rec = ProgressRules.Record(progress, result, GameSession.LevelCount);
            result.newBestScore = rec.NewBestScore;
            result.newBestStars = rec.NewBestStars;
            result.unlockedNext = rec.UnlockedNext;
            result.campaignTotal = ProgressRules.CampaignTotal(progress);
            result.campaignComplete = ProgressRules.CampaignComplete(progress);
            GameSession.SaveProgress();
            GameSession.LastResult = result;
            PendingResult = result;
            endBanner.Show(result.victory);
            StartCoroutine(GoToResults(result.victory));
        }

        IEnumerator GoToResults(bool victory)
        {
            yield return new WaitForSecondsRealtime(resultsDelay);
            SceneRouter.Load(victory ? SceneNames.Victory : SceneNames.GameOver);
        }

        void HandleSceneCancel()
        {
            if (CurrentPhase == Phase.Playing && !Round.IsOver) OpenPause();
        }

        public void OpenPause()
        {
            if (CurrentPhase != Phase.Playing || IsPaused || Round.IsOver) return;
            SetPaused(true);
            pause.Show();
        }

        public void ResumeFromPause()
        {
            if (!IsPaused) return;
            pause.Hide();
            SetPaused(false);
        }

        void SetPaused(bool paused)
        {
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }

        public void Restart() => SceneRouter.Load(SceneNames.Gameplay);

        public void QuitToLevels() => SceneRouter.Load(SceneNames.LevelSelect);

        void UpdateCriticalTick()
        {
            if (CurrentPhase != Phase.Playing || IsPaused || Round.IsOver) return;
            float remaining = Round.TimeRemaining;
            if (remaining > RoundRules.CriticalTimeSeconds) return;
            int s = Mathf.CeilToInt(remaining);
            if (s == lastCriticalSecond) return;
            lastCriticalSecond = s;
            if (s == (int)RoundRules.CriticalTimeSeconds || s <= 5)
            {
                var clips = AudioManager.Clips;
                if (clips != null) AudioManager.PlaySfx(clips.criticalTick);
            }
        }

        void OnDestroy()
        {
            if (Round != null)
            {
                Round.TargetActivated -= OnTargetActivated;
                Round.TargetSecured -= OnTargetSecured;
                Round.Ended -= OnRoundEnded;
            }
            Time.timeScale = 1f;
        }

        // ---- hooks for automated tests and the screenshot tour ------------------------------------

        /// <summary>Places Noor on the walkable cell next to a server, facing it.</summary>
        public void TeleportPlayerNextTo(string serverId)
        {
            if (!stations.TryGetValue(serverId, out var st)) return;
            var c = st.cell;
            var below = c + Vector2Int.down;
            var above = c + Vector2Int.up;
            Vector2 pos;
            if (Map.IsWalkable(below)) pos = new Vector2(c.x + 0.5f, c.y - 0.5f);
            else if (Map.IsWalkable(above)) pos = new Vector2(c.x + 0.5f, c.y + 1.05f);
            else pos = new Vector2(c.x - 0.5f, c.y + 0.2f);
            player.Teleport(pos);
            player.FaceTowards(st.Center);
        }

        public bool DebugOpenInspection(string serverId) =>
            stations.TryGetValue(serverId, out var st) && OpenInspection(st);

        public void DebugAdvanceTime(float seconds)
        {
            if (CurrentPhase == Phase.Playing && !IsPaused) Round.Tick(seconds);
        }
    }
}
