using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Feeds Enemy movement velocity and hurt triggers into an attached Animator.
    /// </summary>
    public class EnemyAnimatorDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Rigidbody2D rb;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
        private static readonly int HurtHash = Animator.StringToHash("Hurt");

        private void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void Update()
        {
            if (animator == null || rb == null)
            {
                return;
            }

            animator.SetFloat(SpeedHash, Mathf.Abs(rb.linearVelocity.x));
            animator.SetFloat(VerticalSpeedHash, rb.linearVelocity.y);
        }

        public void TriggerHurt()
        {
            if (animator != null)
            {
                animator.SetTrigger(HurtHash);
            }
        }
    }
}
