using UnityEngine;
using UnityEngine.UI;

namespace CyberSiege
{
    /// <summary>0-3 stars shown with full/empty sprites (shape, not only colour, carries the meaning).</summary>
    public class StarRow : MonoBehaviour
    {
        public Image[] stars;
        public Sprite full;
        public Sprite empty;

        public int Count { get; private set; }

        public void SetStars(int count)
        {
            Count = Mathf.Clamp(count, 0, stars.Length);
            for (int i = 0; i < stars.Length; i++)
                if (stars[i] != null) stars[i].sprite = i < Count ? full : empty;
        }
    }
}
