using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>
    /// Gameplay video recorder. Only active when the build is launched with <c>-cs-record &lt;folder&gt;</c>.
    /// It plays the whole campaign the way a player would: menus, briefing, Noor walking along a BFS path to each
    /// alert, inspection, one wrong and then the right response, the pause menu and a language switch, and the
    /// three victories. Time runs at a fixed 30 fps (Time.captureFramerate), every frame is saved as a JPEG and
    /// every sound is logged with its frame, so Tools/make_video.py can rebuild an exactly synchronised video.
    /// It uses its own save folder; the player's progress and settings are never touched.
    /// </summary>
    public class DemoRecorder : MonoBehaviour
    {
        public const int Fps = 30;
        const int MaxFrames = Fps * 60 * 8;

        static string outputDir;

        StreamWriter log;
        string framesDir;
        int frame;
        bool finished;

        public static bool IsConfigured => !string.IsNullOrEmpty(outputDir);

        public static void ConfigureFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "-cs-record") continue;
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
            var go = new GameObject("[DemoRecorder]");
            DontDestroyOnLoad(go);
            go.AddComponent<DemoRecorder>();
        }

        void Awake()
        {
            Time.captureFramerate = Fps;
            framesDir = Path.Combine(outputDir, "frames");
            if (Directory.Exists(framesDir)) Directory.Delete(framesDir, true);
            Directory.CreateDirectory(framesDir);
            log = new StreamWriter(Path.Combine(outputDir, "log.txt"));
            log.WriteLine("# Cyber Siege gameplay recording " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + $" fps={Fps}");
            AudioManager.Tapped += OnTap;
            GameSession.ResetProgress();
            GameSession.Settings.fullscreen = false;
            GameSession.Settings.reduceFlashing = false;
            GameSession.SetLanguage(Loc.Arabic);
        }

        void OnDestroy()
        {
            AudioManager.Tapped -= OnTap;
            log?.Dispose();
        }

        void OnTap(string kind, string clip, float volume)
        {
            log?.WriteLine(string.Format(CultureInfo.InvariantCulture, "e {0} {1} {2} {3:F4}", frame, kind, clip, volume));
        }

        void Note(string text) => log?.WriteLine($"n {frame} {text}");

        // ------------------------------------------------------------------ capture loop
        IEnumerator Start()
        {
            StartCoroutine(Capture());
            yield return Script();
            Finish();
        }

        IEnumerator Capture()
        {
            var end = new WaitForEndOfFrame();
            while (!finished)
            {
                yield return end;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(framesDir, frame.ToString("000000") + ".jpg"), tex.EncodeToJPG(90));
                Destroy(tex);
                frame++;
                if (frame >= MaxFrames)
                {
                    Note("FAIL frame limit reached");
                    Finish();
                }
            }
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            log.WriteLine($"end {frame}");
            log.Flush();
            Application.Quit();
        }

        // ------------------------------------------------------------------ helpers (frame based: immune to pause)
        static IEnumerator W(float seconds)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Fps));
            for (int i = 0; i < n; i++) yield return null;
        }

        IEnumerator Scene(string name)
        {
            while (SceneManager.GetActiveScene().name != name || SceneRouter.IsLoading) yield return null;
            yield return null;
            Note("scene " + name);
        }

        static T Find<T>() where T : UnityEngine.Object => FindFirstObjectByType<T>();

        /// <summary>Moves keyboard focus to the control, holds it so it reads on screen, then submits it like Enter.</summary>
        static IEnumerator Press(Selectable s, float hold = 0.7f)
        {
            if (s == null) yield break;
            var es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(s.gameObject);
            yield return W(hold);
            ExecuteEvents.Execute(s.gameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return W(0.15f);
        }

        // ------------------------------------------------------------------ the playthrough
        IEnumerator Script()
        {
            yield return Scene(SceneNames.MainMenu);
            yield return W(3.5f);
            var menu = Find<MainMenuController>();
            yield return Press(menu.howToButton);
            yield return W(4f);
            yield return Press(menu.howToClose);
            yield return W(1f);
            yield return Press(menu.startButton);

            yield return Scene(SceneNames.LevelSelect);
            yield return W(2.5f);
            yield return Press(Find<LevelSelectController>().cards[0].button);

            // Level 1 (Arabic): a wrong guess first, then the right response.
            yield return PlayLevel(1, new[] { ("SRV-01", ActionIds.BlockAccess, ActionIds.IsolateServer) }, false);
            yield return Victory();

            // Level 2: language switch to English from the pause menu mid-round.
            yield return PlayLevel(2, new[]
            {
                ("SRV-02", (string)null, ActionIds.BlockAccess),
                ("SRV-03", (string)null, ActionIds.ActivateFirewall)
            }, true);
            yield return Victory();

            // Level 3 (English): three alerts, one arriving at 12 s.
            yield return PlayLevel(3, new[]
            {
                ("SRV-01", (string)null, ActionIds.IsolateServer),
                ("SRV-03", (string)null, ActionIds.ActivateFirewall),
                ("SRV-02", (string)null, ActionIds.BlockAccess)
            }, false);
            yield return Victory();

            yield return Scene(SceneNames.LevelSelect);
            yield return W(3.5f);
            yield return Press(Find<LevelSelectController>().backButton);
            yield return Scene(SceneNames.MainMenu);
            yield return W(3.5f);
        }

        IEnumerator PlayLevel(int level, (string server, string wrong, string right)[] steps, bool switchLanguage)
        {
            yield return Scene(SceneNames.Gameplay);
            var game = Find<GameplayController>();
            Note("level " + level);
            yield return W(level == 1 ? 6f : 4f); // read the briefing
            yield return Press(game.briefing.startButton);
            yield return W(1.2f);

            for (int i = 0; i < steps.Length; i++)
            {
                var (server, wrong, right) = steps[i];
                if (switchLanguage && i == 1) yield return SwitchLanguageInPause(game);
                yield return WalkTo(game, server);
                yield return Inspect(game, server, wrong, right);
            }
        }

        IEnumerator SwitchLanguageInPause(GameplayController game)
        {
            game.OpenPause();
            yield return W(1.5f);
            yield return Press(game.pause.settingsButton);
            yield return W(1.5f);
            yield return Press(game.pause.settings.englishButton);
            yield return W(2f);
            yield return Press(game.pause.settings.backButton);
            yield return W(0.8f);
            yield return Press(game.pause.resumeButton);
            yield return W(0.8f);
        }

        IEnumerator WalkTo(GameplayController game, string serverId)
        {
            var station = game.Stations[serverId];
            // Wait for a late alert (Level 3 SRV-02 at 12 s) with Noor standing still.
            while (station.State == TargetState.Stable) yield return null;

            var map = game.Map;
            var goal = map.IsWalkable(station.cell + Vector2Int.down) ? station.cell + Vector2Int.down : station.cell + Vector2Int.up;
            var player = game.player;
            var startCell = new Vector2Int(Mathf.FloorToInt(player.transform.position.x), Mathf.FloorToInt(player.transform.position.y));
            var path = FindPath(map, startCell, goal);
            Note($"walk {serverId} {path.Count} cells");
            foreach (var cell in path)
            {
                var target = new Vector2(cell.x + 0.5f, cell.y + 0.35f);
                int guard = Fps * 4;
                while (guard-- > 0)
                {
                    var d = target - (Vector2)player.transform.position;
                    if (d.magnitude < 0.12f) break;
                    player.ScriptedInput = d.normalized;
                    yield return null;
                }
            }
            player.ScriptedInput = Vector2.zero;
            player.FaceTowards(station.Center);
            yield return W(0.6f); // the E prompt and proximity ring are visible
            player.ScriptedInput = null;
        }

        IEnumerator Inspect(GameplayController game, string serverId, string wrong, string right)
        {
            var station = game.Stations[serverId];
            if (!game.OpenInspection(station))
            {
                Note("FAIL could not open " + serverId);
                yield break;
            }
            yield return W(3f); // read the evidence
            if (wrong != null)
            {
                yield return Press(ActionButton(game, wrong), 0.9f);
                yield return W(2.5f);
            }
            yield return Press(ActionButton(game, right), 0.9f);
            Note($"secured {serverId}");
            while (game.inspection.IsOpen) yield return null; // panel closes itself after the explanation
            yield return W(0.6f);
        }

        static Selectable ActionButton(GameplayController game, string actionId)
        {
            foreach (var v in game.inspection.actionButtons)
                if (v.actionId == actionId) return v.button;
            return null;
        }

        /// <summary>Shows the score breakdown, then "Next mission" (after Level 3: "Back to mission select").</summary>
        IEnumerator Victory()
        {
            yield return Scene(SceneNames.Victory);
            yield return W(5.5f);
            yield return Press(Find<VictoryController>().nextButton);
        }

        static List<Vector2Int> FindPath(RoomMap map, Vector2Int from, Vector2Int to)
        {
            var prev = new Dictionary<Vector2Int, Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            prev[from] = from;
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (c == to) break;
                foreach (var d in RoomMap.Neighbors4)
                {
                    var n = c + d;
                    if (prev.ContainsKey(n) || !map.IsWalkable(n)) continue;
                    prev[n] = c;
                    queue.Enqueue(n);
                }
            }
            var path = new List<Vector2Int>();
            if (!prev.ContainsKey(to)) return path;
            for (var c = to; c != from; c = prev[c]) path.Add(c);
            path.Reverse();
            return path;
        }
    }
}
