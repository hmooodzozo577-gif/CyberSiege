using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CyberSiege.Tests
{
    /// <summary>Scene-level checks in Play Mode: flow between the six scenes, briefing, pause, restart and language switching.</summary>
    public class GameFlowTests
    {
        string dir;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "CyberSiegePlayTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            SaveSystem.DirectoryOverride = dir;
            GameSession.Reload();
            GameSession.ResetProgress();
            GameSession.LastResult = null;
            Loc.SetLanguage(Loc.English, true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            SaveSystem.DirectoryOverride = null;
            GameSession.Reload();
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            yield return null;
        }

        static IEnumerator LoadScene(string name)
        {
            SceneManager.LoadScene(name);
            yield return null;
            yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
        }

        static IEnumerator WaitForScene(string name, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
            yield return null;
        }

        static IEnumerator StartLevel(int level)
        {
            GameSession.SelectedLevel = level;
            yield return LoadScene(SceneNames.Gameplay);
        }

        [UnityTest]
        public IEnumerator AllSixScenes_LoadWithTheirController()
        {
            yield return LoadScene(SceneNames.MainMenu);
            Assert.IsNotNull(Object.FindFirstObjectByType<MainMenuController>());
            yield return LoadScene(SceneNames.LevelSelect);
            Assert.IsNotNull(Object.FindFirstObjectByType<LevelSelectController>());
            yield return LoadScene(SceneNames.Settings);
            Assert.IsNotNull(Object.FindFirstObjectByType<SettingsSceneController>());
            yield return StartLevel(1);
            Assert.IsNotNull(Object.FindFirstObjectByType<GameplayController>());
            // Results scenes opened without a finished round fall back to the main menu (direct-open guard).
            SceneManager.LoadScene(SceneNames.Victory);
            yield return WaitForScene(SceneNames.MainMenu, 3f);
            SceneManager.LoadScene(SceneNames.GameOver);
            yield return WaitForScene(SceneNames.MainMenu, 3f);
        }

        [UnityTest]
        public IEnumerator Level1_BriefingHoldsTimer_ThenCorrectResponseWins_AndUnlocksLevel2()
        {
            yield return StartLevel(1);
            var game = Object.FindFirstObjectByType<GameplayController>();
            Assert.AreEqual(GameplayController.Phase.Briefing, game.CurrentPhase);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(100f, game.Round.TimeRemaining, "the timer starts only with Start Mission");

            game.StartMission();
            yield return new WaitForSeconds(0.3f);
            Assert.Less(game.Round.TimeRemaining, 100f);

            game.TeleportPlayerNextTo("SRV-01");
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
            Assert.IsNotNull(game.FocusedStation);
            Assert.AreEqual("SRV-01", game.FocusedStation.serverId);

            Assert.IsTrue(game.DebugOpenInspection("SRV-01"));
            Assert.IsFalse(game.inspection.IsActionInteractable(ActionIds.ActivateFirewall), "cost 2 is disabled with energy 1");
            Assert.IsTrue(game.inspection.IsActionInteractable(ActionIds.IsolateServer));
            var r = game.inspection.ChooseAction(ActionIds.IsolateServer);
            Assert.AreEqual(ActionResultType.Correct, r.Type);
            Assert.AreEqual(RoundOutcome.Victory, game.Round.Outcome);

            yield return WaitForScene(SceneNames.Victory, 5f);
            Assert.IsTrue(GameSession.LastResult.victory);
            Assert.AreEqual(2, GameSession.Progress.highestUnlocked);
            var saved = SaveSystem.LoadProgress(3);
            Assert.AreEqual(2, saved.highestUnlocked, "progress is written to disk");
        }

        [UnityTest]
        public IEnumerator Pause_FreezesTimerDrainAndSchedule_ThenResumes()
        {
            GameSession.Progress.highestUnlocked = 3;
            yield return StartLevel(3);
            var game = Object.FindFirstObjectByType<GameplayController>();
            game.StartMission();
            yield return new WaitForSeconds(0.2f);
            game.OpenPause();
            Assert.IsTrue(game.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
            float t = game.Round.TimeRemaining;
            float h = game.Round.Health;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(t, game.Round.TimeRemaining);
            Assert.AreEqual(h, game.Round.Health);
            Assert.AreEqual(TargetState.Stable, game.Round.FindTarget("SRV-02").State);
            game.DebugAdvanceTime(30f);
            Assert.AreEqual(t, game.Round.TimeRemaining, "no simulation step is accepted while paused");
            game.ResumeFromPause();
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSeconds(0.2f);
            Assert.Less(game.Round.TimeRemaining, t);
        }

        [UnityTest]
        public IEnumerator LanguageSwitchWhilePaused_KeepsRoundState_AndFlipsLayout()
        {
            yield return StartLevel(1);
            var game = Object.FindFirstObjectByType<GameplayController>();
            game.StartMission();
            yield return new WaitForSeconds(0.3f);
            game.OpenPause();
            game.pause.OpenSettings();
            float t = game.Round.TimeRemaining;
            float h = game.Round.Health;
            game.pause.settings.ChangeLanguage(Loc.Arabic);
            yield return null;
            Assert.IsTrue(Loc.IsRtl);
            Assert.AreEqual(t, game.Round.TimeRemaining);
            Assert.AreEqual(h, game.Round.Health);
            Assert.AreEqual(TargetState.Active, game.Round.FindTarget("SRV-01").State);
            Assert.IsTrue(game.IsPaused);
            Assert.AreEqual(UnityEngine.UI.Image.OriginHorizontal.Right, (UnityEngine.UI.Image.OriginHorizontal)game.hud.healthFill.fillOrigin);
            game.pause.settings.ChangeLanguage(Loc.English);
            yield return null;
            Assert.IsFalse(Loc.IsRtl);
        }

        [UnityTest]
        public IEnumerator Restart_ResetsTimeEnergyHealthAndScore()
        {
            GameSession.Progress.highestUnlocked = 2;
            yield return StartLevel(2);
            var game = Object.FindFirstObjectByType<GameplayController>();
            game.StartMission();
            game.TeleportPlayerNextTo("SRV-03");
            yield return null;
            game.DebugOpenInspection("SRV-03");
            game.inspection.ChooseAction(ActionIds.ActivateFirewall);
            game.inspection.Close();
            game.DebugOpenInspection("SRV-02");
            game.inspection.ChooseAction(ActionIds.IsolateServer);
            Assert.AreEqual(0, game.Round.Energy);
            game.Restart();
            yield return null;
            yield return null;
            var fresh = Object.FindFirstObjectByType<GameplayController>();
            Assert.AreNotSame(game, fresh);
            Assert.AreEqual(GameplayController.Phase.Briefing, fresh.CurrentPhase);
            Assert.AreEqual(2, fresh.Round.Energy);
            Assert.AreEqual(100f, fresh.Round.Health);
            Assert.AreEqual(0, fresh.Round.RawScore);
            Assert.AreEqual(90f, fresh.Round.TimeRemaining);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Timeout_LoadsGameOver_WithoutChangingBestScores()
        {
            yield return StartLevel(1);
            var game = Object.FindFirstObjectByType<GameplayController>();
            game.StartMission();
            game.DebugAdvanceTime(150f);
            Assert.AreEqual(RoundOutcome.DefeatTime, game.Round.Outcome);
            yield return WaitForScene(SceneNames.GameOver, 5f);
            Assert.IsFalse(GameSession.LastResult.victory);
            Assert.AreEqual(0, GameSession.Progress.levels[0].bestScore);
            Assert.AreEqual(1, GameSession.Progress.highestUnlocked);
        }

        [UnityTest]
        public IEnumerator RoomColliders_BlockWallsAndRacks_NotAisles()
        {
            yield return StartLevel(1);
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            Physics2D.SyncTransforms();
            var tileCollider = Object.FindFirstObjectByType<UnityEngine.Tilemaps.TilemapCollider2D>();
            Assert.IsNotNull(tileCollider, "room tilemap collider");
            int solid = 0;
            var map = RoomMap.Parse(GameCatalog.Instance.roomMap.text);
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (map.IsSolid(x, y)) solid++;
            Assert.AreEqual(solid, tileCollider.shapeCount, "one collision shape per solid map cell");
            Assert.IsNotNull(Physics2D.OverlapPoint(new Vector2(0.5f, 5.5f)), "outer wall must collide");
            Assert.IsNotNull(Physics2D.OverlapPoint(new Vector2(29.5f, 12.5f)), "outer wall must collide");
            Assert.IsNotNull(Physics2D.OverlapPoint(new Vector2(9.5f, 6.5f)), "SRV-01 rack cell must collide");
            Assert.IsNotNull(Physics2D.OverlapPoint(new Vector2(22.5f, 7.5f)), "SRV-03 rack cell must collide");
            Assert.IsNotNull(Physics2D.OverlapPoint(new Vector2(3.5f, 13.5f)), "desk must collide");
            Assert.IsNotNull(Physics2D.OverlapPoint(new Vector2(4.5f, 12.5f)), "chair must collide");
            Assert.IsNotNull(Physics2D.OverlapPoint(new Vector2(3.5f, 6.5f)), "crates must collide");
            Assert.IsNull(Physics2D.OverlapPoint(new Vector2(14.5f, 8.5f)), "central aisle must be free");
            Assert.IsNull(Physics2D.OverlapPoint(new Vector2(1.5f, 15.5f)), "outer loop must be free");
        }

        [UnityTest]
        public IEnumerator Walking_IsStoppedByWallsAndRacks_AndDiagonalIsNotFaster()
        {
            yield return StartLevel(1);
            var game = Object.FindFirstObjectByType<GameplayController>();
            game.StartMission();
            var player = game.player;

            player.Teleport(new Vector2(2.5f, 5.5f));
            player.ScriptedInput = Vector2.left;
            yield return new WaitForSeconds(1.0f);
            Assert.GreaterOrEqual(player.transform.position.x, 1.2f, "the outer wall (x < 1) stops Noor");

            player.Teleport(new Vector2(9.5f, 4.2f));
            player.ScriptedInput = Vector2.up;
            yield return new WaitForSeconds(1.0f);
            Assert.LessOrEqual(player.transform.position.y, 6f - 0.45f, "SRV-01's rack cell (y = 6) stops Noor");
            Assert.AreEqual("SRV-01", game.FocusedStation != null ? game.FocusedStation.serverId : null, "walking up to the rack focuses it");

            player.Teleport(new Vector2(15f, 8.5f));
            player.ScriptedInput = new Vector2(1f, 1f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.LessOrEqual(player.Velocity.magnitude, player.moveSpeed + 0.01f, "diagonal movement is normalized");
            player.ScriptedInput = null;
        }

        [UnityTest]
        public IEnumerator Escape_ClosesInspectionFirst_ThenPauses_ThenResumes()
        {
            yield return StartLevel(1);
            var game = Object.FindFirstObjectByType<GameplayController>();
            game.StartMission();
            game.TeleportPlayerNextTo("SRV-01");
            yield return null;
            Assert.IsTrue(game.DebugOpenInspection("SRV-01"));
            UIKeyboardRouter.HandleCancel();
            Assert.IsFalse(game.inspection.IsOpen, "Esc closes the inspection panel");
            Assert.IsFalse(game.IsPaused, "the same Esc must not also pause");
            Assert.AreEqual(TargetState.Active, game.Round.FindTarget("SRV-01").State, "closing does not reset the server");
            UIKeyboardRouter.HandleCancel();
            Assert.IsTrue(game.IsPaused);
            UIKeyboardRouter.HandleCancel();
            Assert.IsFalse(game.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator DesignEffects_FollowFocusInspectionAndResponses()
        {
            yield return StartLevel(1);
            var game = Object.FindFirstObjectByType<GameplayController>();
            var art = GameCatalog.Instance.world;
            game.StartMission();
            var st = game.Stations["SRV-01"];
            yield return null;
            Assert.IsTrue(st.alertFx.Playing && st.alertFx.Current == art.alertGlow, "active rack shows the animated red rim");
            Assert.IsFalse(game.player.InReach, "no ring at the start position");

            game.TeleportPlayerNextTo("SRV-01");
            yield return null;
            yield return null;
            Assert.IsTrue(game.player.InReach, "proximity ring under Noor next to the active rack");

            Assert.IsTrue(game.DebugOpenInspection("SRV-01"));
            Assert.IsTrue(st.Scanning, "scan beam while the panel is open");
            game.SubmitAction("SRV-01", ActionIds.BlockAccess);
            Assert.IsTrue(st.errorFx.Playing, "wrong response flashes the X");
            game.SubmitAction("SRV-01", ActionIds.IsolateServer);
            Assert.AreEqual(TargetState.Secured, st.State);
            Assert.AreEqual(art.securedLockIn, st.alertFx.Current, "secured rack plays the lock-in once");
            Assert.IsFalse(st.Scanning, "scan stops once the rack is secured");
        }

        [UnityTest]
        public IEnumerator Ambience_PlaysOnlyInGameplay_WithTheDesignLoops()
        {
            var clips = AudioManager.Clips;
            Assert.IsNotNull(clips, "audio set");
            Assert.IsNotNull(clips.ambience, "ambience clip assigned");
            Assert.AreEqual(AudioClipLoadType.Streaming, clips.musicMenu.loadType, "menu loop streams");
            Assert.AreEqual(AudioClipLoadType.Streaming, clips.ambience.loadType, "ambience streams");

            yield return LoadScene(SceneNames.MainMenu);
            Assert.IsNull(AudioManager.CurrentAmbience, "no ambience on the main menu");
            Assert.AreEqual(clips.musicMenu, AudioManager.CurrentMusic);

            yield return StartLevel(1);
            Assert.AreEqual(clips.ambience, AudioManager.CurrentAmbience, "server-room ambience under the gameplay loop");
            Assert.AreEqual(clips.musicGameplay, AudioManager.CurrentMusic);

            yield return LoadScene(SceneNames.LevelSelect);
            Assert.IsNull(AudioManager.CurrentAmbience, "ambience stops when leaving Gameplay");
        }

        [UnityTest]
        public IEnumerator LockedLevel_CannotBeStartedDirectly()
        {
            yield return StartLevel(3);
            var game = Object.FindFirstObjectByType<GameplayController>();
            Assert.AreEqual(1, game.Level.levelNumber, "a locked level falls back to the highest unlocked one");
        }
    }
}
