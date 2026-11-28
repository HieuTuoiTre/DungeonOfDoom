using UnityEngine;

namespace DungeonOfDoom
{
    /// <summary>
    /// Controls the Pause modal overlay when GameManager enters GameState.Paused.
    /// </summary>
    public class PauseUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private UnityEngine.UI.Button resumeButton;
        [SerializeField] private UnityEngine.UI.Button restartButton;
        [SerializeField] private UnityEngine.UI.Button mainMenuButton;
        [SerializeField] private UnityEngine.UI.Button muteButton;
        [SerializeField] private TMPro.TMP_Text muteButtonLabel;

        private GameManager _gameManager;

        private void Awake()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(HandleResumeClicked);
            }
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(HandleRestartClicked);
            }
            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
            }
            if (muteButton != null)
            {
                muteButton.onClick.AddListener(HandleMuteClicked);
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

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.OnMuteChanged += RefreshMuteLabel;
                RefreshMuteLabel(AudioManager.Instance.IsMuted);
            }
            else
            {
                RefreshMuteLabel(PlayerPrefs.GetInt("DungeonOfDoom_Muted", 0) == 1);
            }
        }

        private void OnDestroy()
        {
            if (_gameManager != null)
            {
                _gameManager.OnGameStateChanged -= HandleGameStateChanged;
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.OnMuteChanged -= RefreshMuteLabel;
            }
        }

        private void HandleMuteClicked()
        {
            AudioManager.Instance?.ToggleMute();
            AudioHook.RaiseButtonClick();
        }

        private void RefreshMuteLabel(bool isMuted)
        {
            if (muteButtonLabel != null)
            {
                muteButtonLabel.text = isMuted ? "SOUND: OFF" : "SOUND: ON";
            }
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(state == GameState.Paused);
            }
        }

        private void HandleResumeClicked()
        {
            AudioHook.RaiseButtonClick();
            if (_gameManager != null)
            {
                _gameManager.SetPaused(false);
            }
        }

        private void HandleRestartClicked()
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
