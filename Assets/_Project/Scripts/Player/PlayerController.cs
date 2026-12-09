using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ArenaSurvival
{
    /// <summary>
    /// Top-down 2D player movement controller using Unity 6 Rigidbody2D.linearVelocity
    /// plus health management hooks ready for Enemy collision, Upgrades, and HUD binding.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour, IDamageable
    {
        [Header("Movement")]
        [Tooltip("Base movement speed in world units per second.")]
        [SerializeField] private float moveSpeed = 5f;

        [Tooltip("Flip the SpriteRenderer horizontally based on X movement direction.")]
        [SerializeField] private bool flipSpriteOnHorizontalMove = true;

        [Tooltip("Optional SpriteRenderer reference. Auto-resolved on this object or its children if left empty.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Health")]
        [Tooltip("Maximum player HP.")]
        [SerializeField] private float maxHealth = 100f;

        [Tooltip("Brief invincibility window (seconds) after taking damage to prevent instant multi-hit death.")]
        [Min(0f)]
        [SerializeField] private float invincibilityDuration = 0.25f;

        private Rigidbody2D _rb;
        private Vector2 _moveInput;
        private Vector2 _lastMoveDirection = Vector2.right;
        private float _currentHealth;
        private float _invincibilityTimer;
        private float _shieldTimer;
        private float _shieldMaxDuration = 6f;
        private bool _isDead;

        public float MoveSpeed => moveSpeed;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => _isDead;
        public bool IsShielded => _shieldTimer > 0f;
        public float ShieldRemaining => _shieldTimer;
        public float ShieldMaxDuration => _shieldMaxDuration;
        public Vector2 LastMoveDirection => _lastMoveDirection;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, float> OnShieldChanged;
        public event Action OnPlayerDied;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            _currentHealth = maxHealth;
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        private void Update()
        {
            if (_invincibilityTimer > 0f)
            {
                _invincibilityTimer -= Time.deltaTime;
            }

            if (_shieldTimer > 0f && Time.timeScale > 0f)
            {
                _shieldTimer = Mathf.Max(0f, _shieldTimer - Time.deltaTime);
                OnShieldChanged?.Invoke(_shieldTimer, _shieldMaxDuration);
            }

            if (_isDead || Time.timeScale <= 0f)
            {
                _moveInput = Vector2.zero;
                return;
            }

            Vector2 rawInput = ReadMoveInput();
            _moveInput = Vector2.ClampMagnitude(rawInput, 1f);

            if (_moveInput.sqrMagnitude > 0.001f)
            {
                _lastMoveDirection = _moveInput.normalized;
            }

            UpdateVisualFacing();
        }

        private void FixedUpdate()
        {
            _rb.linearVelocity = _isDead ? Vector2.zero : _moveInput * moveSpeed;
        }

        private Vector2 ReadMoveInput()
        {
            Vector2 input = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null)
            {
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
            }

            if (input.sqrMagnitude < 0.001f && Gamepad.current != null)
            {
                Vector2 stick = Gamepad.current.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                {
                    input = stick;
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif

            // Parallel Mouse-Drag / Touch Virtual Joystick (Survivor.io one-hand feel!)
            if (input.sqrMagnitude < 0.001f)
            {
                Vector2 joy = VirtualJoystick.ActiveDirection;
                if (joy.sqrMagnitude > 0.001f)
                {
                    input = joy;
                }
            }

            return input;
        }

        private void UpdateVisualFacing()
        {
            if (!flipSpriteOnHorizontalMove || spriteRenderer == null)
            {
                return;
            }

            if (_moveInput.x < -0.01f)
            {
                spriteRenderer.flipX = true;
            }
            else if (_moveInput.x > 0.01f)
            {
                spriteRenderer.flipX = false;
            }
        }

        /// <summary>
        /// Activates or refreshes the protective energy shield for the given duration (seconds).
        /// </summary>
        public void ActivateShield(float duration)
        {
            if (_isDead || duration <= 0f)
            {
                return;
            }

            _shieldMaxDuration = Mathf.Max(_shieldMaxDuration, duration);
            _shieldTimer = Mathf.Max(_shieldTimer, duration);
            OnShieldChanged?.Invoke(_shieldTimer, _shieldMaxDuration);
        }

        /// <summary>
        /// Applies damage to the player while respecting active Shield protection and post-hit invincibility frames.
        /// </summary>
        public void TakeDamage(float amount)
        {
            if (_isDead || amount <= 0f || _invincibilityTimer > 0f)
            {
                return;
            }

            if (_shieldTimer > 0f)
            {
                return;
            }

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            _invincibilityTimer = invincibilityDuration;
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);

            if (_currentHealth <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            _isDead = true;
            _moveInput = Vector2.zero;
            _rb.linearVelocity = Vector2.zero;
            OnPlayerDied?.Invoke();
        }

        /// <summary>
        /// Restores player health up to maxHealth.
        /// </summary>
        public void Heal(float amount)
        {
            if (_isDead || amount <= 0f)
            {
                return;
            }

            _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        /// <summary>
        /// Upgrade hook: adds flat movement speed.
        /// </summary>
        public void AddMoveSpeed(float amount)
        {
            moveSpeed = Mathf.Max(0.5f, moveSpeed + amount);
        }

        /// <summary>
        /// Upgrade hook: scales movement speed by a multiplier (e.g., 1.15f for +15%).
        /// </summary>
        public void MultiplyMoveSpeed(float multiplier)
        {
            if (multiplier <= 0f) return;
            moveSpeed = Mathf.Max(0.5f, moveSpeed * multiplier);
        }

        /// <summary>
        /// Upgrade hook: increases maximum health and optionally heals by the gained amount.
        /// </summary>
        public void IncreaseMaxHealth(float amount, bool healAddedAmount = true)
        {
            if (amount <= 0f) return;

            maxHealth += amount;
            if (healAddedAmount && !_isDead)
            {
                _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
            }

            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }
    }
}
