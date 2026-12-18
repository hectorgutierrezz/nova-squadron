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

        [Header("Mescla Base (Balanceig BGM vs SFX)")]
        [Range(0.05f, 1f)]
        [SerializeField] private float bgmBaseMixGain = 0.30f;

        [Header("Fonts d'Àudio")]
        private AudioSource bgmSourceA;
        private AudioSource bgmSourceB;
        private AudioSource sfxSource;
        private AudioSource uiSource;
        private AudioSource alarmSource;

        private bool isUsingSourceA = true;
        private Coroutine bgmCrossfadeCoroutine;

        // Volums base configurables [0..1]
        private float masterVolume = 1f;
        private float musicVolume = 0.7f;
        private float sfxVolume = 1f;
        private float lastShieldAmount = 100f;
        private int lastBombsCount = 3;
        private int lastLaserLevel = 1;
        private bool suppressResourceSFXNextSync = true;
        private bool alarmWasCriticalBeforePause = false;
        private bool alarmAlreadyPlayed = false; // l'alarma només sona un cop cada vegada que l'escut queda crític
        private const float AlarmDuration = 1.5f; // el clip dura 5 s, en fem sonar només el principi

        public float MasterVolume => masterVolume;
        public float MusicVolume => musicVolume;
        public float SFXVolume => sfxVolume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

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

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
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

            // Canal dedicat a UI (utilitza uiGroup si està assignat, o sfxGroup com a fallback)
            uiSource = gameObject.AddComponent<AudioSource>();
            uiSource.loop = false;
            uiSource.playOnAwake = false;
            uiSource.outputAudioMixerGroup = uiGroup != null ? uiGroup : sfxGroup;

            // Canal dedicat a l'alarma d'escut baix
            alarmSource = gameObject.AddComponent<AudioSource>();
            alarmSource.loop = false; // en bucle es feia molt pesat
            alarmSource.playOnAwake = false;
            alarmSource.clip = lowShieldAlarmSFX;
            alarmSource.outputAudioMixerGroup = sfxGroup;
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnBossSpawned += HandleBossSpawned;
            GameEvents.OnBossDefeated += HandleBossDefeated;
            GameEvents.OnShieldChanged += HandleShieldChanged;
            GameEvents.OnCheckpointReached += HandleCheckpointReached;
            GameEvents.OnLaserLevelChanged += HandleLaserLevelChanged;
            GameEvents.OnBombsChanged += HandleBombsChanged;
            GameEvents.OnPlayerDied += HandlePlayerDied;
            GameEvents.OnPlayerRespawned += HandlePlayerRespawned;
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnBossSpawned -= HandleBossSpawned;
            GameEvents.OnBossDefeated -= HandleBossDefeated;
            GameEvents.OnShieldChanged -= HandleShieldChanged;
            GameEvents.OnCheckpointReached -= HandleCheckpointReached;
            GameEvents.OnLaserLevelChanged -= HandleLaserLevelChanged;
            GameEvents.OnBombsChanged -= HandleBombsChanged;
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            GameEvents.OnPlayerRespawned -= HandlePlayerRespawned;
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

        private float EffectiveMusicSourceVolume => ((audioMixer != null && musicGroup != null) ? 1f : musicVolume) * bgmBaseMixGain;
        private float EffectiveSFXVolumeScale => (audioMixer != null && sfxGroup != null) ? 1f : sfxVolume;

        public void StopBGM(float fadeDuration = 1.0f)
        {
            if (bgmCrossfadeCoroutine != null)
            {
                StopCoroutine(bgmCrossfadeCoroutine);
                bgmCrossfadeCoroutine = null;
            }

            AudioSource activeSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
            AudioSource inactiveSource = isUsingSourceA ? bgmSourceB : bgmSourceA;

            // Aturar immediatament la font inactiva per no deixar pistes òrfenes si s'interromp un crossfade
            if (inactiveSource != null && inactiveSource.isPlaying)
            {
                inactiveSource.Stop();
                inactiveSource.volume = 0f;
                inactiveSource.clip = null;
            }

            if (activeSource != null)
            {
                bgmCrossfadeCoroutine = StartCoroutine(FadeOutRoutine(activeSource, fadeDuration));
            }
        }

        private IEnumerator CrossfadeRoutine(AudioSource fromSource, AudioSource toSource, AudioClip newClip, bool loop, float duration)
        {
            toSource.clip = newClip;
            toSource.loop = loop;
            toSource.volume = 0f;
            toSource.Play();

            float safeDuration = Mathf.Max(0.01f, duration);
            float timer = 0f;
            float startVolume = fromSource.volume;

            while (timer < safeDuration)
            {
                timer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(timer / safeDuration);

                fromSource.volume = Mathf.Lerp(startVolume, 0f, t);
                toSource.volume = Mathf.Lerp(0f, EffectiveMusicSourceVolume, t);
                yield return null;
            }

            fromSource.Stop();
            fromSource.volume = 0f;
            fromSource.clip = null;
            toSource.volume = EffectiveMusicSourceVolume;
            bgmCrossfadeCoroutine = null;
        }

        private IEnumerator FadeOutRoutine(AudioSource source, float duration)
        {
            float startVolume = source.volume;
            float safeDuration = Mathf.Max(0.01f, duration);
            float timer = 0f;

            while (timer < safeDuration)
            {
                timer += Time.unscaledDeltaTime;
                source.volume = Mathf.Lerp(startVolume, 0f, Mathf.Clamp01(timer / safeDuration));
                yield return null;
            }

            source.Stop();
            source.volume = 0f;
            source.clip = null;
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

            if (Mathf.Approximately(pitch, 1f))
            {
                sfxSource.pitch = 1f;
                sfxSource.PlayOneShot(clip, volumeScale * EffectiveSFXVolumeScale);
            }
            else
            {
                // Font temporal per no alterar el pitch d'altres SFX reproduint-se simultàniament
                GameObject tempObj = new GameObject("TempSFX");
                AudioSource tempSource = tempObj.AddComponent<AudioSource>();
                tempSource.outputAudioMixerGroup = sfxGroup;
                tempSource.pitch = pitch;
                tempSource.spatialBlend = 0f;
                tempSource.PlayOneShot(clip, volumeScale * EffectiveSFXVolumeScale);
                Destroy(tempObj, (clip.length / Mathf.Max(0.1f, Mathf.Abs(pitch))) + 0.1f);
            }
        }

        /// <summary>
        /// Reprodueix un so 3D a una posició mundial passant per l'AudioMixer (sfxGroup).
        /// </summary>
        public void PlaySFXAtPosition(AudioClip clip, Vector3 position, float volumeScale = 1.0f)
        {
            if (clip == null) return;
            GameObject tempObj = new GameObject("TempSFX3D");
            tempObj.transform.position = position;
            AudioSource tempSource = tempObj.AddComponent<AudioSource>();
            tempSource.outputAudioMixerGroup = sfxGroup;
            tempSource.spatialBlend = 0.65f;
            tempSource.minDistance = 45f;
            tempSource.maxDistance = 250f;
            tempSource.PlayOneShot(clip, volumeScale * EffectiveSFXVolumeScale);
            Destroy(tempObj, clip.length + 0.1f);
        }

        public void PlayButtonClick()
        {
            if (buttonClickSFX != null && uiSource != null)
            {
                uiSource.PlayOneShot(buttonClickSFX, 0.9f * EffectiveSFXVolumeScale);
            }
        }

        public void PlayButtonHover()
        {
            if (buttonHoverSFX != null && uiSource != null)
            {
                uiSource.PlayOneShot(buttonHoverSFX, 0.5f * EffectiveSFXVolumeScale);
            }
        }
        #endregion

        #region Control de Volum i AudioMixer
        public void SetMasterVolume(float volume01)
        {
            masterVolume = Mathf.Clamp01(volume01);
            if (audioMixer != null)
            {
                ApplyMixerVolume("MasterVolume", masterVolume);
                AudioListener.volume = 1f;
            }
            else
            {
                AudioListener.volume = masterVolume;
            }
        }

        public void SetMusicVolume(float volume01)
        {
            musicVolume = Mathf.Clamp01(volume01);
            ApplyMixerVolume("MusicVolume", musicVolume);

            AudioSource activeSource = isUsingSourceA ? bgmSourceA : bgmSourceB;
            if (activeSource != null && activeSource.isPlaying && bgmCrossfadeCoroutine == null)
            {
                activeSource.volume = EffectiveMusicSourceVolume;
            }
        }

        public void SetSFXVolume(float volume01)
        {
            sfxVolume = Mathf.Clamp01(volume01);
            ApplyMixerVolume("SFXVolume", sfxVolume);

            if (alarmSource != null && alarmSource.isPlaying)
            {
                alarmSource.volume = EffectiveSFXVolumeScale * 0.35f;
            }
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
            if (bgmSourceA == null || bgmSourceB == null) return;

            switch (state)
            {
                case GameState.MainMenu:
                    alarmWasCriticalBeforePause = false;
                    suppressResourceSFXNextSync = true;
                    PlayBGM(menuMusic, true, 1.2f);
                    StopAlarm();
                    break;

                case GameState.Playing:
                    AudioSource active = isUsingSourceA ? bgmSourceA : bgmSourceB;
                    if (!active.isPlaying || (active.clip != levelMusic && active.clip != bossMusic))
                    {
                        PlayBGM(levelMusic, true, 1.0f);
                    }
                    if (alarmWasCriticalBeforePause)
                    {
                        alarmWasCriticalBeforePause = false;
                        StartAlarm();
                    }
                    break;

                case GameState.Victory:
                    alarmWasCriticalBeforePause = false;
                    StopAlarm();
                    if (victoryMusic != null)
                    {
                        PlayBGM(victoryMusic, false, 0.5f);
                    }
                    break;

                case GameState.GameOver:
                    alarmWasCriticalBeforePause = false;
                    suppressResourceSFXNextSync = true;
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
                    alarmWasCriticalBeforePause = alarmSource != null && alarmSource.isPlaying;
                    StopAlarm();
                    break;
            }
        }

        private void HandlePlayerRespawned(Vector3 respawnPosition)
        {
            suppressResourceSFXNextSync = true;
            StopAlarm();

            // Si reapareixem fora de l'arena del Boss (p. ex. tecla 0/1/2), restaurar música de nivell
            if (levelMusic != null && bgmSourceA != null && bgmSourceB != null)
            {
                AudioSource active = isUsingSourceA ? bgmSourceA : bgmSourceB;
                bool isBossArena = CheckpointManager.Instance != null && respawnPosition.z >= CheckpointManager.Instance.GetCheckpointZ(3) - 10f;
                if (!isBossArena && active.clip == bossMusic)
                {
                    PlayBGM(levelMusic, true, 1.0f);
                }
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
            if (!suppressResourceSFXNextSync && current > lastShieldAmount && shieldRestoreSFX != null)
            {
                PlaySFX(shieldRestoreSFX, 0.9f);
            }
            lastShieldAmount = current;
            if (current >= max) suppressResourceSFXNextSync = false;

            float ratio = max > 0f ? current / max : 0f;
            bool isCritical = ratio > 0f && ratio <= 0.25f && (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing);

            if (isCritical)
            {
                if (!alarmAlreadyPlayed)
                {
                    StartAlarm();
                    alarmAlreadyPlayed = true;
                }
            }
            else
            {
                StopAlarm();
                alarmAlreadyPlayed = false;
            }
        }

        private void StartAlarm()
        {
            if (alarmSource == null || lowShieldAlarmSFX == null) return;
            if (!alarmSource.isPlaying)
            {
                alarmSource.clip = lowShieldAlarmSFX;
                alarmSource.volume = EffectiveSFXVolumeScale * 0.35f;
                alarmSource.Play();
                CancelInvoke(nameof(StopAlarm));
                Invoke(nameof(StopAlarm), AlarmDuration);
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
            if (upgradePickupSFX != null && level > lastLaserLevel)
            {
                PlaySFX(upgradePickupSFX, 0.9f);
            }
            lastLaserLevel = level;
        }

        private void HandleBombsChanged(int bombs)
        {
            if (!suppressResourceSFXNextSync && bombs > lastBombsCount && bombPickupSFX != null)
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
