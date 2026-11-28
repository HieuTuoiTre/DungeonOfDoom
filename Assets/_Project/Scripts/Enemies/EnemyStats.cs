using UnityEngine;

namespace DungeonOfDoom
{
    [CreateAssetMenu(fileName = "EnemyStats", menuName = "DungeonOfDoom/Enemy Stats")]
    public class EnemyStats : ScriptableObject
    {
        [Header("Identity & Health")]
        public string enemyName = "Enemy";
        public int maxHealth = 3;
        public int contactDamage = 1;
        public float contactKnockback = 8f;
        public int scoreValue = 100;

        [Header("Patrol & Chase")]
        public float moveSpeed = 2.4f;
        public float chaseSpeedMultiplier = 1.45f;
        public float detectionRange = 7f;

        [Header("Slime Hopping")]
        public float hopForceX = 3.2f;
        public float hopForceY = 7.5f;
        public float hopInterval = 1.15f;
    }
}
