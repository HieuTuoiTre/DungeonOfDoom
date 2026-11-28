using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Linear 2D projectile that damages IDamageable targets and destroys itself on valid impact.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public class Projectile : MonoBehaviour
    {
        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;

        private Vector2 _direction;
        private int _damage;
        private DamageType _damageType;
        private bool _hasImpacted;

        private int _playerLayer;
        private int _groundLayer;
        private int _enemyLayer;
        private int _destructibleLayer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();

            _playerLayer = LayerMask.NameToLayer("Player");
            _groundLayer = LayerMask.NameToLayer("Ground");
            _enemyLayer = LayerMask.NameToLayer("Enemy");
            _destructibleLayer = LayerMask.NameToLayer("Destructible");
        }

        public void Initialize(Vector2 direction, float speed, int damage, float lifetime, DamageType damageType, Color tint)
        {
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            _damage = damage;
            _damageType = damageType;
            _hasImpacted = false;

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            _rb.gravityScale = 0f;
            _rb.linearVelocity = _direction * speed;

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = tint;
            }

            Destroy(gameObject, Mathf.Max(0.05f, lifetime));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hasImpacted)
            {
                return;
            }

            int hitLayer = other.gameObject.layer;
            if (hitLayer == _playerLayer)
            {
                return;
            }

            var damageable = other.GetComponent<IDamageable>() ?? other.GetComponentInParent<IDamageable>();
            if (other.isTrigger && damageable == null)
            {
                return;
            }

            if (damageable != null)
            {
                damageable.TakeDamage(_damage, _direction * 4f, _damageType);
                SpawnImpactVfx();
                _hasImpacted = true;
                Destroy(gameObject);
                return;
            }

            if (hitLayer == _groundLayer || hitLayer == _enemyLayer || hitLayer == _destructibleLayer)
            {
                SpawnImpactVfx();
                _hasImpacted = true;
                Destroy(gameObject);
            }
        }

        private void SpawnImpactVfx()
        {
            Color col = _spriteRenderer != null ? _spriteRenderer.color : Color.yellow;
            SimpleVfxSpawner.SpawnBurst(transform.position, col, 6, 3.5f, 0.12f, 0.22f);
        }
    }
}
