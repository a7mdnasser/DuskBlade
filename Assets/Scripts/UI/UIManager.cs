using UnityEngine;

namespace Duskblade
{
    /// <summary>
    /// Owns every screen in the game: the HUD, the pause menu and the end screens.
    /// GameManager talks to this instead of touching the UI objects itself.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Screens")]
        public HUD hud;
        public PauseMenuUI pauseMenu;
        public EndScreenUI endScreen;
        public ScreenFader fader;

        void Awake()
        {
            Instance = this;
            if (hud == null) hud = FindObjectOfType<HUD>();
            if (pauseMenu == null) pauseMenu = FindObjectOfType<PauseMenuUI>();
            if (endScreen == null) endScreen = FindObjectOfType<EndScreenUI>();
            if (fader == null) fader = FindObjectOfType<ScreenFader>();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---- screens
        public void ShowPause() { if (pauseMenu != null) pauseMenu.Show(); }
        public void HidePause() { if (pauseMenu != null) pauseMenu.Hide(); }

        // ---- HUD
        public void SetHearts(int current, int max) { if (hud != null) hud.SetHearts(current, max); }
        public void SetSigils(int collected, int total) { if (hud != null) hud.SetSigils(collected, total); }
        public void SetLevel(int number, int total) { if (hud != null) hud.SetLevel(number, total); }
        public void SetObjective(string text) { if (hud != null) hud.SetObjective(text); }
        public void SetKey(bool hasKey) { if (hud != null) hud.SetKey(hasKey); }
        public void Toast(string message, float seconds) { if (hud != null) hud.ShowToast(message, seconds); }
        public void FlashHit() { if (hud != null) hud.FlashHit(); }
    }
}
