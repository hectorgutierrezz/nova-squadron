using System;
using UnityEngine;

namespace Starfox.Core
{
    /// <summary>
    /// Bus d'esdeveniments estàtic per desacoblar el jugador, les armes, el HUD i el GameManager.
    /// </summary>
    public static class GameEvents
    {
        // Estat global del joc
        public static event Action<GameState> OnGameStateChanged;

        // Estat del jugador i recursos
        public static event Action<float, float> OnShieldChanged; // actual, màxim
        public static event Action<int> OnLivesChanged;           // vides restants
        public static event Action<int> OnBombsChanged;           // bombes restants
        public static event Action<int> OnLaserLevelChanged;      // nivell làser (1..3)
        
        // Cicle de vida del jugador
        public static event Action OnPlayerDamaged;
        public static event Action OnPlayerDied;
        public static event Action<int> OnRespawnRequested;       // índex de checkpoint per reaparèixer
        public static event Action<Vector3> OnPlayerRespawned;

        // Progrés i checkpoints
        public static event Action<int> OnCheckpointReached;      // índex (0: inici, 1: cp1, 2: cp2, 3: boss)
        public static event Action<string, float> OnBossSpawned;  // nom del boss, màxima vida
        public static event Action<float, float> OnBossHealthChanged; // vida actual, vida màxima
        public static event Action OnBossDefeated;

        // Mètodes disparadors d'esdeveniments
        public static void TriggerGameStateChanged(GameState state) => OnGameStateChanged?.Invoke(state);
        public static void TriggerShieldChanged(float current, float max) => OnShieldChanged?.Invoke(current, max);
        public static void TriggerLivesChanged(int lives) => OnLivesChanged?.Invoke(lives);
        public static void TriggerBombsChanged(int bombs) => OnBombsChanged?.Invoke(bombs);
        public static void TriggerLaserLevelChanged(int level) => OnLaserLevelChanged?.Invoke(level);
        
        public static void TriggerPlayerDamaged() => OnPlayerDamaged?.Invoke();
        public static void TriggerPlayerDied() => OnPlayerDied?.Invoke();
        public static void TriggerRespawnRequested(int checkpointIndex) => OnRespawnRequested?.Invoke(checkpointIndex);
        public static void TriggerPlayerRespawned(Vector3 position) => OnPlayerRespawned?.Invoke(position);

        public static void TriggerCheckpointReached(int index) => OnCheckpointReached?.Invoke(index);
        public static void TriggerBossSpawned(string name, float maxHealth) => OnBossSpawned?.Invoke(name, maxHealth);
        public static void TriggerBossHealthChanged(float current, float max) => OnBossHealthChanged?.Invoke(current, max);
        public static void TriggerBossDefeated() => OnBossDefeated?.Invoke();

        /// <summary>
        /// Neteja tots els subscriptors estàtics en reiniciar el domini o Play Mode.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearAllListeners()
        {
            OnGameStateChanged = null;
            OnShieldChanged = null;
            OnLivesChanged = null;
            OnBombsChanged = null;
            OnLaserLevelChanged = null;

            OnPlayerDamaged = null;
            OnPlayerDied = null;
            OnRespawnRequested = null;
            OnPlayerRespawned = null;

            OnCheckpointReached = null;
            OnBossSpawned = null;
            OnBossHealthChanged = null;
            OnBossDefeated = null;
        }
    }
}
