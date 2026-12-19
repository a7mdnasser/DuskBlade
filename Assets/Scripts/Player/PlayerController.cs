using UnityEngine;

namespace Duskblade
{
    /// <summary>
    /// Responsive 2D platforming controls for the assassin:
    /// run, variable-height jump, coyote time, jump buffering, crouch and wall climbing.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float moveSpeed = 5.4f;
        public float crouchSpeed = 2.6f;
        public float acceleration = 75f;
        public float airAcceleration = 45f;
        public float jumpForce = 13.5f;
        public float gravityScale = 3.6f;
        public float fallGravityScale = 5.4f;
        public float coyoteTime = 0.1f;
        public float jumpBufferTime = 0.12f;

        [Header("Climbing")]
        public float climbSpeed = 3.4f;
        public float climbJumpPush = 6.5f;
        public float wallReach = 0.34f;

        [Header("Checks")]
        public Transform groundCheck;
        public float groundRadius = 0.17f;

        [Header("Visuals")]
        public SpriteRenderer spriteRenderer;
        public Animator animator;
        public ParticleSystem dustParticles;

        [Header("Audio")]
        public AudioSource audioSource;
        public float stepInterval = 0.3f;

        public bool IsGrounded { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsClimbing { get; private set; }
        public int Facing { get { return facing; } }

        Rigidbody2D rb;
        float moveInput;
        float verticalInput;
        float coyoteCounter;
        float jumpBufferCounter;
        float stepTimer;
        int facing = 1;
        int wallSide;
        Collider2D climbWall;
        bool climbing;
        bool wasGrounded;
        bool jumpHeld;
        bool inputLocked;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = gravityScale;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        void Update()
        {
            bool paused = GameManager.Instance != null && GameManager.Instance.IsPaused;

            if (paused || inputLocked)
            {
                moveInput = 0f;
                verticalInput = 0f;
            }
            else
            {
                moveInput = Input.GetAxisRaw("Horizontal");
                verticalInput = Input.GetAxisRaw("Vertical");

                if (Mathf.Abs(moveInput) > 0.01f) facing = moveInput > 0f ? 1 : -1;

                // Jump is W / Up only. Space belongs to the dagger now.
                bool jumpPressed = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
                if (jumpPressed) jumpBufferCounter = jumpBufferTime;
                jumpHeld = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);

                bool crouchKey = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)
                                 || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
                IsCrouching = IsGrounded && !climbing && crouchKey;
            }

            jumpBufferCounter -= Time.deltaTime;
            UpdateClimbState(paused || inputLocked);
            UpdateVisuals();
        }

        void FixedUpdate()
        {
            IsGrounded = CheckGrounded();

            if (IsGrounded)
            {
                coyoteCounter = coyoteTime;
                rb.gravityScale = gravityScale;
            }
            else
            {
                coyoteCounter -= Time.fixedDeltaTime;
                rb.gravityScale = rb.velocity.y < 0f ? fallGravityScale : gravityScale;
            }

            if (!wasGrounded && IsGrounded) OnLanded();
            wasGrounded = IsGrounded;

            if (climbing)
            {
                rb.gravityScale = 0f;
                rb.velocity = new Vector2(0f, verticalInput * climbSpeed);
                return;
            }

            float targetSpeed = (IsCrouching ? crouchSpeed : moveSpeed) * moveInput;
            float accel = IsGrounded ? acceleration : airAcceleration;
            float vx = Mathf.MoveTowards(rb.velocity.x, targetSpeed, accel * Time.fixedDeltaTime);
            rb.velocity = new Vector2(vx, rb.velocity.y);

            if (jumpBufferCounter > 0f && coyoteCounter > 0f && !IsCrouching)
            {
                jumpBufferCounter = 0f;
                coyoteCounter = 0f;
                rb.velocity = new Vector2(rb.velocity.x, jumpForce);
                if (dustParticles != null) dustParticles.Play();
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Jump, 0.7f);
            }

            // Variable jump height: releasing the button early cuts the jump short.
            if (!jumpHeld && rb.velocity.y > 0f && !IsGrounded)
            {
                rb.velocity = new Vector2(rb.velocity.x, rb.velocity.y * 0.55f);
            }

            UpdateFootsteps();
        }

        void UpdateFootsteps()
        {
            if (!IsGrounded || Mathf.Abs(rb.velocity.x) < 0.6f) return;
            stepTimer -= Time.fixedDeltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = stepInterval;
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Step, IsCrouching ? 0.12f : 0.3f);
            }
        }

        void OnLanded()
        {
            if (dustParticles != null) dustParticles.Play();
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Land, 0.5f);
        }

        void UpdateClimbState(bool blocked)
        {
            if (blocked)
            {
                if (climbing) StopClimbing();
                return;
            }

            if (climbing)
            {
                int side = DetectClimbableWall();
                if (side == 0)
                {
                    bool pushingIn = Mathf.Abs(moveInput) > 0.1f && (moveInput > 0f ? 1 : -1) == wallSide;
                    if (pushingIn) MantleOverWall();
                    if (climbing) StopClimbing();
                    return;
                }

                wallSide = side;
                facing = side;

                if (jumpBufferCounter > 0f)
                {
                    jumpBufferCounter = 0f;
                    StopClimbing();
                    rb.velocity = new Vector2(-wallSide * climbJumpPush, jumpForce * 0.9f);
                    if (AudioManager.Instance != null) AudioManager.Instance.PlaySfx(GameConfig.Res.Jump, 0.6f);
                }
                return;
            }

            if (IsCrouching) return;

            int detected = DetectClimbableWall();
            if (detected == 0) return;

            bool pushingIntoWall = Mathf.Abs(moveInput) > 0.1f && (moveInput > 0f ? 1 : -1) == detected;
            bool wantsToClimb = Mathf.Abs(verticalInput) > 0.1f || !IsGrounded;

            if (pushingIntoWall && wantsToClimb)
            {
                climbing = true;
                wallSide = detected;
                facing = detected;
                IsClimbing = true;
                jumpBufferCounter = 0f;
                rb.velocity = new Vector2(0f, 0f);
            }
        }

        /// <summary>
        /// Top out onto a walkable surface next to the column. The old version always dropped
        /// the player onto the column itself, which is level with the ledge side but not with
        /// its top, so he could never get onto the ledge. Now the highest clear surface within
        /// reach of the column top wins, so a flush ledge is stepped onto directly.
        /// </summary>
        void MantleOverWall()
        {
            if (climbWall == null) return;

            Bounds bounds = climbWall.bounds;
            const float halfW = 0.30f;   // player capsule half width + margin
            const float halfH = 0.60f;   // player capsule half height + margin
            const float maxStep = 1.2f;  // how far up or down the landing surface may be

            float[] xs = { bounds.max.x + halfW + 0.05f, bounds.min.x - halfW - 0.05f, bounds.center.x };
            bool found = false;
            float bestFeet = 0f;
            Vector2 bestCenter = Vector2.zero;

            for (int i = 0; i < xs.Length; i++)
            {
                // RaycastAll, because the climbable column is now a trigger and must not be
                // mistaken for a floor: only solid geometry counts as a landing surface.
                RaycastHit2D[] hits = Physics2D.RaycastAll(new Vector2(xs[i], bounds.max.y + 1f), Vector2.down, 4f);

                float feet = bounds.max.y;
                float solid = float.MinValue;
                for (int h = 0; h < hits.Length; h++)
                {
                    Collider2D c = hits[h].collider;
                    if (c == null || c.isTrigger || c == climbWall) continue;
                    if (hits[h].point.y > solid) solid = hits[h].point.y;
                }
                if (solid > float.MinValue) feet = solid;

                if (Mathf.Abs(feet - bounds.max.y) > maxStep) continue;

                Vector2 center = new Vector2(xs[i], feet + halfH + 0.03f);
                if (MantleBlocked(center, halfW, halfH)) continue;

                if (!found || feet > bestFeet)
                {
                    found = true;
                    bestFeet = feet;
                    bestCenter = center;
                }
            }

            if (!found) return;   // nowhere to stand, just let go of the wall

            transform.position = new Vector3(bestCenter.x, bestCenter.y, transform.position.z);
            rb.velocity = Vector2.zero;
            climbing = false;
            IsClimbing = false;
            rb.gravityScale = gravityScale;
        }

        /// <summary>True when the player capsule would overlap solid geometry at that spot.</summary>
        bool MantleBlocked(Vector2 center, float halfW, float halfH)
        {
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, new Vector2(halfW * 2f, halfH * 2f), 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i];
                if (c == null || c.isTrigger) continue;
                if (c.transform == transform || c.transform.IsChildOf(transform)) continue;
                return true;
            }
            return false;
        }

        void StopClimbing()
        {
            climbing = false;
            IsClimbing = false;
            rb.gravityScale = gravityScale;
        }

        int DetectClimbableWall()
        {
            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? facing : -facing;
                Vector2 probe = (Vector2)transform.position + new Vector2(side * wallReach, 0.2f);
                Collider2D[] hits = Physics2D.OverlapCircleAll(probe, 0.22f);
                for (int h = 0; h < hits.Length; h++)
                {
                    if (hits[h] == null) continue;
                    if (hits[h].GetComponentInParent<ClimbableWall>() != null)
                    {
                        climbWall = hits[h];
                        return side;
                    }
                }
            }
            return 0;
        }

        bool CheckGrounded()
        {
            Vector2 origin = groundCheck != null
                ? (Vector2)groundCheck.position
                : (Vector2)transform.position + new Vector2(0f, -0.55f);

            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, groundRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i];
                if (c == null || c.isTrigger) continue;
                if (c.transform == transform || c.transform.IsChildOf(transform)) continue;
                if (c.GetComponentInParent<Guard>() != null) continue;
                return true;
            }
            return false;
        }

        void UpdateVisuals()
        {
            if (spriteRenderer != null) spriteRenderer.flipX = facing < 0;

            if (animator != null)
            {
                animator.SetFloat("Speed", Mathf.Abs(rb.velocity.x));
                animator.SetBool("Grounded", IsGrounded);
                animator.SetBool("Crouch", IsCrouching);
                animator.SetBool("Climbing", climbing);
                animator.SetFloat("VelocityY", rb.velocity.y);
            }
        }

        public void LockInput(bool locked)
        {
            inputLocked = locked;
            if (locked)
            {
                moveInput = 0f;
                rb.velocity = new Vector2(0f, rb.velocity.y);
            }
        }

        public void PlayHurtAnimation()
        {
            if (animator != null) animator.SetTrigger("Hurt");
        }

        public void PlayTakedownAnimation()
        {
            if (animator != null) animator.SetTrigger("Takedown");
        }

        public void Knockback(Vector2 fromPosition, float force)
        {
            float dir = transform.position.x >= fromPosition.x ? 1f : -1f;
            rb.velocity = new Vector2(dir * force, force * 0.7f);
        }
    }
}
