using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Controls 360-degree mouse aiming, firing spread projectiles, and switching unlocked weapons.
    /// </summary>
    public class PlayerWeaponController : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Transform weaponPivot;
        [SerializeField] private Transform firePoint;
        [SerializeField] private SpriteRenderer weaponSpriteRenderer;
        [SerializeField] private List<WeaponData> unlockedWeapons = new List<WeaponData>();

        private Camera _mainCamera;
        private float _nextFireTime;
        private Vector2 _aimDirection = Vector2.right;

        public int CurrentWeaponIndex { get; private set; }
        public IReadOnlyList<WeaponData> UnlockedWeapons => unlockedWeapons;
        public WeaponData CurrentWeapon =>
            unlockedWeapons != null && CurrentWeaponIndex >= 0 && CurrentWeaponIndex < unlockedWeapons.Count
                ? unlockedWeapons[CurrentWeaponIndex]
                : null;

        public event Action<int, IReadOnlyList<WeaponData>> OnWeaponStateChanged;

        private void Awake()
        {
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (motor == null) motor = GetComponent<PlayerMotor>();
        }

        private void Start()
        {
            _mainCamera = Camera.main;
            ApplyWeaponVisuals();
            OnWeaponStateChanged?.Invoke(CurrentWeaponIndex, unlockedWeapons);
        }

        private void OnEnable()
        {
            if (inputReader == null)
            {
                return;
            }

            inputReader.OnWeaponSlotRequested += SelectWeapon;
            inputReader.OnWeaponScroll += CycleWeapon;
        }

        private void OnDisable()
        {
            if (inputReader == null)
            {
                return;
            }

            inputReader.OnWeaponSlotRequested -= SelectWeapon;
            inputReader.OnWeaponScroll -= CycleWeapon;
        }

        private void Update()
        {
            if (inputReader == null)
            {
                return;
            }

            UpdateAim();

            if (inputReader.IsFireHeld && Time.time >= _nextFireTime)
            {
                TryFire();
            }
        }

        private void UpdateAim()
        {
            if (weaponPivot == null)
            {
                return;
            }

            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
                if (_mainCamera == null)
                {
                    return;
                }
            }

            Vector2 screenPos = inputReader.AimScreenPosition;
            if (screenPos.sqrMagnitude > 1f)
            {
                float depth = Mathf.Abs(_mainCamera.transform.position.z - weaponPivot.position.z);
                Vector3 worldPos = _mainCamera.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, depth));
                worldPos.z = weaponPivot.position.z;

                Vector2 delta = (Vector2)(worldPos - weaponPivot.position);
                if (delta.sqrMagnitude > 0.0004f)
                {
                    _aimDirection = delta.normalized;
                }
            }

            float angle = Mathf.Atan2(_aimDirection.y, _aimDirection.x) * Mathf.Rad2Deg;
            weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle);

            if (weaponSpriteRenderer != null)
            {
                weaponSpriteRenderer.flipY = _aimDirection.x < 0f;
            }

            if (motor != null && !motor.IsDashing && Mathf.Abs(_aimDirection.x) > 0.05f)
            {
                if (inputReader.IsFireHeld || Mathf.Abs(inputReader.MoveInput.x) < 0.05f)
                {
                    motor.SetFacingDirection(_aimDirection.x > 0f ? 1 : -1);
                }
            }
        }

        private void TryFire()
        {
            WeaponData weapon = CurrentWeapon;
            if (weapon == null || weapon.projectilePrefab == null || firePoint == null)
            {
                return;
            }

            float interval = weapon.fireRate > 0f ? 1f / weapon.fireRate : 0.2f;
            _nextFireTime = Time.time + interval;

            int count = Mathf.Max(1, weapon.pelletsPerShot);
            float baseAngle = Mathf.Atan2(_aimDirection.y, _aimDirection.x) * Mathf.Rad2Deg;

            for (int i = 0; i < count; i++)
            {
                float offsetAngle = count == 1
                    ? 0f
                    : Mathf.Lerp(-weapon.spreadAngle * 0.5f, weapon.spreadAngle * 0.5f, (float)i / (count - 1));

                float rad = (baseAngle + offsetAngle) * Mathf.Deg2Rad;
                Vector2 shotDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                Projectile proj = Instantiate(weapon.projectilePrefab, firePoint.position, Quaternion.identity);
                proj.Initialize(
                    shotDir,
                    weapon.projectileSpeed,
                    weapon.damage,
                    weapon.projectileLifetime,
                    weapon.damageType,
                    weapon.accentColor
                );
            }

            AudioHook.RaiseShoot();
        }

        public void SelectWeapon(int index)
        {
            if (unlockedWeapons == null || index < 0 || index >= unlockedWeapons.Count)
            {
                return;
            }

            if (CurrentWeaponIndex == index)
            {
                return;
            }

            CurrentWeaponIndex = index;
            ApplyWeaponVisuals();
            AudioHook.RaiseWeaponSwitch();
            OnWeaponStateChanged?.Invoke(CurrentWeaponIndex, unlockedWeapons);
        }

        public void CycleWeapon(int delta)
        {
            if (unlockedWeapons == null || unlockedWeapons.Count <= 1)
            {
                return;
            }

            int count = unlockedWeapons.Count;
            int nextIndex = ((CurrentWeaponIndex + delta) % count + count) % count;
            SelectWeapon(nextIndex);
        }

        public void UnlockWeapon(WeaponData weapon, bool autoEquip = true)
        {
            if (weapon == null)
            {
                return;
            }

            int existingIndex = unlockedWeapons.IndexOf(weapon);
            if (existingIndex < 0)
            {
                unlockedWeapons.Add(weapon);
                existingIndex = unlockedWeapons.Count - 1;
            }

            if (autoEquip)
            {
                CurrentWeaponIndex = existingIndex;
                ApplyWeaponVisuals();
                AudioHook.RaiseWeaponSwitch();
            }

            OnWeaponStateChanged?.Invoke(CurrentWeaponIndex, unlockedWeapons);
        }

        public void SetUnlockedWeapons(IReadOnlyList<WeaponData> weapons)
        {
            if (weapons == null || weapons.Count == 0)
            {
                return;
            }

            unlockedWeapons.Clear();
            for (int i = 0; i < weapons.Count; i++)
            {
                if (weapons[i] != null && !unlockedWeapons.Contains(weapons[i]))
                {
                    unlockedWeapons.Add(weapons[i]);
                }
            }

            CurrentWeaponIndex = Mathf.Clamp(CurrentWeaponIndex, 0, Mathf.Max(0, unlockedWeapons.Count - 1));
            ApplyWeaponVisuals();
            OnWeaponStateChanged?.Invoke(CurrentWeaponIndex, unlockedWeapons);
        }

        private void ApplyWeaponVisuals()
        {
            if (weaponSpriteRenderer != null && CurrentWeapon != null)
            {
                weaponSpriteRenderer.color = CurrentWeapon.accentColor;
            }
        }
    }
}
