using UnityEngine;
using Starfox.Player;

namespace Starfox.Core
{
    /// <summary>
    /// Implementa les tecles de debug '0', '1', '2' i '3' exigides a l'enunciat (PDF, pàg. 3)
    /// per saltar directament a l'inici, al primer o segon checkpoint, o al Boss final.
    /// </summary>
    public class DebugHotkeys : MonoBehaviour
    {
        [Header("Activar tecles de debug")]
        [SerializeField] private bool enableHotkeys = true;

        private PlayerHealthShield playerHealth;

        private void Awake()
        {
            if (playerHealth == null)
            {
                playerHealth = FindAnyObjectByType<PlayerHealthShield>();
            }
        }

        private void Update()
        {
            if (!enableHotkeys) return;

            // Tecla 0: Inici del Nivell
            if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
            {
                ExecuteCheckpointJump(0, "Inici del Nivell");
            }
            // Tecla 1: Checkpoint 1
            else if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                ExecuteCheckpointJump(1, "Checkpoint 1");
            }
            // Tecla 2: Checkpoint 2
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                ExecuteCheckpointJump(2, "Checkpoint 2");
            }
            // Tecla 3: Combat contra el Boss Final
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3))
            {
                ExecuteCheckpointJump(3, "Boss Final Arena");
            }
        }

        private void ExecuteCheckpointJump(int checkpointIndex, string checkpointName)
        {
            if (CheckpointManager.Instance == null)
            {
                Debug.LogWarning("[DebugHotkeys] No s'ha trobat CheckpointManager a l'escena.");
                return;
            }

            // Si el joc estava en GameOver/Victory/Pausat o amb una reaparició pendent, restablir estat jugable
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CancelPendingRespawn();
                if (GameManager.Instance.CurrentLives <= 0)
                {
                    GameManager.Instance.ResetGameSession();
                }
                if (GameManager.Instance.CurrentState != GameState.Playing)
                {
                    GameManager.Instance.SetState(GameState.Playing);
                }
            }

            // Restablir escut complet si la nau estava malmesa; si estava morta, CheckpointManager la reviu en TeleportToCheckpoint
            if (playerHealth == null)
            {
                playerHealth = FindAnyObjectByType<PlayerHealthShield>();
            }
            bool wasDead = playerHealth != null && playerHealth.IsDead;

            if (playerHealth != null && !wasDead)
            {
                playerHealth.HealShield(playerHealth.MaxShield);
            }

            // Primer notificar el checkpoint (GameManager actualitza CurrentCheckpointIndex;
            // si el jugador era mort, CheckpointManager executa TeleportToCheckpoint aquí mateix).
            GameEvents.TriggerCheckpointReached(checkpointIndex);
            if (!wasDead)
            {
                CheckpointManager.Instance.TeleportToCheckpoint(checkpointIndex, resetShipPosition: true);
            }
            else if (playerHealth != null && playerHealth.IsDead)
            {
                // Salvaguarda per si CheckpointManager no estava subscrit en aquell instant
                CheckpointManager.Instance.TeleportToCheckpoint(checkpointIndex, resetShipPosition: true);
            }

            Debug.Log($"[DebugHotkeys] Salt executat a: {checkpointName} (Index {checkpointIndex})");
        }
    }
}
