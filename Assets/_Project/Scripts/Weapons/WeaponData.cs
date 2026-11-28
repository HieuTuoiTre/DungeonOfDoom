using UnityEngine;

namespace DungeonOfDoom
{
    [CreateAssetMenu(fileName = "WeaponData", menuName = "DungeonOfDoom/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        public string weaponName = "Blaster";
        public string weaponId = "blaster";
        public Color accentColor = new Color(1f, 0.88f, 0.4f, 1f);

        [Header("Ballistics")]
        public int damage = 1;
        public float fireRate = 5f;
        public float projectileSpeed = 18f;
        public float projectileLifetime = 1.5f;
        [Min(1)]
        public int pelletsPerShot = 1;
        [Range(0f, 60f)]
        public float spreadAngle = 0f;
        public DamageType damageType = DamageType.Standard;
        public float recoilForce = 0f;

        [Header("Prefab")]
        public Projectile projectilePrefab;
    }
}
