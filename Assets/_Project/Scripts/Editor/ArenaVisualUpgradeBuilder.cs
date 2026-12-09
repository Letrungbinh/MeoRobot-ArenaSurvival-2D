using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Editor
{
    /// <summary>
    /// One-click Visual & Game-Feel Overhaul tool:
    /// - Replaces simple circles with crisp dark-outlined 2D silhouettes (Cyber Ranger + Plasma Blaster,
    ///   Spiky Void Swarmer Enemy, Glowing Energy Lance + TrailRenderer, Faceted Emerald EXP Crystal).
    /// - Upgrades Arena floor to a detailed sci-fi tactical deck with scattered landmark floor pads.
    /// - Adds soft contact shadows, pooled DamagePopup prefab, VFXManager (particles + ambient motes),
    ///   SoundManager (synthesized arcade SFX), and HUD ScreenFlashOverlay.
    /// </summary>
    public static class ArenaVisualUpgradeBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string ArtDir = "Assets/_Project/Art";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string TmpDefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("Tools/ArenaSurvival/Apply Visual & Juice Overhaul")]
        public static void ApplyVisualOverhaul()
        {
            EnsureFolder(ArtDir);
            EnsureFolder(PrefabsDir);

            // 1. Configure custom Cyber-Cat & Zombie sprites (preserving transparent PNGs in Assets/_Project/Art/)
            Sprite playerSprite = ImportExistingCharacterSprite(ArtDir + "/PlayerSprite.png", 160f)
                                  ?? CreateCyberRangerSprite(ArtDir + "/PlayerSprite.png");
            Sprite enemySprite = ImportExistingCharacterSprite(ArtDir + "/EnemySprite.png", 185f)
                                 ?? CreateVoidSwarmerSprite(ArtDir + "/EnemySprite.png");
            Sprite bulletSprite = CreatePlasmaBoltSprite(ArtDir + "/BulletSprite.png");
            Sprite expGemSprite = CreateFacetedGemSprite(ArtDir + "/ExpGemSprite.png");
            Sprite shadowSprite = CreateSoftCircleSprite(ArtDir + "/ShadowSprite.png", 64, 64f, ArenaPalette.ContactShadow, power: 1.8f);
            Sprite softParticleSprite = CreateSoftCircleSprite(ArtDir + "/SoftParticleSprite.png", 64, 64f, Color.white, power: 2.2f);
            Sprite floorTileSprite = CreateTacticalDeckTile(ArtDir + "/ArenaGridTile.png");
            Sprite propPadSprite = CreateArenaPropPadSprite(ArtDir + "/ArenaPropPad.png");

            // 2. Upgrade existing 4 prefabs IN-PLACE (preserving GUIDs and scene references)
            // Note: Cyber-Cat already holds his Air Cannon in PlayerSprite.png, so no separate floating gun sprite is added.
            UpgradePlayerPrefab(PrefabsDir + "/Player.prefab", playerSprite, shadowSprite);
            UpgradeEnemyPrefab(PrefabsDir + "/Enemy.prefab", enemySprite, shadowSprite);
            UpgradeBulletPrefab(PrefabsDir + "/Bullet.prefab", bulletSprite);
            UpgradeExpGemPrefab(PrefabsDir + "/ExpGem.prefab", expGemSprite, shadowSprite);

            // 3. Create pooled DamagePopup prefab
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath) ?? TMP_Settings.defaultFontAsset;
            GameObject damagePopupPrefab = CreateDamagePopupPrefab(PrefabsDir + "/DamagePopup.prefab", font);

            // 4. Upgrade MainGame.unity scene
            if (!File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Debug.LogError("[ArenaVisualUpgradeBuilder] MainGame.unity not found. Run Phase 1-2 builder first.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            // Refresh Player prefab instance cleanly to pick up Visual/WeaponPivot/Shadow/PlayerVisualFX
            PlayerController player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null && PrefabUtility.IsPartOfPrefabInstance(player.gameObject))
            {
                Vector3 savedPos = player.transform.position;
                PrefabUtility.RevertPrefabInstance(player.gameObject, InteractionMode.AutomatedAction);
                player.transform.position = savedPos;
            }

            // Update ArenaFloor sprite
            GameObject floorGO = GameObject.Find("ArenaFloor");
            if (floorGO != null && floorGO.TryGetComponent(out SpriteRenderer floorSR))
            {
                floorSR.sprite = floorTileSprite;
                floorSR.size = new Vector2(220f, 220f);
                floorSR.sortingOrder = -10;
            }

            // Scatter decorative low-contrast tactical landmark pads around the arena
            BuildArenaProps(propPadSprite);

            // Register DamagePopup pool in ObjectPooler
            EnsureDamagePopupPool(damagePopupPrefab);

            // Add/Update VFXManager (particles + ambient motes) with serialized WebGL-safe material
            Material vfxMat = CreateOrUpdateParticleMaterial(ArtDir + "/Mat_VFXParticle.mat", softParticleSprite);
            BuildVFXManager(vfxMat, softParticleSprite, player != null ? player.transform : null);

            // Add/Update SoundManager (procedural arcade SFX)
            BuildSoundManager();

            // Add ScreenFlashOverlay to HUDCanvas and wire HUDManager
            WireHudScreenFlash();

            // Darken camera background to match deep palette
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.backgroundColor = ArenaPalette.FloorDeep;
                mainCam.orthographicSize = 7.2f;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ArenaVisualUpgradeBuilder] Visual & Juice Overhaul applied! Press Play to see detailed sprites, weapon recoil, bullet trails, particles, floating damage popups, ambient motes, and arcade SFX.");
        }

        private static Sprite ImportExistingCharacterSprite(string assetPath, float pixelsPerUnit)
        {
            if (!File.Exists(Path.GetFullPath(assetPath)))
            {
                return null;
            }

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

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.Tight;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        // ==================== PREFAB UPGRADERS ====================

        private static void UpgradePlayerPrefab(string prefabPath, Sprite bodySprite, Sprite shadowSprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                SpriteRenderer rootSR = root.GetComponent<SpriteRenderer>();
                if (rootSR != null) Object.DestroyImmediate(rootSR);

                RemoveChildIfExists(root.transform, "Shadow");
                RemoveChildIfExists(root.transform, "Visual");
                RemoveChildIfExists(root.transform, "WeaponPivot");

                // Soft contact shadow directly under Cyber-Cat's feet
                var shadowGO = new GameObject("Shadow");
                shadowGO.transform.SetParent(root.transform, false);
                shadowGO.transform.localPosition = new Vector3(0f, -0.66f, 0f);
                shadowGO.transform.localScale = new Vector3(1.18f, 0.46f, 1f);
                var shadowSR = shadowGO.AddComponent<SpriteRenderer>();
                shadowSR.sprite = shadowSprite;
                shadowSR.sortingOrder = 1;

                // Animated Cyber-Cat character visual child
                var visualGO = new GameObject("Visual");
                visualGO.transform.SetParent(root.transform, false);
                var visualSR = visualGO.AddComponent<SpriteRenderer>();
                visualSR.sprite = bodySprite;
                visualSR.sortingOrder = 4;

                // Invisible rotating WeaponPivot so Air Cannon energy blasts fire smoothly around Cyber-Cat
                var pivotGO = new GameObject("WeaponPivot");
                pivotGO.transform.SetParent(root.transform, false);
                pivotGO.transform.localPosition = new Vector3(0f, -0.10f, 0f);

                var firePointGO = new GameObject("FirePoint");
                firePointGO.transform.SetParent(pivotGO.transform, false);
                firePointGO.transform.localPosition = new Vector3(0.62f, 0f, 0f);

                // Wire PlayerController
                PlayerController player = root.GetComponent<PlayerController>();
                if (player != null)
                {
                    var pSO = new SerializedObject(player);
                    pSO.FindProperty("spriteRenderer").objectReferenceValue = visualSR;
                    pSO.ApplyModifiedPropertiesWithoutUndo();
                }

                // Wire AutoWeapon firePoint
                AutoWeapon weapon = root.GetComponent<AutoWeapon>();
                if (weapon != null)
                {
                    var wSO = new SerializedObject(weapon);
                    wSO.FindProperty("firePoint").objectReferenceValue = firePointGO.transform;
                    wSO.ApplyModifiedPropertiesWithoutUndo();
                }

                // Add/Wire PlayerVisualFX (no separate gun sprite needed — Cyber-Cat holds his Air Cannon)
                PlayerVisualFX vfx = root.GetComponent<PlayerVisualFX>();
                if (vfx == null) vfx = root.AddComponent<PlayerVisualFX>();
                var vSO = new SerializedObject(vfx);
                vSO.FindProperty("bodyVisual").objectReferenceValue = visualGO.transform;
                vSO.FindProperty("bodyRenderer").objectReferenceValue = visualSR;
                vSO.FindProperty("weaponPivot").objectReferenceValue = pivotGO.transform;
                vSO.FindProperty("weaponSpriteTransform").objectReferenceValue = null;
                vSO.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeEnemyPrefab(string prefabPath, Sprite enemySprite, Sprite shadowSprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                SpriteRenderer rootSR = root.GetComponent<SpriteRenderer>();
                if (rootSR != null) Object.DestroyImmediate(rootSR);

                RemoveChildIfExists(root.transform, "Shadow");
                RemoveChildIfExists(root.transform, "Visual");

                var shadowGO = new GameObject("Shadow");
                shadowGO.transform.SetParent(root.transform, false);
                shadowGO.transform.localPosition = new Vector3(0f, -0.58f, 0f);
                shadowGO.transform.localScale = new Vector3(1.02f, 0.42f, 1f);
                var shadowSR = shadowGO.AddComponent<SpriteRenderer>();
                shadowSR.sprite = shadowSprite;
                shadowSR.sortingOrder = 1;

                var visualGO = new GameObject("Visual");
                visualGO.transform.SetParent(root.transform, false);
                var visualSR = visualGO.AddComponent<SpriteRenderer>();
                visualSR.sprite = enemySprite;
                visualSR.sortingOrder = 3;

                EnemyController enemy = root.GetComponent<EnemyController>();
                if (enemy != null)
                {
                    var so = new SerializedObject(enemy);
                    so.FindProperty("spriteRenderer").objectReferenceValue = visualSR;
                    so.FindProperty("visualTransform").objectReferenceValue = visualGO.transform;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeBulletPrefab(string prefabPath, Sprite bulletSprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                root.transform.localScale = new Vector3(0.95f, 0.95f, 1f);

                SpriteRenderer sr = root.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sprite = bulletSprite;
                    sr.sortingOrder = 6;
                }

                TrailRenderer trail = root.GetComponent<TrailRenderer>();
                if (trail == null) trail = root.AddComponent<TrailRenderer>();

                trail.time = 0.13f;
                trail.startWidth = 0.22f;
                trail.endWidth = 0.02f;
                trail.minVertexDistance = 0.05f;
                trail.autodestruct = false;
                trail.sortingOrder = 5;
                trail.material = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");

                var gradient = new Gradient();
                gradient.SetKeys(
                    new[]
                    {
                        new GradientColorKey(ArenaPalette.BulletCore, 0f),
                        new GradientColorKey(ArenaPalette.BulletGlow, 0.4f),
                        new GradientColorKey(ArenaPalette.BulletTrailEnd, 1f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.95f, 0f),
                        new GradientAlphaKey(0.55f, 0.5f),
                        new GradientAlphaKey(0f, 1f)
                    });
                trail.colorGradient = gradient;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeExpGemPrefab(string prefabPath, Sprite gemSprite, Sprite shadowSprite)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                root.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

                SpriteRenderer rootSR = root.GetComponent<SpriteRenderer>();
                if (rootSR != null) Object.DestroyImmediate(rootSR);

                RemoveChildIfExists(root.transform, "Shadow");
                RemoveChildIfExists(root.transform, "Visual");

                var shadowGO = new GameObject("Shadow");
                shadowGO.transform.SetParent(root.transform, false);
                shadowGO.transform.localPosition = new Vector3(0f, -0.24f, 0f);
                shadowGO.transform.localScale = new Vector3(0.55f, 0.28f, 1f);
                var shadowSR = shadowGO.AddComponent<SpriteRenderer>();
                shadowSR.sprite = shadowSprite;
                shadowSR.sortingOrder = 1;

                var visualGO = new GameObject("Visual");
                visualGO.transform.SetParent(root.transform, false);
                var visualSR = visualGO.AddComponent<SpriteRenderer>();
                visualSR.sprite = gemSprite;
                visualSR.sortingOrder = 2;

                ExpGem gem = root.GetComponent<ExpGem>();
                if (gem != null)
                {
                    var so = new SerializedObject(gem);
                    so.FindProperty("visualTransform").objectReferenceValue = visualGO.transform;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static GameObject CreateDamagePopupPrefab(string prefabPath, TMP_FontAsset font)
        {
            var go = new GameObject("DamagePopup");
            var tmp = go.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = "25";
            tmp.fontSize = 4.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = ArenaPalette.BulletCore;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.rectTransform.sizeDelta = new Vector2(4f, 1.5f);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = 20;
            }

            var popup = go.AddComponent<DamagePopup>();
            var so = new SerializedObject(popup);
            so.FindProperty("valueText").objectReferenceValue = tmp;
            so.FindProperty("defaultPoolTag").stringValue = "DamagePopup";
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        // ==================== SCENE UPGRADERS ====================

        private static void BuildArenaProps(Sprite propPadSprite)
        {
            GameObject existing = GameObject.Find("ArenaProps");
            if (existing != null) Object.DestroyImmediate(existing);

            var propsRoot = new GameObject("ArenaProps");
            var rng = new System.Random(20261209);

            for (int i = 0; i < 40; i++)
            {
                float x = (float)(rng.NextDouble() * 90.0 - 45.0);
                float y = (float)(rng.NextDouble() * 90.0 - 45.0);
                if (x * x + y * y < 9f) continue; // Keep center spawn crisp

                var pad = new GameObject($"DeckPad_{i:00}");
                pad.transform.SetParent(propsRoot.transform, false);
                pad.transform.position = new Vector3(Mathf.Round(x * 0.5f) * 2f, Mathf.Round(y * 0.5f) * 2f, 0f);
                float scale = (float)(0.85 + rng.NextDouble() * 0.65);
                pad.transform.localScale = new Vector3(scale, scale, 1f);
                pad.transform.rotation = Quaternion.Euler(0f, 0f, rng.Next(0, 4) * 90f);

                var sr = pad.AddComponent<SpriteRenderer>();
                sr.sprite = propPadSprite;
                sr.sortingOrder = -8;
            }
        }

        private static void EnsureDamagePopupPool(GameObject popupPrefab)
        {
            ObjectPooler pooler = Object.FindAnyObjectByType<ObjectPooler>();
            if (pooler == null || popupPrefab == null) return;

            var so = new SerializedObject(pooler);
            SerializedProperty poolsProp = so.FindProperty("pools");

            int foundIndex = -1;
            for (int i = 0; i < poolsProp.arraySize; i++)
            {
                if (poolsProp.GetArrayElementAtIndex(i).FindPropertyRelative("tag").stringValue == "DamagePopup")
                {
                    foundIndex = i;
                    break;
                }
            }

            if (foundIndex < 0)
            {
                foundIndex = poolsProp.arraySize;
                poolsProp.arraySize++;
            }

            SerializedProperty entry = poolsProp.GetArrayElementAtIndex(foundIndex);
            entry.FindPropertyRelative("tag").stringValue = "DamagePopup";
            entry.FindPropertyRelative("prefab").objectReferenceValue = popupPrefab;
            entry.FindPropertyRelative("initialSize").intValue = 35;
            entry.FindPropertyRelative("expandable").boolValue = true;
            entry.FindPropertyRelative("maxSize").intValue = 100;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material CreateOrUpdateParticleMaterial(string matPath, Sprite softParticleSprite)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Sprites/Default");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }

            if (softParticleSprite != null)
            {
                mat.mainTexture = softParticleSprite.texture;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildVFXManager(Material particleMaterial, Sprite softParticleSprite, Transform playerTransform)
        {
            VFXManager existing = Object.FindAnyObjectByType<VFXManager>();
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var go = new GameObject("VFXManager");
            var vfx = go.AddComponent<VFXManager>();
            var so = new SerializedObject(vfx);
            so.FindProperty("particleMaterial").objectReferenceValue = particleMaterial;
            so.FindProperty("softParticleSprite").objectReferenceValue = softParticleSprite;
            so.FindProperty("followTarget").objectReferenceValue = playerTransform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildSoundManager()
        {
            SoundManager existing = Object.FindAnyObjectByType<SoundManager>();
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var go = new GameObject("SoundManager");
            go.AddComponent<SoundManager>();
        }

        private static void WireHudScreenFlash()
        {
            HUDManager hud = Object.FindAnyObjectByType<HUDManager>();
            if (hud == null) return;

            Transform existingFlash = hud.transform.Find("ScreenFlashOverlay");
            if (existingFlash != null) Object.DestroyImmediate(existingFlash.gameObject);

            var flashGO = new GameObject("ScreenFlashOverlay", typeof(RectTransform));
            flashGO.transform.SetParent(hud.transform, false);
            flashGO.transform.SetAsFirstSibling(); // Behind panels, over world

            var rt = flashGO.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = flashGO.AddComponent<UnityEngine.UI.Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = false;

            var so = new SerializedObject(hud);
            so.FindProperty("screenFlashOverlay").objectReferenceValue = img;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ==================== HIGH-CONTRAST PROCEDURAL 2D ART ====================

        private static Sprite CreateCyberRangerSprite(string assetPath)
        {
            const int s = 128;
            var tex = NewClearTex(s);
            float cx = 63.5f;
            float cy = 63.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;

                    // Backpack thruster pods on left/back
                    bool leftPod = InsideRoundedBox(dx + 34f, dy - 16f, 10f, 14f, 4f) || InsideRoundedBox(dx + 34f, dy + 16f, 10f, 14f, 4f);
                    // Broad armored shoulders (oval taller in Y)
                    float shoulderDist = Mathf.Sqrt((dx * dx) / (34f * 34f) + (dy * dy) / (44f * 44f));
                    bool shoulders = shoulderDist <= 1f;
                    // Helmet dome slightly forward (+X)
                    float headDist = Mathf.Sqrt(((dx - 6f) * (dx - 6f)) / (27f * 27f) + (dy * dy) / (27f * 27f));
                    bool helmet = headDist <= 1f;

                    bool bodyMask = shoulders || helmet || leftPod;
                    if (!bodyMask) continue;

                    Color px = ArenaPalette.PlayerArmorDark;

                    if (shoulders)
                    {
                        float shade = Mathf.Clamp01(0.55f + (dy / 80f) + (dx / 120f));
                        px = Color.Lerp(ArenaPalette.PlayerArmorDark, ArenaPalette.PlayerPrimary, shade);
                        if (Mathf.Abs(dy) > 26f && dx > -16f && dx < 16f)
                        {
                            px = ArenaPalette.PlayerPrimary; // Shoulder pad highlight
                        }
                    }

                    if (leftPod)
                    {
                        px = ArenaPalette.PlayerGun;
                        if (dx < -38f) px = ArenaPalette.PlayerVisor; // Thruster glow strip
                    }

                    if (helmet)
                    {
                        float hShade = Mathf.Clamp01(0.45f + ((dy + 12f) / 48f));
                        px = Color.Lerp(ArenaPalette.PlayerArmorDark, ArenaPalette.PlayerPrimary, hShade);

                        // Glowing cyber visor on front (+X)
                        bool visor = InsideRoundedBox(dx - 20f, dy, 9f, 17f, 5f);
                        if (visor)
                        {
                            px = ArenaPalette.PlayerVisor;
                            if (dy > 5f && dx > 19f) px = Color.white; // Specular glint
                        }
                        else if (headDist > 0.85f)
                        {
                            px = ArenaPalette.OutlineDark;
                        }
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            ApplyDarkOutline(tex, 4, ArenaPalette.OutlineDark);
            tex.Apply();
            return SaveSprite(tex, assetPath, 96f, tiled: false);
        }

        private static Sprite CreatePlasmaBlasterSprite(string assetPath)
        {
            const int w = 96;
            const int h = 48;
            var tex = NewClearTex(w, h);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - 42f;
                    float dy = y - 24f;

                    bool stock = InsideRoundedBox(dx + 18f, dy, 16f, 8f, 3f);
                    bool body = InsideRoundedBox(dx, dy, 24f, 10f, 3f);
                    bool barrel = InsideRoundedBox(dx - 26f, dy, 16f, 6f, 2f);
                    if (!stock && !body && !barrel) continue;

                    Color px = ArenaPalette.PlayerGun;
                    if (dy > 3f) px = Color.Lerp(ArenaPalette.PlayerGun, Color.white, 0.35f);
                    if (dy < -4f) px = ArenaPalette.FloorCircuit;

                    // Glowing cyan energy core along receiver
                    if (dx > -10f && dx < 16f && Mathf.Abs(dy) <= 3f)
                    {
                        px = ArenaPalette.PlayerPrimary;
                    }

                    // Gold plasma muzzle tip
                    if (dx > 35f && Mathf.Abs(dy) <= 5f)
                    {
                        px = ArenaPalette.BulletGlow;
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            ApplyDarkOutline(tex, 3, ArenaPalette.OutlineDark);
            tex.Apply();
            return SaveSprite(tex, assetPath, 96f, tiled: false);
        }

        private static Sprite CreateVoidSwarmerSprite(string assetPath)
        {
            const int s = 128;
            var tex = NewClearTex(s);
            float cx = 63.5f;
            float cy = 63.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);

                    // Spiky aggressive silhouette (6 radial carapace spikes + twin front mandibles)
                    float spike = 34f + 13f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 3f)), 2.2f);
                    bool mandibles = (dx > 18f && dx < 46f) && (Mathf.Abs(Mathf.Abs(dy) - (20f - (dx - 18f) * 0.42f)) < 5.5f);
                    if (r > spike && !mandibles) continue;

                    float shade = Mathf.Clamp01(0.35f + (1f - r / 48f) * 0.65f);
                    Color px = Color.Lerp(ArenaPalette.EnemyDark, ArenaPalette.EnemyPrimary, shade);

                    // Armored dorsal ridge
                    if (r < 22f)
                    {
                        px = Color.Lerp(ArenaPalette.EnemyPrimary, ArenaPalette.EnemyEye, 0.25f);
                    }

                    if (mandibles)
                    {
                        px = ArenaPalette.EnemyEye;
                    }

                    // Two menacing glowing orange eyes facing forward
                    float eye1 = Vector2.Distance(new Vector2(dx, dy), new Vector2(14f, 11f));
                    float eye2 = Vector2.Distance(new Vector2(dx, dy), new Vector2(14f, -11f));
                    if (eye1 < 6.5f || eye2 < 6.5f)
                    {
                        px = (eye1 < 3f || eye2 < 3f) ? ArenaPalette.BulletCore : ArenaPalette.EnemyEye;
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            ApplyDarkOutline(tex, 4, ArenaPalette.OutlineDark);
            tex.Apply();
            return SaveSprite(tex, assetPath, 96f, tiled: false);
        }

        private static Sprite CreatePlasmaBoltSprite(string assetPath)
        {
            const int w = 64;
            const int h = 32;
            var tex = NewClearTex(w, h);
            float cx = 34f;
            float cy = 15.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - cx) / 26f;
                    float ny = (y - cy) / 11f;
                    // Elongated teardrop plasma bolt pointing +X
                    float taper = nx < 0f ? 1f + nx * 0.55f : 1f - nx * 0.35f;
                    float dist = Mathf.Sqrt(nx * nx + (ny / Mathf.Max(0.2f, taper)) * (ny / Mathf.Max(0.2f, taper)));
                    if (dist > 1f) continue;

                    Color px;
                    if (dist < 0.42f)
                    {
                        px = ArenaPalette.BulletCore;
                    }
                    else if (dist < 0.78f)
                    {
                        px = ArenaPalette.BulletGlow;
                    }
                    else
                    {
                        float alpha = Mathf.Clamp01((1f - dist) / 0.22f);
                        px = new Color(ArenaPalette.BulletTrailEnd.r, ArenaPalette.BulletTrailEnd.g, ArenaPalette.BulletTrailEnd.b, alpha);
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 64f, tiled: false);
        }

        private static Sprite CreateFacetedGemSprite(string assetPath)
        {
            const int s = 64;
            var tex = NewClearTex(s);
            float c = 31.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float diamond = Mathf.Abs(dx) * 1.25f + Mathf.Abs(dy) * 0.90f;

                    // Soft emerald outer halo
                    if (diamond > 22f && r < 29f)
                    {
                        float glowAlpha = Mathf.Clamp01(1f - (r / 29f)) * 0.38f;
                        tex.SetPixel(x, y, new Color(ArenaPalette.ExpPrimary.r, ArenaPalette.ExpPrimary.g, ArenaPalette.ExpPrimary.b, glowAlpha));
                        continue;
                    }

                    if (diamond > 22f) continue;

                    Color px;
                    if (diamond > 18.5f)
                    {
                        px = ArenaPalette.OutlineDark;
                    }
                    else if (dx <= 0f && dy >= 0f)
                    {
                        px = ArenaPalette.ExpBright; // Top-left lit facet
                    }
                    else if (dx > 0f && dy < 0f)
                    {
                        px = ArenaPalette.ExpDark; // Bottom-right shaded facet
                    }
                    else
                    {
                        px = ArenaPalette.ExpPrimary;
                    }

                    if (Vector2.Distance(new Vector2(dx, dy), new Vector2(-4f, 6f)) < 3.5f)
                    {
                        px = Color.white; // Sparkle glint
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 64f, tiled: false);
        }

        private static Sprite CreateSoftCircleSprite(string assetPath, int size, float ppu, Color tint, float power)
        {
            var tex = NewClearTex(size);
            float c = (size - 1) * 0.5f;
            float maxR = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / maxR;
                    if (r >= 1f) continue;

                    float alpha = Mathf.Pow(1f - r, power) * tint.a;
                    tex.SetPixel(x, y, new Color(tint.r, tint.g, tint.b, alpha));
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, ppu, tiled: false);
        }

        private static Sprite CreateTacticalDeckTile(string assetPath)
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool altQuad = (x < 128) ^ (y < 128);
                    Color px = altQuad ? ArenaPalette.FloorDeep : ArenaPalette.FloorTileAlt;

                    // Subtle diagonal brushed tech lines inside tiles
                    if (((x + y) % 32) == 0)
                    {
                        px = Color.Lerp(px, ArenaPalette.FloorGrid, 0.22f);
                    }

                    // Crisp main grid seams
                    bool mainSeam = x < 2 || y < 2 || (x >= 127 && x <= 128) || (y >= 127 && y <= 128);
                    if (mainSeam)
                    {
                        px = ArenaPalette.FloorGrid;
                    }

                    // Glowing corner circuit nodes at intersections
                    bool atCorner = (x < 7 || x > 249 || Mathf.Abs(x - 128) < 5) && (y < 7 || y > 249 || Mathf.Abs(y - 128) < 5);
                    if (atCorner)
                    {
                        px = ArenaPalette.FloorCircuit;
                    }

                    // Tiny recessed bolts inside each quadrant
                    int qx = x % 128;
                    int qy = y % 128;
                    if ((qx == 16 || qx == 112) && (qy == 16 || qy == 112))
                    {
                        px = ArenaPalette.FloorCircuit;
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 128f, tiled: true);
        }

        private static Sprite CreateArenaPropPadSprite(string assetPath)
        {
            const int s = 128;
            var tex = NewClearTex(s);
            float c = 63.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float ax = Mathf.Abs(x - c);
                    float ay = Mathf.Abs(y - c);
                    // Chamfered octagon plate
                    if (ax > 52f || ay > 52f || (ax + ay) > 84f) continue;

                    Color px = ArenaPalette.PropPlate;
                    bool border = ax > 48f || ay > 48f || (ax + ay) > 80f;
                    if (border)
                    {
                        px = ArenaPalette.FloorCircuit;
                    }
                    else if ((ax > 36f && ax < 44f) && (ay > 36f && ay < 44f))
                    {
                        // Subtle dimmed cyan tech corner pip
                        px = Color.Lerp(ArenaPalette.FloorCircuit, ArenaPalette.PropGlow, 0.35f);
                    }
                    else if (ax < 18f && ay < 18f && (Mathf.Abs(ax - ay) < 2.5f))
                    {
                        px = ArenaPalette.FloorGrid;
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 64f, tiled: false);
        }

        private static bool InsideRoundedBox(float dx, float dy, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Max(Mathf.Abs(dx) - (halfW - radius), 0f);
            float qy = Mathf.Max(Mathf.Abs(dy) - (halfH - radius), 0f);
            return (qx * qx + qy * qy) <= radius * radius;
        }

        private static void ApplyDarkOutline(Texture2D tex, int thickness, Color outlineColor)
        {
            int w = tex.width;
            int h = tex.height;
            Color[] src = tex.GetPixels();
            Color[] dst = (Color[])src.Clone();

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (src[y * w + x].a > 0.1f) continue;

                    bool nearOpaque = false;
                    for (int oy = -thickness; oy <= thickness && !nearOpaque; oy++)
                    {
                        int ny = y + oy;
                        if (ny < 0 || ny >= h) continue;
                        for (int ox = -thickness; ox <= thickness; ox++)
                        {
                            if (ox * ox + oy * oy > thickness * thickness) continue;
                            int nx = x + ox;
                            if (nx < 0 || nx >= w) continue;
                            if (src[ny * w + nx].a > 0.5f)
                            {
                                nearOpaque = true;
                                break;
                            }
                        }
                    }

                    if (nearOpaque)
                    {
                        dst[y * w + x] = outlineColor;
                    }
                }
            }

            tex.SetPixels(dst);
        }

        private static Texture2D NewClearTex(int size) => NewClearTex(size, size);

        private static Texture2D NewClearTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[w * h]);
            return tex;
        }

        private static Sprite SaveSprite(Texture2D tex, string assetPath, float ppu, bool tiled)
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
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = tiled ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void RemoveChildIfExists(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child != null) Object.DestroyImmediate(child.gameObject);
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
