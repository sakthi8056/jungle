using UnityEngine;
using UnityEngine.EventSystems;

namespace JungleQuest
{
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 64f;
        [SerializeField] private float deadZone = 0.12f;

        private Vector2 _value = Vector2.zero;
        private int _activePointerId = -1;
        private bool _isDragging;

        public Vector2 Value { get { return _value; } }
        public bool IsDragging { get { return _isDragging; } }

        private void Awake()
        {
            if (background == null)
            {
                background = transform as RectTransform;
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isDragging) return;
            _activePointerId = eventData.pointerId;
            _isDragging = true;
            UpdateHandle(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || eventData.pointerId != _activePointerId) return;
            UpdateHandle(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isDragging || eventData.pointerId != _activePointerId) return;
            ResetJoystick();
        }

        private void UpdateHandle(PointerEventData eventData)
        {
            if (background == null) return;

            Vector2 localPoint;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background, eventData.position, eventData.pressEventCamera, out localPoint))
            {
                return;
            }

            float radius = Mathf.Max(20f, handleRange);
            Vector2 normalized = localPoint / radius;
            float mag = normalized.magnitude;
            if (mag > 1f)
            {
                normalized /= mag;
                mag = 1f;
            }

            if (mag < deadZone)
            {
                _value = Vector2.zero;
            }
            else
            {
                float remapped = (mag - deadZone) / (1f - deadZone);
                _value = normalized.normalized * remapped;
            }

            if (handle != null)
            {
                handle.anchoredPosition = normalized * radius;
            }
        }

        public void ResetJoystick()
        {
            _isDragging = false;
            _activePointerId = -1;
            _value = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }

        public void Setup(RectTransform bg, RectTransform knob, float range)
        {
            background = bg;
            handle = knob;
            handleRange = range;
        }
    }
}
