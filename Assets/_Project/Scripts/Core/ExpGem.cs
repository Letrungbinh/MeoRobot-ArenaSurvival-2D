using System;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Pooled experience gem dropped by defeated enemies.
    /// Smoothly magnetizes toward the player within magnetRadius and notifies ExperienceManager on pickup.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class ExpGem : MonoBehaviour, IPoolable
    {
        [Header("Experience")]
        [Min(1)]
        [SerializeField] private int defaultExpAmount = 10;

        [SerializeField] private string defaultPoolTag = "ExpGem";

        [Header("Magnet Pickup")]
        [Tooltip("Distance at which the gem begins pulling toward the player.")]
        [Min(0.5f)]
        [SerializeField] private float magnetRadius = 2.75f;

        [Tooltip("Pull speed in world units per second once magnetized.")]
        [Min(1f)]
        [SerializeField] private float magnetSpeed = 11f;

        [Tooltip("Distance at which the gem is collected into the player.")]
        [Min(0.1f)]
        [SerializeField] private float pickupDistance = 0.35f;

        [Header("Visual Bobbing")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private float bobSpeed = 5f;
        [SerializeField] private float bobHeight = 0.07f;
        [SerializeField] private float pulseAmount = 0.10f;

        public static event Action<int> OnExpCollected;
        public static event Action OnMagnetAllTriggered;

        public static void TriggerMagnetAll()
        {
            OnMagnetAllTriggered?.Invoke();
        }

        private CircleCollider2D _collider;
        private Transform _playerTransform;
        private PlayerController _playerController;
        private Vector3 _baseVisualScale = Vector3.one;

        private string _poolTag;
        private int _expAmount;
        private float _animPhase;
        private float _magnetSpeedMultiplier = 1f;
        private bool _isMagnetized;
        private bool _isCollected;

        private void Awake()
        {
            _collider = GetComponent<CircleCollider2D>();
            _collider.isTrigger = true;
            _poolTag = defaultPoolTag;
            _expAmount = defaultExpAmount;

            if (visualTransform != null)
            {
                _baseVisualScale = visualTransform.localScale;
            }
        }

        private void OnEnable()
        {
            OnMagnetAllTriggered += HandleMagnetAll;
        }

        private void OnDisable()
        {
            OnMagnetAllTriggered -= HandleMagnetAll;
        }

        private void HandleMagnetAll()
        {
            if (_isCollected) return;
            _isMagnetized = true;
            _magnetSpeedMultiplier = 1.85f;
            EnsurePlayerCached();
        }

        public void OnSpawnFromPool()
        {
            _expAmount = defaultExpAmount;
            _poolTag = defaultPoolTag;
            _isMagnetized = false;
            _isCollected = false;
            _magnetSpeedMultiplier = 1f;
            _animPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            if (visualTransform != null)
            {
                visualTransform.localPosition = Vector3.zero;
                visualTransform.localScale = _baseVisualScale;
            }

            EnsurePlayerCached();
        }

        public void OnReturnToPool()
        {
            _isMagnetized = false;
            _isCollected = false;
        }

        /// <summary>
        /// Sets the EXP value and pool tag when dropped by an Enemy.
        /// </summary>
        public void Initialize(int expAmount, string poolTagOverride = null)
        {
            _expAmount = Mathf.Max(1, expAmount);
            _poolTag = string.IsNullOrWhiteSpace(poolTagOverride) ? defaultPoolTag : poolTagOverride;
            _isMagnetized = false;
            _isCollected = false;
            EnsurePlayerCached();
        }

        private void EnsurePlayerCached()
        {
            if (_playerTransform != null)
            {
                return;
            }

            _playerController = FindAnyObjectByType<PlayerController>();
            if (_playerController != null)
            {
                _playerTransform = _playerController.transform;
            }
        }

        private void Update()
        {
            if (_isCollected || Time.timeScale <= 0f)
            {
                return;
            }

            if (_playerTransform == null)
            {
                EnsurePlayerCached();
                if (_playerTransform == null)
                {
                    return;
                }
            }

            if (_playerController != null && _playerController.IsDead)
            {
                return;
            }

            Vector3 toPlayer = _playerTransform.position - transform.position;
            toPlayer.z = 0f;
            float sqrDist = toPlayer.sqrMagnitude;

            if (!_isMagnetized && sqrDist <= magnetRadius * magnetRadius)
            {
                _isMagnetized = true;
            }

            if (_isMagnetized)
            {
                float pickupSqr = pickupDistance * pickupDistance;
                if (sqrDist <= pickupSqr)
                {
                    Collect();
                    return;
                }

                float step = magnetSpeed * _magnetSpeedMultiplier * Time.deltaTime;
                transform.position = Vector3.MoveTowards(transform.position, _playerTransform.position, step);
            }
            else if (visualTransform != null)
            {
                float wave = Mathf.Sin((Time.time * bobSpeed) + _animPhase);
                visualTransform.localPosition = new Vector3(0f, wave * bobHeight, 0f);
                float s = 1f + (wave * pulseAmount);
                visualTransform.localScale = new Vector3(_baseVisualScale.x * s, _baseVisualScale.y * s, _baseVisualScale.z);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isCollected)
            {
                return;
            }

            if (other.TryGetComponent(out PlayerController player) && !player.IsDead)
            {
                Collect();
            }
        }

        private void Collect()
        {
            if (_isCollected)
            {
                return;
            }

            _isCollected = true;
            OnExpCollected?.Invoke(_expAmount);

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
