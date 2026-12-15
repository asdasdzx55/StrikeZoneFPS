using UnityEngine;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    public enum TouchControlMode
    {
        Auto = 0,
        On = 1,
        Off = 2
    }

    /// <summary>
    /// Shared input state driven by on-screen mobile controls (virtual joystick, look pad, fire, reload, jump, crouch).
    /// Supports Auto-detect (mobile/touchscreen) plus manual ON/OFF toggle from Pause settings.
    /// </summary>
    public class MobileTouchInput : MonoBehaviour
    {
        public static MobileTouchInput Instance { get; private set; }

        public TouchControlMode Mode { get; private set; } = TouchControlMode.Auto;

        public Vector2 MoveAxis { get; set; }
        public Vector2 LookDelta { get; private set; }
        public bool FireHeld { get; set; }
        public int StanceMode { get; set; } // 0=Stand, 1=Crouch, 2=Crawl/Prone
        public bool CrouchToggled => StanceMode > 0;
        public bool BombActionHeld { get; set; }

        private bool _fireDownQueued;
        private bool _reloadQueued;
        private bool _jumpQueued;
        private bool _scopeQueued;
        private bool _grenadeQueued;
        private bool _rallyQueued;
        private Vector2 _pendingLookDelta;

        public bool IsTouchActive
        {
            get
            {
                if (Mode == TouchControlMode.On) return true;
                if (Mode == TouchControlMode.Off) return false;
                return Application.isMobilePlatform || Touchscreen.current != null;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Mode = (TouchControlMode)PlayerPrefs.GetInt("StrikeZone_TouchMode", (int)TouchControlMode.Auto);
        }

        public void CycleMode()
        {
            Mode = (TouchControlMode)(((int)Mode + 1) % 3);
            PlayerPrefs.SetInt("StrikeZone_TouchMode", (int)Mode);
        }

        public void AddLookDelta(Vector2 delta)
        {
            _pendingLookDelta += delta;
        }

        public void TriggerFireDown()
        {
            FireHeld = true;
            _fireDownQueued = true;
        }

        public void TriggerFireUp()
        {
            FireHeld = false;
        }

        public void TriggerReload() => _reloadQueued = true;
        public void TriggerJump() => _jumpQueued = true;
        public void TriggerScope() => _scopeQueued = true;
        public void TriggerGrenade() => _grenadeQueued = true;
        public void TriggerRally() => _rallyQueued = true;
        public void CycleStance() => StanceMode = (StanceMode + 1) % 3;
        public void ToggleCrouch() => CycleStance();
        public void ResetStance() => StanceMode = 0;

        public bool ConsumeFirePressed()
        {
            bool v = _fireDownQueued;
            _fireDownQueued = false;
            return v;
        }

        public bool ConsumeReloadPressed()
        {
            bool v = _reloadQueued;
            _reloadQueued = false;
            return v;
        }

        public bool ConsumeJumpPressed()
        {
            bool v = _jumpQueued;
            _jumpQueued = false;
            return v;
        }

        public bool ConsumeScopePressed()
        {
            bool v = _scopeQueued;
            _scopeQueued = false;
            return v;
        }

        public bool ConsumeGrenadePressed()
        {
            bool v = _grenadeQueued;
            _grenadeQueued = false;
            return v;
        }

        public bool ConsumeRallyPressed()
        {
            bool v = _rallyQueued;
            _rallyQueued = false;
            return v;
        }

        public Vector2 ConsumeLookDelta()
        {
            Vector2 d = _pendingLookDelta;
            _pendingLookDelta = Vector2.zero;
            LookDelta = d;
            return d;
        }

        public void ResetTransientInputs()
        {
            MoveAxis = Vector2.zero;
            FireHeld = false;
            BombActionHeld = false;
            _fireDownQueued = false;
            _reloadQueued = false;
            _jumpQueued = false;
            _scopeQueued = false;
            _grenadeQueued = false;
            _rallyQueued = false;
            _pendingLookDelta = Vector2.zero;
            LookDelta = Vector2.zero;
        }
    }
}
