using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonOfDoom
{
    /// <summary>
    /// Handles Main Menu interactions (Play and Quit).
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button playButton;
        [SerializeField] private UnityEngine.UI.Button quitButton;
        [SerializeField] private UnityEngine.UI.Button muteButton;
        [SerializeField] private TMPro.TMP_Text muteButtonLabel;
        [SerializeField] private string firstLevelSceneName = "Level01_Dungeon";

        private void Awake()
        {
            Time.timeScale = 1f;
            Cursor.visible = true;

            if (playButton != null)
            {
                playButton.onClick.AddListener(HandlePlayClicked);
            }

            if (muteButton != null)
            {
                muteButton.onClick.AddListener(HandleMuteClicked);
            }

            if (quitButton != null)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                quitButton.gameObject.SetActive(false);
#else
                quitButton.onClick.AddListener(HandleQuitClicked);
#endif
            }
        }

        private void Start()
        {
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

        private void HandlePlayClicked()
        {
            AudioHook.RaiseButtonClick();
            Time.timeScale = 1f;
            RunProgressManager.EnsureInstance().StartNewRun();
            SceneManager.LoadScene(firstLevelSceneName);
        }

        private void HandleQuitClicked()
        {
            AudioHook.RaiseButtonClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
