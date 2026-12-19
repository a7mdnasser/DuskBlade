using UnityEngine;

namespace Duskblade
{
    /// <summary>The level exit. Optionally locked until the gate key is found.</summary>
    public class ExitGate : MonoBehaviour
    {
        public bool requiresKey = false;
        public ParticleSystem openEffect;

        bool used;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (used || other == null) return;
            if (other.GetComponentInParent<PlayerStealth>() == null) return;

            if (requiresKey && !GameSession.HasKey)
            {
                if (HUD.Instance != null) HUD.Instance.ShowToast("Sealed. The gate key is somewhere in the sanctum.", 2.5f);
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Suspicious, 0.6f);
                return;
            }

            used = true;
            if (openEffect != null) openEffect.Play();
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.GateOpen);

            if (HUD.Instance != null) HUD.Instance.ShowToast("The way is open", 1.5f);
            if (GameManager.Instance != null) GameManager.Instance.LevelComplete();
        }
    }
}
