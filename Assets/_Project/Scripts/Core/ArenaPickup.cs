using System;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Collectible arena power-up types spawned on the battlefield.
    /// </summary>
    public enum PickupType
    {
        Magnet,
        Shield,
        Heal,
        WeaponShotgun,
        WeaponLaser,
        WeaponNova
    }

    /// <summary>
    /// Pooled world pickup item (Magnet, Protective Shield, or Medkit Heal) with floating bob,
    /// short-range attraction, expiration blink, and instant gameplay + VFX/SFX payoff.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class ArenaPickup : MonoBehaviour, IPoolable
    {
        [Header("Pickup Effect")]
        [SerializeField] private PickupType pickupType = PickupType.Magnet;
        [SerializeField] private float shieldDuration = 6f;
        [SerializeField] private float healAmount = 35f;

        [Header("Pooling & Lifetime")]
        [SerializeField] private string defaultPoolTag = "Pickup_Magnet";
        [Tooltip("Seconds before an uncollected pickup despawns back to the pool.")]
        [Min(5f)]
        [SerializeField] private float lifetime = 30f;

        [Header("Pickup Feel & Animation")]
        [SerializeField] private Transform visualTransform;
        [SerializeField] private SpriteRenderer visualRenderer;
        [SerializeField] private float attractRadius = 1.9f;
        [SerializeField] private float attractSpeed = 9.5f;
        [SerializeField] private float collectDistance = 0.50f;
        [SerializeField] private float bobSpeed = 4.2f;
        [SerializeField] private float bobHeight = 0.11f;
        [SerializeField] private float pulseAmount = 0.08f;

        public static event Action<ArenaPickup> OnAnyPickupReturned;

        private CircleCollider2D _collider;
        private PlayerController _playerController;
        private Transform _playerTransform;
        private Vector3 _baseVisualScale = Vector3.one;
        private Color _originalColor = Color.white;

        private string _poolTag;
        private float _lifeTimer;
        private float _animPhase;
        private bool _isCollected;
        private bool _isAttracted;

        public PickupType Type => pickupType;

        private void Awake()
        {
            _collider = GetComponent<CircleCollider2D>();
            _collider.isTrigger = true;
            _poolTag = defaultPoolTag;

            if (visualRenderer == null)
            {
                visualRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (visualTransform == null && visualRenderer != null && visualRenderer.transform != transform)
            {
                visualTransform = visualRenderer.transform;
            }

            if (visualTransform != null)
            {
                _baseVisualScale = visualTransform.localScale;
            }

            if (visualRenderer != null)
            {
                _originalColor = visualRenderer.color;
            }
        }

        public void OnSpawnFromPool()
        {
            _isCollected = false;
            _isAttracted = false;
            _lifeTimer = lifetime;
            _poolTag = defaultPoolTag;
            _animPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            if (visualTransform != null)
            {
                visualTransform.localPosition = Vector3.zero;
                visualTransform.localScale = _baseVisualScale;
            }

            if (visualRenderer != null)
            {
                visualRenderer.color = _originalColor;
            }

            EnsurePlayerCached();
        }

        public void OnReturnToPool()
        {
            _isCollected = false;
            _isAttracted = false;

            if (visualRenderer != null)
            {
                visualRenderer.color = _originalColor;
            }
        }

        public void Initialize(string poolTagOverride = null)
        {
            if (!string.IsNullOrWhiteSpace(poolTagOverride))
            {
                _poolTag = poolTagOverride;
            }

            _lifeTimer = lifetime;
            _isCollected = false;
            _isAttracted = false;
            EnsurePlayerCached();
        }

        private void EnsurePlayerCached()
        {
            if (_playerTransform != null) return;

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

            float dt = Time.deltaTime;
            _lifeTimer -= dt;
            if (_lifeTimer <= 0f)
            {
                ReturnToPool();
                return;
            }

            // Blink gently in final 4 seconds before despawning
            if (visualRenderer != null)
            {
                if (_lifeTimer < 4f)
                {
                    float blink = Mathf.Abs(Mathf.Sin(Time.time * 10f));
                    visualRenderer.color = new Color(_originalColor.r, _originalColor.g, _originalColor.b, Mathf.Lerp(0.30f, 1f, blink));
                }
                else
                {
                    visualRenderer.color = _originalColor;
                }
            }

            if (_playerTransform == null)
            {
                EnsurePlayerCached();
            }

            if (_playerTransform != null && (_playerController == null || !_playerController.IsDead))
            {
                Vector3 toPlayer = _playerTransform.position - transform.position;
                toPlayer.z = 0f;
                float sqrDist = toPlayer.sqrMagnitude;

                if (!_isAttracted && sqrDist <= attractRadius * attractRadius)
                {
                    _isAttracted = true;
                }

                if (_isAttracted)
                {
                    if (sqrDist <= collectDistance * collectDistance)
                    {
                        Collect(_playerController);
                        return;
                    }

                    transform.position = Vector3.MoveTowards(transform.position, _playerTransform.position, attractSpeed * dt);
                    return;
                }
            }

            if (visualTransform != null)
            {
                float wave = Mathf.Sin((Time.time * bobSpeed) + _animPhase);
                visualTransform.localPosition = new Vector3(0f, wave * bobHeight, 0f);
                float s = 1f + (wave * pulseAmount);
                visualTransform.localScale = new Vector3(_baseVisualScale.x * s, _baseVisualScale.y * s, _baseVisualScale.z);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_isCollected) return;

            if (other.TryGetComponent(out PlayerController player) && !player.IsDead)
            {
                Collect(player);
            }
        }

        private void Collect(PlayerController player)
        {
            if (_isCollected || player == null || player.IsDead)
            {
                return;
            }

            _isCollected = true;
            Vector3 playerPos = player.transform.position;

            switch (pickupType)
            {
                case PickupType.Magnet:
                    ExpGem.TriggerMagnetAll();
                    VFXManager.Instance?.PlayMagnetWave(playerPos);
                    VFXManager.Instance?.SpawnTextPopup(playerPos + new Vector3(0f, 0.7f, 0f), "NAM CHÂM!", ArenaPalette.PlayerPrimary, 1.15f);
                    SoundManager.Instance?.PlayPowerup();
                    break;

                case PickupType.Shield:
                    player.ActivateShield(shieldDuration);
                    VFXManager.Instance?.PlayShieldActivate(playerPos);
                    VFXManager.Instance?.SpawnTextPopup(playerPos + new Vector3(0f, 0.7f, 0f), $"KHIÊN {shieldDuration:0}s!", ArenaPalette.BulletGlow, 1.15f);
                    SoundManager.Instance?.PlayPowerup();
                    break;

                case PickupType.Heal:
                    player.Heal(healAmount);
                    VFXManager.Instance?.PlayHealBurst(playerPos);
                    VFXManager.Instance?.SpawnTextPopup(playerPos + new Vector3(0f, 0.7f, 0f), $"+{Mathf.RoundToInt(healAmount)} MÁU", ArenaPalette.ExpBright, 1.10f);
                    SoundManager.Instance?.PlayPowerup();
                    break;

                case PickupType.WeaponShotgun:
                    ApplyWeaponPickup(player, WeaponType.SpreadShotgun);
                    break;

                case PickupType.WeaponLaser:
                    ApplyWeaponPickup(player, WeaponType.PiercingLaser);
                    break;

                case PickupType.WeaponNova:
                    ApplyWeaponPickup(player, WeaponType.NovaRing);
                    break;
            }

            ReturnToPool();
        }

        private void ApplyWeaponPickup(PlayerController player, WeaponType weaponType)
        {
            AutoWeapon weapon = player.GetComponent<AutoWeapon>();
            if (weapon == null) return;

            int newTier = weapon.UnlockOrUpgradeWeapon(weaponType, out bool newlyUnlocked);
            string label = AutoWeapon.GetWeaponDisplayName(weaponType);
            Color accent = AutoWeapon.GetWeaponAccentColor(weaponType);
            string popupText = newlyUnlocked ? $"MỞ KHÓA {label}!" : $"{label} CẤP {newTier}!";

            VFXManager.Instance?.PlayWeaponUnlockBurst(player.transform.position, accent);
            VFXManager.Instance?.SpawnTextPopup(player.transform.position + new Vector3(0f, 0.75f, 0f), popupText, accent, 1.22f);
            SoundManager.Instance?.PlayPowerup();
        }

        private void ReturnToPool()
        {
            _isCollected = true;
            OnAnyPickupReturned?.Invoke(this);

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
