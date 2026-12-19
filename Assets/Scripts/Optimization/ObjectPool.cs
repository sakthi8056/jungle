using System.Collections.Generic;
using UnityEngine;

namespace JungleQuest
{
    public class ObjectPool
    {
        private readonly GameObject _prefab;
        private readonly Transform _parent;
        private readonly Queue<GameObject> _inactive = new Queue<GameObject>();
        private readonly int _maxCapacity;

        public ObjectPool(GameObject prefab, Transform parent, int initialCount, int maxCapacity)
        {
            _prefab = prefab;
            _parent = parent;
            _maxCapacity = Mathf.Max(initialCount, maxCapacity);

            if (_prefab != null)
            {
                for (int i = 0; i < initialCount; i++)
                {
                    GameObject obj = CreateInstance();
                    obj.SetActive(false);
                    _inactive.Enqueue(obj);
                }
            }
        }

        private GameObject CreateInstance()
        {
            GameObject obj = Object.Instantiate(_prefab, _parent);
            obj.name = _prefab.name + "_Pooled";
            return obj;
        }

        public GameObject Spawn(Vector3 position, Quaternion rotation)
        {
            if (_prefab == null) return null;

            GameObject obj = null;
            while (_inactive.Count > 0 && obj == null)
            {
                obj = _inactive.Dequeue();
            }

            if (obj == null)
            {
                obj = CreateInstance();
            }

            Transform t = obj.transform;
            t.position = position;
            t.rotation = rotation;
            obj.SetActive(true);
            return obj;
        }

        public void Despawn(GameObject obj)
        {
            if (obj == null) return;
            obj.SetActive(false);
            obj.transform.SetParent(_parent, false);
            if (_inactive.Count < _maxCapacity)
            {
                _inactive.Enqueue(obj);
            }
            else
            {
                Object.Destroy(obj);
            }
        }
    }
}
