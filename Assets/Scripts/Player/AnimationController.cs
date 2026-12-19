using UnityEngine;

namespace JungleQuest
{
    public class AnimationController : MonoBehaviour
    {
        [Header("Animator (Optional — auto-falls back to procedural rig)")]
        [SerializeField] private Animator animator;
        [SerializeField] private bool alwaysRunProceduralWhenNoController = true;

        [Header("Aarav Articulated Rig Bones")]
        [SerializeField] private Transform hips;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftUpperArm;
        [SerializeField] private Transform leftForearm;
        [SerializeField] private Transform rightUpperArm;
        [SerializeField] private Transform rightForearm;
        [SerializeField] private Transform leftThigh;
        [SerializeField] private Transform leftShin;
        [SerializeField] private Transform rightThigh;
        [SerializeField] private Transform rightShin;

        private readonly int _hashSpeed = Animator.StringToHash(GameConstants.AnimSpeed);
        private readonly int _hashGrounded = Animator.StringToHash(GameConstants.AnimIsGrounded);
        private readonly int _hashRunning = Animator.StringToHash(GameConstants.AnimIsRunning);
        private readonly int _hashCrouching = Animator.StringToHash(GameConstants.AnimIsCrouching);
        private readonly int _hashClimbing = Animator.StringToHash(GameConstants.AnimIsClimbing);
        private readonly int _hashFalling = Animator.StringToHash(GameConstants.AnimIsFalling);
        private readonly int _hashJump = Animator.StringToHash(GameConstants.AnimJump);
        private readonly int _hashCollect = Animator.StringToHash(GameConstants.AnimCollect);

        private PlayerAnimState _state = PlayerAnimState.Idle;
        private float _cyclePhase;
        private float _collectTimer;
        private float _stepAccum;
        private float _defaultHipsY = 0.96f;
        private bool _isWoodSurface;

        public PlayerAnimState CurrentState { get { return _state; } }

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            if (hips != null)
            {
                _defaultHipsY = hips.localPosition.y;
            }
        }

        public void SetSurfaceIsWood(bool isWood)
        {
            _isWoodSurface = isWood;
        }

        public void TriggerJump()
        {
            if (HasActiveController())
            {
                animator.SetTrigger(_hashJump);
            }
            _state = PlayerAnimState.Jumping;
        }

        public void TriggerCollect()
        {
            _collectTimer = 0.58f;
            if (HasActiveController())
            {
                animator.SetTrigger(_hashCollect);
            }
            _state = PlayerAnimState.Collecting;
        }

        public void UpdateAnimation(
            float horizontalSpeed,
            float verticalVelocity,
            bool isGrounded,
            bool isRunning,
            bool isCrouching,
            bool isClimbing,
            float climbVerticalSpeed,
            float dt)
        {
            if (_collectTimer > 0f)
            {
                _collectTimer -= dt;
            }

            bool isFalling = !isGrounded && !isClimbing && verticalVelocity < -1.5f;

            // Resolve canonical 8-state enum
            if (_collectTimer > 0f && isGrounded)
            {
                _state = PlayerAnimState.Collecting;
            }
            else if (isClimbing)
            {
                _state = PlayerAnimState.Climbing;
            }
            else if (!isGrounded)
            {
                _state = isFalling ? PlayerAnimState.Falling : PlayerAnimState.Jumping;
            }
            else if (isCrouching)
            {
                _state = PlayerAnimState.Crouching;
            }
            else if (horizontalSpeed > 4.8f && isRunning)
            {
                _state = PlayerAnimState.Running;
            }
            else if (horizontalSpeed > 0.25f)
            {
                _state = PlayerAnimState.Walking;
            }
            else
            {
                _state = PlayerAnimState.Idle;
            }

            if (HasActiveController())
            {
                animator.SetFloat(_hashSpeed, horizontalSpeed);
                animator.SetBool(_hashGrounded, isGrounded);
                animator.SetBool(_hashRunning, isRunning);
                animator.SetBool(_hashCrouching, isCrouching);
                animator.SetBool(_hashClimbing, isClimbing);
                animator.SetBool(_hashFalling, isFalling);
            }

            if (alwaysRunProceduralWhenNoController && !HasActiveController())
            {
                ApplyProceduralPose(horizontalSpeed, isCrouching, isClimbing, climbVerticalSpeed, dt);
            }

            UpdateFootsteps(horizontalSpeed, isGrounded, isRunning, isCrouching, isClimbing, climbVerticalSpeed, dt);
        }

        private void UpdateFootsteps(float speed, bool grounded, bool running, bool crouching, bool climbing, float climbVel, float dt)
        {
            if (AudioManager.Instance == null) return;

            if (climbing && Mathf.Abs(climbVel) > 0.2f)
            {
                _stepAccum += dt;
                if (_stepAccum >= 0.42f)
                {
                    _stepAccum = 0f;
                    AudioManager.Instance.PlaySfx("ClimbGrab", 0.45f, 0.12f);
                }
                return;
            }

            if (grounded && speed > 0.5f)
            {
                float interval = running ? 0.28f : (crouching ? 0.52f : 0.40f);
                _stepAccum += dt;
                if (_stepAccum >= interval)
                {
                    _stepAccum = 0f;
                    AudioManager.Instance.PlayFootstep(_isWoodSurface);
                }
            }
            else
            {
                _stepAccum = 0.22f;
            }
        }

        private void ApplyProceduralPose(float speed, bool crouching, bool climbing, float climbVel, float dt)
        {
            if (hips == null) return;

            float blend = Mathf.Clamp01(dt * 12f);
            float hipsTargetY = _defaultHipsY;
            Vector3 torsoRot = Vector3.zero;
            Vector3 headRot = Vector3.zero;
            Vector3 lArm = Vector3.zero;
            Vector3 lFore = Vector3.zero;
            Vector3 rArm = Vector3.zero;
            Vector3 rFore = Vector3.zero;
            Vector3 lThigh = Vector3.zero;
            Vector3 lShin = Vector3.zero;
            Vector3 rThigh = Vector3.zero;
            Vector3 rShin = Vector3.zero;

            if (_state == PlayerAnimState.Idle)
            {
                _cyclePhase += dt * 1.9f;
                float breathe = Mathf.Sin(_cyclePhase);
                hipsTargetY = _defaultHipsY + breathe * 0.012f;
                torsoRot = new Vector3(breathe * 1.8f, 0f, 0f);
                lArm = new Vector3(4f, 0f, 6f);
                rArm = new Vector3(4f, 0f, -6f);
                lFore = new Vector3(-12f, 0f, 0f);
                rFore = new Vector3(-12f, 0f, 0f);
            }
            else if (_state == PlayerAnimState.Walking || _state == PlayerAnimState.Running)
            {
                bool run = _state == PlayerAnimState.Running;
                _cyclePhase += dt * (run ? 11.2f : 6.8f);
                float s = Mathf.Sin(_cyclePhase);
                float c = Mathf.Cos(_cyclePhase);
                float amp = run ? 46f : 28f;
                hipsTargetY = _defaultHipsY + Mathf.Abs(s) * (run ? 0.06f : 0.03f) - (run ? 0.04f : 0f);
                torsoRot = new Vector3(run ? 14f : 5f, -s * (run ? 8f : 4f), 0f);
                headRot = new Vector3(run ? -8f : -2f, s * 3f, 0f);

                lThigh = new Vector3(s * amp, 0f, 0f);
                rThigh = new Vector3(-s * amp, 0f, 0f);
                lShin = new Vector3(Mathf.Max(0f, -c) * (run ? 62f : 32f), 0f, 0f);
                rShin = new Vector3(Mathf.Max(0f, c) * (run ? 62f : 32f), 0f, 0f);

                lArm = new Vector3(-s * amp * 0.9f, 0f, 8f);
                rArm = new Vector3(s * amp * 0.9f, 0f, -8f);
                lFore = new Vector3(run ? -68f : -26f, 0f, 0f);
                rFore = new Vector3(run ? -68f : -26f, 0f, 0f);
            }
            else if (_state == PlayerAnimState.Jumping)
            {
                hipsTargetY = _defaultHipsY + 0.04f;
                torsoRot = new Vector3(-6f, 0f, 0f);
                lArm = new Vector3(-110f, 0f, 22f);
                rArm = new Vector3(-92f, 0f, -22f);
                lFore = new Vector3(-35f, 0f, 0f);
                rFore = new Vector3(-40f, 0f, 0f);
                lThigh = new Vector3(-42f, 0f, 0f);
                lShin = new Vector3(58f, 0f, 0f);
                rThigh = new Vector3(24f, 0f, 0f);
                rShin = new Vector3(22f, 0f, 0f);
            }
            else if (_state == PlayerAnimState.Falling)
            {
                _cyclePhase += dt * 9f;
                float flail = Mathf.Sin(_cyclePhase) * 14f;
                torsoRot = new Vector3(10f, 0f, 0f);
                lArm = new Vector3(-128f + flail, 0f, 36f);
                rArm = new Vector3(-128f - flail, 0f, -36f);
                lFore = new Vector3(-25f, 0f, 0f);
                rFore = new Vector3(-25f, 0f, 0f);
                lThigh = new Vector3(-22f, 0f, 0f);
                rThigh = new Vector3(-10f, 0f, 0f);
                lShin = new Vector3(36f, 0f, 0f);
                rShin = new Vector3(24f, 0f, 0f);
            }
            else if (_state == PlayerAnimState.Crouching)
            {
                bool moving = speed > 0.25f;
                _cyclePhase += dt * (moving ? 5.2f : 1.8f);
                float s = moving ? Mathf.Sin(_cyclePhase) : 0f;
                hipsTargetY = _defaultHipsY - 0.34f;
                torsoRot = new Vector3(28f, -s * 4f, 0f);
                headRot = new Vector3(-20f, 0f, 0f);
                lThigh = new Vector3(-56f + s * 22f, 0f, 0f);
                rThigh = new Vector3(-56f - s * 22f, 0f, 0f);
                lShin = new Vector3(68f, 0f, 0f);
                rShin = new Vector3(68f, 0f, 0f);
                lArm = new Vector3(-26f - s * 16f, 0f, 10f);
                rArm = new Vector3(-26f + s * 16f, 0f, -10f);
                lFore = new Vector3(-42f, 0f, 0f);
                rFore = new Vector3(-42f, 0f, 0f);
            }
            else if (_state == PlayerAnimState.Collecting)
            {
                hipsTargetY = _defaultHipsY - 0.26f;
                torsoRot = new Vector3(36f, 0f, 0f);
                headRot = new Vector3(-16f, 0f, 0f);
                rArm = new Vector3(-68f, 0f, -8f);
                rFore = new Vector3(-22f, 0f, 0f);
                lArm = new Vector3(-18f, 0f, 16f);
                lThigh = new Vector3(-42f, 0f, 0f);
                rThigh = new Vector3(-36f, 0f, 0f);
                lShin = new Vector3(54f, 0f, 0f);
                rShin = new Vector3(46f, 0f, 0f);
            }
            else if (_state == PlayerAnimState.Climbing)
            {
                if (Mathf.Abs(climbVel) > 0.1f)
                {
                    _cyclePhase += dt * 7.5f * Mathf.Sign(climbVel);
                }
                float s = Mathf.Sin(_cyclePhase);
                torsoRot = new Vector3(8f, 0f, 0f);
                lArm = new Vector3(-135f + s * 28f, 0f, 16f);
                rArm = new Vector3(-135f - s * 28f, 0f, -16f);
                lFore = new Vector3(-40f, 0f, 0f);
                rFore = new Vector3(-40f, 0f, 0f);
                lThigh = new Vector3(-42f - s * 24f, 0f, 0f);
                rThigh = new Vector3(-42f + s * 24f, 0f, 0f);
                lShin = new Vector3(56f, 0f, 0f);
                rShin = new Vector3(56f, 0f, 0f);
            }

            Vector3 hp = hips.localPosition;
            hp.y = Mathf.Lerp(hp.y, hipsTargetY, blend);
            hips.localPosition = hp;

            LerpRot(torso, torsoRot, blend);
            LerpRot(head, headRot, blend);
            LerpRot(leftUpperArm, lArm, blend);
            LerpRot(leftForearm, lFore, blend);
            LerpRot(rightUpperArm, rArm, blend);
            LerpRot(rightForearm, rFore, blend);
            LerpRot(leftThigh, lThigh, blend);
            LerpRot(leftShin, lShin, blend);
            LerpRot(rightThigh, rThigh, blend);
            LerpRot(rightShin, rShin, blend);
        }

        private void LerpRot(Transform t, Vector3 euler, float blend)
        {
            if (t == null) return;
            t.localRotation = Quaternion.Slerp(t.localRotation, Quaternion.Euler(euler), blend);
        }

        private bool HasActiveController()
        {
            return animator != null && animator.runtimeAnimatorController != null;
        }

        public void BindBones(
            Animator anim,
            Transform bHips, Transform bTorso, Transform bHead,
            Transform bLUArm, Transform bLFore, Transform bRUArm, Transform bRFore,
            Transform bLThigh, Transform bLShin, Transform bRThigh, Transform bRShin)
        {
            animator = anim;
            hips = bHips;
            torso = bTorso;
            head = bHead;
            leftUpperArm = bLUArm;
            leftForearm = bLFore;
            rightUpperArm = bRUArm;
            rightForearm = bRFore;
            leftThigh = bLThigh;
            leftShin = bLShin;
            rightThigh = bRThigh;
            rightShin = bRShin;
            if (hips != null)
            {
                _defaultHipsY = hips.localPosition.y;
            }
        }
    }
}
