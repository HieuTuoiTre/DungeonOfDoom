using UnityEngine;

namespace DungeonOfDoom
{
    [CreateAssetMenu(fileName = "PlayerStats", menuName = "DungeonOfDoom/Player Stats")]
    public class PlayerStats : ScriptableObject
    {
        [Header("Movement")]
        public float moveSpeed = 7.5f;
        public float groundAcceleration = 65f;
        public float groundDeceleration = 75f;
        public float airAcceleration = 45f;
        public float airDeceleration = 25f;

        [Header("Jumping")]
        public float jumpForce = 13.5f;
        [Range(0.1f, 1f)]
        public float jumpCutMultiplier = 0.5f;
        public int maxAirJumps = 1;
        public float coyoteTime = 0.12f;
        public float jumpBufferTime = 0.12f;

        [Header("Gravity")]
        public float baseGravityScale = 3.2f;
        public float fallGravityMultiplier = 1.4f;
        public float maxFallSpeed = 18f;

        [Header("Dash")]
        public float dashSpeed = 18f;
        public float dashDuration = 0.16f;
        public float dashCooldown = 0.65f;
    }
}
