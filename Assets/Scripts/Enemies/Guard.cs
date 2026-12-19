using System.Collections;
using UnityEngine;

namespace Duskblade
{
    /// <summary>
    /// Temple guard. Patrols a stretch of floor, watches with a vision cone,
    /// builds suspicion, chases and attacks when alerted, and can be silenced
    /// with a takedown from behind or a thrown dagger.
    /// </summary>
    public class Guard : MonoBehaviour
    {
        public enum GuardState { Patrol, Suspicious, Alert, Search, Dead }

        [Header("Patrol")]
        public float patrolRange = 3f;
        public float patrolSpeed = 1.4f;
        public int startFacing = 1;

        [Header("Vision")]
        public float viewDistance = 6.5f;
        public float viewAngle = 56f;
        public float detectRate = 1.15f;
        public float forgetRate = 0.6f;
        public Transform eye;

        [Header("Chase")]
        public float chaseSpeed = 3f;
        public float attackRange = 1.15f;
        public int attackDamage = 1;
        public float attackCooldown = 1.3f;
        public float alertMemory = 6f;

        [Header("Visuals")]
        public Animator animator;
        public SpriteRenderer spriteRenderer;
        public VisionCone visionCone;
        public GameObject takedownPrompt;
        public GameObject deathEffect;
        public ParticleSystem alertParticles;

        public GuardState State { get; private set; }
        public float Suspicion { get; private set; }
        public bool IsDead { get { return State == GuardState.Dead; } }
        public bool IsUnaware { get { return State == GuardState.Patrol || State == GuardState.Suspicious; } }

        Rigidbody2D rb;
        PlayerStealth player;
        PlayerHealth playerHealth;
        float startX;
        int facing = 1;
        float attackTimer;
        float alertTimer;
        float flipCooldown;
        float searchTimer;
        float searchTargetX;
        bool wasSeeing;
        int coneState = -1;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            startX = transform.position.x;
            facing = startFacing >= 0 ? 1 : -1;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (visionCone == null) visionCone = GetComponentInChildren<VisionCone>();
        }

        void Start()
        {
            player = FindObjectOfType<PlayerStealth>();
            if (player != null) playerHealth = player.GetComponent<PlayerHealth>();

            if (visionCone != null)
            {
                visionCone.Configure(viewDistance, viewAngle);
                visionCone.SetFacing(facing);
                visionCone.SetState(0);
            }
            if (takedownPrompt != null) takedownPrompt.SetActive(false);
        }

        void Update()
        {
            if (State == GuardState.Dead) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

            float dt = Time.deltaTime;
            attackTimer -= dt;
            if (flipCooldown > 0f) flipCooldown -= dt;

            UpdateVision(dt);
            UpdateTakedownPrompt();
            UpdateAnimator();
        }

        void FixedUpdate()
        {
            if (rb == null) return;

            if (State == GuardState.Dead)
            {
                rb.velocity = new Vector2(0f, rb.velocity.y);
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                rb.velocity = new Vector2(0f, rb.velocity.y);
                return;
            }

            float vx = 0f;

            if (State == GuardState.Patrol)
            {
                if (patrolRange > 0.01f)
                {
                    if (transform.position.x <= startX - patrolRange + 0.05f) TryFlip(1);
                    else if (transform.position.x >= startX + patrolRange - 0.05f) TryFlip(-1);

                    if (HasGroundAhead(facing) && !HasWallAhead(facing)) vx = facing * patrolSpeed;
                    else TryFlip(-facing);
                }
            }
            else if (State == GuardState.Alert || State == GuardState.Search)
            {
                float targetX = transform.position.x;
                if (State == GuardState.Alert && player != null) targetX = player.transform.position.x;
                else if (State == GuardState.Search) targetX = searchTargetX;

                float dx = targetX - transform.position.x;
                if (Mathf.Abs(dx) > 0.25f)
                {
                    int dir = dx > 0f ? 1 : -1;
                    facing = dir;
                    if (HasGroundAhead(dir) && !HasWallAhead(dir)) vx = dir * chaseSpeed;
                }

                if (State == GuardState.Alert && player != null)
                {
                    float dist = Vector2.Distance(transform.position, player.transform.position);
                    if (dist <= attackRange && attackTimer <= 0f) Attack();
                }
            }

            rb.velocity = new Vector2(vx, rb.velocity.y);
            UpdateFacing();
        }

        // ------------------------------------------------------------ vision
        void UpdateVision(float dt)
        {
            bool sees = CanSeePlayer();

            if (sees)
            {
                Suspicion += detectRate * dt * (player != null && player.IsCrouching ? 0.9f : 1f);
                if (!wasSeeing && Suspicion < 0.35f && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx(GameConfig.Res.Suspicious, 0.55f);
                }
            }
            else
            {
                Suspicion -= forgetRate * dt;
            }

            Suspicion = Mathf.Clamp01(Suspicion);
            wasSeeing = sees;

            if (Suspicion >= 1f)
            {
                if (State != GuardState.Alert) EnterAlert();
                alertTimer = alertMemory;
            }
            else if (State == GuardState.Alert)
            {
                alertTimer -= dt;
                if (alertTimer <= 0f)
                {
                    State = GuardState.Search;
                    searchTimer = 3.5f;
                    searchTargetX = transform.position.x;
                }
            }
            else if (State == GuardState.Search)
            {
                searchTimer -= dt;
                if (searchTimer <= 0f)
                {
                    State = GuardState.Patrol;
                    Suspicion = 0f;
                }
            }
            else if (Suspicion > 0.2f && State == GuardState.Patrol)
            {
                State = GuardState.Suspicious;
            }
            else if (Suspicion <= 0.02f && State == GuardState.Suspicious)
            {
                State = GuardState.Patrol;
            }

            UpdateConeState();
        }

        bool CanSeePlayer()
        {
            if (player == null) return false;
            if (playerHealth != null && playerHealth.IsDead) return false;

            Vector2 eyePos = eye != null ? (Vector2)eye.position : (Vector2)transform.position + new Vector2(0f, 0.9f);
            Vector2 target = (Vector2)player.transform.position + new Vector2(0f, 0.4f);
            Vector2 to = target - eyePos;
            float dist = to.magnitude;
            if (dist < 0.01f) return true;

            float range = viewDistance * player.DetectionRangeScale;
            if (dist > range) return false;

            Vector2 dir = to / dist;
            if (Vector2.Angle(GetFacingVector(), dir) > viewAngle * 0.5f) return false;

            RaycastHit2D[] hits = Physics2D.RaycastAll(eyePos, dir, dist);
            float best = float.MaxValue;
            Collider2D closest = null;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i].collider;
                if (c == null || c.isTrigger) continue;
                if (c.gameObject == gameObject) continue;
                if (c.transform.IsChildOf(transform)) continue;
                if (hits[i].distance < best)
                {
                    best = hits[i].distance;
                    closest = c;
                }
            }

            return closest != null && closest.GetComponentInParent<PlayerStealth>() != null;
        }

        Vector2 GetFacingVector()
        {
            return new Vector2(facing, 0f);
        }

        void UpdateConeState()
        {
            if (visionCone == null) return;
            int s = 0;
            if (State == GuardState.Alert) s = 2;
            else if (State == GuardState.Suspicious || State == GuardState.Search || Suspicion > 0.15f) s = 1;
            if (s == coneState) return;
            coneState = s;
            visionCone.SetState(s);
        }

        // ------------------------------------------------------------ movement helpers
        void TryFlip(int dir)
        {
            if (flipCooldown > 0f) return;
            facing = dir;
            flipCooldown = 0.4f;
        }

        bool HasGroundAhead(int dir)
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(dir * 0.5f, 0.15f);
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, 1.3f);
            if (hit.collider == null) return false;
            if (hit.collider.isTrigger) return false;
            if (hit.collider.gameObject == gameObject) return false;
            if (hit.collider.GetComponentInParent<Guard>() != null) return false;
            return true;
        }

        bool HasWallAhead(int dir)
        {
            // Start the ray outside our own collider so we never detect ourselves.
            Vector2 origin = (Vector2)transform.position + new Vector2(dir * 0.4f, 0.4f);
            RaycastHit2D hit = Physics2D.Raycast(origin, new Vector2(dir, 0f), 0.5f);
            if (hit.collider == null) return false;
            if (hit.collider.isTrigger) return false;
            if (hit.collider.gameObject == gameObject) return false;
            if (hit.collider.transform.IsChildOf(transform)) return false;
            // The player is not a wall: otherwise the guard freezes just out of attack range.
            if (hit.collider.GetComponentInParent<PlayerStealth>() != null) return false;
            return true;
        }

        void UpdateFacing()
        {
            if (spriteRenderer != null) spriteRenderer.flipX = facing < 0;
            if (visionCone != null) visionCone.SetFacing(facing);
        }

        void UpdateAnimator()
        {
            if (animator == null) return;
            animator.SetFloat("Speed", Mathf.Abs(rb != null ? rb.velocity.x : 0f));
            animator.SetBool("Alert", State == GuardState.Alert);
        }

        void Attack()
        {
            attackTimer = attackCooldown;
            if (playerHealth != null) playerHealth.TakeDamage(attackDamage, transform.position);
            if (animator != null) animator.SetTrigger("Attack");
        }

        void EnterAlert()
        {
            State = GuardState.Alert;
            Suspicion = 1f;
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Alert);
            if (alertParticles != null) alertParticles.Play();
            if (HUD.Instance != null) HUD.Instance.ShowToast("Spotted!", 1.2f);
        }

        // ------------------------------------------------------------ takedowns
        void UpdateTakedownPrompt()
        {
            if (takedownPrompt == null) return;

            bool show = false;
            if (player != null && IsUnaware)
            {
                Vector2 delta = (Vector2)player.transform.position - (Vector2)transform.position;
                if (delta.magnitude <= 1.7f && Vector2.Dot(GetFacingVector(), delta.normalized) < 0.15f) show = true;
            }

            if (takedownPrompt.activeSelf != show) takedownPrompt.SetActive(show);
        }

        public bool CanBeTakenDown(Vector2 from)
        {
            if (State == GuardState.Dead) return false;
            if (!IsUnaware) return false;

            Vector2 delta = from - (Vector2)transform.position;
            if (delta.magnitude > 1.7f) return false;
            if (delta.sqrMagnitude < 0.0001f) return true;
            return Vector2.Dot(GetFacingVector(), delta.normalized) < 0.15f;
        }

        public void Takedown()
        {
            if (State == GuardState.Dead) return;
            GameSession.Score += 100;
            GameSession.Takedowns++;
            Die();
        }

        public void KillByDagger()
        {
            if (State == GuardState.Dead) return;
            GameSession.Score += 75;
            GameSession.Takedowns++;
            Die();
        }

        void Die()
        {
            State = GuardState.Dead;
            Suspicion = 0f;

            if (takedownPrompt != null) takedownPrompt.SetActive(false);
            if (visionCone != null) visionCone.gameObject.SetActive(false);

            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            if (rb != null)
            {
                rb.velocity = Vector2.zero;
                rb.bodyType = RigidbodyType2D.Static;
            }

            if (deathEffect != null) Instantiate(deathEffect, transform.position, Quaternion.identity);

            StartCoroutine(FadeOut());
        }

        IEnumerator FadeOut()
        {
            float t = 0f;
            Color c = spriteRenderer != null ? spriteRenderer.color : Color.white;
            while (t < 0.45f)
            {
                t += Time.deltaTime;
                if (spriteRenderer != null)
                {
                    c.a = Mathf.Lerp(1f, 0f, t / 0.45f);
                    spriteRenderer.color = c;
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
