using System.Collections.Generic;
using UnityEngine;

namespace Starfox.Core
{
    /// <summary>
    /// Pool d'objectes genèric i reutilitzable per evitar instanciacions i destruccions
    /// freqüents (garantint 60fps estables durant onades denses de làsers i explosions).
    /// </summary>
    public class ObjectPool : MonoBehaviour
    {
        public static ObjectPool Instance { get; private set; }

        [System.Serializable]
        public class PoolItem
        {
            public string poolKey;
            public GameObject prefab;
            public int initialSize = 20;
            [Tooltip("Límit màxim d'instàncies retingudes al pool (0 = automàtic 4x initialSize).")]
            public int maxSize = 0;
        }

        [SerializeField] private List<PoolItem> poolConfigurations = new List<PoolItem>();

        private readonly Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, GameObject> prefabDictionary = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Transform> containerDictionary = new Dictionary<string, Transform>();
        private readonly Dictionary<string, int> maxSizeDictionary = new Dictionary<string, int>();
        private readonly Dictionary<GameObject, string> instanceOwnerKey = new Dictionary<GameObject, string>();
        private readonly HashSet<GameObject> pooledInstances = new HashSet<GameObject>();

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

            InitializePools();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitializePools()
        {
            foreach (var item in poolConfigurations)
            {
                if (item.prefab == null || string.IsNullOrEmpty(item.poolKey)) continue;

                if (poolDictionary.ContainsKey(item.poolKey))
                {
                    Debug.LogWarning($"[ObjectPool] Clau de pool duplicada ignorada: '{item.poolKey}'.");
                    continue;
                }

                poolDictionary[item.poolKey] = new Queue<GameObject>();
                prefabDictionary[item.poolKey] = item.prefab;
                int count = Mathf.Max(0, item.initialSize);
                maxSizeDictionary[item.poolKey] = item.maxSize > 0 ? item.maxSize : Mathf.Max(count * 4, 64);

                GameObject parentContainer = new GameObject($"Pool_{item.poolKey}");
                parentContainer.transform.SetParent(transform);
                // Desactivar el contenidor durant el prewarm evita disparar Awake/OnEnable/partícules en carregar l'escena
                parentContainer.SetActive(false);
                containerDictionary[item.poolKey] = parentContainer.transform;

                for (int i = 0; i < count; i++)
                {
                    GameObject obj = Instantiate(item.prefab, parentContainer.transform);
                    obj.SetActive(false);
                    instanceOwnerKey[obj] = item.poolKey;
                    pooledInstances.Add(obj);
                    poolDictionary[item.poolKey].Enqueue(obj);
                }

                parentContainer.SetActive(true);
            }
        }

        public bool HasPool(string poolKey)
        {
            return !string.IsNullOrEmpty(poolKey) && poolDictionary.ContainsKey(poolKey);
        }

        /// <summary>
        /// Obté un objecte actiu del pool configurat.
        /// </summary>
        public GameObject Spawn(string poolKey, Vector3 position, Quaternion rotation)
        {
            if (string.IsNullOrEmpty(poolKey) || !poolDictionary.ContainsKey(poolKey))
            {
                Debug.LogWarning($"[ObjectPool] La clau de pool '{poolKey}' no existeix.");
                return null;
            }

            Queue<GameObject> queue = poolDictionary[poolKey];
            GameObject obj = null;

            while (queue.Count > 0 && obj == null)
            {
                GameObject candidate = queue.Dequeue();
                pooledInstances.Remove(candidate);
                if (candidate != null)
                {
                    obj = candidate;
                }
            }

            if (obj == null)
            {
                // Expansió dinàmica posicionada directament a (position, rotation) per evitar emetre partícules a (0,0,0)
                Transform parent = containerDictionary.TryGetValue(poolKey, out var container) ? container : transform;
                obj = Instantiate(prefabDictionary[poolKey], position, rotation, parent);
                instanceOwnerKey[obj] = poolKey;
                if (!obj.activeSelf) obj.SetActive(true);
                return obj;
            }

            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);

            return obj;
        }

        /// <summary>
        /// Retorna un objecte al seu pool corresponent validant propietat i capacitat màxima.
        /// </summary>
        public void Despawn(string poolKey, GameObject obj)
        {
            if (obj == null) return;
            if (pooledInstances.Contains(obj)) return;

            string targetKey = poolKey;
            if (instanceOwnerKey.TryGetValue(obj, out string ownerKey))
            {
                if (!string.IsNullOrEmpty(poolKey) && ownerKey != poolKey)
                {
                    Debug.LogWarning($"[ObjectPool] Clau incorrecta '{poolKey}' per objecte del pool '{ownerKey}'. S'utilitza '{ownerKey}'.");
                }
                targetKey = ownerKey;
            }

            obj.SetActive(false);

            if (!string.IsNullOrEmpty(targetKey) && poolDictionary.TryGetValue(targetKey, out Queue<GameObject> queue))
            {
                int maxCap = maxSizeDictionary.TryGetValue(targetKey, out int cap) ? cap : 64;
                if (queue.Count >= maxCap)
                {
                    instanceOwnerKey.Remove(obj);
                    Destroy(obj);
                    return;
                }

                if (containerDictionary.TryGetValue(targetKey, out Transform container) && container != null)
                {
                    obj.transform.SetParent(container);
                }
                pooledInstances.Add(obj);
                queue.Enqueue(obj);
            }
            else
            {
                instanceOwnerKey.Remove(obj);
                Destroy(obj);
            }
        }

        /// <summary>
        /// Retorna al pool tots els objectes actius actualment gestionats (útil en respawns o salts 0-3).
        /// </summary>
        public void DespawnAllActive()
        {
            var activeList = new List<GameObject>();
            foreach (var kvp in instanceOwnerKey)
            {
                if (kvp.Key != null && kvp.Key.activeSelf && !pooledInstances.Contains(kvp.Key))
                {
                    activeList.Add(kvp.Key);
                }
            }

            for (int i = 0; i < activeList.Count; i++)
            {
                GameObject obj = activeList[i];
                if (obj != null && instanceOwnerKey.TryGetValue(obj, out string key))
                {
                    Despawn(key, obj);
                }
            }
        }
    }
}
