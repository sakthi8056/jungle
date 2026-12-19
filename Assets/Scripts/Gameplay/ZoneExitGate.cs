using UnityEngine;

namespace JungleQuest
{
    public class ZoneExitGate : MonoBehaviour
    {
        [SerializeField] private Transform gateDoor;
        [SerializeField] private float openLiftHeight = 4.2f;
        [SerializeField] private float openSpeed = 2.6f;
        [SerializeField] private bool finishZoneOnEnter = true;

        private Vector3 _closedLocalPos;
        private bool _isOpen;

        private void Awake()
        {
            if (gateDoor != null)
            {
                _closedLocalPos = gateDoor.localPosition;
            }
        }

        private void Update()
        {
            if (!_isOpen && MissionManager.Instance != null && MissionManager.Instance.ExitUnlocked)
            {
                _isOpen = true;
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx("GateOpen", 0.9f, 0f);
                }
                if (CameraController.Instance != null)
                {
                    CameraController.Instance.AddShake(0.26f, 0.5f);
                }
            }

            if (_isOpen && gateDoor != null)
            {
                Vector3 target = _closedLocalPos + Vector3.up * openLiftHeight;
                gateDoor.localPosition = Vector3.MoveTowards(gateDoor.localPosition, target, openSpeed * Time.deltaTime);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!finishZoneOnEnter) return;
            if (!other.CompareTag(GameConstants.TagPlayer)) return;

            if (MissionManager.Instance != null && !MissionManager.Instance.ExitUnlocked)
            {
                GameEvents.RaiseNotificationToast("Collect all relics and activate altars first!");
                return;
            }

            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.TriggerZoneComplete();
            }
        }

        public void Configure(Transform doorTransform, bool triggersExit)
        {
            gateDoor = doorTransform;
            finishZoneOnEnter = triggersExit;
            if (gateDoor != null)
            {
                _closedLocalPos = gateDoor.localPosition;
            }
        }
    }
}
