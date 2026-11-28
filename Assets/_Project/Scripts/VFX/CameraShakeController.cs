using Unity.Cinemachine;
using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Adds subtle decaying camera shake to CinemachinePositionComposer on gameplay juice events.
    /// </summary>
    public class CameraShakeController : MonoBehaviour
    {
        [SerializeField] private CinemachinePositionComposer positionComposer;

        private Vector3 _baseOffset;
        private float _amplitude;
        private float _duration;
        private float _timer;

        private void Awake()
        {
            if (positionComposer == null)
            {
                positionComposer = GetComponent<CinemachinePositionComposer>();
            }
            if (positionComposer != null)
            {
                _baseOffset = positionComposer.TargetOffset;
            }
        }

        private void OnEnable()
        {
            AudioHook.OnHurt += HandleHurt;
            AudioHook.OnShoot += HandleShoot;
            AudioHook.OnDash += HandleDash;
            AudioHook.OnGravityFlip += HandleGravityFlip;
        }

        private void OnDisable()
        {
            AudioHook.OnHurt -= HandleHurt;
            AudioHook.OnShoot -= HandleShoot;
            AudioHook.OnDash -= HandleDash;
            AudioHook.OnGravityFlip -= HandleGravityFlip;

            if (positionComposer != null)
            {
                positionComposer.TargetOffset = _baseOffset;
            }
        }

        private void LateUpdate()
        {
            if (positionComposer == null)
            {
                return;
            }

            if (_timer > 0f)
            {
                _timer = Mathf.Max(0f, _timer - Time.unscaledDeltaTime);
                float ratio = _duration > 0f ? _timer / _duration : 0f;
                float currentAmp = _amplitude * ratio;
                Vector2 offset2D = Random.insideUnitCircle * currentAmp;
                positionComposer.TargetOffset = _baseOffset + new Vector3(offset2D.x, offset2D.y, 0f);
            }
            else if (positionComposer.TargetOffset != _baseOffset)
            {
                positionComposer.TargetOffset = _baseOffset;
            }
        }

        public void TriggerShake(float amplitude, float duration)
        {
            if (amplitude >= _amplitude || _timer <= 0f)
            {
                _amplitude = amplitude;
                _duration = Mathf.Max(0.01f, duration);
                _timer = _duration;
            }
        }

        private void HandleHurt() => TriggerShake(0.26f, 0.18f);
        private void HandleShoot() => TriggerShake(0.05f, 0.05f);
        private void HandleDash() => TriggerShake(0.09f, 0.08f);
        private void HandleGravityFlip() => TriggerShake(0.15f, 0.12f);
    }
}
