using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DungeonOfDoom
{
    /// <summary>
    /// Stage 7 Final Boss transforming from Dark Sorcerer (Phase I) into Bringer Of Death (Phase II & III).
    /// </summary>
    public class ShadowLordBoss : EnemyBase
    {
        [Header("Boss Combat & Arena")]
        [SerializeField] private BossProjectile projectilePrefab;
        [SerializeField] private BossAbyssalSpell abyssalSpellPrefab;
        [SerializeField] private GameObject minionPrefab;
        [SerializeField] private Light2D auraLight;
        [SerializeField] private float arenaMinX = 1.5f;
        [SerializeField] private float arenaMaxX = 26.5f;
        [SerializeField] private int maxActiveMinions = 2;

        [Header("Dual-Form Visuals")]
        [SerializeField] private GameObject form1VisualRoot;
        [SerializeField] private SpriteRenderer form1Renderer;
        [SerializeField] private Animator form1Animator;
        [SerializeField] private bool form1FacesLeft = false;

        [SerializeField] private GameObject form2VisualRoot;
        [SerializeField] private SpriteRenderer form2Renderer;
        [SerializeField] private Animator form2Animator;
        [SerializeField] private bool form2FacesLeft = true;
        [SerializeField] private float form2FlipOffsetX = 1.455f;

        [Header("Phase Visuals")]
        [SerializeField] private Color phase1Tint = Color.white;
        [SerializeField] private Color phase2Tint = Color.white;
        [SerializeField] private Color phase3Tint = new Color(1f, 0.64f, 0.52f, 1f);
        [SerializeField] private Color phase1LightColor = new Color(0.62f, 0.25f, 1f, 1f);
        [SerializeField] private Color phase2LightColor = new Color(0.95f, 0.22f, 0.42f, 1f);
        [SerializeField] private Color phase3LightColor = new Color(1f, 0.45f, 0.12f, 1f);

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int HeavyAttackHash = Animator.StringToHash("HeavyAttack");
        private static readonly int DashHash = Animator.StringToHash("Dash");
        private static readonly int HurtHash = Animator.StringToHash("Hurt");
        private static readonly int DieHash = Animator.StringToHash("Die");

        private Animator _animator;
        private readonly List<GameObject> _spawnedMinions = new List<GameObject>();
        private Coroutine _aiCoroutine;
        private bool _invulnerable;
        private bool _isPerformingAction;
        private int _lastAttackType = -1;
        private int _currentForm = 1;
        private bool _activeFacesLeft;
        private float _activeFlipOffsetX;

        public int CurrentPhase { get; private set; } = 1;
        public bool IsForm1Active => form1VisualRoot != null && form1VisualRoot.activeSelf;
        public bool IsForm2Active => form2VisualRoot != null && form2VisualRoot.activeSelf;

        public event Action<int, int, int> OnBossHealthChanged;
        public event Action OnTransformationStarted;
        public event Action<int> OnPhaseChanged;
        public event Action OnBossDefeated;

        protected override Color BaseSpriteColor =>
            CurrentPhase >= 3 ? phase3Tint : (CurrentPhase == 2 ? phase2Tint : phase1Tint);

        protected override void Awake()
        {
            base.Awake();
            if (auraLight == null)
            {
                auraLight = GetComponentInChildren<Light2D>();
            }
            ActivateForm(1);
        }

        protected override void Start()
        {
            base.Start();
            ActivateForm(1);
            ApplyPhaseVisuals(1);
            FacePlayer();
            OnBossHealthChanged?.Invoke(CurrentHealth, MaxHealth, CurrentPhase);
            _aiCoroutine = StartCoroutine(BossBehaviorLoop());
        }

        protected override void Update()
        {
            base.Update();
            if (_animator != null && Rb != null)
            {
                _animator.SetFloat(SpeedHash, Mathf.Abs(Rb.linearVelocity.x));
                _animator.SetFloat(VerticalSpeedHash, Rb.linearVelocity.y);
                _animator.SetBool(IsGroundedHash, IsGroundedCheck());
            }
        }

        private void LateUpdate()
        {
            if (IsDead)
            {
                return;
            }

            Vector3 pos = transform.position;
            if (pos.x < arenaMinX || pos.x > arenaMaxX)
            {
                pos.x = Mathf.Clamp(pos.x, arenaMinX, arenaMaxX);
                transform.position = pos;
                if (Rb != null)
                {
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                }
            }
        }

        public override void TakeDamage(int amount, Vector2 knockback, DamageType type = DamageType.Standard)
        {
            if (IsDead || _invulnerable)
            {
                return;
            }

            float prevVy = Rb != null ? Rb.linearVelocity.y : 0f;
            float prevVx = Rb != null ? Rb.linearVelocity.x : 0f;

            base.TakeDamage(amount, knockback * 0.15f, type);
            StunTimer = _isPerformingAction ? 0f : 0.04f;

            if (_isPerformingAction && Rb != null && !IsDead)
            {
                Rb.linearVelocity = new Vector2(prevVx, prevVy);
            }

            if (_animator != null && !IsDead && !_isPerformingAction)
            {
                _animator.SetTrigger(HurtHash);
            }

            OnBossHealthChanged?.Invoke(Mathf.Max(0, CurrentHealth), MaxHealth, CurrentPhase);

            if (IsDead)
            {
                return;
            }

            int phase3Threshold = Mathf.RoundToInt(MaxHealth * 0.25f);
            int phase2Threshold = Mathf.RoundToInt(MaxHealth * 0.6f);

            if (CurrentPhase < 3 && CurrentHealth <= phase3Threshold)
            {
                if (_aiCoroutine != null)
                {
                    StopCoroutine(_aiCoroutine);
                }
                _aiCoroutine = StartCoroutine(EnterPhaseTransitionRoutine(3));
            }
            else if (CurrentPhase == 1 && CurrentHealth <= phase2Threshold)
            {
                if (_aiCoroutine != null)
                {
                    StopCoroutine(_aiCoroutine);
                }
                _aiCoroutine = StartCoroutine(EnterPhaseTransitionRoutine(2));
            }
        }

        protected override void Die()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            _invulnerable = true;
            _isPerformingAction = false;

            if (_aiCoroutine != null)
            {
                StopCoroutine(_aiCoroutine);
                _aiCoroutine = null;
            }

            if (Col != null)
            {
                Col.enabled = false;
            }

            if (Rb != null)
            {
                Rb.linearVelocity = Vector2.zero;
                Rb.bodyType = RigidbodyType2D.Kinematic;
            }

            if (_animator != null)
            {
                _animator.SetTrigger(DieHash);
            }

            BossProjectile.ClearAllActive();
            BossAbyssalSpell.ClearAllActive();
            ClearSpawnedMinions();
            AudioHook.RaiseEnemyDefeated();

            if (ScoreManager.Instance != null && stats != null)
            {
                ScoreManager.Instance.AddScore(stats.scoreValue);
            }

            OnBossHealthChanged?.Invoke(0, MaxHealth, CurrentPhase);
            OnBossDefeated?.Invoke();

            StartCoroutine(DeathSequenceRoutine());
        }

        private IEnumerator BossBehaviorLoop()
        {
            FacePlayer();
            yield return new WaitForSeconds(0.55f);

            while (!IsDead)
            {
                float stalkDuration = CurrentPhase >= 3 ? 0.24f : (CurrentPhase == 2 ? 0.38f : 0.62f);
                yield return StalkPlayerRoutine(stalkDuration);

                if (IsDead) yield break;

                int attack = PickNextAttack();
                switch (attack)
                {
                    case 0:
                        yield return ShadowSlashBarrageRoutine();
                        break;
                    case 1:
                        yield return PhantomDashRoutine();
                        break;
                    case 2:
                        yield return AbyssalLeapSlamRoutine();
                        break;
                    case 3:
                        yield return ShadowRainAndSummonRoutine();
                        break;
                    default:
                        yield return ShadowCrossfireRoutine();
                        break;
                }

                float recovery = CurrentPhase >= 3 ? 0.12f : (CurrentPhase == 2 ? 0.18f : 0.32f);
                yield return new WaitForSeconds(recovery);
            }
        }

        private IEnumerator EnterPhaseTransitionRoutine(int newPhase)
        {
            _invulnerable = true;
            _isPerformingAction = true;

            if (Rb != null)
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
            }

            if (_currentForm == 1)
            {
                OnTransformationStarted?.Invoke();
                AudioHook.RaiseBossTransform();
                if (_animator != null)
                {
                    _animator.SetTrigger(DieHash);
                }

                TriggerCameraShake(0.22f, 0.65f);
                SimpleVfxSpawner.SpawnBurst(transform.position + Vector3.up * 1.0f, phase1LightColor, 20, 4.8f, 0.22f, 0.55f);

                // Summon dramatic Bringer Of Death Spell portal descending onto collapsing Wizard
                SpawnAbyssalSpell(new Vector3(transform.position.x, transform.position.y + 1.55f, 0f), false, Color.white, 3.4f);

                yield return new WaitForSeconds(0.62f);
                if (IsDead) yield break;

                ActivateForm(2);
                ApplyPhaseVisuals(newPhase);

                if (auraLight != null)
                {
                    auraLight.intensity = 4.2f;
                }

                SimpleVfxSpawner.SpawnBurst(transform.position + Vector3.up * 1.1f, phase2LightColor, 22, 7.2f, 0.24f, 0.55f);
                SimpleVfxSpawner.SpawnBurst(transform.position + Vector3.up * 1.1f, phase1LightColor, 16, 6.2f, 0.22f, 0.55f);
                TriggerCameraShake(0.42f, 0.4f);

                if (_animator != null)
                {
                    _animator.SetTrigger(HeavyAttackHash);
                }

                OnPhaseChanged?.Invoke(newPhase);
                OnBossHealthChanged?.Invoke(CurrentHealth, MaxHealth, newPhase);

                yield return new WaitForSeconds(0.45f);
                if (IsDead) yield break;

                FireRadialRing(transform.position + Vector3.up * 1.0f, 8, 0f, 9.5f, GetPhaseLightColor(), 2.8f);
                yield return new WaitForSeconds(0.35f);

                ApplyPhaseVisuals(newPhase);
            }
            else
            {
                ApplyPhaseVisuals(newPhase);
                OnPhaseChanged?.Invoke(newPhase);
                OnBossHealthChanged?.Invoke(CurrentHealth, MaxHealth, newPhase);

                if (_animator != null)
                {
                    _animator.SetTrigger(HeavyAttackHash);
                }

                Color burstColor = GetPhaseLightColor();
                TriggerCameraShake(0.38f, 0.35f);
                SimpleVfxSpawner.SpawnBurst(transform.position + Vector3.up * 1.0f, burstColor, 26, 6.8f, 0.24f, 0.55f);

                SpawnAbyssalSpell(new Vector3(Mathf.Clamp(transform.position.x - 2.6f, arenaMinX, arenaMaxX), 2.55f, 0f), false, phase3Tint, 3.0f);
                SpawnAbyssalSpell(new Vector3(Mathf.Clamp(transform.position.x + 2.6f, arenaMinX, arenaMaxX), 2.55f, 0f), false, phase3Tint, 3.0f);
                FireRadialRing(transform.position + Vector3.up * 1.0f, 6, 0f, 11.5f, burstColor, 2.8f);

                yield return new WaitForSeconds(0.6f);
            }

            _invulnerable = false;
            _isPerformingAction = false;
            _aiCoroutine = StartCoroutine(BossBehaviorLoop());
        }

        private IEnumerator DeathSequenceRoutine()
        {
            for (int i = 0; i < 3; i++)
            {
                Vector3 offset = new Vector3(UnityEngine.Random.Range(-0.9f, 0.9f), UnityEngine.Random.Range(0.4f, 1.8f), 0f);
                Color col = i == 0 ? phase3LightColor : (i == 1 ? phase2LightColor : phase1LightColor);
                SimpleVfxSpawner.SpawnBurst(transform.position + offset, col, 18, 5.5f, 0.24f, 0.5f);
                TriggerCameraShake(0.32f, 0.3f);
                yield return new WaitForSeconds(0.42f);
            }

            if (form1VisualRoot != null) form1VisualRoot.SetActive(false);
            if (form2VisualRoot != null) form2VisualRoot.SetActive(false);
            if (auraLight != null) auraLight.enabled = false;
        }

        private IEnumerator StalkPlayerRoutine(float duration)
        {
            float timer = duration;
            float baseSpeed = stats != null ? stats.moveSpeed : 4.6f;
            float mult = CurrentPhase >= 3 ? 1.75f : (CurrentPhase == 2 && stats != null ? stats.chaseSpeedMultiplier : 1.15f);
            float moveSpeed = baseSpeed * mult;

            while (timer > 0f && !IsDead)
            {
                timer -= Time.deltaTime;
                FacePlayer();

                if (PlayerTransform != null && StunTimer <= 0f)
                {
                    float dx = PlayerTransform.position.x - transform.position.x;
                    float dir = Mathf.Abs(dx) > 2.0f ? Mathf.Sign(dx) : 0f;
                    if ((transform.position.x <= arenaMinX + 0.3f && dir < 0f) ||
                        (transform.position.x >= arenaMaxX - 0.3f && dir > 0f))
                    {
                        dir = 0f;
                    }
                    Rb.linearVelocity = new Vector2(dir * moveSpeed, Rb.linearVelocity.y);
                }

                yield return null;
            }

            if (Rb != null)
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
            }
        }

        private IEnumerator ShadowSlashBarrageRoutine()
        {
            _isPerformingAction = true;
            FacePlayer();
            Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);

            Color boltColor = GetPhaseLightColor();
            SimpleVfxSpawner.SpawnBurst(GetMuzzlePosition(), boltColor, 10, 3.8f, 0.14f, 0.24f);
            if (_animator != null)
            {
                _animator.SetTrigger(AttackHash);
            }

            yield return new WaitForSeconds(CurrentPhase >= 2 ? 0.25f : 0.32f);
            if (IsDead) yield break;

            float speed = CurrentPhase >= 3 ? 16.5f : (CurrentPhase == 2 ? 15.0f : 13.0f);
            int firstCount = CurrentPhase >= 3 ? 7 : 5;
            float stepAngle = CurrentPhase >= 3 ? 10.5f : 13.0f;
            FireAimedFan(firstCount, stepAngle, speed, boltColor, 3.2f);
            AudioHook.RaiseBossAttack();
            TriggerCameraShake(0.14f, 0.12f);

            if (CurrentPhase >= 2)
            {
                yield return new WaitForSeconds(CurrentPhase >= 3 ? 0.2f : 0.22f);
                if (IsDead) yield break;

                FacePlayer();
                if (_animator != null)
                {
                    _animator.SetTrigger(AttackHash);
                }

                int secondCount = CurrentPhase >= 3 ? 6 : 4;
                FireAimedFan(secondCount, stepAngle, speed + 0.8f, boltColor, 3.2f);
                TriggerCameraShake(0.16f, 0.12f);
            }

            yield return new WaitForSeconds(0.22f);
            _isPerformingAction = false;
        }

        private IEnumerator PhantomDashRoutine()
        {
            _isPerformingAction = true;
            Color dashColor = GetPhaseLightColor();
            int dashCount = CurrentPhase >= 2 ? 2 : 1;
            float telegraph = CurrentPhase >= 2 ? 0.24f : 0.32f;
            float dashSpeed = CurrentPhase >= 3 ? 23.0f : (CurrentPhase == 2 ? 20.5f : 17.5f);

            for (int d = 0; d < dashCount; d++)
            {
                if (IsDead) yield break;
                FacePlayer();
                float dir = GetFacingDirection();
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);

                SimpleVfxSpawner.SpawnBurst(transform.position + Vector3.up * 0.8f, dashColor, 12, 4.2f, 0.16f, 0.26f);
                yield return new WaitForSeconds(d == 0 ? telegraph : 0.16f);
                if (IsDead) yield break;

                if (_animator != null)
                {
                    _animator.SetTrigger(DashHash);
                }
                AudioHook.RaiseBossAttack();

                float timer = 0.36f;
                bool droppedMidBolt = false;
                while (timer > 0f && !IsDead)
                {
                    timer -= Time.deltaTime;
                    if ((dir < 0f && transform.position.x <= arenaMinX + 0.35f) ||
                        (dir > 0f && transform.position.x >= arenaMaxX - 0.35f))
                    {
                        break;
                    }

                    Rb.linearVelocity = new Vector2(dir * dashSpeed, Rb.linearVelocity.y);

                    if (CurrentPhase >= 2 && !droppedMidBolt && timer <= 0.18f)
                    {
                        droppedMidBolt = true;
                        SpawnBolt(transform.position + Vector3.up * 0.9f, new Vector2(-dir, 0.35f).normalized, 9.5f, dashColor, 2.5f);
                        SpawnBolt(transform.position + Vector3.up * 0.9f, (Vector2.up * 0.9f + Vector2.right * (-dir * 0.25f)).normalized, 8.5f, dashColor, 2.5f);
                    }

                    yield return null;
                }

                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
            }

            yield return new WaitForSeconds(0.18f);
            _isPerformingAction = false;
        }

        private IEnumerator AbyssalLeapSlamRoutine()
        {
            _isPerformingAction = true;
            FacePlayer();

            if (_animator != null)
            {
                _animator.SetTrigger(HeavyAttackHash);
            }

            float targetX = PlayerTransform != null
                ? Mathf.Clamp(PlayerTransform.position.x, arenaMinX + 1.2f, arenaMaxX - 1.2f)
                : transform.position.x + GetFacingDirection() * 5f;
            float vx = Mathf.Clamp((targetX - transform.position.x) * 1.25f, -13.5f, 13.5f);
            Rb.linearVelocity = new Vector2(vx, 14.5f);

            yield return new WaitForSeconds(0.16f);

            float timeout = 1.35f;
            while (!IsGroundedCheck() && timeout > 0f && !IsDead)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            if (IsDead) yield break;

            Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
            AudioHook.RaiseBossAttack();
            TriggerCameraShake(0.28f, 0.24f);

            Color waveColor = GetPhaseLightColor();
            Vector3 slamPos = new Vector3(transform.position.x, transform.position.y + 0.55f, 0f);
            SimpleVfxSpawner.SpawnBurst(slamPos, waveColor, 18, 5.8f, 0.22f, 0.38f);

            float waveSpeed = CurrentPhase >= 2 ? 15.5f : 13.0f;
            SpawnBolt(slamPos, Vector2.left, waveSpeed, waveColor, 3.0f);
            SpawnBolt(slamPos, Vector2.right, waveSpeed, waveColor, 3.0f);

            if (CurrentPhase >= 2)
            {
                SpawnBolt(slamPos, new Vector2(-1f, 1f).normalized, 12.5f, waveColor, 2.8f);
                SpawnBolt(slamPos, new Vector2(1f, 1f).normalized, 12.5f, waveColor, 2.8f);
            }

            yield return new WaitForSeconds(0.24f);
            _isPerformingAction = false;
        }

        private IEnumerator ShadowRainAndSummonRoutine()
        {
            _isPerformingAction = true;
            FacePlayer();
            Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);

            if (_animator != null)
            {
                _animator.SetTrigger(HeavyAttackHash);
            }

            Color boltColor = GetPhaseLightColor();
            SimpleVfxSpawner.SpawnBurst(transform.position + Vector3.up * 1.4f, boltColor, 16, 5.2f, 0.2f, 0.35f);
            yield return new WaitForSeconds(0.26f);
            if (IsDead) yield break;

            int ringCount = CurrentPhase >= 3 ? 10 : 8;
            FireRadialRing(transform.position + Vector3.up * 1.1f, ringCount, 0f, 11.0f, boltColor, 2.8f);
            AudioHook.RaiseBossAttack();

            // Real abyssal portal claw strike targeting the player
            if (PlayerTransform != null)
            {
                float targetX = Mathf.Clamp(PlayerTransform.position.x, arenaMinX + 0.8f, arenaMaxX - 0.8f);
                SpawnAbyssalSpell(new Vector3(targetX, 2.55f, 0f), true, Color.white, 3.1f);
                if (CurrentPhase >= 3)
                {
                    float flankX = targetX > 14.5f ? targetX - 4.2f : targetX + 4.2f;
                    flankX = Mathf.Clamp(flankX, arenaMinX + 0.8f, arenaMaxX - 0.8f);
                    SpawnAbyssalSpell(new Vector3(flankX, 2.55f, 0f), true, phase3Tint, 3.1f);
                }
            }

            float[] dropColumns = { 3f, 8f, 13f, 18f, 23f, 27f };
            float rainSpeed = CurrentPhase >= 3 ? 12.5f : 10.5f;
            for (int i = 0; i < dropColumns.Length; i++)
            {
                Vector3 dropPos = new Vector3(dropColumns[i], 10.5f, 0f);
                SpawnBolt(dropPos, Vector2.down, rainSpeed, boltColor, 2.0f);
            }

            TrySpawnMinion();
            TriggerCameraShake(0.24f, 0.2f);

            yield return new WaitForSeconds(0.28f);
            _isPerformingAction = false;
        }

        private IEnumerator ShadowCrossfireRoutine()
        {
            _isPerformingAction = true;
            FacePlayer();

            if (_animator != null)
            {
                _animator.SetTrigger(HeavyAttackHash);
            }

            float centerX = 14.5f;
            float vx = Mathf.Clamp((centerX - transform.position.x) * 1.15f, -13.0f, 13.0f);
            Rb.linearVelocity = new Vector2(vx, 13.5f);
            yield return new WaitForSeconds(0.18f);

            float timeout = 1.3f;
            while (!IsGroundedCheck() && timeout > 0f && !IsDead)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
            if (IsDead) yield break;

            Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
            Vector3 burstOrigin = transform.position + Vector3.up * 1.0f;

            FireRadialRing(burstOrigin, 8, 0f, 12.0f, phase3LightColor, 3.0f);
            AudioHook.RaiseBossAttack();
            TriggerCameraShake(0.24f, 0.2f);

            yield return new WaitForSeconds(0.28f);
            if (IsDead) yield break;

            if (_animator != null)
            {
                _animator.SetTrigger(AttackHash);
            }
            FireRadialRing(burstOrigin, 8, 22.5f, 12.5f, phase2LightColor, 3.0f);
            TriggerCameraShake(0.26f, 0.22f);

            yield return new WaitForSeconds(0.24f);
            _isPerformingAction = false;
        }

        private void ActivateForm(int formIndex)
        {
            _currentForm = formIndex == 2 ? 2 : 1;

            if (form1VisualRoot != null) form1VisualRoot.SetActive(_currentForm == 1);
            if (form2VisualRoot != null) form2VisualRoot.SetActive(_currentForm == 2);

            if (_currentForm == 2 && form2Renderer != null)
            {
                spriteRenderer = form2Renderer;
                _animator = form2Animator != null ? form2Animator : form2VisualRoot?.GetComponent<Animator>();
                _activeFacesLeft = form2FacesLeft;
                _activeFlipOffsetX = form2FlipOffsetX;
            }
            else if (form1Renderer != null)
            {
                spriteRenderer = form1Renderer;
                _animator = form1Animator != null ? form1Animator : form1VisualRoot?.GetComponent<Animator>();
                _activeFacesLeft = form1FacesLeft;
                _activeFlipOffsetX = 0f;
            }
            else
            {
                if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
                if (_animator == null) _animator = GetComponentInChildren<Animator>();
            }

            FacePlayer();
            UpdateFacingVisualOffset();
        }

        private void SpawnAbyssalSpell(Vector3 pos, bool dealDamage, Color tint, float scale)
        {
            if (abyssalSpellPrefab == null)
            {
                return;
            }

            BossAbyssalSpell spell = Instantiate(abyssalSpellPrefab, pos, Quaternion.identity);
            spell.Configure(dealDamage, tint, scale);
        }

        private void FireAimedFan(int count, float stepAngle, float speed, Color boltColor, float lifetime)
        {
            Vector2 origin = GetMuzzlePosition();
            Vector2 targetPos = PlayerTransform != null
                ? (Vector2)PlayerTransform.position + Vector2.up * 0.65f
                : origin + (GetFacingDirection() * Vector2.right * 6f);
            Vector2 aimDir = (targetPos - origin).normalized;

            float startAngle = -0.5f * (count - 1) * stepAngle;
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = RotateVector(aimDir, startAngle + i * stepAngle);
                SpawnBolt(origin, dir, speed, boltColor, lifetime);
            }
        }

        private void FireRadialRing(Vector3 origin, int count, float offsetDeg, float speed, Color boltColor, float lifetime)
        {
            float step = 360f / Mathf.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                float rad = (offsetDeg + i * step) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                SpawnBolt(origin, dir, speed, boltColor, lifetime);
            }
        }

        private void TrySpawnMinion()
        {
            if (minionPrefab == null)
            {
                return;
            }

            _spawnedMinions.RemoveAll(m => m == null);
            int minionCap = CurrentPhase >= 3 ? Mathf.Max(maxActiveMinions, 3) : maxActiveMinions;
            if (_spawnedMinions.Count >= minionCap)
            {
                return;
            }

            Vector3 spawnPos = new Vector3(14.5f, 8.5f, 0f);
            GameObject minion = Instantiate(minionPrefab, spawnPos, Quaternion.identity);
            _spawnedMinions.Add(minion);
            SimpleVfxSpawner.SpawnBurst(spawnPos, phase1LightColor, 12, 4.0f, 0.16f, 0.3f);
        }

        private void ClearSpawnedMinions()
        {
            for (int i = 0; i < _spawnedMinions.Count; i++)
            {
                if (_spawnedMinions[i] != null)
                {
                    SimpleVfxSpawner.SpawnBurst(_spawnedMinions[i].transform.position, phase1LightColor, 8, 3.2f, 0.15f, 0.25f);
                    Destroy(_spawnedMinions[i]);
                }
            }
            _spawnedMinions.Clear();
        }

        private void SpawnBolt(Vector3 pos, Vector2 dir, float speed, Color tint, float lifetime)
        {
            if (projectilePrefab == null)
            {
                return;
            }

            BossProjectile bolt = Instantiate(projectilePrefab, pos, Quaternion.identity);
            int dmg = stats != null ? stats.contactDamage : 1;
            bolt.Initialize(dir, speed, dmg, lifetime, tint);
        }

        private void ApplyPhaseVisuals(int phase)
        {
            CurrentPhase = phase;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = BaseSpriteColor;
            }

            if (auraLight != null)
            {
                auraLight.color = GetPhaseLightColor();
                auraLight.intensity = phase >= 3 ? 2.3f : (phase == 2 ? 1.85f : 1.4f);
            }
        }

        private Color GetPhaseLightColor()
        {
            return CurrentPhase >= 3
                ? phase3LightColor
                : (CurrentPhase == 2 ? phase2LightColor : phase1LightColor);
        }

        private int PickNextAttack()
        {
            int poolSize = CurrentPhase >= 3 ? 5 : (CurrentPhase == 2 ? 4 : 3);
            for (int attempt = 0; attempt < 6; attempt++)
            {
                int candidate = UnityEngine.Random.Range(0, poolSize);
                if (candidate != _lastAttackType)
                {
                    _lastAttackType = candidate;
                    return candidate;
                }
            }

            _lastAttackType = (_lastAttackType + 1) % poolSize;
            return _lastAttackType;
        }

        private void FacePlayer()
        {
            if (PlayerTransform == null || spriteRenderer == null)
            {
                return;
            }

            float dx = PlayerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.15f)
            {
                bool wantLeft = dx < 0f;
                spriteRenderer.flipX = _activeFacesLeft ? !wantLeft : wantLeft;
                UpdateFacingVisualOffset();
            }
        }

        private void UpdateFacingVisualOffset()
        {
            if (_currentForm == 2 && form2VisualRoot != null && spriteRenderer != null && _activeFlipOffsetX > 0.001f)
            {
                Vector3 lp = form2VisualRoot.transform.localPosition;
                lp.x = spriteRenderer.flipX ? _activeFlipOffsetX : -_activeFlipOffsetX;
                form2VisualRoot.transform.localPosition = lp;
            }
        }

        private int GetFacingDirection()
        {
            if (spriteRenderer == null)
            {
                return -1;
            }

            bool facingLeft = _activeFacesLeft ? !spriteRenderer.flipX : spriteRenderer.flipX;
            return facingLeft ? -1 : 1;
        }

        private Vector2 GetMuzzlePosition()
        {
            float dir = GetFacingDirection();
            return (Vector2)transform.position + new Vector2(dir * 0.9f, 1.15f);
        }

        private bool IsGroundedCheck()
        {
            if (Col == null)
            {
                return true;
            }

            Bounds b = Col.bounds;
            Vector2 origin = new Vector2(b.center.x, b.min.y + 0.08f);
            return Physics2D.Raycast(origin, Vector2.down, 0.25f, groundLayer).collider != null;
        }

        private static Vector2 RotateVector(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }

        private static void TriggerCameraShake(float amplitude, float duration)
        {
            var shake = FindAnyObjectByType<CameraShakeController>();
            if (shake != null)
            {
                shake.TriggerShake(amplitude, duration);
            }
        }
    }
}
