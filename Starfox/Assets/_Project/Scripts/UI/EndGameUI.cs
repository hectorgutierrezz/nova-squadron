using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Starfox.Core;

namespace Starfox.UI
{
    /// <summary>
    /// Gestiona els panells de finalització de partida: Victòria i Game Over.
    /// S'activa en rebre l'esdeveniment OnGameStateChanged amb els estats respectius.
    /// </summary>
    public class EndGameUI : MonoBehaviour
    {
        [Header("Panell de Victòria")]
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private TMP_Text victoryTitleText;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button victoryCreditsButton;
        [SerializeField] private Button victoryMainMenuButton;

        [Header("Panell de Game Over")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private TMP_Text gameOverTitleText;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button gameOverMainMenuButton;

        [Header("Efecte d'Entrada")]
        [SerializeField] private float appearDelay = 1.0f;

        private Coroutine showPanelCoroutine;

        private void Awake()
        {
            SetupButtons();
            HideAllPanels();
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            if (showPanelCoroutine != null)
            {
                StopCoroutine(showPanelCoroutine);
                showPanelCoroutine = null;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                HandleGameStateChanged(GameManager.Instance.CurrentState);
            }
        }

        private void HideAllPanels()
        {
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
        }

        private void SetupButtons()
        {
            if (playAgainButton != null)
            {
                playAgainButton.onClick.AddListener(OnRetryClicked);
            }
            if (victoryCreditsButton != null)
            {
                victoryCreditsButton.onClick.AddListener(OnCreditsClicked);
            }
            if (victoryMainMenuButton != null)
            {
                victoryMainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
            if (retryButton != null)
            {
                retryButton.onClick.AddListener(OnRetryClicked);
            }
            if (gameOverMainMenuButton != null)
            {
                gameOverMainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (showPanelCoroutine != null)
            {
                StopCoroutine(showPanelCoroutine);
                showPanelCoroutine = null;
            }

            if (newState == GameState.Victory)
            {
                if (victoryTitleText != null) victoryTitleText.text = "MISSIÓ COMPLETADA!";
                showPanelCoroutine = StartCoroutine(ShowPanelWithDelay(victoryPanel));
            }
            else if (newState == GameState.GameOver)
            {
                if (gameOverTitleText != null) gameOverTitleText.text = "MISSIÓ FALLIDA";
                showPanelCoroutine = StartCoroutine(ShowPanelWithDelay(gameOverPanel));
            }
            else
            {
                HideAllPanels();
            }
        }

        private IEnumerator ShowPanelWithDelay(GameObject panel)
        {
            yield return new WaitForSecondsRealtime(appearDelay);

            HideAllPanels();
            if (panel != null)
            {
                panel.SetActive(true);
            }

            // Allibera el cursor per interactuar amb els botons
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            showPanelCoroutine = null;
        }

        public void OnRetryClicked()
        {
            PlayClick();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartCurrentGame();
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        public void OnCreditsClicked()
        {
            PlayClick();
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

        public void OnMainMenuClicked()
        {
            PlayClick();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadMainMenu();
            }
            else
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("MainMenu");
            }
        }

        private void PlayClick()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
        }
    }
}
