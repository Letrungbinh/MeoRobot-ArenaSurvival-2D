using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Editor
{
    /// <summary>
    /// Editor utility that generates crisp placeholder 2D sprites, configures Layers,
    /// builds the 4 core Prefabs (Player, Enemy, Bullet, ExpGem), and assembles MainGame.unity.
    /// Excluded automatically from runtime/WebGL builds because it resides in an Editor folder.
    /// </summary>
    public static class ArenaSceneBuilder
    {
        private const string ArtDir = "Assets/_Project/Art";
        private const string PrefabsDir = "Assets/_Project/Prefabs";
        private const string ScenesDir = "Assets/_Project/Scenes";
        private const string MainScenePath = ScenesDir + "/MainGame.unity";

        private const int LayerEnemy = 6;
        private const int LayerPlayer = 7;
        private const int LayerBullet = 8;
        private const int LayerExpGem = 9;

        [MenuItem("Tools/ArenaSurvival/Build Phase 1-2 Scene & Prefabs")]
        public static void BuildSceneAndPrefabs()
        {
            EnsureFolder(ArtDir);
            EnsureFolder(PrefabsDir);
            EnsureFolder(ScenesDir);

            ConfigureLayers();

            Sprite playerSprite = CreateDiscSprite(
                ArtDir + "/PlayerSprite.png", 64, 64f,
                fillColor: new Color(0.20f, 0.72f, 0.98f, 1f),
                ringColor: new Color(0.78f, 0.95f, 1f, 1f),
                borderColor: new Color(0.06f, 0.16f, 0.28f, 1f));

            Sprite enemySprite = CreateDiscSprite(
                ArtDir + "/EnemySprite.png", 64, 64f,
                fillColor: new Color(0.92f, 0.26f, 0.30f, 1f),
                ringColor: new Color(1f, 0.62f, 0.56f, 1f),
                borderColor: new Color(0.32f, 0.06f, 0.08f, 1f));

            Sprite bulletSprite = CreateDiscSprite(
                ArtDir + "/BulletSprite.png", 32, 64f,
                fillColor: new Color(1f, 0.85f, 0.22f, 1f),
                ringColor: new Color(1f, 0.98f, 0.80f, 1f),
                borderColor: new Color(0.75f, 0.45f, 0.05f, 1f));

            Sprite expGemSprite = CreateDiamondSprite(
                ArtDir + "/ExpGemSprite.png", 32, 64f,
                fillColor: new Color(0.18f, 0.90f, 0.48f, 1f),
                coreColor: new Color(0.75f, 1f, 0.85f, 1f),
                borderColor: new Color(0.05f, 0.32f, 0.16f, 1f));

            Sprite floorTileSprite = CreateGridTileSprite(
                ArtDir + "/ArenaGridTile.png", 128, 128f,
                bgColor: new Color(0.10f, 0.125f, 0.17f, 1f),
                gridColor: new Color(0.15f, 0.19f, 0.26f, 1f));

            GameObject bulletPrefab = CreateBulletPrefab(bulletSprite);
            GameObject expGemPrefab = CreateExpGemPrefab(expGemSprite);
            GameObject enemyPrefab = CreateEnemyPrefab(enemySprite);
            GameObject playerPrefab = CreatePlayerPrefab(playerSprite);

            BuildMainGameScene(floorTileSprite, playerPrefab, enemyPrefab, bulletPrefab, expGemPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            VerifySetup(playerPrefab, enemyPrefab, bulletPrefab, expGemPrefab);
            Debug.Log("[ArenaSceneBuilder] Successfully built sprites, layers, prefabs, and MainGame.unity.");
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

        private static void ConfigureLayers()
        {
            Object[] tagAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagAssets == null || tagAssets.Length == 0)
            {
                Debug.LogError("[ArenaSceneBuilder] Could not load ProjectSettings/TagManager.asset");
                return;
            }

            var tagManager = new SerializedObject(tagAssets[0]);
            SerializedProperty layersProp = tagManager.FindProperty("layers");

            SetLayerIfNeeded(layersProp, LayerEnemy, "Enemy");
            SetLayerIfNeeded(layersProp, LayerPlayer, "Player");
            SetLayerIfNeeded(layersProp, LayerBullet, "Bullet");
            SetLayerIfNeeded(layersProp, LayerExpGem, "ExpGem");

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayerIfNeeded(SerializedProperty layersProp, int index, string layerName)
        {
            if (layersProp == null || index < 0 || index >= layersProp.arraySize)
            {
                return;
            }

            SerializedProperty elem = layersProp.GetArrayElementAtIndex(index);
            if (elem.stringValue != layerName)
            {
                elem.stringValue = layerName;
            }
        }

        private static Sprite CreateDiscSprite(
            string assetPath,
            int size,
            float pixelsPerUnit,
            Color fillColor,
            Color ringColor,
            Color borderColor)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float outerRadius = size * 0.46f;
            float borderStart = outerRadius - Mathf.Max(2f, size * 0.08f);
            float innerRingOuter = outerRadius * 0.52f;
            float innerRingInner = outerRadius * 0.30f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    Color px;
                    if (dist > outerRadius + 1f)
                    {
                        px = Color.clear;
                    }
                    else if (dist > outerRadius)
                    {
                        float alpha = 1f - (dist - outerRadius);
                        px = new Color(borderColor.r, borderColor.g, borderColor.b, alpha);
                    }
                    else if (dist >= borderStart)
                    {
                        px = borderColor;
                    }
                    else if (dist >= innerRingInner && dist <= innerRingOuter)
                    {
                        px = ringColor;
                    }
                    else
                    {
                        px = fillColor;
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit, tiled: false);
        }

        private static Sprite CreateDiamondSprite(
            string assetPath,
            int size,
            float pixelsPerUnit,
            Color fillColor,
            Color coreColor,
            Color borderColor)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float maxDist = size * 0.44f;
            float borderStart = maxDist - Mathf.Max(2f, size * 0.11f);
            float coreEnd = maxDist * 0.38f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float manhattan = Mathf.Abs(x - center) * 1.15f + Mathf.Abs(y - center) * 0.90f;

                    Color px;
                    if (manhattan > maxDist + 1f)
                    {
                        px = Color.clear;
                    }
                    else if (manhattan > maxDist)
                    {
                        float alpha = 1f - (manhattan - maxDist);
                        px = new Color(borderColor.r, borderColor.g, borderColor.b, alpha);
                    }
                    else if (manhattan >= borderStart)
                    {
                        px = borderColor;
                    }
                    else if (manhattan <= coreEnd)
                    {
                        px = coreColor;
                    }
                    else
                    {
                        px = fillColor;
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit, tiled: false);
        }

        private static Sprite CreateGridTileSprite(
            string assetPath,
            int size,
            float pixelsPerUnit,
            Color bgColor,
            Color gridColor)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < 2 || y < 2;
                    tex.SetPixel(x, y, isBorder ? gridColor : bgColor);
                }
            }

            tex.Apply();
            return SaveTextureAsSprite(tex, assetPath, pixelsPerUnit, tiled: true);
        }

        private static Sprite SaveTextureAsSprite(Texture2D tex, string assetPath, float pixelsPerUnit, bool tiled)
        {
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string fullPath = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
            File.WriteAllBytes(fullPath, png);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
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

        private static GameObject CreateBulletPrefab(Sprite sprite)
        {
            var go = new GameObject("Bullet");
            go.layer = LayerBullet;
            go.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;

            var bullet = go.AddComponent<Bullet>();
            var rb = go.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.linearDamping = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            var col = go.GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.20f;

            var so = new SerializedObject(bullet);
            so.FindProperty("enemyLayer").intValue = 1 << LayerEnemy;
            so.FindProperty("defaultPoolTag").stringValue = "Bullet";
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabsDir + "/Bullet.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateExpGemPrefab(Sprite sprite)
        {
            var go = new GameObject("ExpGem");
            go.layer = LayerExpGem;
            go.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 2;

            var gem = go.AddComponent<ExpGem>();
            var col = go.GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.22f;

            var so = new SerializedObject(gem);
            so.FindProperty("defaultExpAmount").intValue = 10;
            so.FindProperty("defaultPoolTag").stringValue = "ExpGem";
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabsDir + "/ExpGem.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreateEnemyPrefab(Sprite sprite)
        {
            var go = new GameObject("Enemy");
            go.layer = LayerEnemy;
            go.transform.localScale = new Vector3(0.90f, 0.90f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 3;

            var enemy = go.AddComponent<EnemyController>();
            var rb = go.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.linearDamping = 0f;
            rb.mass = 1f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            var col = go.GetComponent<CircleCollider2D>();
            col.isTrigger = false;
            col.radius = 0.42f;

            var so = new SerializedObject(enemy);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("enemyPoolTag").stringValue = "Enemy";
            so.FindProperty("expGemPoolTag").stringValue = "ExpGem";
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabsDir + "/Enemy.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static GameObject CreatePlayerPrefab(Sprite sprite)
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            go.layer = LayerPlayer;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 4;

            var player = go.AddComponent<PlayerController>();
            var rb = go.GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.linearDamping = 0f;
            rb.mass = 10f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = false;
            col.radius = 0.44f;

            var playerSO = new SerializedObject(player);
            playerSO.FindProperty("moveSpeed").floatValue = 5.5f;
            playerSO.FindProperty("maxHealth").floatValue = 100f;
            playerSO.FindProperty("spriteRenderer").objectReferenceValue = sr;
            playerSO.ApplyModifiedPropertiesWithoutUndo();

            var weapon = go.AddComponent<AutoWeapon>();
            var weaponSO = new SerializedObject(weapon);
            weaponSO.FindProperty("attackRange").floatValue = 8f;
            weaponSO.FindProperty("enemyLayer").intValue = 1 << LayerEnemy;
            weaponSO.FindProperty("fireRate").floatValue = 2.2f;
            weaponSO.FindProperty("bulletDamage").floatValue = 50f;
            weaponSO.FindProperty("bulletSpeed").floatValue = 14f;
            weaponSO.FindProperty("bulletLifetime").floatValue = 2.5f;
            weaponSO.FindProperty("bulletPoolTag").stringValue = "Bullet";
            weaponSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabsDir + "/Player.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static void BuildMainGameScene(
            Sprite floorTileSprite,
            GameObject playerPrefab,
            GameObject enemyPrefab,
            GameObject bulletPrefab,
            GameObject expGemPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Arena background floor
            var floorGO = new GameObject("ArenaFloor");
            var floorSR = floorGO.AddComponent<SpriteRenderer>();
            floorSR.sprite = floorTileSprite;
            floorSR.drawMode = SpriteDrawMode.Tiled;
            floorSR.size = new Vector2(200f, 200f);
            floorSR.sortingOrder = -10;

            // Player instance
            var playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            playerInstance.transform.position = Vector3.zero;

            // Main Camera with follow + shake
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            camGO.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.09f, 0.13f, 1f);
            camGO.AddComponent<AudioListener>();

            var camShake = camGO.AddComponent<CameraShake>();
            var camShakeSO = new SerializedObject(camShake);
            camShakeSO.FindProperty("target").objectReferenceValue = playerInstance.transform;
            camShakeSO.ApplyModifiedPropertiesWithoutUndo();

            // ObjectPooler configured with Bullet, Enemy, ExpGem pools
            var poolerGO = new GameObject("ObjectPooler");
            var pooler = poolerGO.AddComponent<ObjectPooler>();
            var poolerSO = new SerializedObject(pooler);
            SerializedProperty poolsProp = poolerSO.FindProperty("pools");
            poolsProp.arraySize = 3;

            ConfigurePoolEntry(poolsProp.GetArrayElementAtIndex(0), "Bullet", bulletPrefab, 40, true, 0);
            ConfigurePoolEntry(poolsProp.GetArrayElementAtIndex(1), "Enemy", enemyPrefab, 40, true, 120);
            ConfigurePoolEntry(poolsProp.GetArrayElementAtIndex(2), "ExpGem", expGemPrefab, 50, true, 200);
            poolerSO.ApplyModifiedPropertiesWithoutUndo();

            // WaveSpawner wired to Player & Main Camera
            var spawnerGO = new GameObject("WaveSpawner");
            var spawner = spawnerGO.AddComponent<WaveSpawner>();
            var spawnerSO = new SerializedObject(spawner);
            spawnerSO.FindProperty("playerTransform").objectReferenceValue = playerInstance.transform;
            spawnerSO.FindProperty("targetCamera").objectReferenceValue = cam;
            spawnerSO.FindProperty("enemyPoolTag").stringValue = "Enemy";
            spawnerSO.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
        }

        private static void ConfigurePoolEntry(
            SerializedProperty entry,
            string tag,
            GameObject prefab,
            int initialSize,
            bool expandable,
            int maxSize)
        {
            entry.FindPropertyRelative("tag").stringValue = tag;
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("initialSize").intValue = initialSize;
            entry.FindPropertyRelative("expandable").boolValue = expandable;
            entry.FindPropertyRelative("maxSize").intValue = maxSize;
        }

        private static void VerifySetup(
            GameObject playerPrefab,
            GameObject enemyPrefab,
            GameObject bulletPrefab,
            GameObject expGemPrefab)
        {
            Debug.Log(
                $"[ArenaSceneBuilder] Verify => " +
                $"Player={playerPrefab != null}, Enemy={enemyPrefab != null}, " +
                $"Bullet={bulletPrefab != null}, ExpGem={expGemPrefab != null}, " +
                $"EnemyLayer={LayerMask.NameToLayer("Enemy")}, " +
                $"SceneExists={File.Exists(Path.GetFullPath(MainScenePath))}");
        }
    }
}
