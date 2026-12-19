using UnityEngine;
using UnityEngine.EventSystems;

namespace JungleQuest
{
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private bool _isHeld;
        private bool _pressedThisFrame;
        private int _pointerId = -1;

        public bool IsHeld { get { return _isHeld; } }

        private void OnDisable()
        {
            _isHeld = false;
            _pressedThisFrame = false;
            _pointerId = -1;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_isHeld) return;
            _pointerId = eventData.pointerId;
            _isHeld = true;
            _pressedThisFrame = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _isHeld = false;
            _pointerId = -1;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _isHeld = false;
            _pointerId = -1;
        }

        public bool ConsumePress()
        {
            if (_pressedThisFrame)
            {
                _pressedThisFrame = false;
                return true;
            }
            return false;
        }

        public void Clear()
        {
            _isHeld = false;
            _pressedThisFrame = false;
            _pointerId = -1;
        }
    }
}
