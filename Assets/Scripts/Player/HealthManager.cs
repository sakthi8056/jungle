using UnityEngine;

namespace JungleQuest
{
    public class HealthManager : MonoBehaviour
    {
        public static HealthManager Instance { get; private set; }

        [Header("Health Settings")]
        [SerializeField] private float maxHealth = GameConstants.DefaultMaxHealth;
        [SerializeField] private float invincibilitySeconds = 0.85f;

        private float _currentHealth;
        private float _invincibleTimer;
        private bool _isDead;

        public float MaxHealth { get { return maxHealth; } }
        public float CurrentHealth { get { return _currentHealth; } }
        public bool IsDead { get { return _isDead; } }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _currentHealth = maxHealth;
            _isDead = false;
        }

        private void Start()
        {
            GameEvents.RaiseHealthChanged(_currentHealth, maxHealth);
        }

        private void Update()
        {
            if (_invincibleTimer > 0f)
            {
                _invincibleTimer -= Time.deltaTime;
            }
        }

        public void TakeDamage(float amount, Vector3 hitWorldPos, bool ignoreInvincibility = false)
        {
            if (_isDead || amount <= 0f) return;
            if (!ignoreInvincibility && _invincibleTimer > 0f) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            _invincibleTimer = invincibilitySeconds;

            GameEvents.RaiseHealthChanged(_currentHealth, maxHealth);
            GameEvents.RaiseDamageFlash(Mathf.Clamp01(0.45f + amount / 60f));

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx("PlayerHit", 0.85f, 0.06f);
            }
            if (PoolManager.Instance != null)
            {
                PoolManager.Instance.SpawnVfx(GameConstants.PoolHitSparks, hitWorldPos, 0.8f);
            }
            if (CameraController.Instance != null)
            {
                CameraController.Instance.AddShake(0.28f, 0.25f);
            }

            if (_currentHealth <= 0f)
            {
                _isDead = true;
                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.TriggerPlayerDied();
                }
            }
        }

        public void Heal(float amount, Vector3 worldPos)
        {
            if (_isDead || amount <= 0f) return;
            float before = _currentHealth;
            _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
            if (_currentHealth > before)
            {
                GameEvents.RaiseHealthChanged(_currentHealth, maxHealth);
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx("HerbHeal", 0.85f, 0.04f);
                }
                if (PoolManager.Instance != null)
                {
                    PoolManager.Instance.SpawnVfx(GameConstants.PoolHealGlow, worldPos, 1.1f);
                }
                GameEvents.RaiseNotificationToast("Health +" + Mathf.RoundToInt(_currentHealth - before));
            }
        }

        public void RestoreFullHealth()
        {
            _isDead = false;
            _invincibleTimer = 0.5f;
            _currentHealth = maxHealth;
            GameEvents.RaiseHealthChanged(_currentHealth, maxHealth);
        }

        public void SetHealth(float value)
        {
            _currentHealth = Mathf.Clamp(value, 1f, maxHealth);
            _isDead = false;
            GameEvents.RaiseHealthChanged(_currentHealth, maxHealth);
        }
    }
}
