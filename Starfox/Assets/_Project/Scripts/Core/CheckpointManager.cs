using System;
using System.Collections.Generic;
using UnityEngine;
using Starfox.Player;
using Starfox.Level;
using Starfox.Enemies;

namespace Starfox.Core
{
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

        public void TeleportToCheckpoint(int index, bool resetShipPosition = true)
        {
            FindSceneReferences();

            float targetZ = GetCheckpointZ(index);

            // Raïl: LevelController decideix a OnPlayerRespawned si s'ha d'aturar a l'arena del boss
            if (railMover != null)
            {
                railMover.TeleportToZ(targetZ);
                railMover.SetPause(false);
            }

            // Nau al centre del raïl i barrel roll cancel·lat
            if (playerShip != null && resetShipPosition)
            {
                playerShip.ResetShipState(Vector3.zero);
            }

            // La càmera se situa de cop, sense desplaçar-se des de la posició anterior
            if (cameraFollower != null)
            {
                cameraFollower.SnapToTarget();
            }

            // Projectils, efectes del pool, míssils i drops que quedin de l'intent anterior
            CleanActiveProjectiles();

            // Només els checkpoints posteriors; el de targetZ no, o es tornaria a disparar
            ResetSubsequentTriggers(targetZ);

            // Es notifica la reaparició amb la posició real del raïl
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
                PlayerLaserProjectile[] activeLasers = FindObjectsByType<PlayerLaserProjectile>();
                for (int i = 0; i < activeLasers.Length; i++)
                {
                    if (activeLasers[i].gameObject.activeSelf) activeLasers[i].ForceReturnToPool();
                }

                PlayerBombProjectile[] activeBombs = FindObjectsByType<PlayerBombProjectile>();
                for (int i = 0; i < activeBombs.Length; i++)
                {
                    if (activeBombs[i].gameObject.activeSelf) activeBombs[i].ForceReturnToPool();
                }

                EnemyLaserProjectile[] activeEnemyLasers = FindObjectsByType<EnemyLaserProjectile>();
                for (int i = 0; i < activeEnemyLasers.Length; i++)
                {
                    if (activeEnemyLasers[i].gameObject.activeSelf) activeEnemyLasers[i].ForceReturnToPool();
                }
            }

            BossMissile[] activeMissiles = FindObjectsByType<BossMissile>();
            for (int i = 0; i < activeMissiles.Length; i++)
            {
                if (activeMissiles[i] != null)
                {
                    Destroy(activeMissiles[i].gameObject);
                }
            }

            // Tots els drops creats en temps d'execució, també els inactius
            PickupBase[] pickups = FindObjectsByType<PickupBase>(FindObjectsInactive.Include);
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
            CheckpointTrigger[] triggers = FindObjectsByType<CheckpointTrigger>(FindObjectsInactive.Include);
            for (int i = 0; i < triggers.Length; i++)
            {
                // Només es restableixen els triggers per davant del punt de reaparició; l'actual i els anteriors
                // es marquen com a assolits perquè no es tornin a disparar en reaparèixer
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
