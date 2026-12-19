using UnityEngine;
using UnityEngine.UI;

namespace Duskblade
{
    /// <summary>
    /// Plays the UI click sound whenever the button on this object is pressed.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class UIButtonSfx : MonoBehaviour
    {
        void Awake()
        {
            Button button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(PlayClick);
        }

        void PlayClick()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Click);
        }
    }
}
