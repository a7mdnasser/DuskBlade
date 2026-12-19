using UnityEngine;

namespace Duskblade
{
    /// <summary>Thrown dagger: travels straight, kills a guard, pops on walls.</summary>
    public class Dagger : MonoBehaviour
    {
        public float speed = 14f;
        public float lifetime = 2.5f;
        public GameObject impactEffect;

        Rigidbody2D rb;
        bool launched;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
            }
        }

        public void Launch(Vector2 direction)
        {
            // Leave the player's projectile holder so the dagger flies in world space.
            if (transform.parent != null) transform.SetParent(null, true);

            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = direction.normalized * speed;

            launched = true;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            Destroy(gameObject, lifetime);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!launched || other == null) return;
            if (other.GetComponentInParent<PlayerStealth>() != null) return;

            Guard guard = other.GetComponentInParent<Guard>();
            if (guard != null)
            {
                if (!guard.IsDead) guard.KillByDagger();
                SpawnImpact();
                Destroy(gameObject);
                return;
            }

            if (other.isTrigger) return;

            SpawnImpact();
            Destroy(gameObject);
        }

        void SpawnImpact()
        {
            if (impactEffect != null) Instantiate(impactEffect, transform.position, Quaternion.identity);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.DaggerHit, 0.7f);
        }
    }
}
