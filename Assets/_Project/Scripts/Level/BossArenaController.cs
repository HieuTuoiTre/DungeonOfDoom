using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DungeonOfDoom
{
    /// <summary>
    /// Coordinates the Stage 7 Cursed Dungeon Boss encounter, run state carry-over, and victory flow.
    /// </summary>
    public class BossArenaController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private ShadowLordBoss boss;
        [SerializeField] private BiomeTheme dungeonTheme;
        [SerializeField] private GameObject healthPickupPrefab;
        [SerializeField] private Vector3 phase2HealthSpawnPos = new Vector3(14.5f, 6.6f, 0f);
        [SerializeField] private float victoryDelay = 1.45f;

        private HUDController _hud;
        private bool _spawnedPhase2Heal;

        private void Start()
        {
            var run = RunProgressManager.EnsureInstance();
            if (run.CurrentStage < RunProgressManager.BossStageNumber)
            {
                run.ForceStageForTest(RunProgressManager.BossStageNumber, BiomeId.Dungeon);
            }

            if (boss == null)
            {
                boss = FindAnyObjectByType<ShadowLordBoss>();
            }

            ApplyDungeonAtmosphere();
            RestorePlayerAndScore(run);

            _hud = FindAnyObjectByType<HUDController>();
            if (_hud != null)
            {
                string biomeLabel = dungeonTheme != null ? dungeonTheme.displayName : "Cursed Dungeon";
                _hud.SetStageBanner(RunProgressManager.BossStageNumber, RunProgressManager.TotalNormalStages, biomeLabel);
                if (boss != null)
                {
                    _hud.BindBoss(boss, "DARK SORCERER");
                }
            }

            if (boss != null)
            {
                boss.OnTransformationStarted += HandleTransformationStarted;
                boss.OnPhaseChanged += HandlePhaseChanged;
                boss.OnBossDefeated += HandleBossDefeated;
            }
        }

        private void OnDestroy()
        {
            if (boss != null)
            {
                boss.OnTransformationStarted -= HandleTransformationStarted;
                boss.OnPhaseChanged -= HandlePhaseChanged;
                boss.OnBossDefeated -= HandleBossDefeated;
            }
        }

        private void ApplyDungeonAtmosphere()
        {
            if (dungeonTheme == null)
            {
                return;
            }

            var cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = dungeonTheme.skyColor;
            }

            foreach (var light2D in FindObjectsByType<Light2D>())
            {
                if (light2D.lightType == Light2D.LightType.Global)
                {
                    light2D.color = dungeonTheme.ambientLightColor;
                    light2D.intensity = dungeonTheme.ambientLightIntensity;
                }
            }
        }

        private void RestorePlayerAndScore(RunProgressManager run)
        {
            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.ResetScore();
                ScoreManager.Instance.AddScore(run.SavedScore);
            }

            var player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                return;
            }

            player.transform.position = new Vector3(3.5f, 1.5f, 0f);
            if (player.TryGetComponent(out PlayerMotor motor))
            {
                motor.SetGravityDirection(1);
            }
            if (player.TryGetComponent(out PlayerHealth health))
            {
                health.SetCurrentHealth(run.SavedHealth);
            }
            if (player.TryGetComponent(out PlayerWeaponController weaponCtrl) && run.SavedWeapons.Count > 0)
            {
                weaponCtrl.SetUnlockedWeapons(run.SavedWeapons);
            }
        }

        private void HandleTransformationStarted()
        {
            if (_hud != null)
            {
                _hud.SetBossTitle("AWAKENING...");
                _hud.ShowToast("THE SORCERER AWAKENS HIS TRUE FORM!", 1.8f);
            }
        }

        private void HandlePhaseChanged(int phase)
        {
            if (phase < 2)
            {
                return;
            }

            if (_hud != null)
            {
                _hud.SetBossTitle("BRINGER OF DEATH");
            }

            if (phase >= 3)
            {
                if (_hud != null)
                {
                    _hud.ShowToast("BRINGER OF DEATH OVERDRIVE! PHASE III", 1.8f);
                }

                var shake = FindAnyObjectByType<CameraShakeController>();
                if (shake != null)
                {
                    shake.TriggerShake(0.35f, 0.35f);
                }
                return;
            }

            if (_hud != null)
            {
                _hud.ShowToast("BRINGER OF DEATH AWAKENED! PHASE II", 1.8f);
            }

            if (!_spawnedPhase2Heal && healthPickupPrefab != null)
            {
                _spawnedPhase2Heal = true;
                Instantiate(healthPickupPrefab, phase2HealthSpawnPos, Quaternion.identity);
                SimpleVfxSpawner.SpawnBurst(phase2HealthSpawnPos, new Color(0.35f, 1f, 0.55f, 1f), 14, 4.2f, 0.2f, 0.35f);
            }
        }

        private void HandleBossDefeated()
        {
            if (_hud != null)
            {
                _hud.ShowToast("BRINGER OF DEATH DEFEATED!", 1.8f);
            }

            StartCoroutine(VictoryRoutine());
        }

        private IEnumerator VictoryRoutine()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, victoryDelay));
            AudioHook.RaiseVictory();
            LevelFlowEvents.RaiseLevelCompleted();
        }
    }
}
