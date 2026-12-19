using UnityEngine;

namespace Duskblade
{
    /// <summary>
    /// Pause menu. Lives on an always-active root object; the visible panel is a child.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        public GameObject panel;

        void Awake()
        {
            if (panel == null) panel = gameObject;
        }

        public void Show()
        {
            if (panel != null) panel.SetActive(true);
            Time.timeScale = 0f;
        }

        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        // ---- Button hooks (wired in the Inspector by the builder tool)
        public void OnResumeClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.Resume();
        }

        public void OnRestartClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        }

        public void OnMainMenuClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.GoToMainMenu();
        }
    }
}
