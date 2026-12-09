using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Weapon #4 (Orbit Orbs): Spins glowing plasma energy spheres in a circle around Cyber-Cat,
    /// slicing through nearby Zombies using Unity 6 zero-GC Physics2D.OverlapCircle queries.
    /// Scales orb count with Weapon Tier (3 to 8 orbs), spin speed with FireRate, and radius with AttackRange.
    /// </summary>
    public class OrbitEnergyRing : MonoBehaviour
    {
        private const int MaxOrbs = 8;

        [Header("Visuals")]
        [Tooltip("Glowing orb sprite assigned by ArenaWeaponsAndWinBuilder (falls back to Bullet sprite if empty).")]
        [SerializeField] private Sprite orbSprite;

        [Tooltip("Material for orb TrailRenderers (Sprites-Default).")]
        [SerializeField] private Material trailMaterial;

        [SerializeField] private int orbSortingOrder = 6;
        [SerializeField] private float orbVisualScale = 0.72f;

        [Header("Combat Tuning")]
        [SerializeField] private float baseOrbitRadius = 2.45f;
        [SerializeField] private float baseSpinDegreesPerSecond = 225f;
        [SerializeField] private float orbHitRadius = 0.50f;
        [SerializeField] private float hitCooldownPerEnemy = 0.30f;

        private readonly Transform[] _orbTransforms = new Transform[MaxOrbs];
        private readonly TrailRenderer[] _orbTrails = new TrailRenderer[MaxOrbs];
        private readonly Collider2D[] _hitBuffer = new Collider2D[20];
        private readonly Dictionary<GameObject, float> _enemyNextHitTime = new();
        private readonly List<GameObject> _staleKeys = new();

        private ContactFilter2D _enemyFilter;
        private Transform _ringRoot;
        private bool _isActive;
        private int _activeOrbCount;
        private float _orbitAngle;
        private float _currentDamage = 57.5f;
        private float _currentRadius = 2.45f;
        private float _currentSpinSpeed = 225f;
        private float _cleanupTimer;

        private void Awake()
        {
            BuildOrbPool();
        }

        private void BuildOrbPool()
        {
            Transform existingRoot = transform.Find("OrbitEnergyRingRoot");
            if (existingRoot != null)
            {
                Destroy(existingRoot.gameObject);
            }

            var rootGO = new GameObject("OrbitEnergyRingRoot");
            rootGO.transform.SetParent(transform, false);
            _ringRoot = rootGO.transform;

            Sprite spriteToUse = orbSprite != null ? orbSprite : CreateFallbackOrbSprite();
            Material matToUse = trailMaterial != null ? trailMaterial : new Material(Shader.Find("Sprites/Default"));

            Color orbCoreTint = new(1.00f, 0.90f, 0.32f, 1f);
            Color trailMid = new(0.22f, 0.85f, 1.00f, 0.85f);

            var trailGradient = new Gradient();
            trailGradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(orbCoreTint, 0.35f),
                    new GradientColorKey(trailMid, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.55f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                });

            for (int i = 0; i < MaxOrbs; i++)
            {
                var orbGO = new GameObject($"EnergyOrb_{i + 1}");
                orbGO.transform.SetParent(_ringRoot, false);
                orbGO.transform.localScale = Vector3.one * orbVisualScale;

                var sr = orbGO.AddComponent<SpriteRenderer>();
                sr.sprite = spriteToUse;
                sr.color = Color.white;
                sr.sortingOrder = orbSortingOrder;

                var trail = orbGO.AddComponent<TrailRenderer>();
                trail.time = 0.22f;
                trail.startWidth = 0.36f;
                trail.endWidth = 0.03f;
                trail.minVertexDistance = 0.06f;
                trail.autodestruct = false;
                trail.sortingOrder = orbSortingOrder - 1;
                trail.material = matToUse;
                trail.colorGradient = trailGradient;

                orbGO.SetActive(false);
                _orbTransforms[i] = orbGO.transform;
                _orbTrails[i] = trail;
            }
        }

        /// <summary>
        /// Activates, updates, or deactivates the rotating energy orbs around the player.
        /// </summary>
        public void ConfigureRing(
            bool active,
            int tier,
            float damage,
            float fireRateMultiplier,
            float radiusBonus,
            LayerMask enemyLayer)
        {
            bool wasActive = _isActive;
            _isActive = active;

            _enemyFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = enemyLayer,
                useTriggers = true
            };

            if (!active)
            {
                _activeOrbCount = 0;
                for (int i = 0; i < MaxOrbs; i++)
                {
                    if (_orbTransforms[i] != null && _orbTransforms[i].gameObject.activeSelf)
                    {
                        if (_orbTrails[i] != null) _orbTrails[i].Clear();
                        _orbTransforms[i].gameObject.SetActive(false);
                    }
                }

                return;
            }

            // Tier 1 -> 3 orbs, Tier 2 -> 4, Tier 3 -> 5, Tier 4 -> 6, Tier 5 -> 8
            int targetCount = tier switch
            {
                >= 5 => 8,
                4 => 6,
                3 => 5,
                2 => 4,
                _ => 3
            };

            _activeOrbCount = Mathf.Clamp(targetCount, 1, MaxOrbs);
            _currentDamage = Mathf.Max(5f, damage);
            _currentSpinSpeed = baseSpinDegreesPerSecond * Mathf.Clamp(fireRateMultiplier, 0.6f, 2.8f);
            _currentRadius = Mathf.Clamp(baseOrbitRadius + radiusBonus, 1.9f, 4.4f);

            UpdateOrbPositions(snapImmediate: !wasActive);

            for (int i = 0; i < MaxOrbs; i++)
            {
                bool shouldEnable = i < _activeOrbCount;
                GameObject orbGO = _orbTransforms[i].gameObject;
                if (orbGO.activeSelf != shouldEnable)
                {
                    orbGO.SetActive(shouldEnable);
                    if (_orbTrails[i] != null) _orbTrails[i].Clear();
                }
            }
        }

        private void Update()
        {
            if (!_isActive || _activeOrbCount <= 0 || Time.timeScale <= 0f)
            {
                return;
            }

            _orbitAngle = (_orbitAngle + _currentSpinSpeed * Time.deltaTime) % 360f;
            UpdateOrbPositions(snapImmediate: false);

            // Periodically prune expired hit cooldown entries
            _cleanupTimer -= Time.deltaTime;
            if (_cleanupTimer <= 0f)
            {
                _cleanupTimer = 2f;
                PruneExpiredCooldowns();
            }
        }

        private void FixedUpdate()
        {
            if (!_isActive || _activeOrbCount <= 0 || Time.timeScale <= 0f)
            {
                return;
            }

            float now = Time.time;

            for (int i = 0; i < _activeOrbCount; i++)
            {
                Transform orb = _orbTransforms[i];
                if (orb == null || !orb.gameObject.activeInHierarchy) continue;

                Vector2 orbPos = orb.position;
                int hitCount = Physics2D.OverlapCircle(orbPos, orbHitRadius, _enemyFilter, _hitBuffer);

                for (int h = 0; h < hitCount; h++)
                {
                    Collider2D col = _hitBuffer[h];
                    if (col == null || !col.gameObject.activeInHierarchy) continue;

                    GameObject enemyGO = col.gameObject;
                    if (_enemyNextHitTime.TryGetValue(enemyGO, out float nextAllowed) && now < nextAllowed)
                    {
                        continue;
                    }

                    _enemyNextHitTime[enemyGO] = now + hitCooldownPerEnemy;

                    if (col.TryGetComponent(out IDamageable damageable))
                    {
                        damageable.TakeDamage(_currentDamage);
                    }
                    else
                    {
                        IDamageable parentDmg = col.GetComponentInParent<IDamageable>();
                        parentDmg?.TakeDamage(_currentDamage);
                    }

                    VFXManager.Instance?.PlayBulletHit(orbPos);
                }
            }
        }

        private void UpdateOrbPositions(bool snapImmediate)
        {
            float angleStep = 360f / Mathf.Max(1, _activeOrbCount);
            float pulse = 1f + Mathf.Sin(Time.time * 10f) * 0.08f;

            for (int i = 0; i < _activeOrbCount; i++)
            {
                Transform orb = _orbTransforms[i];
                if (orb == null) continue;

                float rad = (_orbitAngle + i * angleStep) * Mathf.Deg2Rad;
                Vector3 localPos = new(Mathf.Cos(rad) * _currentRadius, Mathf.Sin(rad) * _currentRadius, 0f);
                orb.localPosition = localPos;
                orb.localScale = Vector3.one * (orbVisualScale * pulse);
                orb.Rotate(0f, 0f, -360f * Time.deltaTime);

                if (snapImmediate && _orbTrails[i] != null)
                {
                    _orbTrails[i].Clear();
                }
            }
        }

        private void PruneExpiredCooldowns()
        {
            if (_enemyNextHitTime.Count == 0) return;

            _staleKeys.Clear();
            float now = Time.time;
            foreach (KeyValuePair<GameObject, float> kvp in _enemyNextHitTime)
            {
                if (kvp.Key == null || !kvp.Key.activeInHierarchy || now >= kvp.Value)
                {
                    _staleKeys.Add(kvp.Key);
                }
            }

            for (int i = 0; i < _staleKeys.Count; i++)
            {
                _enemyNextHitTime.Remove(_staleKeys[i]);
            }
        }

        private static Sprite CreateFallbackOrbSprite()
        {
            const int s = 32;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / 15f;
                    if (r >= 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        Color col = r < 0.45f ? Color.white : new Color(1f, 0.86f, 0.22f, Mathf.Clamp01(1f - r));
                        tex.SetPixel(x, y, col);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 32f);
        }
    }
}
