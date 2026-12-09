using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Tracks player EXP and level progression. On level-up, pauses gameplay (Time.timeScale = 0),
    /// draws up to 3 non-duplicate random UpgradeData cards, applies the chosen upgrade,
    /// and resumes gameplay (Time.timeScale = 1).
    /// </summary>
    public class ExperienceManager : MonoBehaviour
    {
        [Header("Gameplay References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private AutoWeapon autoWeapon;

        [Header("Level Progression")]
        [Tooltip("EXP required to advance from Level 1 to Level 2.")]
        [Min(10)]
        [SerializeField] private int baseExpRequired = 40;

        [Tooltip("Geometric multiplier for EXP required on each subsequent level.")]
        [Min(1.05f)]
        [SerializeField] private float expGrowthFactor = 1.35f;

        [Header("Upgrade Pool")]
        [Tooltip("All available UpgradeData ScriptableObjects that can be drawn on level-up.")]
        [SerializeField] private List<UpgradeData> availableUpgrades = new();

        [Tooltip("Number of distinct upgrade cards offered each level-up.")]
        [Min(1)]
        [SerializeField] private int choicesPerLevelUp = 3;

        private readonly List<UpgradeData> _shuffleBuffer = new();
        private readonly List<UpgradeData> _currentChoices = new();

        private int _currentLevel = 1;
        private int _currentExp;
        private int _expToNextLevel;
        private int _pendingLevelUps;
        private bool _isChoosingUpgrade;

        public int CurrentLevel => _currentLevel;
        public int CurrentExp => _currentExp;
        public int ExpToNextLevel => _expToNextLevel;
        public bool IsChoosingUpgrade => _isChoosingUpgrade;

        public event Action<int, int, int> OnExpChanged;
        public event Action<int, List<UpgradeData>> OnLevelUpChoicesReady;
        public event Action<UpgradeData> OnUpgradeApplied;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = FindAnyObjectByType<PlayerController>();
            }

            if (autoWeapon == null && playerController != null)
            {
                autoWeapon = playerController.GetComponent<AutoWeapon>();
            }

            _currentLevel = 1;
            _currentExp = 0;
            _expToNextLevel = CalculateExpRequired(_currentLevel);
        }

        private void OnEnable()
        {
            ExpGem.OnExpCollected += AddExperience;
        }

        private void OnDisable()
        {
            ExpGem.OnExpCollected -= AddExperience;
        }

        private void Start()
        {
            OnExpChanged?.Invoke(_currentExp, _expToNextLevel, _currentLevel);
        }

        private void OnDestroy()
        {
            if (_isChoosingUpgrade)
            {
                Time.timeScale = 1f;
            }
        }

        private int CalculateExpRequired(int level)
        {
            float scaled = baseExpRequired * Mathf.Pow(expGrowthFactor, Mathf.Max(0, level - 1));
            return Mathf.Max(10, Mathf.RoundToInt(scaled));
        }

        /// <summary>
        /// Adds EXP and triggers level-up upgrade selection whenever the threshold is reached.
        /// </summary>
        public void AddExperience(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            if (playerController != null && playerController.IsDead)
            {
                return;
            }

            _currentExp += amount;

            while (_currentExp >= _expToNextLevel)
            {
                _currentExp -= _expToNextLevel;
                _currentLevel++;
                _expToNextLevel = CalculateExpRequired(_currentLevel);
                _pendingLevelUps++;
            }

            OnExpChanged?.Invoke(_currentExp, _expToNextLevel, _currentLevel);

            if (_pendingLevelUps > 0 && !_isChoosingUpgrade)
            {
                PresentUpgradeChoices();
            }
        }

        private void PresentUpgradeChoices()
        {
            DrawUniqueUpgrades(_currentChoices);
            if (_currentChoices.Count == 0)
            {
                _pendingLevelUps = 0;
                return;
            }

            _isChoosingUpgrade = true;
            Time.timeScale = 0f;
            if (playerController != null)
            {
                VFXManager.Instance?.PlayLevelUpBurst(playerController.transform.position);
            }

            SoundManager.Instance?.PlayLevelUp();
            OnLevelUpChoicesReady?.Invoke(_currentLevel, _currentChoices);
        }

        private void DrawUniqueUpgrades(List<UpgradeData> output)
        {
            output.Clear();
            _shuffleBuffer.Clear();

            for (int i = 0; i < availableUpgrades.Count; i++)
            {
                UpgradeData upgrade = availableUpgrades[i];
                if (upgrade != null && !_shuffleBuffer.Contains(upgrade))
                {
                    _shuffleBuffer.Add(upgrade);
                }
            }

            int countToDraw = Mathf.Min(choicesPerLevelUp, _shuffleBuffer.Count);
            for (int i = 0; i < countToDraw; i++)
            {
                int swapIndex = UnityEngine.Random.Range(i, _shuffleBuffer.Count);
                (_shuffleBuffer[i], _shuffleBuffer[swapIndex]) = (_shuffleBuffer[swapIndex], _shuffleBuffer[i]);
                output.Add(_shuffleBuffer[i]);
            }
        }

        /// <summary>
        /// Applies the player's selected upgrade card and restores Time.timeScale = 1 when no pending levels remain.
        /// </summary>
        public void SelectUpgrade(UpgradeData chosenUpgrade)
        {
            if (!_isChoosingUpgrade || chosenUpgrade == null)
            {
                return;
            }

            chosenUpgrade.Apply(playerController, autoWeapon);
            _pendingLevelUps = Mathf.Max(0, _pendingLevelUps - 1);

            bool playerAlive = playerController == null || !playerController.IsDead;
            if (_pendingLevelUps > 0 && playerAlive)
            {
                OnUpgradeApplied?.Invoke(chosenUpgrade);
                PresentUpgradeChoices();
                return;
            }

            _isChoosingUpgrade = false;
            if (playerAlive)
            {
                Time.timeScale = 1f;
            }

            OnUpgradeApplied?.Invoke(chosenUpgrade);
        }
    }
}
