using System.Collections;
using UnityEngine;

namespace Duskblade
{
    /// <summary>
    /// Central manager for a gameplay scene: pause, win and lose flow, run timer.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Flow")]
        public bool gameplayScene = true;

        [Header("UI (auto-found if left empty)")]
        public PauseMenuUI pauseMenu;
        public ScreenFader screenFader;

        public bool IsPaused { get; private set; }

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            Cursor.visible = true;

            if (screenFader == null) screenFader = FindObjectOfType<ScreenFader>();
            if (pauseMenu == null) pauseMenu = FindObjectOfType<PauseMenuUI>();
            if (pauseMenu != null) pauseMenu.Hide();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!gameplayScene) return;

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                TogglePause();
            }

            if (!IsPaused) GameSession.RunTime += Time.deltaTime;
        }

        public void TogglePause()
        {
            if (IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            Time.timeScale = 0f;
            if (UIManager.Instance != null) UIManager.Instance.ShowPause();
            else if (pauseMenu != null) pauseMenu.Show();
        }

        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = 1f;
            if (UIManager.Instance != null) UIManager.Instance.HidePause();
            else if (pauseMenu != null) pauseMenu.Hide();
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            IsPaused = false;
            SceneFlow.Load(GameSession.CurrentLevelScene);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            IsPaused = false;
            SceneFlow.Load(GameConfig.MainMenu);
        }

        /// <summary>Called by the exit gate when the level objective is complete.</summary>
        public void LevelComplete()
        {
            Time.timeScale = 1f;
            IsPaused = false;
            StartCoroutine(CompleteRoutine());
        }

        IEnumerator CompleteRoutine()
        {
            yield return new WaitForSecondsRealtime(0.8f);
            if (GameSession.HasNextLevel)
            {
                GameSession.LevelIndex++;
                SceneFlow.Load(GameSession.CurrentLevelScene);
            }
            else
            {
                SceneFlow.Load(GameConfig.Win);
            }
        }

        /// <summary>Called when the assassin runs out of health.</summary>
        public void GameOver()
        {
            Time.timeScale = 1f;
            IsPaused = false;
            StartCoroutine(GameOverRoutine());
        }

        IEnumerator GameOverRoutine()
        {
            yield return new WaitForSecondsRealtime(1.1f);
            SceneFlow.Load(GameConfig.Lose);
        }
    }
}
