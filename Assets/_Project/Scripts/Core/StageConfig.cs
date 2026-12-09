using System;
using UnityEngine;

namespace ArenaSurvival
{
    /// <summary>
    /// Data definition for each playable stage (atmosphere tint, pacing, zombie difficulty, and Boss toggle).
    /// </summary>
    [Serializable]
    public class StageDefinition
    {
        public string stageCode = "MÀN 1";
        public string stageName = "PHỐ HOÀNG HÔN";
        public string goalSubtitle = "SỐNG SÓT 01:00";

        [Header("Duration / Boss Trigger")]
        [Tooltip("For normal stages: survival time to clear. For Boss stage: time until Boss arrives.")]
        public float durationSeconds = 60f;
        public bool hasBoss = false;

        [Header("Difficulty Tuning")]
        public float enemyHealthMultiplier = 1.0f;
        public float enemySpeedMultiplier = 1.0f;
        public float spawnIntervalMultiplier = 1.0f;
        public int extraBatchSize = 0;

        [Header("Visual Atmosphere")]
        public Color floorTint = Color.white;
        public Color cameraBgColor = new(0.09f, 0.11f, 0.15f, 1f);
        public Color accentColor = new(0.13f, 0.83f, 0.93f, 1f);
    }

    /// <summary>
    /// Holds the active stage selection across scene reloads (Stage 1 -> Stage 2 -> Stage 3 Boss).
    /// </summary>
    public static class StageSession
    {
        public const int TotalStages = 3;

        private static int _selectedStageIndex;

        public static int SelectedStageIndex
        {
            get => Mathf.Clamp(_selectedStageIndex, 0, TotalStages - 1);
            set => _selectedStageIndex = Mathf.Clamp(value, 0, TotalStages - 1);
        }

        public static bool HasNextStage => SelectedStageIndex < TotalStages - 1;

        public static StageDefinition[] CreateDefaultStages()
        {
            return new[]
            {
                new StageDefinition
                {
                    stageCode = "MÀN 1",
                    stageName = "PHỐ HOÀNG HÔN",
                    goalSubtitle = "SỐNG SÓT 01:00",
                    durationSeconds = 60f,
                    hasBoss = false,
                    enemyHealthMultiplier = 1.0f,
                    enemySpeedMultiplier = 1.0f,
                    spawnIntervalMultiplier = 1.0f,
                    extraBatchSize = 0,
                    floorTint = Color.white,
                    cameraBgColor = new Color(0.09f, 0.11f, 0.15f, 1f),
                    accentColor = new Color(0.13f, 0.83f, 0.93f, 1f)
                },
                new StageDefinition
                {
                    stageCode = "MÀN 2",
                    stageName = "ĐÊM NEON",
                    goalSubtitle = "SỐNG SÓT 01:15",
                    durationSeconds = 75f,
                    hasBoss = false,
                    enemyHealthMultiplier = 1.45f,
                    enemySpeedMultiplier = 1.16f,
                    spawnIntervalMultiplier = 0.82f,
                    extraBatchSize = 1,
                    floorTint = new Color(0.76f, 0.83f, 1.00f, 1f),
                    cameraBgColor = new Color(0.05f, 0.07f, 0.14f, 1f),
                    accentColor = new Color(0.66f, 0.38f, 0.98f, 1f)
                },
                new StageDefinition
                {
                    stageCode = "MÀN 3",
                    stageName = "TRĂNG MÁU",
                    goalSubtitle = "HẠ TRÙM ZOMBIE",
                    durationSeconds = 45f,
                    hasBoss = true,
                    enemyHealthMultiplier = 1.75f,
                    enemySpeedMultiplier = 1.22f,
                    spawnIntervalMultiplier = 0.78f,
                    extraBatchSize = 1,
                    floorTint = new Color(1.00f, 0.74f, 0.72f, 1f),
                    cameraBgColor = new Color(0.14f, 0.05f, 0.07f, 1f),
                    accentColor = new Color(0.96f, 0.28f, 0.30f, 1f)
                }
            };
        }
    }
}
