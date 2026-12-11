using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>One response button in the inspection panel: icon, name and energy cost.</summary>
    public class ActionButtonView : MonoBehaviour
    {
        public Button button;
        public Image icon;
        public LocalizedLabel nameLabel;
        public LocalizedLabel costLabel;

        [System.NonSerialized] public string actionId;
    }
}
