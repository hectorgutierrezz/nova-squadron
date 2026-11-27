using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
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
            SetupButtonListeners();
        }

        private void Start()
        {
            if (titleTransform != null)
            {
                titleInitialPos = titleTransform.anchoredPosition;
            }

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

            if (optionsPanel != null && optionsPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
            {
                OnCloseOptionsClicked();
            }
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
            if (masterVolumeSlider != null)
            {
                if (AudioManager.Instance != null) masterVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
                masterVolumeSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(v); });
            }
            if (musicVolumeSlider != null)
            {
                if (AudioManager.Instance != null) musicVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
                musicVolumeSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v); });
            }
            if (sfxVolumeSlider != null)
            {
                if (AudioManager.Instance != null) sfxVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.SFXVolume);
                sfxVolumeSlider.onValueChanged.AddListener(v => { if (AudioManager.Instance != null) AudioManager.Instance.SetSFXVolume(v); });
            }
        }

        public void OnPlayClicked()
        {
            PlayClickSound();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewGame();
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("Gameplay");
            }
        }

        public void OnCreditsClicked()
        {
            PlayClickSound();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadCredits();
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("Credits");
            }
        }

        public void OnOptionsClicked()
        {
            PlayClickSound();
            if (AudioManager.Instance != null)
            {
                if (masterVolumeSlider != null) masterVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
                if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
                if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.SFXVolume);
            }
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
