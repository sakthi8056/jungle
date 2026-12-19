using UnityEngine;

namespace JungleQuest
{
    public class AmbientParticleRig : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private Vector3 offset = new Vector3(0f, 5f, 4f);

        private void LateUpdate()
        {
            if (followTarget == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag(GameConstants.TagPlayer);
                if (p != null) followTarget = p.transform;
                else return;
            }
            transform.position = followTarget.position + offset;
        }
    }
}
