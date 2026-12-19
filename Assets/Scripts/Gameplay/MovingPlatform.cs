using UnityEngine;

namespace JungleQuest
{
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Vector3 localOffset = new Vector3(6f, 0f, 0f);
        [SerializeField] private float speed = 0.7f;
        [SerializeField] private float phaseOffset = 0f;

        private Vector3 _startWorldPos;

        private void Start()
        {
            _startWorldPos = transform.position;
        }

        private void Update()
        {
            float t = (Mathf.Sin(Time.time * speed + phaseOffset) + 1f) * 0.5f;
            float smooth = t * t * (3f - 2f * t);
            transform.position = _startWorldPos + localOffset * smooth;
        }

        public void Configure(Vector3 offset, float moveSpeed, float phase)
        {
            localOffset = offset;
            speed = moveSpeed;
            phaseOffset = phase;
            _startWorldPos = transform.position;
        }
    }
}
