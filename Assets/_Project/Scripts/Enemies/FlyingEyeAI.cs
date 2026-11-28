using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Hovering aerial enemy that bobs in place and swoops toward the player within detection range.
    /// </summary>
    public class FlyingEyeAI : EnemyBase
    {
        [SerializeField] private float hoverBobAmplitude = 0.35f;
        [SerializeField] private float hoverBobFrequency = 2.6f;

        private Vector2 _homePosition;
        private int _patrolDir = -1;
        private float _patrolTimer = 2.2f;

        protected override void Awake()
        {
            base.Awake();
            Rb.gravityScale = 0f;
        }

        protected override void Start()
        {
            base.Start();
            _homePosition = transform.position;
        }

        private void FixedUpdate()
        {
            if (stats == null || StunTimer > 0f)
            {
                return;
            }

            Vector2 velocity;
            if (PlayerTransform != null)
            {
                Vector2 delta = (Vector2)PlayerTransform.position - (Vector2)transform.position;
                if (delta.magnitude <= stats.detectionRange)
                {
                    velocity = delta.normalized * (stats.moveSpeed * stats.chaseSpeedMultiplier);
                    ApplyMovement(velocity);
                    return;
                }
            }

            _patrolTimer -= Time.fixedDeltaTime;
            if (_patrolTimer <= 0f)
            {
                _patrolDir = -_patrolDir;
                _patrolTimer = 2.4f;
            }

            float targetY = _homePosition.y + Mathf.Sin(Time.time * hoverBobFrequency) * hoverBobAmplitude;
            float vy = (targetY - transform.position.y) * 3f;
            velocity = new Vector2(_patrolDir * stats.moveSpeed * 0.75f, vy);
            ApplyMovement(velocity);
        }

        public override void TakeDamage(int amount, Vector2 knockback, DamageType type = DamageType.Standard)
        {
            base.TakeDamage(amount, knockback, type);
            Rb.gravityScale = 0f;
            Rb.linearVelocity = knockback * 0.85f;
        }

        private void ApplyMovement(Vector2 velocity)
        {
            Rb.linearVelocity = velocity;
            if (spriteRenderer != null && Mathf.Abs(velocity.x) > 0.05f)
            {
                spriteRenderer.flipX = velocity.x < 0f;
            }
        }
    }
}
