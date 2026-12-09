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
    /// One-click Editor tool that creates 3 pickable Weapon Crates (Spread Shotgun, Piercing Laser, 360° Nova),
    /// registers their pools in ObjectPooler, builds the bottom-center 4-slot Weapon Hotbar on HUDCanvas,
    /// and wires Victory Screen + Goal Timer display in MainGame.unity.
    /// </summary>
    public static class ArenaWeaponsAndWinBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string PickupsArtDir = "Assets/_Project/Art/Pickups";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string ShadowSpritePath = "Assets/_Project/Art/ShadowSprite.png";
        private const string RoundedPanelPath = "Assets/_Project/Art/UI/UI_RoundedPanel.png";
        private const string TmpDefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/ArenaSurvival/Add Weapons & Victory Mode")]
        public static void AddWeaponsAndVictory()
        {
            if (!File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Debug.LogError("[ArenaWeaponsAndWinBuilder] MainGame.unity not found.");
                return;
            }

            EnsureFolder(PickupsArtDir);
            EnsureFolder(PrefabsDir);

            // 1. Generate 3 distinct glowing street Weapon Crate sprites + Orbiting Energy Orb sprite
            Sprite shotgunSprite = CreateShotgunCrateSprite(PickupsArtDir + "/Pickup_Shotgun.png");
            Sprite laserSprite = CreateLaserCrateSprite(PickupsArtDir + "/Pickup_Laser.png");
            Sprite novaSprite = CreateOrbitOrbsCrateSprite(PickupsArtDir + "/Pickup_Nova.png");
            Sprite orbitOrbSprite = CreateOrbitEnergyOrbSprite(PickupsArtDir + "/OrbitOrbSprite.png");
            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowSpritePath);

            // 2. Create 3 pooled Weapon Crate prefabs & attach OrbitEnergyRing to Player.prefab
            GameObject shotgunPrefab = CreateWeaponPickupPrefab(
                PrefabsDir + "/Pickup_Shotgun.prefab", "Pickup_Shotgun", PickupType.WeaponShotgun, shotgunSprite, shadowSprite);
            GameObject laserPrefab = CreateWeaponPickupPrefab(
                PrefabsDir + "/Pickup_Laser.prefab", "Pickup_Laser", PickupType.WeaponLaser, laserSprite, shadowSprite);
            GameObject novaPrefab = CreateWeaponPickupPrefab(
                PrefabsDir + "/Pickup_Nova.prefab", "Pickup_Nova", PickupType.WeaponNova, novaSprite, shadowSprite);

            AttachOrbitRingToPlayerPrefab(PrefabsDir + "/Player.prefab", orbitOrbSprite);

            // 3. Wire pools, PickupSpawner, HUD Weapon Hotbar & Victory screen into MainGame.unity
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null && PrefabUtility.IsPartOfPrefabInstance(player.gameObject))
            {
                Vector3 pos = player.transform.position;
                PrefabUtility.RevertPrefabInstance(player.gameObject, InteractionMode.AutomatedAction);
                player.transform.position = pos;
            }

            RegisterWeaponPools(shotgunPrefab, laserPrefab, novaPrefab);
            UpdatePickupSpawner();
            UpgradeHudForWeaponsAndVictory();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ArenaWeaponsAndWinBuilder] Added Shotgun, Piercing Laser, Orbiting Energy Orbs (Weapon #4), HUD Weapon Hotbar (keys 1-4), and 02:00 Victory Mode to MainGame.unity!");
        }

        private static void AttachOrbitRingToPlayerPrefab(string prefabPath, Sprite orbitOrbSprite)
        {
            if (!File.Exists(Path.GetFullPath(prefabPath))) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                OrbitEnergyRing ring = root.GetComponent<OrbitEnergyRing>();
                if (ring == null) ring = root.AddComponent<OrbitEnergyRing>();

                Material trailMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
                var so = new SerializedObject(ring);
                so.FindProperty("orbSprite").objectReferenceValue = orbitOrbSprite;
                so.FindProperty("trailMaterial").objectReferenceValue = trailMat;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject CreateWeaponPickupPrefab(
            string prefabPath,
            string poolTag,
            PickupType type,
            Sprite sprite,
            Sprite shadowSprite)
        {
            var go = new GameObject(poolTag);
            int expGemLayer = LayerMask.NameToLayer("ExpGem");
            if (expGemLayer >= 0) go.layer = expGemLayer;

            if (shadowSprite != null)
            {
                var shadowGO = new GameObject("Shadow");
                shadowGO.transform.SetParent(go.transform, false);
                shadowGO.transform.localPosition = new Vector3(0f, -0.38f, 0f);
                shadowGO.transform.localScale = new Vector3(0.88f, 0.36f, 1f);
                var shadowSR = shadowGO.AddComponent<SpriteRenderer>();
                shadowSR.sprite = shadowSprite;
                shadowSR.sortingOrder = 1;
            }

            var visualGO = new GameObject("Visual");
            visualGO.transform.SetParent(go.transform, false);
            visualGO.transform.localScale = new Vector3(1.12f, 1.12f, 1f);
            var visualSR = visualGO.AddComponent<SpriteRenderer>();
            visualSR.sprite = sprite;
            visualSR.sortingOrder = 3;

            var pickup = go.AddComponent<ArenaPickup>();
            var col = go.GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.48f;

            var so = new SerializedObject(pickup);
            so.FindProperty("pickupType").enumValueIndex = (int)type;
            so.FindProperty("defaultPoolTag").stringValue = poolTag;
            so.FindProperty("visualTransform").objectReferenceValue = visualGO.transform;
            so.FindProperty("visualRenderer").objectReferenceValue = visualSR;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void RegisterWeaponPools(GameObject shotgun, GameObject laser, GameObject nova)
        {
            ObjectPooler pooler = Object.FindAnyObjectByType<ObjectPooler>();
            if (pooler == null) return;

            var so = new SerializedObject(pooler);
            SerializedProperty poolsProp = so.FindProperty("pools");

            // Also ensure Bullet pool is generous for 5-pellet Shotgun + 8-way Nova bursts
            UpsertPool(poolsProp, "Bullet", null, 80, true, 240, preserveExistingPrefab: true);
            UpsertPool(poolsProp, "Pickup_Shotgun", shotgun, 4, true, 12);
            UpsertPool(poolsProp, "Pickup_Laser", laser, 4, true, 12);
            UpsertPool(poolsProp, "Pickup_Nova", nova, 4, true, 12);

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpsertPool(
            SerializedProperty poolsProp,
            string tag,
            GameObject prefab,
            int initialSize,
            bool expandable,
            int maxSize,
            bool preserveExistingPrefab = false)
        {
            int idx = -1;
            for (int i = 0; i < poolsProp.arraySize; i++)
            {
                if (poolsProp.GetArrayElementAtIndex(i).FindPropertyRelative("tag").stringValue == tag)
                {
                    idx = i;
                    break;
                }
            }

            if (idx < 0)
            {
                if (prefab == null) return;
                idx = poolsProp.arraySize;
                poolsProp.arraySize++;
            }

            SerializedProperty entry = poolsProp.GetArrayElementAtIndex(idx);
            entry.FindPropertyRelative("tag").stringValue = tag;
            if (!preserveExistingPrefab && prefab != null)
            {
                entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            }
            entry.FindPropertyRelative("initialSize").intValue = initialSize;
            entry.FindPropertyRelative("expandable").boolValue = expandable;
            entry.FindPropertyRelative("maxSize").intValue = maxSize;
        }

        private static void UpdatePickupSpawner()
        {
            PickupSpawner spawner = Object.FindAnyObjectByType<PickupSpawner>();
            if (spawner == null)
            {
                var go = new GameObject("PickupSpawner");
                spawner = go.AddComponent<PickupSpawner>();
            }

            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            var so = new SerializedObject(spawner);
            so.FindProperty("playerController").objectReferenceValue = player;
            so.FindProperty("firstSpawnDelay").floatValue = 4f;
            so.FindProperty("spawnInterval").floatValue = 9.5f;
            so.FindProperty("maxActivePickups").intValue = 8;
            so.FindProperty("weaponCrateChance").floatValue = 0.55f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpgradeHudForWeaponsAndVictory()
        {
            HUDManager hud = Object.FindAnyObjectByType<HUDManager>();
            if (hud == null) return;

            Sprite roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPanelPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath) ?? TMP_Settings.defaultFontAsset;

            // 1. Widen TimerPanel so "WAVE X  |  GOAL 02:00" fits with generous padding
            Transform timerPanel = hud.transform.Find("TimerPanel");
            if (timerPanel != null && timerPanel.TryGetComponent(out RectTransform tpRect))
            {
                tpRect.sizeDelta = new Vector2(330f, 92f);
                Transform waveTr = timerPanel.Find("WaveText");
                if (waveTr != null && waveTr.TryGetComponent(out RectTransform waveRect))
                {
                    waveRect.sizeDelta = new Vector2(310f, 28f);
                }
            }

            // 2. Locate Game Over / Victory card texts & accent bar for dual-mode end screen
            TMP_Text endTitle = null;
            UnityEngine.UI.Image endAccent = null;
            TMP_Text restartLabel = null;

            Transform goPanel = hud.transform.Find("GameOverPanel");
            if (goPanel != null)
            {
                Transform card = goPanel.Find("GameOverCard");
                if (card != null)
                {
                    Transform titleTr = card.Find("GameOverTitle");
                    if (titleTr != null) endTitle = titleTr.GetComponent<TMP_Text>();

                    Transform accentTr = card.Find("TopAccent");
                    if (accentTr != null) endAccent = accentTr.GetComponent<UnityEngine.UI.Image>();

                    Transform btnTr = card.Find("RestartButton");
                    if (btnTr != null)
                    {
                        Transform lblTr = btnTr.Find("RestartLabel");
                        if (lblTr != null) restartLabel = lblTr.GetComponent<TMP_Text>();
                    }
                }
            }

            // 3. Build Bottom-Center 4-Slot Weapon Hotbar
            Transform oldBar = hud.transform.Find("WeaponHotbar");
            if (oldBar != null) Object.DestroyImmediate(oldBar.gameObject);

            var barGO = new GameObject("WeaponHotbar", typeof(RectTransform));
            barGO.transform.SetParent(hud.transform, false);
            // Place below modal overlays so Upgrade/GameOver panels still cover it cleanly
            int upgradeIdx = hud.transform.Find("UpgradePanel") != null ? hud.transform.Find("UpgradePanel").GetSiblingIndex() : hud.transform.childCount - 1;
            barGO.transform.SetSiblingIndex(Mathf.Max(1, upgradeIdx));

            var barRT = barGO.GetComponent<RectTransform>();
            barRT.anchorMin = new Vector2(0.5f, 0f);
            barRT.anchorMax = new Vector2(0.5f, 0f);
            barRT.pivot = new Vector2(0.5f, 0f);
            barRT.anchoredPosition = new Vector2(0f, 24f);
            barRT.sizeDelta = new Vector2(780f, 76f);

            var hlg = barGO.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var slotButtons = new List<UnityEngine.UI.Button>(4);
            var slotBorders = new List<UnityEngine.UI.Image>(4);
            var slotLabels = new List<TMP_Text>(4);

            for (int i = 0; i < AutoWeapon.WeaponCount; i++)
            {
                WeaponType wType = (WeaponType)i;
                string wName = AutoWeapon.GetWeaponDisplayName(wType);

                var slotGO = new GameObject($"WeaponSlot_{i + 1}_{wName}", typeof(RectTransform));
                slotGO.transform.SetParent(barGO.transform, false);
                var slotRT = slotGO.GetComponent<RectTransform>();
                slotRT.sizeDelta = new Vector2(182f, 70f);

                // Outer accent border
                var borderImg = slotGO.AddComponent<UnityEngine.UI.Image>();
                borderImg.sprite = roundedSprite;
                borderImg.type = roundedSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                borderImg.color = i == 0 ? AutoWeapon.GetWeaponAccentColor(wType) : new Color(0.14f, 0.19f, 0.28f, 0.85f);
                borderImg.raycastTarget = true;

                var btn = slotGO.AddComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = borderImg;

                // Inner dark fill
                var innerGO = new GameObject("InnerBg", typeof(RectTransform));
                innerGO.transform.SetParent(slotGO.transform, false);
                var innerRT = innerGO.GetComponent<RectTransform>();
                innerRT.anchorMin = Vector2.zero;
                innerRT.anchorMax = Vector2.one;
                innerRT.offsetMin = new Vector2(4f, 4f);
                innerRT.offsetMax = new Vector2(-4f, -4f);
                var innerImg = innerGO.AddComponent<UnityEngine.UI.Image>();
                innerImg.sprite = roundedSprite;
                innerImg.type = roundedSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                innerImg.color = new Color(0.06f, 0.09f, 0.16f, 0.94f);
                innerImg.raycastTarget = false;

                var txtGO = new GameObject("Label", typeof(RectTransform));
                txtGO.transform.SetParent(innerGO.transform, false);
                var txtRT = txtGO.GetComponent<RectTransform>();
                txtRT.anchorMin = Vector2.zero;
                txtRT.anchorMax = Vector2.one;
                txtRT.offsetMin = new Vector2(6f, 4f);
                txtRT.offsetMax = new Vector2(-6f, -4f);

                var tmp = txtGO.AddComponent<TextMeshProUGUI>();
                if (font != null) tmp.font = font;
                tmp.text = i == 0 ? $"[1] {wName}\nTIER 1" : $"[{i + 1}] {wName}\nLOCKED";
                tmp.fontSize = 17f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = i == 0 ? Color.white : new Color(0.45f, 0.50f, 0.60f, 0.85f);
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;

                slotButtons.Add(btn);
                slotBorders.Add(borderImg);
                slotLabels.Add(tmp);
            }

            // Wire HUDManager serialized references
            AutoWeapon autoWeapon = Object.FindAnyObjectByType<AutoWeapon>();
            var so = new SerializedObject(hud);
            so.FindProperty("autoWeapon").objectReferenceValue = autoWeapon;
            if (endTitle != null) so.FindProperty("endTitleText").objectReferenceValue = endTitle;
            if (endAccent != null) so.FindProperty("endAccentBar").objectReferenceValue = endAccent;
            if (restartLabel != null) so.FindProperty("restartButtonLabel").objectReferenceValue = restartLabel;

            AssignObjectList(so.FindProperty("weaponSlotButtons"), slotButtons);
            AssignObjectList(so.FindProperty("weaponSlotBorders"), slotBorders);
            AssignObjectList(so.FindProperty("weaponSlotLabels"), slotLabels);

            so.ApplyModifiedPropertiesWithoutUndo();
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

        // ==================== WEAPON CRATE SPRITES ====================

        private static Sprite CreateShotgunCrateSprite(string assetPath)
        {
            const int s = 96;
            var tex = NewClearTex(s);
            Color orange = new(0.98f, 0.48f, 0.12f, 1f);
            Color gold = new(1f, 0.88f, 0.35f, 1f);
            Color dark = new(0.11f, 0.14f, 0.22f, 1f);

            DrawWeaponBadgeBase(tex, orange, dark);

            // 3 wide fan spread beams inside badge
            DrawThickSegment(tex, 28, 48, 66, 64, 4, gold);
            DrawThickSegment(tex, 28, 48, 70, 48, 4, Color.white);
            DrawThickSegment(tex, 28, 48, 66, 32, 4, gold);

            ApplyDarkOutlineOverSolid(tex, 3, ArenaPalette.OutlineDark);
            tex.Apply();
            return SaveSprite(tex, assetPath, 96f);
        }

        private static Sprite CreateLaserCrateSprite(string assetPath)
        {
            const int s = 96;
            var tex = NewClearTex(s);
            Color magenta = new(0.92f, 0.26f, 0.96f, 1f);
            Color bright = new(0.98f, 0.80f, 1f, 1f);
            Color dark = new(0.11f, 0.14f, 0.22f, 1f);

            DrawWeaponBadgeBase(tex, magenta, dark);

            // Piercing horizontal lance beam + twin vertical focus rings
            DrawThickSegment(tex, 22, 48, 74, 48, 5, Color.white);
            DrawThickSegment(tex, 38, 34, 38, 62, 3, bright);
            DrawThickSegment(tex, 56, 34, 56, 62, 3, bright);

            ApplyDarkOutlineOverSolid(tex, 3, ArenaPalette.OutlineDark);
            tex.Apply();
            return SaveSprite(tex, assetPath, 96f);
        }

        private static Sprite CreateOrbitOrbsCrateSprite(string assetPath)
        {
            const int s = 96;
            var tex = NewClearTex(s);
            Color gold = new(0.98f, 0.84f, 0.18f, 1f);
            Color cyan = new(0.22f, 0.86f, 1f, 1f);
            Color dark = new(0.11f, 0.14f, 0.24f, 1f);

            DrawWeaponBadgeBase(tex, gold, dark);

            // Draw glowing circular orbit ring + 3 bright orbiting energy spheres
            float c = 47.5f;
            for (int y = 24; y < 72; y++)
            {
                for (int x = 24; x < 72; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (Mathf.Abs(r - 17f) <= 2.2f)
                    {
                        tex.SetPixel(x, y, cyan);
                    }
                }
            }

            for (int i = 0; i < 3; i++)
            {
                float rad = (i * 120f + 30f) * Mathf.Deg2Rad;
                int ox = Mathf.RoundToInt(c + Mathf.Cos(rad) * 17f);
                int oy = Mathf.RoundToInt(c + Mathf.Sin(rad) * 17f);
                DrawFilledDisc(tex, ox, oy, 6, gold);
                DrawFilledDisc(tex, ox, oy, 3, Color.white);
            }

            ApplyDarkOutlineOverSolid(tex, 3, ArenaPalette.OutlineDark);
            tex.Apply();
            return SaveSprite(tex, assetPath, 96f);
        }

        private static Sprite CreateOrbitEnergyOrbSprite(string assetPath)
        {
            const int s = 64;
            var tex = NewClearTex(s);
            float c = 31.5f;
            Color gold = new(1.00f, 0.86f, 0.22f, 1f);
            Color cyan = new(0.22f, 0.86f, 1.00f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 30f) continue;

                    float nr = r / 30f;
                    float ang = Mathf.Atan2(dy, dx);
                    float swirl = Mathf.Sin(ang * 3f + r * 0.28f) * 0.5f + 0.5f;

                    Color px;
                    if (nr < 0.34f)
                    {
                        px = Color.white;
                    }
                    else if (nr < 0.66f)
                    {
                        px = Color.Lerp(gold, cyan, swirl * 0.45f);
                    }
                    else
                    {
                        float alpha = Mathf.Pow(Mathf.Clamp01((1f - nr) / 0.34f), 1.6f);
                        Color rim = Color.Lerp(cyan, gold, swirl);
                        px = new Color(rim.r, rim.g, rim.b, alpha * 0.9f);
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 64f);
        }

        private static void DrawFilledDisc(Texture2D tex, int cx, int cy, int radius, Color color)
        {
            for (int oy = -radius; oy <= radius; oy++)
            {
                for (int ox = -radius; ox <= radius; ox++)
                {
                    if (ox * ox + oy * oy > radius * radius) continue;
                    int px = Mathf.Clamp(cx + ox, 0, tex.width - 1);
                    int py = Mathf.Clamp(cy + oy, 0, tex.height - 1);
                    tex.SetPixel(px, py, color);
                }
            }
        }

        private static void DrawWeaponBadgeBase(Texture2D tex, Color accent, Color interior)
        {
            int s = tex.width;
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    if (r < 45f)
                    {
                        float halo = Mathf.Pow(1f - (r / 45f), 2.0f) * 0.48f;
                        tex.SetPixel(x, y, new Color(accent.r, accent.g, accent.b, halo));
                    }

                    // Octagonal tactical weapon crate frame
                    float ax = Mathf.Abs(dx);
                    float ay = Mathf.Abs(dy);
                    bool insideOct = ax <= 30f && ay <= 30f && (ax + ay) <= 44f;
                    if (!insideOct) continue;

                    bool border = ax >= 24.5f || ay >= 24.5f || (ax + ay) >= 38.5f;
                    tex.SetPixel(x, y, border ? accent : interior);
                }
            }
        }

        private static void DrawThickSegment(Texture2D tex, int x0, int y0, int x1, int y1, int radius, Color color)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps > 0 ? (float)i / steps : 0f;
                int cx = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int cy = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                for (int oy = -radius; oy <= radius; oy++)
                {
                    for (int ox = -radius; ox <= radius; ox++)
                    {
                        if (ox * ox + oy * oy > radius * radius) continue;
                        int px = Mathf.Clamp(cx + ox, 0, tex.width - 1);
                        int py = Mathf.Clamp(cy + oy, 0, tex.height - 1);
                        tex.SetPixel(px, py, color);
                    }
                }
            }
        }

        private static void ApplyDarkOutlineOverSolid(Texture2D tex, int thickness, Color outlineColor)
        {
            int w = tex.width;
            int h = tex.height;
            Color[] src = tex.GetPixels();
            Color[] dst = (Color[])src.Clone();

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (src[y * w + x].a > 0.85f) continue;

                    bool nearSolid = false;
                    for (int oy = -thickness; oy <= thickness && !nearSolid; oy++)
                    {
                        int ny = y + oy;
                        if (ny < 0 || ny >= h) continue;
                        for (int ox = -thickness; ox <= thickness; ox++)
                        {
                            if (ox * ox + oy * oy > thickness * thickness) continue;
                            int nx = x + ox;
                            if (nx < 0 || nx >= w) continue;
                            if (src[ny * w + nx].a > 0.85f)
                            {
                                nearSolid = true;
                                break;
                            }
                        }
                    }

                    if (nearSolid)
                    {
                        dst[y * w + x] = outlineColor;
                    }
                }
            }

            tex.SetPixels(dst);
        }

        private static Texture2D NewClearTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[size * size]);
            return tex;
        }

        private static Sprite SaveSprite(Texture2D tex, string assetPath, float ppu)
        {
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(fullPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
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
