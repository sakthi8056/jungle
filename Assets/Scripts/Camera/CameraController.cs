using UnityEngine;

namespace JungleQuest
{
    public class CameraController : MonoBehaviour
    {
        public static CameraController Instance { get; private set; }

        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0.18f, 1.48f, 0f);
        [SerializeField] private float crouchPivotOffsetY = 1.05f;

        [Header("Orbit & Distance")]
        [SerializeField] private float defaultDistance = 5.4f;
        [SerializeField] private float minDistance = 1.3f;
        [SerializeField] private float minPitch = -24f;
        [SerializeField] private float maxPitch = 62f;
        [SerializeField] private float initialYaw = 0f;
        [SerializeField] private float initialPitch = 16f;
        [SerializeField] private float positionSmoothTime = 0.08f;
        [SerializeField] private float rotationSmoothSpeed = 14f;

        [Header("Collision")]
        [SerializeField] private float collisionRadius = 0.28f;
        [SerializeField] private LayerMask collisionMask = ~0;

        [Header("Feel")]
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float sprintFov = 66f;
        [SerializeField] private float fovSmoothSpeed = 6f;

        private UnityEngine.Camera _cam;
        private PlayerController _player;
        private float _targetYaw;
        private float _targetPitch;
        private float _currentYaw;
        private float _currentPitch;
        private Vector3 _currentPivot;
        private Vector3 _pivotVel;
        private float _shakeIntensity;
        private float _shakeTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _cam = GetComponent<UnityEngine.Camera>();
            _targetYaw = initialYaw;
            _currentYaw = initialYaw;
            _targetPitch = initialPitch;
            _currentPitch = initialPitch;
        }

        private void Start()
        {
            if (target == null)
            {
                GameObject pObj = GameObject.FindGameObjectWithTag(GameConstants.TagPlayer);
                if (pObj != null) target = pObj.transform;
            }
            if (target != null)
            {
                _player = target.GetComponent<PlayerController>();
                _targetYaw = target.eulerAngles.y;
                _currentYaw = _targetYaw;
                _currentPivot = GetDesiredPivot();
                SnapBehindTarget();
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float dt = Time.deltaTime;
            if (LevelManager.Instance == null || LevelManager.Instance.State == GameState.Playing)
            {
                MobileInputController input = MobileInputController.Instance;
                if (input != null)
                {
                    Vector2 delta = input.LookDelta;
                    _targetYaw += delta.x;
                    _targetPitch = Mathf.Clamp(_targetPitch - delta.y, minPitch, maxPitch);
                }
            }

            float rotBlend = 1f - Mathf.Exp(-rotationSmoothSpeed * Mathf.Max(dt, Time.unscaledDeltaTime));
            _currentYaw = Mathf.LerpAngle(_currentYaw, _targetYaw, rotBlend);
            _currentPitch = Mathf.Lerp(_currentPitch, _targetPitch, rotBlend);

            Vector3 desiredPivot = GetDesiredPivot();
            _currentPivot = Vector3.SmoothDamp(_currentPivot, desiredPivot, ref _pivotVel, positionSmoothTime);

            Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            Vector3 desiredPos = _currentPivot - (rot * Vector3.forward) * defaultDistance;

            // SphereCast collision avoidance
            Vector3 toCam = desiredPos - _currentPivot;
            float dist = toCam.magnitude;
            if (dist > 0.05f)
            {
                RaycastHit hit;
                if (Physics.SphereCast(_currentPivot, collisionRadius, toCam / dist, out hit, dist, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    float safeDist = Mathf.Clamp(hit.distance - 0.12f, minDistance, defaultDistance);
                    desiredPos = _currentPivot + (toCam / dist) * safeDist;
                }
            }

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                Vector3 jitter = Random.insideUnitSphere * _shakeIntensity * Mathf.Clamp01(_shakeTimer * 4f);
                desiredPos += jitter;
            }

            transform.position = desiredPos;
            transform.rotation = rot;

            // Dynamic sprint FOV
            if (_cam != null && _player != null)
            {
                float targetFov = _player.IsRunning ? sprintFov : baseFov;
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, fovSmoothSpeed * dt);
            }
        }

        private Vector3 GetDesiredPivot()
        {
            float py = (_player != null && _player.IsCrouching) ? crouchPivotOffsetY : pivotOffset.y;
            Quaternion yawRot = Quaternion.Euler(0f, _currentYaw, 0f);
            return target.position + Vector3.up * py + yawRot * new Vector3(pivotOffset.x, 0f, 0f);
        }

        public void AddShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void SnapBehindTarget()
        {
            if (target == null) return;
            _targetYaw = target.eulerAngles.y;
            _currentYaw = _targetYaw;
            _currentPivot = GetDesiredPivot();
            _pivotVel = Vector3.zero;
            Quaternion rot = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
            transform.position = _currentPivot - (rot * Vector3.forward) * defaultDistance;
            transform.rotation = rot;
        }

        public void SetTarget(Transform newTarget, LayerMask collideLayers)
        {
            target = newTarget;
            collisionMask = collideLayers;
            if (target != null)
            {
                _player = target.GetComponent<PlayerController>();
                SnapBehindTarget();
            }
        }
    }
}
