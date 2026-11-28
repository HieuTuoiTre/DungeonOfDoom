using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Advancing Fire Wall with gentle rubber-banding behind the player and instant-kill contact.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class FireWallController : MonoBehaviour
    {
        [Header("Target & Pacing")]
        [SerializeField] private Transform playerTarget;
        [SerializeField] private float baseSpeed = 2.6f;
        [SerializeField] private float maxCatchupSpeed = 6.2f;
        [SerializeField] private float rubberBandStartDistance = 12f;
        [SerializeField] private float rubberBandMaxDistance = 22f;
        [SerializeField] private float startDelay = 1.5f;

        [Header("Visuals")]
        [SerializeField] private Transform visualColumn;

        private float _delayTimer;
        private Vector3 _baseVisualScale = Vector3.one;

        public bool IsStopped { get; private set; }
        public float CurrentSpeed { get; private set; }

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            _delayTimer = startDelay;
            if (visualColumn != null)
            {
                _baseVisualScale = visualColumn.localScale;
            }
        }

        private void Start()
        {
            if (playerTarget == null)
            {
                var player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    playerTarget = player.transform;
                }
            }
        }

        private void Update()
        {
            AnimateVisual();

            if (IsStopped)
            {
                CurrentSpeed = 0f;
                return;
            }

            if (_delayTimer > 0f)
            {
                _delayTimer -= Time.deltaTime;
                CurrentSpeed = 0f;
                return;
            }

            float speed = baseSpeed;
            if (playerTarget != null)
            {
                float distance = playerTarget.position.x - transform.position.x;
                if (distance > rubberBandStartDistance)
                {
                    float span = Mathf.Max(1f, rubberBandMaxDistance - rubberBandStartDistance);
                    float t = Mathf.Clamp01((distance - rubberBandStartDistance) / span);
                    speed = Mathf.Lerp(baseSpeed, maxCatchupSpeed, t);
                }
            }

            CurrentSpeed = speed;
            transform.position += Vector3.right * (speed * Time.deltaTime);
        }

        public void StopWall()
        {
            IsStopped = true;
            CurrentSpeed = 0f;
        }

        public void ConfigurePacing(Transform target, float newBaseSpeed, float newMaxSpeed, float newStartDelay)
        {
            playerTarget = target;
            baseSpeed = newBaseSpeed;
            maxCatchupSpeed = newMaxSpeed;
            startDelay = newStartDelay;
            _delayTimer = newStartDelay;
            IsStopped = false;
        }

        private void AnimateVisual()
        {
            if (visualColumn == null)
            {
                return;
            }

            float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 14f);
            float bobY = 0.12f * Mathf.Sin(Time.time * 9f);
            visualColumn.localScale = new Vector3(_baseVisualScale.x * pulse, _baseVisualScale.y, _baseVisualScale.z);
            visualColumn.localPosition = new Vector3(0f, bobY, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            var damageable = other.GetComponent<IDamageable>() ?? other.GetComponentInParent<IDamageable>();
            damageable?.TakeDamage(999, Vector2.right * 6f, DamageType.InstantKill);
        }
    }
}
