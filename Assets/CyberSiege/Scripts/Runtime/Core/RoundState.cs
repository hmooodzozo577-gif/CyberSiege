using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberSiege
{
    /// <summary>Numeric rules from the game spec (section 4). Kept in one place so tests and UI agree.</summary>
    public static class RoundRules
    {
        public const float StartHealth = 100f;
        public const float DrainPerSecondPerAlert = 0.35f;
        public const int CorrectPoints = 100;
        public const int WrongScorePenalty = 15;
        public const float WrongHealthPenalty = 8f;
        public const float InteractionRange = 1.25f;
        public const float CriticalTimeSeconds = 15f;
    }

    /// <summary>A scheduled target inside one round.</summary>
    public sealed class RoundTarget
    {
        public string ServerId;
        public string ThreatId;
        public float SpawnTime;
        public int ClueVariant;
        public string DeviceTypeKey;
        public Vector2Int Cell;
        public TargetState State = TargetState.Stable;
        public float ActivatedAt = -1f;
        public float SecuredAt = -1f;
        public int WrongAttempts;
    }

    /// <summary>Everything a round needs, independent of Unity assets (built from LevelDefinition by LevelLoader).</summary>
    public sealed class RoundConfig
    {
        public int LevelNumber = 1;
        public float TimeLimit = 100f;
        public int StartEnergy;
        public readonly List<RoundTarget> Targets = new List<RoundTarget>();
        public readonly Dictionary<string, string> CorrectActionByThreat = new Dictionary<string, string>();
        public readonly Dictionary<string, int> ActionCosts = new Dictionary<string, int>();

        /// <summary>Config pre-filled with the spec's threat/action table (used by tests and as a fallback).</summary>
        public static RoundConfig WithStandardRules(int level, float timeLimit, int startEnergy)
        {
            var c = new RoundConfig { LevelNumber = level, TimeLimit = timeLimit, StartEnergy = startEnergy };
            c.CorrectActionByThreat[ThreatIds.Malware] = ActionIds.IsolateServer;
            c.CorrectActionByThreat[ThreatIds.UnauthorizedAccess] = ActionIds.BlockAccess;
            c.CorrectActionByThreat[ThreatIds.Ddos] = ActionIds.ActivateFirewall;
            c.ActionCosts[ActionIds.IsolateServer] = 1;
            c.ActionCosts[ActionIds.BlockAccess] = 0;
            c.ActionCosts[ActionIds.ActivateFirewall] = 2;
            return c;
        }

        public RoundConfig AddTarget(string serverId, string threatId, float spawnTime, int clueVariant = 0)
        {
            Targets.Add(new RoundTarget { ServerId = serverId, ThreatId = threatId, SpawnTime = spawnTime, ClueVariant = clueVariant });
            return this;
        }
    }

    public enum ActionResultType
    {
        Correct,
        Wrong,
        InsufficientEnergy,
        NotActive,
        UnknownTarget,
        UnknownAction,
        RoundOver
    }

    public struct ActionResult
    {
        public ActionResultType Type;
        public string TargetId;
        public string ActionId;
        public int EnergySpent;
        public int ScoreDelta;
        public float HealthDelta;

        public bool Accepted => Type == ActionResultType.Correct || Type == ActionResultType.Wrong;
    }

    /// <summary>
    /// Pure round simulation: timer, health drain, scheduled alerts, energy, scoring and the end condition.
    /// No MonoBehaviour dependency, so EditMode tests can drive it directly.
    /// </summary>
    public sealed class RoundState
    {
        const float Epsilon = 1e-5f;

        readonly RoundConfig config;
        readonly List<RoundTarget> targets;

        public event Action<RoundTarget> TargetActivated;
        public event Action<RoundTarget> TargetSecured;
        public event Action<ActionResult> ActionResolved;
        public event Action<RoundOutcome> Ended;

        public RoundState(RoundConfig config)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            targets = new List<RoundTarget>(config.Targets);
            targets.Sort((a, b) => a.SpawnTime != b.SpawnTime
                ? a.SpawnTime.CompareTo(b.SpawnTime)
                : string.CompareOrdinal(a.ServerId, b.ServerId));
            TimeLimit = config.TimeLimit;
            TimeRemaining = config.TimeLimit;
            Health = RoundRules.StartHealth;
            StartEnergy = config.StartEnergy;
            Energy = config.StartEnergy;
        }

        public int LevelNumber => config.LevelNumber;
        public float TimeLimit { get; }
        public float TimeRemaining { get; private set; }
        public float Elapsed { get; private set; }
        public float Health { get; private set; }
        public int RawScore { get; private set; }
        public int StartEnergy { get; }
        public int Energy { get; private set; }
        public int Mistakes { get; private set; }
        public bool Started { get; private set; }
        public RoundOutcome Outcome { get; private set; }
        public bool IsOver => Outcome != RoundOutcome.None;
        public IReadOnlyList<RoundTarget> Targets => targets;
        public int TotalTargets => targets.Count;

        public int ActiveCount
        {
            get
            {
                int n = 0;
                foreach (var t in targets) if (t.State == TargetState.Active) n++;
                return n;
            }
        }

        public int SecuredCount
        {
            get
            {
                int n = 0;
                foreach (var t in targets) if (t.State == TargetState.Secured) n++;
                return n;
            }
        }

        /// <summary>True when every visible alert is handled but a scheduled target has not fired yet.</summary>
        public bool IsAwaitingAlerts => Started && !IsOver && ActiveCount == 0 && SecuredCount < TotalTargets;

        public void Begin()
        {
            if (Started || IsOver) return;
            Started = true;
            ActivateDue();
        }

        /// <summary>Advances the round clock. Splits the step at spawn times so the drain is exact.</summary>
        public void Tick(float deltaTime)
        {
            if (!Started || IsOver || deltaTime <= 0f) return;
            float left = deltaTime;
            int guard = 0;
            while (left > 0f && !IsOver && guard++ < 256)
            {
                float step = Math.Min(left, TimeRemaining);
                float nextSpawn = NextPendingSpawnTime();
                if (nextSpawn - Elapsed < step) step = Math.Max(0f, nextSpawn - Elapsed);

                float drain = RoundRules.DrainPerSecondPerAlert * ActiveCount;
                bool healthOut = false;
                if (drain > 0f && drain * step >= Health)
                {
                    step = Health / drain;
                    healthOut = true;
                }

                Elapsed += step;
                TimeRemaining -= step;
                left -= step;
                Health = healthOut ? 0f : Health - drain * step;

                if (healthOut || Health <= 0f)
                {
                    Health = 0f;
                    Finish(RoundOutcome.DefeatHealth);
                    return;
                }

                if (TimeRemaining <= Epsilon)
                {
                    TimeRemaining = 0f;
                    Finish(RoundOutcome.DefeatTime);
                    return;
                }

                ActivateDue();
            }
        }

        /// <summary>Validates timeout/health first, then energy, then applies the correct or wrong response.</summary>
        public ActionResult TryApplyAction(string serverId, string actionId)
        {
            var result = new ActionResult { TargetId = serverId, ActionId = actionId };
            if (!Started || IsOver || TimeRemaining <= 0f || Health <= 0f)
            {
                result.Type = ActionResultType.RoundOver;
                return result;
            }

            var target = FindTarget(serverId);
            if (target == null)
            {
                result.Type = ActionResultType.UnknownTarget;
                return result;
            }

            if (actionId == null || !config.ActionCosts.TryGetValue(actionId, out int cost))
            {
                result.Type = ActionResultType.UnknownAction;
                return result;
            }

            if (target.State != TargetState.Active)
            {
                result.Type = ActionResultType.NotActive;
                return result;
            }

            if (Energy < cost)
            {
                result.Type = ActionResultType.InsufficientEnergy;
                ActionResolved?.Invoke(result);
                return result;
            }

            config.CorrectActionByThreat.TryGetValue(target.ThreatId ?? string.Empty, out var correctAction);
            if (correctAction == actionId)
            {
                target.State = TargetState.Secured;
                target.SecuredAt = Elapsed;
                Energy -= cost;
                RawScore += RoundRules.CorrectPoints;
                result.Type = ActionResultType.Correct;
                result.EnergySpent = cost;
                result.ScoreDelta = RoundRules.CorrectPoints;
                TargetSecured?.Invoke(target);
                ActionResolved?.Invoke(result);
                if (SecuredCount == TotalTargets) Finish(RoundOutcome.Victory);
            }
            else
            {
                Mistakes++;
                target.WrongAttempts++;
                int scoreBefore = RawScore;
                float healthBefore = Health;
                RawScore = Math.Max(0, RawScore - RoundRules.WrongScorePenalty);
                Health = Math.Max(0f, Health - RoundRules.WrongHealthPenalty);
                result.Type = ActionResultType.Wrong;
                result.ScoreDelta = RawScore - scoreBefore;
                result.HealthDelta = Health - healthBefore;
                ActionResolved?.Invoke(result);
                if (Health <= 0f) Finish(RoundOutcome.DefeatHealth);
            }

            return result;
        }

        public int GetActionCost(string actionId)
        {
            return actionId != null && config.ActionCosts.TryGetValue(actionId, out var c) ? c : int.MaxValue;
        }

        public bool CanAfford(string actionId) => Energy >= GetActionCost(actionId);

        public RoundTarget FindTarget(string serverId)
        {
            foreach (var t in targets)
                if (t.ServerId == serverId) return t;
            return null;
        }

        float NextPendingSpawnTime()
        {
            float next = float.PositiveInfinity;
            foreach (var t in targets)
                if (t.State == TargetState.Stable && t.SpawnTime > Elapsed + Epsilon && t.SpawnTime < next)
                    next = t.SpawnTime;
            return next;
        }

        void ActivateDue()
        {
            foreach (var t in targets)
            {
                if (t.State != TargetState.Stable || t.SpawnTime > Elapsed + Epsilon) continue;
                t.State = TargetState.Active;
                t.ActivatedAt = Elapsed;
                TargetActivated?.Invoke(t);
            }
        }

        void Finish(RoundOutcome outcome)
        {
            if (IsOver) return;
            Outcome = outcome;
            Ended?.Invoke(outcome);
        }
    }

    /// <summary>Final score, stars and display formatting rules.</summary>
    public static class ScoreRules
    {
        public static int TimeBonus(float secondsRemaining) => 2 * Mathf.FloorToInt(Mathf.Max(0f, secondsRemaining) + 1e-4f);

        public static int HealthBonus(float health) => Mathf.FloorToInt(Mathf.Max(0f, health) + 1e-4f);

        public static int FinalScore(bool victory, int rawScore, float secondsRemaining, float health)
        {
            return victory ? rawScore + TimeBonus(secondsRemaining) + HealthBonus(health) : rawScore;
        }

        public static int Stars(bool victory, float health, float secondsRemaining, float timeLimit, int mistakes)
        {
            if (!victory) return 0;
            if (health >= 80f && secondsRemaining >= timeLimit * 0.25f && mistakes == 0) return 3;
            if (health >= 50f && mistakes <= 2) return 2;
            return 1;
        }

        /// <summary>MM:SS, rounding the remaining time up so 00:00 only shows when time is out.</summary>
        public static string FormatTime(float seconds)
        {
            int s = Mathf.CeilToInt(Mathf.Max(0f, seconds) - 1e-4f);
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        /// <summary>Health is simulated as a float and shown rounded up (spec section 4).</summary>
        public static int DisplayHealth(float health) => Mathf.Clamp(Mathf.CeilToInt(health - 1e-4f), 0, 100);
    }

    /// <summary>Snapshot passed from Gameplay to the Victory / GameOver scenes.</summary>
    [Serializable]
    public sealed class RoundResult
    {
        public int levelNumber;
        public RoundOutcome outcome;
        public bool victory;
        public int rawScore;
        public int timeBonus;
        public int healthBonus;
        public int finalScore;
        public int stars;
        public int secured;
        public int total;
        public float secondsRemaining;
        public float health;
        public float timeLimit;
        public int mistakes;
        public bool newBestScore;
        public bool newBestStars;
        public bool unlockedNext;
        public int campaignTotal;
        public bool campaignComplete;

        public static RoundResult FromRound(RoundState s)
        {
            var r = new RoundResult
            {
                levelNumber = s.LevelNumber,
                outcome = s.Outcome,
                victory = s.Outcome == RoundOutcome.Victory,
                rawScore = s.RawScore,
                secured = s.SecuredCount,
                total = s.TotalTargets,
                secondsRemaining = s.TimeRemaining,
                health = s.Health,
                timeLimit = s.TimeLimit,
                mistakes = s.Mistakes
            };
            if (r.victory)
            {
                r.timeBonus = ScoreRules.TimeBonus(s.TimeRemaining);
                r.healthBonus = ScoreRules.HealthBonus(s.Health);
            }
            r.finalScore = ScoreRules.FinalScore(r.victory, r.rawScore, s.TimeRemaining, s.Health);
            r.stars = ScoreRules.Stars(r.victory, s.Health, s.TimeRemaining, s.TimeLimit, s.Mistakes);
            return r;
        }
    }
}
