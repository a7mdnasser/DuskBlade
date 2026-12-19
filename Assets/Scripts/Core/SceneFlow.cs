using UnityEngine;
using UnityEngine.SceneManagement;

namespace Duskblade
{
    /// <summary>
    /// All scene changes go through here so the fade and the time scale stay in sync.
    /// </summary>
    public static class SceneFlow
    {
        public static void Load(string sceneName)
        {
            Time.timeScale = 1f;
            if (ScreenFader.Instance != null)
            {
                ScreenFader.Instance.FadeAndLoad(sceneName);
            }
            else
            {
                SceneManager.LoadScene(sceneName);
            }
        }

        public static void ReloadCurrent()
        {
            Load(SceneManager.GetActiveScene().name);
        }
    }
}
