using UnityEngine;

namespace DungeonOfDoom
{
    public enum DamageType
    {
        Standard,
        Explosive,
        Hazard,
        InstantKill
    }

    /// <summary>
    /// Contract for any entity (player, enemy, destructible block) that can receive damage.
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(int amount, Vector2 knockback, DamageType type = DamageType.Standard);
    }
}
