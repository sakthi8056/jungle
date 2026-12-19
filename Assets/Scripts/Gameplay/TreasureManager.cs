using UnityEngine;

namespace JungleQuest
{
    public class TreasureManager : MonoBehaviour
    {
        public static TreasureManager Instance { get; private set; }

        private int _zoneCoins;
        private int _zoneTotalCoins;
        private int _zoneRelics;
        private int _zoneTotalRelics;
        private int _chestsOpened;

        public int ZoneCoins { get { return _zoneCoins; } }
        public int ZoneTotalCoins { get { return _zoneTotalCoins; } }
        public int ZoneRelics { get { return _zoneRelics; } }
        public int ZoneTotalRelics { get { return _zoneTotalRelics; } }
        public int ChestsOpened { get { return _chestsOpened; } }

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
            if (LevelManager.Instance != null && !LevelManager.Instance.IsMainMenuScene)
            {
                ZoneDefinition def = LevelManager.Instance.CurrentZone;
                _zoneTotalCoins = def.totalCoins;
                _zoneTotalRelics = def.totalRelics;
            }
            BroadcastTotals();
        }

        public void ConfigureTotals(int coinsTotal, int relicsTotal)
        {
            _zoneTotalCoins = Mathf.Max(0, coinsTotal);
            _zoneTotalRelics = Mathf.Max(0, relicsTotal);
            BroadcastTotals();
        }

        public void AddCoins(int amount, Vector3 worldPos)
        {
            if (amount <= 0) return;
            _zoneCoins += amount;
            if (_zoneCoins > _zoneTotalCoins)
            {
                _zoneTotalCoins = _zoneCoins;
            }
            SaveSystem.Current.totalCoinsBank += amount;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("CoinPickup", 0.72f, 0.08f);
            }
            if (PoolManager.Instance != null)
            {
                PoolManager.Instance.SpawnVfx(GameConstants.PoolCoinSparkle, worldPos, 0.9f);
            }

            GameEvents.RaiseCoinsChanged(_zoneCoins, _zoneTotalCoins, SaveSystem.Current.totalCoinsBank);
        }

        public void AddRelic(string relicName, Vector3 worldPos)
        {
            _zoneRelics++;
            if (_zoneRelics > _zoneTotalRelics)
            {
                _zoneTotalRelics = _zoneRelics;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("RelicPickup", 0.92f, 0.02f);
            }
            if (PoolManager.Instance != null)
            {
                PoolManager.Instance.SpawnVfx(GameConstants.PoolRelicBurst, worldPos, 1.4f);
            }
            if (CameraController.Instance != null)
            {
                CameraController.Instance.AddShake(0.14f, 0.22f);
            }

            string label = string.IsNullOrEmpty(relicName) ? "Ancient Relic Found!" : relicName + " Found!";
            GameEvents.RaiseNotificationToast(label);
            GameEvents.RaiseRelicsChanged(_zoneRelics, _zoneTotalRelics);

            if (MissionManager.Instance != null)
            {
                MissionManager.Instance.NotifyRelicCollected(_zoneRelics, _zoneTotalRelics);
            }
        }

        public void RegisterChestOpened(int bonusCoins, float healAmount, Vector3 worldPos)
        {
            _chestsOpened++;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("ChestOpen", 0.85f, 0.04f);
            }
            if (bonusCoins > 0)
            {
                AddCoins(bonusCoins, worldPos);
            }
            if (healAmount > 0f && HealthManager.Instance != null)
            {
                HealthManager.Instance.Heal(healAmount, worldPos);
            }
            GameEvents.RaiseNotificationToast("Treasure Chest! +" + bonusCoins + " Coins");
        }

        private void BroadcastTotals()
        {
            GameEvents.RaiseCoinsChanged(_zoneCoins, _zoneTotalCoins, SaveSystem.Current.totalCoinsBank);
            GameEvents.RaiseRelicsChanged(_zoneRelics, _zoneTotalRelics);
        }
    }
}
