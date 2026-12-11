using NUnit.Framework;

namespace CyberSiege.Tests
{
    /// <summary>Round rules from spec section 4: drain, energy, scoring, waiting, timeout and end conditions.</summary>
    public class RoundStateTests
    {
        static RoundState Level1()
        {
            var c = RoundConfig.WithStandardRules(1, 100f, 1).AddTarget("SRV-01", ThreatIds.Malware, 0f);
            var s = new RoundState(c);
            s.Begin();
            return s;
        }

        static RoundState Level2()
        {
            var c = RoundConfig.WithStandardRules(2, 90f, 2)
                .AddTarget("SRV-02", ThreatIds.UnauthorizedAccess, 0f)
                .AddTarget("SRV-03", ThreatIds.Ddos, 0f);
            var s = new RoundState(c);
            s.Begin();
            return s;
        }

        static RoundState Level3()
        {
            var c = RoundConfig.WithStandardRules(3, 85f, 3)
                .AddTarget("SRV-01", ThreatIds.Malware, 0f, 1)
                .AddTarget("SRV-03", ThreatIds.Ddos, 0f, 1)
                .AddTarget("SRV-02", ThreatIds.UnauthorizedAccess, 12f, 1);
            var s = new RoundState(c);
            s.Begin();
            return s;
        }

        [Test]
        public void Begin_ActivatesTargetsScheduledAtZero_AndTimerWaitsForBegin()
        {
            var c = RoundConfig.WithStandardRules(1, 100f, 1).AddTarget("SRV-01", ThreatIds.Malware, 0f);
            var s = new RoundState(c);
            s.Tick(5f);
            Assert.AreEqual(100f, s.TimeRemaining, "timer must not run before Start Mission");
            Assert.AreEqual(TargetState.Stable, s.Targets[0].State);
            s.Begin();
            Assert.AreEqual(TargetState.Active, s.Targets[0].State);
            Assert.AreEqual(100f, s.Health);
            Assert.AreEqual(0, s.RawScore);
            Assert.AreEqual(1, s.Energy);
        }

        [Test]
        public void Drain_Is035PerSecondPerActiveAlert()
        {
            var s = Level2();
            s.Tick(10f);
            Assert.AreEqual(100f - 0.35f * 2 * 10f, s.Health, 1e-3f);
            Assert.AreEqual(80f, s.TimeRemaining, 1e-3f);
        }

        [Test]
        public void Correct_AddsHundred_DeductsCostOnce_AndStopsThatDrain()
        {
            var s = Level2();
            var r = s.TryApplyAction("SRV-03", ActionIds.ActivateFirewall);
            Assert.AreEqual(ActionResultType.Correct, r.Type);
            Assert.AreEqual(100, s.RawScore);
            Assert.AreEqual(0, s.Energy);
            Assert.AreEqual(TargetState.Secured, s.FindTarget("SRV-03").State);

            var again = s.TryApplyAction("SRV-03", ActionIds.ActivateFirewall);
            Assert.AreEqual(ActionResultType.NotActive, again.Type, "a secured server accepts no further input");
            Assert.AreEqual(0, s.Energy, "energy is deducted only once");
            Assert.AreEqual(100, s.RawScore);

            float before = s.Health;
            s.Tick(10f);
            Assert.AreEqual(before - 3.5f, s.Health, 1e-3f, "only the remaining alert drains");
        }

        [Test]
        public void FreeAction_IsUsableAtZeroEnergy()
        {
            var s = Level2();
            s.TryApplyAction("SRV-03", ActionIds.ActivateFirewall);
            Assert.AreEqual(0, s.Energy);
            Assert.IsTrue(s.CanAfford(ActionIds.BlockAccess));
            var r = s.TryApplyAction("SRV-02", ActionIds.BlockAccess);
            Assert.AreEqual(ActionResultType.Correct, r.Type);
            Assert.AreEqual(RoundOutcome.Victory, s.Outcome);
        }

        [Test]
        public void UnaffordableAction_IsRejected_WithoutPenalty()
        {
            var s = Level1();
            Assert.IsFalse(s.CanAfford(ActionIds.ActivateFirewall));
            var r = s.TryApplyAction("SRV-01", ActionIds.ActivateFirewall);
            Assert.AreEqual(ActionResultType.InsufficientEnergy, r.Type);
            Assert.AreEqual(1, s.Energy);
            Assert.AreEqual(0, s.Mistakes);
            Assert.AreEqual(100f, s.Health);
            Assert.AreEqual(TargetState.Active, s.Targets[0].State);
        }

        [Test]
        public void Wrong_PenalizesScoreAndHealth_KeepsEnergy_AllowsRetry()
        {
            var s = Level2();
            s.TryApplyAction("SRV-03", ActionIds.ActivateFirewall);
            var r = s.TryApplyAction("SRV-02", ActionIds.IsolateServer);
            Assert.AreEqual(ActionResultType.InsufficientEnergy, r.Type, "isolate costs 1 and energy is 0");

            var s1 = Level1();
            var wrong = s1.TryApplyAction("SRV-01", ActionIds.BlockAccess);
            Assert.AreEqual(ActionResultType.Wrong, wrong.Type);
            Assert.AreEqual(0, s1.RawScore, "raw score is floored at zero");
            Assert.AreEqual(92f, s1.Health, 1e-4f);
            Assert.AreEqual(1, s1.Mistakes);
            Assert.AreEqual(1, s1.Energy, "energy is kept when a wrong response is rejected");
            Assert.AreEqual(TargetState.Active, s1.Targets[0].State);
            Assert.AreEqual(ActionResultType.Correct, s1.TryApplyAction("SRV-01", ActionIds.IsolateServer).Type);
        }

        [Test]
        public void Wrong_AfterPoints_Subtracts15()
        {
            var s = Level3();
            s.TryApplyAction("SRV-01", ActionIds.IsolateServer);
            Assert.AreEqual(100, s.RawScore);
            s.TryApplyAction("SRV-03", ActionIds.BlockAccess);
            Assert.AreEqual(85, s.RawScore);
            Assert.AreEqual(1, s.Mistakes);
        }

        [Test]
        public void RepeatedWrongResponses_FloorHealthAtZero_AndEndRound()
        {
            var s = Level1();
            for (int i = 0; i < 12; i++) s.TryApplyAction("SRV-01", ActionIds.BlockAccess);
            Assert.AreEqual(4f, s.Health, 1e-3f);
            Assert.IsFalse(s.IsOver);
            s.TryApplyAction("SRV-01", ActionIds.BlockAccess);
            Assert.AreEqual(0f, s.Health);
            Assert.AreEqual(RoundOutcome.DefeatHealth, s.Outcome);
            Assert.AreEqual(ActionResultType.RoundOver, s.TryApplyAction("SRV-01", ActionIds.IsolateServer).Type);
        }

        [Test]
        public void LateAlert_ActivatesExactlyAtSpawnTime_AndWaitingStateHolds()
        {
            var s = Level3();
            s.Tick(1f);
            s.TryApplyAction("SRV-01", ActionIds.IsolateServer);
            s.TryApplyAction("SRV-03", ActionIds.ActivateFirewall);
            Assert.IsTrue(s.IsAwaitingAlerts);
            Assert.AreEqual(RoundOutcome.None, s.Outcome, "the round does not end while a scheduled target is pending");
            s.Tick(10.99f);
            Assert.AreEqual(TargetState.Stable, s.FindTarget("SRV-02").State);
            s.Tick(0.02f);
            var late = s.FindTarget("SRV-02");
            Assert.AreEqual(TargetState.Active, late.State);
            Assert.AreEqual(12f, late.ActivatedAt, 1e-3f);
            Assert.IsFalse(s.IsAwaitingAlerts);
            Assert.AreEqual(ActionResultType.Correct, s.TryApplyAction("SRV-02", ActionIds.BlockAccess).Type);
            Assert.AreEqual(RoundOutcome.Victory, s.Outcome);
            Assert.AreEqual(0, s.Energy);
        }

        [Test]
        public void DrainIsExactAcrossASpawnBoundaryInOneLargeStep()
        {
            var c = RoundConfig.WithStandardRules(3, 85f, 3)
                .AddTarget("SRV-01", ThreatIds.Malware, 0f)
                .AddTarget("SRV-02", ThreatIds.UnauthorizedAccess, 12f);
            var s = new RoundState(c);
            s.Begin();
            s.Tick(20f);
            // 12 s with one alert + 8 s with two alerts.
            Assert.AreEqual(100f - 0.35f * 12f - 0.7f * 8f, s.Health, 1e-3f);
        }

        [Test]
        public void Timeout_IsDefeat_AndBlocksLaterActions()
        {
            var s = Level1();
            s.Tick(99.5f);
            Assert.IsFalse(s.IsOver);
            s.Tick(0.6f);
            Assert.AreEqual(RoundOutcome.DefeatTime, s.Outcome);
            Assert.AreEqual(0f, s.TimeRemaining);
            var r = s.TryApplyAction("SRV-01", ActionIds.IsolateServer);
            Assert.AreEqual(ActionResultType.RoundOver, r.Type, "time-out is checked before accepting an action");
            Assert.AreEqual(0, s.RawScore);
        }

        [Test]
        public void HealthDrainToZero_IsDefeat()
        {
            var c = RoundConfig.WithStandardRules(9, 1000f, 3)
                .AddTarget("A", ThreatIds.Malware, 0f)
                .AddTarget("B", ThreatIds.Ddos, 0f)
                .AddTarget("C", ThreatIds.UnauthorizedAccess, 0f);
            var s = new RoundState(c);
            s.Begin();
            s.Tick(500f);
            Assert.AreEqual(RoundOutcome.DefeatHealth, s.Outcome);
            Assert.AreEqual(0f, s.Health);
            Assert.AreEqual(1000f - 100f / 1.05f, s.TimeRemaining, 1e-2f);
        }

        [Test]
        public void EndedEvent_FiresOnce()
        {
            var s = Level1();
            int ended = 0;
            s.Ended += _ => ended++;
            s.TryApplyAction("SRV-01", ActionIds.IsolateServer);
            s.Tick(200f);
            s.TryApplyAction("SRV-01", ActionIds.IsolateServer);
            Assert.AreEqual(1, ended);
            Assert.AreEqual(RoundOutcome.Victory, s.Outcome);
        }
    }

    public class ScoreRulesTests
    {
        [Test]
        public void FinalScore_Victory_AddsTimeAndHealthBonus()
        {
            Assert.AreEqual(300 + 42 + 80, ScoreRules.FinalScore(true, 300, 21.7f, 80.4f));
        }

        [Test]
        public void FinalScore_Defeat_IsRawOnly()
        {
            Assert.AreEqual(185, ScoreRules.FinalScore(false, 185, 40f, 60f));
        }

        [TestCase(80f, 25f, 0, 3)]
        [TestCase(80f, 24.9f, 0, 2)]
        [TestCase(79.9f, 60f, 0, 2)]
        [TestCase(85f, 50f, 1, 2)]
        [TestCase(50f, 10f, 2, 2)]
        [TestCase(49.9f, 50f, 0, 1)]
        [TestCase(95f, 50f, 3, 1)]
        public void Stars_FollowSpecThresholds(float health, float secondsLeft, int mistakes, int expected)
        {
            Assert.AreEqual(expected, ScoreRules.Stars(true, health, secondsLeft, 100f, mistakes));
        }

        [Test]
        public void Stars_DefeatIsZero()
        {
            Assert.AreEqual(0, ScoreRules.Stars(false, 100f, 100f, 100f, 0));
        }

        [TestCase(85f, "01:25")]
        [TestCase(100f, "01:40")]
        [TestCase(59.5f, "01:00")]
        [TestCase(0.2f, "00:01")]
        [TestCase(0f, "00:00")]
        public void FormatTime_IsMinutesSeconds(float seconds, string expected)
        {
            Assert.AreEqual(expected, ScoreRules.FormatTime(seconds));
        }

        [TestCase(99.65f, 100)]
        [TestCase(92f, 92)]
        [TestCase(0.01f, 1)]
        [TestCase(0f, 0)]
        public void DisplayHealth_RoundsUp(float health, int expected)
        {
            Assert.AreEqual(expected, ScoreRules.DisplayHealth(health));
        }

        [Test]
        public void RoundResult_BreakdownMatchesFinalScore()
        {
            var c = RoundConfig.WithStandardRules(1, 100f, 1).AddTarget("SRV-01", ThreatIds.Malware, 0f);
            var s = new RoundState(c);
            s.Begin();
            s.Tick(10.4f);
            s.TryApplyAction("SRV-01", ActionIds.IsolateServer);
            var r = RoundResult.FromRound(s);
            Assert.IsTrue(r.victory);
            Assert.AreEqual(100, r.rawScore);
            Assert.AreEqual(2 * 89, r.timeBonus);
            Assert.AreEqual(96, r.healthBonus);
            Assert.AreEqual(r.rawScore + r.timeBonus + r.healthBonus, r.finalScore);
            Assert.AreEqual(3, r.stars);
        }
    }
}
