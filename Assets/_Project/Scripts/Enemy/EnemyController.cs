using System;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Pooled 2D enemy that chases the player using Unity 6 Rigidbody2D.linearVelocity,
    /// deals contact damage on collision, drops a pooled ExpGem on death, and returns to ObjectPooler.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class EnemyController : MonoBehaviour, IDamageable, IPoolable
    {
        [Header("Base Stats")]
        [Tooltip("Base HP before WaveSpawner difficulty scaling.")]
        [Min(1f)]
        [SerializeField] private float baseMaxHealth = 50f;

        [Tooltip("Base chase speed in world units per second.")]
        [Min(0.1f)]
        [SerializeField] private float baseMoveSpeed = 2.4f;

        [Tooltip("Damage dealt to the player on contact.")]
        [Min(0f)]
        [SerializeField] private float contactDamage = 10f;

        [Tooltip("Experience points granted by the dropped ExpGem.")]
        [Min(1)]
        [SerializeField] private int expDropValue = 10;

        [Header("Pooling")]
        [Tooltip("Pool tag for returning this enemy to ObjectPooler.")]
        [SerializeField] private string enemyPoolTag = "Enemy";

        [Tooltip("Pool tag for spawning an ExpGem on death.")]
        [SerializeField] private string expGemPoolTag = "ExpGem";

        [Header("Hit Feedback & Motion")]
        [Tooltip("Optional SpriteRenderer reference. Auto-resolved if left empty.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("Child visual Transform animated for waddle/squash without affecting physics collider.")]
        [SerializeField] private Transform visualTransform;

        [SerializeField] private Color hitFlashColor = Color.white;

        [Min(0f)]
        [SerializeField] private float hitFlashDuration = 0.08f;

        [SerializeField] private float waddleSpeed = 10f;
        [SerializeField] private float waddleTiltDegrees = 7f;
        [SerializeField] private float waddleSquashAmount = 0.07f;

        [Header("Sprite Frame Animation")]
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private float walkAnimFps = 7.5f;

        public static event Action<EnemyController> OnAnyEnemyKilled;

        private Rigidbody2D _rb;
        private Transform _target;
        private Color _originalColor = Color.white;
        private Vector3 _baseVisualScale = Vector3.one;
        private Vector3 _baseVisualLocalPos;

        private string _poolTag;
        private float _maxHealth;
        private float _currentHealth;
        private float _moveSpeed;
        private float _hitFlashTimer;
        private float _hitSquash;
        private float _animPhase;
        private float _shieldZapCooldown;
        private Vector2 _knockbackVelocity;
        private bool _isDead;

        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _maxHealth;
        public bool IsDead => _isDead;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.linearDamping = 0f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                _originalColor = spriteRenderer.color;
                if (visualTransform == null && spriteRenderer.transform != transform)
                {
                    visualTransform = spriteRenderer.transform;
                }
            }

            if (visualTransform != null)
            {
                _baseVisualScale = visualTransform.localScale;
                _baseVisualLocalPos = visualTransform.localPosition;
            }

            _animPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            _poolTag = enemyPoolTag;
            _maxHealth = baseMaxHealth;
            _currentHealth = baseMaxHealth;
            _moveSpeed = baseMoveSpeed;
        }

        public void OnSpawnFromPool()
        {
            _isDead = false;
            _maxHealth = baseMaxHealth;
            _currentHealth = baseMaxHealth;
            _moveSpeed = baseMoveSpeed;
            _poolTag = enemyPoolTag;
            _hitFlashTimer = 0f;
            _hitSquash = 0f;
            _shieldZapCooldown = 0f;
            _knockbackVelocity = Vector2.zero;
            _animPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            _rb.linearVelocity = Vector2.zero;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = _originalColor;
            }

            if (visualTransform != null)
            {
                visualTransform.localPosition = _baseVisualLocalPos;
                visualTransform.localScale = _baseVisualScale;
                visualTransform.localRotation = Quaternion.identity;
            }
        }

        public void OnReturnToPool()
        {
            _rb.linearVelocity = Vector2.zero;
            _isDead = false;
            _hitFlashTimer = 0f;
            _hitSquash = 0f;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = _originalColor;
            }

            if (visualTransform != null)
            {
                visualTransform.localPosition = _baseVisualLocalPos;
                visualTransform.localScale = _baseVisualScale;
                visualTransform.localRotation = Quaternion.identity;
            }
        }

        /// <summary>
        /// Configures target reference and wave difficulty multipliers immediately after spawning.
        /// </summary>
        public void Initialize(
            Transform target,
            float healthMultiplier = 1f,
            float speedMultiplier = 1f,
            string poolTagOverride = null)
        {
            _target = target;
            _maxHealth = baseMaxHealth * Mathf.Max(0.1f, healthMultiplier);
            _currentHealth = _maxHealth;
            _moveSpeed = baseMoveSpeed * Mathf.Max(0.1f, speedMultiplier);
            _poolTag = string.IsNullOrWhiteSpace(poolTagOverride) ? enemyPoolTag : poolTagOverride;
            _isDead = false;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f)
            {
                return;
            }

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f && spriteRenderer != null)
                {
                    spriteRenderer.color = _originalColor;
                }
            }

            if (_shieldZapCooldown > 0f)
            {
                _shieldZapCooldown -= Time.deltaTime;
            }

            if (spriteRenderer != null && _target != null)
            {
                float deltaX = _target.position.x - transform.position.x;
                if (deltaX < -0.05f)
                {
                    spriteRenderer.flipX = true;
                }
                else if (deltaX > 0.05f)
                {
                    spriteRenderer.flipX = false;
                }
            }

            if (spriteRenderer != null && walkFrames != null && walkFrames.Length > 0)
            {
                float speedScale = Mathf.Clamp(_moveSpeed / Mathf.Max(0.5f, baseMoveSpeed), 0.7f, 1.8f);
                int frameIdx = Mathf.FloorToInt((Time.time * walkAnimFps * speedScale) + _animPhase) % walkFrames.Length;
                if (frameIdx < 0) frameIdx += walkFrames.Length;
                if (walkFrames[frameIdx] != null)
                {
                    spriteRenderer.sprite = walkFrames[frameIdx];
                }
            }

            if (visualTransform != null)
            {
                _hitSquash = Mathf.MoveTowards(_hitSquash, 0f, Time.deltaTime * 2.2f);
                float wave = Mathf.Sin((Time.time * waddleSpeed) + _animPhase);
                float hop = Mathf.Abs(wave) * 0.06f;
                float sx = 1f + (wave * waddleSquashAmount) + _hitSquash;
                float sy = 1f - (wave * waddleSquashAmount) - (_hitSquash * 0.7f);
                visualTransform.localPosition = _baseVisualLocalPos + new Vector3(0f, hop, 0f);
                visualTransform.localScale = new Vector3(_baseVisualScale.x * sx, _baseVisualScale.y * sy, _baseVisualScale.z);
                visualTransform.localRotation = Quaternion.Euler(0f, 0f, wave * waddleTiltDegrees);
            }
        }

        private void FixedUpdate()
        {
            if (_isDead || _target == null || Time.timeScale <= 0f)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            if (_knockbackVelocity.sqrMagnitude > 0.04f)
            {
                _rb.linearVelocity = _knockbackVelocity;
                _knockbackVelocity = Vector2.MoveTowards(_knockbackVelocity, Vector2.zero, Time.fixedDeltaTime * 26f);
                return;
            }

            Vector2 toTarget = (Vector2)(_target.position - transform.position);
            if (toTarget.sqrMagnitude > 0.0001f)
            {
                _rb.linearVelocity = toTarget.normalized * _moveSpeed;
            }
            else
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        public void TakeDamage(float amount)
        {
            if (_isDead || amount <= 0f)
            {
                return;
            }

            _currentHealth -= amount;
            _hitSquash = 0.22f;

            if (spriteRenderer != null && hitFlashDuration > 0f)
            {
                spriteRenderer.color = hitFlashColor;
                _hitFlashTimer = hitFlashDuration;
            }

            VFXManager.Instance?.SpawnDamagePopup(transform.position, amount);

            if (_currentHealth <= 0f)
            {
                Die();
            }
            else
            {
                SoundManager.Instance?.PlayHit();
            }
        }

        private void Die()
        {
            _isDead = true;
            _rb.linearVelocity = Vector2.zero;

            VFXManager.Instance?.PlayEnemyDeath(transform.position);
            SoundManager.Instance?.PlayEnemyDeath();

            SpawnExpGem();
            OnAnyEnemyKilled?.Invoke(this);

            if (ObjectPooler.Instance != null)
            {
                ObjectPooler.Instance.ReturnToPool(_poolTag, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void SpawnExpGem()
        {
            if (ObjectPooler.Instance == null || string.IsNullOrWhiteSpace(expGemPoolTag))
            {
                return;
            }

            if (!ObjectPooler.Instance.HasPool(expGemPoolTag))
            {
                return;
            }

            GameObject gemObj = ObjectPooler.Instance.SpawnFromPool(expGemPoolTag, transform.position, Quaternion.identity);
            if (gemObj != null && gemObj.TryGetComponent(out ExpGem gem))
            {
                gem.Initialize(expDropValue, expGemPoolTag);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryDamagePlayer(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TryDamagePlayer(collision.collider);
        }

        private void TryDamagePlayer(Collider2D other)
        {
            if (_isDead || other == null)
            {
                return;
            }

            if (other.TryGetComponent(out PlayerController player))
            {
                if (player.IsShielded)
                {
                    if (_shieldZapCooldown <= 0f)
                    {
                        _shieldZapCooldown = 0.25f;
                        Vector2 pushDir = ((Vector2)(transform.position - player.transform.position)).normalized;
                        if (pushDir.sqrMagnitude < 0.001f) pushDir = Vector2.right;
                        _knockbackVelocity = pushDir * 9.5f;

                        VFXManager.Instance?.PlayShieldBlock(transform.position);
                        SoundManager.Instance?.PlayShieldBlock();
                        TakeDamage(15f);
                    }
                    return;
                }

                player.TakeDamage(contactDamage);
            }
        }
    }
}
