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

            // Si el joc estava en GameOver o Pausat, restablir l'estat a Playing
            if (GameManager.Instance != null)
            {
                if (GameManager.Instance.CurrentState != GameState.Playing)
                {
                    GameManager.Instance.SetState(GameState.Playing);
                }
            }

            // Restablir escut complet si la nau estava malmesa o destruïda
            if (playerHealth == null)
            {
                playerHealth = FindAnyObjectByType<PlayerHealthShield>();
            }
            if (playerHealth != null)
            {
                playerHealth.HealShield(playerHealth.MaxShield);
            }

            // Executar el salt al checkpoint: primer notificar el checkpoint (GameManager actualitza CurrentCheckpointIndex),
            // després teleportar (CheckpointManager usa ja l'índex actualitzat).
            GameEvents.TriggerCheckpointReached(checkpointIndex);
            CheckpointManager.Instance.TeleportToCheckpoint(checkpointIndex, resetShipPosition: true);

            Debug.Log($"[DebugHotkeys] Salt executat a: {checkpointName} (Index {checkpointIndex})");
        }
    }
}
