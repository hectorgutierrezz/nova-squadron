using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using TMPro;
using Starfox.Core;

namespace Starfox.UI
{
    /// <summary>
    /// Controlador de l'escena de Crèdits.
    /// Mostra la informació del projecte acadèmic FIB/UPC, tribut a Starfox 64,
    /// autors, tecnologies i assets amb desplaçament automàtic i botó de retorn al Menú.
    /// </summary>
    public class CreditsUI : MonoBehaviour
    {
        [Header("Contenidor de Crèdits")]
        [SerializeField] private RectTransform scrollContent;
        [SerializeField] private float scrollSpeed = 40f;
        [SerializeField] private float fastScrollMultiplier = 3f;
        [SerializeField] private float resetPositionThreshold = 1800f;

        [Header("Botons")]
        [SerializeField] private Button backToMenuButton;

        private Vector2 initialPosition;
        private bool isAccelerating = false;

        private void Awake()
        {
            if (scrollContent != null)
            {
                initialPosition = scrollContent.anchoredPosition;
            }

            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.AddListener(OnBackClicked);
            }
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            HandleInput();
            ScrollCredits();
        }

        private void HandleInput()
        {
            bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            // Accelera amb Espai, W, fletxa amunt o clic fora de botons UI
            isAccelerating = Input.GetKey(KeyCode.Space) ||
                             Input.GetKey(KeyCode.W) ||
                             Input.GetKey(KeyCode.UpArrow) ||
                             (Input.GetMouseButton(0) && !pointerOverUI);

            // Tecla ESC o Retorn torna al menú
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                OnBackClicked();
            }
        }

        private void ScrollCredits()
        {
            if (scrollContent == null) return;

            float currentSpeed = scrollSpeed * (isAccelerating ? fastScrollMultiplier : 1f);
            scrollContent.anchoredPosition += new Vector2(0f, currentSpeed * Time.unscaledDeltaTime);

            float dynamicThreshold = Mathf.Max(resetPositionThreshold, initialPosition.y + scrollContent.rect.height + 200f);
            if (scrollContent.anchoredPosition.y > dynamicThreshold)
            {
                scrollContent.anchoredPosition = initialPosition;
            }
        }

        public void OnBackClicked()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }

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
    }
}
