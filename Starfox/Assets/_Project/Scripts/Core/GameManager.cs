using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Starfox.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        GameOver,
        Victory
    }

    /// <summary>
    /// Gestor global del cicle de vida del joc, vides globals i canvis d'escena.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Configuració de Vides")]
        [SerializeField] private int initialLives = 3;
        [SerializeField] private int maxLives = 9;
        public int CurrentLives { get; private set; }

        [Header("Noms de les Escenes")]
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string gameplayScene = "Gameplay";
        [SerializeField] private string creditsScene = "Credits";

        public GameState CurrentState { get; private set; } = GameState.MainMenu;

        public int CurrentCheckpointIndex { get; private set; } = 0; // 0: Inici, 1: CP1, 2: CP2, 3: Boss

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            ResetGameSession();
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerDied += HandlePlayerDied;
            GameEvents.OnCheckpointReached += HandleCheckpointReached;
            GameEvents.OnBossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            GameEvents.OnCheckpointReached -= HandleCheckpointReached;
            GameEvents.OnBossDefeated -= HandleBossDefeated;
        }

        public void ResetGameSession()
        {
            CurrentLives = initialLives;
            CurrentCheckpointIndex = 0;
            GameEvents.TriggerLivesChanged(CurrentLives);
        }

        public void SetState(GameState newState)
        {
            CurrentState = newState;
            Time.timeScale = (newState == GameState.Paused) ? 0f : 1f;
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }

        private void HandlePlayerDied()
        {
            CurrentLives--;
            GameEvents.TriggerLivesChanged(CurrentLives);

            if (CurrentLives > 0)
            {
                // Reaparició des de l'últim checkpoint assolit
                StartCoroutine(RespawnRoutine());
            }
            else
            {
                // Seqüència de Game Over
                SetState(GameState.GameOver);
            }
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(2.0f);
            // El RailMover / CheckpointManager s'encarregarà de reubicar la nau
            GameEvents.TriggerCheckpointReached(CurrentCheckpointIndex);
        }

        private void HandleCheckpointReached(int index)
        {
            CurrentCheckpointIndex = index;
        }

        private void HandleBossDefeated()
        {
            SetState(GameState.Victory);
        }

        #region Navegació d'Escenes
        public void LoadMainMenu()
        {
            SetState(GameState.MainMenu);
            SceneManager.LoadScene(mainMenuScene);
        }

        public void StartNewGame()
        {
            ResetGameSession();
            SetState(GameState.Playing);
            SceneManager.LoadScene(gameplayScene);
        }

        public void RestartCurrentGame()
        {
            ResetGameSession();
            SetState(GameState.Playing);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void LoadCredits()
        {
            SetState(GameState.MainMenu);
            SceneManager.LoadScene(creditsScene);
        }
        #endregion
    }
}
