using UnityEngine;

namespace Duskblade
{
    /// <summary>Throwing daggers and silent takedowns from behind.</summary>
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Dagger")]
        public GameObject daggerPrefab;
        public Transform projectileHolder;
        public ParticleSystem fireEffect;
        public float throwCooldown = 0.45f;

        [Header("Takedown")]
        public float takedownRange = 1.6f;

        [Header("Refs")]
        public PlayerController controller;
        public ParticleSystem takedownParticles;

        float cooldown;

        void Awake()
        {
            if (controller == null) controller = GetComponent<PlayerController>();
        }

        void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
            if (controller == null) return;

            cooldown -= Time.deltaTime;

            if (Input.GetKeyDown(KeyCode.E)) TryTakedown();

            bool throwPressed = Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.F)
                                || Input.GetKeyDown(KeyCode.Space);
            if (throwPressed && cooldown <= 0f) ThrowDagger();
        }

        void ThrowDagger()
        {
            if (daggerPrefab == null)
            {
                Debug.LogWarning("[Duskblade] Player has no dagger prefab assigned.");
                return;
            }

            cooldown = throwCooldown;

            Vector3 local = projectileHolder != null ? projectileHolder.localPosition : new Vector3(0.45f, 0.05f, 0f);
            Vector3 spawn = transform.position + new Vector3(Mathf.Abs(local.x) * controller.Facing, local.y, 0f);

            // Spawned under the holder so it shows up there in the Hierarchy, then released by Launch().
            GameObject go = Instantiate(daggerPrefab, spawn, Quaternion.identity);
            if (projectileHolder != null) go.transform.SetParent(projectileHolder, true);

            Dagger dagger = go.GetComponent<Dagger>();
            if (dagger != null) dagger.Launch(new Vector2(controller.Facing, 0f));

            if (fireEffect != null) fireEffect.Play();

            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Throw, 0.7f);
        }

        void TryTakedown()
        {
            Guard[] guards = FindObjectsOfType<Guard>();
            Guard best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < guards.Length; i++)
            {
                Guard g = guards[i];
                if (g == null) continue;
                if (!g.CanBeTakenDown(transform.position)) continue;

                float d = Vector2.Distance(transform.position, g.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = g;
                }
            }

            if (best == null) return;

            controller.PlayTakedownAnimation();
            best.Takedown();
            if (takedownParticles != null) takedownParticles.Play();
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Takedown);
            if (HUD.Instance != null) HUD.Instance.ShowToast("Silent takedown  +100", 1.6f);
        }
    }
}
