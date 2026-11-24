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

        private void InitializePools()
        {
            foreach (var item in poolConfigurations)
            {
                if (item.prefab == null) continue;

                poolDictionary[item.poolKey] = new Queue<GameObject>();
                prefabDictionary[item.poolKey] = item.prefab;

                GameObject parentContainer = new GameObject($"Pool_{item.poolKey}");
                parentContainer.transform.SetParent(transform);

                for (int i = 0; i < item.initialSize; i++)
                {
                    GameObject obj = Instantiate(item.prefab, parentContainer.transform);
                    obj.SetActive(false);
                    poolDictionary[item.poolKey].Enqueue(obj);
                }
            }
        }

        /// <summary>
        /// Obté un objecte actiu del pool configurat.
        /// </summary>
        public GameObject Spawn(string poolKey, Vector3 position, Quaternion rotation)
        {
            if (!poolDictionary.ContainsKey(poolKey))
            {
                Debug.LogWarning($"[ObjectPool] La clau de pool '{poolKey}' no existeix.");
                return null;
            }

            GameObject obj;
            if (poolDictionary[poolKey].Count > 0)
            {
                obj = poolDictionary[poolKey].Dequeue();
            }
            else
            {
                // Expansió dinàmica si el pool s'esgota
                obj = Instantiate(prefabDictionary[poolKey], transform);
            }

            obj.transform.position = position;
            obj.transform.rotation = rotation;
            obj.SetActive(true);

            return obj;
        }

        /// <summary>
        /// Retorna un objecte al seu pool corresponent.
        /// </summary>
        public void Despawn(string poolKey, GameObject obj)
        {
            if (obj == null) return;

            obj.SetActive(false);
            if (poolDictionary.ContainsKey(poolKey))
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
