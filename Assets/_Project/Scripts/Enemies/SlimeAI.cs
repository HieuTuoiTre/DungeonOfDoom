using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Rhythmic hopping Slime enemy that squashes before leaping toward the player or patrolling.
    /// </summary>
    public class SlimeAI : EnemyBase
    {
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.65f, 0.12f);

        private float _hopTimer;
        private int _patrolDir = -1;
        private bool _isGrounded;

        protected override void Start()
        {
            base.Start();
            _hopTimer = stats != null ? stats.hopInterval * 0.5f : 0.6f;
        }

        private void FixedUpdate()
        {
            if (stats == null || StunTimer > 0f)
            {
                return;
            }

            Vector2 checkPos = new Vector2(Col.bounds.center.x, Col.bounds.min.y - 0.03f);
            _isGrounded = Physics2D.OverlapBox(checkPos, groundCheckSize, 0f, groundLayer) != null;

            if (_isGrounded)
            {
                if (Rb.linearVelocity.y <= 0.1f)
                {
                    Rb.linearVelocity = new Vector2(Mathf.MoveTowards(Rb.linearVelocity.x, 0f, 20f * Time.fixedDeltaTime), Rb.linearVelocity.y);
                }

                _hopTimer -= Time.fixedDeltaTime;
                if (_hopTimer <= 0.18f && _hopTimer > 0f)
                {
                    transform.localScale = new Vector3(1.2f, 0.78f, 1f);
                }
                else if (_hopTimer <= 0f)
                {
                    PerformHop();
                    _hopTimer = stats.hopInterval;
                    transform.localScale = Vector3.one;
                }
            }
            else
            {
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, 10f * Time.fixedDeltaTime);
            }
        }

        private void PerformHop()
        {
            int dir = _patrolDir;
            if (PlayerTransform != null)
            {
                Vector2 delta = PlayerTransform.position - transform.position;
                if (delta.magnitude <= stats.detectionRange && Mathf.Abs(delta.x) > 0.2f)
                {
                    dir = delta.x > 0f ? 1 : -1;
                }
                else
                {
                    _patrolDir = -_patrolDir;
                    dir = _patrolDir;
                }
            }
            else
            {
                _patrolDir = -_patrolDir;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = dir > 0;
            }

            Rb.linearVelocity = new Vector2(dir * stats.hopForceX, stats.hopForceY);
        }
    }
}
