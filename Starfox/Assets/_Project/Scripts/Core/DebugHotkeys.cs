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
        private LaserWeapon laserWeapon;
        private BombWeapon bombWeapon;

        // Powerups que portava la nau l'últim cop que va arribar a cada checkpoint (0: inici, 1, 2, 3: boss)
        private int[] savedLaserLevel = new int[4];
        private int[] savedBombs = new int[4];
        private bool[] hasSavedPowerups = new bool[4];
        private int lastCheckpointIndex = 0;

        private void Awake()
        {
            if (playerHealth == null)
            {
                playerHealth = FindAnyObjectByType<PlayerHealthShield>();
            }
            laserWeapon = FindAnyObjectByType<LaserWeapon>();
            bombWeapon = FindAnyObjectByType<BombWeapon>();
        }

        private void Update()
        {
            SavePowerupsIfNewCheckpoint();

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

            bool wasGameOver = GameManager.Instance != null && (GameManager.Instance.CurrentLives <= 0 || GameManager.Instance.CurrentState == GameState.GameOver);

            // Si el joc estava en GameOver/Victory/Pausat o amb una reaparició pendent, restablir estat jugable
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

            // A l'inici (0) es comença amb les armes per defecte.
            // A la resta de checkpoints es recuperen els powerups que es portaven en passar-hi.
            if (checkpointIndex == 0)
            {
                ResetPowerups();
            }
            else if (hasSavedPowerups[checkpointIndex])
            {
                RestorePowerups(checkpointIndex);
            }
            else if (wasGameOver)
            {
                ResetPowerups();
            }

            // Teletransport únic i determinista (restableix escut, raïl, triggers, onades, boss i HUD)
            CheckpointManager.Instance.TeleportToCheckpoint(checkpointIndex, resetShipPosition: true);

            Debug.Log($"[DebugHotkeys] Salt executat a: {checkpointName} (Index {checkpointIndex})");
        }

        // Quan el GameManager canvia de checkpoint (trigger del nivell o arribada al boss) es guarden les armes
        private void SavePowerupsIfNewCheckpoint()
        {
            if (GameManager.Instance == null) return;

            int index = GameManager.Instance.CurrentCheckpointIndex;
            if (index == lastCheckpointIndex) return;
            lastCheckpointIndex = index;

            if (index < 1 || index > 3) return;
            if (laserWeapon != null) savedLaserLevel[index] = laserWeapon.CurrentLevel;
            if (bombWeapon != null) savedBombs[index] = bombWeapon.CurrentBombs;
            hasSavedPowerups[index] = true;
        }

        private void RestorePowerups(int index)
        {
            if (laserWeapon != null) laserWeapon.SetLaserLevel(savedLaserLevel[index]);
            if (bombWeapon != null) bombWeapon.SetBombs(savedBombs[index]);
        }

        private void ResetPowerups()
        {
            if (laserWeapon != null) laserWeapon.ResetLaserLevel();
            if (bombWeapon != null) bombWeapon.ResetBombs();
        }
    }
}
