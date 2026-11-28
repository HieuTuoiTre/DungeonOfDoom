using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Grants short-term invincibility against enemies and traps.
    /// </summary>
    public class InvincibilityPickup : PickupBase
    {
        [SerializeField] private float duration = 5.0f;

        protected override bool TryApply(GameObject player)
        {
            if (player.TryGetComponent(out PlayerHealth health))
            {
                health.GrantTimedInvincibility(duration);
                return true;
            }

            return false;
        }
    }
}
