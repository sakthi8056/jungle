using UnityEngine;
using UnityEngine.EventSystems;

namespace JungleQuest
{
    public class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private float touchScale = 0.22f;

        private Vector2 _accumulatedDelta = Vector2.zero;
        private Vector2 _lastPosition = Vector2.zero;
        private int _activePointerId = -1;
        private bool _isDragging;

        private void OnDisable()
        {
            ResetLook();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isDragging) return;
            _activePointerId = eventData.pointerId;
            _lastPosition = eventData.position;
            _isDragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || eventData.pointerId != _activePointerId) return;
            Vector2 delta = eventData.position - _lastPosition;
            _lastPosition = eventData.position;
            _accumulatedDelta += delta * touchScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isDragging || eventData.pointerId != _activePointerId) return;
            ResetLook();
        }

        public Vector2 ConsumeDelta()
        {
            Vector2 d = _accumulatedDelta;
            _accumulatedDelta = Vector2.zero;
            return d;
        }

        public void ResetLook()
        {
            _isDragging = false;
            _activePointerId = -1;
            _accumulatedDelta = Vector2.zero;
        }
    }
}
