using System.Collections.Generic;
using UnityEngine;

namespace JungleQuest
{
    public class DistanceCuller : MonoBehaviour
    {
        public static DistanceCuller Instance { get; private set; }

        [SerializeField] private Transform targetCamera;
        [SerializeField] private float cullDistance = 75f;
        [SerializeField] private float checkInterval = 0.25f;
        [SerializeField] private int batchSize = 64;

        private struct CullItem
        {
            public GameObject target;
            public Vector3 position;
            public float sqrMaxDist;
            public bool isVisible;
        }

        private readonly List<CullItem> _items = new List<CullItem>(256);
        private float _timer;
        private int _cursor;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (targetCamera == null && UnityEngine.Camera.main != null)
            {
                targetCamera = UnityEngine.Camera.main.transform;
            }
        }

        public void Register(GameObject obj, float overrideDistance = -1f)
        {
            if (obj == null) return;
            float d = overrideDistance > 0f ? overrideDistance : cullDistance;
            CullItem item = new CullItem
            {
                target = obj,
                position = obj.transform.position,
                sqrMaxDist = d * d,
                isVisible = obj.activeSelf
            };
            _items.Add(item);
        }

        private void Update()
        {
            if (targetCamera == null)
            {
                if (UnityEngine.Camera.main != null) targetCamera = UnityEngine.Camera.main.transform;
                else return;
            }

            _timer += Time.deltaTime;
            if (_timer < checkInterval || _items.Count == 0) return;
            _timer = 0f;

            Vector3 camPos = targetCamera.position;
            float lodBias = Mathf.Max(0.6f, QualitySettings.lodBias);
            int count = Mathf.Min(batchSize, _items.Count);

            for (int n = 0; n < count; n++)
            {
                if (_cursor >= _items.Count) _cursor = 0;
                CullItem item = _items[_cursor];
                if (item.target != null)
                {
                    float sqrDist = (item.position - camPos).sqrMagnitude;
                    bool shouldShow = sqrDist <= item.sqrMaxDist * lodBias * lodBias;
                    if (shouldShow != item.isVisible)
                    {
                        item.isVisible = shouldShow;
                        item.target.SetActive(shouldShow);
                    }
                    _items[_cursor] = item;
                }
                _cursor++;
            }
        }
    }
}
