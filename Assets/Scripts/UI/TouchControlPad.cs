using UnityEngine;
using UnityEngine.EventSystems;

namespace StrikeZone
{
    public enum TouchPadKind
    {
        Joystick,
        LookZone,
        FireButton
    }

    /// <summary>
    /// Pointer-driven mobile control pad supporting virtual joystick, swipe-to-look, and fire-while-aiming.
    /// </summary>
    public class TouchControlPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public TouchPadKind kind = TouchPadKind.LookZone;
        public RectTransform joystickRing;
        public RectTransform joystickKnob;
        public float joystickRadius = 74f;
        public bool dynamicJoystick = true;

        private int _activePointerId = -999;
        private Vector2 _lastPos;
        private Vector2 _restRingPos;
        private RectTransform _rt;
        private Vector3 _baseScale = Vector3.one;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _baseScale = transform.localScale;
            if (joystickRing != null)
                _restRingPos = joystickRing.anchoredPosition;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId != -999) return;
            _activePointerId = eventData.pointerId;
            _lastPos = eventData.position;

            if (kind == TouchPadKind.FireButton)
            {
                transform.localScale = _baseScale * 0.88f;
                MobileTouchInput.Instance?.TriggerFireDown();
            }
            else if (kind == TouchPadKind.Joystick)
            {
                if (dynamicJoystick && joystickRing != null && _rt != null &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, eventData.position, eventData.pressEventCamera, out Vector2 localHit))
                {
                    joystickRing.anchoredPosition = localHit;
                }
                UpdateJoystick(eventData);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;

            if (kind == TouchPadKind.Joystick)
            {
                UpdateJoystick(eventData);
            }
            else
            {
                Vector2 delta = eventData.position - _lastPos;
                _lastPos = eventData.position;
                MobileTouchInput.Instance?.AddLookDelta(delta);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId) return;
            _activePointerId = -999;

            if (kind == TouchPadKind.FireButton)
            {
                transform.localScale = _baseScale;
                MobileTouchInput.Instance?.TriggerFireUp();
            }
            else if (kind == TouchPadKind.Joystick)
            {
                if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;
                if (dynamicJoystick && joystickRing != null) joystickRing.anchoredPosition = _restRingPos;
                if (MobileTouchInput.Instance != null) MobileTouchInput.Instance.MoveAxis = Vector2.zero;
            }
        }

        private void OnDisable()
        {
            _activePointerId = -999;
            transform.localScale = _baseScale;
            if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;
            if (dynamicJoystick && joystickRing != null) joystickRing.anchoredPosition = _restRingPos;
            if (kind == TouchPadKind.Joystick && MobileTouchInput.Instance != null)
                MobileTouchInput.Instance.MoveAxis = Vector2.zero;
            if (kind == TouchPadKind.FireButton && MobileTouchInput.Instance != null)
                MobileTouchInput.Instance.TriggerFireUp();
        }

        private void UpdateJoystick(PointerEventData eventData)
        {
            RectTransform spaceRt = joystickRing != null ? joystickRing : _rt;
            if (spaceRt == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(spaceRt, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;

            Vector2 clamped = Vector2.ClampMagnitude(local, joystickRadius);
            if (joystickKnob != null)
                joystickKnob.anchoredPosition = clamped;

            Vector2 norm = clamped / Mathf.Max(1f, joystickRadius);
            if (norm.sqrMagnitude < 0.002f) norm = Vector2.zero;
            if (MobileTouchInput.Instance != null)
                MobileTouchInput.Instance.MoveAxis = norm;
        }
    }
}
