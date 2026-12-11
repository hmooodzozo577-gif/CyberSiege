using System;
using UnityEngine;

namespace CyberSiege
{
    /// <summary>
    /// Cross-scene state: selected level, last round result, saved progress and preferences.
    /// Round state itself lives in the Gameplay scene and is never saved (spec section 7).
    /// </summary>
    public static class GameSession
    {
        static ProgressData progress;
        static SettingsData settings;

        public static int SelectedLevel { get; set; } = 1;
        public static RoundResult LastResult { get; set; }
        public static string SettingsReturnScene { get; set; } = SceneNames.MainMenu;

        /// <summary>Raised when a preference changes (volume, flashing, display). Language uses Loc.LanguageChanged.</summary>
        public static event Action SettingsChanged;

        public static int LevelCount
        {
            get
            {
                var c = GameCatalog.Instance;
                return c != null && c.levels != null && c.levels.Length > 0 ? c.levels.Length : 3;
            }
        }

        public static ProgressData Progress
        {
            get
            {
                if (progress == null) progress = SaveSystem.LoadProgress(LevelCount);
                return progress;
            }
        }

        public static SettingsData Settings
        {
            get
            {
                if (settings != null) return settings;
                settings = SaveSystem.LoadSettings();
                if (string.IsNullOrEmpty(settings.language))
                {
                    settings.language = DetectSystemLanguage();
                    SaveSystem.SaveSettings(settings);
                }
                return settings;
            }
        }

        /// <summary>First launch: Arabic when the OS language is Arabic, otherwise English.</summary>
        public static string DetectSystemLanguage() =>
            Application.systemLanguage == SystemLanguage.Arabic ? Loc.Arabic : Loc.English;

        /// <summary>Highest valid unlocked level, used by the main menu's Continue button.</summary>
        public static int ContinueLevel => Mathf.Clamp(Progress.highestUnlocked, 1, LevelCount);

        public static void SaveProgress() => SaveSystem.SaveProgress(Progress);

        public static void SaveSettings()
        {
            SaveSystem.SaveSettings(Settings);
            NotifySettingsChanged();
        }

        public static void NotifySettingsChanged() => SettingsChanged?.Invoke();

        /// <summary>Clears unlocks, best scores and stars; preferences are stored separately and kept.</summary>
        public static void ResetProgress()
        {
            progress = new ProgressData();
            progress.Normalize(LevelCount);
            SaveProgress();
        }

        public static void SetLanguage(string lang)
        {
            Settings.language = lang == Loc.Arabic ? Loc.Arabic : Loc.English;
            SaveSystem.SaveSettings(Settings);
            Loc.SetLanguage(Settings.language);
        }

        /// <summary>Drops cached data so the next access re-reads disk (tests and the screenshot tour use this).</summary>
        public static void Reload()
        {
            progress = null;
            settings = null;
        }

        public static void ApplyDisplay()
        {
#if !UNITY_EDITOR
            if (Settings.fullscreen)
            {
                var r = Screen.currentResolution;
                Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            progress = null;
            settings = null;
            SelectedLevel = 1;
            LastResult = null;
            SettingsReturnScene = SceneNames.MainMenu;
            SettingsChanged = null;
        }
    }

    /// <summary>Runs before the first scene loads, whichever scene that is (editor guard for direct scene opens).</summary>
    static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            ScreenshotTour.ConfigureFromCommandLine();
            DemoRecorder.ConfigureFromCommandLine();
            var s = GameSession.Settings;
            Loc.SetLanguage(s.language, true);
            if (!Application.isEditor && Screen.fullScreen != s.fullscreen) GameSession.ApplyDisplay();
            AudioManager.EnsureExists();
            ScreenshotTour.StartIfConfigured();
            DemoRecorder.StartIfConfigured();
            Application.quitting -= OnQuitting;
            Application.quitting += OnQuitting;
            Application.wantsToQuit -= OnWantsToQuit;
            Application.wantsToQuit += OnWantsToQuit;
            Debug.Log($"[CyberSiege] Bootstrap: language={s.language}, fullscreen={s.fullscreen}, data={SaveSystem.Folder}, tour={ScreenshotTour.IsConfigured}");
        }

        // Diagnostics: records every quit request (menu, window close, Alt+F4) in Player.log.
        static bool OnWantsToQuit()
        {
            Debug.Log($"[CyberSiege] Quit requested (frame {Time.frameCount}, focused={Application.isFocused})");
            return true;
        }

        static void OnQuitting()
        {
            Debug.Log($"[CyberSiege] Application quitting (frame {Time.frameCount}, scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name})");
        }
    }
}
