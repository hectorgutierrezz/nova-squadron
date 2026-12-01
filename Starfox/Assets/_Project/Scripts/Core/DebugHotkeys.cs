using UnityEngine;
using Starfox.Player;

namespace Starfox.Core
{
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

            // Tecla 0: inici del nivell
            if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))
            {
                ExecuteCheckpointJump(0, "Inici del Nivell");
            }
            // Tecla 1: checkpoint 1
            else if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1))
            {
                ExecuteCheckpointJump(1, "Checkpoint 1");
            }
            // Tecla 2: checkpoint 2
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))
            {
                ExecuteCheckpointJump(2, "Checkpoint 2");
            }
            // Tecla 3: combat contra el boss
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

            bool wasGameOver = GameManager.Instance != null && (GameManager.Instance.CurrentLives <= 0 || GameManager.Instance.CurrentState == GameState.GameOver);

            // Si el joc estava acabat, en pausa o amb una reaparició pendent, es torna a l'estat jugable
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CancelPendingRespawn();
                if (wasGameOver || checkpointIndex == 0)
                {
                    GameManager.Instance.ResetGameSession();
                }
                GameManager.Instance.SetCheckpointIndex(checkpointIndex);
                if (GameManager.Instance.CurrentState != GameState.Playing)
                {
                    GameManager.Instance.SetState(GameState.Playing);
                }
            }

            // Les armes es restableixen en tornar a l'inici o en sortir del game over
            if (checkpointIndex == 0 || wasGameOver)
            {
                var laserWeapon = FindAnyObjectByType<LaserWeapon>();
                if (laserWeapon != null) laserWeapon.ResetLaserLevel();

                var bombWeapon = FindAnyObjectByType<BombWeapon>();
                if (bombWeapon != null) bombWeapon.ResetBombs();
            }

            // Un sol teletransport restableix escut, raïl, triggers, onades, boss i HUD
            CheckpointManager.Instance.TeleportToCheckpoint(checkpointIndex, resetShipPosition: true);

            Debug.Log($"[DebugHotkeys] Salt executat a: {checkpointName} (Index {checkpointIndex})");
        }
    }
}
