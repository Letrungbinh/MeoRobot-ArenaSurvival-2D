using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Editor
{
    /// <summary>
    /// One-click Editor tool that wires the complete 3-Stage Campaign & Stage 3 Zombie Titan Boss Fight:
    /// - Imports transparent BossSprite.png (or generates a high-contrast fallback) and creates Boss.prefab.
    /// - Creates pooled EnemyProjectile.prefab for the Boss's toxic radial barrage.
    /// - Adds 3 Stage Selector buttons (Stage 1 / Stage 2 / Stage 3 Boss) to LobbyPanel with live backdrop tinting.
    /// - Adds Boss Warning Banner, Boss Health Bar, and NEXT STAGE button to HUDCanvas in MainGame.unity.
    /// </summary>
    public static class ArenaStagesAndBossBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string ArtDir = "Assets/_Project/Art";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string BossSpritePath = ArtDir + "/BossSprite.png";
        private const string ShadowSpritePath = ArtDir + "/ShadowSprite.png";
        private const string RoundedPanelPath = ArtDir + "/UI/UI_RoundedPanel.png";
        private const string BarFillPath = ArtDir + "/UI/UI_BarFill.png";
        private const string TmpDefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private static readonly Color CardBg = new(0.08f, 0.12f, 0.21f, 0.95f);
        private static readonly Color PanelDark = new(0.05f, 0.08f, 0.14f, 0.94f);
        private static readonly Color BossCrimson = new(0.92f, 0.20f, 0.26f, 1f);
        private static readonly Color AccentGold = new(0.98f, 0.80f, 0.08f, 1f);
        private static readonly Color TextPrimary = new(0.97f, 0.98f, 1.00f, 1f);
        private static readonly Color DarkInk = new(0.04f, 0.08f, 0.14f, 1f);

        [MenuItem("Tools/ArenaSurvival/Build 3 Stages & Boss Fight")]
        public static void BuildStagesAndBoss()
        {
            if (!File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Debug.LogError("[ArenaStagesAndBossBuilder] MainGame.unity not found.");
                return;
            }

            // 1. Import BossSprite.png (~3.0 world units tall) and generate Boss toxic orb sprite
            Sprite bossSprite = ImportExistingBossSprite(BossSpritePath, 96f)
                                ?? CreateFallbackBossSprite(BossSpritePath);
            Sprite toxicOrbSprite = CreateToxicOrbSprite(ArtDir + "/EnemyProjectileSprite.png");
            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowSpritePath);

            // 2. Create Boss.prefab and EnemyProjectile.prefab
            GameObject bossPrefab = CreateBossPrefab(PrefabsDir + "/Boss.prefab", bossSprite, shadowSprite);
            GameObject projectilePrefab = CreateEnemyProjectilePrefab(PrefabsDir + "/EnemyProjectile.prefab", toxicOrbSprite);

            // 3. Open and wire MainGame.unity
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            RegisterEnemyProjectilePool(projectilePrefab);
            WireWaveSpawnerStagesAndBoss(bossPrefab);
            UpgradeHudForStagesAndBoss();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ArenaStagesAndBossBuilder] Built 3 Stages (Downtown Dusk, Neon Midnight, Blood Moon Boss), Boss.prefab, EnemyProjectile.prefab, Stage Selector, Boss HP Bar, and NEXT STAGE flow!");
        }

        private static GameObject CreateBossPrefab(string prefabPath, Sprite bossSprite, Sprite shadowSprite)
        {
            var go = new GameObject("ZombieTitanBoss");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0) go.layer = enemyLayer;

            if (shadowSprite != null)
            {
                var shadowGO = new GameObject("Shadow");
                shadowGO.transform.SetParent(go.transform, false);
                shadowGO.transform.localPosition = new Vector3(0f, -1.25f, 0f);
                shadowGO.transform.localScale = new Vector3(2.35f, 0.90f, 1f);
                var shadowSR = shadowGO.AddComponent<SpriteRenderer>();
                shadowSR.sprite = shadowSprite;
                shadowSR.sortingOrder = 1;
            }

            var visualGO = new GameObject("Visual");
            visualGO.transform.SetParent(go.transform, false);
            var visualSR = visualGO.AddComponent<SpriteRenderer>();
            visualSR.sprite = bossSprite;
            visualSR.sortingOrder = 4;

            var boss = go.AddComponent<BossController>();
            var rb = go.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.linearDamping = 0f;
            rb.mass = 40f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            var col = go.GetComponent<CircleCollider2D>();
            col.isTrigger = false;
            col.radius = 1.05f;

            var so = new SerializedObject(boss);
            so.FindProperty("bossDisplayName").stringValue = "ZOMBIE TITAN";
            so.FindProperty("maxHealth").floatValue = 20000f;
            so.FindProperty("spriteRenderer").objectReferenceValue = visualSR;
            so.FindProperty("visualTransform").objectReferenceValue = visualGO.transform;
            so.FindProperty("enemyProjectilePoolTag").stringValue = "EnemyProjectile";
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateEnemyProjectilePrefab(string prefabPath, Sprite orbSprite)
        {
            var go = new GameObject("EnemyProjectile");
            go.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = orbSprite;
            sr.sortingOrder = 6;

            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.18f;
            trail.startWidth = 0.28f;
            trail.endWidth = 0.02f;
            trail.minVertexDistance = 0.05f;
            trail.autodestruct = false;
            trail.sortingOrder = 5;
            trail.material = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");

            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.75f, 1f, 0.22f, 1f), 0f),
                    new GradientColorKey(new Color(0.95f, 0.22f, 0.28f, 1f), 1f)
                },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = grad;

            var proj = go.AddComponent<EnemyProjectile>();
            var col = go.GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.26f;

            var so = new SerializedObject(proj);
            so.FindProperty("defaultPoolTag").stringValue = "EnemyProjectile";
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void RegisterEnemyProjectilePool(GameObject projPrefab)
        {
            ObjectPooler pooler = Object.FindAnyObjectByType<ObjectPooler>();
            if (pooler == null || projPrefab == null) return;

            var so = new SerializedObject(pooler);
            SerializedProperty poolsProp = so.FindProperty("pools");

            int idx = -1;
            for (int i = 0; i < poolsProp.arraySize; i++)
            {
                if (poolsProp.GetArrayElementAtIndex(i).FindPropertyRelative("tag").stringValue == "EnemyProjectile")
                {
                    idx = i;
                    break;
                }
            }

            if (idx < 0)
            {
                idx = poolsProp.arraySize;
                poolsProp.arraySize++;
            }

            SerializedProperty entry = poolsProp.GetArrayElementAtIndex(idx);
            entry.FindPropertyRelative("tag").stringValue = "EnemyProjectile";
            entry.FindPropertyRelative("prefab").objectReferenceValue = projPrefab;
            entry.FindPropertyRelative("initialSize").intValue = 32;
            entry.FindPropertyRelative("expandable").boolValue = true;
            entry.FindPropertyRelative("maxSize").intValue = 80;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireWaveSpawnerStagesAndBoss(GameObject bossPrefab)
        {
            WaveSpawner spawner = Object.FindAnyObjectByType<WaveSpawner>();
            if (spawner == null) return;

            GameObject floor = GameObject.Find("ArenaFloor");
            SpriteRenderer floorSR = floor != null ? floor.GetComponent<SpriteRenderer>() : null;
            StageDefinition[] defaults = StageSession.CreateDefaultStages();

            var so = new SerializedObject(spawner);
            so.FindProperty("arenaFloorRenderer").objectReferenceValue = floorSR;
            so.FindProperty("bossPrefab").objectReferenceValue = bossPrefab;

            SerializedProperty stagesProp = so.FindProperty("stages");
            stagesProp.arraySize = defaults.Length;
            for (int i = 0; i < defaults.Length; i++)
            {
                StageDefinition d = defaults[i];
                SerializedProperty elem = stagesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("stageCode").stringValue = d.stageCode;
                elem.FindPropertyRelative("stageName").stringValue = d.stageName;
                elem.FindPropertyRelative("goalSubtitle").stringValue = d.goalSubtitle;
                elem.FindPropertyRelative("durationSeconds").floatValue = d.durationSeconds;
                elem.FindPropertyRelative("hasBoss").boolValue = d.hasBoss;
                elem.FindPropertyRelative("enemyHealthMultiplier").floatValue = d.enemyHealthMultiplier;
                elem.FindPropertyRelative("enemySpeedMultiplier").floatValue = d.enemySpeedMultiplier;
                elem.FindPropertyRelative("spawnIntervalMultiplier").floatValue = d.spawnIntervalMultiplier;
                elem.FindPropertyRelative("extraBatchSize").intValue = d.extraBatchSize;
                elem.FindPropertyRelative("floorTint").colorValue = d.floorTint;
                elem.FindPropertyRelative("cameraBgColor").colorValue = d.cameraBgColor;
                elem.FindPropertyRelative("accentColor").colorValue = d.accentColor;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpgradeHudForStagesAndBoss()
        {
            HUDManager hud = Object.FindAnyObjectByType<HUDManager>();
            if (hud == null) return;

            Sprite roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPanelPath);
            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BarFillPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath) ?? TMP_Settings.defaultFontAsset;
            Transform canvasTr = hud.transform;

            // 1. Add 3 Stage Selector cards neatly into LobbyPanel (re-spacing vertically for zero overlap)
            var stageBtns = new List<UnityEngine.UI.Button>(3);
            var stageBorders = new List<UnityEngine.UI.Image>(3);
            TMP_Text lobbySubtitle = null;

            Transform lobbyTr = canvasTr.Find("LobbyPanel");
            if (lobbyTr != null)
            {
                DestroyChildIfExists(lobbyTr, "StageSelectorRow");

                // Tighten vertical rhythm slightly to fit Stage Selector cleanly between InfoCard and PlayButton
                MoveRectIfPresent(lobbyTr, "TopBadge", new Vector2(0f, 412f));
                MoveRectIfPresent(lobbyTr, "TitleShadow", new Vector2(4f, 336f));
                MoveRectIfPresent(lobbyTr, "GameTitle", new Vector2(0f, 340f));
                MoveRectIfPresent(lobbyTr, "Subtitle", new Vector2(0f, 272f));
                Transform subTr = lobbyTr.Find("Subtitle");
                if (subTr != null) lobbySubtitle = subTr.GetComponent<TMP_Text>();

                Transform infoCard = lobbyTr.Find("LobbyInfoCard");
                if (infoCard != null && infoCard.TryGetComponent(out RectTransform cardRT))
                {
                    cardRT.anchoredPosition = new Vector2(0f, 82f);
                    cardRT.sizeDelta = new Vector2(680f, 290f);
                    Transform volRow = infoCard.Find("VolumeRow");
                    if (volRow != null && volRow.TryGetComponent(out RectTransform vr))
                    {
                        vr.anchoredPosition = new Vector2(0f, -220f);
                    }
                }

                MoveRectIfPresent(lobbyTr, "PlayButton", new Vector2(0f, -242f));
                MoveRectIfPresent(lobbyTr, "PressPrompt", new Vector2(0f, -322f));

                // Build StageSelectorRow at y = -124
                RectTransform rowRT = CreateRect("StageSelectorRow", lobbyTr);
                rowRT.anchorMin = new Vector2(0.5f, 0.5f);
                rowRT.anchorMax = new Vector2(0.5f, 0.5f);
                rowRT.pivot = new Vector2(0.5f, 0.5f);
                rowRT.anchoredPosition = new Vector2(0f, -124f);
                rowRT.sizeDelta = new Vector2(760f, 88f);

                var hlg = rowRT.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                hlg.spacing = 18f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                StageDefinition[] stageDefs = StageSession.CreateDefaultStages();
                for (int i = 0; i < stageDefs.Length; i++)
                {
                    StageDefinition def = stageDefs[i];
                    RectTransform slotRT = CreateRect($"StageBtn_{i + 1}", rowRT);
                    slotRT.sizeDelta = new Vector2(236f, 80f);

                    UnityEngine.UI.Image borderImg = AddSlicedImage(
                        slotRT.gameObject,
                        roundedSprite,
                        i == 0 ? def.accentColor : new Color(0.16f, 0.22f, 0.32f, 0.90f),
                        raycastTarget: true);
                    var btn = slotRT.gameObject.AddComponent<UnityEngine.UI.Button>();
                    btn.targetGraphic = borderImg;

                    RectTransform innerRT = CreateRect("Inner", slotRT);
                    StretchAll(innerRT, 4f, 4f, 4f, 4f);
                    AddSlicedImage(innerRT.gameObject, roundedSprite, PanelDark, raycastTarget: false);

                    string label = def.hasBoss
                        ? $"{def.stageCode}: BOSS\n{def.stageName}"
                        : $"{def.stageCode}\n{def.stageName}";
                    TMP_Text lbl = CreateTMP("Label", innerRT, label, 18f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
                    StretchAll(lbl.rectTransform, 6f, 6f, 4f, 4f);

                    stageBtns.Add(btn);
                    stageBorders.Add(borderImg);
                }
            }

            // 2. Build Boss Health Bar & Boss Warning Banner on HUDCanvas (below modal overlays)
            DestroyChildIfExists(canvasTr, "BossHealthBar");
            DestroyChildIfExists(canvasTr, "BossWarningBanner");

            int insertIdx = canvasTr.Find("UpgradePanel") != null ? canvasTr.Find("UpgradePanel").GetSiblingIndex() : canvasTr.childCount - 1;

            RectTransform bossBarRT = CreateRect("BossHealthBar", canvasTr);
            bossBarRT.SetSiblingIndex(Mathf.Max(1, insertIdx));
            bossBarRT.anchorMin = new Vector2(0.5f, 1f);
            bossBarRT.anchorMax = new Vector2(0.5f, 1f);
            bossBarRT.pivot = new Vector2(0.5f, 1f);
            bossBarRT.anchoredPosition = new Vector2(0f, -138f);
            bossBarRT.sizeDelta = new Vector2(640f, 46f);
            AddSlicedImage(bossBarRT.gameObject, roundedSprite, PanelDark, raycastTarget: false);

            RectTransform bossTrack = CreateRect("BossHpTrack", bossBarRT);
            StretchAll(bossTrack, 8f, 8f, 8f, 8f);
            AddImage(bossTrack.gameObject, fillSprite, new Color(0.12f, 0.04f, 0.06f, 0.95f), raycastTarget: false);

            RectTransform bossFillRT = CreateRect("BossHpFill", bossTrack);
            StretchAll(bossFillRT, 0f, 0f, 0f, 0f);
            UnityEngine.UI.Image bossFillImg = AddImage(bossFillRT.gameObject, fillSprite, BossCrimson, raycastTarget: false);
            bossFillImg.type = UnityEngine.UI.Image.Type.Filled;
            bossFillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            bossFillImg.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            bossFillImg.fillAmount = 1f;

            TMP_Text bossHpTxt = CreateTMP("BossHpText", bossBarRT, "ZOMBIE TITAN   1400 / 1400", 22f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            StretchAll(bossHpTxt.rectTransform, 10f, 10f, 4f, 4f);
            bossBarRT.gameObject.SetActive(false);

            RectTransform warnRT = CreateRect("BossWarningBanner", canvasTr);
            warnRT.SetSiblingIndex(Mathf.Max(1, insertIdx + 1));
            warnRT.anchorMin = new Vector2(0.5f, 0.5f);
            warnRT.anchorMax = new Vector2(0.5f, 0.5f);
            warnRT.pivot = new Vector2(0.5f, 0.5f);
            warnRT.anchoredPosition = new Vector2(0f, 200f);
            warnRT.sizeDelta = new Vector2(960f, 76f);
            AddSlicedImage(warnRT.gameObject, roundedSprite, new Color(0.55f, 0.06f, 0.10f, 0.94f), raycastTarget: false);
            TMP_Text warnTxt = CreateTMP("WarningText", warnRT, "WARNING: ZOMBIE TITAN HAS ARRIVED!", 34f, FontStyles.Bold, AccentGold, TextAlignmentOptions.Center, font);
            StretchAll(warnTxt.rectTransform, 16f, 16f, 8f, 8f);
            warnRT.gameObject.SetActive(false);

            // 3. Add prominent NEXT STAGE button inside GameOverCard (shown when Stage 1 or 2 is cleared)
            UnityEngine.UI.Button nextStageBtn = null;
            Transform goPanel = canvasTr.Find("GameOverPanel");
            if (goPanel != null)
            {
                Transform card = goPanel.Find("GameOverCard");
                if (card != null && card.TryGetComponent(out RectTransform cardRT))
                {
                    cardRT.sizeDelta = new Vector2(640f, 520f);
                    DestroyChildIfExists(card, "NextStageButton");

                    // Adjust stats spacing slightly upward to leave crisp room for NEXT STAGE button
                    MoveRectIfPresent(card, "GameOverTitle", new Vector2(0f, -34f));
                    MoveRectIfPresent(card, "FinalTimeText", new Vector2(0f, -124f));
                    MoveRectIfPresent(card, "FinalKillsText", new Vector2(0f, -172f));
                    MoveRectIfPresent(card, "FinalLevelText", new Vector2(0f, -216f));

                    RectTransform nextRT = CreateRect("NextStageButton", card);
                    nextRT.anchorMin = new Vector2(0.5f, 0f);
                    nextRT.anchorMax = new Vector2(0.5f, 0f);
                    nextRT.pivot = new Vector2(0.5f, 0f);
                    nextRT.anchoredPosition = new Vector2(0f, 130f);
                    nextRT.sizeDelta = new Vector2(514f, 66f);

                    UnityEngine.UI.Image nextImg = AddSlicedImage(nextRT.gameObject, roundedSprite, AccentGold, raycastTarget: true);
                    nextStageBtn = nextRT.gameObject.AddComponent<UnityEngine.UI.Button>();
                    nextStageBtn.targetGraphic = nextImg;

                    UnityEngine.UI.ColorBlock cb = UnityEngine.UI.ColorBlock.defaultColorBlock;
                    cb.normalColor = AccentGold;
                    cb.highlightedColor = new Color(1f, 0.90f, 0.36f, 1f);
                    cb.pressedColor = new Color(0.80f, 0.62f, 0.04f, 1f);
                    cb.colorMultiplier = 1f;
                    nextStageBtn.colors = cb;

                    TMP_Text nextLbl = CreateTMP("Label", nextRT, "NEXT STAGE  >>", 30f, FontStyles.Bold, DarkInk, TextAlignmentOptions.Center, font);
                    StretchAll(nextLbl.rectTransform, 10f, 10f, 6f, 6f);
                    nextRT.gameObject.SetActive(false);
                }
            }

            // 4. Wire serialized properties on HUDManager
            var so = new SerializedObject(hud);
            if (lobbySubtitle != null) so.FindProperty("lobbySubtitleText").objectReferenceValue = lobbySubtitle;
            AssignObjectList(so.FindProperty("lobbyStageButtons"), stageBtns);
            AssignObjectList(so.FindProperty("lobbyStageBorders"), stageBorders);
            so.FindProperty("bossHealthBarRoot").objectReferenceValue = bossBarRT.gameObject;
            so.FindProperty("bossHealthFillImage").objectReferenceValue = bossFillImg;
            so.FindProperty("bossHealthText").objectReferenceValue = bossHpTxt;
            so.FindProperty("bossWarningBannerRoot").objectReferenceValue = warnRT.gameObject;
            so.FindProperty("bossWarningBannerText").objectReferenceValue = warnTxt;
            if (nextStageBtn != null) so.FindProperty("nextStageButton").objectReferenceValue = nextStageBtn;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ==================== SPRITES & HELPERS ====================

        private static Sprite ImportExistingBossSprite(string assetPath, float pixelsPerUnit)
        {
            if (!File.Exists(Path.GetFullPath(assetPath))) return null;

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite CreateFallbackBossSprite(string assetPath)
        {
            const int s = 192;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[s * s]);
            float c = (s - 1) * 0.5f;
            Color skin = new(0.36f, 0.48f, 0.18f, 1f);
            Color armor = new(0.24f, 0.28f, 0.36f, 1f);
            Color eye = new(1f, 0.30f, 0.12f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 78f) continue;

                    Color px = r < 54f ? skin : armor;
                    if (Vector2.Distance(new Vector2(dx, dy), new Vector2(18f, 20f)) < 10f ||
                        Vector2.Distance(new Vector2(dx, dy), new Vector2(-18f, 20f)) < 10f)
                    {
                        px = eye;
                    }

                    if (r > 72f) px = ArenaPalette.OutlineDark;
                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveNewSprite(tex, assetPath, 64f);
        }

        private static Sprite CreateToxicOrbSprite(string assetPath)
        {
            const int s = 48;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[s * s]);
            float c = (s - 1) * 0.5f;
            Color lime = new(0.68f, 0.98f, 0.18f, 1f);
            Color crimson = new(0.95f, 0.22f, 0.28f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / 22f;
                    if (r >= 1f) continue;

                    Color px;
                    if (r < 0.38f) px = Color.white;
                    else if (r < 0.72f) px = lime;
                    else px = new Color(crimson.r, crimson.g, crimson.b, Mathf.Clamp01((1f - r) / 0.28f));

                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveNewSprite(tex, assetPath, 64f);
        }

        private static Sprite SaveNewSprite(Texture2D tex, string assetPath, float ppu)
        {
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(fullPath, png);

            return ImportExistingBossSprite(assetPath, ppu);
        }

        private static void AssignObjectList<T>(SerializedProperty prop, List<T> list) where T : Object
        {
            if (prop == null) return;
            prop.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
        }

        private static void MoveRectIfPresent(Transform parent, string name, Vector2 pos)
        {
            Transform t = parent.Find(name);
            if (t != null && t.TryGetComponent(out RectTransform rt)) rt.anchoredPosition = pos;
        }

        private static void DestroyChildIfExists(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) Object.DestroyImmediate(child.gameObject);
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
            img.type = sprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            return img;
        }

        private static TMP_Text CreateTMP(string name, Transform parent, string content, float fontSize, FontStyles style, Color color, TextAlignmentOptions align, TMP_FontAsset font)
        {
            RectTransform rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchAll(RectTransform rt, float l, float r, float t, float b)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }
    }
}
