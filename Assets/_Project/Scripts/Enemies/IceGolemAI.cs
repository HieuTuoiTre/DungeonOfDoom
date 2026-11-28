using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Heavy, high-HP bruiser with strong knockback resistance.
    /// </summary>
    public class IceGolemAI : EnemyBase
    {
        [SerializeField] private float wallCheckDistance = 0.62f;
        [SerializeField] private float ledgeCheckForward = 0.55f;
        [SerializeField] private float ledgeCheckDepth = 1.0f;

        private int _patrolDirection = -1;

        private void FixedUpdate()
        {
            if (stats == null || StunTimer > 0f)
            {
                return;
            }

            bool chasing = false;
            if (PlayerTransform != null)
            {
                Vector2 delta = PlayerTransform.position - transform.position;
                if (Mathf.Abs(delta.x) <= stats.detectionRange && Mathf.Abs(delta.y) <= 2.5f && Mathf.Abs(delta.x) > 0.3f)
                {
                    _patrolDirection = delta.x > 0f ? 1 : -1;
                    chasing = true;
                }
            }

            if (IsWallAhead(_patrolDirection) || !HasGroundAhead(_patrolDirection))
            {
                if (chasing)
                {
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    UpdateFacing();
                    return;
                }
                _patrolDirection = -_patrolDirection;
            }

            float speed = stats.moveSpeed * (chasing ? stats.chaseSpeedMultiplier : 1f);
            Rb.linearVelocity = new Vector2(_patrolDirection * speed, Rb.linearVelocity.y);
            UpdateFacing();
        }

        public override void TakeDamage(int amount, Vector2 knockback, DamageType type = DamageType.Standard)
        {
            base.TakeDamage(amount, knockback * 0.35f, type);
            StunTimer = 0.08f;
        }

        private bool IsWallAhead(int dir)
        {
            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.1f;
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
                spriteRenderer.flipX = _patrolDirection < 0;
            }
        }
    }
}
