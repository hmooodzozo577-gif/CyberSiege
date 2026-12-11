using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>Click feedback on the effects channel; "back" buttons use the lower tone.</summary>
    [RequireComponent(typeof(Button))]
    public class UIButtonSound : MonoBehaviour
    {
        public bool isBack;

        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Play);
        }

        void Play()
        {
            var clips = AudioManager.Clips;
            if (clips == null) return;
            AudioManager.PlaySfx(isBack ? clips.uiBack : clips.uiClick, 0.8f);
        }
    }
}
