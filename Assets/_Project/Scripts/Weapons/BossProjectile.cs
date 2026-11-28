using System.Collections.Generic;
using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Hostile dark-magic projectile fired by the Shadow Lord boss.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
    public class BossProjectile : MonoBehaviour
    {
        private static readonly HashSet<BossProjectile> ActiveProjectiles = new HashSet<BossProjectile>();

        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;

        private Vector2 _direction;
        private int _damage;
        private bool _hasImpacted;

        private int _groundLayer;
        private int _enemyLayer;
        private int _hazardLayer;
        private int _destructibleLayer;
        private int _playerProjectileLayer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();

            _groundLayer = LayerMask.NameToLayer("Ground");
            _enemyLayer = LayerMask.NameToLayer("Enemy");
            _hazardLayer = LayerMask.NameToLayer("Hazard");
            _destructibleLayer = LayerMask.NameToLayer("Destructible");
            _playerProjectileLayer = LayerMask.NameToLayer("PlayerProjectile");
        }

        private void OnEnable()
        {
            ActiveProjectiles.Add(this);
        }

        private void OnDisable()
        {
            ActiveProjectiles.Remove(this);
        }

        public static void ClearAllActive()
        {
            if (ActiveProjectiles.Count == 0)
            {
                return;
            }

            var snapshot = new List<BossProjectile>(ActiveProjectiles);
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (snapshot[i] != null)
                {
                    Destroy(snapshot[i].gameObject);
                }
            }
            ActiveProjectiles.Clear();
        }

        public void Initialize(Vector2 direction, float speed, int damage, float lifetime, Color tint, float gravity = 0f)
        {
            _direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.left;
            _damage = Mathf.Max(1, damage);
            _hasImpacted = false;

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            _rb.gravityScale = gravity;
            _rb.linearVelocity = _direction * speed;

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = tint;
            }

            Destroy(gameObject, Mathf.Max(0.1f, lifetime));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hasImpacted)
            {
                return;
            }

            int hitLayer = other.gameObject.layer;
            if (hitLayer == _enemyLayer || hitLayer == _hazardLayer || hitLayer == _playerProjectileLayer)
            {
                return;
            }

            if (other.isTrigger && !other.CompareTag("Player"))
            {
                return;
            }

            if (other.CompareTag("Player"))
            {
                var damageable = other.GetComponent<IDamageable>() ?? other.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    float dirX = other.transform.position.x >= transform.position.x ? 1f : -1f;
                    damageable.TakeDamage(_damage, new Vector2(dirX * 7.5f, 5.5f), DamageType.Hazard);
                }

                SpawnImpactVfx();
                _hasImpacted = true;
                Destroy(gameObject);
                return;
            }

            if (hitLayer == _groundLayer || hitLayer == _destructibleLayer)
            {
                SpawnImpactVfx();
                _hasImpacted = true;
                Destroy(gameObject);
            }
        }

        private void SpawnImpactVfx()
        {
            Color col = _spriteRenderer != null ? _spriteRenderer.color : new Color(0.75f, 0.25f, 1f, 1f);
            SimpleVfxSpawner.SpawnBurst(transform.position, col, 8, 4.2f, 0.14f, 0.28f);
        }
    }
}
