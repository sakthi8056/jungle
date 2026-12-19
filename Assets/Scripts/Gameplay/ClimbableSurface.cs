using UnityEngine;

namespace JungleQuest
{
    public class ClimbableSurface : MonoBehaviour
    {
        [SerializeField] private float height = 4.0f;
        [SerializeField] private float attachOffset = 0.45f;
        [SerializeField] private float topVaultForward = 1.05f;
        [SerializeField] private float topVaultUp = 0.15f;

        public Vector3 ClimbNormal
        {
            get { return transform.forward.normalized; }
        }

        public float BottomY
        {
            get { return transform.position.y; }
        }

        public float TopY
        {
            get { return transform.position.y + height; }
        }

        public Vector3 GetAttachPosition(Vector3 playerPos)
        {
            Vector3 p = transform.position + ClimbNormal * attachOffset;
            p.y = Mathf.Clamp(playerPos.y, BottomY + 0.05f, TopY - 0.5f);
            return p;
        }

        public Vector3 GetTopExitPosition(Vector3 playerPos)
        {
            Vector3 p = transform.position - ClimbNormal * topVaultForward;
            p.y = TopY + topVaultUp;
            return p;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag(GameConstants.TagPlayer)) return;
            PlayerController pc = other.GetComponent<PlayerController>();
            if (pc != null) pc.RegisterClimbable(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag(GameConstants.TagPlayer)) return;
            PlayerController pc = other.GetComponent<PlayerController>();
            if (pc != null) pc.UnregisterClimbable(this);
        }

        public void Configure(float climbHeight, float offset, float vaultFwd)
        {
            height = climbHeight;
            attachOffset = offset;
            topVaultForward = vaultFwd;
        }
    }
}
