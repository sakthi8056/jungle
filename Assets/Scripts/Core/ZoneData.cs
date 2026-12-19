using System;
using UnityEngine;

namespace JungleQuest
{
    [Serializable]
    public class ZoneDefinition
    {
        public int zoneIndex;
        public string sceneName;
        public string displayName;
        public string subtitle;
        public string description;
        public int totalCoins;
        public int totalRelics;
        public int requiredRelicsToExit;
        public string ambientTrack;
        public Color fogColor;
        public float fogDensity;
        public Color sunColor;
        public float sunIntensity;
        public Vector3 sunEuler;
        public string skyTextureName;
        public bool isFinalZone;
    }

    public static class ZoneCatalog
    {
        public const int ZoneCount = 4;

        private static ZoneDefinition[] _zones;

        public static ZoneDefinition[] GetAll()
        {
            if (_zones == null)
            {
                _zones = new ZoneDefinition[]
                {
                    new ZoneDefinition
                    {
                        zoneIndex = 0,
                        sceneName = GameConstants.SceneZone1,
                        displayName = "Jungle Entrance",
                        subtitle = "LEVEL 1",
                        description = "Learn movement, crouch beneath fallen logs, climb vines, and recover the first temple relics.",
                        totalCoins = 25,
                        totalRelics = 2,
                        requiredRelicsToExit = 2,
                        ambientTrack = "JungleAmbience",
                        fogColor = new Color(0.56f, 0.72f, 0.56f, 1f),
                        fogDensity = 0.0085f,
                        sunColor = new Color(1.0f, 0.94f, 0.78f, 1f),
                        sunIntensity = 1.45f,
                        sunEuler = new Vector3(42f, -35f, 0f),
                        skyTextureName = "Sky_Zone1_Morning",
                        isFinalZone = false
                    },
                    new ZoneDefinition
                    {
                        zoneIndex = 1,
                        sceneName = GameConstants.SceneZone2,
                        displayName = "Deep Forest",
                        subtitle = "LEVEL 2",
                        description = "Navigate dense canopy trails, dodge thorns and fallen hazards, and uncover hidden forest relics.",
                        totalCoins = 35,
                        totalRelics = 3,
                        requiredRelicsToExit = 3,
                        ambientTrack = "JungleAmbience",
                        fogColor = new Color(0.28f, 0.44f, 0.30f, 1f),
                        fogDensity = 0.0135f,
                        sunColor = new Color(0.84f, 0.98f, 0.78f, 1f),
                        sunIntensity = 1.15f,
                        sunEuler = new Vector3(54f, 22f, 0f),
                        skyTextureName = "Sky_Zone2_DeepForest",
                        isFinalZone = false
                    },
                    new ZoneDefinition
                    {
                        zoneIndex = 2,
                        sceneName = GameConstants.SceneZone3,
                        displayName = "River Crossing",
                        subtitle = "LEVEL 3",
                        description = "Cross rushing rapids using rope bridges, stepping stones, and drifting rafts to reach the temple canyon.",
                        totalCoins = 40,
                        totalRelics = 3,
                        requiredRelicsToExit = 3,
                        ambientTrack = "RiverAmbience",
                        fogColor = new Color(0.62f, 0.76f, 0.78f, 1f),
                        fogDensity = 0.0095f,
                        sunColor = new Color(1.0f, 0.97f, 0.88f, 1f),
                        sunIntensity = 1.40f,
                        sunEuler = new Vector3(38f, 128f, 0f),
                        skyTextureName = "Sky_Zone3_RiverMist",
                        isFinalZone = false
                    },
                    new ZoneDefinition
                    {
                        zoneIndex = 3,
                        sceneName = GameConstants.SceneZone4,
                        displayName = "Ancient Temple",
                        subtitle = "LEVEL 4",
                        description = "Activate the twin ancient altars, survive the spike corridor, and claim the Sun Idol atop the pyramid.",
                        totalCoins = 50,
                        totalRelics = 3,
                        requiredRelicsToExit = 2,
                        ambientTrack = "TempleAmbience",
                        fogColor = new Color(0.58f, 0.44f, 0.30f, 1f),
                        fogDensity = 0.0105f,
                        sunColor = new Color(1.0f, 0.72f, 0.42f, 1f),
                        sunIntensity = 1.35f,
                        sunEuler = new Vector3(24f, -162f, 0f),
                        skyTextureName = "Sky_Zone4_SunsetTemple",
                        isFinalZone = true
                    }
                };
            }
            return _zones;
        }

        public static ZoneDefinition GetByIndex(int index)
        {
            ZoneDefinition[] all = GetAll();
            if (index < 0) index = 0;
            if (index >= all.Length) index = all.Length - 1;
            return all[index];
        }

        public static ZoneDefinition GetBySceneName(string sceneName)
        {
            ZoneDefinition[] all = GetAll();
            for (int i = 0; i < all.Length; i++)
            {
                if (string.Equals(all[i].sceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return all[i];
                }
            }
            return all[0];
        }
    }
}
