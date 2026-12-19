using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JungleQuest
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("Zone Info")]
        [SerializeField] private int currentZoneIndex = 0;
        [SerializeField] private bool isMainMenuScene = false;

        private GameState _state = GameState.Playing;
        private float _zoneElapsedSeconds;
        private bool _isLoading;

        public GameState State { get { return _state; } }
        public int CurrentZoneIndex { get { return currentZoneIndex; } }
        public float ZoneElapsedSeconds { get { return _zoneElapsedSeconds; } }
        public bool IsMainMenuScene { get { return isMainMenuScene; } }

        public ZoneDefinition CurrentZone
        {
            get { return ZoneCatalog.GetByIndex(currentZoneIndex); }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SaveSystem.Load();

            if (!isMainMenuScene)
            {
                string activeName = SceneManager.GetActiveScene().name;
                ZoneDefinition def = ZoneCatalog.GetBySceneName(activeName);
                if (def != null && string.Equals(def.sceneName, activeName, System.StringComparison.OrdinalIgnoreCase))
                {
                    currentZoneIndex = def.zoneIndex;
                }
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            if (isMainMenuScene)
            {
                SetState(GameState.MainMenu);
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayAmbience("JungleAmbience");
                }
            }
            else
            {
                _zoneElapsedSeconds = 0f;
                SetState(GameState.Playing);
                ZoneDefinition def = CurrentZone;
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayAmbience(def.ambientTrack);
                }
                SaveSystem.Current.lastPlayedZoneIndex = currentZoneIndex;
                SaveSystem.Save();
            }
        }

        private void Update()
        {
            if (_state == GameState.Playing && !isMainMenuScene)
            {
                _zoneElapsedSeconds += Time.deltaTime;
            }
        }

        public void SetState(GameState newState)
        {
            _state = newState;
            Time.timeScale = (newState == GameState.Paused || newState == GameState.GameOver || newState == GameState.ZoneComplete || newState == GameState.Victory)
                ? 0f
                : 1f;
            GameEvents.RaiseGameStateChanged(newState);
        }

        public void PauseGame()
        {
            if (_state == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
        }

        public void ResumeGame()
        {
            if (_state == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }

        public void TriggerPlayerDied()
        {
            if (_state == GameState.GameOver || _state == GameState.ZoneComplete || _state == GameState.Victory)
            {
                return;
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("GameOver", 0.9f, 0f);
            }
            SetState(GameState.GameOver);
            GameEvents.RaisePlayerDied();
        }

        public void TriggerZoneComplete()
        {
            if (_state == GameState.ZoneComplete || _state == GameState.Victory)
            {
                return;
            }

            int coins = TreasureManager.Instance != null ? TreasureManager.Instance.ZoneCoins : 0;
            int relics = TreasureManager.Instance != null ? TreasureManager.Instance.ZoneRelics : 0;
            ZoneDefinition def = CurrentZone;

            int stars = 1;
            if (relics >= def.totalRelics || coins >= Mathf.RoundToInt(def.totalCoins * 0.6f))
            {
                stars = 2;
            }
            if (relics >= def.totalRelics && coins >= Mathf.RoundToInt(def.totalCoins * 0.75f))
            {
                stars = 3;
            }

            SaveSystem.RecordZoneCompletion(currentZoneIndex, coins, relics, _zoneElapsedSeconds, stars);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("Victory", 0.95f, 0f);
            }

            if (def.isFinalZone)
            {
                SetState(GameState.Victory);
                GameEvents.RaiseAdventureVictory(
                    SaveSystem.GetTotalBestCoins(),
                    SaveSystem.Current.totalRelicsBest,
                    SaveSystem.GetTotalBestTime()
                );
            }
            else
            {
                SetState(GameState.ZoneComplete);
                GameEvents.RaiseZoneCompleted(currentZoneIndex, coins, relics, _zoneElapsedSeconds, stars);
            }
        }

        public void RetryFromCheckpoint()
        {
            Vector3 cpPos;
            string cpId;
            PlayerController player = FindPlayerSafe();
            if (player != null && SaveSystem.TryGetCheckpoint(currentZoneIndex, out cpPos, out cpId))
            {
                if (HealthManager.Instance != null)
                {
                    HealthManager.Instance.RestoreFullHealth();
                }
                player.TeleportTo(cpPos);
                SetState(GameState.Playing);
                GameEvents.RaiseNotificationToast("Respawned at Checkpoint");
            }
            else
            {
                RestartZone();
            }
        }

        public void RestartZone()
        {
            SaveSystem.ClearCheckpoint();
            LoadSceneSafe(CurrentZone.sceneName);
        }

        public void LoadNextZone()
        {
            int nextIndex = currentZoneIndex + 1;
            if (nextIndex < ZoneCatalog.ZoneCount)
            {
                LoadZone(nextIndex);
            }
            else
            {
                LoadMainMenu();
            }
        }

        public void LoadZone(int zoneIndex)
        {
            int clamped = Mathf.Clamp(zoneIndex, 0, ZoneCatalog.ZoneCount - 1);
            if (clamped > SaveSystem.Current.unlockedZoneIndex)
            {
                GameEvents.RaiseNotificationToast("Complete the previous zone to unlock.");
                return;
            }
            LoadSceneSafe(GameConstants.GetZoneSceneName(clamped));
        }

        public void ContinueSavedGame()
        {
            int target = SaveSystem.Current.hasActiveCheckpoint
                ? SaveSystem.Current.checkpointZoneIndex
                : SaveSystem.Current.lastPlayedZoneIndex;
            LoadZone(Mathf.Clamp(target, 0, SaveSystem.Current.unlockedZoneIndex));
        }

        public void LoadMainMenu()
        {
            LoadSceneSafe(GameConstants.SceneMainMenu);
        }

        public void QuitGame()
        {
            SaveSystem.Save();
            Application.Quit();
        }

        public void Configure(int zoneIndex, bool mainMenu)
        {
            currentZoneIndex = zoneIndex;
            isMainMenuScene = mainMenu;
        }

        private void LoadSceneSafe(string sceneName)
        {
            if (_isLoading) return;
            _isLoading = true;
            Time.timeScale = 1f;
            SetState(GameState.Loading);
            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            yield return null;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                Debug.LogError("[LevelManager] Scene not found in Build Settings: " + sceneName);
                _isLoading = false;
                SetState(isMainMenuScene ? GameState.MainMenu : GameState.Playing);
                yield break;
            }
            while (!op.isDone)
            {
                yield return null;
            }
            _isLoading = false;
        }

        private PlayerController FindPlayerSafe()
        {
            GameObject pObj = GameObject.FindGameObjectWithTag(GameConstants.TagPlayer);
            if (pObj != null)
            {
                return pObj.GetComponent<PlayerController>();
            }
            return null;
        }
    }
}
