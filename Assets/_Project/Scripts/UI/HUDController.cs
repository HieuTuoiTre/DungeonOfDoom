using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Binds player health, score, dash cooldown, timed invincibility, and weapon slots to the gameplay HUD.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Serializable]
        public class WeaponSlotView
        {
            public GameObject root;
            public UnityEngine.UI.Image borderImage;
            public UnityEngine.UI.Image swatchImage;
            public TMPro.TMP_Text keyText;
            public TMPro.TMP_Text nameText;
            public CanvasGroup canvasGroup;
        }

        [Header("Health")]
        [SerializeField] private UnityEngine.UI.Image[] heartIcons;
        [SerializeField] private Color fullHeartColor = new Color32(230, 57, 70, 255);
        [SerializeField] private Color emptyHeartColor = new Color32(62, 56, 84, 180);

        [Header("Score")]
        [SerializeField] private TMPro.TMP_Text scoreValueText;

        [Header("Dash & Invincibility")]
        [SerializeField] private UnityEngine.UI.Image dashFillBar;
        [SerializeField] private TMPro.TMP_Text dashLabelText;
        [SerializeField] private GameObject invincibleBadgeRoot;
        [SerializeField] private UnityEngine.UI.Image invincibleFillBar;
        [SerializeField] private TMPro.TMP_Text invincibleTimerText;

        [Header("Weapons")]
        [SerializeField] private WeaponSlotView[] weaponSlots;
        [SerializeField] private WeaponData[] allKnownWeapons;
        [SerializeField] private Color activeSlotBorderColor = new Color32(244, 185, 66, 255);
        [SerializeField] private Color inactiveSlotBorderColor = new Color32(86, 82, 122, 255);

        [Header("Stage Banner & Toast")]
        [SerializeField] private TMPro.TMP_Text stageBadgeText;
        [SerializeField] private TMPro.TMP_Text stageToastText;
        [SerializeField] private CanvasGroup stageToastGroup;

        [Header("Boss Health Bar")]
        [SerializeField] private GameObject bossHealthPanelRoot;
        [SerializeField] private UnityEngine.UI.Image bossHealthFillBar;
        [SerializeField] private TMPro.TMP_Text bossNameText;
        [SerializeField] private TMPro.TMP_Text bossHpText;
        [SerializeField] private TMPro.TMP_Text bossPhaseText;
        [SerializeField] private Color bossPhase1BarColor = new Color32(158, 72, 232, 255);
        [SerializeField] private Color bossPhase2BarColor = new Color32(230, 52, 86, 255);
        [SerializeField] private Color bossPhase3BarColor = new Color32(255, 115, 36, 255);

        private PlayerHealth _playerHealth;
        private PlayerMotor _playerMotor;
        private PlayerWeaponController _weaponController;
        private ScoreManager _scoreManager;
        private ShadowLordBoss _boundBoss;
        private Coroutine _toastCoroutine;

        private void Start()
        {
            if (bossHealthPanelRoot != null && _boundBoss == null)
            {
                bossHealthPanelRoot.SetActive(false);
            }
            BindGameplaySystems();
        }

        private void OnDestroy()
        {
            if (_playerHealth != null)
            {
                _playerHealth.OnHealthChanged -= RefreshHealth;
                _playerHealth.OnTimedInvincibilityChanged -= RefreshInvincibility;
            }

            if (_weaponController != null)
            {
                _weaponController.OnWeaponStateChanged -= RefreshWeapons;
            }

            if (_scoreManager != null)
            {
                _scoreManager.OnScoreChanged -= RefreshScore;
            }

            if (_boundBoss != null)
            {
                _boundBoss.OnBossHealthChanged -= RefreshBossHealth;
                _boundBoss = null;
            }
        }

        private void Update()
        {
            if (_playerMotor != null && dashFillBar != null)
            {
                float progress = _playerMotor.DashCooldownProgress;
                dashFillBar.fillAmount = progress;
                if (dashLabelText != null)
                {
                    dashLabelText.text = progress >= 0.999f ? "DASH READY" : "DASH CHARGING";
                }
            }
        }

        private void BindGameplaySystems()
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                if (player.TryGetComponent(out _playerHealth))
                {
                    _playerHealth.OnHealthChanged += RefreshHealth;
                    _playerHealth.OnTimedInvincibilityChanged += RefreshInvincibility;
                    RefreshHealth(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
                    RefreshInvincibility(_playerHealth.TimedInvincibilityRemaining, _playerHealth.TimedInvincibilityDuration);
                }

                _playerMotor = player.GetComponent<PlayerMotor>();

                if (player.TryGetComponent(out _weaponController))
                {
                    _weaponController.OnWeaponStateChanged += RefreshWeapons;
                    RefreshWeapons(_weaponController.CurrentWeaponIndex, _weaponController.UnlockedWeapons);
                }
            }

            _scoreManager = ScoreManager.Instance != null ? ScoreManager.Instance : FindAnyObjectByType<ScoreManager>();
            if (_scoreManager != null)
            {
                _scoreManager.OnScoreChanged += RefreshScore;
                RefreshScore(_scoreManager.CurrentScore);
            }
            else
            {
                RefreshScore(0);
            }
        }

        public void RefreshHealth(int current, int max)
        {
            if (heartIcons == null)
            {
                return;
            }

            for (int i = 0; i < heartIcons.Length; i++)
            {
                if (heartIcons[i] == null)
                {
                    continue;
                }

                bool filled = i < current;
                heartIcons[i].color = filled ? fullHeartColor : emptyHeartColor;
                heartIcons[i].transform.localScale = filled ? Vector3.one : new Vector3(0.86f, 0.86f, 1f);
            }
        }

        public void RefreshScore(int score)
        {
            if (scoreValueText != null)
            {
                scoreValueText.text = score.ToString("N0");
            }
        }

        public void RefreshInvincibility(float remaining, float duration)
        {
            bool active = remaining > 0.01f;
            if (invincibleBadgeRoot != null)
            {
                invincibleBadgeRoot.SetActive(active);
            }

            if (!active)
            {
                return;
            }

            if (invincibleFillBar != null)
            {
                invincibleFillBar.fillAmount = duration > 0f ? Mathf.Clamp01(remaining / duration) : 0f;
            }

            if (invincibleTimerText != null)
            {
                invincibleTimerText.text = $"INVINCIBLE {remaining:0.0}s";
            }
        }

        public void RefreshWeapons(int activeIndex, IReadOnlyList<WeaponData> unlocked)
        {
            if (weaponSlots == null)
            {
                return;
            }

            WeaponData activeWeapon = unlocked != null && activeIndex >= 0 && activeIndex < unlocked.Count
                ? unlocked[activeIndex]
                : null;

            for (int i = 0; i < weaponSlots.Length; i++)
            {
                WeaponSlotView slot = weaponSlots[i];
                if (slot == null || slot.root == null)
                {
                    continue;
                }

                WeaponData known = allKnownWeapons != null && i < allKnownWeapons.Length ? allKnownWeapons[i] : null;
                bool isUnlocked = known != null && ContainsWeapon(unlocked, known);
                bool isActive = known != null && known == activeWeapon;

                if (slot.keyText != null)
                {
                    slot.keyText.text = $"[{i + 1}]";
                }

                if (slot.nameText != null)
                {
                    slot.nameText.text = known != null ? known.weaponName.ToUpperInvariant() : "---";
                }

                if (slot.swatchImage != null && known != null)
                {
                    slot.swatchImage.color = known.accentColor;
                }

                if (slot.borderImage != null)
                {
                    slot.borderImage.color = isActive ? activeSlotBorderColor : inactiveSlotBorderColor;
                }

                if (slot.canvasGroup != null)
                {
                    slot.canvasGroup.alpha = isUnlocked ? (isActive ? 1f : 0.78f) : 0.32f;
                }
            }
        }

        private static bool ContainsWeapon(IReadOnlyList<WeaponData> list, WeaponData target)
        {
            if (list == null || target == null)
            {
                return false;
            }

            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == target)
                {
                    return true;
                }
            }

            return false;
        }

        public void SetStageBanner(int stage, int totalStages, string biomeName)
        {
            string label = stage > totalStages
                ? $"FINAL BOSS  •  {biomeName.ToUpperInvariant()}"
                : $"STAGE {stage} / {totalStages}  •  {biomeName.ToUpperInvariant()}";

            if (stageBadgeText != null)
            {
                stageBadgeText.text = label;
            }

            ShowToast(label, 1.8f);
        }

        public void ShowToast(string message, float duration = 1.2f)
        {
            if (stageToastText == null || stageToastGroup == null)
            {
                return;
            }

            stageToastText.text = message;
            if (_toastCoroutine != null)
            {
                StopCoroutine(_toastCoroutine);
            }
            _toastCoroutine = StartCoroutine(ToastRoutine(duration));
        }

        private System.Collections.IEnumerator ToastRoutine(float duration)
        {
            stageToastGroup.gameObject.SetActive(true);
            stageToastGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, duration));
            stageToastGroup.alpha = 0f;
            stageToastGroup.gameObject.SetActive(false);
            _toastCoroutine = null;
        }

        public void BindBoss(ShadowLordBoss boss, string bossTitle)
        {
            if (_boundBoss != null)
            {
                _boundBoss.OnBossHealthChanged -= RefreshBossHealth;
            }

            _boundBoss = boss;
            if (_boundBoss == null)
            {
                HideBossBar();
                return;
            }

            _boundBoss.OnBossHealthChanged += RefreshBossHealth;
            if (bossHealthPanelRoot != null)
            {
                bossHealthPanelRoot.SetActive(true);
            }

            if (bossNameText != null)
            {
                bossNameText.text = string.IsNullOrEmpty(bossTitle) ? "SHADOW LORD" : bossTitle.ToUpperInvariant();
            }

            RefreshBossHealth(_boundBoss.CurrentHealth, _boundBoss.MaxHealth, _boundBoss.CurrentPhase);
        }

        public void SetBossTitle(string bossTitle)
        {
            if (bossNameText != null && !string.IsNullOrEmpty(bossTitle))
            {
                bossNameText.text = bossTitle.ToUpperInvariant();
            }
        }

        public void RefreshBossHealth(int current, int max, int phase)
        {
            int clampedMax = Mathf.Max(1, max);
            int clampedCurrent = Mathf.Clamp(current, 0, clampedMax);

            if (bossHealthFillBar != null)
            {
                bossHealthFillBar.fillAmount = (float)clampedCurrent / clampedMax;
                bossHealthFillBar.color = phase >= 3
                    ? bossPhase3BarColor
                    : (phase == 2 ? bossPhase2BarColor : bossPhase1BarColor);
            }

            if (bossHpText != null)
            {
                bossHpText.text = $"{clampedCurrent} / {clampedMax}";
            }

            if (bossPhaseText != null)
            {
                bossPhaseText.text = phase >= 3 ? "PHASE III" : (phase == 2 ? "PHASE II" : "PHASE I");
            }
        }

        public void HideBossBar()
        {
            if (bossHealthPanelRoot != null)
            {
                bossHealthPanelRoot.SetActive(false);
            }
        }
    }
}
