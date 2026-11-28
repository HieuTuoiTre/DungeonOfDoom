using System.Collections;
using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Ceiling trap that telegraphs briefly and drops an arrow when the player passes underneath.
    /// </summary>
    public class FallingArrowTrap : MonoBehaviour
    {
        [SerializeField] private GameObject arrowPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private float triggerHorizontalRange = 2.8f;
        [SerializeField] private float triggerVerticalRange = 11f;
        [SerializeField] private float telegraphDelay = 0.25f;
        [SerializeField] private float cooldown = 2.4f;
        [SerializeField] private float arrowLifetime = 3.0f;
        [SerializeField] private SpriteRenderer trapRenderer;

        private Transform _player;
        private float _cooldownTimer;
        private bool _isTelegraphing;

        private void Start()
        {
            if (trapRenderer == null)
            {
                trapRenderer = GetComponent<SpriteRenderer>();
            }

            var playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                _player = playerObj.transform;
            }
        }

        private void Update()
        {
            if (_cooldownTimer > 0f)
            {
                _cooldownTimer = Mathf.Max(0f, _cooldownTimer - Time.deltaTime);
            }

            if (_isTelegraphing || _cooldownTimer > 0f || _player == null || arrowPrefab == null)
            {
                return;
            }

            float dx = Mathf.Abs(_player.position.x - transform.position.x);
            float dy = transform.position.y - _player.position.y;
            if (dx <= triggerHorizontalRange && dy >= 0.3f && dy <= triggerVerticalRange)
            {
                StartCoroutine(FireRoutine());
            }
        }

        private IEnumerator FireRoutine()
        {
            _isTelegraphing = true;
            if (trapRenderer != null)
            {
                trapRenderer.color = new Color(1f, 0.45f, 0.25f, 1f);
            }

            yield return new WaitForSeconds(telegraphDelay);

            if (trapRenderer != null)
            {
                trapRenderer.color = Color.white;
            }

            Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position + Vector3.down * 0.6f;
            var arrow = Instantiate(arrowPrefab, pos, Quaternion.identity);
            Destroy(arrow, arrowLifetime);

            _cooldownTimer = cooldown;
            _isTelegraphing = false;
        }
    }
}
