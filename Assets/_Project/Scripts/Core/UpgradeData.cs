using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Supported player/weapon stat categories modifiable by UpgradeData cards.
    /// </summary>
    public enum UpgradeStatType
    {
        FireRate,
        Damage,
        MoveSpeed,
        MaxHealth,
        AttackRange
    }

    /// <summary>
    /// ScriptableObject defining a single roguelite upgrade card shown on level-up.
    /// </summary>
    [CreateAssetMenu(fileName = "Upgrade_New", menuName = "ArenaSurvival/Upgrade Data")]
    public class UpgradeData : ScriptableObject
    {
        [Header("Card Display")]
        [SerializeField] private string upgradeTitle = "Rapid Fire";

        [TextArea(2, 4)]
        [SerializeField] private string description = "Increases weapon fire rate by 20%.";

        [Tooltip("Short stat badge shown on the card (e.g., +20% FIRE RATE).")]
        [SerializeField] private string statBadge = "+20% FIRE RATE";

        [SerializeField] private Sprite icon;
        [SerializeField] private Color accentColor = new(0.98f, 0.80f, 0.08f, 1f);

        [Header("Effect")]
        [SerializeField] private UpgradeStatType statType = UpgradeStatType.FireRate;

        [Tooltip("When true, multiplies the stat by (1 + value), e.g. 0.2 = +20%. When false, adds flat value.")]
        [SerializeField] private bool isPercentage = true;

        [SerializeField] private float value = 0.20f;

        public string UpgradeTitle => upgradeTitle;
        public string Description => description;
        public string StatBadge => statBadge;
        public Sprite Icon => icon;
        public Color AccentColor => accentColor;
        public UpgradeStatType StatType => statType;
        public bool IsPercentage => isPercentage;
        public float Value => value;

        /// <summary>
        /// Applies this upgrade's stat modification to the player or their auto-weapon.
        /// </summary>
        public void Apply(PlayerController player, AutoWeapon weapon)
        {
            switch (statType)
            {
                case UpgradeStatType.FireRate:
                    if (weapon == null) return;
                    if (isPercentage) weapon.MultiplyFireRate(1f + value);
                    else weapon.AddFireRate(value);
                    break;

                case UpgradeStatType.Damage:
                    if (weapon == null) return;
                    if (isPercentage) weapon.MultiplyDamage(1f + value);
                    else weapon.AddDamage(value);
                    break;

                case UpgradeStatType.MoveSpeed:
                    if (player == null) return;
                    if (isPercentage) player.MultiplyMoveSpeed(1f + value);
                    else player.AddMoveSpeed(value);
                    break;

                case UpgradeStatType.MaxHealth:
                    if (player == null) return;
                    float healthGain = isPercentage ? player.MaxHealth * value : value;
                    player.IncreaseMaxHealth(healthGain, healAddedAmount: true);
                    break;

                case UpgradeStatType.AttackRange:
                    if (weapon == null) return;
                    float rangeGain = isPercentage ? weapon.AttackRange * value : value;
                    weapon.AddAttackRange(rangeGain);
                    break;
            }
        }
    }
}
