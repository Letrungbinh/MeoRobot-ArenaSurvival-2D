using System;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Manages 3 progressive stages (Downtown Dusk, Neon Midnight, Blood Moon Boss),
    /// spawns pooled zombies off-screen, shifts stage visual atmosphere, and triggers
    /// the Stage 3 Zombie Titan Boss encounter.
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private SpriteRenderer arenaFloorRenderer;

        [Header("Pooling & Boss")]
        [SerializeField] private string enemyPoolTag = "Enemy";
        [SerializeField] private GameObject bossPrefab;

        [Header("Stages (3 Stages — Stage 3 Has Final Boss)")]
        [SerializeField] private StageDefinition[] stages;

        [Header("Base Spawn Pacing")]
        [Min(0.1f)]
        [SerializeField] private float initialSpawnInterval = 1.55f;

        [Min(0.1f)]
        [SerializeField] private float minSpawnInterval = 0.35f;

        [Min(0f)]
        [SerializeField] private float spawnIntervalDecayPerMinute = 0.55f;

        [Min(1)]
        [SerializeField] private int initialBatchSize = 1;

        [Min(1)]
        [SerializeField] private int maxBatchSize = 5;

        [Min(5f)]
        [SerializeField] private float secondsPerBatchIncrease = 35f;

        [Min(1)]
        [SerializeField] private int maxActiveEnemies = 80;

        [Header("Base Difficulty Scaling")]
        [Min(0f)]
        [SerializeField] private float healthScalePerMinute = 0.35f;

        [Min(0f)]
        [SerializeField] private float speedScalePerMinute = 0.08f;

        [Min(1f)]
        [SerializeField] private float maxSpeedMultiplier = 1.75f;

        [Header("Off-Screen Margin")]
        [Min(0.25f)]
        [SerializeField] private float spawnMargin = 1.5f;

        public event Action OnVictoryReached;
        public event Action<string> OnBossWarningTriggered;

        private PlayerController _playerController;
        private StageDefinition _activeStage;
        private float _elapsedTime;
        private float _spawnTimer;
        private int _activeEnemies;
        private bool _bossSpawned;
        private bool _hasWon;

        public float ElapsedTime => _elapsedTime;
        public float WinSurvivalSeconds => _activeStage != null ? _activeStage.durationSeconds : 60f;
        public StageDefinition ActiveStage => _activeStage;
        public int ActiveStageIndex => StageSession.SelectedStageIndex;
        public bool IsBossStage => _activeStage != null && _activeStage.hasBoss;
        public bool IsBossActive => _bossSpawned && !_hasWon;
        public bool HasWon => _hasWon;
        public int ActiveEnemyCount => _activeEnemies;
        public int CurrentWave => Mathf.FloorToInt(_elapsedTime / 25f) + 1;

        private void Awake()
        {
            if (stages == null || stages.Length < StageSession.TotalStages)
            {
                stages = StageSession.CreateDefaultStages();
            }

            if (playerTransform == null)
            {
                _playerController = FindAnyObjectByType<PlayerController>();
                if (_playerController != null) playerTransform = _playerController.transform;
            }
            else
            {
                _playerController = playerTransform.GetComponent<PlayerController>();
            }

            if (targetCamera == null) targetCamera = Camera.main;

            if (arenaFloorRenderer == null)
            {
                GameObject floor = GameObject.Find("ArenaFloor");
                if (floor != null) arenaFloorRenderer = floor.GetComponent<SpriteRenderer>();
            }

            ApplyStage(StageSession.SelectedStageIndex);
            _spawnTimer = 0.5f;
        }

        private void OnEnable()
        {
            EnemyController.OnAnyEnemyKilled += HandleEnemyKilled;
            BossController.OnBossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            EnemyController.OnAnyEnemyKilled -= HandleEnemyKilled;
            BossController.OnBossDefeated -= HandleBossDefeated;
        }

        public StageDefinition GetStageDefinition(int index)
        {
            if (stages == null || stages.Length == 0)
            {
                stages = StageSession.CreateDefaultStages();
            }

            int clamped = Mathf.Clamp(index, 0, stages.Length - 1);
            return stages[clamped];
        }

        /// <summary>
        /// Updates active stage settings and shifts the live city street tint/atmosphere immediately
        /// (also used by the Lobby stage selector for instant visual preview).
        /// </summary>
        public void ApplyStage(int stageIndex)
        {
            StageSession.SelectedStageIndex = stageIndex;
            _activeStage = GetStageDefinition(stageIndex);

            if (arenaFloorRenderer != null)
            {
                arenaFloorRenderer.color = _activeStage.floorTint;
            }

            if (targetCamera != null)
            {
                targetCamera.backgroundColor = _activeStage.cameraBgColor;
            }
        }

        private void HandleEnemyKilled(EnemyController _)
        {
            _activeEnemies = Mathf.Max(0, _activeEnemies - 1);
        }

        private void HandleBossDefeated()
        {
            if (_hasWon) return;
            _hasWon = true;
            OnVictoryReached?.Invoke();
        }

        private void Update()
        {
            if (_hasWon || Time.timeScale <= 0f || playerTransform == null)
            {
                return;
            }

            if (_playerController != null && _playerController.IsDead)
            {
                return;
            }

            _elapsedTime += Time.deltaTime;

            if (_activeStage != null && _elapsedTime >= _activeStage.durationSeconds)
            {
                if (_activeStage.hasBoss)
                {
                    if (!_bossSpawned)
                    {
                        SpawnStageBoss();
                    }
                }
                else
                {
                    _elapsedTime = _activeStage.durationSeconds;
                    _hasWon = true;
                    OnVictoryReached?.Invoke();
                    return;
                }
            }

            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f)
            {
                SpawnWaveBatch();
                _spawnTimer = GetCurrentSpawnInterval();
            }
        }

        private void SpawnStageBoss()
        {
            _bossSpawned = true;
            Vector3 bossPos = GetTopOffscreenPosition();
            GameObject bossObj = null;

            if (bossPrefab != null)
            {
                bossObj = Instantiate(bossPrefab, bossPos, Quaternion.identity);
            }
            else if (ObjectPooler.Instance != null && ObjectPooler.Instance.HasPool("Boss"))
            {
                bossObj = ObjectPooler.Instance.SpawnFromPool("Boss", bossPos, Quaternion.identity);
            }

            string bossName = "VUA ZOMBIE TITAN";
            if (bossObj != null && bossObj.TryGetComponent(out BossController boss))
            {
                boss.Initialize(playerTransform);
                bossName = boss.BossDisplayName;
            }

            CameraShake.Instance?.Shake(0.32f, 0.28f);
            SoundManager.Instance?.PlayBossWarning();
            OnBossWarningTriggered?.Invoke(bossName);
        }

        private float GetCurrentSpawnInterval()
        {
            float elapsedMinutes = _elapsedTime / 60f;
            float stageMult = _activeStage != null ? _activeStage.spawnIntervalMultiplier : 1f;
            float interval = (initialSpawnInterval * stageMult) - (elapsedMinutes * spawnIntervalDecayPerMinute);

            if (_bossSpawned)
            {
                // Slightly reduce minion flood during Boss fight so Boss mechanics shine cleanly
                interval *= 1.55f;
            }
            else if (_activeStage != null && (_activeStage.durationSeconds - _elapsedTime) <= 15f)
            {
                // Final 15-second climax rush before Stage Clear or Boss arrival
                interval *= 0.80f;
            }

            return Mathf.Max(minSpawnInterval, interval);
        }

        private int GetCurrentBatchSize()
        {
            int stageBonus = _activeStage != null ? _activeStage.extraBatchSize : 0;
            int timeBonus = Mathf.FloorToInt(_elapsedTime / secondsPerBatchIncrease);
            int cap = _bossSpawned ? Mathf.Max(2, maxBatchSize - 2) : maxBatchSize;
            return Mathf.Clamp(initialBatchSize + stageBonus + timeBonus, 1, cap);
        }

        private void SpawnWaveBatch()
        {
            if (ObjectPooler.Instance == null) return;

            int batchSize = GetCurrentBatchSize();
            float elapsedMinutes = _elapsedTime / 60f;
            float stageHp = _activeStage != null ? _activeStage.enemyHealthMultiplier : 1f;
            float stageSpd = _activeStage != null ? _activeStage.enemySpeedMultiplier : 1f;

            float healthMultiplier = stageHp * (1f + elapsedMinutes * healthScalePerMinute);
            float speedMultiplier = Mathf.Min(maxSpeedMultiplier, stageSpd * (1f + elapsedMinutes * speedScalePerMinute));

            for (int i = 0; i < batchSize; i++)
            {
                if (_activeEnemies >= maxActiveEnemies) break;

                Vector3 spawnPos = GetOffscreenSpawnPosition();
                GameObject enemyObj = ObjectPooler.Instance.SpawnFromPool(enemyPoolTag, spawnPos, Quaternion.identity);
                if (enemyObj == null) break;

                if (enemyObj.TryGetComponent(out EnemyController enemy))
                {
                    enemy.Initialize(playerTransform, healthMultiplier, speedMultiplier, enemyPoolTag);
                }

                _activeEnemies++;
            }
        }

        private Vector3 GetTopOffscreenPosition()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            Vector3 center = targetCamera != null ? targetCamera.transform.position : playerTransform.position;
            float halfHeight = targetCamera != null && targetCamera.orthographic ? targetCamera.orthographicSize : 7.2f;
            return new Vector3(center.x, center.y + halfHeight + spawnMargin + 0.8f, 0f);
        }

        private Vector3 GetOffscreenSpawnPosition()
        {
            if (targetCamera == null) targetCamera = Camera.main;

            Vector3 center = targetCamera != null ? targetCamera.transform.position : playerTransform.position;
            float halfHeight = targetCamera != null && targetCamera.orthographic ? targetCamera.orthographicSize : 7.2f;
            float aspect = targetCamera != null ? targetCamera.aspect : (16f / 9f);
            float halfWidth = halfHeight * aspect;

            float x = center.x;
            float y = center.y;
            int side = UnityEngine.Random.Range(0, 4);

            switch (side)
            {
                case 0:
                    x = center.x - halfWidth - spawnMargin;
                    y = UnityEngine.Random.Range(center.y - halfHeight - spawnMargin, center.y + halfHeight + spawnMargin);
                    break;
                case 1:
                    x = center.x + halfWidth + spawnMargin;
                    y = UnityEngine.Random.Range(center.y - halfHeight - spawnMargin, center.y + halfHeight + spawnMargin);
                    break;
                case 2:
                    x = UnityEngine.Random.Range(center.x - halfWidth - spawnMargin, center.x + halfWidth + spawnMargin);
                    y = center.y + halfHeight + spawnMargin;
                    break;
                default:
                    x = UnityEngine.Random.Range(center.x - halfWidth - spawnMargin, center.x + halfWidth + spawnMargin);
                    y = center.y - halfHeight - spawnMargin;
                    break;
            }

            return new Vector3(x, y, 0f);
        }
    }
}
