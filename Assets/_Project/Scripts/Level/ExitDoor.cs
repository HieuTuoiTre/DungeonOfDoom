using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonOfDoom
{
    /// <summary>
    /// Level exit portal that halts the Fire Wall, advances stage progress across 6 biomes, or triggers Boss/Victory.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ExitDoor : MonoBehaviour
    {
        [SerializeField] private float stageTransitionDelay = 0.85f;
        private bool _completed;

        private void Reset()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_completed || !other.CompareTag("Player"))
            {
                return;
            }

            _completed = true;
            var fireWall = FindAnyObjectByType<FireWallController>();
            if (fireWall != null)
            {
                fireWall.StopWall();
            }

            AudioHook.RaiseVictory();

            var run = RunProgressManager.EnsureInstance();
            if (run.CurrentStage >= RunProgressManager.BossStageNumber)
            {
                LevelFlowEvents.RaiseLevelCompleted();
                return;
            }

            int score = ScoreManager.Instance != null ? ScoreManager.Instance.CurrentScore : run.SavedScore;
            int hp = 5;
            int maxHp = 5;
            if (other.TryGetComponent(out PlayerHealth health))
            {
                hp = health.CurrentHealth;
                maxHp = health.MaxHealth;
            }

            var weaponCtrl = other.GetComponent<PlayerWeaponController>();
            bool reachedBoss = run.AdvanceAfterStageClear(score, hp, maxHp, weaponCtrl != null ? weaponCtrl.UnlockedWeapons : null);

            if (other.TryGetComponent(out PlayerInputReader input))
            {
                input.SetGameplayEnabled(false);
            }
            if (other.TryGetComponent(out PlayerMotor motor))
            {
                motor.SetFrozen(true);
            }

            var hud = FindAnyObjectByType<HUDController>();
            if (hud != null)
            {
                string msg = reachedBoss ? "ENTERING DUNGEON BOSS..." : "STAGE CLEAR! +1 HEART";
                hud.ShowToast(msg, stageTransitionDelay);
            }

            StartCoroutine(LoadNextStageRoutine(reachedBoss));
        }

        private IEnumerator LoadNextStageRoutine(bool reachedBoss)
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, stageTransitionDelay));
            Time.timeScale = 1f;

            if (reachedBoss && Application.CanStreamedLevelBeLoaded("BossArena_Dungeon"))
            {
                SceneManager.LoadScene("BossArena_Dungeon");
                yield break;
            }

            if (reachedBoss)
            {
                LevelFlowEvents.RaiseLevelCompleted();
                yield break;
            }

            SceneManager.LoadScene("Level01_Dungeon");
        }
    }
}
