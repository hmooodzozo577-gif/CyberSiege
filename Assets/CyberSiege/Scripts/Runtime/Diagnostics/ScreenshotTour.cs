using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberSiege
{
    /// <summary>
    /// Automated screenshot tour. Only active when the game is launched with
    /// <c>-cs-tour &lt;folder&gt;</c>: it plays a scripted route through all six scenes in Arabic and English,
    /// saves real screenshots from the running build, writes PASS/FAIL checks to tour_log.txt and quits.
    /// It uses its own save folder, so the player's real progress and settings are never touched.
    /// </summary>
    public class ScreenshotTour : MonoBehaviour
    {
        const float WatchdogSeconds = 240f;

        static string outputDir;

        readonly StringBuilder log = new StringBuilder();
        int checks;
        int failures;
        float startTime;
        bool finished;

        public static bool IsConfigured => !string.IsNullOrEmpty(outputDir);

        public static void ConfigureFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "-cs-tour") continue;
                outputDir = Path.GetFullPath(args[i + 1]);
                Directory.CreateDirectory(outputDir);
                string profile = Path.Combine(outputDir, "profile");
                if (Directory.Exists(profile)) Directory.Delete(profile, true);
                Directory.CreateDirectory(profile);
                SaveSystem.DirectoryOverride = profile;
                GameSession.Reload();
                return;
            }
        }

        public static void StartIfConfigured()
        {
            if (!IsConfigured) return;
            var go = new GameObject("[ScreenshotTour]");
            DontDestroyOnLoad(go);
            go.AddComponent<ScreenshotTour>();
        }

        void OnEnable() => Application.logMessageReceived += OnLog;

        void OnDisable() => Application.logMessageReceived -= OnLog;

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error)
            {
                failures++;
                Log("ERROR " + type + ": " + message);
            }
        }

        void Update()
        {
            if (!finished && Time.realtimeSinceStartup - startTime > WatchdogSeconds)
            {
                Log("FAIL watchdog: tour did not finish in time");
                failures++;
                Finish();
            }
        }

        IEnumerator Start()
        {
            startTime = Time.realtimeSinceStartup;
            Log("Cyber Siege screenshot tour " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Log($"Screen {Screen.width}x{Screen.height} fullscreen={Screen.fullScreen} | Unity {Application.unityVersion} | {Application.platform} | {SystemInfo.operatingSystem}");
            Log($"GPU {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}) | CPU {SystemInfo.processorType} | RAM {SystemInfo.systemMemorySize} MB");

            GameSession.ResetProgress();
            GameSession.Settings.fullscreen = false;
            GameSession.Settings.reduceFlashing = false;
            GameSession.SetLanguage(Loc.Arabic);
            yield return WaitScene(SceneNames.MainMenu, 5f);
            yield return Wait(1.5f);

            // ---------------- Arabic: menus ----------------
            yield return Shot("01_main_menu_ar");
            var menu = FindFirstObjectByType<MainMenuController>();
            if (menu != null)
            {
                menu.howToRoot.SetActive(true);
                yield return Wait(0.4f);
                yield return Shot("02_how_to_play_ar");
                menu.howToRoot.SetActive(false);
                menu.creditsRoot.SetActive(true);
                yield return Wait(0.4f);
                yield return Shot("02b_credits_ar");
                menu.creditsRoot.SetActive(false);
            }
            yield return Go(SceneNames.LevelSelect);
            yield return Shot("03_level_select_ar");
            GameSession.SettingsReturnScene = SceneNames.MainMenu;
            yield return Go(SceneNames.Settings);
            yield return Shot("04_settings_ar");

            // ---------------- Arabic: level 1 ----------------
            GameSession.SelectedLevel = 1;
            yield return Go(SceneNames.Gameplay);
            var game = FindFirstObjectByType<GameplayController>();
            Check(game != null && game.CurrentPhase == GameplayController.Phase.Briefing && Mathf.Approximately(game.Round.TimeRemaining, 100f),
                "L1 briefing shown and timer waits for Start Mission (100 s)");
            yield return Shot("05_briefing_ar");
            game.StartMission();
            yield return Wait(0.4f);
            game.TeleportPlayerNextTo("SRV-01");
            yield return Wait(0.5f);
            Check(game.FocusedStation != null && game.FocusedStation.serverId == "SRV-01", "E prompt focuses SRV-01 within 1.25 units");
            yield return Shot("06_hud_prompt_ar");
            Check(game.DebugOpenInspection("SRV-01"), "inspection panel opens on the active server");
            yield return Wait(0.4f);
            Check(!game.inspection.IsActionInteractable(ActionIds.ActivateFirewall), "Activate Firewall (cost 2) disabled with energy 1");
            yield return Shot("07_inspection_ar");
            var wrong = game.inspection.ChooseAction(ActionIds.BlockAccess);
            Check(wrong.Type == ActionResultType.Wrong && game.Round.Energy == 1 && game.Round.Mistakes == 1 && game.Round.RawScore == 0,
                "wrong response: -15 points (floored at 0), -8 health, energy kept, panel stays open");
            Check(game.inspection.IsOpen, "panel still open after a wrong response");
            yield return Wait(0.3f);
            yield return Shot("08_wrong_feedback_ar");
            var right = game.inspection.ChooseAction(ActionIds.IsolateServer);
            Check(right.Type == ActionResultType.Correct && game.Round.Energy == 0 && game.Round.RawScore == 100, "correct response: +100 and energy cost 1 deducted once");
            yield return Wait(0.35f);
            yield return Shot("09_secured_ar");
            yield return WaitScene(SceneNames.Victory, 8f);
            yield return Wait(1.2f);
            var r = GameSession.LastResult;
            Check(r != null && r.victory && r.finalScore == r.rawScore + r.timeBonus + r.healthBonus,
                r == null ? "victory result" : $"victory breakdown raw {r.rawScore} + time {r.timeBonus} + health {r.healthBonus} = {r.finalScore}, stars {r.stars}");
            yield return Shot("10_victory_ar");
            Check(GameSession.Progress.highestUnlocked == 2, "winning level 1 unlocks level 2");

            // ---------------- English: level 2 ----------------
            GameSession.SetLanguage(Loc.English);
            GameSession.SelectedLevel = 2;
            yield return Go(SceneNames.Gameplay);
            game = FindFirstObjectByType<GameplayController>();
            game.StartMission();
            yield return Wait(1.2f);
            Check(game.Round.ActiveCount == 2, "level 2 starts with two active alerts");
            yield return Shot("11_hud_en");
            game.TeleportPlayerNextTo("SRV-03");
            yield return Wait(0.4f);
            game.DebugOpenInspection("SRV-03");
            yield return Wait(0.3f);
            Check(game.inspection.IsActionInteractable(ActionIds.ActivateFirewall), "Activate Firewall affordable with energy 2");
            yield return Shot("12_inspection_en");
            game.inspection.Close();
            yield return Wait(0.2f);
            game.OpenPause();
            yield return Wait(0.3f);
            float t0 = game.Round.TimeRemaining;
            float h0 = game.Round.Health;
            yield return Shot("13_pause_en");
            yield return Wait(1.0f);
            Check(Mathf.Approximately(t0, game.Round.TimeRemaining) && Mathf.Approximately(h0, game.Round.Health) && Time.timeScale == 0f,
                "pause freezes timer and health drain");
            game.pause.OpenSettings();
            yield return Wait(0.3f);
            Check(!game.pause.settings.resetRow.activeSelf, "reset progress hidden in the pause copy of settings");
            yield return Shot("14_pause_settings_en");
            game.pause.settings.ChangeLanguage(Loc.Arabic);
            yield return Wait(0.4f);
            Check(Loc.IsRtl && Mathf.Approximately(t0, game.Round.TimeRemaining) && game.Round.ActiveCount == 2,
                "switching language while paused keeps the round state");
            yield return Shot("15_pause_settings_switched_ar");
            game.pause.settings.ChangeLanguage(Loc.English);
            game.pause.settings.Close();
            game.ResumeFromPause();
            yield return Wait(0.3f);
            game.DebugAdvanceTime(500f);
            Check(game.Round.Outcome == RoundOutcome.DefeatTime, "time running out ends the round as a failure");
            yield return WaitScene(SceneNames.GameOver, 8f);
            yield return Wait(1.2f);
            Check(GameSession.LastResult != null && !GameSession.LastResult.victory, "Game Over scene receives the failed result");
            yield return Shot("16_game_over_en");

            // ---------------- English: level 3 (late alert) ----------------
            GameSession.Progress.highestUnlocked = 3;
            GameSession.SelectedLevel = 3;
            yield return Go(SceneNames.Gameplay);
            game = FindFirstObjectByType<GameplayController>();
            game.StartMission();
            yield return Wait(0.3f);
            game.TeleportPlayerNextTo("SRV-01");
            yield return Wait(0.2f);
            game.DebugOpenInspection("SRV-01");
            game.inspection.ChooseAction(ActionIds.IsolateServer);
            game.inspection.Close();
            game.TeleportPlayerNextTo("SRV-03");
            yield return Wait(0.2f);
            game.DebugOpenInspection("SRV-03");
            game.inspection.ChooseAction(ActionIds.ActivateFirewall);
            game.inspection.Close();
            yield return Wait(0.6f);
            Check(game.Round.IsAwaitingAlerts && game.Round.Elapsed < 12f && game.Round.Outcome == RoundOutcome.None,
                "awaiting new alerts while SRV-02 is still scheduled (round not finished)");
            yield return Shot("17_awaiting_alerts_en");
            game.DebugAdvanceTime(12.2f - game.Round.Elapsed);
            yield return Wait(0.6f);
            var late = game.Round.FindTarget("SRV-02");
            Check(late != null && late.State == TargetState.Active && Mathf.Abs(late.ActivatedAt - 12f) < 0.05f, "SRV-02 alert fires at 12 s");
            yield return Shot("18_late_alert_en");
            game.TeleportPlayerNextTo("SRV-02");
            yield return Wait(0.3f);
            game.DebugOpenInspection("SRV-02");
            Check(game.Round.Energy == 0 && game.inspection.IsActionInteractable(ActionIds.BlockAccess), "Block Access (cost 0) usable at zero energy");
            yield return Wait(0.3f);
            yield return Shot("19_inspection_zero_energy_en");
            game.inspection.ChooseAction(ActionIds.BlockAccess);
            yield return WaitScene(SceneNames.Victory, 8f);
            yield return Wait(1.2f);
            yield return Shot("20_victory_level3_en");

            yield return Go(SceneNames.MainMenu);
            yield return Shot("21_main_menu_en");
            var menuEn = FindFirstObjectByType<MainMenuController>();
            if (menuEn != null)
            {
                menuEn.creditsRoot.SetActive(true);
                yield return Wait(0.4f);
                yield return Shot("21b_credits_en");
                menuEn.creditsRoot.SetActive(false);
            }
            yield return Go(SceneNames.LevelSelect);
            yield return Shot("22_level_select_en");

            // ---------------- Arabic HUD for side-by-side comparison ----------------
            GameSession.SetLanguage(Loc.Arabic);
            GameSession.SelectedLevel = 2;
            yield return Go(SceneNames.Gameplay);
            game = FindFirstObjectByType<GameplayController>();
            game.StartMission();
            yield return Wait(1.2f);
            yield return Shot("23_hud_ar");
            game.TeleportPlayerNextTo("SRV-02");
            yield return Wait(0.3f);
            game.DebugOpenInspection("SRV-02");
            yield return Wait(0.3f);
            yield return Shot("24_inspection_ar");

            Finish();
        }

        IEnumerator Go(string scene)
        {
            SceneRouter.Load(scene);
            yield return WaitScene(scene, 8f);
            yield return Wait(0.8f);
        }

        IEnumerator WaitScene(string scene, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < end) yield return null;
            Check(SceneManager.GetActiveScene().name == scene, "scene " + scene + " loaded");
        }

        static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            string path = Path.Combine(outputDir, name + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Log($"shot {name}.png ({tex.width}x{tex.height})");
            Destroy(tex);
        }

        void Check(bool ok, string what)
        {
            checks++;
            if (!ok) failures++;
            Log((ok ? "PASS " : "FAIL ") + what);
        }

        void Log(string line)
        {
            log.AppendLine(line);
            Debug.Log("[Tour] " + line);
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            Log($"SUMMARY checks={checks} failures={failures}");
            File.WriteAllText(Path.Combine(outputDir, "tour_log.txt"), log.ToString());
            Application.Quit(failures == 0 ? 0 : 1);
        }
    }
}
