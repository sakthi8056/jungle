using System;
using UnityEngine;

namespace JungleQuest
{
    public static class GameEvents
    {
        public static event Action<int, int, int> OnCoinsChanged; // zoneCoins, zoneTotal, bankTotal
        public static event Action<int, int> OnRelicsChanged;     // zoneRelics, zoneTotal
        public static event Action<float, float> OnHealthChanged; // current, max
        public static event Action<float, float> OnStaminaChanged;// current, max
        public static event Action<string> OnMissionTextChanged;
        public static event Action<string> OnNotificationToast;
        public static event Action<string, bool> OnInteractionPromptChanged; // label, isClimb
        public static event Action<string> OnCheckpointActivated;
        public static event Action<GameState> OnGameStateChanged;
        public static event Action<float> OnDamageFlash;          // intensity 0..1
        public static event Action<int, int, int, float, int> OnZoneCompleted; // zoneIdx, coins, relics, time, stars
        public static event Action<int, int, float> OnAdventureVictory; // totalCoins, totalRelics, totalTime
        public static event Action OnPlayerDied;

        public static void RaiseCoinsChanged(int zoneCoins, int zoneTotal, int bankTotal)
        {
            Action<int, int, int> handler = OnCoinsChanged;
            if (handler != null) handler(zoneCoins, zoneTotal, bankTotal);
        }

        public static void RaiseRelicsChanged(int zoneRelics, int zoneTotal)
        {
            Action<int, int> handler = OnRelicsChanged;
            if (handler != null) handler(zoneRelics, zoneTotal);
        }

        public static void RaiseHealthChanged(float current, float max)
        {
            Action<float, float> handler = OnHealthChanged;
            if (handler != null) handler(current, max);
        }

        public static void RaiseStaminaChanged(float current, float max)
        {
            Action<float, float> handler = OnStaminaChanged;
            if (handler != null) handler(current, max);
        }

        public static void RaiseMissionTextChanged(string text)
        {
            Action<string> handler = OnMissionTextChanged;
            if (handler != null) handler(text);
        }

        public static void RaiseNotificationToast(string message)
        {
            Action<string> handler = OnNotificationToast;
            if (handler != null) handler(message);
        }

        public static void RaiseInteractionPromptChanged(string label, bool isClimb)
        {
            Action<string, bool> handler = OnInteractionPromptChanged;
            if (handler != null) handler(label, isClimb);
        }

        public static void RaiseCheckpointActivated(string checkpointName)
        {
            Action<string> handler = OnCheckpointActivated;
            if (handler != null) handler(checkpointName);
        }

        public static void RaiseGameStateChanged(GameState state)
        {
            Action<GameState> handler = OnGameStateChanged;
            if (handler != null) handler(state);
        }

        public static void RaiseDamageFlash(float intensity)
        {
            Action<float> handler = OnDamageFlash;
            if (handler != null) handler(intensity);
        }

        public static void RaiseZoneCompleted(int zoneIdx, int coins, int relics, float timeSec, int stars)
        {
            Action<int, int, int, float, int> handler = OnZoneCompleted;
            if (handler != null) handler(zoneIdx, coins, relics, timeSec, stars);
        }

        public static void RaiseAdventureVictory(int totalCoins, int totalRelics, float totalTime)
        {
            Action<int, int, float> handler = OnAdventureVictory;
            if (handler != null) handler(totalCoins, totalRelics, totalTime);
        }

        public static void RaisePlayerDied()
        {
            Action handler = OnPlayerDied;
            if (handler != null) handler();
        }

        public static void ClearAll()
        {
            OnCoinsChanged = null;
            OnRelicsChanged = null;
            OnHealthChanged = null;
            OnStaminaChanged = null;
            OnMissionTextChanged = null;
            OnNotificationToast = null;
            OnInteractionPromptChanged = null;
            OnCheckpointActivated = null;
            OnGameStateChanged = null;
            OnDamageFlash = null;
            OnZoneCompleted = null;
            OnAdventureVictory = null;
            OnPlayerDied = null;
        }
    }
}
