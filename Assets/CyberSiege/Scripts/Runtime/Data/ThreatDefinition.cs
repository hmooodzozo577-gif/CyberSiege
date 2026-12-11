using UnityEngine;

namespace CyberSiege
{
    /// <summary>One threat category: localized name, clue variants and the response that resolves it.</summary>
    [CreateAssetMenu(menuName = "Cyber Siege/Threat Definition", fileName = "Threat_")]
    public class ThreatDefinition : ScriptableObject
    {
        public string threatId;
        public string nameKey;
        [Tooltip("Localization keys of the clue wordings. Levels pick one by index so repeated threats read differently.")]
        public string[] clueKeys;
        public string explanationKey;
        public string correctActionId;
        public Sprite icon;

        public string GetClueKey(int variant)
        {
            if (clueKeys == null || clueKeys.Length == 0) return string.Empty;
            return clueKeys[Mathf.Abs(variant) % clueKeys.Length];
        }
    }
}
