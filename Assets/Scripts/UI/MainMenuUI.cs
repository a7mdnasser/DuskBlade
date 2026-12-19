using UnityEngine;
using UnityEngine.UI;

namespace Duskblade
{
    /// <summary>Main menu: start a run, read the controls, quit.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        public GameObject howToPanel;

        void Start()
        {
            Time.timeScale = 1f;
            if (howToPanel != null) howToPanel.SetActive(false);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMusic(GameConfig.Res.MusicMenu);
        }

        public void OnStartClicked()
        {
            GameSession.ResetRun();
            SceneFlow.Load(GameConfig.Level1);
        }

        public void OnHowToClicked()
        {
            if (howToPanel != null) howToPanel.SetActive(!howToPanel.activeSelf);
        }

        void Update()
        {
            // The How To Play panel covers the menu, so give it its own way out.
            if (howToPanel != null && howToPanel.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)
                    || Input.GetKeyDown(KeyCode.H) || Input.GetMouseButtonDown(1))
                {
                    CloseHowTo();
                }
            }
        }

        public void CloseHowTo()
        {
            if (howToPanel != null) howToPanel.SetActive(false);
        }

        public void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
