using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JungleQuest
{
    public class PoolManager : MonoBehaviour
    {
        public static PoolManager Instance { get; private set; }

        [Serializable]
        public class PoolEntry
        {
            public string key;
            public GameObject prefab;
            public int prewarmCount = 8;
            public int maxCapacity = 24;
        }

        [SerializeField] private PoolEntry[] entries;

        private readonly Dictionary<string, ObjectPool> _pools = new Dictionary<string, ObjectPool>(StringComparer.Ordinal);
        private Transform _container;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _container = new GameObject("PooledObjects").transform;
            _container.SetParent(transform, false);
            InitializePools();
        }

        private void InitializePools()
        {
            _pools.Clear();
            if (entries == null) return;

            for (int i = 0; i < entries.Length; i++)
            {
                PoolEntry e = entries[i];
                if (e == null || string.IsNullOrEmpty(e.key) || e.prefab == null) continue;
                Transform group = new GameObject("Pool_" + e.key).transform;
                group.SetParent(_container, false);
                _pools[e.key] = new ObjectPool(e.prefab, group, Mathf.Max(0, e.prewarmCount), Mathf.Max(4, e.maxCapacity));
            }
        }

        public GameObject SpawnVfx(string key, Vector3 position, float autoDespawnSeconds = 1.2f)
        {
            ObjectPool pool;
            if (!_pools.TryGetValue(key, out pool)) return null;

            GameObject obj = pool.Spawn(position, Quaternion.identity);
            if (obj == null) return null;

            ParticleSystem ps = obj.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Clear(true);
                ps.Play(true);
            }

            if (autoDespawnSeconds > 0f)
            {
                StartCoroutine(DespawnLater(pool, obj, autoDespawnSeconds));
            }
            return obj;
        }

        private IEnumerator DespawnLater(ObjectPool pool, GameObject obj, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (pool != null && obj != null)
            {
                pool.Despawn(obj);
            }
        }

        public void SetEntries(PoolEntry[] poolEntries)
        {
            entries = poolEntries;
            if (_container != null)
            {
                InitializePools();
            }
        }
    }
}
