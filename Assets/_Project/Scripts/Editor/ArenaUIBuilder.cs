using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Editor
{
    /// <summary>
    /// Editor utility that imports TMP Essentials if missing, generates crisp 9-sliced UI sprites
    /// and distinct upgrade icons, creates the UpgradeData ScriptableObjects, and wires
    /// ExperienceManager + HUDCanvas (HUD, Level-Up Upgrade Panel, Game Over Panel) into MainGame.unity.
    /// </summary>
    public static class ArenaUIBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string UpgradesDir = "Assets/_Project/ScriptableObjects";
        private const string UiArtDir = "Assets/_Project/Art/UI";
        private const string IconsDir = "Assets/_Project/Art/Icons";
        private const string TmpDefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Tactical Neon-Slate Hybrid-Casual palette tokens
        private static readonly Color PanelBgDark = new(0.06f, 0.09f, 0.16f, 0.90f);
        private static readonly Color CardBgNormal = new(0.11f, 0.16f, 0.26f, 0.98f);
        private static readonly Color CardBgHover = new(0.16f, 0.23f, 0.36f, 1f);
        private static readonly Color CardBgPressed = new(0.08f, 0.12f, 0.20f, 1f);
        private static readonly Color OverlayDim = new(0.01f, 0.02f, 0.06f, 0.80f);
        private static readonly Color BarTrackBg = new(0.04f, 0.06f, 0.11f, 0.95f);

        private static readonly Color AccentCyan = new(0.22f, 0.74f, 0.97f, 1f);
        private static readonly Color AccentGold = new(0.98f, 0.80f, 0.08f, 1f);
        private static readonly Color AccentEmerald = new(0.13f, 0.77f, 0.37f, 1f);
        private static readonly Color AccentCrimson = new(0.94f, 0.27f, 0.27f, 1f);
        private static readonly Color AccentOrange = new(0.98f, 0.45f, 0.09f, 1f);
        private static readonly Color AccentViolet = new(0.66f, 0.33f, 0.97f, 1f);

        private static readonly Color TextPrimary = new(0.97f, 0.98f, 1.00f, 1f);
        private static readonly Color TextSecondary = new(0.74f, 0.80f, 0.89f, 1f);

        private static bool _waitingForTmpImport;

        [MenuItem("Tools/ArenaSurvival/Build Phase 3-4 Upgrades & HUD")]
        public static void BuildPhase3And4UI()
        {
            TMP_FontAsset font = FindTmpFont();
            if (font == null)
            {
                Debug.Log("[ArenaUIBuilder] Importing TMP Essential Resources automatically...");
                _waitingForTmpImport = true;
                AssetDatabase.importPackageCompleted -= HandleTmpPackageImported;
                AssetDatabase.importPackageCompleted += HandleTmpPackageImported;
                TMP_PackageResourceImporter.ImportResources(true, false, false);

                // In synchronous/batchmode contexts the import completes immediately; check now.
                AssetDatabase.Refresh();
                font = FindTmpFont();
                if (font != null)
                {
                    _waitingForTmpImport = false;
                    AssetDatabase.importPackageCompleted -= HandleTmpPackageImported;
                    BuildWithFont(font);
                }

                return;
            }

            BuildWithFont(font);
        }

        private static void HandleTmpPackageImported(string packageName)
        {
            if (!_waitingForTmpImport)
            {
                return;
            }

            _waitingForTmpImport = false;
            AssetDatabase.importPackageCompleted -= HandleTmpPackageImported;
            EditorApplication.delayCall += () =>
            {
                AssetDatabase.Refresh();
                BuildWithFont(FindTmpFont());
            };
        }

        private static TMP_FontAsset FindTmpFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath);
            if (font != null)
            {
                return font;
            }

            return TMP_Settings.defaultFontAsset;
        }

        private static void BuildWithFont(TMP_FontAsset font)
        {
            if (!File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Debug.LogWarning("[ArenaUIBuilder] MainGame.unity not found. Running ArenaSceneBuilder first...");
                ArenaSceneBuilder.BuildSceneAndPrefabs();
            }

            EnsureFolder(UpgradesDir);
            EnsureFolder(UiArtDir);
            EnsureFolder(IconsDir);

            Sprite roundedPanelSprite = CreateRoundedPanelSprite(UiArtDir + "/UI_RoundedPanel.png", 64, 14);
            Sprite solidFillSprite = CreateSolidSprite(UiArtDir + "/UI_BarFill.png", 16);

            Sprite iconFireRate = CreateLightningIcon(IconsDir + "/Icon_FireRate.png", AccentGold);
            Sprite iconDamage = CreateStarburstIcon(IconsDir + "/Icon_Damage.png", AccentOrange);
            Sprite iconMoveSpeed = CreateChevronIcon(IconsDir + "/Icon_MoveSpeed.png", AccentCyan);
            Sprite iconMaxHealth = CreateCrossIcon(IconsDir + "/Icon_MaxHealth.png", AccentCrimson);
            Sprite iconRange = CreateReticleIcon(IconsDir + "/Icon_AttackRange.png", AccentViolet);

            var upgrades = new List<UpgradeData>
            {
                CreateOrUpdateUpgradeAsset(
                    UpgradesDir + "/Upgrade_FireRate.asset",
                    "Rapid Fire",
                    "Fire bullets faster to shred approaching waves.",
                    "+20% FIRE RATE",
                    iconFireRate,
                    AccentGold,
                    UpgradeStatType.FireRate,
                    isPercentage: true,
                    value: 0.20f),

                CreateOrUpdateUpgradeAsset(
                    UpgradesDir + "/Upgrade_Damage.asset",
                    "Heavy Rounds",
                    "Supercharge every projectile for higher impact damage.",
                    "+25% DAMAGE",
                    iconDamage,
                    AccentOrange,
                    UpgradeStatType.Damage,
                    isPercentage: true,
                    value: 0.25f),

                CreateOrUpdateUpgradeAsset(
                    UpgradesDir + "/Upgrade_MoveSpeed.asset",
                    "Swift Boots",
                    "Move faster to kite swarms and scoop up EXP gems.",
                    "+15% MOVE SPEED",
                    iconMoveSpeed,
                    AccentCyan,
                    UpgradeStatType.MoveSpeed,
                    isPercentage: true,
                    value: 0.15f),

                CreateOrUpdateUpgradeAsset(
                    UpgradesDir + "/Upgrade_MaxHealth.asset",
                    "Vitality Core",
                    "Expand maximum health and immediately restore +25 HP.",
                    "+25 MAX HP",
                    iconMaxHealth,
                    AccentCrimson,
                    UpgradeStatType.MaxHealth,
                    isPercentage: false,
                    value: 25f),

                CreateOrUpdateUpgradeAsset(
                    UpgradesDir + "/Upgrade_AttackRange.asset",
                    "Eagle Eye",
                    "Extend auto-target acquisition range around your survivor.",
                    "+20% RANGE",
                    iconRange,
                    AccentViolet,
                    UpgradeStatType.AttackRange,
                    isPercentage: true,
                    value: 0.20f)
            };

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            AutoWeapon autoWeapon = player != null ? player.GetComponent<AutoWeapon>() : Object.FindAnyObjectByType<AutoWeapon>();
            WaveSpawner waveSpawner = Object.FindAnyObjectByType<WaveSpawner>();

            ExperienceManager expManager = BuildExperienceManager(player, autoWeapon, upgrades);
            EnsureSingleEventSystem();
            HUDManager hudManager = BuildHUDCanvas(
                font,
                roundedPanelSprite,
                solidFillSprite,
                player,
                waveSpawner,
                expManager);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[ArenaUIBuilder] Verify => Font={(font != null ? font.name : "NULL")}, " +
                $"Upgrades={upgrades.Count}, ExpManager={expManager != null}, HUDManager={hudManager != null}, " +
                $"EventSystems={Object.FindObjectsByType<EventSystem>().Length}");
            Debug.Log("[ArenaUIBuilder] Successfully built Phase 3-4 UpgradeData assets, ExperienceManager, and HUDCanvas in MainGame.unity.");
        }

        private static ExperienceManager BuildExperienceManager(
            PlayerController player,
            AutoWeapon weapon,
            List<UpgradeData> upgrades)
        {
            ExperienceManager existing = Object.FindAnyObjectByType<ExperienceManager>();
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var go = new GameObject("ExperienceManager");
            var expManager = go.AddComponent<ExperienceManager>();

            var so = new SerializedObject(expManager);
            so.FindProperty("playerController").objectReferenceValue = player;
            so.FindProperty("autoWeapon").objectReferenceValue = weapon;
            so.FindProperty("baseExpRequired").intValue = 40;
            so.FindProperty("expGrowthFactor").floatValue = 1.35f;
            so.FindProperty("choicesPerLevelUp").intValue = 3;

            SerializedProperty listProp = so.FindProperty("availableUpgrades");
            listProp.arraySize = upgrades.Count;
            for (int i = 0; i < upgrades.Count; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = upgrades[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return expManager;
        }

        private static void EnsureSingleEventSystem()
        {
            EventSystem[] existing = Object.FindObjectsByType<EventSystem>();
            for (int i = 0; i < existing.Length; i++)
            {
                Object.DestroyImmediate(existing[i].gameObject);
            }

            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<StandaloneInputModule>();
        }

        private static HUDManager BuildHUDCanvas(
            TMP_FontAsset font,
            Sprite roundedSprite,
            Sprite fillSprite,
            PlayerController player,
            WaveSpawner waveSpawner,
            ExperienceManager expManager)
        {
            GameObject oldCanvas = GameObject.Find("HUDCanvas");
            if (oldCanvas != null)
            {
                Object.DestroyImmediate(oldCanvas);
            }

            var canvasGO = new GameObject("HUDCanvas");
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var hudManager = canvasGO.AddComponent<HUDManager>();

            // 1. Full-width top EXP bar
            RectTransform expRoot = CreateRect("ExpBarRoot", canvasGO.transform);
            SetAnchorStretchTop(expRoot, height: 22f, topOffset: 0f);
            var expTrackImg = AddImage(expRoot.gameObject, fillSprite, BarTrackBg, raycastTarget: false);
            expTrackImg.type = UnityEngine.UI.Image.Type.Simple;

            RectTransform expFillRect = CreateRect("ExpFill", expRoot);
            SetAnchorStretchAll(expFillRect, 0f, 0f, 0f, 0f);
            UnityEngine.UI.Image expFillImage = AddImage(expFillRect.gameObject, fillSprite, AccentEmerald, raycastTarget: false);
            expFillImage.type = UnityEngine.UI.Image.Type.Filled;
            expFillImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            expFillImage.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            expFillImage.fillAmount = 0f;

            // Level badge sitting neatly at top-left below EXP strip
            RectTransform levelBadge = CreateRect("LevelBadge", canvasGO.transform);
            SetAnchorTopLeft(levelBadge, new Vector2(32f, -38f), new Vector2(116f, 44f));
            AddSlicedImage(levelBadge.gameObject, roundedSprite, PanelBgDark, raycastTarget: false);
            TMP_Text levelText = CreateTMP("LevelText", levelBadge, "LV 1", 24f, FontStyles.Bold, AccentGold, TextAlignmentOptions.Center, font);
            SetAnchorStretchAll(levelText.rectTransform, 8f, 8f, 4f, 4f);

            // 2. Top-Left Health Bar pill next to Level badge
            RectTransform hpPanel = CreateRect("HealthPanel", canvasGO.transform);
            SetAnchorTopLeft(hpPanel, new Vector2(160f, -38f), new Vector2(340f, 44f));
            AddSlicedImage(hpPanel.gameObject, roundedSprite, PanelBgDark, raycastTarget: false);

            RectTransform hpTrack = CreateRect("HealthTrack", hpPanel);
            SetAnchorStretchAll(hpTrack, 8f, 8f, 8f, 8f);
            AddImage(hpTrack.gameObject, fillSprite, BarTrackBg, raycastTarget: false);

            RectTransform hpFillRect = CreateRect("HealthFill", hpTrack);
            SetAnchorStretchAll(hpFillRect, 0f, 0f, 0f, 0f);
            UnityEngine.UI.Image healthFillImage = AddImage(hpFillRect.gameObject, fillSprite, AccentCrimson, raycastTarget: false);
            healthFillImage.type = UnityEngine.UI.Image.Type.Filled;
            healthFillImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            healthFillImage.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            healthFillImage.fillAmount = 1f;

            TMP_Text healthValueText = CreateTMP("HealthValueText", hpPanel, "100 / 100", 22f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            SetAnchorStretchAll(healthValueText.rectTransform, 10f, 10f, 4f, 4f);

            // 3. Top-Center Survival Clock & Wave badge
            RectTransform timerPanel = CreateRect("TimerPanel", canvasGO.transform);
            SetAnchorTopCenter(timerPanel, new Vector2(0f, -34f), new Vector2(240f, 92f));
            AddSlicedImage(timerPanel.gameObject, roundedSprite, PanelBgDark, raycastTarget: false);

            TMP_Text timerText = CreateTMP("TimerText", timerPanel, "00:00", 46f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            SetAnchorTopCenter(timerText.rectTransform, new Vector2(0f, -6f), new Vector2(220f, 54f));

            TMP_Text waveText = CreateTMP("WaveText", timerPanel, "WAVE 1", 20f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center, font);
            SetAnchorTopCenter(waveText.rectTransform, new Vector2(0f, -58f), new Vector2(220f, 28f));

            // 4. Top-Right Kill Counter pill
            RectTransform killsPanel = CreateRect("KillsPanel", canvasGO.transform);
            SetAnchorTopRight(killsPanel, new Vector2(-32f, -38f), new Vector2(220f, 44f));
            AddSlicedImage(killsPanel.gameObject, roundedSprite, PanelBgDark, raycastTarget: false);
            TMP_Text killCountText = CreateTMP("KillCountText", killsPanel, "KILLS  0", 24f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            SetAnchorStretchAll(killCountText.rectTransform, 12f, 12f, 4f, 4f);

            // 5. Level-Up Upgrade Modal
            RectTransform upgradeOverlay = CreateRect("UpgradePanel", canvasGO.transform);
            SetAnchorStretchAll(upgradeOverlay, 0f, 0f, 0f, 0f);
            AddImage(upgradeOverlay.gameObject, fillSprite, OverlayDim, raycastTarget: true);

            TMP_Text levelUpHeaderText = CreateTMP(
                "LevelUpHeader", upgradeOverlay, "LEVEL 2 — CHOOSE AN UPGRADE",
                46f, FontStyles.Bold, AccentGold, TextAlignmentOptions.Center, font);
            SetAnchorCenter(levelUpHeaderText.rectTransform, new Vector2(0f, 300f), new Vector2(1100f, 68f));

            TMP_Text levelUpSub = CreateTMP(
                "LevelUpSubtitle", upgradeOverlay, "Click a card to enhance your survivor and resume combat",
                22f, FontStyles.Normal, TextSecondary, TextAlignmentOptions.Center, font);
            SetAnchorCenter(levelUpSub.rectTransform, new Vector2(0f, 248f), new Vector2(960f, 36f));

            RectTransform cardsContainer = CreateRect("CardsContainer", upgradeOverlay);
            SetAnchorCenter(cardsContainer, new Vector2(0f, -30f), new Vector2(1240f, 480f));
            var hlg = cardsContainer.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 36f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var cardList = new List<UpgradeCardUI>(3);
            for (int i = 0; i < 3; i++)
            {
                cardList.Add(CreateUpgradeCard($"UpgradeCard_{i + 1}", cardsContainer, roundedSprite, fillSprite, font));
            }

            upgradeOverlay.gameObject.SetActive(false);

            // 6. Game Over Modal
            RectTransform gameOverOverlay = CreateRect("GameOverPanel", canvasGO.transform);
            SetAnchorStretchAll(gameOverOverlay, 0f, 0f, 0f, 0f);
            AddImage(gameOverOverlay.gameObject, fillSprite, new Color(0.01f, 0.02f, 0.05f, 0.86f), raycastTarget: true);

            RectTransform gameOverBox = CreateRect("GameOverCard", gameOverOverlay);
            SetAnchorCenter(gameOverBox, Vector2.zero, new Vector2(620f, 470f));
            AddSlicedImage(gameOverBox.gameObject, roundedSprite, CardBgNormal, raycastTarget: false);

            RectTransform goAccent = CreateRect("TopAccent", gameOverBox);
            SetAnchorStretchTop(goAccent, height: 10f, topOffset: 0f);
            AddImage(goAccent.gameObject, fillSprite, AccentCrimson, raycastTarget: false);

            TMP_Text goTitle = CreateTMP("GameOverTitle", gameOverBox, "GAME OVER", 54f, FontStyles.Bold, AccentCrimson, TextAlignmentOptions.Center, font);
            SetAnchorTopCenter(goTitle.rectTransform, new Vector2(0f, -44f), new Vector2(540f, 68f));

            TMP_Text finalTimeText = CreateTMP("FinalTimeText", gameOverBox, "SURVIVED   00:00", 28f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            SetAnchorTopCenter(finalTimeText.rectTransform, new Vector2(0f, -148f), new Vector2(540f, 42f));

            TMP_Text finalKillsText = CreateTMP("FinalKillsText", gameOverBox, "ENEMIES DEFEATED   0", 26f, FontStyles.Normal, TextSecondary, TextAlignmentOptions.Center, font);
            SetAnchorTopCenter(finalKillsText.rectTransform, new Vector2(0f, -204f), new Vector2(540f, 38f));

            TMP_Text finalLevelText = CreateTMP("FinalLevelText", gameOverBox, "LEVEL REACHED   1", 26f, FontStyles.Normal, TextSecondary, TextAlignmentOptions.Center, font);
            SetAnchorTopCenter(finalLevelText.rectTransform, new Vector2(0f, -252f), new Vector2(540f, 38f));

            RectTransform restartRect = CreateRect("RestartButton", gameOverBox);
            SetAnchorBottomCenter(restartRect, new Vector2(0f, 48f), new Vector2(300f, 72f));
            UnityEngine.UI.Image restartImg = AddSlicedImage(restartRect.gameObject, roundedSprite, AccentCyan, raycastTarget: true);
            var restartBtn = restartRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            restartBtn.targetGraphic = restartImg;
            restartBtn.colors = BuildButtonColors(AccentCyan, new Color(0.42f, 0.84f, 1f, 1f), new Color(0.12f, 0.56f, 0.80f, 1f));

            TMP_Text restartLabel = CreateTMP("RestartLabel", restartRect, "RESTART", 30f, FontStyles.Bold, new Color(0.04f, 0.08f, 0.14f, 1f), TextAlignmentOptions.Center, font);
            SetAnchorStretchAll(restartLabel.rectTransform, 12f, 12f, 8f, 8f);

            gameOverOverlay.gameObject.SetActive(false);

            // Wire HUDManager serialized fields
            var so = new SerializedObject(hudManager);
            so.FindProperty("playerController").objectReferenceValue = player;
            so.FindProperty("waveSpawner").objectReferenceValue = waveSpawner;
            so.FindProperty("experienceManager").objectReferenceValue = expManager;
            so.FindProperty("timerText").objectReferenceValue = timerText;
            so.FindProperty("waveText").objectReferenceValue = waveText;
            so.FindProperty("killCountText").objectReferenceValue = killCountText;
            so.FindProperty("healthFillImage").objectReferenceValue = healthFillImage;
            so.FindProperty("healthValueText").objectReferenceValue = healthValueText;
            so.FindProperty("expFillImage").objectReferenceValue = expFillImage;
            so.FindProperty("levelText").objectReferenceValue = levelText;
            so.FindProperty("upgradePanelRoot").objectReferenceValue = upgradeOverlay.gameObject;
            so.FindProperty("levelUpHeaderText").objectReferenceValue = levelUpHeaderText;

            SerializedProperty cardsProp = so.FindProperty("upgradeCards");
            cardsProp.arraySize = cardList.Count;
            for (int i = 0; i < cardList.Count; i++)
            {
                cardsProp.GetArrayElementAtIndex(i).objectReferenceValue = cardList[i];
            }

            so.FindProperty("gameOverPanelRoot").objectReferenceValue = gameOverOverlay.gameObject;
            so.FindProperty("finalTimeText").objectReferenceValue = finalTimeText;
            so.FindProperty("finalKillsText").objectReferenceValue = finalKillsText;
            so.FindProperty("finalLevelText").objectReferenceValue = finalLevelText;
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return hudManager;
        }

        private static UpgradeCardUI CreateUpgradeCard(
            string name,
            Transform parent,
            Sprite roundedSprite,
            Sprite fillSprite,
            TMP_FontAsset font)
        {
            RectTransform cardRect = CreateRect(name, parent);
            cardRect.sizeDelta = new Vector2(370f, 450f);

            UnityEngine.UI.Image cardBg = AddSlicedImage(cardRect.gameObject, roundedSprite, CardBgNormal, raycastTarget: true);
            var button = cardRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = cardBg;
            button.colors = BuildButtonColors(CardBgNormal, CardBgHover, CardBgPressed);

            // Colored top accent bar
            RectTransform accentRect = CreateRect("AccentBar", cardRect);
            SetAnchorStretchTop(accentRect, height: 12f, topOffset: 0f);
            UnityEngine.UI.Image accentBarImg = AddImage(accentRect.gameObject, fillSprite, AccentCyan, raycastTarget: false);

            // Icon backdrop circle/box
            RectTransform iconBgRect = CreateRect("IconBackdrop", cardRect);
            SetAnchorTopCenter(iconBgRect, new Vector2(0f, -44f), new Vector2(108f, 108f));
            AddSlicedImage(iconBgRect.gameObject, roundedSprite, PanelBgDark, raycastTarget: false);

            RectTransform iconRect = CreateRect("Icon", iconBgRect);
            SetAnchorCenter(iconRect, Vector2.zero, new Vector2(72f, 72f));
            UnityEngine.UI.Image iconImg = AddImage(iconRect.gameObject, null, Color.white, raycastTarget: false);
            iconImg.preserveAspect = true;

            TMP_Text titleText = CreateTMP("TitleText", cardRect, "Upgrade Title", 32f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            SetAnchorTopCenter(titleText.rectTransform, new Vector2(0f, -172f), new Vector2(320f, 44f));

            TMP_Text badgeText = CreateTMP("StatBadgeText", cardRect, "+20% STAT", 24f, FontStyles.Bold, AccentGold, TextAlignmentOptions.Center, font);
            SetAnchorTopCenter(badgeText.rectTransform, new Vector2(0f, -220f), new Vector2(320f, 34f));

            TMP_Text descText = CreateTMP("DescriptionText", cardRect, "Upgrade description goes here.", 22f, FontStyles.Normal, TextSecondary, TextAlignmentOptions.Top, font);
            descText.textWrappingMode = TextWrappingModes.Normal;
            SetAnchorTopCenter(descText.rectTransform, new Vector2(0f, -270f), new Vector2(310f, 96f));

            RectTransform ctaRect = CreateRect("SelectFooter", cardRect);
            SetAnchorBottomCenter(ctaRect, new Vector2(0f, 26f), new Vector2(220f, 44f));
            AddSlicedImage(ctaRect.gameObject, roundedSprite, PanelBgDark, raycastTarget: false);
            TMP_Text ctaLabel = CreateTMP("SelectText", ctaRect, "SELECT", 22f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            SetAnchorStretchAll(ctaLabel.rectTransform, 8f, 8f, 4f, 4f);

            var cardUI = cardRect.gameObject.AddComponent<UpgradeCardUI>();
            var so = new SerializedObject(cardUI);
            so.FindProperty("selectButton").objectReferenceValue = button;
            so.FindProperty("accentBarImage").objectReferenceValue = accentBarImg;
            so.FindProperty("iconImage").objectReferenceValue = iconImg;
            so.FindProperty("titleText").objectReferenceValue = titleText;
            so.FindProperty("statBadgeText").objectReferenceValue = badgeText;
            so.FindProperty("descriptionText").objectReferenceValue = descText;
            so.ApplyModifiedPropertiesWithoutUndo();

            return cardUI;
        }

        private static UpgradeData CreateOrUpdateUpgradeAsset(
            string assetPath,
            string title,
            string description,
            string badge,
            Sprite icon,
            Color accentColor,
            UpgradeStatType statType,
            bool isPercentage,
            float value)
        {
            UpgradeData asset = AssetDatabase.LoadAssetAtPath<UpgradeData>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<UpgradeData>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            var so = new SerializedObject(asset);
            so.FindProperty("upgradeTitle").stringValue = title;
            so.FindProperty("description").stringValue = description;
            so.FindProperty("statBadge").stringValue = badge;
            so.FindProperty("icon").objectReferenceValue = icon;
            so.FindProperty("accentColor").colorValue = accentColor;
            so.FindProperty("statType").enumValueIndex = (int)statType;
            so.FindProperty("isPercentage").boolValue = isPercentage;
            so.FindProperty("value").floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            return asset;
        }

        private static UnityEngine.UI.ColorBlock BuildButtonColors(Color normal, Color highlighted, Color pressed)
        {
            UnityEngine.UI.ColorBlock cb = UnityEngine.UI.ColorBlock.defaultColorBlock;
            cb.normalColor = normal;
            cb.highlightedColor = highlighted;
            cb.selectedColor = highlighted;
            cb.pressedColor = pressed;
            cb.disabledColor = new Color(normal.r * 0.5f, normal.g * 0.5f, normal.b * 0.5f, 0.5f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.12f;
            return cb;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static UnityEngine.UI.Image AddImage(GameObject go, Sprite sprite, Color color, bool raycastTarget)
        {
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycastTarget;
            return img;
        }

        private static UnityEngine.UI.Image AddSlicedImage(GameObject go, Sprite sprite, Color color, bool raycastTarget)
        {
            var img = AddImage(go, sprite, color, raycastTarget);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        private static TMP_Text CreateTMP(
            string name,
            Transform parent,
            string content,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment,
            TMP_FontAsset font)
        {
            RectTransform rect = CreateRect(name, parent);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void SetAnchorStretchAll(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void SetAnchorStretchTop(RectTransform rt, float height, float topOffset)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -topOffset);
            rt.sizeDelta = new Vector2(0f, height);
        }

        private static void SetAnchorTopLeft(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetAnchorTopCenter(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetAnchorTopRight(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetAnchorBottomCenter(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetAnchorCenter(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        // --- Procedural UI Sprite & Icon Generators ---

        private static Sprite CreateSolidSprite(string assetPath, int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    tex.SetPixel(x, y, Color.white);
                }
            }

            tex.Apply();
            return SaveUiSprite(tex, assetPath, Vector4.zero);
        }

        private static Sprite CreateRoundedPanelSprite(string assetPath, int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, 0, x - (size - 1 - radius));
                    float dy = Mathf.Max(radius - y, 0, y - (size - 1 - radius));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    if (dist <= radius - 0.5f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                    else if (dist <= radius + 0.5f)
                    {
                        float alpha = Mathf.Clamp01(radius + 0.5f - dist);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            return SaveUiSprite(tex, assetPath, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateLightningIcon(string assetPath, Color color)
        {
            const int s = 64;
            var tex = NewClearTex(s);
            for (int y = 6; y < 58; y++)
            {
                float t = (y - 6f) / 52f;
                float cx = t > 0.48f ? Mathf.Lerp(26f, 40f, (t - 0.48f) / 0.52f) : Mathf.Lerp(22f, 38f, t / 0.48f);
                float halfW = (y >= 28 && y <= 36) ? 13f : 7f;
                for (int x = 0; x < s; x++)
                {
                    if (Mathf.Abs(x - cx) <= halfW)
                    {
                        tex.SetPixel(x, y, color);
                    }
                }
            }

            tex.Apply();
            return SaveUiSprite(tex, assetPath, Vector4.zero);
        }

        private static Sprite CreateStarburstIcon(string assetPath, Color color)
        {
            const int s = 64;
            var tex = NewClearTex(s);
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float starEdge = 17f + 10f * Mathf.Abs(Mathf.Cos(ang * 4f));
                    if (r <= starEdge)
                    {
                        tex.SetPixel(x, y, r < 8f ? Color.white : color);
                    }
                }
            }

            tex.Apply();
            return SaveUiSprite(tex, assetPath, Vector4.zero);
        }

        private static Sprite CreateChevronIcon(string assetPath, Color color)
        {
            const int s = 64;
            var tex = NewClearTex(s);
            for (int y = 12; y < 52; y++)
            {
                float dy = Mathf.Abs(y - 32f);
                float tip1 = 30f - dy * 0.72f;
                float tip2 = 50f - dy * 0.72f;
                for (int x = 0; x < s; x++)
                {
                    bool inFirst = x >= tip1 - 7f && x <= tip1;
                    bool inSecond = x >= tip2 - 7f && x <= tip2;
                    if (inFirst || inSecond)
                    {
                        tex.SetPixel(x, y, color);
                    }
                }
            }

            tex.Apply();
            return SaveUiSprite(tex, assetPath, Vector4.zero);
        }

        private static Sprite CreateCrossIcon(string assetPath, Color color)
        {
            const int s = 64;
            var tex = NewClearTex(s);
            for (int y = 10; y < 54; y++)
            {
                for (int x = 10; x < 54; x++)
                {
                    bool vertical = x >= 24 && x <= 39;
                    bool horizontal = y >= 24 && y <= 39;
                    if (vertical || horizontal)
                    {
                        tex.SetPixel(x, y, color);
                    }
                }
            }

            tex.Apply();
            return SaveUiSprite(tex, assetPath, Vector4.zero);
        }

        private static Sprite CreateReticleIcon(string assetPath, Color color)
        {
            const int s = 64;
            var tex = NewClearTex(s);
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    bool ring = r >= 17f && r <= 22f;
                    bool centerDot = r <= 5f;
                    bool crossH = Mathf.Abs(dy) <= 2.5f && Mathf.Abs(dx) >= 11f && Mathf.Abs(dx) <= 27f;
                    bool crossV = Mathf.Abs(dx) <= 2.5f && Mathf.Abs(dy) >= 11f && Mathf.Abs(dy) <= 27f;

                    if (ring || centerDot || crossH || crossV)
                    {
                        tex.SetPixel(x, y, color);
                    }
                }
            }

            tex.Apply();
            return SaveUiSprite(tex, assetPath, Vector4.zero);
        }

        private static Texture2D NewClearTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] clear = new Color[size * size];
            tex.SetPixels(clear);
            return tex;
        }

        private static Sprite SaveUiSprite(Texture2D tex, string assetPath, Vector4 border)
        {
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(fullPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64f;
                importer.spriteBorder = border;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
            {
                return;
            }

            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
