using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberSiege
{
    /// <summary>
    /// Single navigation path. Ignores repeated presses while a load is pending and always restores
    /// Time.timeScale so a paused round can never leak its freeze into the next scene.
    /// </summary>
    public static class SceneRouter
    {
        public static bool IsLoading { get; private set; }
        public static string PendingScene { get; private set; }

        public static bool Load(string sceneName)
        {
            if (IsLoading) return false;
            IsLoading = true;
            PendingScene = sceneName;
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init()
        {
            IsLoading = false;
            PendingScene = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Debug.Log("[CyberSiege] Scene loaded: " + scene.name);
            IsLoading = false;
            PendingScene = null;
            Time.timeScale = 1f;
        }
    }
}
