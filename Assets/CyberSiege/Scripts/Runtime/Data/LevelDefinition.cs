using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberSiege
{
    [Serializable]
    public class TargetSpawn
    {
        [Tooltip("Server id on the shared room map, e.g. SRV-01")]
        public string serverId;
        [Tooltip("Cell from the spec table (validated against the map by tests)")]
        public Vector2Int cell;
        public string threatId;
        [Tooltip("Seconds after Start Mission when the alert fires")]
        [Min(0f)] public float spawnTime;
        public int clueVariant;
        public string deviceTypeKey;
    }

    /// <summary>Editable level data: timing, energy and scheduled alerts. All levels share the same room map.</summary>
    [CreateAssetMenu(menuName = "Cyber Siege/Level Definition", fileName = "Level_")]
    public class LevelDefinition : ScriptableObject
    {
        [Min(1)] public int levelNumber = 1;
        public string titleKey;
        public string objectiveKey;
        public string challengeKey;
        public string briefingKey;
        [Min(1f)] public float timeLimit = 100f;
        [Min(0)] public int startEnergy = 1;
        public TextAsset roomMap;
        public Sprite thumbnail;
        public List<TargetSpawn> targets = new List<TargetSpawn>();
    }

    /// <summary>Turns asset data into a pure RoundConfig.</summary>
    public static class LevelLoader
    {
        public static RoundConfig BuildConfig(LevelDefinition level, GameCatalog catalog)
        {
            var cfg = new RoundConfig
            {
                LevelNumber = level.levelNumber,
                TimeLimit = level.timeLimit,
                StartEnergy = level.startEnergy
            };
            foreach (var a in catalog.actions)
                if (a != null) cfg.ActionCosts[a.actionId] = a.energyCost;
            foreach (var t in catalog.threats)
                if (t != null) cfg.CorrectActionByThreat[t.threatId] = t.correctActionId;
            foreach (var s in level.targets)
            {
                cfg.Targets.Add(new RoundTarget
                {
                    ServerId = s.serverId,
                    ThreatId = s.threatId,
                    SpawnTime = s.spawnTime,
                    ClueVariant = s.clueVariant,
                    DeviceTypeKey = s.deviceTypeKey,
                    Cell = s.cell
                });
            }
            return cfg;
        }
    }
}
