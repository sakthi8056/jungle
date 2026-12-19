using UnityEngine;

namespace JungleQuest
{
    public class MainMenuCameraOrbit : MonoBehaviour
    {
        [SerializeField] private Vector3 lookTarget = new Vector3(0f, 2.2f, 8f);
        [SerializeField] private float radius = 14f;
        [SerializeField] private float height = 5.5f;
        [SerializeField] private float speed = 0.14f;

        private float _angle = -0.35f;

        private void Update()
        {
            _angle += Time.unscaledDeltaTime * speed;
            float x = lookTarget.x + Mathf.Sin(_angle) * radius;
            float z = lookTarget.z - Mathf.Cos(_angle) * radius;
            float y = lookTarget.y + height + Mathf.Sin(_angle * 1.7f) * 0.6f;
            transform.position = new Vector3(x, y, z);
            transform.LookAt(lookTarget);
        }

        public void Configure(Vector3 target, float orbitRadius, float orbitHeight)
        {
            lookTarget = target;
            radius = orbitRadius;
            height = orbitHeight;
        }
    }
}
