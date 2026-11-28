using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Abyssal portal & claw strike using Bringer Of Death Spell animation; can act as visual transition or damaging hazard.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
    public class BossAbyssalSpell : MonoBehaviour
    {
        private static readonly HashSet<BossAbyssalSpell> ActiveSpells = new HashSet<BossAbyssalSpell>();

        [SerializeField] private BoxCollider2D hitCollider;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private float hitStartDelay = 0.52f;
        [SerializeField] private float hitActiveDuration = 0.42f;
        [SerializeField] private float totalLifetime = 1.62f;
        [SerializeField] private int damage = 1;

        private bool _dealDamage;
        private bool _canDamage;
        private bool _didHitPlayer;
        private Color _tint = Color.white;

        private void Awake()
        {
            if (hitCollider == null) hitCollider = GetComponent<BoxCollider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            ActiveSpells.Add(this);
        }

        private void OnDisable()
        {
            ActiveSpells.Remove(this);
        }

        public static void ClearAllActive()
        {
            if (ActiveSpells.Count == 0)
            {
                return;
            }

            var snapshot = new List<BossAbyssalSpell>(ActiveSpells);
            for (int i = 0; i < snapshot.Count; i++)
            {
                if (snapshot[i] != null)
                {
                    Destroy(snapshot[i].gameObject);
                }
            }
            ActiveSpells.Clear();
        }

        public void Configure(bool dealDamage, Color tint, float scale = 3.4f)
        {
            _dealDamage = dealDamage;
            _canDamage = false;
            _didHitPlayer = false;
            _tint = tint;

            transform.localScale = new Vector3(scale, scale, 1f);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = tint;
            }
            if (hitCollider != null)
            {
                hitCollider.enabled = false;
            }

            StopAllCoroutines();
            StartCoroutine(SpellLifecycleRoutine());
        }

        private IEnumerator SpellLifecycleRoutine()
        {
            yield return new WaitForSeconds(Mathf.Max(0.05f, hitStartDelay));

            SimpleVfxSpawner.SpawnBurst(
                transform.position + Vector3.down * 0.7f,
                _tint == Color.white ? new Color(0.7f, 0.35f, 1f, 1f) : _tint,
                12, 4.5f, 0.18f, 0.35f);
            AudioHook.RaiseAbyssalSpellSlam();

            var shake = FindAnyObjectByType<CameraShakeController>();
            if (shake != null)
            {
                shake.TriggerShake(0.14f, 0.14f);
            }

            _canDamage = _dealDamage;
            if (hitCollider != null)
            {
                hitCollider.enabled = _dealDamage;
            }

            yield return new WaitForSeconds(Mathf.Max(0.05f, hitActiveDuration));

            _canDamage = false;
            if (hitCollider != null)
            {
                hitCollider.enabled = false;
            }

            float remaining = Mathf.Max(0.05f, totalLifetime - hitStartDelay - hitActiveDuration);
            yield return new WaitForSeconds(remaining);
            Destroy(gameObject);
        }

        private void OnTriggerEnter2D(Collider2D other) => TryHitPlayer(other);
        private void OnTriggerStay2D(Collider2D other) => TryHitPlayer(other);

        private void TryHitPlayer(Collider2D other)
        {
            if (!_canDamage || _didHitPlayer || !other.CompareTag("Player"))
            {
                return;
            }

            var damageable = other.GetComponent<IDamageable>() ?? other.GetComponentInParent<IDamageable>();
            if (damageable == null)
            {
                return;
            }

            _didHitPlayer = true;
            float dirX = other.transform.position.x >= transform.position.x ? 1f : -1f;
            damageable.TakeDamage(Mathf.Max(1, damage), new Vector2(dirX * 6.5f, 5.2f), DamageType.Hazard);
        }
    }
}
