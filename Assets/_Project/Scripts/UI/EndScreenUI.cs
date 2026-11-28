using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Displays Victory or Game Over results with final score and replay/menu navigation.
    /// </summary>
    public class EndScreenUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private UnityEngine.UI.Image accentBar;
        [SerializeField] private TMPro.TMP_Text titleText;
        [SerializeField] private TMPro.TMP_Text subtitleText;
        [SerializeField] private TMPro.TMP_Text finalScoreText;
        [SerializeField] private UnityEngine.UI.Button playAgainButton;
        [SerializeField] private UnityEngine.UI.Button mainMenuButton;

        [Header("Colors")]
        [SerializeField] private Color victoryColor = new Color32(74, 222, 128, 255);
        [SerializeField] private Color gameOverColor = new Color32(230, 57, 70, 255);

        private GameManager _gameManager;

        private void Awake()
        {
            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(HandlePlayAgainClicked);
            }
            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
            }
        }

        private void Start()
        {
            _gameManager = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            if (_gameManager != null)
            {
                _gameManager.OnGameStateChanged += HandleGameStateChanged;
                HandleGameStateChanged(_gameManager.CurrentState);
            }
            else if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_gameManager != null)
            {
                _gameManager.OnGameStateChanged -= HandleGameStateChanged;
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            bool show = state == GameState.Victory || state == GameState.GameOver;
            if (panelRoot != null)
            {
                panelRoot.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            bool isVictory = state == GameState.Victory;
            Color accent = isVictory ? victoryColor : gameOverColor;

            if (accentBar != null)
            {
                accentBar.color = accent;
            }

            if (titleText != null)
            {
                titleText.text = isVictory ? "VICTORY!" : "GAME OVER";
                titleText.color = accent;
            }

            if (subtitleText != null)
            {
                bool defeatedBoss = (RunProgressManager.Instance != null && RunProgressManager.Instance.CurrentStage >= RunProgressManager.BossStageNumber)
                    || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "BossArena_Dungeon";
                subtitleText.text = isVictory
                    ? (defeatedBoss ? "You defeated the Shadow Lord!" : "You escaped the Wall of Fire!")
                    : "Consumed by the Dungeon...";
            }

            int score = ScoreManager.Instance != null ? ScoreManager.Instance.CurrentScore : 0;
            if (finalScoreText != null)
            {
                finalScoreText.text = $"FINAL SCORE: {score:N0}";
            }
        }

        private void HandlePlayAgainClicked()
        {
            AudioHook.RaiseButtonClick();
            if (_gameManager != null)
            {
                _gameManager.RestartLevel();
            }
        }

        private void HandleMainMenuClicked()
        {
            AudioHook.RaiseButtonClick();
            if (_gameManager != null)
            {
                _gameManager.LoadMainMenu();
            }
        }
    }
}
