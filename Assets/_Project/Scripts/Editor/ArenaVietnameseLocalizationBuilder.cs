using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

namespace ArenaSurvival.Editor
{
    /// <summary>
    /// One-click Editor tool that:
    /// 1. Builds a Vietnamese-capable TextMeshPro SDF Font Asset from Assets/_Project/Art/Fonts/Inter-SemiBold.ttf
    ///    (with all 134 Vietnamese Unicode diacritics pre-populated and Dynamic WebGL fallback enabled).
    /// 2. Registers it as fallback in TMP_Settings and LiberationSans SDF, and assigns it to every TMP_Text
    ///    in MainGame.unity and DamagePopup.prefab.
    /// 3. Translates all UpgradeData ScriptableObjects, WaveSpawner stage definitions, and static UI labels
    ///    in MainGame.unity into crisp Vietnamese.
    /// </summary>
    public static class ArenaVietnameseLocalizationBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string TtfFontPath = "Assets/_Project/Art/Fonts/Inter-SemiBold.ttf";
        private const string SdfFontPath = "Assets/_Project/Art/Fonts/InterSemiBold_VN_SDF.asset";
        private const string LiberationSdfPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string DamagePopupPrefabPath = "Assets/_Project/Prefabs/DamagePopup.prefab";
        private const string UpgradesDir = "Assets/_Project/ScriptableObjects";

        // Full ASCII + 134 Vietnamese Unicode characters + common UI symbols
        private const string VietnameseGlyphSet =
            " !\"#$%&'()*+,-./0123456789:;<=>?@" +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`" +
            "abcdefghijklmnopqrstuvwxyz{|}~—–•►«»" +
            "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúý" +
            "ĂăĐđĨĩŨũƠơƯư" +
            "ẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặ" +
            "ẸẹẺẻẼẽẾếỀềỂểỄễỆệ" +
            "ỈỉỊị" +
            "ỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợ" +
            "ỤụỦủỨứỪừỬửỮữỰự" +
            "ỲỳỴỵỶỷỸỹ";

        [MenuItem("Tools/ArenaSurvival/Apply Vietnamese UI & Font")]
        public static void ApplyVietnameseLocalization()
        {
            if (!File.Exists(Path.GetFullPath(TtfFontPath)))
            {
                Debug.LogError($"[ArenaVietnameseLocalizationBuilder] Missing TTF font at {TtfFontPath}");
                return;
            }

            if (!File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Debug.LogError($"[ArenaVietnameseLocalizationBuilder] Missing scene at {MainScenePath}");
                return;
            }

            // 1. Build Vietnamese SDF Font Asset from Inter-SemiBold.ttf
            TMP_FontAsset vnFont = BuildVietnameseFontAsset();
            if (vnFont == null)
            {
                Debug.LogError("[ArenaVietnameseLocalizationBuilder] Failed to generate Vietnamese TMP_FontAsset.");
                return;
            }

            // 2. Register as fallback on TMP_Settings & LiberationSans SDF
            RegisterFallbackFont(vnFont);

            // 3. Apply font to DamagePopup.prefab
            UpdateDamagePopupPrefabFont(vnFont);

            // 4. Localize all 5 UpgradeData ScriptableObjects
            LocalizeUpgradeAssets();

            // 5. Open MainGame.unity and apply Vietnamese font + text to every UI node & WaveSpawner stages
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            LocalizeWaveSpawnerStages();
            int updatedLabels = LocalizeSceneUI(vnFont);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[ArenaVietnameseLocalizationBuilder] Done! Generated {SdfFontPath}, assigned Vietnamese font & translated {updatedLabels} UI elements + 5 Upgrade cards + 3 Stages!");
        }

        private static TMP_FontAsset BuildVietnameseFontAsset()
        {
            AssetDatabase.ImportAsset(TtfFontPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(TtfFontPath) is TrueTypeFontImporter ttfImporter)
            {
                if (!ttfImporter.includeFontData)
                {
                    ttfImporter.includeFontData = true;
                    ttfImporter.SaveAndReimport();
                }
            }

            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(TtfFontPath);
            if (sourceFont == null)
            {
                Debug.LogError($"[ArenaVietnameseLocalizationBuilder] Could not load Font from {TtfFontPath}");
                return null;
            }

            // Remove old asset cleanly so atlas & material sub-assets are always fresh
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SdfFontPath) != null)
            {
                AssetDatabase.DeleteAsset(SdfFontPath);
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                64,
                6,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null)
            {
                return null;
            }

            fontAsset.name = "InterSemiBold_VN_SDF";

            AssetDatabase.CreateAsset(fontAsset, SdfFontPath);

            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D tex = fontAsset.atlasTextures[i];
                    if (tex == null) continue;
                    tex.name = i == 0 ? "InterSemiBold_VN_SDF Atlas" : $"InterSemiBold_VN_SDF Atlas {i}";
                    AssetDatabase.AddObjectToAsset(tex, fontAsset);
                }
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = "InterSemiBold_VN_SDF Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();

            // Pre-populate full ASCII + Vietnamese glyphs so Edit Mode & Play Mode render crisply right away
            fontAsset.TryAddCharacters(VietnameseGlyphSet, out string missingChars);
            if (!string.IsNullOrEmpty(missingChars))
            {
                Debug.LogWarning($"[ArenaVietnameseLocalizationBuilder] Missing {missingChars.Length} glyphs: {missingChars}");
            }

            // If multi-atlas added any extra textures during pre-population, ensure they are persisted too
            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    Texture2D tex = fontAsset.atlasTextures[i];
                    if (tex != null && !AssetDatabase.Contains(tex))
                    {
                        tex.name = $"InterSemiBold_VN_SDF Atlas {i}";
                        AssetDatabase.AddObjectToAsset(tex, fontAsset);
                    }
                }
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SdfFontPath);
        }

        private static void RegisterFallbackFont(TMP_FontAsset vnFont)
        {
            if (TMP_Settings.instance != null)
            {
                List<TMP_FontAsset> fallbacks = TMP_Settings.fallbackFontAssets;
                if (fallbacks == null)
                {
                    fallbacks = new List<TMP_FontAsset>();
                    TMP_Settings.fallbackFontAssets = fallbacks;
                }

                fallbacks.RemoveAll(f => f == null || f == vnFont);
                fallbacks.Insert(0, vnFont);
                EditorUtility.SetDirty(TMP_Settings.instance);
            }

            TMP_FontAsset liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationSdfPath);
            if (liberation != null)
            {
                if (liberation.fallbackFontAssetTable == null)
                {
                    liberation.fallbackFontAssetTable = new List<TMP_FontAsset>();
                }

                liberation.fallbackFontAssetTable.RemoveAll(f => f == null || f == vnFont);
                liberation.fallbackFontAssetTable.Insert(0, vnFont);
                EditorUtility.SetDirty(liberation);
            }
        }

        private static void UpdateDamagePopupPrefabFont(TMP_FontAsset vnFont)
        {
            if (!File.Exists(Path.GetFullPath(DamagePopupPrefabPath))) return;

            GameObject root = PrefabUtility.LoadPrefabContents(DamagePopupPrefabPath);
            if (root == null) return;

            try
            {
                TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] == null) continue;
                    texts[i].font = vnFont;
                    EditorUtility.SetDirty(texts[i]);
                }

                PrefabUtility.SaveAsPrefabAsset(root, DamagePopupPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void LocalizeUpgradeAssets()
        {
            UpdateUpgradeAsset(
                UpgradesDir + "/Upgrade_FireRate.asset",
                "Bắn Siêu Tốc",
                "+20% TỐC BẮN",
                "Tăng tốc độ nhả đạn để quét sạch từng đợt Zombie áp sát.");

            UpdateUpgradeAsset(
                UpgradesDir + "/Upgrade_Damage.asset",
                "Đạn Công Phá",
                "+25% SÁT THƯƠNG",
                "Cường hóa toàn bộ đạn và vũ khí gây sát thương mạnh hơn.");

            UpdateUpgradeAsset(
                UpgradesDir + "/Upgrade_MoveSpeed.asset",
                "Giày Siêu Tốc",
                "+15% TỐC CHẠY",
                "Di chuyển linh hoạt hơn để né đàn Zombie và nhặt ngọc EXP.");

            UpdateUpgradeAsset(
                UpgradesDir + "/Upgrade_MaxHealth.asset",
                "Tim Bền Bỉ",
                "+25 MÁU TỐI ĐA",
                "Tăng máu tối đa và hồi phục ngay lập tức +25 Máu.");

            UpdateUpgradeAsset(
                UpgradesDir + "/Upgrade_AttackRange.asset",
                "Mắt Đại Bàng",
                "+20% TẦM BẮN",
                "Mở rộng phạm vi tự động ngắm bắn và vòng cầu năng lượng.");
        }

        private static void UpdateUpgradeAsset(string path, string title, string badge, string desc)
        {
            UpgradeData asset = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
            if (asset == null) return;

            var so = new SerializedObject(asset);
            so.FindProperty("upgradeTitle").stringValue = title;
            so.FindProperty("statBadge").stringValue = badge;
            so.FindProperty("description").stringValue = desc;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static void LocalizeWaveSpawnerStages()
        {
            WaveSpawner spawner = Object.FindAnyObjectByType<WaveSpawner>();
            if (spawner == null) return;

            StageDefinition[] defaults = StageSession.CreateDefaultStages();
            var so = new SerializedObject(spawner);
            SerializedProperty stagesProp = so.FindProperty("stages");
            if (stagesProp != null)
            {
                stagesProp.arraySize = defaults.Length;
                for (int i = 0; i < defaults.Length; i++)
                {
                    SerializedProperty el = stagesProp.GetArrayElementAtIndex(i);
                    StageDefinition d = defaults[i];
                    el.FindPropertyRelative("stageCode").stringValue = d.stageCode;
                    el.FindPropertyRelative("stageName").stringValue = d.stageName;
                    el.FindPropertyRelative("goalSubtitle").stringValue = d.goalSubtitle;
                    el.FindPropertyRelative("durationSeconds").floatValue = d.durationSeconds;
                    el.FindPropertyRelative("hasBoss").boolValue = d.hasBoss;
                    el.FindPropertyRelative("enemyHealthMultiplier").floatValue = d.enemyHealthMultiplier;
                    el.FindPropertyRelative("enemySpeedMultiplier").floatValue = d.enemySpeedMultiplier;
                    el.FindPropertyRelative("spawnIntervalMultiplier").floatValue = d.spawnIntervalMultiplier;
                    el.FindPropertyRelative("extraBatchSize").intValue = d.extraBatchSize;
                    el.FindPropertyRelative("floorTint").colorValue = d.floorTint;
                    el.FindPropertyRelative("cameraBgColor").colorValue = d.cameraBgColor;
                    el.FindPropertyRelative("accentColor").colorValue = d.accentColor;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(spawner);
        }

        private static int LocalizeSceneUI(TMP_FontAsset vnFont)
        {
            TMP_Text[] allTexts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
            int count = 0;

            for (int i = 0; i < allTexts.Length; i++)
            {
                TMP_Text t = allTexts[i];
                if (t == null) continue;

                t.font = vnFont;
                string goName = t.gameObject.name;
                string parentName = t.transform.parent != null ? t.transform.parent.name : string.Empty;
                string grandParentName = (t.transform.parent != null && t.transform.parent.parent != null)
                    ? t.transform.parent.parent.name
                    : string.Empty;

                // Lobby
                if (goName == "BadgeText" && parentName == "TopBadge")
                {
                    t.text = "SINH TỒN ĐẤU TRƯỜNG 2D";
                }
                else if (goName == "GameTitle" || goName == "TitleShadow")
                {
                    t.text = "MÈO ROBOT ĐẠI CHIẾN ZOMBIE";
                    t.fontSize = 66f;
                }
                else if (goName == "Subtitle")
                {
                    t.text = "MÀN 1: PHỐ HOÀNG HÔN  |  SỐNG SÓT 01:00";
                }
                else if (goName == "BestRecordText")
                {
                    t.text = "KỶ LỤC  00:00    |    HẠ GỤC TỐT NHẤT  0";
                    t.fontSize = 20f;
                }
                else if (goName == "InfoMove")
                {
                    t.text = "DI CHUYỂN: WASD / Mũi tên  |  TẠM DỪNG: ESC / P";
                    t.fontSize = 19f;
                }
                else if (goName == "InfoWeapons")
                {
                    t.text = "VŨ KHÍ: Đại Bác Khí + Súng Chùm + Tia Laser + Cầu Xoay";
                    t.fontSize = 18f;
                }
                else if (goName == "InfoItems")
                {
                    t.text = "VẬT PHẨM: Hộp Vũ Khí, Nam Châm, Khiên & Hộp Cứu Thương";
                    t.fontSize = 18f;
                }
                else if (goName == "VolumeLabel")
                {
                    t.text = "ÂM THANH  45%";
                    t.fontSize = 18f;
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    t.rectTransform.sizeDelta = new Vector2(168f, 36f);
                    if (t.transform.parent != null)
                    {
                        Transform sliderTr = t.transform.parent.Find("SfxSlider");
                        if (sliderTr != null && sliderTr.TryGetComponent(out RectTransform sliderRT))
                        {
                            sliderRT.sizeDelta = new Vector2(276f, 34f);
                        }
                    }
                }
                else if (goName == "PlayLabel")
                {
                    t.text = "CHƠI NGAY";
                }
                else if (goName == "PressPrompt")
                {
                    t.text = "NHẤN SPACE / ENTER HOẶC BẤM CHƠI NGAY";
                }
                else if (grandParentName == "StageBtn_1")
                {
                    t.text = "MÀN 1\nPHỐ HOÀNG HÔN";
                }
                else if (grandParentName == "StageBtn_2")
                {
                    t.text = "MÀN 2\nĐÊM NEON";
                }
                else if (grandParentName == "StageBtn_3")
                {
                    t.text = "MÀN 3: BOSS\nTRĂNG MÁU";
                }
                // Gameplay HUD
                else if (goName == "LevelText")
                {
                    t.text = "CẤP 1";
                    t.enableAutoSizing = true;
                    t.fontSizeMin = 16f;
                    t.fontSizeMax = 24f;
                }
                else if (goName == "WaveText")
                {
                    t.text = "MÀN 1  |  MỤC TIÊU 01:00";
                    t.textWrappingMode = TextWrappingModes.NoWrap;
                    t.rectTransform.sizeDelta = new Vector2(360f, 30f);
                }
                else if (goName == "KillCountText" || goName == "KillsText")
                {
                    t.text = "HẠ GỤC  0";
                    t.fontSize = 22f;
                }
                else if (goName == "ShieldTimerText")
                {
                    t.text = "KHIÊN  6.0s";
                }
                else if (goName == "BossHpText")
                {
                    t.text = "VUA ZOMBIE TITAN   20000 / 20000";
                }
                else if (goName == "WarningText")
                {
                    t.text = "CẢNH BÁO: VUA ZOMBIE TITAN ĐÃ XUẤT HIỆN!";
                    t.fontSize = 30f;
                }
                else if (parentName == "InnerBg" && grandParentName.StartsWith("WeaponSlot_1"))
                {
                    t.text = "ĐẠI BÁC KHÍ\nHOẠT ĐỘNG  C1";
                    t.fontSize = 15.5f;
                }
                else if (parentName == "InnerBg" && grandParentName.StartsWith("WeaponSlot_2"))
                {
                    t.text = "SÚNG CHÙM\nCHƯA MỞ";
                    t.fontSize = 15.5f;
                }
                else if (parentName == "InnerBg" && grandParentName.StartsWith("WeaponSlot_3"))
                {
                    t.text = "TIA LASER\nCHƯA MỞ";
                    t.fontSize = 15.5f;
                }
                else if (parentName == "InnerBg" && grandParentName.StartsWith("WeaponSlot_4"))
                {
                    t.text = "CẦU XOAY\nCHƯA MỞ";
                    t.fontSize = 15.5f;
                }
                // Upgrade Panel
                else if (goName == "LevelUpHeader" || goName == "HeaderText")
                {
                    t.text = "LÊN CẤP 2 — CHỌN NÂNG CẤP";
                }
                else if (goName == "LevelUpSubtitle" || goName == "SubheaderText")
                {
                    t.text = "Chọn 1 thẻ để tăng sức mạnh cho Mèo Robot và chiến đấu tiếp";
                }
                else if (goName == "SelectText" || parentName == "SelectFooter" || t.text.Trim() == "SELECT")
                {
                    t.text = "CHỌN";
                }
                else if (goName == "TitleText")
                {
                    t.text = "Tên Nâng Cấp";
                }
                else if (goName == "StatBadgeText")
                {
                    t.text = "+20% CHỈ SỐ";
                }
                else if (goName == "DescriptionText")
                {
                    t.text = "Mô tả hiệu ứng nâng cấp.";
                }
                // Pause Panel
                else if (goName == "PauseTitle")
                {
                    t.text = "TẠM DỪNG";
                }
                else if (parentName == "ResumeButton")
                {
                    t.text = "TIẾP TỤC";
                }
                else if (parentName == "PauseRestartButton")
                {
                    t.text = "CHƠI LẠI";
                }
                else if (parentName == "PauseLobbyButton")
                {
                    t.text = "VỀ SẢNH CHỜ";
                }
                // End / Game Over / Victory Panel
                else if (goName == "GameOverTitle")
                {
                    t.text = "THẤT BẠI";
                    t.enableAutoSizing = true;
                    t.fontSizeMin = 28f;
                    t.fontSizeMax = 48f;
                }
                else if (goName == "FinalTimeText")
                {
                    t.text = "SINH TỒN MÀN 1   00:00";
                }
                else if (goName == "FinalKillsText")
                {
                    t.text = "ZOMBIE ĐÃ HẠ   0";
                }
                else if (goName == "FinalLevelText")
                {
                    t.text = "CẤP ĐỘ ĐẠT ĐƯỢC   1";
                }
                else if (parentName == "NextStageButton")
                {
                    t.text = "MÀN TIẾP THEO  >>";
                }
                else if (parentName == "RestartButton")
                {
                    t.text = "CHƠI LẠI";
                }
                else if (parentName == "EndLobbyButton")
                {
                    t.text = "SẢNH CHỜ";
                }

                EditorUtility.SetDirty(t);
                count++;
            }

            return count;
        }
    }
}
