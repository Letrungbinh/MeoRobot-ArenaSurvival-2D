using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Spawns pooled street pickups around Cyber-Cat:
    /// - Weapon Crates (Spread Shotgun, Piercing Laser, 360° Nova Ring)
    /// - Utility Power-ups (Magnet, Protective Shield, Medkit Heal)
    /// Also gives defeated Zombies a bonus drop chance.
    /// </summary>
    public class PickupSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerController playerController;

        [Header("Utility Pool Tags")]
        [SerializeField] private string magnetPoolTag = "Pickup_Magnet";
        [SerializeField] private string shieldPoolTag = "Pickup_Shield";
        [SerializeField] private string healPoolTag = "Pickup_Heal";

        [Header("Weapon Crate Pool Tags")]
        [SerializeField] private string shotgunPoolTag = "Pickup_Shotgun";
        [SerializeField] private string laserPoolTag = "Pickup_Laser";
        [SerializeField] private string novaPoolTag = "Pickup_Nova";

        [Header("Periodic Street Spawning")]
        [Tooltip("Delay before the guaranteed first Weapon Crate spawns nearby.")]
        [Min(1f)]
        [SerializeField] private float firstSpawnDelay = 4f;

        [Tooltip("Seconds between periodic street pickup spawns.")]
        [Min(2f)]
        [SerializeField] private float spawnInterval = 9.5f;

        [Min(2f)]
        [SerializeField] private float minSpawnRadius = 5.0f;

        [Min(3f)]
        [SerializeField] private float maxSpawnRadius = 10.5f;

        [Min(1)]
        [SerializeField] private int maxActivePickups = 8;

        [Header("Bonus Zombie Drop")]
        [Range(0f, 0.25f)]
        [SerializeField] private float enemyDropChance = 0.055f;

        [Header("Category Balance")]
        [Tooltip("Chance that a spawned pickup is a Weapon Crate instead of a Utility item.")]
        [Range(0f, 1f)]
        [SerializeField] private float weaponCrateChance = 0.55f;

        [Header("Utility Drop Weights")]
        [Range(0f, 1f)]
        [SerializeField] private float magnetWeight = 0.35f;

        [Range(0f, 1f)]
        [SerializeField] private float shieldWeight = 0.40f;

        [Range(0f, 1f)]
        [SerializeField] private float healWeight = 0.25f;

        private AutoWeapon _autoWeapon;
        private float _spawnTimer;
        private int _activePickups;
        private bool _spawnedFirstWeapon;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = FindAnyObjectByType<PlayerController>();
            }

            if (playerController != null)
            {
                _autoWeapon = playerController.GetComponent<AutoWeapon>();
            }

            _spawnTimer = firstSpawnDelay;
        }

        private void OnEnable()
        {
            ArenaPickup.OnAnyPickupReturned += HandlePickupReturned;
            EnemyController.OnAnyEnemyKilled += HandleEnemyKilled;
        }

        private void OnDisable()
        {
            ArenaPickup.OnAnyPickupReturned -= HandlePickupReturned;
            EnemyController.OnAnyEnemyKilled -= HandleEnemyKilled;
        }

        private void HandlePickupReturned(ArenaPickup _)
        {
            _activePickups = Mathf.Max(0, _activePickups - 1);
        }

        private void HandleEnemyKilled(EnemyController enemy)
        {
            if (enemy == null || _activePickups >= maxActivePickups)
            {
                return;
            }

            if (UnityEngine.Random.value <= enemyDropChance)
            {
                SpawnPickupAt(enemy.transform.position, forceWeapon: false);
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || playerController == null || playerController.IsDead)
            {
                return;
            }

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                if (_activePickups < maxActivePickups)
                {
                    bool forceWeapon = !_spawnedFirstWeapon;
                    Vector3 spawnPos = GetRingSpawnPosition(playerController.transform.position, forceWeapon ? 4.5f : minSpawnRadius, forceWeapon ? 6.5f : maxSpawnRadius);
                    if (SpawnPickupAt(spawnPos, forceWeapon))
                    {
                        _spawnedFirstWeapon = true;
                    }
                }

                _spawnTimer = spawnInterval;
            }
        }

        private static Vector3 GetRingSpawnPosition(Vector3 center, float minR, float maxR)
        {
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float radius = UnityEngine.Random.Range(minR, maxR);
            return new Vector3(center.x + Mathf.Cos(angle) * radius, center.y + Mathf.Sin(angle) * radius, 0f);
        }

        private bool SpawnPickupAt(Vector3 position, bool forceWeapon)
        {
            if (ObjectPooler.Instance == null)
            {
                return false;
            }

            string poolTag = (forceWeapon || UnityEngine.Random.value <= weaponCrateChance)
                ? ChooseWeaponPoolTag()
                : ChooseUtilityPoolTag();

            if (string.IsNullOrEmpty(poolTag) || !ObjectPooler.Instance.HasPool(poolTag))
            {
                poolTag = ChooseUtilityPoolTag();
                if (string.IsNullOrEmpty(poolTag) || !ObjectPooler.Instance.HasPool(poolTag))
                {
                    return false;
                }
            }

            GameObject obj = ObjectPooler.Instance.SpawnFromPool(poolTag, position, Quaternion.identity);
            if (obj == null)
            {
                return false;
            }

            if (obj.TryGetComponent(out ArenaPickup pickup))
            {
                pickup.Initialize(poolTag);
            }

            _activePickups++;
            return true;
        }

        private string ChooseWeaponPoolTag()
        {
            // Favor locked weapons first so the player quickly discovers all 3 new weapons!
            string[] allWeaponTags = { shotgunPoolTag, laserPoolTag, novaPoolTag };
            WeaponType[] allTypes = { WeaponType.SpreadShotgun, WeaponType.PiercingLaser, WeaponType.NovaRing };

            if (_autoWeapon != null)
            {
                int lockedCount = 0;
                for (int i = 0; i < allTypes.Length; i++)
                {
                    if (!_autoWeapon.IsWeaponUnlocked(allTypes[i]) && ObjectPooler.Instance.HasPool(allWeaponTags[i]))
                    {
                        lockedCount++;
                    }
                }

                if (lockedCount > 0 && UnityEngine.Random.value < 0.75f)
                {
                    int pick = UnityEngine.Random.Range(0, lockedCount);
                    for (int i = 0; i < allTypes.Length; i++)
                    {
                        if (!_autoWeapon.IsWeaponUnlocked(allTypes[i]) && ObjectPooler.Instance.HasPool(allWeaponTags[i]))
                        {
                            if (pick == 0) return allWeaponTags[i];
                            pick--;
                        }
                    }
                }
            }

            return allWeaponTags[UnityEngine.Random.Range(0, allWeaponTags.Length)];
        }

        private string ChooseUtilityPoolTag()
        {
            float dynamicHealWeight = healWeight;
            if (playerController != null && playerController.MaxHealth > 0f)
            {
                float hpRatio = playerController.CurrentHealth / playerController.MaxHealth;
                if (hpRatio < 0.6f) dynamicHealWeight *= 1.8f;
                else if (hpRatio >= 0.98f) dynamicHealWeight *= 0.25f;
            }

            float total = magnetWeight + shieldWeight + dynamicHealWeight;
            if (total <= 0.0001f) return magnetPoolTag;

            float roll = UnityEngine.Random.Range(0f, total);
            if (roll < magnetWeight) return magnetPoolTag;
            if (roll < magnetWeight + shieldWeight) return shieldPoolTag;
            return healPoolTag;
        }
    }
}
