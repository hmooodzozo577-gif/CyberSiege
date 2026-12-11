using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace CyberSiege.Tests
{
    public class ProgressTests
    {
        string dir;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "CyberSiegeTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            SaveSystem.DirectoryOverride = dir;
        }

        [TearDown]
        public void TearDown()
        {
            SaveSystem.DirectoryOverride = null;
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        static RoundResult Win(int level, int score, int stars) => new RoundResult { levelNumber = level, victory = true, outcome = RoundOutcome.Victory, finalScore = score, stars = stars };

        [Test]
        public void FirstRun_OnlyLevelOneUnlocked()
        {
            var p = SaveSystem.LoadProgress(3);
            Assert.IsTrue(ProgressRules.IsUnlocked(p, 1));
            Assert.IsFalse(ProgressRules.IsUnlocked(p, 2));
            Assert.IsFalse(ProgressRules.IsUnlocked(p, 3));
        }

        [Test]
        public void Win_UnlocksNextOnce_DefeatUnlocksNothing()
        {
            var p = SaveSystem.LoadProgress(3);
            var lose = new RoundResult { levelNumber = 1, victory = false, outcome = RoundOutcome.DefeatTime, finalScore = 100 };
            Assert.IsFalse(ProgressRules.Record(p, lose, 3).UnlockedNext);
            Assert.AreEqual(1, p.highestUnlocked);
            Assert.AreEqual(0, p.levels[0].bestScore, "a defeat never sets a best score");

            Assert.IsTrue(ProgressRules.Record(p, Win(1, 300, 2), 3).UnlockedNext);
            Assert.AreEqual(2, p.highestUnlocked);
            Assert.IsFalse(ProgressRules.Record(p, Win(1, 320, 3), 3).UnlockedNext, "replaying a won level does not unlock again");
            Assert.AreEqual(2, p.highestUnlocked);
        }

        [Test]
        public void BestScore_AndBestStars_AreTrackedIndependently()
        {
            var p = SaveSystem.LoadProgress(3);
            ProgressRules.Record(p, Win(1, 380, 1), 3);
            ProgressRules.Record(p, Win(1, 300, 3), 3);
            Assert.AreEqual(380, p.levels[0].bestScore);
            Assert.AreEqual(3, p.levels[0].bestStars);
        }

        [Test]
        public void CampaignTotal_SumsBestWinningScores()
        {
            var p = SaveSystem.LoadProgress(3);
            ProgressRules.Record(p, Win(1, 380, 3), 3);
            ProgressRules.Record(p, Win(2, 450, 2), 3);
            ProgressRules.Record(p, Win(2, 400, 3), 3);
            Assert.AreEqual(380 + 450, ProgressRules.CampaignTotal(p));
            Assert.IsFalse(ProgressRules.CampaignComplete(p));
            ProgressRules.Record(p, Win(3, 500, 1), 3);
            Assert.IsTrue(ProgressRules.CampaignComplete(p));
        }

        [Test]
        public void Progress_SurvivesSaveAndLoad()
        {
            var p = SaveSystem.LoadProgress(3);
            ProgressRules.Record(p, Win(1, 380, 3), 3);
            Assert.IsTrue(SaveSystem.SaveProgress(p));
            var loaded = SaveSystem.LoadProgress(3);
            Assert.AreEqual(2, loaded.highestUnlocked);
            Assert.AreEqual(380, loaded.levels[0].bestScore);
            Assert.AreEqual(3, loaded.levels[0].bestStars);
        }

        [Test]
        public void CorruptOrPartialFiles_FallBackToSafeDefaults()
        {
            File.WriteAllText(SaveSystem.ProgressPath, "{ this is not json");
            var p = SaveSystem.LoadProgress(3);
            Assert.AreEqual(1, p.highestUnlocked);
            Assert.AreEqual(3, p.levels.Count);

            File.WriteAllText(SaveSystem.ProgressPath, "{\"highestUnlocked\": 99, \"levels\": [{\"bestStars\": 9, \"bestScore\": -5}]}");
            p = SaveSystem.LoadProgress(3);
            Assert.AreEqual(3, p.highestUnlocked, "values are clamped");
            Assert.AreEqual(3, p.levels[0].bestStars);
            Assert.AreEqual(0, p.levels[0].bestScore);
            Assert.AreEqual(3, p.levels.Count, "missing levels are added");

            File.WriteAllText(SaveSystem.SettingsPath, "{\"musicVolume\": 4.0, \"language\": \"fr\"}");
            var s = SaveSystem.LoadSettings();
            Assert.AreEqual(1f, s.musicVolume);
            Assert.AreEqual(SettingsData.DefaultSfx, s.sfxVolume, "missing value uses the default");
            Assert.AreEqual(string.Empty, s.language, "unknown language falls back to system detection");
        }

        [Test]
        public void Settings_RoundTrip_AndResetProgressKeepsThem()
        {
            var s = new SettingsData { language = Loc.Arabic, musicVolume = 0.25f, sfxVolume = 0.5f, fullscreen = true, reduceFlashing = true };
            SaveSystem.SaveSettings(s);
            var p = SaveSystem.LoadProgress(3);
            ProgressRules.Record(p, Win(1, 300, 3), 3);
            SaveSystem.SaveProgress(p);

            GameSession.Reload();
            GameSession.ResetProgress();
            GameSession.Reload();
            Assert.AreEqual(1, GameSession.Progress.highestUnlocked);
            var loaded = GameSession.Settings;
            Assert.AreEqual(Loc.Arabic, loaded.language);
            Assert.AreEqual(0.25f, loaded.musicVolume, 1e-4f);
            Assert.AreEqual(0.5f, loaded.sfxVolume, 1e-4f);
            Assert.IsTrue(loaded.fullscreen);
            Assert.IsTrue(loaded.reduceFlashing);
            GameSession.Reload();
        }
    }

    public class LocalizationTests
    {
        [OneTimeSetUp]
        public void Load() => Loc.Reload();

        [Test]
        public void ArabicAndEnglishTables_HaveTheSameKeys_AndNoEmptyValues()
        {
            var en = Loc.KeysFor(Loc.English).ToList();
            var ar = Loc.KeysFor(Loc.Arabic).ToList();
            Assert.Greater(en.Count, 100);
            CollectionAssert.AreEquivalent(en, ar);
            foreach (var k in en)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(Loc.Get(k, Loc.English)), "en " + k);
                Assert.IsFalse(string.IsNullOrWhiteSpace(Loc.Get(k, Loc.Arabic)), "ar " + k);
            }
        }

        [Test]
        public void ArabicTable_HasNoDiacritics_SoShapingStaysClean()
        {
            foreach (var k in Loc.KeysFor(Loc.Arabic))
            {
                string v = Loc.Get(k, Loc.Arabic);
                Assert.IsFalse(v.Any(ArabicShaper.IsTransparent), "diacritic in " + k);
            }
        }

        [Test]
        public void EveryKeyUsedByGameData_Exists()
        {
            var c = Resources.Load<GameCatalog>(GameCatalog.ResourcePath);
            foreach (var t in c.threats)
            {
                Assert.IsTrue(Loc.Has(Loc.Arabic, t.nameKey), t.nameKey);
                Assert.IsTrue(Loc.Has(Loc.Arabic, t.explanationKey), t.explanationKey);
                foreach (var k in t.clueKeys) Assert.IsTrue(Loc.Has(Loc.Arabic, k) && Loc.Has(Loc.English, k), k);
            }
            foreach (var a in c.actions) Assert.IsTrue(Loc.Has(Loc.Arabic, a.nameKey), a.nameKey);
            foreach (var l in c.levels)
            {
                foreach (var k in new[] { l.titleKey, l.objectiveKey, l.challengeKey, l.briefingKey })
                    Assert.IsTrue(Loc.Has(Loc.Arabic, k) && Loc.Has(Loc.English, k), k);
                foreach (var t in l.targets) Assert.IsTrue(Loc.Has(Loc.Arabic, t.deviceTypeKey), t.deviceTypeKey);
            }
        }

        [Test]
        public void Shaping_UsesPresentationForms_AndLamAlefLigature()
        {
            Assert.AreEqual("ﻻ", ArabicShaper.Shape("لا"));
            Assert.AreEqual("ﺗﻢ", ArabicShaper.Shape("تم"));
            string once = ArabicShaper.Shape("الوقت المتبقي");
            Assert.AreEqual(once, ArabicShaper.Shape(once), "shaping is idempotent");
        }

        [Test]
        public void Bidi_SecuredServerSentence_KeepsLatinIdInOrder()
        {
            string visual = RtlTextLayout.Process("تم تأمين SRV-01", true);
            Assert.AreEqual("SRV-01 ﻦﻴﻣﺄﺗ ﻢﺗ", visual);
        }

        [Test]
        public void Bidi_TimeLeftSentence_KeepsClockDigitsInOrder()
        {
            string visual = RtlTextLayout.Process("الوقت المتبقي 01:25", true);
            Assert.AreEqual("01:25 ﻲﻘﺒﺘﻤﻟﺍ ﺖﻗﻮﻟﺍ", visual);
        }

        [Test]
        public void Bidi_MirrorsParenthesesInsideRtlText()
        {
            string visual = BidiText.ToVisual(ArabicShaper.Shape("هجوم (DDoS)"), true);
            Assert.IsTrue(visual.StartsWith("(DDoS)"), visual);
        }

        [Test]
        public void EnglishText_IsUntouched_AndArabicNameInsideEnglishIsReordered()
        {
            Assert.AreEqual("Time Left 01:25", RtlTextLayout.Process("Time Left 01:25", false));
            string mixed = RtlTextLayout.Process("Cyber Siege | حصار", false);
            Assert.IsTrue(mixed.StartsWith("Cyber Siege | "));
            Assert.AreEqual(ArabicShaper.Shape("حصار").Reverse().ToArray(), mixed.Substring("Cyber Siege | ".Length).ToCharArray());
        }

        [Test]
        public void LogicalAlignment_MirrorsForRtl()
        {
            Assert.AreEqual(TextAnchor.MiddleRight, LocalizedLabel.ResolveAlignment(TextAlign.Start, TextVAlign.Middle, true));
            Assert.AreEqual(TextAnchor.MiddleLeft, LocalizedLabel.ResolveAlignment(TextAlign.Start, TextVAlign.Middle, false));
            Assert.AreEqual(TextAnchor.UpperLeft, LocalizedLabel.ResolveAlignment(TextAlign.End, TextVAlign.Top, true));
            Assert.AreEqual(TextAnchor.LowerCenter, LocalizedLabel.ResolveAlignment(TextAlign.Center, TextVAlign.Bottom, true));
        }
    }
}
