using UnityEngine;

namespace JungleQuest
{
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointId = "CP_1";
        [SerializeField] private string checkpointName = "Camp Checkpoint";
        [SerializeField] private Light beaconLight;
        [SerializeField] private ParticleSystem beaconParticles;
        [SerializeField] private Transform spawnAnchor;
        [SerializeField] private float healBonus = 25f;

        private bool _activated;

        private void Start()
        {
            if (LevelManager.Instance != null)
            {
                Vector3 savedPos;
                string savedId;
                if (SaveSystem.TryGetCheckpoint(LevelManager.Instance.CurrentZoneIndex, out savedPos, out savedId)
                    && string.Equals(savedId, checkpointId, System.StringComparison.Ordinal))
                {
                    SetLitVisual(true);
                    _activated = true;
                }
                else
                {
                    SetLitVisual(false);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_activated) return;
            if (!other.CompareTag(GameConstants.TagPlayer)) return;

            _activated = true;
            SetLitVisual(true);

            Vector3 respawn = spawnAnchor != null ? spawnAnchor.position : transform.position + transform.forward * 1.5f;
            float hp = HealthManager.Instance != null ? HealthManager.Instance.CurrentHealth : GameConstants.DefaultMaxHealth;
            if (HealthManager.Instance != null && healBonus > 0f && HealthManager.Instance.CurrentHealth < HealthManager.Instance.MaxHealth)
            {
                HealthManager.Instance.Heal(healBonus, transform.position + Vector3.up * 1.5f);
                hp = HealthManager.Instance.CurrentHealth;
            }

            if (LevelManager.Instance != null)
            {
                SaveSystem.SaveCheckpoint(LevelManager.Instance.CurrentZoneIndex, checkpointId, respawn, hp);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("Checkpoint", 0.85f, 0.02f);
            }

            GameEvents.RaiseCheckpointActivated(checkpointName);
            GameEvents.RaiseNotificationToast("Checkpoint Saved: " + checkpointName);
        }

        private void SetLitVisual(bool lit)
        {
            if (beaconLight != null)
            {
                beaconLight.enabled = lit;
            }
            if (beaconParticles != null)
            {
                if (lit) beaconParticles.Play();
                else beaconParticles.Stop();
            }
        }

        public void Configure(string id, string label, Light lightRef, ParticleSystem psRef, Transform anchor)
        {
            checkpointId = id;
            checkpointName = label;
            beaconLight = lightRef;
            beaconParticles = psRef;
            spawnAnchor = anchor;
        }
    }
}
