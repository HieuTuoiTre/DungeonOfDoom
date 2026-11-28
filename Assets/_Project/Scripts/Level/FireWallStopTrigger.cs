using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Stops the advancing Fire Wall when the player reaches the safe end / Boss arena threshold.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class FireWallStopTrigger : MonoBehaviour
    {
        [SerializeField] private FireWallController fireWall;
        private bool _triggered;

        public void SetFireWall(FireWallController fw) => fireWall = fw;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || !other.CompareTag("Player"))
            {
                return;
            }

            _triggered = true;
            if (fireWall == null)
            {
                fireWall = FindAnyObjectByType<FireWallController>();
            }

            if (fireWall != null)
            {
                fireWall.StopWall();
            }
        }
    }
}
