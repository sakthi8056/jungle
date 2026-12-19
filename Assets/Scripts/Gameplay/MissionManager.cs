using UnityEngine;

namespace JungleQuest
{
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        [Header("Zone Objectives")]
        [SerializeField] private int requiredRelics = 2;
        [SerializeField] private int requiredSwitches = 0;
        [SerializeField] private bool isFinalTempleZone = false;

        private int _collectedRelics;
        private int _activatedSwitches;
        private bool _exitUnlocked;

        public int RequiredRelics { get { return requiredRelics; } }
        public int RequiredSwitches { get { return requiredSwitches; } }
        public int ActivatedSwitches { get { return _activatedSwitches; } }
        public bool ExitUnlocked { get { return _exitUnlocked; } }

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
                if (requiredRelics <= 0)
                {
                    requiredRelics = def.requiredRelicsToExit;
                }
                isFinalTempleZone = def.isFinalZone;
            }
            EvaluateProgress(false);
        }

        public void Configure(int relicsNeeded, int switchesNeeded, bool finalZone)
        {
            requiredRelics = Mathf.Max(0, relicsNeeded);
            requiredSwitches = Mathf.Max(0, switchesNeeded);
            isFinalTempleZone = finalZone;
            EvaluateProgress(false);
        }

        public void NotifyRelicCollected(int currentRelics, int totalRelics)
        {
            _collectedRelics = currentRelics;
            EvaluateProgress(true);
        }

        public void NotifySwitchActivated()
        {
            _activatedSwitches++;
            EvaluateProgress(true);
        }

        private void EvaluateProgress(bool showUnlockToast)
        {
            bool relicsDone = _collectedRelics >= requiredRelics;
            bool switchesDone = _activatedSwitches >= requiredSwitches;

            if (relicsDone && switchesDone && !_exitUnlocked)
            {
                _exitUnlocked = true;
                if (showUnlockToast)
                {
                    string toast = isFinalTempleZone
                        ? "Sanctum Open! Claim the Sun Idol!"
                        : "Exit Gate Unlocked! Head through the archway.";
                    GameEvents.RaiseNotificationToast(toast);
                }
            }

            string text;
            if (!_exitUnlocked)
            {
                if (!switchesDone && requiredSwitches > 0)
                {
                    text = "Mission: Activate Altars " + _activatedSwitches + "/" + requiredSwitches
                           + "  |  Relics " + _collectedRelics + "/" + requiredRelics;
                }
                else
                {
                    text = "Mission: Find Relics " + _collectedRelics + "/" + requiredRelics;
                }
            }
            else
            {
                text = isFinalTempleZone
                    ? "Mission: Ascend the Temple and claim the Sun Idol!"
                    : "Mission: Reach the Zone Exit Gate!";
            }

            GameEvents.RaiseMissionTextChanged(text);
        }
    }
}
