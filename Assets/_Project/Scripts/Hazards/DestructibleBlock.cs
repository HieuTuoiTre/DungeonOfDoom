using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Cracked dungeon obstacle that can be shattered by player weapons (faster with Explosive rounds).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DestructibleBlock : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 3;
        [SerializeField] private int explosiveDamageBonus = 2;
        [SerializeField] private int scoreValue = 50;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private int _currentHealth;
        private float _flashTimer;
        private bool _destroyed;

        private void Awake()
        {
            _currentHealth = maxHealth;
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f)
                {
                    ApplyDamageTint();
                }
            }
        }

        public void TakeDamage(int amount, Vector2 knockback, DamageType type = DamageType.Standard)
        {
            if (_destroyed)
            {
                return;
            }

            int totalDamage = Mathf.Max(1, amount);
            if (type == DamageType.Explosive)
            {
                totalDamage += explosiveDamageBonus;
            }

            _currentHealth -= totalDamage;
            _flashTimer = 0.09f;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.7f, 0.45f, 1f);
            }

            if (_currentHealth <= 0)
            {
                _destroyed = true;
                SimpleVfxSpawner.SpawnBurst(transform.position, new Color(0.75f, 0.65f, 0.58f, 1f), 14, 5.2f, 0.2f, 0.45f);
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.AddScore(scoreValue);
                }
                Destroy(gameObject);
            }
            else
            {
                SimpleVfxSpawner.SpawnBurst(transform.position, new Color(0.85f, 0.72f, 0.55f, 1f), 5, 3.2f, 0.12f, 0.25f);
            }
        }

        private void ApplyDamageTint()
        {
            if (spriteRenderer == null || maxHealth <= 0)
            {
                return;
            }

            float ratio = Mathf.Clamp01((float)_currentHealth / maxHealth);
            spriteRenderer.color = Color.Lerp(new Color(0.55f, 0.42f, 0.42f, 1f), Color.white, ratio);
        }
    }
}
