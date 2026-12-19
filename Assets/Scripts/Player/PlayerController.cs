using UnityEngine;

namespace JungleQuest
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement Tuning")]
        [SerializeField] private float walkSpeed = 4.2f;
        [SerializeField] private float runSpeed = 7.6f;
        [SerializeField] private float crouchSpeed = 2.2f;
        [SerializeField] private float climbSpeed = 3.2f;
        [SerializeField] private float turnSmoothSpeed = 12f;
        [SerializeField] private float acceleration = 14f;

        [Header("Jump & Physics")]
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float jumpHeight = 1.65f;
        [SerializeField] private float coyoteTime = 0.14f;
        [SerializeField] private float jumpBufferTime = 0.14f;
        [SerializeField] private float groundCheckRadius = 0.28f;
        [SerializeField] private LayerMask groundLayers = ~0;

        [Header("Crouch Dimensions")]
        [SerializeField] private float standingHeight = 1.78f;
        [SerializeField] private float standingCenterY = 0.89f;
        [SerializeField] private float crouchHeight = 1.05f;
        [SerializeField] private float crouchCenterY = 0.525f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float sprintDrainRate = 18f;
        [SerializeField] private float staminaRegenRate = 24f;

        [Header("References")]
        [SerializeField] private AnimationController animationController;
        [SerializeField] private Transform cameraTransform;

        private CharacterController _cc;
        private Vector3 _velocity;
        private Vector3 _horizVelocity;
        private bool _isGrounded;
        private bool _wasGrounded;
        private bool _isCrouching;
        private bool _isRunning;
        private bool _isClimbing;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _peakFallSpeed;
        private float _stamina;
        private float _interactCooldown;

        private ClimbableSurface _nearbyClimb;
        private ClimbableSurface _activeClimb;
        private Interactable _nearbyInteractable;
        private MovingPlatform _activePlatform;
        private Vector3 _lastPlatformPos;
        private Vector3 _spawnPosition;

        public bool IsCrouching { get { return _isCrouching; } }
        public bool IsRunning { get { return _isRunning; } }
        public bool IsClimbing { get { return _isClimbing; } }
        public bool IsGrounded { get { return _isGrounded; } }
        public float Stamina { get { return _stamina; } }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (animationController == null)
            {
                animationController = GetComponent<AnimationController>();
            }
            _stamina = maxStamina;
            _spawnPosition = transform.position;
        }

        private void Start()
        {
            if (cameraTransform == null && UnityEngine.Camera.main != null)
            {
                cameraTransform = UnityEngine.Camera.main.transform;
            }

            if (LevelManager.Instance != null)
            {
                Vector3 savedPos;
                string savedId;
                if (SaveSystem.TryGetCheckpoint(LevelManager.Instance.CurrentZoneIndex, out savedPos, out savedId))
                {
                    TeleportTo(savedPos);
                    if (HealthManager.Instance != null)
                    {
                        HealthManager.Instance.SetHealth(SaveSystem.Current.savedHealth);
                    }
                    GameEvents.RaiseNotificationToast("Resumed from Checkpoint");
                }
            }

            GameEvents.RaiseStaminaChanged(_stamina, maxStamina);
            GameEvents.RaiseInteractionPromptChanged("", false);
        }

        private void Update()
        {
            if (LevelManager.Instance != null && LevelManager.Instance.State != GameState.Playing)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (_interactCooldown > 0f) _interactCooldown -= dt;

            if (cameraTransform == null && UnityEngine.Camera.main != null)
            {
                cameraTransform = UnityEngine.Camera.main.transform;
            }

            // Follow moving platform delta before player movement
            ApplyMovingPlatformCarry();

            MobileInputController input = MobileInputController.Instance;
            Vector2 moveInput = input != null ? input.MoveInput : Vector2.zero;
            bool jumpPressed = input != null && input.ConsumeJumpPressed();
            bool actionPressed = input != null && input.ConsumeActionPressed();
            bool runWant = input != null && input.RunHeld;
            bool crouchWant = input != null && input.CrouchActive;

            if (actionPressed && _interactCooldown <= 0f)
            {
                HandleActionPressed();
            }

            if (_isClimbing)
            {
                UpdateClimbing(moveInput, jumpPressed, dt);
                return;
            }

            UpdateGroundState(dt);
            UpdateCrouchState(crouchWant);

            if (jumpPressed)
            {
                _jumpBufferTimer = jumpBufferTime;
            }
            else if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer -= dt;
            }

            // Compute camera-relative movement direction
            Vector3 desiredDir = Vector3.zero;
            if (moveInput.sqrMagnitude > 0.001f)
            {
                Vector3 camFwd = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
                Vector3 camRight = cameraTransform != null ? cameraTransform.right : Vector3.right;
                camFwd.y = 0f;
                camRight.y = 0f;
                camFwd.Normalize();
                camRight.Normalize();
                desiredDir = (camFwd * moveInput.y + camRight * moveInput.x);
                if (desiredDir.sqrMagnitude > 1f) desiredDir.Normalize();
            }

            // Sprint + stamina
            bool canSprint = runWant && !_isCrouching && desiredDir.sqrMagnitude > 0.05f && _stamina > 2f;
            _isRunning = canSprint;
            if (_isRunning)
            {
                _stamina = Mathf.Max(0f, _stamina - sprintDrainRate * dt);
                GameEvents.RaiseStaminaChanged(_stamina, maxStamina);
            }
            else if (_stamina < maxStamina)
            {
                _stamina = Mathf.Min(maxStamina, _stamina + staminaRegenRate * dt);
                GameEvents.RaiseStaminaChanged(_stamina, maxStamina);
            }

            float targetSpeed = _isCrouching ? crouchSpeed : (_isRunning ? runSpeed : walkSpeed);
            Vector3 targetHoriz = desiredDir * targetSpeed * Mathf.Clamp01(moveInput.magnitude);
            _horizVelocity = Vector3.MoveTowards(_horizVelocity, targetHoriz, acceleration * dt);

            if (desiredDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSmoothSpeed * dt);
            }

            // Jump execution (coyote + buffer)
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                if (_isCrouching && CanStandUp())
                {
                    if (input != null) input.ForceCancelCrouch();
                    ApplyCrouchCollider(false);
                }

                if (!_isCrouching)
                {
                    _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    _isGrounded = false;
                    _coyoteTimer = 0f;
                    _jumpBufferTimer = 0f;
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySfx("Jump", 0.55f, 0.08f);
                    }
                    if (PoolManager.Instance != null)
                    {
                        PoolManager.Instance.SpawnVfx(GameConstants.PoolDustPuff, transform.position, 0.7f);
                    }
                    if (animationController != null)
                    {
                        animationController.TriggerJump();
                    }
                }
            }

            // Gravity
            _velocity.y += gravity * dt;
            if (_velocity.y < -32f) _velocity.y = -32f;
            if (!_isGrounded && _velocity.y < -_peakFallSpeed)
            {
                _peakFallSpeed = -_velocity.y;
            }

            Vector3 totalMove = _horizVelocity + new Vector3(0f, _velocity.y, 0f);
            _cc.Move(totalMove * dt);

            // Safety void / pit fall check
            if (transform.position.y < GameConstants.FallDeathY)
            {
                HandlePitFall();
            }

            // Update animation controller
            if (animationController != null)
            {
                animationController.UpdateAnimation(
                    new Vector2(_horizVelocity.x, _horizVelocity.z).magnitude,
                    _velocity.y,
                    _isGrounded,
                    _isRunning,
                    _isCrouching,
                    false,
                    0f,
                    dt
                );
            }
        }

        private void UpdateGroundState(float dt)
        {
            _wasGrounded = _isGrounded;
            Vector3 probePos = transform.position + Vector3.up * (groundCheckRadius + 0.05f);
            bool sphereGround = Physics.CheckSphere(probePos, groundCheckRadius, groundLayers, QueryTriggerInteraction.Ignore);
            _isGrounded = _cc.isGrounded || (sphereGround && _velocity.y <= 0.1f);

            if (_isGrounded)
            {
                if (!_wasGrounded)
                {
                    if (_peakFallSpeed > 3.5f && AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySfx("Land", 0.5f, 0.08f);
                    }
                    if (_peakFallSpeed > GameConstants.FallDamageThreshold + 6f && HealthManager.Instance != null)
                    {
                        float dmg = Mathf.Round((_peakFallSpeed - (GameConstants.FallDamageThreshold + 4f)) * 4.0f);
                        HealthManager.Instance.TakeDamage(Mathf.Min(35f, dmg), transform.position);
                    }
                    if (_peakFallSpeed > 5.0f && PoolManager.Instance != null)
                    {
                        PoolManager.Instance.SpawnVfx(GameConstants.PoolDustPuff, transform.position, 0.7f);
                    }
                    _peakFallSpeed = 0f;
                }

                if (_velocity.y < -2f)
                {
                    _velocity.y = -2f;
                }
                _coyoteTimer = coyoteTime;

                // Surface check for footsteps (wood bridge vs dirt)
                RaycastHit hit;
                if (Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out hit, 0.85f, groundLayers, QueryTriggerInteraction.Ignore))
                {
                    if (animationController != null)
                    {
                        bool isWood = hit.collider.name.IndexOf("Bridge", System.StringComparison.OrdinalIgnoreCase) >= 0
                                      || hit.collider.name.IndexOf("Raft", System.StringComparison.OrdinalIgnoreCase) >= 0
                                      || hit.collider.name.IndexOf("Plank", System.StringComparison.OrdinalIgnoreCase) >= 0;
                        animationController.SetSurfaceIsWood(isWood);
                    }
                }
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
                _activePlatform = null;
            }
        }

        private void UpdateCrouchState(bool crouchWant)
        {
            if (crouchWant && !_isCrouching)
            {
                ApplyCrouchCollider(true);
            }
            else if (!crouchWant && _isCrouching && CanStandUp())
            {
                ApplyCrouchCollider(false);
            }
        }

        private void ApplyCrouchCollider(bool crouch)
        {
            _isCrouching = crouch;
            _cc.height = crouch ? crouchHeight : standingHeight;
            _cc.center = new Vector3(0f, crouch ? crouchCenterY : standingCenterY, 0f);
        }

        private bool CanStandUp()
        {
            Vector3 start = transform.position + Vector3.up * (crouchHeight - 0.1f);
            float checkDist = standingHeight - crouchHeight + 0.08f;
            RaycastHit ceilingHit;
            return !Physics.SphereCast(start, 0.24f, Vector3.up, out ceilingHit, checkDist, groundLayers, QueryTriggerInteraction.Ignore);
        }

        private void HandleActionPressed()
        {
            if (_isClimbing)
            {
                ExitClimb(false);
                return;
            }

            if (_nearbyInteractable != null && _nearbyInteractable.CanInteract())
            {
                _interactCooldown = 0.4f;
                if (animationController != null)
                {
                    animationController.TriggerCollect();
                }
                _nearbyInteractable.Interact(this);
                RefreshPrompt();
                return;
            }

            if (_nearbyClimb != null)
            {
                EnterClimb(_nearbyClimb);
            }
        }

        private void EnterClimb(ClimbableSurface surface)
        {
            _isClimbing = true;
            _activeClimb = surface;
            _velocity = Vector3.zero;
            _horizVelocity = Vector3.zero;
            _peakFallSpeed = 0f;
            ApplyCrouchCollider(false);
            if (MobileInputController.Instance != null)
            {
                MobileInputController.Instance.ForceCancelCrouch();
            }

            Vector3 snap = surface.GetAttachPosition(transform.position);
            _cc.enabled = false;
            transform.position = snap;
            transform.rotation = Quaternion.LookRotation(-surface.ClimbNormal, Vector3.up);
            _cc.enabled = true;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("ClimbGrab", 0.65f, 0.05f);
            }
            GameEvents.RaiseInteractionPromptChanged("DROP", true);
        }

        private void UpdateClimbing(Vector2 moveInput, bool jumpPressed, float dt)
        {
            if (_activeClimb == null)
            {
                ExitClimb(false);
                return;
            }

            if (jumpPressed)
            {
                ExitClimb(false);
                _velocity.y = Mathf.Sqrt(jumpHeight * 1.15f * -2f * gravity);
                _horizVelocity = _activeClimb.ClimbNormal * 3.8f;
                if (animationController != null) animationController.TriggerJump();
                return;
            }

            float vSpeed = moveInput.y * climbSpeed;
            Vector3 moveDelta = Vector3.up * vSpeed * dt;
            _cc.Move(moveDelta);

            if (transform.position.y >= _activeClimb.TopY - 0.15f && moveInput.y > 0.1f)
            {
                ExitClimb(true);
                return;
            }

            if (transform.position.y <= _activeClimb.BottomY + 0.05f && moveInput.y < -0.2f)
            {
                ExitClimb(false);
                return;
            }

            if (animationController != null)
            {
                animationController.UpdateAnimation(0f, 0f, false, false, false, true, vSpeed, dt);
            }
        }

        private void ExitClimb(bool vaultTop)
        {
            ClimbableSurface climbed = _activeClimb;
            _isClimbing = false;
            _activeClimb = null;

            if (vaultTop && climbed != null)
            {
                Vector3 topPos = climbed.GetTopExitPosition(transform.position);
                TeleportTo(topPos);
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx("Land", 0.45f, 0.06f);
                }
            }
            RefreshPrompt();
        }

        private void ApplyMovingPlatformCarry()
        {
            if (_activePlatform != null && _isGrounded)
            {
                Vector3 delta = _activePlatform.transform.position - _lastPlatformPos;
                _lastPlatformPos = _activePlatform.transform.position;
                if (delta.sqrMagnitude > 0.000001f && delta.sqrMagnitude < 4f)
                {
                    _cc.Move(delta);
                }
            }
        }

        private void HandlePitFall()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("Splash", 0.7f, 0.05f);
            }
            if (PoolManager.Instance != null)
            {
                PoolManager.Instance.SpawnVfx(GameConstants.PoolWaterSplash, transform.position, 1.0f);
            }

            if (HealthManager.Instance != null)
            {
                HealthManager.Instance.TakeDamage(20f, transform.position, true);
                if (HealthManager.Instance.IsDead) return;
            }

            Vector3 cpPos;
            string cpId;
            if (LevelManager.Instance != null && SaveSystem.TryGetCheckpoint(LevelManager.Instance.CurrentZoneIndex, out cpPos, out cpId))
            {
                TeleportTo(cpPos);
            }
            else
            {
                TeleportTo(_spawnPosition);
            }
            GameEvents.RaiseNotificationToast("Returned to safety");
        }

        public void TeleportTo(Vector3 worldPosition)
        {
            _isClimbing = false;
            _activeClimb = null;
            _activePlatform = null;
            _velocity = Vector3.zero;
            _horizVelocity = Vector3.zero;
            _peakFallSpeed = 0f;
            _cc.enabled = false;
            transform.position = worldPosition + Vector3.up * 0.12f;
            _cc.enabled = true;
            if (CameraController.Instance != null)
            {
                CameraController.Instance.SnapBehindTarget();
            }
        }

        public void PlayCollectFeedback()
        {
            if (animationController != null)
            {
                animationController.TriggerCollect();
            }
        }

        public void RegisterClimbable(ClimbableSurface surface)
        {
            _nearbyClimb = surface;
            RefreshPrompt();
        }

        public void UnregisterClimbable(ClimbableSurface surface)
        {
            if (_nearbyClimb == surface)
            {
                _nearbyClimb = null;
                RefreshPrompt();
            }
        }

        public void RegisterInteractable(Interactable target)
        {
            _nearbyInteractable = target;
            RefreshPrompt();
        }

        public void UnregisterInteractable(Interactable target)
        {
            if (_nearbyInteractable == target)
            {
                _nearbyInteractable = null;
                RefreshPrompt();
            }
        }

        private void RefreshPrompt()
        {
            if (_isClimbing)
            {
                GameEvents.RaiseInteractionPromptChanged("DROP", true);
            }
            else if (_nearbyInteractable != null && _nearbyInteractable.CanInteract())
            {
                GameEvents.RaiseInteractionPromptChanged(_nearbyInteractable.PromptLabel, false);
            }
            else if (_nearbyClimb != null)
            {
                GameEvents.RaiseInteractionPromptChanged("CLIMB", true);
            }
            else
            {
                GameEvents.RaiseInteractionPromptChanged("", false);
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            MovingPlatform plat = hit.collider.GetComponentInParent<MovingPlatform>();
            if (plat != null && hit.moveDirection.y < -0.3f)
            {
                if (_activePlatform != plat)
                {
                    _activePlatform = plat;
                    _lastPlatformPos = plat.transform.position;
                }
            }
        }

        public void BindReferences(AnimationController animCtrl, Transform camTransform)
        {
            animationController = animCtrl;
            cameraTransform = camTransform;
        }
    }
}
