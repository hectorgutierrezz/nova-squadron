using System;
using System.Collections.Generic;
using UnityEngine;
using Starfox.Core;
using Starfox.Player;
using Starfox.Enemies;

namespace Starfox.Level
{
    [System.Serializable]
    public class LevelSegment
    {
        public string segmentName;
        public float startZ;
        public float endZ;
        public int checkpointIndex; // -1 si no hi ha checkpoint a l'inici d'aquest tram
        [TextArea(2, 3)]
        public string description;
    }

    /// <summary>
    /// Controlador mestre de la progressió del nivell seguint la calibració de ~5 minuts totals (B5.1):
    /// - Tram 1 (0:00–1:35 / 95s / Z: 0–2375m): Entrada urbana, caces interceptors, anells de guarició.
    /// - Tram 2 (1:35–3:10 / 95s / Z: 2375–4750m): Canyó amb asteroides, vehicles terrestres, millores de làser.
    /// - Tram 3 (3:10–4:15 / 65s / Z: 4750–6375m): Base fortificada amb torretes fixes, barreres làser, bombes.
    /// - Tram 4 (4:15–5:00 / 45s / Z: 6375m): Arena del Boss Final amb aturada del raïl fins a la victòria.
    /// </summary>
    [DefaultExecutionOrder(-15)]
    public class LevelController : MonoBehaviour
    {
        public static LevelController Instance { get; private set; }

        [Header("Configuració de Trams (B5.1)")]
        [SerializeField] private float railSpeed = 25f;
        [SerializeField] private float bossArenaZ = 6375f;

        [SerializeField] private List<LevelSegment> segments = new List<LevelSegment>
        {
            new LevelSegment
            {
                segmentName = "Sector Urbà - Entrada a la ciutat",
                startZ = 0f,
                endZ = 2375f,
                checkpointIndex = 0,
                description = "Vol ras entre edificis amb esquadrons de caces ràpids i anells d'escut."
            },
            new LevelSegment
            {
                segmentName = "Canyó d'Asteroides i Defenses",
                startZ = 2375f,
                endZ = 4750f,
                checkpointIndex = 1,
                description = "Camp d'asteroides dens, vehicles de terra pesats i millores de canó làser."
            },
            new LevelSegment
            {
                segmentName = "Complex Militar Fortificat",
                startZ = 4750f,
                endZ = 6375f,
                checkpointIndex = 2,
                description = "Base amb torretes telegrafiades fixes, portes d'energia i recàrregues de bombes."
            },
            new LevelSegment
            {
                segmentName = "Arena del Boss: Nau Nodrissa 'Gorgon'",
                startZ = 6375f,
                endZ = 6375f,
                checkpointIndex = 3,
                description = "Combat final en arena tancada amb la nau capitana enemiga."
            }
        };

        [Header("Referències")]
        [SerializeField] private RailMover railMover;
        [SerializeField] private BossController bossController;

        private float levelElapsedTime = 0f;
        private bool isBossArenaReached = false;
        private LevelSegment currentSegment;

        public float RailSpeed => railSpeed;
        public float BossArenaZ => bossArenaZ;
        public float LevelElapsedTime => levelElapsedTime;
        public float TotalLevelLengthZ => bossArenaZ;
        public LevelSegment CurrentSegment => currentSegment;

        public float ProgressPercentage
        {
            get
            {
                if (railMover == null || bossArenaZ <= 0f) return 0f;
                return Mathf.Clamp01(railMover.transform.position.z / bossArenaZ);
            }
        }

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

            if (railMover == null) railMover = FindAnyObjectByType<RailMover>();
            if (bossController == null) bossController = FindAnyObjectByType<BossController>(FindObjectsInactive.Include);

            if (railMover != null)
            {
                railMover.SetSpeed(railSpeed);
            }
        }

        private void Start()
        {
            UpdateCurrentSegment();
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            GameEvents.OnPlayerRespawned += HandlePlayerRespawned;
            GameEvents.OnCheckpointReached += HandleCheckpointReached;
            GameEvents.OnBossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            GameEvents.OnPlayerRespawned -= HandlePlayerRespawned;
            GameEvents.OnCheckpointReached -= HandleCheckpointReached;
            GameEvents.OnBossDefeated -= HandleBossDefeated;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            levelElapsedTime += Time.deltaTime;

            if (railMover == null) return;

            float currentZ = railMover.transform.position.z;

            // Detectar canvi de tram
            UpdateCurrentSegment();

            // Detectar arribada a l'arena del Boss
            if (!isBossArenaReached && currentZ >= bossArenaZ)
            {
                ReachBossArena();
            }
        }

        private void UpdateCurrentSegment()
        {
            if (railMover == null) return;
            float z = railMover.transform.position.z;

            for (int i = 0; i < segments.Count; i++)
            {
                if (z >= segments[i].startZ && (z < segments[i].endZ || i == segments.Count - 1))
                {
                    if (currentSegment != segments[i])
                    {
                        currentSegment = segments[i];
                    }
                    break;
                }
            }
        }

        private void ReachBossArena()
        {
            isBossArenaReached = true;

            // Garantir que el checkpoint 3 queda registrat en arribar a l'arena del Boss
            if (GameManager.Instance != null && GameManager.Instance.CurrentCheckpointIndex < 3)
            {
                GameManager.Instance.SetCheckpointIndex(3);
            }

            // Aturar l'avanç continu en Z del raïl (la nau manté moviment lliure X/Y amb WASD)
            if (railMover != null)
            {
                railMover.SetPause(true);
                railMover.TeleportToZ(bossArenaZ);
            }

            // Activar el Boss fins i tot si estava inactiu
            if (bossController == null)
            {
                bossController = FindAnyObjectByType<BossController>(FindObjectsInactive.Include);
            }

            if (bossController != null)
            {
                if (!bossController.gameObject.activeSelf) bossController.gameObject.SetActive(true);
                bossController.ActivateBoss();
            }
        }

        private void HandlePlayerRespawned(Vector3 respawnPos)
        {
            if (respawnPos.z <= 1f)
            {
                levelElapsedTime = 0f;
            }

            if (bossController == null)
            {
                bossController = FindAnyObjectByType<BossController>(FindObjectsInactive.Include);
            }
            if (bossController != null)
            {
                bossController.ResetBoss();
            }

            // Restablir entitats independents (fora de WaveTrigger.preplacedWaveRoot) per davant de respawnPos.z
            ResetStandaloneEntitiesAhead(respawnPos.z);

            if (respawnPos.z < bossArenaZ)
            {
                isBossArenaReached = false;
                if (railMover != null)
                {
                    railMover.SetPause(false);
                }
            }
            else
            {
                // Salt directe / reaparició a l'arena del Boss (tecla debug '3'): re-activar l'arena i aturar el raïl
                ReachBossArena();
            }
            UpdateCurrentSegment();
        }

        private void ResetStandaloneEntitiesAhead(float minZ)
        {
            var waveRoots = new HashSet<Transform>();
            WaveTrigger[] waves = FindObjectsByType<WaveTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < waves.Length; i++)
            {
                if (waves[i].PreplacedWaveRoot != null) waveRoots.Add(waves[i].PreplacedWaveRoot.transform);
            }

            bool IsManagedByWave(Transform t)
            {
                foreach (var root in waveRoots)
                {
                    if (t == root || t.IsChildOf(root)) return true;
                }
                return false;
            }

            PickupBase[] pickups = FindObjectsByType<PickupBase>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < pickups.Length; i++)
            {
                if (!pickups[i].IsRuntimeDrop && !IsManagedByWave(pickups[i].transform) && pickups[i].transform.position.z >= minZ - 5f)
                    pickups[i].ResetPickup();
            }

            AsteroidObstacle[] asteroids = FindObjectsByType<AsteroidObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < asteroids.Length; i++)
            {
                if (!IsManagedByWave(asteroids[i].transform) && asteroids[i].transform.position.z >= minZ - 5f)
                    asteroids[i].ResetObstacle();
            }

            LaserGateObstacle[] gates = FindObjectsByType<LaserGateObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < gates.Length; i++)
            {
                if (!IsManagedByWave(gates[i].transform) && gates[i].transform.position.z >= minZ - 5f)
                    gates[i].ResetObstacle();
            }

            BuildingObstacle[] buildings = FindObjectsByType<BuildingObstacle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < buildings.Length; i++)
            {
                if (!IsManagedByWave(buildings[i].transform) && buildings[i].transform.position.z >= minZ - 5f)
                    buildings[i].ResetObstacle();
            }

            EnemyBase[] enemies = FindObjectsByType<EnemyBase>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (!IsManagedByWave(enemies[i].transform) && enemies[i].transform.position.z >= minZ - 5f)
                    enemies[i].ResetEnemy();
            }
        }

        private void HandleCheckpointReached(int index)
        {
            UpdateCurrentSegment();
        }

        private void HandleBossDefeated()
        {
            // El GameManager activarà l'estat GameState.Victory
        }

        /// <summary>
        /// Torna a activar l'avanç del raïl (si fos necessari per a una cinemàtica de sortida post-boss).
        /// </summary>
        public void ResumeRailMovement()
        {
            if (railMover != null)
            {
                railMover.SetPause(false);
            }
        }
    }
}
