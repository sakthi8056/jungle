using UnityEngine;

namespace JungleQuest
{
    public class PerformanceManager : MonoBehaviour
    {
        public static PerformanceManager Instance { get; private set; }

        [Header("Android Optimization")]
        [SerializeField] private bool forceLandscape = true;
        [SerializeField] private bool keepScreenAwake = true;
        [SerializeField] private float fpsSampleInterval = 0.5f;

        private float _accum;
        private int _frames;
        private float _currentFps;

        public float CurrentFps { get { return _currentFps; } }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            if (forceLandscape)
            {
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }

            if (keepScreenAwake)
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }

            ApplySettings(SaveSystem.Current.settings);
        }

        public void ApplySettings(GameSettingsData settings)
        {
            if (settings == null) return;

            QualitySettings.vSyncCount = 0;
            int targetFps = settings.targetFps == 30 ? 30 : 60;
            Application.targetFrameRate = targetFps;

            QualityTier tier = (QualityTier)Mathf.Clamp(settings.qualityTier, 0, 2);
            int qualityCount = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            if (qualityCount > 0)
            {
                int qIndex = Mathf.Clamp((int)tier, 0, qualityCount - 1);
                QualitySettings.SetQualityLevel(qIndex, true);
            }

            switch (tier)
            {
                case QualityTier.Low:
                    QualitySettings.lodBias = 0.7f;
                    QualitySettings.shadowDistance = 22f;
                    QualitySettings.pixelLightCount = 1;
                    Application.targetFrameRate = 30;
                    break;
                case QualityTier.Balanced:
                    QualitySettings.lodBias = 1.0f;
                    QualitySettings.shadowDistance = 38f;
                    QualitySettings.pixelLightCount = 2;
                    break;
                case QualityTier.High:
                    QualitySettings.lodBias = 1.35f;
                    QualitySettings.shadowDistance = 55f;
                    QualitySettings.pixelLightCount = 3;
                    break;
            }
        }

        private void Update()
        {
            if (!SaveSystem.Current.settings.showFpsCounter) return;

            _accum += Time.unscaledDeltaTime;
            _frames++;
            if (_accum >= fpsSampleInterval)
            {
                _currentFps = _frames / _accum;
                _accum = 0f;
                _frames = 0;
            }
        }
    }
}
