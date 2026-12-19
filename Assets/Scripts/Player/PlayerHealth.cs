using System.Collections;
using UnityEngine;

namespace Duskblade
{
    /// <summary>Hearts, damage, invulnerability window and death.</summary>
    public class PlayerHealth : MonoBehaviour
    {
        public int maxHearts = 3;
        public int hearts = 3;
        public float invulnerabilityTime = 1.4f;
        public float knockbackForce = 7f;

        [Header("Visuals")]
        public SpriteRenderer spriteRenderer;
        public ParticleSystem hurtParticles;
        public PlayerController controller;
        public float hitTintTime = 0.16f;

        public bool IsDead { get; private set; }
        public bool IsInvulnerable { get { return invulnerabilityTimer > 0f; } }

        float invulnerabilityTimer;
        Coroutine blinkRoutine;
        Coroutine tintRoutine;
        CameraFollow cameraFollow;
        Color baseColor = Color.white;

        void Awake()
        {
            if (controller == null) controller = GetComponent<PlayerController>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null) baseColor = spriteRenderer.color;
            cameraFollow = FindObjectOfType<CameraFollow>();
            hearts = maxHearts;
        }

        void Start()
        {
            ReportToHud();
        }

        void Update()
        {
            if (invulnerabilityTimer > 0f) invulnerabilityTimer -= Time.deltaTime;
        }

        public void TakeDamage(int amount, Vector2 fromPosition)
        {
            if (IsDead || IsInvulnerable) return;

            hearts -= amount;
            invulnerabilityTimer = invulnerabilityTime;
            hearts = Mathf.Max(hearts, 0);

            if (controller != null)
            {
                controller.Knockback(fromPosition, knockbackForce);
                controller.PlayHurtAnimation();
            }

            if (hurtParticles != null) hurtParticles.Play();
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Hurt);

            // Unmistakable feedback: red screen flash, camera shake, red tint, HUD line.
            if (HUD.Instance != null) HUD.Instance.FlashHit();
            if (cameraFollow != null) cameraFollow.Shake(0.3f, 0.38f);
            if (spriteRenderer != null)
            {
                if (tintRoutine != null) StopCoroutine(tintRoutine);
                tintRoutine = StartCoroutine(TintRoutine());
            }

            ReportToHud();

            if (hearts <= 0)
            {
                Die();
            }
            else if (blinkRoutine == null)
            {
                blinkRoutine = StartCoroutine(BlinkRoutine());
            }
        }

        public void Heal(int amount)
        {
            hearts = Mathf.Min(maxHearts, hearts + amount);
            ReportToHud();
        }

        void ReportToHud()
        {
            if (HUD.Instance != null) HUD.Instance.SetHearts(hearts, maxHearts);
        }

        IEnumerator TintRoutine()
        {
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.35f, 0.35f, 1f);
            yield return new WaitForSecondsRealtime(hitTintTime);
            if (spriteRenderer != null) spriteRenderer.color = baseColor;
            tintRoutine = null;
        }

        IEnumerator BlinkRoutine()
        {
            while (invulnerabilityTimer > 0f && !IsDead)
            {
                if (spriteRenderer != null) spriteRenderer.enabled = !spriteRenderer.enabled;
                yield return new WaitForSeconds(0.09f);
            }
            if (spriteRenderer != null) spriteRenderer.enabled = true;
            blinkRoutine = null;
        }

        void Die()
        {
            IsDead = true;
            if (controller != null) controller.LockInput(true);
            if (GameManager.Instance != null) GameManager.Instance.GameOver();
        }
    }
}
