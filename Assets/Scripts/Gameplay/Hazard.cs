using UnityEngine;

namespace JungleQuest
{
    public enum HazardType
    {
        Thorns = 0,
        SpikeTrap = 1,
        SwingingLog = 2,
        DeepWater = 3
    }

    public class Hazard : MonoBehaviour
    {
        [SerializeField] private HazardType hazardType = HazardType.Thorns;
        [SerializeField] private float damage = 18f;
        [SerializeField] private Transform animatedPart;
        [SerializeField] private float cycleSpeed = 2.0f;
        [SerializeField] private float phaseOffset = 0f;
        [SerializeField] private float swingAngle = 42f;
        [SerializeField] private float spikePopHeight = 0.72f;

        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot;
        private bool _spikeActive = true;

        private void Awake()
        {
            if (animatedPart != null)
            {
                _baseLocalPos = animatedPart.localPosition;
                _baseLocalRot = animatedPart.localRotation;
            }
        }

        private void Update()
        {
            if (animatedPart == null) return;

            float t = Time.time * cycleSpeed + phaseOffset;
            if (hazardType == HazardType.SpikeTrap)
            {
                float wave = Mathf.Sin(t);
                bool up = wave > 0.1f;
                _spikeActive = up;
                float targetY = up ? _baseLocalPos.y : _baseLocalPos.y - spikePopHeight;
                Vector3 lp = animatedPart.localPosition;
                lp.y = Mathf.MoveTowards(lp.y, targetY, Time.deltaTime * 4.5f);
                animatedPart.localPosition = lp;
            }
            else if (hazardType == HazardType.SwingingLog)
            {
                float angle = Mathf.Sin(t) * swingAngle;
                animatedPart.localRotation = _baseLocalRot * Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            ApplyHazard(other);
        }

        private void OnTriggerStay(Collider other)
        {
            if (hazardType == HazardType.Thorns || hazardType == HazardType.SpikeTrap)
            {
                ApplyHazard(other);
            }
        }

        private void ApplyHazard(Collider other)
        {
            if (!other.CompareTag(GameConstants.TagPlayer)) return;
            if (hazardType == HazardType.SpikeTrap && !_spikeActive) return;

            if (hazardType == HazardType.DeepWater)
            {
                PlayerController pc = other.GetComponent<PlayerController>();
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx("Splash", 0.8f, 0.05f);
                }
                if (PoolManager.Instance != null)
                {
                    PoolManager.Instance.SpawnVfx(GameConstants.PoolWaterSplash, other.transform.position, 1.0f);
                }
                if (HealthManager.Instance != null)
                {
                    HealthManager.Instance.TakeDamage(damage, other.transform.position, true);
                }
                if (pc != null && (HealthManager.Instance == null || !HealthManager.Instance.IsDead))
                {
                    Vector3 cpPos;
                    string cpId;
                    if (LevelManager.Instance != null && SaveSystem.TryGetCheckpoint(LevelManager.Instance.CurrentZoneIndex, out cpPos, out cpId))
                    {
                        pc.TeleportTo(cpPos);
                    }
                    else
                    {
                        pc.TeleportTo(new Vector3(0f, 1.5f, 0f));
                    }
                    GameEvents.RaiseNotificationToast("Swept away by the current!");
                }
                return;
            }

            if (HealthManager.Instance != null)
            {
                HealthManager.Instance.TakeDamage(damage, other.transform.position + Vector3.up * 0.9f);
            }
        }

        public void Configure(HazardType type, float dmg, Transform animTarget, float speed, float phase)
        {
            hazardType = type;
            damage = dmg;
            animatedPart = animTarget;
            cycleSpeed = speed;
            phaseOffset = phase;
            if (animatedPart != null)
            {
                _baseLocalPos = animatedPart.localPosition;
                _baseLocalRot = animatedPart.localRotation;
            }
        }
    }
}
