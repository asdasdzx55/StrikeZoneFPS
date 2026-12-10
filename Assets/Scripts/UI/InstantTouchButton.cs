using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StrikeZone
{
    /// <summary>
    /// Zero-latency touch/click trigger button that fires immediately on PointerDown rather than waiting for release.
    /// Provides crisp tactile scale + tint press feedback for mobile FPS controls.
    /// </summary>
    public class InstantTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Action _onPress;
        private Image _bg;
        private Color _baseColor;
        private Color _pressColor = Palette.Accent;
        private Vector3 _baseScale = Vector3.one;
        private bool _isPressed;

        public void Configure(Action onPress, Color pressTint)
        {
            _onPress = onPress;
            _pressColor = pressTint;
            _bg = GetComponent<Image>();
            if (_bg != null) _baseColor = _bg.color;
            _baseScale = transform.localScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            transform.localScale = _baseScale * 0.91f;
            if (_bg != null) _bg.color = Color.Lerp(_baseColor, _pressColor, 0.45f);
            _onPress?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData) => ResetVisual();

        public void OnPointerExit(PointerEventData eventData) => ResetVisual();

        private void OnDisable() => ResetVisual();

        private void ResetVisual()
        {
            if (!_isPressed) return;
            _isPressed = false;
            transform.localScale = _baseScale;
            if (_bg != null) _bg.color = _baseColor;
        }
    }
}
