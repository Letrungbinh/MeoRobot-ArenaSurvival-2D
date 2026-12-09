using System;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Stage 3 Final Boss — ZOMBIE TITAN.
    /// Features heavy chase movement, telegraphed Charge Dash, radial Toxic Orb Barrage,
    /// minion callouts, smooth visual squash/flash feedback, and dedicated Boss HP HUD events.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class BossController : MonoBehaviour, IDamageable
    {
        private enum BossState
        {
            Chase,
            ChargeTelegraph,
            Charging
        }

        [Header("Boss Identity & Core Stats")]
        [SerializeField] private string bossDisplayName = "VUA ZOMBIE TITAN";
        [SerializeField] private float maxHealth = 20000f;
        [SerializeField] private float chaseSpeed = 2.65f;
        [SerializeField] private float contactDamage = 20f;

        [Header("Charge Attack")]
        [SerializeField] private float chargeCooldown = 5.5f;
        [SerializeField] private float chargeTelegraphDuration = 0.85f;
        [SerializeField] private float chargeDuration = 0.65f;
        [SerializeField] private float chargeSpeed = 11.5f;

        [Header("Toxic Nova Barrage")]
        [SerializeField] private string enemyProjectilePoolTag = "EnemyProjectile";
        [SerializeField] private float barrageCooldown = 6.8f;
        [SerializeField] private int barrageOrbCount = 8;
        [SerializeField] private float barrageOrbSpeed = 6.2f;
        [SerializeField] private float barrageOrbDamage = 14f;

        [Header("Visual Feedback")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform visualTransform;
        [SerializeField] private Color hitFlashColor = Color.white;
        [SerializeField] private Color telegraphColor = new(1f, 0.30f, 0.25f, 1f);

        public static event Action<string, float, float> OnBossSpawned;
        public static event Action<float, float> OnBossHealthChanged;
        public static event Action OnBossDefeated;

        private Rigidbody2D _rb;
        private Transform _target;
        private Color _originalColor = Color.white;
        private Vector3 _baseVisualScale = Vector3.one;
        private Vector3 _baseVisualLocalPos;

        private BossState _state = BossState.Chase;
        private Vector2 _chargeDirection = Vector2.right;
        private float _currentHealth;
        private float _stateTimer;
        private float _chargeTimer;
        private float _barrageTimer;
        private float _hitFlashTimer;
        private float _hitSquash;
        private float _shieldZapCooldown;
        private bool _isDead;

        public string BossDisplayName => bossDisplayName;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => _isDead;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.linearDamping = 0f;
            _rb.mass = 40f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (visualTransform == null && spriteRenderer != null && spriteRenderer.transform != transform)
            {
                visualTransform = spriteRenderer.transform;
            }

            if (spriteRenderer != null) _originalColor = spriteRenderer.color;
            if (visualTransform != null)
            {
                _baseVisualScale = visualTransform.localScale;
                _baseVisualLocalPos = visualTransform.localPosition;
            }
        }

        public void Initialize(Transform target)
        {
            _target = target;
            _currentHealth = maxHealth;
            _isDead = false;
            _state = BossState.Chase;
            _chargeTimer = 3.2f;
            _barrageTimer = 4.8f;

            OnBossSpawned?.Invoke(bossDisplayName, _currentHealth, maxHealth);
            OnBossHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        private void Update()
        {
            if (_isDead || Time.timeScale <= 0f) return;

            float dt = Time.deltaTime;
            if (_shieldZapCooldown > 0f) _shieldZapCooldown -= dt;

            // Face player horizontally
            if (spriteRenderer != null && _target != null && _state != BossState.Charging)
            {
                float dx = _target.position.x - transform.position.x;
                if (dx < -0.1f) spriteRenderer.flipX = true;
                else if (dx > 0.1f) spriteRenderer.flipX = false;
            }

            // State machine for Charge Telegraph & Barrage
            switch (_state)
            {
                case BossState.Chase:
                    _chargeTimer -= dt;
                    _barrageTimer -= dt;

                    if (_barrageTimer <= 0f)
                    {
                        FireToxicBarrage();
                        _barrageTimer = barrageCooldown;
                    }

                    if (_chargeTimer <= 0f && _target != null)
                    {
                        Vector2 toPlayer = (Vector2)(_target.position - transform.position);
                        _chargeDirection = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : Vector2.right;
                        _state = BossState.ChargeTelegraph;
                        _stateTimer = chargeTelegraphDuration;
                        SoundManager.Instance?.PlayBossWarning();
                    }
                    break;

                case BossState.ChargeTelegraph:
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        _state = BossState.Charging;
                        _stateTimer = chargeDuration;
                        VFXManager.Instance?.PlayEnemyDeath(transform.position);
                        CameraShake.Instance?.Shake(0.14f, 0.22f);
                    }
                    break;

                case BossState.Charging:
                    _stateTimer -= dt;
                    if (_stateTimer <= 0f)
                    {
                        _state = BossState.Chase;
                        _chargeTimer = chargeCooldown;
                    }
                    break;
            }

            UpdateVisuals(dt);
        }

        private void UpdateVisuals(float dt)
        {
            if (visualTransform != null)
            {
                _hitSquash = Mathf.MoveTowards(_hitSquash, 0f, dt * 2.4f);
                if (_state == BossState.ChargeTelegraph)
                {
                    float tremble = Mathf.Sin(Time.time * 42f) * 0.08f;
                    visualTransform.localPosition = _baseVisualLocalPos + new Vector3(tremble * 0.8f, -0.06f, 0f);
                    visualTransform.localScale = new Vector3(_baseVisualScale.x * (1.16f + tremble), _baseVisualScale.y * (0.84f - tremble), _baseVisualScale.z);
                    visualTransform.localRotation = Quaternion.Euler(0f, 0f, tremble * 65f);
                }
                else
                {
                    bool charging = _state == BossState.Charging;
                    float stride = Mathf.Sin(Time.time * (charging ? 18f : 6.5f));
                    float stompHop = Mathf.Abs(stride) * (charging ? 0.22f : 0.14f);
                    float sx = 1f + stride * (charging ? 0.10f : 0.07f) + _hitSquash;
                    float sy = 1f - stride * (charging ? 0.09f : 0.07f) - _hitSquash * 0.65f;
                    float chargeLean = charging ? -Mathf.Sign(_chargeDirection.x) * 12f : stride * 6.5f;
                    visualTransform.localPosition = _baseVisualLocalPos + new Vector3(0f, stompHop, 0f);
                    visualTransform.localScale = new Vector3(_baseVisualScale.x * sx, _baseVisualScale.y * sy, _baseVisualScale.z);
                    visualTransform.localRotation = Quaternion.Euler(0f, 0f, chargeLean);
                }
            }

            if (spriteRenderer != null)
            {
                if (_hitFlashTimer > 0f)
                {
                    _hitFlashTimer -= dt;
                    spriteRenderer.color = hitFlashColor;
                }
                else if (_state == BossState.ChargeTelegraph)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 24f);
                    spriteRenderer.color = Color.Lerp(_originalColor, telegraphColor, pulse * 0.8f);
                }
                else
                {
                    spriteRenderer.color = _originalColor;
                }
            }
        }

        private void FixedUpdate()
        {
            if (_isDead || _target == null || Time.timeScale <= 0f)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            switch (_state)
            {
                case BossState.Chase:
                    Vector2 toTarget = (Vector2)(_target.position - transform.position);
                    _rb.linearVelocity = toTarget.sqrMagnitude > 0.01f ? toTarget.normalized * chaseSpeed : Vector2.zero;
                    break;

                case BossState.ChargeTelegraph:
                    _rb.linearVelocity = Vector2.zero;
                    break;

                case BossState.Charging:
                    _rb.linearVelocity = _chargeDirection * chargeSpeed;
                    break;
            }
        }

        private void FireToxicBarrage()
        {
            if (ObjectPooler.Instance == null || !ObjectPooler.Instance.HasPool(enemyProjectilePoolTag))
            {
                return;
            }

            float angleOffset = UnityEngine.Random.Range(0f, 360f);
            float step = 360f / Mathf.Max(1, barrageOrbCount);

            for (int i = 0; i < barrageOrbCount; i++)
            {
                float rad = (angleOffset + i * step) * Mathf.Deg2Rad;
                Vector2 dir = new(Mathf.Cos(rad), Mathf.Sin(rad));
                Vector3 spawnPos = transform.position + new Vector3(dir.x * 0.9f, dir.y * 0.9f, 0f);

                GameObject orbObj = ObjectPooler.Instance.SpawnFromPool(enemyProjectilePoolTag, spawnPos, Quaternion.identity);
                if (orbObj != null && orbObj.TryGetComponent(out EnemyProjectile proj))
                {
                    proj.Initialize(dir, barrageOrbSpeed, barrageOrbDamage, 4.2f, enemyProjectilePoolTag);
                }
            }

            SoundManager.Instance?.PlayNova();
        }

        public void TakeDamage(float amount)
        {
            if (_isDead || amount <= 0f) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            _hitFlashTimer = 0.07f;
            _hitSquash = 0.14f;

            VFXManager.Instance?.SpawnDamagePopup(transform.position + new Vector3(0f, 0.8f, 0f), amount);
            OnBossHealthChanged?.Invoke(_currentHealth, maxHealth);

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

            // Dramatic multi-burst boss defeat explosion
            VFXManager.Instance?.PlayLevelUpBurst(transform.position);
            VFXManager.Instance?.PlayEnemyDeath(transform.position + new Vector3(-0.7f, 0.4f, 0f));
            VFXManager.Instance?.PlayEnemyDeath(transform.position + new Vector3(0.7f, -0.3f, 0f));
            CameraShake.Instance?.Shake(0.35f, 0.35f);
            SoundManager.Instance?.PlayEnemyDeath();

            OnBossDefeated?.Invoke();
            gameObject.SetActive(false);
        }

        private void OnCollisionEnter2D(Collision2D collision) => TryDamagePlayer(collision.collider);
        private void OnCollisionStay2D(Collision2D collision) => TryDamagePlayer(collision.collider);

        private void TryDamagePlayer(Collider2D other)
        {
            if (_isDead || other == null) return;

            if (other.TryGetComponent(out PlayerController player))
            {
                if (player.IsShielded)
                {
                    if (_shieldZapCooldown <= 0f)
                    {
                        _shieldZapCooldown = 0.35f;
                        VFXManager.Instance?.PlayShieldBlock(transform.position);
                        SoundManager.Instance?.PlayShieldBlock();
                        TakeDamage(20f);
                    }
                    return;
                }

                player.TakeDamage(contactDamage);
            }
        }
    }
}
