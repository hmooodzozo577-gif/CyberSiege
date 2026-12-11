using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CyberSiege
{
    [Serializable]
    public class LevelProgress
    {
        public int bestScore;
        public int bestStars;
        public bool completed;
    }

    /// <summary>Saved campaign progress (schema-versioned JSON in persistentDataPath/progress.json).</summary>
    [Serializable]
    public class ProgressData
    {
        public const int CurrentSchema = 1;

        public int schemaVersion = CurrentSchema;
        public int highestUnlocked = 1;
        public int lastPlayed = 1;
        public List<LevelProgress> levels = new List<LevelProgress>();

        public void Normalize(int levelCount)
        {
            levelCount = Mathf.Max(1, levelCount);
            if (levels == null) levels = new List<LevelProgress>();
            while (levels.Count < levelCount) levels.Add(new LevelProgress());
            if (levels.Count > levelCount) levels.RemoveRange(levelCount, levels.Count - levelCount);
            for (int i = 0; i < levels.Count; i++)
            {
                if (levels[i] == null) levels[i] = new LevelProgress();
                levels[i].bestScore = Mathf.Max(0, levels[i].bestScore);
                levels[i].bestStars = Mathf.Clamp(levels[i].bestStars, 0, 3);
            }
            highestUnlocked = Mathf.Clamp(highestUnlocked, 1, levelCount);
            lastPlayed = Mathf.Clamp(lastPlayed, 1, highestUnlocked);
            schemaVersion = CurrentSchema;
        }
    }

    /// <summary>Saved preferences (persistentDataPath/settings.json). Kept separate so resetting progress keeps them.</summary>
    [Serializable]
    public class SettingsData
    {
        public const int CurrentSchema = 1;
        public const float DefaultMusic = 0.7f;
        public const float DefaultSfx = 0.8f;

        public int schemaVersion = CurrentSchema;
        public string language = string.Empty;
        public float musicVolume = DefaultMusic;
        public float sfxVolume = DefaultSfx;
        public bool fullscreen;
        public bool reduceFlashing;

        public void Normalize()
        {
            if (language != Loc.Arabic && language != Loc.English) language = string.Empty;
            musicVolume = float.IsNaN(musicVolume) ? DefaultMusic : Mathf.Clamp01(musicVolume);
            sfxVolume = float.IsNaN(sfxVolume) ? DefaultSfx : Mathf.Clamp01(sfxVolume);
            schemaVersion = CurrentSchema;
        }
    }

    public struct RecordOutcome
    {
        public bool NewBestScore;
        public bool NewBestStars;
        public bool UnlockedNext;
    }

    /// <summary>Unlocking and best-result rules (spec section 4).</summary>
    public static class ProgressRules
    {
        public static bool IsUnlocked(ProgressData p, int level) => level >= 1 && level <= p.highestUnlocked && level <= p.levels.Count;

        public static bool IsCompleted(ProgressData p, int level) => level >= 1 && level <= p.levels.Count && p.levels[level - 1].completed;

        public static RecordOutcome Record(ProgressData p, RoundResult r, int levelCount)
        {
            p.Normalize(levelCount);
            var outcome = new RecordOutcome();
            if (r == null || r.levelNumber < 1 || r.levelNumber > p.levels.Count) return outcome;
            p.lastPlayed = Mathf.Clamp(r.levelNumber, 1, p.highestUnlocked);
            if (!r.victory) return outcome;

            var lp = p.levels[r.levelNumber - 1];
            if (r.finalScore > lp.bestScore)
            {
                lp.bestScore = r.finalScore;
                outcome.NewBestScore = true;
            }
            if (r.stars > lp.bestStars)
            {
                lp.bestStars = r.stars;
                outcome.NewBestStars = true;
            }
            lp.completed = true;
            if (r.levelNumber == p.highestUnlocked && r.levelNumber < levelCount)
            {
                p.highestUnlocked = r.levelNumber + 1;
                outcome.UnlockedNext = true;
            }
            return outcome;
        }

        /// <summary>Campaign score = sum of the best winning score of every level.</summary>
        public static int CampaignTotal(ProgressData p)
        {
            int total = 0;
            foreach (var l in p.levels)
                if (l != null && l.completed) total += l.bestScore;
            return total;
        }

        public static bool CampaignComplete(ProgressData p)
        {
            if (p.levels.Count == 0) return false;
            foreach (var l in p.levels)
                if (l == null || !l.completed) return false;
            return true;
        }
    }

    /// <summary>JSON persistence with safe fallbacks: a missing, empty or corrupt file never blocks start-up.</summary>
    public static class SaveSystem
    {
        public const string ProgressFile = "progress.json";
        public const string SettingsFile = "settings.json";

        /// <summary>Tests and the screenshot tour point this at a scratch folder so player data is untouched.</summary>
        public static string DirectoryOverride;

        public static string Folder => string.IsNullOrEmpty(DirectoryOverride) ? Application.persistentDataPath : DirectoryOverride;
        public static string ProgressPath => Path.Combine(Folder, ProgressFile);
        public static string SettingsPath => Path.Combine(Folder, SettingsFile);

        public static ProgressData LoadProgress(int levelCount)
        {
            var data = Read(ProgressPath, () => new ProgressData());
            data.Normalize(levelCount);
            return data;
        }

        public static SettingsData LoadSettings()
        {
            var data = Read(SettingsPath, () => new SettingsData());
            data.Normalize();
            return data;
        }

        public static bool SaveProgress(ProgressData data) => Write(ProgressPath, data);

        public static bool SaveSettings(SettingsData data) => Write(SettingsPath, data);

        static T Read<T>(string path, Func<T> factory)
        {
            try
            {
                if (!File.Exists(path)) return factory();
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return factory();
                var target = factory();
                JsonUtility.FromJsonOverwrite(json, target);
                return target;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Could not read {Path.GetFileName(path)} ({e.GetType().Name}); using defaults.");
                TryBackupCorrupt(path);
                return factory();
            }
        }

        static bool Write(string path, object data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path) ?? Folder);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Could not write {Path.GetFileName(path)}: {e.Message}");
                return false;
            }
        }

        static void TryBackupCorrupt(string path)
        {
            try
            {
                if (File.Exists(path)) File.Copy(path, path + ".corrupt", true);
            }
            catch (Exception)
            {
                // Backup is best effort only.
            }
        }
    }
}
