using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Feeds PlayerMotor, Rigidbody2D, and PlayerHealth states into the Hero Knight Animator.
    /// </summary>
    public class PlayerAnimatorDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private Rigidbody2D rb;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsDashingHash = Animator.StringToHash("IsDashing");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
        private static readonly int HurtHash = Animator.StringToHash("Hurt");
        private static readonly int AttackHash = Animator.StringToHash("Attack");

        private int _lastKnownHealth = -1;

        private void Awake()
        {
            if (motor == null) motor = GetComponent<PlayerMotor>();
            if (health == null) health = GetComponent<PlayerHealth>();
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void OnEnable()
        {
            if (health != null)
            {
                _lastKnownHealth = health.CurrentHealth;
                health.OnHealthChanged += HandleHealthChanged;
            }
            AudioHook.OnShoot += HandleShoot;
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.OnHealthChanged -= HandleHealthChanged;
            }
            AudioHook.OnShoot -= HandleShoot;
        }

        private void HandleShoot()
        {
            if (animator != null)
            {
                animator.SetTrigger(AttackHash);
            }
        }

        private void Update()
        {
            if (animator == null || rb == null || motor == null)
            {
                return;
            }

            animator.SetFloat(SpeedHash, Mathf.Abs(rb.linearVelocity.x));
            animator.SetBool(IsGroundedHash, motor.IsGrounded);
            animator.SetBool(IsDashingHash, motor.IsDashing);
            animator.SetFloat(VerticalSpeedHash, rb.linearVelocity.y * motor.GravityDirection);
        }

        private void HandleHealthChanged(int current, int max)
        {
            if (_lastKnownHealth >= 0 && current < _lastKnownHealth && animator != null)
            {
                animator.SetTrigger(HurtHash);
            }
            _lastKnownHealth = current;
        }
    }
}
