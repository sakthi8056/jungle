using UnityEngine;

namespace JungleQuest
{
    public enum InteractableKind
    {
        SignpostClue = 0,
        TempleSwitch = 1
    }

    public class Interactable : MonoBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] private InteractableKind kind = InteractableKind.SignpostClue;
        [SerializeField] private string promptLabel = "READ";
        [SerializeField] private string messageText = "Follow the dirt path deeper into the jungle.";
        [SerializeField] private bool oneShot = false;
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField] private Light indicatorLight;
        [SerializeField] private Color activatedColor = new Color(1.0f, 0.78f, 0.22f, 1f);

        private bool _used;

        public string PromptLabel { get { return promptLabel; } }

        public bool CanInteract()
        {
            return !(oneShot && _used);
        }

        public void Interact(PlayerController player)
        {
            if (!CanInteract()) return;

            if (kind == InteractableKind.SignpostClue)
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx("UIClick", 0.75f, 0.04f);
                }
                GameEvents.RaiseNotificationToast(messageText);
            }
            else if (kind == InteractableKind.TempleSwitch)
            {
                _used = true;
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx("SwitchActivate", 0.9f, 0.03f);
                }
                if (CameraController.Instance != null)
                {
                    CameraController.Instance.AddShake(0.22f, 0.35f);
                }
                if (indicatorRenderer != null && indicatorRenderer.material != null)
                {
                    indicatorRenderer.material.color = activatedColor;
                    if (indicatorRenderer.material.HasProperty("_EmissionColor"))
                    {
                        indicatorRenderer.material.EnableKeyword("_EMISSION");
                        indicatorRenderer.material.SetColor("_EmissionColor", activatedColor * 1.8f);
                    }
                }
                if (indicatorLight != null)
                {
                    indicatorLight.enabled = true;
                    indicatorLight.color = activatedColor;
                }
                if (PoolManager.Instance != null)
                {
                    PoolManager.Instance.SpawnVfx(GameConstants.PoolRelicBurst, transform.position + Vector3.up * 1.2f, 1.2f);
                }
                GameEvents.RaiseNotificationToast(string.IsNullOrEmpty(messageText) ? "Ancient Altar Activated!" : messageText);
                if (MissionManager.Instance != null)
                {
                    MissionManager.Instance.NotifySwitchActivated();
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(GameConstants.TagPlayer) || !CanInteract()) return;
            PlayerController pc = other.GetComponent<PlayerController>();
            if (pc != null) pc.RegisterInteractable(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag(GameConstants.TagPlayer)) return;
            PlayerController pc = other.GetComponent<PlayerController>();
            if (pc != null) pc.UnregisterInteractable(this);
        }

        public void Configure(InteractableKind interactKind, string label, string message, bool isOneShot, Renderer glowRend, Light glowLight)
        {
            kind = interactKind;
            promptLabel = label;
            messageText = message;
            oneShot = isOneShot;
            indicatorRenderer = glowRend;
            indicatorLight = glowLight;
        }
    }
}
