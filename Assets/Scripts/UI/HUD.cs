using UnityEngine;
using UnityEngine.UI;

namespace Duskblade
{
    /// <summary>
    /// In-game HUD: hearts, sigil counter, objective line, floating message.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        public static HUD Instance { get; private set; }

        [Header("Sprites")]
        public Sprite heartFull;
        public Sprite heartEmpty;

        [Header("Widgets")]
        public Image[] hearts;
        public Text sigilText;
        public Text objectiveText;
        public Text levelText;
        public Text toastText;
        public Image keyIcon;

        [Header("Hit feedback")]
        public Image damageFlash;

        float toastTimer;
        float flashAlpha;

        void Awake()
        {
            Instance = this;
            if (toastText != null) toastText.text = "";
            if (keyIcon != null) keyIcon.enabled = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.unscaledDeltaTime;
                if (toastTimer <= 0f && toastText != null) toastText.text = "";
            }

            if (damageFlash != null && flashAlpha > 0f)
            {
                flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * 1.7f);
                Color flashColor = damageFlash.color;
                flashColor.a = flashAlpha;
                damageFlash.color = flashColor;
            }
        }

        /// <summary>Big red flash over the screen whenever the assassin is hit.</summary>
        public void FlashHit()
        {
            flashAlpha = 0.5f;
            if (damageFlash != null)
            {
                Color flashColor = damageFlash.color;
                flashColor.a = flashAlpha;
                damageFlash.color = flashColor;
            }
            ShowToast("HIT   -1 heart", 1.1f);
        }

        public void SetHearts(int current, int max)
        {
            if (hearts == null) return;
            for (int i = 0; i < hearts.Length; i++)
            {
                if (hearts[i] == null) continue;
                bool used = i < max;
                hearts[i].enabled = used;
                if (used) hearts[i].sprite = i < current ? heartFull : heartEmpty;
            }
        }

        public void SetSigils(int collected, int total)
        {
            if (sigilText != null) sigilText.text = collected + " / " + total;
        }

        public void SetLevel(int number, int total)
        {
            if (levelText != null) levelText.text = "LEVEL " + number + " / " + total;
        }

        public void SetObjective(string text)
        {
            if (objectiveText != null) objectiveText.text = text;
        }

        public void SetKey(bool hasKey)
        {
            if (keyIcon != null) keyIcon.enabled = hasKey;
        }

        public void ShowToast(string message, float seconds)
        {
            if (toastText == null) return;
            toastText.text = message;
            toastTimer = seconds;
        }
    }
}
