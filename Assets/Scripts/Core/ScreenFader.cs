using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Duskblade
{
    /// <summary>
    /// Full screen black overlay used for scene transitions.
    /// Lives on a Canvas object in every scene.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        public float fadeDuration = 0.3f;

        CanvasGroup group;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();

            Instance = this;
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void FadeAndLoad(string sceneName)
        {
            StopAllCoroutines();
            StartCoroutine(FadeRoutine(sceneName));
        }

        IEnumerator FadeRoutine(string sceneName)
        {
            group.blocksRaycasts = true;
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / fadeDuration);
                yield return null;
            }
            group.alpha = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }
}
