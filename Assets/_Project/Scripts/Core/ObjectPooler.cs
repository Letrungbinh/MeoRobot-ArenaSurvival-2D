using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Optional lifecycle interface for pooled objects to reset state cleanly on spawn/return.
    /// </summary>
    public interface IPoolable
    {
        void OnSpawnFromPool();
        void OnReturnToPool();
    }

    /// <summary>
    /// Centralized object pooler backed by Dictionary&lt;string, Queue&lt;GameObject&gt;&gt;
    /// to avoid runtime Instantiate/Destroy GC spikes on WebGL.
    /// </summary>
    public class ObjectPooler : MonoBehaviour
    {
        [Serializable]
        public class PoolConfig
        {
            [Tooltip("Unique key used to spawn and return this prefab (e.g., Bullet, Enemy, ExpGem).")]
            public string tag;

            [Tooltip("Prefab to pre-instantiate for this pool.")]
            public GameObject prefab;

            [Tooltip("Number of instances pre-warmed during Awake.")]
            [Min(0)]
            public int initialSize = 20;

            [Tooltip("Allow the pool to instantiate extra objects if all pooled instances are active.")]
            public bool expandable = true;

            [Tooltip("Maximum instances allowed when expandable is enabled (0 = unlimited).")]
            [Min(0)]
            public int maxSize = 0;
        }

        public static ObjectPooler Instance { get; private set; }

        [Header("Pool Definitions")]
        [SerializeField] private List<PoolConfig> pools = new();

        private readonly Dictionary<string, Queue<GameObject>> _poolDictionary = new();
        private readonly Dictionary<string, PoolConfig> _poolConfigs = new();
        private readonly Dictionary<string, Transform> _poolContainers = new();
        private readonly Dictionary<string, int> _poolTotalCounts = new();
        private readonly HashSet<GameObject> _inPoolObjects = new();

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
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializePools()
        {
            _poolDictionary.Clear();
            _poolConfigs.Clear();
            _poolContainers.Clear();
            _poolTotalCounts.Clear();
            _inPoolObjects.Clear();

            for (int i = 0; i < pools.Count; i++)
            {
                PoolConfig config = pools[i];
                if (config == null || string.IsNullOrWhiteSpace(config.tag) || config.prefab == null)
                {
                    continue;
                }

                if (_poolDictionary.ContainsKey(config.tag))
                {
                    Debug.LogWarning($"[ObjectPooler] Duplicate pool tag '{config.tag}' ignored.", this);
                    continue;
                }

                Transform container = new GameObject($"Pool_{config.tag}").transform;
                container.SetParent(transform, false);

                var objectQueue = new Queue<GameObject>(config.initialSize);
                _poolDictionary.Add(config.tag, objectQueue);
                _poolConfigs.Add(config.tag, config);
                _poolContainers.Add(config.tag, container);
                _poolTotalCounts.Add(config.tag, 0);

                for (int j = 0; j < config.initialSize; j++)
                {
                    GameObject instance = CreateNewInstance(config.tag);
                    if (instance != null)
                    {
                        _inPoolObjects.Add(instance);
                        objectQueue.Enqueue(instance);
                    }
                }
            }
        }

        private GameObject CreateNewInstance(string poolTag)
        {
            PoolConfig config = _poolConfigs[poolTag];
            Transform container = _poolContainers[poolTag];

            GameObject instance = Instantiate(config.prefab, container);
            instance.SetActive(false);
            _poolTotalCounts[poolTag]++;
            return instance;
        }

        /// <summary>
        /// Checks whether a pool with the specified tag is registered.
        /// </summary>
        public bool HasPool(string poolTag)
        {
            return !string.IsNullOrEmpty(poolTag) && _poolDictionary.ContainsKey(poolTag);
        }

        /// <summary>
        /// Borrows an object from the pool, positions it, activates it, and triggers IPoolable.OnSpawnFromPool.
        /// </summary>
        public GameObject SpawnFromPool(string poolTag, Vector3 position, Quaternion rotation)
        {
            if (string.IsNullOrEmpty(poolTag) || !_poolDictionary.TryGetValue(poolTag, out Queue<GameObject> queue))
            {
                Debug.LogWarning($"[ObjectPooler] Pool with tag '{poolTag}' does not exist.", this);
                return null;
            }

            GameObject obj = null;

            while (queue.Count > 0 && obj == null)
            {
                obj = queue.Dequeue();
                if (obj != null)
                {
                    _inPoolObjects.Remove(obj);
                }
            }

            if (obj == null)
            {
                PoolConfig config = _poolConfigs[poolTag];
                bool withinCap = config.maxSize == 0 || _poolTotalCounts[poolTag] < config.maxSize;

                if (!config.expandable || !withinCap)
                {
                    return null;
                }

                obj = CreateNewInstance(poolTag);
            }

            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);

            if (obj.TryGetComponent(out IPoolable poolable))
            {
                poolable.OnSpawnFromPool();
            }

            return obj;
        }

        /// <summary>
        /// Safely returns an active object back to its pool, preventing duplicate enqueues.
        /// </summary>
        public void ReturnToPool(string poolTag, GameObject obj)
        {
            if (obj == null)
            {
                return;
            }

            if (_inPoolObjects.Contains(obj))
            {
                return;
            }

            if (string.IsNullOrEmpty(poolTag) || !_poolDictionary.TryGetValue(poolTag, out Queue<GameObject> queue))
            {
                Debug.LogWarning($"[ObjectPooler] Pool with tag '{poolTag}' does not exist. Deactivating '{obj.name}'.", this);
                obj.SetActive(false);
                return;
            }

            if (obj.TryGetComponent(out IPoolable poolable))
            {
                poolable.OnReturnToPool();
            }

            obj.SetActive(false);

            Transform container = _poolContainers[poolTag];
            if (obj.transform.parent != container)
            {
                obj.transform.SetParent(container, false);
            }

            _inPoolObjects.Add(obj);
            queue.Enqueue(obj);
        }
    }
}
