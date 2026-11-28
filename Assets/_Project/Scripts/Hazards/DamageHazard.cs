using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Reusable hazard collider for spikes and falling arrows.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DamageHazard : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockbackForce = 8.5f;
        [SerializeField] private bool destroyOnPlayerHit = false;
        [SerializeField] private bool destroyOnGroundHit = false;
        [SerializeField] private LayerMask groundLayer;

        private void OnTriggerEnter2D(Collider2D other) => HandleHit(other);
        private void OnTriggerStay2D(Collider2D other) => HandleHit(other);

        private void HandleHit(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                var damageable = other.GetComponent<IDamageable>() ?? other.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    float dirX = other.transform.position.x >= transform.position.x ? 1f : -1f;
                    var motor = other.GetComponent<PlayerMotor>() ?? other.GetComponentInParent<PlayerMotor>();
                    int gravDir = motor != null ? motor.GravityDirection : 1;
                    Vector2 knockback = new Vector2(dirX * knockbackForce * 0.65f, gravDir * knockbackForce * 0.85f);

                    damageable.TakeDamage(damage, knockback, DamageType.Hazard);
                    if (destroyOnPlayerHit)
                    {
                        Destroy(gameObject);
                    }
                }
                return;
            }

            if (destroyOnGroundHit && ((1 << other.gameObject.layer) & groundLayer.value) != 0)
            {
                Destroy(gameObject);
            }
        }
    }
}
