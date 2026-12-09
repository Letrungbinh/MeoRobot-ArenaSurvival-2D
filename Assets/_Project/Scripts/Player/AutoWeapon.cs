using System;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Pickable weapon archetypes for Cyber-Cat's simultaneous arsenal.
    /// </summary>
    public enum WeaponType
    {
        AirCannon = 0,
        SpreadShotgun = 1,
        PiercingLaser = 2,
        NovaRing = 3
    }

    /// <summary>
    /// Automatically operates ALL unlocked weapons simultaneously on independent cooldowns
    /// (Air Cannon, Spread Shotgun, Piercing Laser, and continuous Orbiting Energy Orbs).
    /// Performs at most one Physics2D.OverlapCircleAll scan per frame regardless of how many weapons fire.
    /// </summary>
    public class AutoWeapon : MonoBehaviour
    {
        public const int WeaponCount = 4;
        public const int MaxWeaponTier = 5;

        [Header("Targeting")]
        [Tooltip("Detection and firing radius around the firePoint.")]
        [Min(0.5f)]
        [SerializeField] private float attackRange = 8.5f;

        [Tooltip("LayerMask containing Enemy colliders.")]
        [SerializeField] private LayerMask enemyLayer;

        [Tooltip("Delay between scans when ready to fire and no enemies are in range (reduces WebGL GC pressure).")]
        [Min(0.02f)]
        [SerializeField] private float idleScanInterval = 0.08f;

        [Header("Base Combat Stats (Scaled by Upgrades & Weapon Archetype)")]
        [Tooltip("Base shots fired per second for Air Cannon.")]
        [Min(0.1f)]
        [SerializeField] private float fireRate = 2.2f;

        [Tooltip("Base damage dealt by each bullet.")]
        [Min(0f)]
        [SerializeField] private float bulletDamage = 50f;

        [Tooltip("Base travel speed of spawned bullets in world units per second.")]
        [Min(0.5f)]
        [SerializeField] private float bulletSpeed = 14f;

        [Tooltip("Base bullet lifetime (seconds) before returning to the pool.")]
        [Min(0.1f)]
        [SerializeField] private float bulletLifetime = 2.5f;

        [Header("Pooling & Spawn")]
        [Tooltip("Pool tag registered in ObjectPooler for the Bullet prefab.")]
        [SerializeField] private string bulletPoolTag = "Bullet";

        [Tooltip("Spawn origin for bullets. Defaults to this Transform if left empty.")]
        [SerializeField] private Transform firePoint;

        [Header("Debug")]
        [SerializeField] private bool showRangeGizmo = true;

        private static readonly Color ColorAirCannon = new(0.70f, 0.94f, 1.00f, 1f);
        private static readonly Color ColorShotgun = new(1.00f, 0.62f, 0.20f, 1f);
        private static readonly Color ColorLaser = new(0.95f, 0.35f, 1.00f, 1f);
        private static readonly Color ColorOrbit = new(1.00f, 0.88f, 0.25f, 1f);

        private PlayerController _playerController;
        private PlayerVisualFX _playerVisualFX;
        private OrbitEnergyRing _orbitRing;

        private readonly bool[] _unlocked = new bool[WeaponCount];
        private readonly int[] _weaponTiers = new int[WeaponCount];
        private readonly float[] _weaponCooldowns = new float[WeaponCount];

        public float AttackRange => attackRange;
        public float FireRate => fireRate;
        public float BulletDamage => bulletDamage;

        public event Action<WeaponType, int> OnWeaponStateChanged;

        private void Awake()
        {
            _playerController = GetComponent<PlayerController>();
            _playerVisualFX = GetComponent<PlayerVisualFX>();
            _orbitRing = GetComponent<OrbitEnergyRing>();
            if (_orbitRing == null)
            {
                _orbitRing = gameObject.AddComponent<OrbitEnergyRing>();
            }

            if (firePoint == null)
            {
                firePoint = transform;
            }

            _unlocked[(int)WeaponType.AirCannon] = true;
            _weaponTiers[(int)WeaponType.AirCannon] = 1;
        }

        private void Start()
        {
            SyncOrbitRing();
            OnWeaponStateChanged?.Invoke(WeaponType.AirCannon, 1);
        }

        public bool IsWeaponUnlocked(WeaponType type)
        {
            int idx = (int)type;
            return idx >= 0 && idx < WeaponCount && _unlocked[idx];
        }

        public int GetWeaponTier(WeaponType type)
        {
            int idx = (int)type;
            return (idx >= 0 && idx < WeaponCount) ? _weaponTiers[idx] : 0;
        }

        public static string GetWeaponDisplayName(WeaponType type)
        {
            return type switch
            {
                WeaponType.SpreadShotgun => "SÚNG CHÙM",
                WeaponType.PiercingLaser => "TIA LASER",
                WeaponType.NovaRing => "CẦU XOAY",
                _ => "ĐẠI BÁC KHÍ"
            };
        }

        public static Color GetWeaponAccentColor(WeaponType type)
        {
            return type switch
            {
                WeaponType.SpreadShotgun => ColorShotgun,
                WeaponType.PiercingLaser => ColorLaser,
                WeaponType.NovaRing => ColorOrbit,
                _ => ColorAirCannon
            };
        }

        /// <summary>
        /// Unlocks a new weapon at Tier 1 (so it fires alongside all other unlocked weapons)
        /// or upgrades an already unlocked weapon up to Tier 5.
        /// </summary>
        public int UnlockOrUpgradeWeapon(WeaponType type, out bool wasNewlyUnlocked)
        {
            int idx = (int)type;
            wasNewlyUnlocked = !_unlocked[idx];

            if (wasNewlyUnlocked)
            {
                _unlocked[idx] = true;
                _weaponTiers[idx] = 1;
                // Slight stagger so newly unlocked weapons fire almost immediately without clumping audio
                _weaponCooldowns[idx] = 0.05f;
            }
            else
            {
                _weaponTiers[idx] = Mathf.Min(MaxWeaponTier, _weaponTiers[idx] + 1);
            }

            SyncOrbitRing();
            OnWeaponStateChanged?.Invoke(type, _weaponTiers[idx]);
            return _weaponTiers[idx];
        }

        private void SyncOrbitRing()
        {
            if (_orbitRing == null) return;

            bool playerAlive = _playerController == null || !_playerController.IsDead;
            bool orbitActive = playerAlive && IsWeaponUnlocked(WeaponType.NovaRing);
            int tier = Mathf.Max(1, GetWeaponTier(WeaponType.NovaRing));
            float damage = bulletDamage * 1.15f * (1f + (tier - 1) * 0.16f);
            float spinMult = 0.72f + 0.28f * (fireRate / 2.2f);
            float radiusBonus = Mathf.Max(0f, (attackRange - 8.5f) * 0.22f);

            _orbitRing.ConfigureRing(orbitActive, tier, damage, spinMult, radiusBonus, enemyLayer);
        }

        private void Update()
        {
            if (_playerController != null && _playerController.IsDead)
            {
                SyncOrbitRing();
                return;
            }

            if (Time.timeScale <= 0f)
            {
                return;
            }

            float dt = Time.deltaTime;
            bool anyRangedWeaponReady = false;

            // Update independent cooldowns for ranged weapons (0: AirCannon, 1: Shotgun, 2: Laser)
            for (int i = 0; i < 3; i++)
            {
                if (!_unlocked[i]) continue;

                if (_weaponCooldowns[i] > 0f)
                {
                    _weaponCooldowns[i] -= dt;
                }

                if (_weaponCooldowns[i] <= 0f)
                {
                    anyRangedWeaponReady = true;
                }
            }

            if (!anyRangedWeaponReady)
            {
                return;
            }

            // Single shared OverlapCircleAll query for all ready weapons this frame
            Transform nearestEnemy = FindNearestEnemy();
            if (nearestEnemy == null)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (_unlocked[i] && _weaponCooldowns[i] <= 0f)
                    {
                        _weaponCooldowns[i] = idleScanInterval;
                    }
                }

                return;
            }

            Vector3 spawnPos = firePoint.position;
            Vector2 direction = (Vector2)(nearestEnemy.position - spawnPos);
            direction = direction.sqrMagnitude < 0.0001f ? Vector2.right : direction.normalized;

            bool firedAny = false;
            for (int i = 0; i < 3; i++)
            {
                if (!_unlocked[i] || _weaponCooldowns[i] > 0f) continue;

                WeaponType weaponType = (WeaponType)i;
                FireRangedWeapon(weaponType, spawnPos, direction);
                _weaponCooldowns[i] = ComputeCooldownForWeapon(weaponType);
                firedAny = true;
            }

            if (firedAny)
            {
                _playerVisualFX?.NotifyWeaponFired(direction);
                VFXManager.Instance?.PlayMuzzleFlash(spawnPos, direction);
            }
        }

        private float ComputeCooldownForWeapon(WeaponType type)
        {
            float rateMultiplier = type switch
            {
                WeaponType.SpreadShotgun => 0.62f,
                WeaponType.PiercingLaser => 0.48f,
                _ => 1.0f
            };

            float effectiveRate = Mathf.Max(0.15f, fireRate * rateMultiplier);
            return 1f / effectiveRate;
        }

        private Transform FindNearestEnemy()
        {
            Vector2 origin = firePoint.position;
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, attackRange, enemyLayer);

            Transform nearestTarget = null;
            float shortestSqrDistance = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null || !hit.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector2 offset = (Vector2)hit.transform.position - origin;
                float sqrDistance = offset.sqrMagnitude;

                if (sqrDistance < shortestSqrDistance)
                {
                    shortestSqrDistance = sqrDistance;
                    nearestTarget = hit.transform;
                }
            }

            return nearestTarget;
        }

        private void FireRangedWeapon(WeaponType weaponType, Vector3 spawnPos, Vector2 direction)
        {
            if (ObjectPooler.Instance == null)
            {
                return;
            }

            int tier = Mathf.Max(1, GetWeaponTier(weaponType));
            float tierDamageScale = 1f + (tier - 1) * 0.16f;

            switch (weaponType)
            {
                case WeaponType.AirCannon:
                    FireAirCannon(spawnPos, direction, tier, tierDamageScale);
                    SoundManager.Instance?.PlayShoot();
                    break;

                case WeaponType.SpreadShotgun:
                    FireSpreadShotgun(spawnPos, direction, tier, tierDamageScale);
                    SoundManager.Instance?.PlayShotgun();
                    break;

                case WeaponType.PiercingLaser:
                    FirePiercingLaser(spawnPos, direction, tier, tierDamageScale);
                    SoundManager.Instance?.PlayLaser();
                    break;
            }
        }

        private void FireAirCannon(Vector3 origin, Vector2 dir, int tier, float dmgScale)
        {
            int count = tier >= 4 ? 3 : (tier >= 2 ? 2 : 1);
            float spreadStep = 8f;
            float startAngle = -spreadStep * (count - 1) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                Vector2 shotDir = RotateVector(dir, startAngle + i * spreadStep);
                SpawnBullet(origin, shotDir, bulletSpeed, bulletDamage * dmgScale, bulletLifetime, 0, ColorAirCannon, Vector2.one);
            }
        }

        private void FireSpreadShotgun(Vector3 origin, Vector2 dir, int tier, float dmgScale)
        {
            int pellets = 5 + (tier - 1);
            float totalArc = 48f;
            float startAngle = -totalArc * 0.5f;
            float step = totalArc / Mathf.Max(1, pellets - 1);

            for (int i = 0; i < pellets; i++)
            {
                Vector2 shotDir = RotateVector(dir, startAngle + i * step);
                SpawnBullet(
                    origin,
                    shotDir,
                    bulletSpeed * 0.96f,
                    bulletDamage * 0.72f * dmgScale,
                    bulletLifetime * 0.56f,
                    pierceCount: tier >= 3 ? 1 : 0,
                    ColorShotgun,
                    new Vector2(0.85f, 0.85f));
            }
        }

        private void FirePiercingLaser(Vector3 origin, Vector2 dir, int tier, float dmgScale)
        {
            int beams = tier >= 4 ? 2 : 1;
            int pierce = 4 + tier;
            float dmg = bulletDamage * 1.90f * dmgScale;
            float speed = bulletSpeed * 1.65f;

            if (beams == 1)
            {
                SpawnBullet(origin, dir, speed, dmg, bulletLifetime * 1.15f, pierce, ColorLaser, new Vector2(1.75f, 0.85f));
            }
            else
            {
                SpawnBullet(origin, RotateVector(dir, -4f), speed, dmg, bulletLifetime * 1.15f, pierce, ColorLaser, new Vector2(1.75f, 0.85f));
                SpawnBullet(origin, RotateVector(dir, 4f), speed, dmg, bulletLifetime * 1.15f, pierce, ColorLaser, new Vector2(1.75f, 0.85f));
            }
        }

        private void SpawnBullet(
            Vector3 spawnPos,
            Vector2 direction,
            float speed,
            float damage,
            float lifetime,
            int pierceCount,
            Color tint,
            Vector2 scaleMult)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);

            GameObject bulletObj = ObjectPooler.Instance.SpawnFromPool(bulletPoolTag, spawnPos, rotation);
            if (bulletObj != null && bulletObj.TryGetComponent(out Bullet bullet))
            {
                bullet.Initialize(direction, speed, damage, lifetime, bulletPoolTag, enemyLayer, pierceCount, tint, scaleMult);
            }
        }

        private static Vector2 RotateVector(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos).normalized;
        }

        public void AddFireRate(float amount)
        {
            fireRate = Mathf.Max(0.1f, fireRate + amount);
            SyncOrbitRing();
        }

        public void MultiplyFireRate(float multiplier)
        {
            if (multiplier <= 0f) return;
            fireRate = Mathf.Max(0.1f, fireRate * multiplier);
            SyncOrbitRing();
        }

        public void AddDamage(float amount)
        {
            bulletDamage = Mathf.Max(1f, bulletDamage + amount);
            SyncOrbitRing();
        }

        public void MultiplyDamage(float multiplier)
        {
            if (multiplier <= 0f) return;
            bulletDamage = Mathf.Max(1f, bulletDamage * multiplier);
            SyncOrbitRing();
        }

        public void AddAttackRange(float amount)
        {
            attackRange = Mathf.Max(0.5f, attackRange + amount);
            SyncOrbitRing();
        }

        private void OnDrawGizmosSelected()
        {
            if (!showRangeGizmo) return;
            Vector3 center = firePoint != null ? firePoint.position : transform.position;
            Gizmos.color = new Color(0f, 0.9f, 1f, 0.7f);
            Gizmos.DrawWireSphere(center, attackRange);
        }
    }
}
