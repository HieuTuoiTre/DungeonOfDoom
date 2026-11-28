using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Bottom pit trigger that kills the player instantly or cleans up fallen enemies.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class KillZone : MonoBehaviour
    {
        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                var damageable = other.GetComponent<IDamageable>() ?? other.GetComponentInParent<IDamageable>();
                damageable?.TakeDamage(999, Vector2.zero, DamageType.InstantKill);
                return;
            }

            var enemy = other.GetComponent<EnemyBase>() ?? other.GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                Destroy(enemy.gameObject);
            }
        }
    }
}
