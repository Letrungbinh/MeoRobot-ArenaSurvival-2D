using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Decoupled combat interface implemented by entities that can receive damage (Player, Enemy).
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(float amount);
    }

    /// <summary>
    /// Pooled 2D projectile driven by Unity 6 Rigidbody2D.linearVelocity.
    /// Supports configurable piercing (Laser), custom color tints per weapon, scale overrides,
    /// and safe pool return via ObjectPooler.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class Bullet : MonoBehaviour, IPoolable
    {
        [Header("Defaults (Overridden by AutoWeapon)")]
        [SerializeField] private float defaultSpeed = 14f;
        [SerializeField] private float defaultDamage = 50f;
        [SerializeField] private float defaultLifetime = 2.5f;
        [SerializeField] private string defaultPoolTag = "Bullet";

        [Header("Collision")]
        [Tooltip("LayerMask of valid targets. If left as Nothing, inherits AutoWeapon's enemyLayer on spawn.")]
        [SerializeField] private LayerMask enemyLayer;

        [Tooltip("Return this bullet to the pool when remaining pierces reach 0.")]
        [SerializeField] private bool returnOnHit = true;

        private Rigidbody2D _rb;
        private Collider2D _collider;
        private SpriteRenderer _spriteRenderer;
        private TrailRenderer _trail;
        private Vector3 _baseScale = Vector3.one;
        private Color _defaultSpriteColor = Color.white;
        private Gradient _defaultTrailGradient;

        private readonly HashSet<GameObject> _hitTargets = new();

        private LayerMask _activeTargetMask;
        private string _poolTag;
        private float _damage;
        private float _lifeTimer;
        private int _remainingPierces;
        private bool _hasFinished;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _collider = GetComponent<Collider2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _trail = GetComponent<TrailRenderer>();
            _baseScale = transform.localScale;

            if (_spriteRenderer != null)
            {
                _defaultSpriteColor = _spriteRenderer.color;
            }

            if (_trail != null)
            {
                _defaultTrailGradient = _trail.colorGradient;
            }

            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.linearDamping = 0f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            _collider.isTrigger = true;
            _poolTag = defaultPoolTag;
            _activeTargetMask = enemyLayer;
        }

        public void OnSpawnFromPool()
        {
            _hasFinished = false;
            _remainingPierces = 0;
            _hitTargets.Clear();
            _damage = defaultDamage;
            _lifeTimer = defaultLifetime;
            _poolTag = defaultPoolTag;
            _activeTargetMask = enemyLayer;
            _rb.linearVelocity = Vector2.zero;
            transform.localScale = _baseScale;

            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _defaultSpriteColor;
            }

            if (_trail != null)
            {
                if (_defaultTrailGradient != null) _trail.colorGradient = _defaultTrailGradient;
                _trail.Clear();
            }
        }

        public void OnReturnToPool()
        {
            _rb.linearVelocity = Vector2.zero;
            _hasFinished = false;
            _remainingPierces = 0;
            _lifeTimer = 0f;
            _hitTargets.Clear();
            transform.localScale = _baseScale;

            if (_trail != null)
            {
                _trail.Clear();
            }
        }

        /// <summary>
        /// Configures velocity, damage, lifetime, pool tag, target LayerMask, piercing, tint, and scale.
        /// </summary>
        public void Initialize(
            Vector2 direction,
            float speed,
            float damage,
            float lifetime,
            string poolTag,
            LayerMask fallbackTargetMask = default,
            int pierceCount = 0,
            Color? tintColor = null,
            Vector2? scaleMultiplier = null)
        {
            Vector2 moveDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            float finalSpeed = speed > 0f ? speed : defaultSpeed;

            _damage = damage >= 0f ? damage : defaultDamage;
            _lifeTimer = lifetime > 0f ? lifetime : defaultLifetime;
            _poolTag = string.IsNullOrWhiteSpace(poolTag) ? defaultPoolTag : poolTag;
            _activeTargetMask = enemyLayer.value != 0 ? enemyLayer : fallbackTargetMask;
            _remainingPierces = Mathf.Max(0, pierceCount);
            _hitTargets.Clear();
            _hasFinished = false;

            if (scaleMultiplier.HasValue)
            {
                Vector2 sm = scaleMultiplier.Value;
                transform.localScale = new Vector3(_baseScale.x * sm.x, _baseScale.y * sm.y, _baseScale.z);
            }
            else
            {
                transform.localScale = _baseScale;
            }

            if (tintColor.HasValue)
            {
                ApplyTint(tintColor.Value);
            }

            _rb.linearVelocity = moveDir * finalSpeed;
        }

        private void ApplyTint(Color accent)
        {
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = accent;
            }

            if (_trail != null)
            {
                var grad = new Gradient();
                grad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(Color.Lerp(accent, Color.white, 0.5f), 0f),
                        new GradientColorKey(accent, 1f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.95f, 0f),
                        new GradientAlphaKey(0f, 1f)
                    });
                _trail.colorGradient = grad;
            }
        }

        private void Update()
        {
            _lifeTimer -= Time.deltaTime;
            if (_lifeTimer <= 0f)
            {
                ReturnToPool();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hasFinished && returnOnHit)
            {
                return;
            }

            int otherLayerBit = 1 << other.gameObject.layer;
            if ((_activeTargetMask.value & otherLayerBit) == 0)
            {
                return;
            }

            if (!_hitTargets.Add(other.gameObject))
            {
                return;
            }

            if (other.TryGetComponent(out IDamageable damageable))
            {
                damageable.TakeDamage(_damage);
            }
            else
            {
                IDamageable parentDamageable = other.GetComponentInParent<IDamageable>();
                parentDamageable?.TakeDamage(_damage);
            }

            VFXManager.Instance?.PlayBulletHit(transform.position);

            if (!returnOnHit)
            {
                return;
            }

            if (_remainingPierces > 0)
            {
                _remainingPierces--;
            }
            else
            {
                _hasFinished = true;
                ReturnToPool();
            }
        }

        private void ReturnToPool()
        {
            if (ObjectPooler.Instance != null)
            {
                ObjectPooler.Instance.ReturnToPool(_poolTag, gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}
