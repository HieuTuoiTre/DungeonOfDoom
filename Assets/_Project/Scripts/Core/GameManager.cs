using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonOfDoom
{
    public enum GameState
    {
        Playing,
        Paused,
        Victory,
        GameOver
    }

    /// <summary>
    /// Coordinates high-level game states (Playing, Paused, Victory, GameOver) and level restarts.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Tooltip("Auto-reloads the level on Victory/GameOver in M2 before M3 UI screens are attached.")]
        [SerializeField] private bool autoReloadOnEnd = true;
        [SerializeField] private float autoReloadDelay = 1.35f;

        private Coroutine _reloadCoroutine;
        private PlayerInputReader _playerInput;

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public event Action<GameState> OnGameStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
        }

        private void Start()
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null && player.TryGetComponent(out _playerInput))
            {
                _playerInput.OnPausePressed += TogglePause;
            }
        }

        private void OnEnable()
        {
            LevelFlowEvents.OnPlayerDefeated += HandlePlayerDefeated;
            LevelFlowEvents.OnLevelCompleted += HandleLevelCompleted;
        }

        private void OnDisable()
        {
            LevelFlowEvents.OnPlayerDefeated -= HandlePlayerDefeated;
            LevelFlowEvents.OnLevelCompleted -= HandleLevelCompleted;
        }

        private void OnDestroy()
        {
            if (_playerInput != null)
            {
                _playerInput.OnPausePressed -= TogglePause;
            }

            Time.timeScale = 1f;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetAutoReloadOnEnd(bool enabled) => autoReloadOnEnd = enabled;

        public void TogglePause()
        {
            if (CurrentState == GameState.Victory || CurrentState == GameState.GameOver)
            {
                return;
            }

            SetPaused(CurrentState != GameState.Paused);
        }

        public void SetPaused(bool paused)
        {
            if (CurrentState == GameState.Victory || CurrentState == GameState.GameOver)
            {
                return;
            }

            CurrentState = paused ? GameState.Paused : GameState.Playing;
            Time.timeScale = paused ? 0f : 1f;
            if (paused)
            {
                Cursor.visible = true;
            }

            var player = GameObject.FindWithTag("Player");
            if (player != null && player.TryGetComponent(out PlayerInputReader input))
            {
                input.SetGameplayEnabled(!paused);
            }

            OnGameStateChanged?.Invoke(CurrentState);
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            RunProgressManager.EnsureInstance().StartNewRun();
            SceneManager.LoadScene("Level01_Dungeon");
        }

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            Cursor.visible = true;
            SceneManager.LoadScene("MainMenu");
        }

        public static void LoadGameplayLevel()
        {
            Time.timeScale = 1f;
            RunProgressManager.EnsureInstance().StartNewRun();
            SceneManager.LoadScene("Level01_Dungeon");
        }

        private void HandlePlayerDefeated()
        {
            TransitionToEndState(GameState.GameOver);
        }

        private void HandleLevelCompleted()
        {
            TransitionToEndState(GameState.Victory);
        }

        private void TransitionToEndState(GameState endState)
        {
            if (CurrentState == GameState.Victory || CurrentState == GameState.GameOver)
            {
                return;
            }

            CurrentState = endState;
            Time.timeScale = 1f;
            Cursor.visible = true;
            FreezePlayer();
            OnGameStateChanged?.Invoke(CurrentState);

            if (autoReloadOnEnd && _reloadCoroutine == null)
            {
                _reloadCoroutine = StartCoroutine(ReloadAfterDelay());
            }
        }

        private void FreezePlayer()
        {
            var player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                return;
            }

            if (player.TryGetComponent(out PlayerInputReader input))
            {
                input.SetGameplayEnabled(false);
            }
            if (player.TryGetComponent(out PlayerMotor motor))
            {
                motor.SetFrozen(true);
            }
        }

        private IEnumerator ReloadAfterDelay()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, autoReloadDelay));
            RestartLevel();
        }
    }
}
