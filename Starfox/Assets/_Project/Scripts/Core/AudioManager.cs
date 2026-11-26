using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

namespace Starfox.Core
{
    /// <summary>
    /// Gestor d'àudio centralitzat (Singleton) que controla la música de fons (BGM)
    /// amb transicions suaus (crossfade), efectes de so (SFX), alarma de dany d'escut
    /// i control de volum per a AudioMixer.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Mixer & Grups")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup uiGroup;

        [Header("Clips de Música (BGM)")]
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip levelMusic;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private AudioClip victoryMusic;
        [SerializeField] private AudioClip gameOverMusic;

        [Header("Clips de So Globals (SFX)")]
        [SerializeField] private AudioClip buttonClickSFX;
        [SerializeField] private AudioClip buttonHoverSFX;
        [SerializeField] private AudioClip lowShieldAlarmSFX;
        [SerializeField] private AudioClip checkpointSFX;
        [SerializeField] private AudioClip upgradePickupSFX;
        [SerializeField] private AudioClip bombPickupSFX;
        [SerializeField] private AudioClip shieldRestoreSFX;
        [SerializeField] private AudioClip playerDeathSFX;
        [SerializeField] private AudioClip bossDefeatedSFX;

        [Header("Fonts d'Àudio")]
        private AudioSource bgmSourceA;
        private AudioSource bgmSourceB;
        private AudioSource sfxSource;
        private AudioSource alarmSource;

        private bool isUsingSourceA = true;
        private Coroutine bgmCrossfadeCoroutine;

        // Volums base configurables [0..1]
        private float masterVolume = 1f;
        private float musicVolume = 0.8f;
        private float sfxVolume = 1f;
        private float lastShieldAmount = 100f;
        private int lastBombsCount = 3;

        public float MasterVolume => masterVolume;
        public float MusicVolume => musicVolume;
        public float SFXVolume => sfxVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeAudioSources();
        }

        private void InitializeAudioSources()
        {
            // Dos canals de BGM per a transicions creuades netes
            bgmSourceA = gameObject.AddComponent<AudioSource>();
            bgmSourceA.loop = true;
            bgmSourceA.playOnAwake = false;
            bgmSourceA.outputAudioMixerGroup = musicGroup;

            bgmSourceB = gameObject.AddComponent<AudioSource>();
            bgmSourceB.loop = true;
            bgmSourceB.playOnAwake = false;
            bgmSourceB.outputAudioMixerGroup = musicGroup;

            // Canal d'efectes d'un sol ús
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.outputAudioMixerGroup = sfxGroup;

            // Canal dedicat a l'alarma d'escut baix
            alarmSource = gameObject.AddComponent<AudioSource>();
            alarmSource.loop = true;
            alarmSource.playOnAwake = false;
            alarmSource.clip = lowShieldAlarmSFX;
            alarmSource.outputAudioMixerGroup = sfxGroup;
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnBossSpawned += HandleBossSpawned;
            GameEvents.OnBossDefeated += HandleBossDefeated;
            GameEvents.OnShieldChanged += HandleShieldChanged;
            GameEvents.OnCheckpointReached += HandleCheckpointReached;
            GameEvents.OnLaserLevelChanged += HandleLaserLevelChanged;
            GameEvents.OnBombsChanged += HandleBombsChanged;
            GameEvents.OnPlayerDied += HandlePlayerDied;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnBossSpawned -= HandleBossSpawned;
            GameEvents.OnBossDefeated -= HandleBossDefeated;
            GameEvents.OnShieldChanged -= HandleShieldChanged;
            GameEvents.OnCheckpointReached -= HandleCheckpointReached;
            GameEvents.OnLaserLevelChanged -= HandleLaserLevelChanged;
            GameEvents.OnBombsChanged -= HandleBombsChanged;
            GameEvents.OnPlayerDied -= HandlePlayerDied;
        }

        private void Start()
        {
            // Sincronitza música inicial segons l'estat del GameManager
            if (GameManager.Instance != null)
            {
                HandleGameStateChanged(GameManager.Instance.CurrentState);
            }
        }

        #region Gestió de BGM i Crossfade
        /// <summary>
        /// Reprodueix una pista musical amb transició suau de volum (crossfade).
        /// </summary>
        public void PlayBGM(AudioClip clip, bool loop = true, float fadeDuration = 1.0f)
        {
            if (clip == null) return;

            AudioSource currentSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
            AudioSource nextSource = isUsingSourceA ? bgmSourceB : bgmSourceA;

            if (currentSource.isPlaying && currentSource.clip == clip)
            {
                return; // Ja s'està reproduint la mateixa pista
            }

            if (bgmCrossfadeCoroutine != null)
            {
                StopCoroutine(bgmCrossfadeCoroutine);
            }

            bgmCrossfadeCoroutine = StartCoroutine(CrossfadeRoutine(currentSource, nextSource, clip, loop, fadeDuration));
            isUsingSourceA = !isUsingSourceA;
        }

        public void StopBGM(float fadeDuration = 1.0f)
        {
            if (bgmCrossfadeCoroutine != null)
            {
                StopCoroutine(bgmCrossfadeCoroutine);
            }

            AudioSource activeSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
            bgmCrossfadeCoroutine = StartCoroutine(FadeOutRoutine(activeSource, fadeDuration));
        }

        private IEnumerator CrossfadeRoutine(AudioSource fromSource, AudioSource toSource, AudioClip newClip, bool loop, float duration)
        {
            toSource.clip = newClip;
            toSource.loop = loop;
            toSource.volume = 0f;
            toSource.Play();

            float timer = 0f;
            float startVolume = fromSource.volume;
            float targetVolume = musicVolume;

            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(timer / duration);

                fromSource.volume = Mathf.Lerp(startVolume, 0f, t);
                toSource.volume = Mathf.Lerp(0f, targetVolume, t);
                yield return null;
            }

            fromSource.Stop();
            fromSource.volume = 0f;
            toSource.volume = targetVolume;
            bgmCrossfadeCoroutine = null;
        }

        private IEnumerator FadeOutRoutine(AudioSource source, float duration)
        {
            float startVolume = source.volume;
            float timer = 0f;

            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;
                source.volume = Mathf.Lerp(startVolume, 0f, timer / duration);
                yield return null;
            }

            source.Stop();
            source.volume = 0f;
            bgmCrossfadeCoroutine = null;
        }
        #endregion

        #region Reproducció de SFX
        /// <summary>
        /// Reprodueix un clip de so puntual al canal global de SFX.
        /// </summary>
        public void PlaySFX(AudioClip clip, float volumeScale = 1.0f, float pitch = 1.0f)
        {
            if (clip == null || sfxSource == null) return;

            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volumeScale * sfxVolume);
        }

        /// <summary>
        /// Reprodueix un so 3D a una posició mundial determinada.
        /// </summary>
        public void PlaySFXAtPosition(AudioClip clip, Vector3 position, float volumeScale = 1.0f)
        {
            if (clip == null) return;
            AudioSource.PlayClipAtPoint(clip, position, volumeScale * sfxVolume);
        }

        public void PlayButtonClick()
        {
            if (buttonClickSFX != null)
            {
                PlaySFX(buttonClickSFX, 0.9f);
            }
        }

        public void PlayButtonHover()
        {
            if (buttonHoverSFX != null)
            {
                PlaySFX(buttonHoverSFX, 0.5f);
            }
        }
        #endregion

        #region Control de Volum i AudioMixer
        public void SetMasterVolume(float volume01)
        {
            masterVolume = Mathf.Clamp01(volume01);
            ApplyMixerVolume("MasterVolume", masterVolume);
            AudioListener.volume = masterVolume;
        }

        public void SetMusicVolume(float volume01)
        {
            musicVolume = Mathf.Clamp01(volume01);
            ApplyMixerVolume("MusicVolume", musicVolume);

            AudioSource activeSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
            if (activeSource != null && activeSource.isPlaying && bgmCrossfadeCoroutine == null)
            {
                activeSource.volume = musicVolume;
            }
        }

        public void SetSFXVolume(float volume01)
        {
            sfxVolume = Mathf.Clamp01(volume01);
            ApplyMixerVolume("SFXVolume", sfxVolume);
        }

        private void ApplyMixerVolume(string exposedParam, float normalized01)
        {
            if (audioMixer == null) return;

            // Escala logarítmica estàndard en decibels (-80dB a 0dB)
            float db = normalized01 > 0.0001f ? Mathf.Log10(normalized01) * 20f : -80f;
            audioMixer.SetFloat(exposedParam, db);
        }
        #endregion

        #region Resposta a Esdeveniments de Joc
        private void HandleGameStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.MainMenu:
                    PlayBGM(menuMusic, true, 1.2f);
                    StopAlarm();
                    break;

                case GameState.Playing:
                    // Si no s'està reproduint la música de nivell o boss, engega la de nivell
                    AudioSource active = isUsingSourceA ? bgmSourceA : bgmSourceB;
                    if (active.clip != levelMusic && active.clip != bossMusic)
                    {
                        PlayBGM(levelMusic, true, 1.0f);
                    }
                    break;

                case GameState.Victory:
                    StopAlarm();
                    if (victoryMusic != null)
                    {
                        PlayBGM(victoryMusic, false, 0.5f);
                    }
                    break;

                case GameState.GameOver:
                    StopAlarm();
                    if (gameOverMusic != null)
                    {
                        PlayBGM(gameOverMusic, false, 0.5f);
                    }
                    else
                    {
                        StopBGM(0.8f);
                    }
                    break;

                case GameState.Paused:
                    // Es manté la música o es pot filtrar amb l'AudioMixer
                    break;
            }
        }

        private void HandleBossSpawned(string bossName, float maxHealth)
        {
            if (bossMusic != null)
            {
                PlayBGM(bossMusic, true, 1.5f);
            }
        }

        private void HandleBossDefeated()
        {
            if (bossDefeatedSFX != null)
            {
                PlaySFX(bossDefeatedSFX, 1.0f);
            }
            if (victoryMusic != null)
            {
                PlayBGM(victoryMusic, false, 1.0f);
            }
        }

        private void HandleShieldChanged(float current, float max)
        {
            if (current > lastShieldAmount && shieldRestoreSFX != null)
            {
                PlaySFX(shieldRestoreSFX, 0.9f);
            }
            lastShieldAmount = current;

            float ratio = max > 0f ? current / max : 0f;
            bool isCritical = ratio > 0f && ratio <= 0.25f;

            if (isCritical)
            {
                StartAlarm();
            }
            else
            {
                StopAlarm();
            }
        }

        private void StartAlarm()
        {
            if (alarmSource == null || lowShieldAlarmSFX == null) return;
            if (!alarmSource.isPlaying)
            {
                alarmSource.clip = lowShieldAlarmSFX;
                alarmSource.volume = sfxVolume * 0.7f;
                alarmSource.Play();
            }
        }

        private void StopAlarm()
        {
            if (alarmSource != null && alarmSource.isPlaying)
            {
                alarmSource.Stop();
            }
        }

        private void HandleCheckpointReached(int index)
        {
            if (checkpointSFX != null && index > 0)
            {
                PlaySFX(checkpointSFX, 0.9f);
            }
        }

        private void HandleLaserLevelChanged(int level)
        {
            if (upgradePickupSFX != null && level > 1)
            {
                PlaySFX(upgradePickupSFX, 0.9f);
            }
        }

        private void HandleBombsChanged(int bombs)
        {
            if (bombs > lastBombsCount && bombPickupSFX != null)
            {
                PlaySFX(bombPickupSFX, 0.9f);
            }
            lastBombsCount = bombs;
        }

        private void HandlePlayerDied()
        {
            StopAlarm();
            if (playerDeathSFX != null)
            {
                PlaySFX(playerDeathSFX, 1.0f);
            }
        }
        #endregion
    }
}
