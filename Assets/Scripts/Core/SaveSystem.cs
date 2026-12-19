using System;
using System.IO;
using UnityEngine;

namespace JungleQuest
{
    [Serializable]
    public class GameSettingsData
    {
        public float masterVolume = 0.85f;
        public float musicVolume = 0.65f;
        public float sfxVolume = 0.90f;
        public bool isMuted = false;
        public float lookSensitivity = 1.0f;
        public bool invertLookY = false;
        public bool runToggleMode = false;
        public int qualityTier = (int)QualityTier.Balanced;
        public int targetFps = 60;
        public bool showFpsCounter = false;
    }

    [Serializable]
    public class ZoneRecordData
    {
        public int zoneIndex;
        public bool completed;
        public int bestCoins;
        public int bestRelics;
        public float bestTimeSeconds;
        public int starsEarned;
    }

    [Serializable]
    public class SaveData
    {
        public int version = GameConstants.SaveVersion;
        public int unlockedZoneIndex = 0;
        public int lastPlayedZoneIndex = 0;
        public int totalCoinsBank = 0;
        public int totalRelicsBest = 0;
        public bool hasActiveCheckpoint = false;
        public int checkpointZoneIndex = 0;
        public string checkpointId = "";
        public float checkpointX = 0f;
        public float checkpointY = 0f;
        public float checkpointZ = 0f;
        public float savedHealth = GameConstants.DefaultMaxHealth;
        public ZoneRecordData[] zoneRecords;
        public GameSettingsData settings;

        public SaveData()
        {
            settings = new GameSettingsData();
            EnsureZoneRecords();
        }

        public void EnsureZoneRecords()
        {
            if (zoneRecords == null || zoneRecords.Length != ZoneCatalog.ZoneCount)
            {
                ZoneRecordData[] fresh = new ZoneRecordData[ZoneCatalog.ZoneCount];
                for (int i = 0; i < fresh.Length; i++)
                {
                    if (zoneRecords != null && i < zoneRecords.Length && zoneRecords[i] != null)
                    {
                        fresh[i] = zoneRecords[i];
                    }
                    else
                    {
                        fresh[i] = new ZoneRecordData
                        {
                            zoneIndex = i,
                            completed = false,
                            bestCoins = 0,
                            bestRelics = 0,
                            bestTimeSeconds = 0f,
                            starsEarned = 0
                        };
                    }
                }
                zoneRecords = fresh;
            }
            if (settings == null)
            {
                settings = new GameSettingsData();
            }
        }
    }

    public static class SaveSystem
    {
        private static SaveData _current;
        private static bool _loaded;

        private static string SavePath
        {
            get { return Path.Combine(Application.persistentDataPath, GameConstants.SaveFileName); }
        }

        private static string BackupPath
        {
            get { return Path.Combine(Application.persistentDataPath, GameConstants.SaveBackupFileName); }
        }

        private static string TempPath
        {
            get { return Path.Combine(Application.persistentDataPath, GameConstants.SaveTempFileName); }
        }

        public static SaveData Current
        {
            get
            {
                if (!_loaded || _current == null)
                {
                    Load();
                }
                return _current;
            }
        }

        public static SaveData Load()
        {
            _loaded = true;
            _current = TryReadFile(SavePath);
            if (_current == null)
            {
                _current = TryReadFile(BackupPath);
                if (_current != null)
                {
                    Debug.LogWarning("[SaveSystem] Primary save corrupted or missing; restored from backup.");
                    Save();
                }
            }
            if (_current == null)
            {
                _current = new SaveData();
            }
            _current.EnsureZoneRecords();
            Sanitize(_current);
            return _current;
        }

        public static bool Save()
        {
            if (_current == null)
            {
                _current = new SaveData();
            }
            _current.version = GameConstants.SaveVersion;
            _current.EnsureZoneRecords();
            Sanitize(_current);

            try
            {
                string dir = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(_current, true);
                File.WriteAllText(TempPath, json);

                if (File.Exists(SavePath))
                {
                    File.Copy(SavePath, BackupPath, true);
                    File.Delete(SavePath);
                }
                File.Move(TempPath, SavePath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("[SaveSystem] Failed to save progress: " + ex.Message);
                return false;
            }
        }

        public static void ResetProgress(bool keepSettings)
        {
            GameSettingsData keptSettings = keepSettings ? Current.settings : new GameSettingsData();
            _current = new SaveData();
            _current.settings = keptSettings != null ? keptSettings : new GameSettingsData();
            _current.EnsureZoneRecords();
            Save();
        }

        public static void SaveCheckpoint(int zoneIndex, string checkpointId, Vector3 position, float currentHealth)
        {
            SaveData d = Current;
            d.hasActiveCheckpoint = true;
            d.checkpointZoneIndex = zoneIndex;
            d.checkpointId = checkpointId != null ? checkpointId : "";
            d.checkpointX = position.x;
            d.checkpointY = position.y;
            d.checkpointZ = position.z;
            d.savedHealth = Mathf.Clamp(currentHealth, 1f, GameConstants.DefaultMaxHealth);
            d.lastPlayedZoneIndex = zoneIndex;
            Save();
        }

        public static bool TryGetCheckpoint(int zoneIndex, out Vector3 position, out string checkpointId)
        {
            SaveData d = Current;
            if (d.hasActiveCheckpoint && d.checkpointZoneIndex == zoneIndex)
            {
                position = new Vector3(d.checkpointX, d.checkpointY, d.checkpointZ);
                checkpointId = d.checkpointId;
                return true;
            }
            position = Vector3.zero;
            checkpointId = "";
            return false;
        }

        public static void ClearCheckpoint()
        {
            SaveData d = Current;
            d.hasActiveCheckpoint = false;
            d.checkpointId = "";
            Save();
        }

        public static void RecordZoneCompletion(int zoneIndex, int coins, int relics, float elapsedSeconds, int stars)
        {
            SaveData d = Current;
            d.EnsureZoneRecords();
            if (zoneIndex < 0 || zoneIndex >= d.zoneRecords.Length) return;

            ZoneRecordData rec = d.zoneRecords[zoneIndex];
            rec.completed = true;
            if (coins > rec.bestCoins) rec.bestCoins = coins;
            if (relics > rec.bestRelics) rec.bestRelics = relics;
            if (stars > rec.starsEarned) rec.starsEarned = stars;
            if (rec.bestTimeSeconds <= 0.01f || elapsedSeconds < rec.bestTimeSeconds)
            {
                rec.bestTimeSeconds = elapsedSeconds;
            }

            if (zoneIndex + 1 < ZoneCatalog.ZoneCount && d.unlockedZoneIndex < zoneIndex + 1)
            {
                d.unlockedZoneIndex = zoneIndex + 1;
            }

            int sumRelics = 0;
            for (int i = 0; i < d.zoneRecords.Length; i++)
            {
                sumRelics += d.zoneRecords[i].bestRelics;
            }
            d.totalRelicsBest = sumRelics;
            d.hasActiveCheckpoint = false;
            d.lastPlayedZoneIndex = Mathf.Min(zoneIndex + 1, ZoneCatalog.ZoneCount - 1);
            Save();
        }

        public static int GetTotalBestCoins()
        {
            SaveData d = Current;
            d.EnsureZoneRecords();
            int total = 0;
            for (int i = 0; i < d.zoneRecords.Length; i++)
            {
                total += d.zoneRecords[i].bestCoins;
            }
            return total;
        }

        public static float GetTotalBestTime()
        {
            SaveData d = Current;
            d.EnsureZoneRecords();
            float total = 0f;
            for (int i = 0; i < d.zoneRecords.Length; i++)
            {
                total += d.zoneRecords[i].bestTimeSeconds;
            }
            return total;
        }

        public static bool HasSavedGame()
        {
            SaveData d = Current;
            return d.hasActiveCheckpoint || d.unlockedZoneIndex > 0 || d.totalCoinsBank > 0;
        }

        private static SaveData TryReadFile(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrEmpty(json)) return null;
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SaveSystem] Failed reading " + path + ": " + ex.Message);
                return null;
            }
        }

        private static void Sanitize(SaveData d)
        {
            d.unlockedZoneIndex = Mathf.Clamp(d.unlockedZoneIndex, 0, ZoneCatalog.ZoneCount - 1);
            d.lastPlayedZoneIndex = Mathf.Clamp(d.lastPlayedZoneIndex, 0, ZoneCatalog.ZoneCount - 1);
            if (d.totalCoinsBank < 0) d.totalCoinsBank = 0;
            d.settings.masterVolume = Mathf.Clamp01(d.settings.masterVolume);
            d.settings.musicVolume = Mathf.Clamp01(d.settings.musicVolume);
            d.settings.sfxVolume = Mathf.Clamp01(d.settings.sfxVolume);
            d.settings.lookSensitivity = Mathf.Clamp(d.settings.lookSensitivity, 0.25f, 3.0f);
            d.settings.qualityTier = Mathf.Clamp(d.settings.qualityTier, 0, 2);
            if (d.settings.targetFps != 30 && d.settings.targetFps != 60)
            {
                d.settings.targetFps = 60;
            }
        }
    }
}
