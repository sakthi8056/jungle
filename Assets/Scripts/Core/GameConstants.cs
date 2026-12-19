using UnityEngine;

namespace JungleQuest
{
    public static class GameConstants
    {
        public const string GameTitle = "JUNGLE QUEST";
        public const int SaveVersion = 1;
        public const string SaveFileName = "jungle_quest_save.json";
        public const string SaveBackupFileName = "jungle_quest_save.bak";
        public const string SaveTempFileName = "jungle_quest_save.tmp";

        // Scene names
        public const string SceneMainMenu = "MainMenu";
        public const string SceneZone1 = "Zone1_JungleEntrance";
        public const string SceneZone2 = "Zone2_DeepForest";
        public const string SceneZone3 = "Zone3_RiverCrossing";
        public const string SceneZone4 = "Zone4_AncientTemple";

        // Tags (must match ProjectSettings/TagManager.asset)
        public const string TagPlayer = "Player";
        public const string TagCollectible = "Collectible";
        public const string TagCheckpoint = "Checkpoint";
        public const string TagClimbable = "Climbable";
        public const string TagHazard = "Hazard";
        public const string TagGround = "Ground";
        public const string TagWater = "Water";
        public const string TagMovingPlatform = "MovingPlatform";
        public const string TagInteractable = "Interactable";

        // Layer indices (must match ProjectSettings/TagManager.asset)
        public const int LayerDefault = 0;
        public const int LayerIgnoreRaycast = 2;
        public const int LayerWater = 4;
        public const int LayerUI = 5;
        public const int LayerGround = 6;
        public const int LayerPlayer = 7;
        public const int LayerEnvironment = 8;
        public const int LayerInteractive = 9;
        public const int LayerHazard = 10;

        // Player tuning defaults
        public const float DefaultMaxHealth = 100f;
        public const float FallDamageThreshold = 9.5f;
        public const float FallDeathY = -8.0f;

        // Animator parameter names
        public const string AnimSpeed = "Speed";
        public const string AnimIsGrounded = "IsGrounded";
        public const string AnimIsRunning = "IsRunning";
        public const string AnimIsCrouching = "IsCrouching";
        public const string AnimIsClimbing = "IsClimbing";
        public const string AnimIsFalling = "IsFalling";
        public const string AnimJump = "Jump";
        public const string AnimCollect = "Collect";

        // Pool keys
        public const string PoolCoinSparkle = "CoinSparkle";
        public const string PoolRelicBurst = "RelicBurst";
        public const string PoolDustPuff = "DustPuff";
        public const string PoolHitSparks = "HitSparks";
        public const string PoolHealGlow = "HealGlow";
        public const string PoolWaterSplash = "WaterSplash";

        public static string GetZoneSceneName(int zoneIndex)
        {
            switch (zoneIndex)
            {
                case 0: return SceneZone1;
                case 1: return SceneZone2;
                case 2: return SceneZone3;
                case 3: return SceneZone4;
                default: return SceneZone1;
            }
        }
    }

    public enum GameState
    {
        MainMenu = 0,
        Loading = 1,
        Playing = 2,
        Paused = 3,
        ZoneComplete = 4,
        GameOver = 5,
        Victory = 6
    }

    public enum CollectibleType
    {
        Coin = 0,
        Relic = 1,
        Chest = 2,
        HealingHerb = 3
    }

    public enum QualityTier
    {
        Low = 0,
        Balanced = 1,
        High = 2
    }

    public enum PlayerAnimState
    {
        Idle = 0,
        Walking = 1,
        Running = 2,
        Jumping = 3,
        Crouching = 4,
        Collecting = 5,
        Climbing = 6,
        Falling = 7
    }
}
