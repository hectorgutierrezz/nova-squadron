using UnityEngine;
using UnityEngine.UI;
using Starfox.Core;

namespace Starfox.UI
{
    /// <summary>
    /// Menú de pausa durant la partida.
    /// S'activa amb la tecla ESC o quan l'estat és Paused.
    /// Permet reprendre la partida, reiniciar el nivell, configurar volums o tornar al Menú Principal.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        [Header("Panell Principal")]
        [SerializeField] private GameObject pausePanel;

        [Header("Botons d'Acció")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Controls de Volum")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;

        private void Awake()
        {
            SetupButtons();
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void Start()
        {
            // Inicialitza sliders a Start() per garantir que AudioManager.Awake() ja s'ha executat
            SetupSliders();

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
        }

        private void SetupButtons()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(OnResumeClicked);
            }
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(OnRestartClicked);
            }
            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
        }

        private void SetupSliders()
        {
            if (AudioManager.Instance != null)
            {
                if (masterSlider != null)
                {
                    masterSlider.value = AudioManager.Instance.MasterVolume;
                    masterSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetMasterVolume(v));
                }
                if (musicSlider != null)
                {
                    musicSlider.value = AudioManager.Instance.MusicVolume;
                    musicSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetMusicVolume(v));
                }
                if (sfxSlider != null)
                {
                    sfxSlider.value = AudioManager.Instance.SFXVolume;
                    sfxSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetSFXVolume(v));
                }
            }
        }

        private void HandleGameStateChanged(GameState newState)
        {
            bool isPaused = (newState == GameState.Paused);

            if (pausePanel != null)
            {
                pausePanel.SetActive(isPaused);
            }

            if (isPaused)
            {
                if (AudioManager.Instance != null)
                {
                    if (masterSlider != null) masterSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
                    if (musicSlider != null) musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
                    if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SFXVolume);
                }
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (newState == GameState.Playing)
            {
                Cursor.lockState = CursorLockMode.None; // Permet moviment ratolí per mirar/apuntar
                Cursor.visible = true;
            }
        }

        public void OnResumeClicked()
        {
            PlayClickSound();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TogglePause();
            }
        }

        public void OnRestartClicked()
        {
            PlayClickSound();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartCurrentGame();
            }
        }

        public void OnMainMenuClicked()
        {
            PlayClickSound();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadMainMenu();
            }
        }

        private void PlayClickSound()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
        }
    }
}
