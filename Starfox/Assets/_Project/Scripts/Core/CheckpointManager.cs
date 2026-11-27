using System;
using System.Collections.Generic;
using UnityEngine;
using Starfox.Player;
using Starfox.Level;
using Starfox.Enemies;

namespace Starfox.Core
{
    /// <summary>
    /// Gestiona els punts de control (Checkpoints) del nivell, el teletransport del raïl i de la nau,
    /// la neteja de projectils en reaparèixer i la coordinació amb les tecles de debug 0-3.
    /// </summary>
    [DefaultExecutionOrder(-25)]
    public class CheckpointManager : MonoBehaviour
    {
        public static CheckpointManager Instance { get; private set; }

        [System.Serializable]
        public struct CheckpointPoint
        {
            public int index;
            public string description;
            public float railZPosition;
        }

        [Header("Punts de Control (0: Inici, 1: CP1, 2: CP2, 3: Boss)")]
        [SerializeField] private List<CheckpointPoint> checkpoints = new List<CheckpointPoint>
        {
            new CheckpointPoint { index = 0, description = "Inici del Nivell (0:00)", railZPosition = 0f },
            new CheckpointPoint { index = 1, description = "Checkpoint 1 - Canyó (1:35)", railZPosition = 2375f },
            new CheckpointPoint { index = 2, description = "Checkpoint 2 - Base Militar (3:10)", railZPosition = 4750f },
            new CheckpointPoint { index = 3, description = "Boss Final - Nau Nodrissa (4:15)", railZPosition = 6375f }
        };

        [Header("Referències d'Escena")]
        [SerializeField] private RailMover railMover;
        [SerializeField] private PlayerShipController playerShip;
        [SerializeField] private RailCameraFollower cameraFollower;
        [SerializeField] private PlayerHealthShield playerHealth;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticInstance() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            FindSceneReferences();
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            GameEvents.OnRespawnRequested += HandleRespawnRequested;
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            GameEvents.OnRespawnRequested -= HandleRespawnRequested;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void FindSceneReferences()
        {
            if (railMover == null) railMover = FindAnyObjectByType<RailMover>();
            if (playerShip == null) playerShip = FindAnyObjectByType<PlayerShipController>();
            if (cameraFollower == null) cameraFollower = FindAnyObjectByType<RailCameraFollower>();
            if (playerHealth == null) playerHealth = FindAnyObjectByType<PlayerHealthShield>();
        }

        private void HandleRespawnRequested(int index)
        {
            TeleportToCheckpoint(index, resetShipPosition: true);
        }

        /// <summary>
        /// Obté la posició en Z associada a un índex de checkpoint.
        /// </summary>
        public float GetCheckpointZ(int index)
        {
            for (int i = 0; i < checkpoints.Count; i++)
            {
                if (checkpoints[i].index == index)
                {
                    return checkpoints[i].railZPosition;
                }
            }
            Debug.LogWarning($"[CheckpointManager] Índex de checkpoint desconegut: {index}. Es retorna Z=0.");
            return 0f;
        }

        /// <summary>
        /// Teletransporta el raïl i la nau a la posició Z exacta d'un checkpoint,
        /// netejant projectils actius, restablint entitats i sincronitzant la càmera.
        /// </summary>
        public void TeleportToCheckpoint(int index, bool resetShipPosition = true)
        {
            FindSceneReferences();

            float targetZ = GetCheckpointZ(index);

            // 1. Reposicionar el Raïl (LevelController decidirà a OnPlayerRespawned si cal pausar-lo a l'arena del Boss)
            if (railMover != null)
            {
                railMover.TeleportToZ(targetZ);
                railMover.SetPause(false);
            }

            // 2. Reposicionar la nau a coordenades locals (0, 0, 0) i cancel·lar qualsevol Barrel Roll actiu
            if (playerShip != null && resetShipPosition)
            {
                playerShip.ResetShipState(Vector3.zero);
            }

            // 3. Sincronitzar la càmera de raïl immediatament
            if (cameraFollower != null)
            {
                cameraFollower.SnapToTarget();
            }

            // 4. Netejar projectils, VFX pooled, míssils i drops residuals
            CleanActiveProjectiles();

            // 5. Restablir triggers de checkpoint estrictament posteriors (no el propi trigger de targetZ!)
            ResetSubsequentTriggers(targetZ);

            // 6. Notificar la reaparició / canvi d'estat amb la posició real del raïl
            Vector3 worldPos = railMover != null ? railMover.transform.position : new Vector3(0f, 0f, targetZ);
            GameEvents.TriggerPlayerRespawned(worldPos);
        }

        private void CleanActiveProjectiles()
        {
            if (ObjectPool.Instance != null)
            {
                ObjectPool.Instance.DespawnAllActive();
            }
            else
            {
                PlayerLaserProjectile[] activeLasers = FindObjectsByType<PlayerLaserProjectile>(FindObjectsSortMode.None);
                for (int i = 0; i < activeLasers.Length; i++)
                {
                    if (activeLasers[i].gameObject.activeSelf) activeLasers[i].ForceReturnToPool();
                }

                PlayerBombProjectile[] activeBombs = FindObjectsByType<PlayerBombProjectile>(FindObjectsSortMode.None);
                for (int i = 0; i < activeBombs.Length; i++)
                {
                    if (activeBombs[i].gameObject.activeSelf) activeBombs[i].ForceReturnToPool();
                }

                EnemyLaserProjectile[] activeEnemyLasers = FindObjectsByType<EnemyLaserProjectile>(FindObjectsSortMode.None);
                for (int i = 0; i < activeEnemyLasers.Length; i++)
                {
                    if (activeEnemyLasers[i].gameObject.activeSelf) activeEnemyLasers[i].ForceReturnToPool();
                }
            }

            // Neteja de míssils guiats del Boss
            BossMissile[] activeMissiles = FindObjectsByType<BossMissile>(FindObjectsSortMode.None);
            for (int i = 0; i < activeMissiles.Length; i++)
            {
                if (activeMissiles[i] != null)
                {
                    Destroy(activeMissiles[i].gameObject);
                }
            }

            // Neteja de TOTS els ítems dropejats dinàmicament (incloent-hi inactius/zombis)
            PickupBase[] pickups = FindObjectsByType<PickupBase>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] != null && pickups[i].IsRuntimeDrop)
                {
                    Destroy(pickups[i].gameObject);
                }
            }
        }

        private void ResetSubsequentTriggers(float currentZ)
        {
            CheckpointTrigger[] triggers = FindObjectsByType<CheckpointTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < triggers.Length; i++)
            {
                // Només restablir triggers estrictament per davant del punt de reaparició;
                // marcar els anteriors/actuals com a ja assolits per evitar doble disparament immediat.
                if (triggers[i].transform.position.z > currentZ + 5f)
                {
                    triggers[i].ResetTrigger();
                }
                else
                {
                    triggers[i].MarkAsTriggered();
                }
            }
        }
    }
}
