using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Editor
{
    /// <summary>
    /// One-click Editor tool that generates glowing Magnet, Shield, and Medkit pickup sprites,
    /// creates their pooled prefabs, attaches the protective ShieldBubble visual to Player.prefab,
    /// wires PickupSpawner + ObjectPooler pools + HUD Shield countdown pill in MainGame.unity.
    /// </summary>
    public static class ArenaPickupBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string PickupsArtDir = "Assets/_Project/Art/Pickups";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string ShadowSpritePath = "Assets/_Project/Art/ShadowSprite.png";
        private const string RoundedPanelPath = "Assets/_Project/Art/UI/UI_RoundedPanel.png";
        private const string BarFillPath = "Assets/_Project/Art/UI/UI_BarFill.png";
        private const string TmpDefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/ArenaSurvival/Add Arena Pickups (Magnet, Shield, Medkit)")]
        public static void AddArenaPickups()
        {
            if (!File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Debug.LogError("[ArenaPickupBuilder] MainGame.unity not found.");
                return;
            }

            EnsureFolder(PickupsArtDir);
            EnsureFolder(PrefabsDir);

            // 1. Generate high-contrast pickup sprites & protective Shield Bubble
            Sprite magnetSprite = CreateMagnetPickupSprite(PickupsArtDir + "/Pickup_Magnet.png");
            Sprite shieldSprite = CreateShieldPickupSprite(PickupsArtDir + "/Pickup_Shield.png");
            Sprite healSprite = CreateHealPickupSprite(PickupsArtDir + "/Pickup_Heal.png");
            Sprite shieldBubbleSprite = CreateShieldBubbleSprite(PickupsArtDir + "/ShieldBubble.png");
            Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowSpritePath);

            // 2. Create 3 pooled pickup prefabs
            GameObject magnetPrefab = CreatePickupPrefab(
                PrefabsDir + "/Pickup_Magnet.prefab", "Pickup_Magnet", PickupType.Magnet, magnetSprite, shadowSprite, 6f, 35f);
            GameObject shieldPrefab = CreatePickupPrefab(
                PrefabsDir + "/Pickup_Shield.prefab", "Pickup_Shield", PickupType.Shield, shieldSprite, shadowSprite, 6f, 35f);
            GameObject healPrefab = CreatePickupPrefab(
                PrefabsDir + "/Pickup_Heal.prefab", "Pickup_Heal", PickupType.Heal, healSprite, shadowSprite, 6f, 35f);

            // 3. Add ShieldBubble child onto Player.prefab and wire PlayerVisualFX
            AttachShieldBubbleToPlayerPrefab(PrefabsDir + "/Player.prefab", shieldBubbleSprite);

            // 4. Wire into MainGame.unity
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null && PrefabUtility.IsPartOfPrefabInstance(player.gameObject))
            {
                Vector3 pos = player.transform.position;
                PrefabUtility.RevertPrefabInstance(player.gameObject, InteractionMode.AutomatedAction);
                player.transform.position = pos;
            }

            RegisterPickupPools(magnetPrefab, shieldPrefab, healPrefab);
            BuildPickupSpawner(player);
            AddHudShieldPill();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ArenaPickupBuilder] Added Magnet, Shield, and Medkit pickups + ShieldBubble + HUD countdown pill to MainGame.unity!");
        }

        private static GameObject CreatePickupPrefab(
            string prefabPath,
            string poolTag,
            PickupType type,
            Sprite iconSprite,
            Sprite shadowSprite,
            float shieldDuration,
            float healAmount)
        {
            var go = new GameObject(poolTag);
            int expGemLayer = LayerMask.NameToLayer("ExpGem");
            if (expGemLayer >= 0) go.layer = expGemLayer;

            if (shadowSprite != null)
            {
                var shadowGO = new GameObject("Shadow");
                shadowGO.transform.SetParent(go.transform, false);
                shadowGO.transform.localPosition = new Vector3(0f, -0.34f, 0f);
                shadowGO.transform.localScale = new Vector3(0.78f, 0.34f, 1f);
                var shadowSR = shadowGO.AddComponent<SpriteRenderer>();
                shadowSR.sprite = shadowSprite;
                shadowSR.sortingOrder = 1;
            }

            var visualGO = new GameObject("Visual");
            visualGO.transform.SetParent(go.transform, false);
            var visualSR = visualGO.AddComponent<SpriteRenderer>();
            visualSR.sprite = iconSprite;
            visualSR.sortingOrder = 3;

            var pickup = go.AddComponent<ArenaPickup>();
            var col = go.GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;

            var so = new SerializedObject(pickup);
            so.FindProperty("pickupType").enumValueIndex = (int)type;
            so.FindProperty("shieldDuration").floatValue = shieldDuration;
            so.FindProperty("healAmount").floatValue = healAmount;
            so.FindProperty("defaultPoolTag").stringValue = poolTag;
            so.FindProperty("visualTransform").objectReferenceValue = visualGO.transform;
            so.FindProperty("visualRenderer").objectReferenceValue = visualSR;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void AttachShieldBubbleToPlayerPrefab(string prefabPath, Sprite shieldBubbleSprite)
        {
            if (!File.Exists(Path.GetFullPath(prefabPath))) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform old = root.transform.Find("ShieldBubble");
                if (old != null) Object.DestroyImmediate(old.gameObject);

                var bubbleGO = new GameObject("ShieldBubble");
                bubbleGO.transform.SetParent(root.transform, false);
                bubbleGO.transform.localPosition = new Vector3(0f, -0.04f, 0f);
                bubbleGO.transform.localScale = new Vector3(1.15f, 1.15f, 1f);

                var bubbleSR = bubbleGO.AddComponent<SpriteRenderer>();
                bubbleSR.sprite = shieldBubbleSprite;
                bubbleSR.color = new Color(0.55f, 0.92f, 1f, 0.82f);
                bubbleSR.sortingOrder = 7;
                bubbleSR.enabled = false;

                PlayerVisualFX vfx = root.GetComponent<PlayerVisualFX>();
                if (vfx != null)
                {
                    var so = new SerializedObject(vfx);
                    so.FindProperty("shieldBubbleRenderer").objectReferenceValue = bubbleSR;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RegisterPickupPools(GameObject magnetPrefab, GameObject shieldPrefab, GameObject healPrefab)
        {
            ObjectPooler pooler = Object.FindAnyObjectByType<ObjectPooler>();
            if (pooler == null) return;

            var so = new SerializedObject(pooler);
            SerializedProperty poolsProp = so.FindProperty("pools");

            UpsertPool(poolsProp, "Pickup_Magnet", magnetPrefab, 5, true, 15);
            UpsertPool(poolsProp, "Pickup_Shield", shieldPrefab, 5, true, 15);
            UpsertPool(poolsProp, "Pickup_Heal", healPrefab, 5, true, 15);

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpsertPool(SerializedProperty poolsProp, string tag, GameObject prefab, int initialSize, bool expandable, int maxSize)
        {
            if (prefab == null) return;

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
                idx = poolsProp.arraySize;
                poolsProp.arraySize++;
            }

            SerializedProperty entry = poolsProp.GetArrayElementAtIndex(idx);
            entry.FindPropertyRelative("tag").stringValue = tag;
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("initialSize").intValue = initialSize;
            entry.FindPropertyRelative("expandable").boolValue = expandable;
            entry.FindPropertyRelative("maxSize").intValue = maxSize;
        }

        private static void BuildPickupSpawner(PlayerController player)
        {
            PickupSpawner existing = Object.FindAnyObjectByType<PickupSpawner>();
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var go = new GameObject("PickupSpawner");
            var spawner = go.AddComponent<PickupSpawner>();
            var so = new SerializedObject(spawner);
            so.FindProperty("playerController").objectReferenceValue = player;
            so.FindProperty("firstSpawnDelay").floatValue = 5f;
            so.FindProperty("spawnInterval").floatValue = 12f;
            so.FindProperty("maxActivePickups").intValue = 6;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddHudShieldPill()
        {
            HUDManager hud = Object.FindAnyObjectByType<HUDManager>();
            if (hud == null) return;

            Transform oldPill = hud.transform.Find("ShieldStatusPill");
            if (oldPill != null) Object.DestroyImmediate(oldPill.gameObject);

            Sprite roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPanelPath);
            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BarFillPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath) ?? TMP_Settings.defaultFontAsset;

            var pillGO = new GameObject("ShieldStatusPill", typeof(RectTransform));
            pillGO.transform.SetParent(hud.transform, false);
            var pillRT = pillGO.GetComponent<RectTransform>();
            pillRT.anchorMin = new Vector2(0f, 1f);
            pillRT.anchorMax = new Vector2(0f, 1f);
            pillRT.pivot = new Vector2(0f, 1f);
            pillRT.anchoredPosition = new Vector2(160f, -92f);
            pillRT.sizeDelta = new Vector2(240f, 36f);

            var bgImg = pillGO.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = roundedSprite;
            bgImg.type = roundedSprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            bgImg.color = new Color(0.06f, 0.09f, 0.16f, 0.90f);
            bgImg.raycastTarget = false;

            var trackGO = new GameObject("ShieldTrack", typeof(RectTransform));
            trackGO.transform.SetParent(pillGO.transform, false);
            var trackRT = trackGO.GetComponent<RectTransform>();
            trackRT.anchorMin = Vector2.zero;
            trackRT.anchorMax = Vector2.one;
            trackRT.offsetMin = new Vector2(6f, 6f);
            trackRT.offsetMax = new Vector2(-6f, -6f);
            var trackImg = trackGO.AddComponent<UnityEngine.UI.Image>();
            trackImg.sprite = fillSprite;
            trackImg.color = new Color(0.04f, 0.06f, 0.11f, 0.95f);
            trackImg.raycastTarget = false;

            var fillGO = new GameObject("ShieldFill", typeof(RectTransform));
            fillGO.transform.SetParent(trackGO.transform, false);
            var fillRT = fillGO.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = Vector2.one;
            fillRT.offsetMin = Vector2.zero;
            fillRT.offsetMax = Vector2.zero;
            var fillImg = fillGO.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = fillSprite;
            fillImg.color = new Color(0.22f, 0.74f, 0.97f, 1f);
            fillImg.type = UnityEngine.UI.Image.Type.Filled;
            fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            fillImg.raycastTarget = false;

            var labelGO = new GameObject("ShieldTimerText", typeof(RectTransform));
            labelGO.transform.SetParent(pillGO.transform, false);
            var labelRT = labelGO.GetComponent<RectTransform>();
            labelRT.anchorMin = Vector2.zero;
            labelRT.anchorMax = Vector2.one;
            labelRT.offsetMin = new Vector2(8f, 2f);
            labelRT.offsetMax = new Vector2(-8f, -2f);
            var tmp = labelGO.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = "SHIELD  6.0s";
            tmp.fontSize = 19f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            pillGO.SetActive(false);

            var so = new SerializedObject(hud);
            so.FindProperty("shieldStatusRoot").objectReferenceValue = pillGO;
            so.FindProperty("shieldFillImage").objectReferenceValue = fillImg;
            so.FindProperty("shieldTimerText").objectReferenceValue = tmp;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ==================== PROCEDURAL PICKUP SPRITES ====================

        private static Sprite CreateMagnetPickupSprite(string assetPath)
        {
            const int s = 96;
            var tex = NewClearTex(s);
            float cx = 47.5f;
            float cy = 47.5f;

            Color red = new(0.94f, 0.24f, 0.28f, 1f);
            Color silver = new(0.90f, 0.95f, 1f, 1f);
            Color glow = new(0.22f, 0.74f, 0.97f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float rCenter = Mathf.Sqrt(dx * dx + dy * dy);

                    // Soft cyan aura behind icon
                    if (rCenter < 44f)
                    {
                        float halo = Mathf.Pow(1f - (rCenter / 44f), 2.2f) * 0.42f;
                        tex.SetPixel(x, y, new Color(glow.r, glow.g, glow.b, halo));
                    }

                    // U-shaped horseshoe magnet opening upward (+Y)
                    float rArc = Mathf.Sqrt(dx * dx + (dy + 4f) * (dy + 4f));
                    bool bottomArc = dy <= -4f && rArc >= 14f && rArc <= 29f;
                    bool leftArm = dy > -4f && dy <= 24f && dx >= -29f && dx <= -14f;
                    bool rightArm = dy > -4f && dy <= 24f && dx >= 14f && dx <= 29f;

                    if (bottomArc || leftArm || rightArm)
                    {
                        bool isTip = dy >= 13f;
                        Color px = isTip ? silver : red;
                        if (!isTip && rArc < 21f && dy < 8f) px = Color.Lerp(red, new Color(0.55f, 0.08f, 0.12f, 1f), 0.35f);
                        tex.SetPixel(x, y, px);
                    }
                    else if (dy > 26f && dy < 38f && Mathf.Abs(dx) < 16f)
                    {
                        // Small electric cyan magnetic wave between poles
                        float waveR = Mathf.Sqrt(dx * dx + (dy - 22f) * (dy - 22f));
                        if (Mathf.Abs(waveR - 11f) < 2.2f)
                        {
                            tex.SetPixel(x, y, ArenaPalette.PlayerVisor);
                        }
                    }
                }
            }

            ApplyDarkOutlineOverSolid(tex, 3, ArenaPalette.OutlineDark);
            tex.Apply();
            return SaveSprite(tex, assetPath, 96f);
        }

        private static Sprite CreateShieldPickupSprite(string assetPath)
        {
            const int s = 96;
            var tex = NewClearTex(s);
            float cx = 47.5f;
            float cy = 47.5f;

            Color mainCyan = new(0.22f, 0.74f, 0.97f, 1f);
            Color deepBlue = new(0.06f, 0.34f, 0.62f, 1f);
            Color bright = new(0.84f, 0.97f, 1f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    if (r < 44f)
                    {
                        float halo = Mathf.Pow(1f - (r / 44f), 2.1f) * 0.45f;
                        tex.SetPixel(x, y, new Color(mainCyan.r, mainCyan.g, mainCyan.b, halo));
                    }

                    // Classic crest shield shape: flat-ish top, tapered bottom point
                    float maxHalfW = dy >= 0f
                        ? 27f - (dy * 0.18f)
                        : Mathf.Max(0f, 27f * (1f - Mathf.Pow(-dy / 31f, 1.35f)));
                    bool insideShield = dy <= 28f && dy >= -31f && Mathf.Abs(dx) <= maxHalfW;
                    if (!insideShield) continue;

                    bool innerRim = Mathf.Abs(dx) > maxHalfW - 4.5f || dy > 23.5f || dy < -26f;
                    Color px = innerRim ? bright : (dx < 0f ? mainCyan : deepBlue);

                    // Glowing core diamond emblem
                    if (Mathf.Abs(dx) + Mathf.Abs(dy - 2f) < 10f)
                    {
                        px = bright;
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            ApplyDarkOutlineOverSolid(tex, 3, ArenaPalette.OutlineDark);
            tex.Apply();
            return SaveSprite(tex, assetPath, 96f);
        }

        private static Sprite CreateHealPickupSprite(string assetPath)
        {
            const int s = 96;
            var tex = NewClearTex(s);
            float cx = 47.5f;
            float cy = 47.5f;

            Color green = new(0.16f, 0.84f, 0.46f, 1f);
            Color white = new(0.96f, 1f, 0.98f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    if (r < 44f)
                    {
                        float halo = Mathf.Pow(1f - (r / 44f), 2.1f) * 0.44f;
                        tex.SetPixel(x, y, new Color(green.r, green.g, green.b, halo));
                    }

                    float qx = Mathf.Max(Mathf.Abs(dx) - 18f, 0f);
                    float qy = Mathf.Max(Mathf.Abs(dy) - 18f, 0f);
                    bool insideBox = (qx * qx + qy * qy) <= 10f * 10f;
                    if (!insideBox) continue;

                    bool cross = (Mathf.Abs(dx) <= 6f && Mathf.Abs(dy) <= 17f) || (Mathf.Abs(dy) <= 6f && Mathf.Abs(dx) <= 17f);
                    tex.SetPixel(x, y, cross ? white : green);
                }
            }

            ApplyDarkOutlineOverSolid(tex, 3, ArenaPalette.OutlineDark);
            tex.Apply();
            return SaveSprite(tex, assetPath, 96f);
        }

        private static Sprite CreateShieldBubbleSprite(string assetPath)
        {
            const int s = 160;
            var tex = NewClearTex(s);
            float c = (s - 1) * 0.5f;
            float outerR = 74f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > outerR + 1.5f) continue;

                    float nr = r / outerR;
                    float ang = Mathf.Atan2(dy, dx);

                    // Translucent glassy dome fill + crisp bright glowing cyan rim + sci-fi ring ticks
                    float fillAlpha = 0.08f + Mathf.Pow(nr, 3.2f) * 0.34f;
                    float rim = Mathf.Exp(-Mathf.Pow((nr - 0.94f) / 0.045f, 2f));
                    float ticks = (nr > 0.82f && nr < 0.90f && Mathf.Sin(ang * 12f) > 0.65f) ? 0.45f : 0f;

                    // Specular crescent highlight at top-left
                    float specDist = Vector2.Distance(new Vector2(dx, dy), new Vector2(-24f, 28f));
                    float spec = (nr < 0.88f && specDist < 22f) ? (1f - specDist / 22f) * 0.32f : 0f;

                    float alpha = Mathf.Clamp01(fillAlpha + rim * 0.82f + ticks + spec);
                    if (r > outerR) alpha *= Mathf.Clamp01(1f - (r - outerR) / 1.5f);

                    Color col = Color.Lerp(ArenaPalette.PlayerPrimary, Color.white, Mathf.Clamp01(rim * 0.7f + spec));
                    tex.SetPixel(x, y, new Color(col.r, col.g, col.b, alpha));
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 96f);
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
