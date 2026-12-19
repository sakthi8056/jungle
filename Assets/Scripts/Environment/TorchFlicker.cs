using UnityEngine;

namespace JungleQuest
{
    public class TorchFlicker : MonoBehaviour
    {
        [SerializeField] private Light targetLight;
        [SerializeField] private float baseIntensity = 2.6f;
        [SerializeField] private float flickerAmount = 0.55f;
        [SerializeField] private float flickerSpeed = 8.5f;

        private float _seed;

        private void Awake()
        {
            if (targetLight == null) targetLight = GetComponent<Light>();
            _seed = transform.position.x * 1.37f + transform.position.z * 2.13f;
        }

        private void Update()
        {
            if (targetLight == null || !targetLight.enabled) return;
            float n = Mathf.PerlinNoise(_seed, Time.time * flickerSpeed);
            targetLight.intensity = baseIntensity + (n - 0.5f) * 2f * flickerAmount;
        }
    }
}
