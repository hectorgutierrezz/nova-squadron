using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Starfox.Core;

namespace Starfox.UI
{
    /// <summary>
    /// Controlador de la interfície del Menú Principal.
    /// Gestiona l'arrencada de partida, navegació a crèdits, opcions de volum i sortida.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Botons Principals")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button quitButton;

        [Header("Panell d'Opcions (Opcional)")]
        [SerializeField] private GameObject optionsPanel;
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Button closeOptionsButton;

        [Header("Animació del Títol")]
        [SerializeField] private RectTransform titleTransform;
        [SerializeField] private float titleBobSpeed = 2f;
        [SerializeField] private float titleBobAmount = 8f;

        private Vector2 titleInitialPos;

        private void Awake()
        {
            if (titleTransform != null)
            {
                titleInitialPos = titleTransform.anchoredPosition;
            }

            SetupButtonListeners();
        }

        private void Start()
        {
            // Inicialitza sliders a Start() per garantir que AudioManager.Awake() ja s'ha executat
            SetupOptionsSliders();

            // Assegura cursor desbloquejat i visible al menú
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }
        }

        private void Update()
        {
            AnimateTitle();
        }

        private void AnimateTitle()
        {
            if (titleTransform == null) return;
            float offset = Mathf.Sin(Time.unscaledTime * titleBobSpeed) * titleBobAmount;
            titleTransform.anchoredPosition = titleInitialPos + new Vector2(0f, offset);
        }

        private void SetupButtonListeners()
        {
            if (playButton != null)
            {
                playButton.onClick.AddListener(OnPlayClicked);
            }
            if (creditsButton != null)
            {
                creditsButton.onClick.AddListener(OnCreditsClicked);
            }
            if (optionsButton != null)
            {
                optionsButton.onClick.AddListener(OnOptionsClicked);
            }
            if (quitButton != null)
            {
                quitButton.onClick.AddListener(OnQuitClicked);
            }
            if (closeOptionsButton != null)
            {
                closeOptionsButton.onClick.AddListener(OnCloseOptionsClicked);
            }
        }

        private void SetupOptionsSliders()
        {
            if (AudioManager.Instance != null)
            {
                if (masterVolumeSlider != null)
                {
                    masterVolumeSlider.value = AudioManager.Instance.MasterVolume;
                    masterVolumeSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetMasterVolume(v));
                }
                if (musicVolumeSlider != null)
                {
                    musicVolumeSlider.value = AudioManager.Instance.MusicVolume;
                    musicVolumeSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetMusicVolume(v));
                }
                if (sfxVolumeSlider != null)
                {
                    sfxVolumeSlider.value = AudioManager.Instance.SFXVolume;
                    sfxVolumeSlider.onValueChanged.AddListener(v => AudioManager.Instance.SetSFXVolume(v));
                }
            }
        }

        public void OnPlayClicked()
        {
            PlayClickSound();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewGame();
            }
        }

        public void OnCreditsClicked()
        {
            PlayClickSound();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadCredits();
            }
        }

        public void OnOptionsClicked()
        {
            PlayClickSound();
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(true);
            }
        }

        public void OnCloseOptionsClicked()
        {
            PlayClickSound();
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }
        }

        public void OnQuitClicked()
        {
            PlayClickSound();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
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
