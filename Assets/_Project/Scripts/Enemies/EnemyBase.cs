using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Shared enemy health, hit-flash, knockback stun, contact damage, and score reward logic.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        [SerializeField] protected EnemyStats stats;
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected LayerMask groundLayer;

        protected Rigidbody2D Rb;
        protected Collider2D Col;
        protected Transform PlayerTransform;
        private EnemyAnimatorDriver _animatorDriver;

        private int _currentHealth;
        private float _hitFlashTimer;
        protected float StunTimer;
        private bool _isDead;

        public int CurrentHealth => _currentHealth;
        public int MaxHealth => stats != null ? stats.maxHealth : 1;
        protected bool IsDead
        {
            get => _isDead;
            set => _isDead = value;
        }
        protected virtual Color BaseSpriteColor => Color.white;

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            Col = GetComponent<Collider2D>();
            _animatorDriver = GetComponent<EnemyAnimatorDriver>();
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
        }

        protected virtual void Start()
        {
            _currentHealth = stats != null ? stats.maxHealth : 3;
            var player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                PlayerTransform = player.transform;
            }
        }

        protected virtual void Update()
        {
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f && spriteRenderer != null)
                {
                    spriteRenderer.color = BaseSpriteColor;
                }
            }

            if (StunTimer > 0f)
            {
                StunTimer = Mathf.Max(0f, StunTimer - Time.deltaTime);
            }
        }

        public virtual void TakeDamage(int amount, Vector2 knockback, DamageType type = DamageType.Standard)
        {
            if (_isDead)
            {
                return;
            }

            _currentHealth -= Mathf.Max(1, amount);
            _hitFlashTimer = 0.12f;
            StunTimer = 0.16f;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.35f, 0.35f, 1f);
            }
            if (_animatorDriver != null)
            {
                _animatorDriver.TriggerHurt();
            }
            AudioHook.RaiseEnemyHit();

            Rb.linearVelocity = new Vector2(knockback.x, Mathf.Max(2.5f, knockback.y * 0.5f));

            if (_currentHealth <= 0)
            {
                Die();
            }
        }

        protected virtual void Die()
        {
            if (_isDead)
            {
                return;
            }

            _isDead = true;
            AudioHook.RaiseEnemyDefeated();
            SimpleVfxSpawner.SpawnBurst(transform.position, new Color(0.95f, 0.35f, 0.35f, 1f), 14, 4.8f, 0.18f, 0.4f);
            if (ScoreManager.Instance != null && stats != null)
            {
                ScoreManager.Instance.AddScore(stats.scoreValue);
            }

            Destroy(gameObject);
        }

        protected virtual void OnCollisionStay2D(Collision2D collision)
        {
            if (_isDead || !collision.gameObject.CompareTag("Player"))
            {
                return;
            }

            var damageable = collision.gameObject.GetComponent<IDamageable>();
            if (damageable == null)
            {
                return;
            }

            int dmg = stats != null ? stats.contactDamage : 1;
            float force = stats != null ? stats.contactKnockback : 8f;
            float dirX = collision.transform.position.x >= transform.position.x ? 1f : -1f;
            damageable.TakeDamage(dmg, new Vector2(dirX * force, force * 0.65f), DamageType.Hazard);
        }
    }
}
