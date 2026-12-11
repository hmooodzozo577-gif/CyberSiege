using System.Collections;
using UnityEngine;

namespace CyberSiege
{
    /// <summary>
    /// Persistent audio with two independent channels (music + effects), each with its own saved volume.
    /// Re-requesting the track that is already playing does nothing, so music never doubles across scenes.
    /// A looping ambience bed belongs to the effects channel: it follows the effects volume at -24 dB.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        /// <summary>-24 dB relative to the effects volume (design cue sheet).</summary>
        public const float AmbienceGain = 0.0631f;

        public static AudioManager Instance { get; private set; }

        /// <summary>
        /// Diagnostics hook (gameplay video recorder): (kind, clip name, effective volume) for every music, ambience
        /// and effect change. kind is music, music_stop, amb, amb_stop or sfx.
        /// </summary>
        public static event System.Action<string, string, float> Tapped;

        static void Tap(string kind, AudioClip clip, float volume) => Tapped?.Invoke(kind, clip != null ? clip.name : "-", volume);

        AudioSource musicSource;
        AudioSource sfxSource;
        AudioSource ambienceSource;
        AudioSet clips;
        Coroutine delayed;

        public static AudioSet Clips
        {
            get
            {
                if (Instance != null && Instance.clips != null) return Instance.clips;
                var c = GameCatalog.Instance;
                return c != null ? c.audio : null;
            }
        }

        public static AudioClip CurrentMusic => Instance != null ? Instance.musicSource.clip : null;
        public static bool MusicPlaying => Instance != null && Instance.musicSource.isPlaying;
        public static AudioClip CurrentAmbience => Instance != null ? Instance.ambienceSource.clip : null;
        public static bool AmbiencePlaying => Instance != null && Instance.ambienceSource.isPlaying;

        public static void EnsureExists()
        {
            if (Instance != null) return;
            var go = new GameObject("[AudioManager]");
            DontDestroyOnLoad(go);
            go.AddComponent<AudioManager>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.ignoreListenerPause = true;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.ignoreListenerPause = true;
            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.loop = true;
            ambienceSource.playOnAwake = false;
            ambienceSource.ignoreListenerPause = true;
            var c = GameCatalog.Instance;
            clips = c != null ? c.audio : null;
            ApplyVolumes();
            GameSession.SettingsChanged += ApplyVolumes;
        }

        void OnDestroy()
        {
            GameSession.SettingsChanged -= ApplyVolumes;
            if (Instance == this) Instance = null;
        }

        void ApplyVolumes()
        {
            var s = GameSession.Settings;
            musicSource.volume = s.musicVolume;
            sfxSource.volume = s.sfxVolume;
            ambienceSource.volume = s.sfxVolume * AmbienceGain;
        }

        /// <summary>Starts the looping ambience; asking for the bed that is already playing does nothing.</summary>
        public static void PlayAmbience(AudioClip clip)
        {
            if (Instance == null || clip == null) return;
            var a = Instance.ambienceSource;
            if (a.clip == clip && a.isPlaying) return;
            a.clip = clip;
            a.Play();
            Tap("amb", clip, a.volume);
        }

        public static void StopAmbience()
        {
            if (Instance == null) return;
            if (Instance.ambienceSource.clip != null) Tap("amb_stop", Instance.ambienceSource.clip, 0f);
            Instance.ambienceSource.Stop();
            Instance.ambienceSource.clip = null;
        }

        public static void PlayMusic(AudioClip clip)
        {
            if (Instance == null || clip == null) return;
            Instance.CancelDelayed();
            var m = Instance.musicSource;
            if (m.clip == clip && m.isPlaying) return;
            m.clip = clip;
            m.Play();
            Tap("music", clip, m.volume);
        }

        public static void PlayMusicAfter(AudioClip clip, float delaySeconds)
        {
            if (Instance == null || clip == null) return;
            Instance.CancelDelayed();
            Instance.delayed = Instance.StartCoroutine(Instance.PlayLater(clip, delaySeconds));
        }

        public static void StopMusic()
        {
            if (Instance == null) return;
            Instance.CancelDelayed();
            if (Instance.musicSource.clip != null) Tap("music_stop", Instance.musicSource.clip, 0f);
            Instance.musicSource.Stop();
            Instance.musicSource.clip = null;
        }

        public static void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            if (Instance == null || clip == null) return;
            Instance.sfxSource.PlayOneShot(clip, volumeScale);
            Tap("sfx", clip, Instance.sfxSource.volume * volumeScale);
        }

        IEnumerator PlayLater(AudioClip clip, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            delayed = null;
            if (musicSource.clip == clip && musicSource.isPlaying) yield break;
            musicSource.clip = clip;
            musicSource.Play();
            Tap("music", clip, musicSource.volume);
        }

        void CancelDelayed()
        {
            if (delayed == null) return;
            StopCoroutine(delayed);
            delayed = null;
        }
    }
}
