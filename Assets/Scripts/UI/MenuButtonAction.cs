using UnityEngine;
using UnityEngine.UI;

namespace Duskblade
{
    public enum MenuAction
    {
        Resume,
        Restart,
        MainMenu,
        StartGame,
        Quit,
        HowTo,
        NextLevel,
        Replay,
        Pause
    }

    /// <summary>
    /// Puts a button in charge of one menu command. Wired by the builder tool,
    /// so the buttons keep working without any manual Inspector linking.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class MenuButtonAction : MonoBehaviour
    {
        public MenuAction action;

        void Awake()
        {
            Button button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(Invoke);
        }

        public void Invoke()
        {
            switch (action)
            {
                case MenuAction.Resume:
                    if (GameManager.Instance != null) GameManager.Instance.Resume();
                    break;

                case MenuAction.Restart:
                    if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
                    break;

                case MenuAction.MainMenu:
                    if (GameManager.Instance != null) GameManager.Instance.GoToMainMenu();
                    else SceneFlow.Load(GameConfig.MainMenu);
                    break;

                case MenuAction.StartGame:
                    GameSession.ResetRun();
                    SceneFlow.Load(GameConfig.Level1);
                    break;

                case MenuAction.Quit:
                    QuitGame();
                    break;

                case MenuAction.HowTo:
                    MainMenuUI menu = FindObjectOfType<MainMenuUI>();
                    if (menu != null) menu.OnHowToClicked();
                    break;

                case MenuAction.NextLevel:
                    EndScreenUI endScreen = FindObjectOfType<EndScreenUI>();
                    if (endScreen != null) endScreen.OnNextClicked();
                    break;

                case MenuAction.Pause:
                    if (GameManager.Instance != null) GameManager.Instance.TogglePause();
                    break;

                case MenuAction.Replay:
                    EndScreenUI endScreen2 = FindObjectOfType<EndScreenUI>();
                    if (endScreen2 != null) endScreen2.OnReplayClicked();
                    break;
            }
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
