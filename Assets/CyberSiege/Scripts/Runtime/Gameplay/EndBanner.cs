using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Short "Network secured / breached" strip shown before the results scene loads.</summary>
    public class EndBanner : MonoBehaviour
    {
        public GameObject root;
        public Image strip;
        public Image icon;
        public LocalizedLabel label;

        void Awake()
        {
            root.SetActive(false);
        }

        public void Show(bool victory)
        {
            var skin = GameCatalog.Instance.ui;
            label.SetKey(victory ? "hud.end_victory" : "hud.end_defeat");
            label.SetColor(victory ? UIFactory.Green : UIFactory.Coral);
            icon.sprite = victory ? skin.statusSecured : skin.statusAlert;
            root.SetActive(true);
        }
    }
}
