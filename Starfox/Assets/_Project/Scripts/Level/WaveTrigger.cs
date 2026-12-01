using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Starfox.Core;
using Starfox.Player;
using Starfox.Enemies;

namespace Starfox.Level
{
    [System.Serializable]
    public class WaveSpawnEntry
    {
        [Tooltip("Prefab de l'enemic, obstacle o ítem.")]
        public GameObject prefab;
        [Tooltip("Posició local respecte al punt del trigger o posició absoluta.")]
        public Vector3 spawnOffset;
        [Tooltip("Retard abans de fer aparèixer aquesta unitat (segons).")]
        public float spawnDelay = 0f;
    }

    public class WaveTrigger : MonoBehaviour
    {
        [Header("Activació en Z")]
        [Tooltip("Coordenada Z del raïl a partir de la qual s'activa l'onada.")]
        [SerializeField] private float triggerZ = 100f;
        [Tooltip("Distància d'avís previ per activar l'onada (metres davant la nau).")]
        [SerializeField] private float activationDistanceThreshold = 120f;

        [Header("Onada Pre-col·locada (Opció A)")]
        [Tooltip("Objecte pare que conté tots els enemics/obstacles d'aquesta secció (desactivats a l'inici).")]
        [SerializeField] private GameObject preplacedWaveRoot;

        [Header("Generació Dinàmica per Prefabs (Opció B)")]
        [SerializeField] private List<WaveSpawnEntry> dynamicSpawns = new List<WaveSpawnEntry>();

        [Header("Estat")]
        [SerializeField] private bool hasTriggered = false;

        private RailMover railMover;
        private List<GameObject> spawnedInstances = new List<GameObject>();
        private List<Coroutine> activeCoroutines = new List<Coroutine>();

        public float TriggerZ => triggerZ;
        public bool HasTriggered => hasTriggered;
        public GameObject PreplacedWaveRoot => preplacedWaveRoot;

        private void Awake()
        {
            if (preplacedWaveRoot != null)
            {
                preplacedWaveRoot.SetActive(false);
            }
        }

        private void Start()
        {
            if (railMover == null)
            {
                railMover = FindAnyObjectByType<RailMover>();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerRespawned += HandlePlayerRespawned;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerRespawned -= HandlePlayerRespawned;
            StopAllWaveCoroutines();
        }

        private void Update()
        {
            if (hasTriggered || Time.timeScale <= 0f) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;
            if (railMover == null) return;

            float currentZ = railMover.transform.position.z;

            if (currentZ >= (triggerZ - activationDistanceThreshold))
            {
                ActivateWave();
            }
        }

        public void ActivateWave()
        {
            if (hasTriggered) return;
            hasTriggered = true;

            // Contingut col·locat a l'escena
            if (preplacedWaveRoot != null)
            {
                preplacedWaveRoot.SetActive(true);
            }

            // Entrades que s'instancien des de prefab
            for (int i = 0; i < dynamicSpawns.Count; i++)
            {
                WaveSpawnEntry entry = dynamicSpawns[i];
                if (entry.prefab != null)
                {
                    if (entry.spawnDelay <= 0f)
                    {
                        SpawnEntry(entry);
                    }
                    else
                    {
                        Coroutine c = StartCoroutine(DelayedSpawnRoutine(entry));
                        activeCoroutines.Add(c);
                    }
                }
            }
        }

        private IEnumerator DelayedSpawnRoutine(WaveSpawnEntry entry)
        {
            yield return new WaitForSeconds(entry.spawnDelay);
            SpawnEntry(entry);
        }

        private void SpawnEntry(WaveSpawnEntry entry)
        {
            Vector3 anchor = Mathf.Abs(transform.position.z - triggerZ) > 1f
                ? new Vector3(transform.position.x, transform.position.y, triggerZ)
                : transform.position;
            Vector3 spawnPos = anchor + entry.spawnOffset;
            GameObject instance = Instantiate(entry.prefab, spawnPos, entry.prefab.transform.rotation);
            spawnedInstances.Add(instance);
        }

        private void HandlePlayerRespawned(Vector3 respawnPos)
        {
            // Si el jugador reapareix abans d'aquesta onada o just al seu inici, es reinicia
            if (respawnPos.z <= triggerZ)
            {
                ResetWave();
            }
            // Si reapareix més enllà, l'onada es dona per disparada perquè no s'activi enrere
            else
            {
                hasTriggered = true;
                StopAllWaveCoroutines();
                CleanupSpawnedInstances();
                if (preplacedWaveRoot != null)
                {
                    preplacedWaveRoot.SetActive(false);
                }
            }
        }

        public void ResetWave()
        {
            hasTriggered = false;
            StopAllWaveCoroutines();
            CleanupSpawnedInstances();

            if (preplacedWaveRoot != null)
            {
                preplacedWaveRoot.SetActive(false);

                // Les entitats col·locades tornen al seu estat inicial i esperen
                // que ActivateWave torni a activar preplacedWaveRoot
                var enemies = preplacedWaveRoot.GetComponentsInChildren<EnemyBase>(true);
                for (int i = 0; i < enemies.Length; i++)
                {
                    enemies[i].ResetEnemy();
                }

                var pickups = preplacedWaveRoot.GetComponentsInChildren<PickupBase>(true);
                for (int i = 0; i < pickups.Length; i++)
                {
                    pickups[i].ResetPickup();
                }

                var asteroids = preplacedWaveRoot.GetComponentsInChildren<AsteroidObstacle>(true);
                for (int i = 0; i < asteroids.Length; i++)
                {
                    asteroids[i].ResetObstacle();
                }

                var laserGates = preplacedWaveRoot.GetComponentsInChildren<LaserGateObstacle>(true);
                for (int i = 0; i < laserGates.Length; i++)
                {
                    laserGates[i].ResetObstacle();
                }

                var obstacles = preplacedWaveRoot.GetComponentsInChildren<BuildingObstacle>(true);
                for (int i = 0; i < obstacles.Length; i++)
                {
                    obstacles[i].ResetObstacle();
                }
            }
        }

        private void StopAllWaveCoroutines()
        {
            for (int i = 0; i < activeCoroutines.Count; i++)
            {
                if (activeCoroutines[i] != null) StopCoroutine(activeCoroutines[i]);
            }
            activeCoroutines.Clear();
        }

        private void CleanupSpawnedInstances()
        {
            for (int i = 0; i < spawnedInstances.Count; i++)
            {
                if (spawnedInstances[i] != null)
                {
                    Destroy(spawnedInstances[i]);
                }
            }
            spawnedInstances.Clear();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Vector3 center = new Vector3(0f, 0f, triggerZ);
            Gizmos.DrawWireCube(center, new Vector3(30f, 20f, 2f));
        }
    }
}
