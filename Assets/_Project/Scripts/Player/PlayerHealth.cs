using System;
using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Manages player hearts (5 max), 1s hit invincibility blink, timed invincibility potions, and knockback.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        [SerializeField] private int maxHealth = 5;
        [SerializeField] private float hitInvincibilityDuration = 1.0f;
        [SerializeField] private float knockbackDuration = 0.18f;

        [Header("Visual Feedback")]
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private Color hurtFlashColor = new Color(1f, 0.3f, 0.3f, 1f);
        [SerializeField] private Color timedInvincibleColor = new Color(0.5f, 0.95f, 1f, 1f);

        private PlayerMotor _motor;
        private PlayerInputReader _input;

        private float _hitInvincibilityTimer;
        private float _timedInvincibilityTimer;
        private float _timedInvincibilityDuration;

        public int CurrentHealth { get; private set; }
        public int MaxHealth => maxHealth;
        public bool IsDead { get; private set; }
        public bool IsHitInvincible => _hitInvincibilityTimer > 0f;
        public bool IsTimedInvincible => _timedInvincibilityTimer > 0f;
        public bool IsInvincible => IsHitInvincible || IsTimedInvincible;
        public float TimedInvincibilityRemaining => _timedInvincibilityTimer;
        public float TimedInvincibilityDuration => _timedInvincibilityDuration;

        public event Action<int, int> OnHealthChanged;
        public event Action<float, float> OnTimedInvincibilityChanged;
        public event Action OnDied;

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            _input = GetComponent<PlayerInputReader>();
            CurrentHealth = maxHealth;
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        private void Update()
        {
            if (IsDead)
            {
                return;
            }

            if (_hitInvincibilityTimer > 0f)
            {
                _hitInvincibilityTimer = Mathf.Max(0f, _hitInvincibilityTimer - Time.deltaTime);
            }

            if (_timedInvincibilityTimer > 0f)
            {
                _timedInvincibilityTimer = Mathf.Max(0f, _timedInvincibilityTimer - Time.deltaTime);
                OnTimedInvincibilityChanged?.Invoke(_timedInvincibilityTimer, _timedInvincibilityDuration);
            }

            UpdateVisualFeedback();
        }

        public void TakeDamage(int amount, Vector2 knockback, DamageType type = DamageType.Standard)
        {
            if (IsDead)
            {
                return;
            }

            if (type == DamageType.InstantKill)
            {
                CurrentHealth = 0;
                OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
                Die();
                return;
            }

            if (IsInvincible || (_motor != null && _motor.IsDashing))
            {
                return;
            }

            int dmg = Mathf.Max(1, amount);
            CurrentHealth = Mathf.Max(0, CurrentHealth - dmg);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            AudioHook.RaiseHurt();

            if (CurrentHealth <= 0)
            {
                Die();
                return;
            }

            _hitInvincibilityTimer = hitInvincibilityDuration;
            if (_motor != null)
            {
                _motor.ApplyKnockback(knockback, knockbackDuration);
            }
        }

        public bool Heal(int amount)
        {
            if (IsDead || amount <= 0)
            {
                return false;
            }

            int previous = CurrentHealth;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            if (CurrentHealth != previous)
            {
                OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
                return true;
            }

            return false;
        }

        public void SetCurrentHealth(int hp)
        {
            if (IsDead)
            {
                return;
            }

            CurrentHealth = Mathf.Clamp(hp, 1, maxHealth);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void GrantTimedInvincibility(float duration)
        {
            if (IsDead || duration <= 0f)
            {
                return;
            }

            _timedInvincibilityDuration = Mathf.Max(_timedInvincibilityDuration, duration);
            _timedInvincibilityTimer = Mathf.Max(_timedInvincibilityTimer, duration);
            OnTimedInvincibilityChanged?.Invoke(_timedInvincibilityTimer, _timedInvincibilityDuration);
        }

        private void Die()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            if (visualRenderer != null)
            {
                visualRenderer.color = hurtFlashColor;
            }

            if (_input != null)
            {
                _input.SetGameplayEnabled(false);
            }
            if (_motor != null)
            {
                _motor.SetFrozen(true);
            }

            OnDied?.Invoke();
            AudioHook.RaiseGameOver();
            LevelFlowEvents.RaisePlayerDefeated();
        }

        private void UpdateVisualFeedback()
        {
            if (visualRenderer == null)
            {
                return;
            }

            if (_timedInvincibilityTimer > 0f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 18f);
                visualRenderer.color = Color.Lerp(Color.white, timedInvincibleColor, 0.4f + 0.6f * pulse);
                return;
            }

            if (_hitInvincibilityTimer > 0f)
            {
                bool showTint = Mathf.FloorToInt(Time.time * 16f) % 2 == 0;
                visualRenderer.color = showTint ? hurtFlashColor : new Color(1f, 1f, 1f, 0.35f);
                return;
            }

            visualRenderer.color = Color.white;
        }
    }
}
