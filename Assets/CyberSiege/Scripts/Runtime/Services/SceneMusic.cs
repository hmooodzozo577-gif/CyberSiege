using UnityEngine;

namespace CyberSiege
{
    public enum MusicTrack
    {
        Menu,
        Gameplay,
        None
    }

    /// <summary>
    /// Declares which loop a scene wants. Results scenes use None and play their own stinger.
    /// The server-room ambience plays only under the Gameplay track and stops in every other scene.
    /// </summary>
    public class SceneMusic : MonoBehaviour
    {
        public MusicTrack track = MusicTrack.Menu;

        void Start()
        {
            var clips = AudioManager.Clips;
            if (clips == null) return;
            if (track == MusicTrack.Gameplay) AudioManager.PlayAmbience(clips.ambience);
            else AudioManager.StopAmbience();
            switch (track)
            {
                case MusicTrack.Menu:
                    AudioManager.PlayMusic(clips.musicMenu);
                    break;
                case MusicTrack.Gameplay:
                    AudioManager.PlayMusic(clips.musicGameplay);
                    break;
            }
        }
    }
}
