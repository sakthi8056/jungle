using UnityEngine;
using UnityEngine.UI;

namespace JungleQuest
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject zoneCompletePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject loadingOverlay;

        [Header("HUD Elements")]
        [SerializeField] private Image healthFill;
        [SerializeField] private Text healthText;
        [SerializeField] private Image staminaFill;
        [SerializeField] private Text coinText;
        [SerializeField] private Text relicText;
        [SerializeField] private Text missionText;
        [SerializeField] private Text zoneBadgeText;
        [SerializeField] private Text toastText;
        [SerializeField] private GameObject toastContainer;
        [SerializeField] private Image damageFlashImage;
        [SerializeField] private Text actionButtonLabel;
        [SerializeField] private Image actionButtonIcon;
        [SerializeField] private Sprite actionDefaultSprite;
        [SerializeField] private Sprite actionClimbSprite;
        [SerializeField] private Text fpsText;

        [Header("Main Menu Elements")]
        [SerializeField] private Button continueButton;
        [SerializeField] private LevelSelectCard[] levelCards;

        [Header("Settings Elements")]
        [SerializeField] private Slider masterVolSlider;
        [SerializeField] private Slider musicVolSlider;
        [SerializeField] private Slider sfxVolSlider;
        [SerializeField] private Toggle muteToggle;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Toggle invertYToggle;
        [SerializeField] private Toggle runToggleModeToggle;
        [SerializeField] private Toggle showFpsToggle;
        [SerializeField] private Text qualityLabelText;
        [SerializeField] private Text resetConfirmText;

        [Header("Zone Complete Elements")]
        [SerializeField] private Text completeTitleText;
        [SerializeField] private Text completeStatsText;
        [SerializeField] private Image[] completeStars;
        [SerializeField] private Sprite starFilledSprite;
        [SerializeField] private Sprite starEmptySprite;

        [Header("Game Over & Victory Elements")]
        [SerializeField] private Text gameOverStatsText;
        [SerializeField] private Text victoryStatsText;

        private float _toastTimer;
        private float _damageFlashAlpha;
        private float _fpsRefreshTimer;
        private bool _resetArmed;
        private bool _returnToPauseFromSettings;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.OnCoinsChanged += HandleCoinsChanged;
            GameEvents.OnRelicsChanged += HandleRelicsChanged;
            GameEvents.OnHealthChanged += HandleHealthChanged;
            GameEvents.OnStaminaChanged += HandleStaminaChanged;
            GameEvents.OnMissionTextChanged += HandleMissionText;
            GameEvents.OnNotificationToast += ShowToast;
            GameEvents.OnInteractionPromptChanged += HandleInteractionPrompt;
            GameEvents.OnDamageFlash += HandleDamageFlash;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnZoneCompleted += HandleZoneCompleted;
            GameEvents.OnAdventureVictory += HandleAdventureVictory;
        }

        private void OnDisable()
        {
            GameEvents.OnCoinsChanged -= HandleCoinsChanged;
            GameEvents.OnRelicsChanged -= HandleRelicsChanged;
            GameEvents.OnHealthChanged -= HandleHealthChanged;
            GameEvents.OnStaminaChanged -= HandleStaminaChanged;
            GameEvents.OnMissionTextChanged -= HandleMissionText;
            GameEvents.OnNotificationToast -= ShowToast;
            GameEvents.OnInteractionPromptChanged -= HandleInteractionPrompt;
            GameEvents.OnDamageFlash -= HandleDamageFlash;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnZoneCompleted -= HandleZoneCompleted;
            GameEvents.OnAdventureVictory -= HandleAdventureVictory;
        }

        private void Start()
        {
            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(SaveSystem.HasSavedGame());
            }

            if (zoneBadgeText != null && LevelManager.Instance != null && !LevelManager.Instance.IsMainMenuScene)
            {
                ZoneDefinition def = LevelManager.Instance.CurrentZone;
                zoneBadgeText.text = def.subtitle + " - " + def.displayName.ToUpper();
            }

            if (toastContainer != null) toastContainer.SetActive(false);
            if (damageFlashImage != null)
            {
                Color c = damageFlashImage.color;
                c.a = 0f;
                damageFlashImage.color = c;
            }

            SyncSettingsUI();
            if (LevelManager.Instance != null)
            {
                HandleGameStateChanged(LevelManager.Instance.State);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f && toastContainer != null)
                {
                    toastContainer.SetActive(false);
                }
            }

            if (_damageFlashAlpha > 0f && damageFlashImage != null)
            {
                _damageFlashAlpha = Mathf.MoveTowards(_damageFlashAlpha, 0f, dt * 1.9f);
                Color c = damageFlashImage.color;
                c.a = _damageFlashAlpha * 0.48f;
                damageFlashImage.color = c;
            }

            if (fpsText != null)
            {
                bool showFps = SaveSystem.Current.settings.showFpsCounter;
                if (fpsText.gameObject.activeSelf != showFps)
                {
                    fpsText.gameObject.SetActive(showFps);
                }
                if (showFps && PerformanceManager.Instance != null)
                {
                    _fpsRefreshTimer += dt;
                    if (_fpsRefreshTimer >= 0.4f)
                    {
                        _fpsRefreshTimer = 0f;
                        fpsText.text = Mathf.RoundToInt(PerformanceManager.Instance.CurrentFps) + " FPS";
                    }
                }
            }
        }

        private void SetAllPanelsOff()
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (hudPanel != null) hudPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (zoneCompletePanel != null) zoneCompletePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (loadingOverlay != null) loadingOverlay.SetActive(false);
        }

        private void HandleGameStateChanged(GameState state)
        {
            SetAllPanelsOff();
            switch (state)
            {
                case GameState.MainMenu:
                    if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
                    if (continueButton != null) continueButton.gameObject.SetActive(SaveSystem.HasSavedGame());
                    break;
                case GameState.Loading:
                    if (loadingOverlay != null) loadingOverlay.SetActive(true);
                    break;
                case GameState.Playing:
                    if (hudPanel != null) hudPanel.SetActive(true);
                    break;
                case GameState.Paused:
                    if (pausePanel != null) pausePanel.SetActive(true);
                    break;
                case GameState.ZoneComplete:
                    if (zoneCompletePanel != null) zoneCompletePanel.SetActive(true);
                    break;
                case GameState.GameOver:
                    if (gameOverPanel != null) gameOverPanel.SetActive(true);
                    if (gameOverStatsText != null && TreasureManager.Instance != null)
                    {
                        gameOverStatsText.text = "Coins: " + TreasureManager.Instance.ZoneCoins + "/" + TreasureManager.Instance.ZoneTotalCoins
                                                 + "\nRelics: " + TreasureManager.Instance.ZoneRelics + "/" + TreasureManager.Instance.ZoneTotalRelics;
                    }
                    break;
                case GameState.Victory:
                    if (victoryPanel != null) victoryPanel.SetActive(true);
                    break;
            }
        }

        private void HandleCoinsChanged(int zoneCoins, int zoneTotal, int bankTotal)
        {
            if (coinText != null) coinText.text = zoneCoins + " / " + zoneTotal;
        }

        private void HandleRelicsChanged(int zoneRelics, int zoneTotal)
        {
            if (relicText != null) relicText.text = zoneRelics + " / " + zoneTotal;
        }

        private void HandleHealthChanged(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (healthFill != null) healthFill.fillAmount = ratio;
            if (healthText != null) healthText.text = Mathf.RoundToInt(current) + "/" + Mathf.RoundToInt(max);
        }

        private void HandleStaminaChanged(float current, float max)
        {
            if (staminaFill != null)
            {
                staminaFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            }
        }

        private void HandleMissionText(string text)
        {
            if (missionText != null) missionText.text = text;
        }

        private void HandleInteractionPrompt(string label, bool isClimb)
        {
            if (actionButtonLabel != null)
            {
                actionButtonLabel.text = string.IsNullOrEmpty(label) ? "ACT" : label;
            }
            if (actionButtonIcon != null && actionDefaultSprite != null && actionClimbSprite != null)
            {
                actionButtonIcon.sprite = isClimb ? actionClimbSprite : actionDefaultSprite;
            }
        }

        private void HandleDamageFlash(float intensity)
        {
            _damageFlashAlpha = Mathf.Max(_damageFlashAlpha, intensity);
        }

        public void ShowToast(string message)
        {
            if (toastText == null || toastContainer == null || string.IsNullOrEmpty(message)) return;
            toastText.text = message;
            toastContainer.SetActive(true);
            _toastTimer = 2.8f;
        }

        private void HandleZoneCompleted(int zoneIdx, int coins, int relics, float elapsedSec, int stars)
        {
            ZoneDefinition def = ZoneCatalog.GetByIndex(zoneIdx);
            if (completeTitleText != null) completeTitleText.text = def.displayName.ToUpper() + " COMPLETE!";
            if (completeStatsText != null)
            {
                completeStatsText.text = "Coins: " + coins + " / " + def.totalCoins
                                         + "\nRelics: " + relics + " / " + def.totalRelics
                                         + "\nTime: " + FormatTime(elapsedSec);
            }
            if (completeStars != null)
            {
                for (int i = 0; i < completeStars.Length; i++)
                {
                    if (completeStars[i] == null) continue;
                    bool earned = i < stars;
                    if (starFilledSprite != null && starEmptySprite != null)
                    {
                        completeStars[i].sprite = earned ? starFilledSprite : starEmptySprite;
                    }
                    else
                    {
                        completeStars[i].color = earned ? new Color(1f, 0.84f, 0.2f, 1f) : new Color(0.3f, 0.3f, 0.3f, 0.6f);
                    }
                }
            }
        }

        private void HandleAdventureVictory(int totalCoins, int totalRelics, float totalTime)
        {
            if (victoryStatsText != null)
            {
                victoryStatsText.text = "AARAV RECOVERED THE SUN IDOL!\n\n"
                                        + "Total Best Coins: " + totalCoins
                                        + "\nTotal Best Relics: " + totalRelics + " / 11"
                                        + "\nBest Run Time: " + FormatTime(totalTime);
            }
        }

        // ---- Button Callbacks ----
        public void OnClickPlayNew()
        {
            ClickSfx();
            SaveSystem.ClearCheckpoint();
            if (LevelManager.Instance != null) LevelManager.Instance.LoadZone(0);
        }

        public void OnClickContinue()
        {
            ClickSfx();
            if (LevelManager.Instance != null) LevelManager.Instance.ContinueSavedGame();
        }

        public void OnClickOpenLevelSelect()
        {
            ClickSfx();
            SetAllPanelsOff();
            if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
            if (levelCards != null)
            {
                for (int i = 0; i < levelCards.Length; i++)
                {
                    if (levelCards[i] != null) levelCards[i].Refresh();
                }
            }
        }

        public void OnClickOpenSettingsFromMenu()
        {
            ClickSfx();
            _returnToPauseFromSettings = false;
            _resetArmed = false;
            if (resetConfirmText != null) resetConfirmText.text = "RESET SAVE";
            SyncSettingsUI();
            SetAllPanelsOff();
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void OnClickOpenSettingsFromPause()
        {
            ClickSfx();
            _returnToPauseFromSettings = true;
            _resetArmed = false;
            if (resetConfirmText != null) resetConfirmText.text = "RESET SAVE";
            SyncSettingsUI();
            SetAllPanelsOff();
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void OnClickCloseSubPanel()
        {
            ClickSfx();
            SaveSystem.Save();
            SetAllPanelsOff();
            if (_returnToPauseFromSettings && LevelManager.Instance != null && LevelManager.Instance.State == GameState.Paused)
            {
                if (pausePanel != null) pausePanel.SetActive(true);
            }
            else if (mainMenuPanel != null && LevelManager.Instance != null && LevelManager.Instance.IsMainMenuScene)
            {
                mainMenuPanel.SetActive(true);
            }
            else if (hudPanel != null)
            {
                hudPanel.SetActive(true);
            }
        }

        public void OnClickPause()
        {
            ClickSfx();
            if (LevelManager.Instance != null) LevelManager.Instance.PauseGame();
        }

        public void OnClickResume()
        {
            ClickSfx();
            if (LevelManager.Instance != null) LevelManager.Instance.ResumeGame();
        }

        public void OnClickRetryCheckpoint()
        {
            ClickSfx();
            if (LevelManager.Instance != null) LevelManager.Instance.RetryFromCheckpoint();
        }

        public void OnClickRestartZone()
        {
            ClickSfx();
            if (LevelManager.Instance != null) LevelManager.Instance.RestartZone();
        }

        public void OnClickNextZone()
        {
            ClickSfx();
            if (LevelManager.Instance != null) LevelManager.Instance.LoadNextZone();
        }

        public void OnClickMainMenu()
        {
            ClickSfx();
            if (LevelManager.Instance != null) LevelManager.Instance.LoadMainMenu();
        }

        public void OnClickQuit()
        {
            ClickSfx();
            if (LevelManager.Instance != null) LevelManager.Instance.QuitGame();
        }

        public void OnClickCycleQuality()
        {
            ClickSfx();
            GameSettingsData s = SaveSystem.Current.settings;
            s.qualityTier = (s.qualityTier + 1) % 3;
            s.targetFps = s.qualityTier == 0 ? 30 : 60;
            ApplySettingsNow();
            SyncSettingsUI();
        }

        public void OnClickResetSave()
        {
            ClickSfx();
            if (!_resetArmed)
            {
                _resetArmed = true;
                if (resetConfirmText != null) resetConfirmText.text = "CONFIRM RESET?";
                return;
            }
            _resetArmed = false;
            SaveSystem.ResetProgress(true);
            if (resetConfirmText != null) resetConfirmText.text = "SAVE CLEARED";
            if (continueButton != null) continueButton.gameObject.SetActive(false);
        }

        // ---- Settings callbacks ----
        public void OnMasterVolChanged(float v) { SaveSystem.Current.settings.masterVolume = v; ApplySettingsNow(); }
        public void OnMusicVolChanged(float v) { SaveSystem.Current.settings.musicVolume = v; ApplySettingsNow(); }
        public void OnSfxVolChanged(float v) { SaveSystem.Current.settings.sfxVolume = v; ApplySettingsNow(); }
        public void OnMuteChanged(bool muted) { SaveSystem.Current.settings.isMuted = muted; ApplySettingsNow(); }
        public void OnSensitivityChanged(float v) { SaveSystem.Current.settings.lookSensitivity = v; SaveSystem.Save(); }
        public void OnInvertYChanged(bool inv) { SaveSystem.Current.settings.invertLookY = inv; SaveSystem.Save(); }
        public void OnRunToggleChanged(bool tog) { SaveSystem.Current.settings.runToggleMode = tog; SaveSystem.Save(); }
        public void OnShowFpsChanged(bool show) { SaveSystem.Current.settings.showFpsCounter = show; SaveSystem.Save(); }

        private void ApplySettingsNow()
        {
            GameSettingsData s = SaveSystem.Current.settings;
            if (AudioManager.Instance != null) AudioManager.Instance.ApplySettings(s);
            if (PerformanceManager.Instance != null) PerformanceManager.Instance.ApplySettings(s);
            SaveSystem.Save();
        }

        private void SyncSettingsUI()
        {
            GameSettingsData s = SaveSystem.Current.settings;
            if (masterVolSlider != null) masterVolSlider.SetValueWithoutNotify(s.masterVolume);
            if (musicVolSlider != null) musicVolSlider.SetValueWithoutNotify(s.musicVolume);
            if (sfxVolSlider != null) sfxVolSlider.SetValueWithoutNotify(s.sfxVolume);
            if (muteToggle != null) muteToggle.SetIsOnWithoutNotify(s.isMuted);
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(s.lookSensitivity);
            if (invertYToggle != null) invertYToggle.SetIsOnWithoutNotify(s.invertLookY);
            if (runToggleModeToggle != null) runToggleModeToggle.SetIsOnWithoutNotify(s.runToggleMode);
            if (showFpsToggle != null) showFpsToggle.SetIsOnWithoutNotify(s.showFpsCounter);
            if (qualityLabelText != null)
            {
                string[] labels = { "LOW (30 FPS)", "BALANCED (60 FPS)", "HIGH (60 FPS)" };
                qualityLabelText.text = labels[Mathf.Clamp(s.qualityTier, 0, 2)];
            }
        }

        private void ClickSfx()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("UIClick", 0.78f, 0.02f);
            }
        }

        private string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            return mins.ToString("00") + ":" + secs.ToString("00");
        }
    }
}
