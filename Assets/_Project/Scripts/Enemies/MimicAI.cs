using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Chest-disguised Mimic that stays still until the player approaches or attacks, then ambushes.
    /// </summary>
    public class MimicAI : EnemyBase
    {
        [SerializeField] private float wakeRange = 4.2f;
        [SerializeField] private float wallCheckDistance = 0.50f;
        [SerializeField] private float ledgeCheckForward = 0.45f;
        [SerializeField] private float ledgeCheckDepth = 0.9f;
        [SerializeField] private Animator mimicAnimator;

        private static readonly int IsAwakeHash = Animator.StringToHash("IsAwake");

        public bool IsAwake { get; private set; }
        private int _facing = -1;

        protected override void Awake()
        {
            base.Awake();
            if (mimicAnimator == null)
            {
                mimicAnimator = GetComponentInChildren<Animator>();
            }
        }

        private void FixedUpdate()
        {
            if (!IsAwake)
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                if (PlayerTransform != null && Vector2.Distance(PlayerTransform.position, transform.position) <= wakeRange)
                {
                    WakeUp();
                }
                return;
            }

            if (stats == null || StunTimer > 0f)
            {
                return;
            }

            if (PlayerTransform != null)
            {
                float dx = PlayerTransform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.2f)
                {
                    _facing = dx > 0f ? 1 : -1;
                }
            }

            if (IsWallAhead(_facing) || !HasGroundAhead(_facing))
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                UpdateFacing();
                return;
            }

            float speed = stats.moveSpeed * stats.chaseSpeedMultiplier;
            Rb.linearVelocity = new Vector2(_facing * speed, Rb.linearVelocity.y);
            UpdateFacing();
        }

        public void WakeUp()
        {
            if (IsAwake)
            {
                return;
            }

            IsAwake = true;
            if (mimicAnimator != null)
            {
                mimicAnimator.SetBool(IsAwakeHash, true);
            }
            SimpleVfxSpawner.SpawnBurst(transform.position, new Color(1f, 0.72f, 0.25f, 1f), 10, 4.2f, 0.16f, 0.35f);
        }

        public override void TakeDamage(int amount, Vector2 knockback, DamageType type = DamageType.Standard)
        {
            if (!IsAwake)
            {
                WakeUp();
            }
            base.TakeDamage(amount, knockback, type);
        }

        private bool IsWallAhead(int dir)
        {
            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.05f;
            return Physics2D.Raycast(origin, Vector2.right * dir, wallCheckDistance, groundLayer).collider != null;
        }

        private bool HasGroundAhead(int dir)
        {
            Vector2 origin = (Vector2)transform.position + new Vector2(dir * ledgeCheckForward, 0f);
            return Physics2D.Raycast(origin, Vector2.down, ledgeCheckDepth, groundLayer).collider != null;
        }

        private void UpdateFacing()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = _facing < 0;
            }
        }
    }
}
