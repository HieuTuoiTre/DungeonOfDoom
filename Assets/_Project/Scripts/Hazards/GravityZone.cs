using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Trigger zone that flips or sets the player's gravity direction (+1 normal, -1 inverted).
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class GravityZone : MonoBehaviour
    {
        [Tooltip("1 = Normal downward gravity, -1 = Inverted ceiling gravity")]
        [SerializeField] private int targetGravityDirection = -1;
        [SerializeField] private bool toggleMode = false;

        private void Reset()
        {
            var box = GetComponent<BoxCollider2D>();
            box.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var motor = other.GetComponent<PlayerMotor>() ?? other.GetComponentInParent<PlayerMotor>();
            if (motor == null)
            {
                return;
            }

            int nextDir = toggleMode ? -motor.GravityDirection : targetGravityDirection;
            motor.SetGravityDirection(nextDir);
        }
    }
}
