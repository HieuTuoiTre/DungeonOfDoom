using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Unlocks (and optionally equips) a new WeaponData asset when collected.
    /// </summary>
    public class WeaponPickup : PickupBase
    {
        [SerializeField] private WeaponData weaponData;
        [SerializeField] private bool autoEquip = true;

        protected override void Start()
        {
            base.Start();
            if (weaponData != null && TryGetComponent(out SpriteRenderer sr))
            {
                sr.color = weaponData.accentColor;
            }
        }

        protected override bool TryApply(GameObject player)
        {
            if (weaponData == null)
            {
                return false;
            }

            if (player.TryGetComponent(out PlayerWeaponController weaponCtrl))
            {
                weaponCtrl.UnlockWeapon(weaponData, autoEquip);
                return true;
            }

            return false;
        }
    }
}
