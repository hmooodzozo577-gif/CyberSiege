using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace CyberSiege.Tests
{
    /// <summary>Shared room map, level data and interaction rules.</summary>
    public class RoomAndLevelTests
    {
        GameCatalog catalog;
        RoomMap map;

        [OneTimeSetUp]
        public void Load()
        {
            catalog = Resources.Load<GameCatalog>(GameCatalog.ResourcePath);
            Assert.IsNotNull(catalog, "GameCatalog missing - run Cyber Siege > Rebuild Project Content");
            map = RoomMap.Parse(catalog.roomMap.text);
        }

        [Test]
        public void Map_Is30x18_WithSolidBorders_AndStartAt4_4()
        {
            Assert.AreEqual(RoomMap.ExpectedWidth, map.Width);
            Assert.AreEqual(RoomMap.ExpectedHeight, map.Height);
            for (int x = 0; x < map.Width; x++)
            {
                Assert.IsTrue(map.IsSolid(x, 0));
                Assert.IsTrue(map.IsSolid(x, map.Height - 1));
            }
            for (int y = 0; y < map.Height; y++)
            {
                Assert.IsTrue(map.IsSolid(0, y));
                Assert.IsTrue(map.IsSolid(map.Width - 1, y));
            }
            Assert.AreEqual(new Vector2Int(4, 4), map.Start);
            Assert.IsTrue(map.IsWalkable(map.Start));
        }

        [Test]
        public void ScheduledSlots_AreAtSpecPositions()
        {
            Assert.IsTrue(map.TryFindServer("SRV-01", out var a));
            Assert.IsTrue(map.TryFindServer("SRV-02", out var b));
            Assert.IsTrue(map.TryFindServer("SRV-03", out var c));
            Assert.AreEqual(new Vector2Int(9, 6), a);
            Assert.AreEqual(new Vector2Int(20, 10), b);
            Assert.AreEqual(new Vector2Int(22, 7), c);
        }

        [Test]
        public void EveryRack_HasAWalkableNeighbour_ReachableFromStart()
        {
            var reach = map.ReachableFrom(map.Start);
            foreach (var slot in map.GetServerSlots())
                Assert.IsTrue(map.HasAdjacentCellIn(slot.Cell, reach), slot.Id + " is not reachable");
        }

        [Test]
        public void AllLevels_UseTheSameRoomMap_WithOneTwoThreeDevices()
        {
            Assert.AreEqual(3, catalog.levels.Length);
            var counts = catalog.levels.Select(l => l.targets.Count).ToArray();
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, counts);
            foreach (var l in catalog.levels)
            {
                Assert.AreSame(catalog.roomMap, l.roomMap, $"level {l.levelNumber} must use the shared server_room_map");
                foreach (var t in l.targets)
                {
                    Assert.IsTrue(map.TryFindServer(t.serverId, out var cell), t.serverId);
                    Assert.AreEqual(t.cell, cell, $"level {l.levelNumber} {t.serverId} position");
                }
            }
        }

        [Test]
        public void LevelData_MatchesSpecTable()
        {
            var l1 = catalog.GetLevel(1);
            var l2 = catalog.GetLevel(2);
            var l3 = catalog.GetLevel(3);
            Assert.AreEqual(100f, l1.timeLimit);
            Assert.AreEqual(1, l1.startEnergy);
            Assert.AreEqual(90f, l2.timeLimit);
            Assert.AreEqual(2, l2.startEnergy);
            Assert.AreEqual(85f, l3.timeLimit);
            Assert.AreEqual(3, l3.startEnergy);
            Assert.AreEqual(ThreatIds.Malware, l1.targets[0].threatId);
            Assert.AreEqual(0f, l1.targets[0].spawnTime);
            var late = l3.targets.Single(t => t.serverId == "SRV-02");
            Assert.AreEqual(12f, late.spawnTime);
            Assert.AreEqual(ThreatIds.UnauthorizedAccess, late.threatId);
            Assert.AreEqual(2, l3.targets.Count(t => t.spawnTime == 0f));
        }

        [Test]
        public void ThreatActionTable_MatchesSpec()
        {
            Assert.AreEqual(ActionIds.IsolateServer, catalog.GetThreat(ThreatIds.Malware).correctActionId);
            Assert.AreEqual(ActionIds.BlockAccess, catalog.GetThreat(ThreatIds.UnauthorizedAccess).correctActionId);
            Assert.AreEqual(ActionIds.ActivateFirewall, catalog.GetThreat(ThreatIds.Ddos).correctActionId);
            Assert.AreEqual(1, catalog.GetAction(ActionIds.IsolateServer).energyCost);
            Assert.AreEqual(0, catalog.GetAction(ActionIds.BlockAccess).energyCost);
            Assert.AreEqual(2, catalog.GetAction(ActionIds.ActivateFirewall).energyCost);
        }

        [Test]
        public void EachLevel_HasEnoughEnergyForThePerfectRun()
        {
            foreach (var l in catalog.levels)
            {
                int needed = l.targets.Sum(t => catalog.GetAction(catalog.GetThreat(t.threatId).correctActionId).energyCost);
                Assert.LessOrEqual(needed, l.startEnergy, $"level {l.levelNumber}");
            }
        }

        [Test]
        public void RepeatedThreats_UseADifferentClueWording()
        {
            var seen = new Dictionary<string, HashSet<int>>();
            foreach (var l in catalog.levels)
            foreach (var t in l.targets)
            {
                if (!seen.TryGetValue(t.threatId, out var set)) seen[t.threatId] = set = new HashSet<int>();
                set.Add(t.clueVariant);
            }
            foreach (var kv in seen)
                Assert.GreaterOrEqual(kv.Value.Count, 2, kv.Key + " repeats with the same clue wording");
        }

        [Test]
        public void LevelLoader_BuildsConfigEquivalentToStandardRules()
        {
            var cfg = LevelLoader.BuildConfig(catalog.GetLevel(3), catalog);
            var std = RoundConfig.WithStandardRules(3, 85f, 3);
            CollectionAssert.AreEquivalent(std.ActionCosts, cfg.ActionCosts);
            CollectionAssert.AreEquivalent(std.CorrectActionByThreat, cfg.CorrectActionByThreat);
            Assert.AreEqual(3, cfg.Targets.Count);
        }

        [Test]
        public void Interaction_PicksNearestInRange_WithLineOfSight_TieByLowerId()
        {
            var cands = new List<InteractionCandidate>
            {
                new InteractionCandidate { Id = "SRV-03", Center = new Vector2(22.5f, 7.5f), Cell = new Vector2Int(22, 7) },
                new InteractionCandidate { Id = "SRV-02", Center = new Vector2(20.5f, 10.5f), Cell = new Vector2Int(20, 10) }
            };
            // SRV-03 (22,7) is the upper rack of its pair, so it is reached from the aisle above (22,8).
            Assert.AreEqual(0, InteractionRules.SelectNearest(new Vector2(22.5f, 8.6f), cands, RoundRules.InteractionRange, map));
            Assert.AreEqual(-1, InteractionRules.SelectNearest(new Vector2(22.5f, 9.6f), cands, RoundRules.InteractionRange, map), "2.1 units is out of range");

            var tie = new List<InteractionCandidate>
            {
                new InteractionCandidate { Id = "B", Center = new Vector2(5.5f, 5.5f), Cell = new Vector2Int(5, 5) },
                new InteractionCandidate { Id = "A", Center = new Vector2(3.5f, 5.5f), Cell = new Vector2Int(3, 5) }
            };
            Assert.AreEqual(1, InteractionRules.SelectNearest(new Vector2(4.5f, 5.5f), tie, 1.25f, null), "equal distance resolves to the lower id");
        }

        [Test]
        public void Interaction_IsBlockedByARackInBetween()
        {
            // SRV-03 (22,7) seen from the aisle above the upper rack pair (y=12): racks at y=10 and 11 are in between.
            Assert.IsFalse(map.HasLineOfSight(new Vector2(22.5f, 12.2f), new Vector2(22.5f, 7.5f), new Vector2Int(22, 7)));
            Assert.IsTrue(map.HasLineOfSight(new Vector2(22.5f, 8.6f), new Vector2(22.5f, 7.5f), new Vector2Int(22, 7)));
        }
    }
}
