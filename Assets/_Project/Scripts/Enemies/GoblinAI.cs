using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Fast, aggressive ground Goblin that patrols platforms and sprints toward nearby players.
    /// </summary>
    public class GoblinAI : EnemyBase
    {
        [SerializeField] private float wallCheckDistance = 0.48f;
        [SerializeField] private float ledgeCheckForward = 0.45f;
        [SerializeField] private float ledgeCheckDepth = 0.9f;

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
                if (Mathf.Abs(delta.x) <= stats.detectionRange && Mathf.Abs(delta.y) <= 3.0f && Mathf.Abs(delta.x) > 0.2f)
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
                spriteRenderer.flipX = _patrolDirection < 0;
            }
        }
    }
}
