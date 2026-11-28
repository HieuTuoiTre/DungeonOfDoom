using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Base trigger pickup with gentle idle bobbing and automatic score/audio hooks.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public abstract class PickupBase : MonoBehaviour
    {
        [SerializeField] private int scoreBonus = 25;
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobSpeed = 3.5f;

        private Vector3 _startPosition;
        private bool _collected;

        protected virtual void Reset()
        {
            GetComponent<CircleCollider2D>().isTrigger = true;
        }

        protected virtual void Start()
        {
            _startPosition = transform.position;
        }

        protected virtual void Update()
        {
            float offsetY = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.position = _startPosition + new Vector3(0f, offsetY, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || !other.CompareTag("Player"))
            {
                return;
            }

            if (!TryApply(other.gameObject))
            {
                return;
            }

            _collected = true;
            SimpleVfxSpawner.SpawnBurst(transform.position, new Color(0.45f, 0.95f, 1f, 1f), 10, 3.8f, 0.14f, 0.35f);
            if (ScoreManager.Instance != null && scoreBonus > 0)
            {
                ScoreManager.Instance.AddScore(scoreBonus);
            }

            AudioHook.RaisePickup();
            Destroy(gameObject);
        }

        protected abstract bool TryApply(GameObject player);
    }
}
