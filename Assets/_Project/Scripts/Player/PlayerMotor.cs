using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Handles 2D platformer movement, Coyote Time, Jump Buffer, Double Jump, Dash, and Gravity Flip.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PlayerInputReader))]
    public class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private PlayerStats stats;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform groundCheckPoint;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.72f, 0.12f);
        [SerializeField] private LayerMask groundLayer;

        private Rigidbody2D _rb;
        private PlayerInputReader _input;

        private bool _isGrounded;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private int _airJumpsRemaining;

        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _knockbackTimer;
        private bool _isFrozen;
        private int _facingDirection = 1;

        public int GravityDirection { get; private set; } = 1;
        public bool IsGrounded => _isGrounded;
        public bool IsDashing => _dashTimer > 0f;
        public float DashCooldownProgress =>
            stats != null && stats.dashCooldown > 0f
                ? 1f - Mathf.Clamp01(_dashCooldownTimer / stats.dashCooldown)
                : 1f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _input = GetComponent<PlayerInputReader>();
        }

        private void Start()
        {
            if (stats != null)
            {
                _rb.gravityScale = stats.baseGravityScale * GravityDirection;
                _airJumpsRemaining = stats.maxAirJumps;
            }
        }

        private void OnEnable()
        {
            _input.OnJumpPressed += HandleJumpPressed;
            _input.OnJumpReleased += HandleJumpReleased;
            _input.OnDashPressed += HandleDashPressed;
        }

        private void OnDisable()
        {
            _input.OnJumpPressed -= HandleJumpPressed;
            _input.OnJumpReleased -= HandleJumpReleased;
            _input.OnDashPressed -= HandleDashPressed;
        }

        private void Update()
        {
            if (stats == null || _isFrozen)
            {
                return;
            }

            UpdateTimers();
            TryConsumeJumpBuffer();
        }

        private void FixedUpdate()
        {
            if (stats == null)
            {
                return;
            }

            if (_isFrozen)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.gravityScale = 0f;
                return;
            }

            CheckGrounded();

            if (IsDashing)
            {
                _rb.gravityScale = 0f;
                return;
            }

            if (_knockbackTimer <= 0f)
            {
                ApplyHorizontalMovement();
            }

            ApplyGravityAndFallClamp();
        }

        private void UpdateTimers()
        {
            float dt = Time.deltaTime;
            _coyoteTimer = _isGrounded ? stats.coyoteTime : Mathf.Max(0f, _coyoteTimer - dt);

            if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer -= dt;
            }

            if (_knockbackTimer > 0f)
            {
                _knockbackTimer = Mathf.Max(0f, _knockbackTimer - dt);
            }

            if (_dashTimer > 0f)
            {
                _dashTimer -= dt;
                if (_dashTimer <= 0f)
                {
                    _rb.gravityScale = stats.baseGravityScale * GravityDirection;
                }
            }

            if (_dashCooldownTimer > 0f)
            {
                _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - dt);
            }
        }

        private void CheckGrounded()
        {
            Vector2 checkPos = groundCheckPoint != null
                ? (Vector2)groundCheckPoint.position
                : (Vector2)transform.position + Vector2.down * (0.48f * GravityDirection);

            bool wasGrounded = _isGrounded;
            _isGrounded = Physics2D.OverlapBox(checkPos, groundCheckSize, 0f, groundLayer) != null;

            // Reset air jumps only when landing (not immediately while rising away from ground).
            if (_isGrounded && (!wasGrounded || _rb.linearVelocity.y * GravityDirection <= 0.1f))
            {
                _airJumpsRemaining = stats.maxAirJumps;
            }
        }

        private void ApplyHorizontalMovement()
        {
            float moveX = _input.MoveInput.x;
            float targetSpeed = moveX * stats.moveSpeed;
            float accel;

            if (Mathf.Abs(targetSpeed) > 0.01f)
            {
                accel = _isGrounded ? stats.groundAcceleration : stats.airAcceleration;
                SetFacingDirection(moveX > 0f ? 1 : -1);
            }
            else
            {
                accel = _isGrounded ? stats.groundDeceleration : stats.airDeceleration;
            }

            float nextX = Mathf.MoveTowards(_rb.linearVelocity.x, targetSpeed, accel * Time.fixedDeltaTime);
            _rb.linearVelocity = new Vector2(nextX, _rb.linearVelocity.y);
        }

        private void ApplyGravityAndFallClamp()
        {
            float vyRelative = _rb.linearVelocity.y * GravityDirection;
            bool isFalling = vyRelative < -0.05f;

            float scale = stats.baseGravityScale * (isFalling ? stats.fallGravityMultiplier : 1f);
            _rb.gravityScale = scale * GravityDirection;

            if (vyRelative < -stats.maxFallSpeed)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -stats.maxFallSpeed * GravityDirection);
            }
        }

        private void HandleJumpPressed()
        {
            if (stats == null)
            {
                return;
            }

            _jumpBufferTimer = stats.jumpBufferTime;
        }

        private void TryConsumeJumpBuffer()
        {
            if (_jumpBufferTimer <= 0f || IsDashing)
            {
                return;
            }

            if (_coyoteTimer > 0f)
            {
                ExecuteJump();
                _coyoteTimer = 0f;
                _jumpBufferTimer = 0f;
            }
            else if (_airJumpsRemaining > 0)
            {
                _airJumpsRemaining--;
                ExecuteJump();
                _jumpBufferTimer = 0f;
            }
        }

        private void ExecuteJump()
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, stats.jumpForce * GravityDirection);
            AudioHook.RaiseJump();
        }

        private void HandleJumpReleased()
        {
            if (stats == null || IsDashing)
            {
                return;
            }

            float vyRelative = _rb.linearVelocity.y * GravityDirection;
            if (vyRelative > 0f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * stats.jumpCutMultiplier);
            }
        }

        private void HandleDashPressed()
        {
            if (stats == null || IsDashing || _dashCooldownTimer > 0f)
            {
                return;
            }

            float inputX = _input.MoveInput.x;
            int dashDir = Mathf.Abs(inputX) > 0.1f ? (inputX > 0f ? 1 : -1) : _facingDirection;
            SetFacingDirection(dashDir);

            _dashTimer = stats.dashDuration;
            _dashCooldownTimer = stats.dashCooldown;
            _rb.gravityScale = 0f;
            _rb.linearVelocity = new Vector2(dashDir * stats.dashSpeed, 0f);

            AudioHook.RaiseDash();
        }

        public void ApplyKnockback(Vector2 impulse, float lockDuration = 0.18f)
        {
            if (_isFrozen)
            {
                return;
            }

            _dashTimer = 0f;
            _knockbackTimer = Mathf.Max(0f, lockDuration);
            _rb.gravityScale = stats != null ? stats.baseGravityScale * GravityDirection : 3.2f * GravityDirection;
            _rb.linearVelocity = impulse;
        }

        public void SetFrozen(bool frozen)
        {
            _isFrozen = frozen;
            if (frozen)
            {
                _dashTimer = 0f;
                _knockbackTimer = 0f;
                _rb.linearVelocity = Vector2.zero;
                _rb.gravityScale = 0f;
            }
            else if (stats != null)
            {
                _rb.gravityScale = stats.baseGravityScale * GravityDirection;
            }
        }

        public void SetGravityDirection(int newDirection)
        {
            int clamped = newDirection >= 0 ? 1 : -1;
            if (GravityDirection == clamped)
            {
                return;
            }

            GravityDirection = clamped;
            if (stats != null && !IsDashing)
            {
                _rb.gravityScale = stats.baseGravityScale * GravityDirection;
            }

            _airJumpsRemaining = stats != null ? stats.maxAirJumps : 1;
            UpdateVisualScale();
            AudioHook.RaiseGravityFlip();
        }

        public void SetFacingDirection(int dir)
        {
            int clamped = dir >= 0 ? 1 : -1;
            if (_facingDirection == clamped)
            {
                return;
            }

            _facingDirection = clamped;
            UpdateVisualScale();
        }

        private void UpdateVisualScale()
        {
            if (visualRoot == null)
            {
                return;
            }

            Vector3 s = visualRoot.localScale;
            visualRoot.localScale = new Vector3(
                Mathf.Abs(s.x) * _facingDirection,
                Mathf.Abs(s.y) * GravityDirection,
                s.z
            );
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 checkPos = groundCheckPoint != null
                ? groundCheckPoint.position
                : transform.position + Vector3.down * (0.48f * GravityDirection);

            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(checkPos, groundCheckSize);
        }
    }
}
