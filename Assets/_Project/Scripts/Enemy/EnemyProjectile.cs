using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Pooled toxic energy orb fired by the Stage 3 Zombie Titan Boss.
    /// Damages the Player on contact (or gets blocked safely by an active Shield) and returns to ObjectPooler.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class EnemyProjectile : MonoBehaviour, IPoolable
    {
        [SerializeField] private float defaultSpeed = 6.5f;
        [SerializeField] private float defaultDamage = 15f;
        [SerializeField] private float defaultLifetime = 4.0f;
        [SerializeField] private string defaultPoolTag = "EnemyProjectile";

        private Rigidbody2D _rb;
        private CircleCollider2D _collider;
        private TrailRenderer _trail;

        private string _poolTag;
        private float _damage;
        private float _lifeTimer;
        private bool _hasHit;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _collider = GetComponent<CircleCollider2D>();
            _trail = GetComponent<TrailRenderer>();

            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.linearDamping = 0f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            _collider.isTrigger = true;
            _poolTag = defaultPoolTag;
        }

        public void OnSpawnFromPool()
        {
            _hasHit = false;
            _damage = defaultDamage;
            _lifeTimer = defaultLifetime;
            _poolTag = defaultPoolTag;
            _rb.linearVelocity = Vector2.zero;
            if (_trail != null) _trail.Clear();
        }

        public void OnReturnToPool()
        {
            _rb.linearVelocity = Vector2.zero;
            _hasHit = false;
            _lifeTimer = 0f;
            if (_trail != null) _trail.Clear();
        }

        public void Initialize(Vector2 direction, float speed, float damage, float lifetime, string poolTagOverride = null)
        {
            Vector2 moveDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            _damage = damage > 0f ? damage : defaultDamage;
            _lifeTimer = lifetime > 0f ? lifetime : defaultLifetime;
            _poolTag = string.IsNullOrWhiteSpace(poolTagOverride) ? defaultPoolTag : poolTagOverride;
            _hasHit = false;

            _rb.linearVelocity = moveDir * (speed > 0f ? speed : defaultSpeed);
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            transform.Rotate(0f, 0f, 240f * Time.deltaTime);
            _lifeTimer -= Time.deltaTime;
            if (_lifeTimer <= 0f)
            {
                ReturnToPool();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_hasHit || other == null) return;

            if (other.TryGetComponent(out PlayerController player))
            {
                _hasHit = true;
                if (player.IsShielded)
                {
                    VFXManager.Instance?.PlayShieldBlock(transform.position);
                    SoundManager.Instance?.PlayShieldBlock();
                }
                else
                {
                    player.TakeDamage(_damage);
                }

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
