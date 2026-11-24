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
        }

        [SerializeField] private List<PoolItem> poolConfigurations = new List<PoolItem>();

        private readonly Dictionary<string, Queue<GameObject>> poolDictionary = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, GameObject> prefabDictionary = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Transform> containerDictionary = new Dictionary<string, Transform>();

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

                GameObject parentContainer = new GameObject($"Pool_{item.poolKey}");
                parentContainer.transform.SetParent(transform);
                containerDictionary[item.poolKey] = parentContainer.transform;

                int count = Mathf.Max(0, item.initialSize);
                for (int i = 0; i < count; i++)
                {
                    GameObject obj = Instantiate(item.prefab, parentContainer.transform);
                    obj.SetActive(false);
                    poolDictionary[item.poolKey].Enqueue(obj);
                }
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
                obj = queue.Dequeue();
            }

            if (obj == null)
            {
                // Expansió dinàmica si el pool s'esgota o contenia referències destruïdes
                Transform parent = containerDictionary.TryGetValue(poolKey, out var container) ? container : transform;
                obj = Instantiate(prefabDictionary[poolKey], parent);
            }

            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);

            return obj;
        }

        /// <summary>
        /// Retorna un objecte al seu pool corresponent.
        /// </summary>
        public void Despawn(string poolKey, GameObject obj)
        {
            if (obj == null) return;

            // Evita encuar dues vegades el mateix objecte si ja estava desactivat
            if (!obj.activeSelf) return;

            obj.SetActive(false);
            if (!string.IsNullOrEmpty(poolKey) && poolDictionary.ContainsKey(poolKey))
            {
                poolDictionary[poolKey].Enqueue(obj);
            }
            else
            {
                Destroy(obj);
            }
        }
    }
}
