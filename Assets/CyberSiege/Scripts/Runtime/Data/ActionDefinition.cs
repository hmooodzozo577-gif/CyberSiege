using UnityEngine;

namespace CyberSiege
{
    /// <summary>A defensive action shown in the inspection panel with its protection-energy cost.</summary>
    [CreateAssetMenu(menuName = "Cyber Siege/Action Definition", fileName = "Action_")]
    public class ActionDefinition : ScriptableObject
    {
        public string actionId;
        public string nameKey;
        [Min(0)] public int energyCost;
        public Sprite icon;
    }
}
