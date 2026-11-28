using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Restores player hearts when collected.
    /// </summary>
    public class HealthPickup : PickupBase
    {
        [SerializeField] private int healAmount = 1;

        protected override bool TryApply(GameObject player)
        {
            if (player.TryGetComponent(out PlayerHealth health))
            {
                health.Heal(healAmount);
                return true;
            }

            return false;
        }
    }
}
