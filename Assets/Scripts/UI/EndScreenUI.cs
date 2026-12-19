using UnityEngine;
using UnityEngine.UI;

namespace Duskblade
{
    /// <summary>Win / lose screen with the run summary and the follow-up buttons.</summary>
    public class EndScreenUI : MonoBehaviour
    {
        public bool winScreen = true;

        [Header("Widgets")]
        public Text titleText;
        public Text statsText;
        public Button nextButton;

        void Start()
        {
            Time.timeScale = 1f;
            Cursor.visible = true;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopMusic();
                AudioManager.Instance.PlaySfx(winScreen ? GameConfig.Res.Win : GameConfig.Res.Lose);
            }

            if (titleText != null)
            {
                titleText.text = winScreen ? "THE DEED IS DONE" : "YOU WERE SEEN";
            }

            if (statsText != null)
            {
                statsText.text =
                    "Sigils recovered: " + GameSession.SigilsTotal + "\n" +
                    "Guards silenced: " + GameSession.Takedowns + "\n" +
                    "Score: " + GameSession.Score + "\n" +
                    "Run time: " + GameSession.RunTime.ToString("0.0") + "s";
            }

            bool showNext = winScreen && GameSession.HasNextLevel;
            if (nextButton != null) nextButton.gameObject.SetActive(showNext);
        }

        public void OnNextClicked()
        {
            GameSession.LevelIndex++;
            SceneFlow.Load(GameSession.CurrentLevelScene);
        }

        public void OnReplayClicked()
        {
            GameSession.ResetRun();
            SceneFlow.Load(GameConfig.Level1);
        }

        public void OnMenuClicked()
        {
            SceneFlow.Load(GameConfig.MainMenu);
        }
    }
}
