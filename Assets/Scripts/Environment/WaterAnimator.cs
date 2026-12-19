using UnityEngine;

namespace JungleQuest
{
    public class WaterAnimator : MonoBehaviour
    {
        [SerializeField] private Renderer waterRenderer;
        [SerializeField] private Vector2 scrollSpeed = new Vector2(0.06f, 0.14f);

        private Material _runtimeMat;
        private Vector2 _offset;

        private void Start()
        {
            if (waterRenderer == null)
            {
                waterRenderer = GetComponent<Renderer>();
            }
            if (waterRenderer != null)
            {
                _runtimeMat = waterRenderer.material;
            }
        }

        private void Update()
        {
            if (_runtimeMat == null) return;
            _offset += scrollSpeed * Time.deltaTime;
            if (_runtimeMat.HasProperty("_BumpMap"))
            {
                _runtimeMat.SetTextureOffset("_BumpMap", _offset);
            }
            if (_runtimeMat.HasProperty("_BaseMap"))
            {
                _runtimeMat.SetTextureOffset("_BaseMap", _offset * 0.5f);
            }
        }
    }
}
