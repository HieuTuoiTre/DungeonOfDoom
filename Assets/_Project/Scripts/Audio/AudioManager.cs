using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DungeonOfDoom
{
    /// <summary>
    /// Persistent audio hub playing crossfaded BGM, biome ambience, and throttled 2D SFX wired to AudioHook events.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const string MutePrefKey = "DungeonOfDoom_Muted";

        public static AudioManager Instance { get; private set; }

        [Header("Library & Volumes")]
        [SerializeField] private SoundLibrary soundLibrary;
        [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float ambientVolume = 0.22f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;
        [SerializeField] private float crossfadeDuration = 0.45f;

        private AudioSource _bgmSource;
        private AudioSource _ambientSource;
        private AudioSource _sfxSource;
        private Coroutine _bgmFadeCoroutine;
        private readonly Dictionary<AudioClip, float> _lastPlayedTimes = new Dictionary<AudioClip, float>();

        public bool IsMuted { get; private set; }
        public AudioClip CurrentBgmClip => _bgmSource != null ? _bgmSource.clip : null;
        public AudioClip CurrentAmbientClip => _ambientSource != null ? _ambientSource.clip : null;
        public bool IsBgmPlaying => _bgmSource != null && _bgmSource.isPlaying;

        public event Action<bool> OnMuteChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            EnsureAudioSources();
            IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            ApplyMuteState();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            AudioHook.OnJump += HandleJump;
            AudioHook.OnDash += HandleDash;
            AudioHook.OnShoot += HandleShoot;
            AudioHook.OnWeaponSwitch += HandleWeaponSwitch;
            AudioHook.OnGravityFlip += HandleGravityFlip;
            AudioHook.OnHurt += HandleHurt;
            AudioHook.OnPickup += HandlePickup;
            AudioHook.OnVictory += HandleVictory;
            AudioHook.OnGameOver += HandleGameOver;
            AudioHook.OnButtonClick += HandleButtonClick;
            AudioHook.OnEnemyHit += HandleEnemyHit;
            AudioHook.OnEnemyDefeated += HandleEnemyDefeated;
            AudioHook.OnBossAttack += HandleBossAttack;
            AudioHook.OnBossTransform += HandleBossTransform;
            AudioHook.OnAbyssalSpellSlam += HandleAbyssalSpellSlam;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            AudioHook.OnJump -= HandleJump;
            AudioHook.OnDash -= HandleDash;
            AudioHook.OnShoot -= HandleShoot;
            AudioHook.OnWeaponSwitch -= HandleWeaponSwitch;
            AudioHook.OnGravityFlip -= HandleGravityFlip;
            AudioHook.OnHurt -= HandleHurt;
            AudioHook.OnPickup -= HandlePickup;
            AudioHook.OnVictory -= HandleVictory;
            AudioHook.OnGameOver -= HandleGameOver;
            AudioHook.OnButtonClick -= HandleButtonClick;
            AudioHook.OnEnemyHit -= HandleEnemyHit;
            AudioHook.OnEnemyDefeated -= HandleEnemyDefeated;
            AudioHook.OnBossAttack -= HandleBossAttack;
            AudioHook.OnBossTransform -= HandleBossTransform;
            AudioHook.OnAbyssalSpellSlam -= HandleAbyssalSpellSlam;
        }

        private void Start()
        {
            RouteSceneAudio(SceneManager.GetActiveScene().name);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
            {
                ToggleMute();
            }

            bool isPaused = Time.timeScale <= 0.001f;
            if (_bgmFadeCoroutine == null && _bgmSource != null)
            {
                float targetVol = IsMuted ? 0f : (isPaused ? bgmVolume * 0.4f : bgmVolume);
                _bgmSource.volume = targetVol;
            }

            if (_ambientSource != null && _ambientSource.clip != null)
            {
                if (isPaused && _ambientSource.isPlaying)
                {
                    _ambientSource.Pause();
                }
                else if (!isPaused && !_ambientSource.isPlaying && !IsMuted)
                {
                    _ambientSource.UnPause();
                }
            }
        }

        public void ToggleMute() => SetMuted(!IsMuted);

        public void SetMuted(bool muted)
        {
            IsMuted = muted;
            PlayerPrefs.SetInt(MutePrefKey, muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMuteState();
            OnMuteChanged?.Invoke(IsMuted);
        }

        public void PlayBiomeAudio(BiomeId biome)
        {
            if (soundLibrary == null)
            {
                return;
            }

            switch (biome)
            {
                case BiomeId.Winter:
                    CrossfadeBgm(soundLibrary.winterMusic);
                    SetAmbient(soundLibrary.winterAmbient);
                    break;
                case BiomeId.Dungeon:
                    CrossfadeBgm(soundLibrary.bossMusic);
                    SetAmbient(soundLibrary.dungeonAmbient);
                    break;
                default:
                    CrossfadeBgm(soundLibrary.forestPlainsMusic);
                    SetAmbient(soundLibrary.forestAmbient);
                    break;
            }
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f, float pitchJitter = 0f, float minInterval = 0f)
        {
            if (IsMuted || clip == null || _sfxSource == null)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (minInterval > 0f && _lastPlayedTimes.TryGetValue(clip, out float prevTime) && now - prevTime < minInterval)
            {
                return;
            }

            _lastPlayedTimes[clip] = now;
            _sfxSource.pitch = pitchJitter > 0f ? 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter) : 1f;
            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * volumeScale));
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RouteSceneAudio(scene.name);
        }

        private void RouteSceneAudio(string sceneName)
        {
            if (soundLibrary == null)
            {
                return;
            }

            if (sceneName == "MainMenu")
            {
                CrossfadeBgm(soundLibrary.menuMusic);
                SetAmbient(null);
            }
            else if (sceneName == "BossArena_Dungeon")
            {
                CrossfadeBgm(soundLibrary.bossMusic);
                SetAmbient(soundLibrary.dungeonAmbient);
            }
            else if (sceneName == "Level01_Dungeon")
            {
                BiomeId biome = RunProgressManager.Instance != null ? RunProgressManager.Instance.CurrentBiome : BiomeId.Forest;
                PlayBiomeAudio(biome);
            }
        }

        private void CrossfadeBgm(AudioClip nextClip)
        {
            if (_bgmSource == null || nextClip == null)
            {
                return;
            }

            if (_bgmSource.clip == nextClip && _bgmSource.isPlaying)
            {
                return;
            }

            if (_bgmFadeCoroutine != null)
            {
                StopCoroutine(_bgmFadeCoroutine);
            }
            _bgmFadeCoroutine = StartCoroutine(CrossfadeBgmRoutine(nextClip));
        }

        private IEnumerator CrossfadeBgmRoutine(AudioClip nextClip)
        {
            float halfDur = Mathf.Max(0.05f, crossfadeDuration * 0.5f);
            float startVol = _bgmSource.volume;

            if (_bgmSource.isPlaying && startVol > 0.001f)
            {
                float t = 0f;
                while (t < halfDur)
                {
                    t += Time.unscaledDeltaTime;
                    _bgmSource.volume = Mathf.Lerp(startVol, 0f, t / halfDur);
                    yield return null;
                }
            }

            _bgmSource.clip = nextClip;
            _bgmSource.Play();

            float targetVol = IsMuted ? 0f : (Time.timeScale <= 0.001f ? bgmVolume * 0.4f : bgmVolume);
            float fadeIn = 0f;
            while (fadeIn < halfDur)
            {
                fadeIn += Time.unscaledDeltaTime;
                _bgmSource.volume = Mathf.Lerp(0f, targetVol, fadeIn / halfDur);
                yield return null;
            }

            _bgmSource.volume = targetVol;
            _bgmFadeCoroutine = null;
        }

        private void SetAmbient(AudioClip clip)
        {
            if (_ambientSource == null)
            {
                return;
            }

            if (clip == null)
            {
                _ambientSource.Stop();
                _ambientSource.clip = null;
                return;
            }

            if (_ambientSource.clip == clip && _ambientSource.isPlaying)
            {
                return;
            }

            _ambientSource.clip = clip;
            _ambientSource.volume = IsMuted ? 0f : ambientVolume;
            _ambientSource.Play();
        }

        private void ApplyMuteState()
        {
            if (_bgmSource != null)
            {
                _bgmSource.mute = IsMuted;
                _bgmSource.volume = IsMuted ? 0f : bgmVolume;
            }
            if (_ambientSource != null)
            {
                _ambientSource.mute = IsMuted;
                _ambientSource.volume = IsMuted ? 0f : ambientVolume;
            }
            if (_sfxSource != null)
            {
                _sfxSource.mute = IsMuted;
            }
        }

        private void EnsureAudioSources()
        {
            _bgmSource = CreateSource("BGM_Source", true, bgmVolume);
            _ambientSource = CreateSource("Ambient_Source", true, ambientVolume);
            _sfxSource = CreateSource("SFX_Source", false, 1f);
        }

        private AudioSource CreateSource(string childName, bool loop, float vol)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            go.transform.SetParent(transform, false);

            if (!go.TryGetComponent(out AudioSource src))
            {
                src = go.AddComponent<AudioSource>();
            }
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.volume = vol;
            return src;
        }

        private void HandleJump() => PlaySfx(soundLibrary?.jumpClip, 0.72f, 0.05f, 0.05f);
        private void HandleDash() => PlaySfx(soundLibrary?.dashClip, 0.78f, 0.05f, 0.06f);
        private void HandleShoot() => PlaySfx(soundLibrary?.shootClip, 0.65f, 0.06f, 0.04f);
        private void HandleWeaponSwitch() => PlaySfx(soundLibrary?.weaponSwitchClip, 0.75f, 0.03f, 0.05f);
        private void HandleGravityFlip() => PlaySfx(soundLibrary?.gravityFlipClip, 0.8f, 0.04f, 0.08f);
        private void HandleHurt() => PlaySfx(soundLibrary?.hurtClip, 0.88f, 0.04f, 0.1f);
        private void HandlePickup() => PlaySfx(soundLibrary?.pickupClip, 0.85f, 0.03f, 0.05f);
        private void HandleButtonClick() => PlaySfx(soundLibrary?.buttonClickClip, 0.8f, 0.02f, 0.03f);
        private void HandleEnemyHit() => PlaySfx(soundLibrary?.enemyHitClip, 0.65f, 0.08f, 0.04f);
        private void HandleEnemyDefeated() => PlaySfx(soundLibrary?.enemyDefeatedClip, 0.85f, 0.06f, 0.05f);
        private void HandleBossAttack() => PlaySfx(soundLibrary?.bossAttackClip, 0.85f, 0.05f, 0.1f);
        private void HandleBossTransform() => PlaySfx(soundLibrary?.bossTransformClip, 0.95f, 0f, 0.3f);
        private void HandleAbyssalSpellSlam() => PlaySfx(soundLibrary?.abyssalSpellSlamClip, 0.9f, 0.04f, 0.08f);

        private void HandleVictory()
        {
            if (_bgmSource != null && _bgmSource.isPlaying)
            {
                _bgmSource.volume = IsMuted ? 0f : bgmVolume * 0.3f;
            }
            PlaySfx(soundLibrary?.victoryClip, 0.95f, 0f, 0.3f);
        }

        private void HandleGameOver()
        {
            if (_bgmSource != null && _bgmSource.isPlaying)
            {
                _bgmSource.volume = IsMuted ? 0f : bgmVolume * 0.25f;
            }
            PlaySfx(soundLibrary?.gameOverClip, 0.9f, 0f, 0.3f);
        }
    }
}
