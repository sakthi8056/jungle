using UnityEngine;

namespace JungleQuest
{
    public class Collectible : MonoBehaviour
    {
        [Header("Collectible Settings")]
        [SerializeField] private CollectibleType type = CollectibleType.Coin;
        [SerializeField] private int coinValue = 1;
        [SerializeField] private float healValue = 30f;
        [SerializeField] private string displayName = "Ancient Relic";
        [SerializeField] private bool triggersZoneVictory = false;
        [SerializeField] private float spinSpeed = 95f;
        [SerializeField] private float bobAmplitude = 0.14f;
        [SerializeField] private float bobSpeed = 2.4f;

        private Vector3 _basePos;
        private float _phase;
        private bool _collected;

        private void Awake()
        {
            _basePos = transform.position;
            _phase = (transform.position.x + transform.position.z) * 0.35f;
        }

        private void Update()
        {
            if (_collected) return;
            if (type == CollectibleType.Chest) return;

            float dt = Time.deltaTime;
            transform.Rotate(0f, spinSpeed * dt, 0f, Space.World);
            float y = _basePos.y + Mathf.Sin(Time.time * bobSpeed + _phase) * bobAmplitude;
            transform.position = new Vector3(_basePos.x, y, _basePos.z);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (!other.CompareTag(GameConstants.TagPlayer)) return;

            PlayerController player = other.GetComponent<PlayerController>();
            Collect(player);
        }

        public void Collect(PlayerController player)
        {
            if (_collected) return;
            _collected = true;

            Vector3 pos = transform.position;

            switch (type)
            {
                case CollectibleType.Coin:
                    if (TreasureManager.Instance != null)
                    {
                        TreasureManager.Instance.AddCoins(coinValue, pos);
                    }
                    break;

                case CollectibleType.Relic:
                    if (player != null) player.PlayCollectFeedback();
                    if (TreasureManager.Instance != null)
                    {
                        TreasureManager.Instance.AddRelic(displayName, pos);
                    }
                    if (triggersZoneVictory && LevelManager.Instance != null)
                    {
                        LevelManager.Instance.TriggerZoneComplete();
                    }
                    break;

                case CollectibleType.Chest:
                    if (player != null) player.PlayCollectFeedback();
                    if (TreasureManager.Instance != null)
                    {
                        TreasureManager.Instance.RegisterChestOpened(coinValue > 1 ? coinValue : 5, healValue, pos);
                    }
                    break;

                case CollectibleType.HealingHerb:
                    if (player != null) player.PlayCollectFeedback();
                    if (HealthManager.Instance != null)
                    {
                        HealthManager.Instance.Heal(healValue, pos);
                    }
                    break;
            }

            gameObject.SetActive(false);
        }

        public void Configure(CollectibleType t, int coins, float heal, string label, bool winsZone)
        {
            type = t;
            coinValue = coins;
            healValue = heal;
            displayName = label;
            triggersZoneVictory = winsZone;
        }
    }
}
