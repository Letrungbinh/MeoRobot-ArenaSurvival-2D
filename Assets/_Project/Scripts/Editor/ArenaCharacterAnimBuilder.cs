using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Editor
{
    /// <summary>
    /// One-click Editor tool that imports the 4-frame Cyber-Cat and Zombie sprite animation frames
    /// and wires frame-by-frame animation onto Player.prefab, Enemy.prefab, and the Lobby portraits in MainGame.unity.
    /// </summary>
    public static class ArenaCharacterAnimBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string AnimDir = "Assets/_Project/Art/Anim";
        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        private const string EnemyPrefabPath = "Assets/_Project/Prefabs/Enemy.prefab";

        [MenuItem("Tools/ArenaSurvival/Apply Animated Character Sprites")]
        public static void ApplyAnimatedCharacters()
        {
            Sprite[] playerFrames = LoadOrImportFrames("PlayerFrame", 4, 160f);
            Sprite[] enemyFrames = LoadOrImportFrames("EnemyFrame", 4, 185f);

            if (playerFrames == null || playerFrames.Length < 4)
            {
                Debug.LogError("[ArenaCharacterAnimBuilder] Missing PlayerFrame_0..3.png in Assets/_Project/Art/Anim.");
                return;
            }

            if (enemyFrames == null || enemyFrames.Length < 4)
            {
                Debug.LogError("[ArenaCharacterAnimBuilder] Missing EnemyFrame_0..3.png in Assets/_Project/Art/Anim.");
                return;
            }

            // 1. Wire Player.prefab (Idle: Frame 0 Ready Stance, Run cycle: F1 -> F0 -> F2 -> F0, Shoot recoil: F3)
            Sprite playerIdle = playerFrames[0];
            WirePlayerPrefab(playerFrames, playerIdle);

            // 2. Wire Enemy.prefab (4-frame shambling walk cycle: E0 -> E1 -> E2 -> E3)
            WireEnemyPrefab(enemyFrames);

            // 3. Wire animated Lobby Hero & Enemy portraits in MainGame.unity
            if (File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                WireLobbyAnimatedPortraits(playerFrames, enemyFrames);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, MainScenePath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ArenaCharacterAnimBuilder] Applied 4-frame animated Cyber-Cat (Idle + Run + Shoot Recoil + Hop) and 4-frame shambling Zombies to Prefabs & Lobby!");
        }

        private static Sprite[] LoadOrImportFrames(string prefix, int count, float ppu)
        {
            var sprites = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                string path = $"{AnimDir}/{prefix}_{i}.png";
                if (!File.Exists(Path.GetFullPath(path)))
                {
                    Debug.LogError($"[ArenaCharacterAnimBuilder] File not found: {path}");
                    return null;
                }

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                if (AssetImporter.GetAtPath(path) is TextureImporter importer)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = ppu;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }

                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            return sprites;
        }

        private static void WirePlayerPrefab(Sprite[] frames, Sprite idleSprite)
        {
            if (!File.Exists(Path.GetFullPath(PlayerPrefabPath))) return;

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            if (root == null) return;

            try
            {
                // Also update Player.prefab's default SpriteRenderer sprite to the clean Cyber-Cat ready stance
                Transform visualTr = root.transform.Find("Visual");
                if (visualTr != null && visualTr.TryGetComponent(out SpriteRenderer visualSR) && idleSprite != null)
                {
                    visualSR.sprite = idleSprite;
                    EditorUtility.SetDirty(visualSR);
                }

                PlayerVisualFX fx = root.GetComponent<PlayerVisualFX>();
                if (fx != null)
                {
                    var so = new SerializedObject(fx);
                    Transform shadowTr = root.transform.Find("Shadow");
                    if (shadowTr != null)
                    {
                        so.FindProperty("shadowTransform").objectReferenceValue = shadowTr;
                    }

                    // Run cycle: StrideA (F1) -> Ready/Pass (F0) -> Hop/StrideB (F2) -> Ready/Pass (F0)
                    SerializedProperty runProp = so.FindProperty("runFrames");
                    runProp.arraySize = 4;
                    runProp.GetArrayElementAtIndex(0).objectReferenceValue = frames[1];
                    runProp.GetArrayElementAtIndex(1).objectReferenceValue = frames[0];
                    runProp.GetArrayElementAtIndex(2).objectReferenceValue = frames[2];
                    runProp.GetArrayElementAtIndex(3).objectReferenceValue = frames[0];

                    so.FindProperty("idleSprite").objectReferenceValue = idleSprite;
                    so.FindProperty("shootSprite").objectReferenceValue = frames[3];
                    so.FindProperty("runAnimFps").floatValue = 10f;
                    so.FindProperty("shootPoseDuration").floatValue = 0.13f;
                    so.FindProperty("runHopHeight").floatValue = 0.13f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(fx);
                }

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireEnemyPrefab(Sprite[] frames)
        {
            if (!File.Exists(Path.GetFullPath(EnemyPrefabPath))) return;

            GameObject root = PrefabUtility.LoadPrefabContents(EnemyPrefabPath);
            if (root == null) return;

            try
            {
                EnemyController enemy = root.GetComponent<EnemyController>();
                if (enemy != null)
                {
                    var so = new SerializedObject(enemy);
                    SerializedProperty walkProp = so.FindProperty("walkFrames");
                    walkProp.arraySize = frames.Length;
                    for (int i = 0; i < frames.Length; i++)
                    {
                        walkProp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
                    }

                    so.FindProperty("walkAnimFps").floatValue = 7.5f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(enemy);
                }

                PrefabUtility.SaveAsPrefabAsset(root, EnemyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void WireLobbyAnimatedPortraits(Sprite[] playerFrames, Sprite[] enemyFrames)
        {
            HUDManager hud = Object.FindAnyObjectByType<HUDManager>();
            GameObject canvasGO = GameObject.Find("HUDCanvas");
            if (hud == null || canvasGO == null) return;

            Transform lobbyTr = canvasGO.transform.Find("LobbyPanel");
            if (lobbyTr == null) return;

            Transform heroTr = lobbyTr.Find("HeroPortrait");
            Transform enemyTr = lobbyTr.Find("EnemyPortrait");
            UnityEngine.UI.Image heroImg = heroTr != null ? heroTr.GetComponent<UnityEngine.UI.Image>() : null;
            UnityEngine.UI.Image enemyImg = enemyTr != null ? enemyTr.GetComponent<UnityEngine.UI.Image>() : null;

            var so = new SerializedObject(hud);
            if (heroImg != null)
            {
                heroImg.sprite = playerFrames[0];
                EditorUtility.SetDirty(heroImg);
                so.FindProperty("lobbyHeroImage").objectReferenceValue = heroImg;
                SerializedProperty pFrames = so.FindProperty("lobbyHeroAnimFrames");
                pFrames.arraySize = 4;
                pFrames.GetArrayElementAtIndex(0).objectReferenceValue = playerFrames[0];
                pFrames.GetArrayElementAtIndex(1).objectReferenceValue = playerFrames[1];
                pFrames.GetArrayElementAtIndex(2).objectReferenceValue = playerFrames[2];
                pFrames.GetArrayElementAtIndex(3).objectReferenceValue = playerFrames[3];
            }

            if (enemyImg != null)
            {
                so.FindProperty("lobbyEnemyImage").objectReferenceValue = enemyImg;
                SerializedProperty eFrames = so.FindProperty("lobbyEnemyAnimFrames");
                eFrames.arraySize = 4;
                for (int i = 0; i < 4; i++)
                {
                    eFrames.GetArrayElementAtIndex(i).objectReferenceValue = enemyFrames[i];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hud);
        }
    }
}
