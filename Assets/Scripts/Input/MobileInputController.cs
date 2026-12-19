using UnityEngine;

namespace JungleQuest
{
    public class MobileInputController : MonoBehaviour
    {
        public static MobileInputController Instance { get; private set; }

        [Header("Touch Control References")]
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private TouchLookArea touchLookArea;
        [SerializeField] private HoldButton jumpButton;
        [SerializeField] private HoldButton runButton;
        [SerializeField] private HoldButton crouchButton;
        [SerializeField] private HoldButton actionButton;

        [Header("Editor Fallback")]
        [SerializeField] private bool enableKeyboardMouseFallback = true;
        [SerializeField] private float mouseLookScale = 2.4f;

        private bool _runToggled;
        private bool _crouchToggled;
        private Vector2 _moveInput;
        private Vector2 _lookDelta;
        private bool _jumpQueued;
        private bool _actionQueued;
        private bool _runActive;
        private bool _crouchActive;

        public Vector2 MoveInput { get { return _moveInput; } }
        public Vector2 LookDelta { get { return _lookDelta; } }
        public bool RunHeld { get { return _runActive; } }
        public bool CrouchActive { get { return _crouchActive; } }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            ResetAllInputs();
        }

        private void HandleGameStateChanged(GameState state)
        {
            if (state != GameState.Playing)
            {
                ResetAllInputs();
            }
        }

        private void Update()
        {
            if (LevelManager.Instance != null && LevelManager.Instance.State != GameState.Playing)
            {
                _moveInput = Vector2.zero;
                _lookDelta = Vector2.zero;
                return;
            }

            // 1. Movement
            Vector2 move = joystick != null ? joystick.Value : Vector2.zero;
            if (enableKeyboardMouseFallback)
            {
                float kh = 0f;
                float kv = 0f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) kh -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) kh += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) kv -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) kv += 1f;
                if (Mathf.Abs(kh) > 0.01f || Mathf.Abs(kv) > 0.01f)
                {
                    move = new Vector2(kh, kv);
                    if (move.sqrMagnitude > 1f) move.Normalize();
                }
            }
            _moveInput = move;

            // 2. Camera look delta
            Vector2 look = touchLookArea != null ? touchLookArea.ConsumeDelta() : Vector2.zero;
            if (enableKeyboardMouseFallback && Input.GetMouseButton(1))
            {
                look.x += Input.GetAxis("Mouse X") * mouseLookScale;
                look.y += Input.GetAxis("Mouse Y") * mouseLookScale;
            }
            float sens = SaveSystem.Current.settings.lookSensitivity;
            if (SaveSystem.Current.settings.invertLookY)
            {
                look.y = -look.y;
            }
            _lookDelta = look * sens;

            // 3. Jump
            if (jumpButton != null && jumpButton.ConsumePress())
            {
                _jumpQueued = true;
            }
            if (enableKeyboardMouseFallback && Input.GetKeyDown(KeyCode.Space))
            {
                _jumpQueued = true;
            }

            // 4. Action
            if (actionButton != null && actionButton.ConsumePress())
            {
                _actionQueued = true;
            }
            if (enableKeyboardMouseFallback && Input.GetKeyDown(KeyCode.E))
            {
                _actionQueued = true;
            }

            // 5. Run (hold or toggle)
            bool toggleRun = SaveSystem.Current.settings.runToggleMode;
            if (toggleRun)
            {
                if (runButton != null && runButton.ConsumePress())
                {
                    _runToggled = !_runToggled;
                }
                if (enableKeyboardMouseFallback && Input.GetKeyDown(KeyCode.LeftShift))
                {
                    _runToggled = !_runToggled;
                }
                _runActive = _runToggled && _moveInput.sqrMagnitude > 0.04f;
            }
            else
            {
                bool held = (runButton != null && runButton.IsHeld)
                            || (enableKeyboardMouseFallback && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)));
                _runActive = held;
            }

            // 6. Crouch (tap toggle on mobile, C key toggle in editor)
            if (crouchButton != null && crouchButton.ConsumePress())
            {
                _crouchToggled = !_crouchToggled;
            }
            if (enableKeyboardMouseFallback && Input.GetKeyDown(KeyCode.C))
            {
                _crouchToggled = !_crouchToggled;
            }
            _crouchActive = _crouchToggled;
        }

        public bool ConsumeJumpPressed()
        {
            if (_jumpQueued)
            {
                _jumpQueued = false;
                return true;
            }
            return false;
        }

        public bool ConsumeActionPressed()
        {
            if (_actionQueued)
            {
                _actionQueued = false;
                return true;
            }
            return false;
        }

        public void ForceCancelCrouch()
        {
            _crouchToggled = false;
            _crouchActive = false;
        }

        public void ResetAllInputs()
        {
            _moveInput = Vector2.zero;
            _lookDelta = Vector2.zero;
            _jumpQueued = false;
            _actionQueued = false;
            _runActive = false;
            _runToggled = false;
            if (joystick != null) joystick.ResetJoystick();
            if (touchLookArea != null) touchLookArea.ResetLook();
            if (jumpButton != null) jumpButton.Clear();
            if (runButton != null) runButton.Clear();
            if (crouchButton != null) crouchButton.Clear();
            if (actionButton != null) actionButton.Clear();
        }

        public void WireControls(
            VirtualJoystick virtualJoystick,
            TouchLookArea lookArea,
            HoldButton jump,
            HoldButton run,
            HoldButton crouch,
            HoldButton action)
        {
            joystick = virtualJoystick;
            touchLookArea = lookArea;
            jumpButton = jump;
            runButton = run;
            crouchButton = crouch;
            actionButton = action;
        }
    }
}
