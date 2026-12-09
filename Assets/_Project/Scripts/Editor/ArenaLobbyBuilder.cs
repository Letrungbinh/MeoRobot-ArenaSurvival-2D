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
    /// One-click Editor tool that builds the complete Game Shell inside HUDCanvas in MainGame.unity:
    /// - Lobby / Title Screen over the live Dusk City Street backdrop (Cyber-Cat vs Zombie portraits,
    ///   Personal Best record, Controls overview, SFX Volume Slider, pulsing PLAY NOW CTA).
    /// - Pause Menu (ESC / P / top-right Pause button) with Resume, SFX Slider, Restart, and Lobby.
    /// - Secondary LOBBY button on the Victory / Game Over card + smooth unscaled TransitionFadeOverlay.
    /// </summary>
    public static class ArenaLobbyBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string RoundedPanelPath = "Assets/_Project/Art/UI/UI_RoundedPanel.png";
        private const string BarFillPath = "Assets/_Project/Art/UI/UI_BarFill.png";
        private const string SoftCirclePath = "Assets/_Project/Art/SoftParticleSprite.png";
        private const string PlayerSpritePath = "Assets/_Project/Art/PlayerSprite.png";
        private const string EnemySpritePath = "Assets/_Project/Art/EnemySprite.png";
        private const string TmpDefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private static readonly Color ScrimDark = new(0.03f, 0.05f, 0.10f, 0.64f);
        private static readonly Color PauseScrim = new(0.02f, 0.03f, 0.07f, 0.78f);
        private static readonly Color CardBg = new(0.08f, 0.12f, 0.21f, 0.94f);
        private static readonly Color PanelDark = new(0.05f, 0.08f, 0.14f, 0.92f);
        private static readonly Color AccentCyan = new(0.13f, 0.83f, 0.93f, 1f);
        private static readonly Color AccentGold = new(0.98f, 0.80f, 0.08f, 1f);
        private static readonly Color AccentSlateBtn = new(0.18f, 0.25f, 0.37f, 1f);
        private static readonly Color TextPrimary = new(0.97f, 0.98f, 1.00f, 1f);
        private static readonly Color TextMuted = new(0.73f, 0.80f, 0.90f, 1f);
        private static readonly Color DarkInk = new(0.04f, 0.08f, 0.14f, 1f);

        [MenuItem("Tools/ArenaSurvival/Build Lobby & Pause Menu")]
        public static void BuildLobbyAndPauseShell()
        {
            if (!File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Debug.LogError("[ArenaLobbyBuilder] MainGame.unity not found.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            HUDManager hud = Object.FindAnyObjectByType<HUDManager>();
            if (hud == null)
            {
                Debug.LogError("[ArenaLobbyBuilder] HUDManager not found in MainGame.unity. Run Phase 3-4 builder first.");
                return;
            }

            Sprite roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPanelPath);
            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BarFillPath);
            Sprite glowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SoftCirclePath);
            Sprite playerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlayerSpritePath);
            Sprite enemySprite = AssetDatabase.LoadAssetAtPath<Sprite>(EnemySpritePath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpDefaultFontPath) ?? TMP_Settings.defaultFontAsset;

            Transform canvasTr = hud.transform;

            // Clean up previous runs cleanly
            DestroyChildIfExists(canvasTr, "PauseButton");
            DestroyChildIfExists(canvasTr, "LobbyPanel");
            DestroyChildIfExists(canvasTr, "PausePanel");
            DestroyChildIfExists(canvasTr, "TransitionFadeOverlay");

            // 1. Small top-right Pause button next to KillsPanel
            UnityEngine.UI.Button hudPauseBtn = BuildHudPauseButton(canvasTr, roundedSprite, font);

            // 2. Collect gameplay HUD elements to toggle off while in Lobby
            var gameplayHudList = new List<GameObject>();
            AddChildIfPresent(canvasTr, "ExpBarRoot", gameplayHudList);
            AddChildIfPresent(canvasTr, "LevelBadge", gameplayHudList);
            AddChildIfPresent(canvasTr, "HealthPanel", gameplayHudList);
            AddChildIfPresent(canvasTr, "TimerPanel", gameplayHudList);
            AddChildIfPresent(canvasTr, "KillsPanel", gameplayHudList);
            AddChildIfPresent(canvasTr, "PauseButton", gameplayHudList);
            AddChildIfPresent(canvasTr, "WeaponHotbar", gameplayHudList);

            // 3. Build Lobby / Title Screen Panel
            LobbyRefs lobbyRefs = BuildLobbyPanel(canvasTr, roundedSprite, fillSprite, glowSprite, playerSprite, enemySprite, font);

            // 4. Build Pause Menu Panel
            PauseRefs pauseRefs = BuildPausePanel(canvasTr, roundedSprite, fillSprite, font);

            // 5. Add secondary LOBBY button beside RESTART inside GameOverPanel
            UnityEngine.UI.Button endLobbyBtn = UpgradeEndPanelWithLobbyButton(canvasTr, roundedSprite, font);

            // 6. Fullscreen smooth unscaled TransitionFadeOverlay on very top
            UnityEngine.UI.Image fadeImg = BuildTransitionOverlay(canvasTr, fillSprite);

            // 7. Wire everything cleanly on HUDManager
            var so = new SerializedObject(hud);
            so.FindProperty("lobbyPanelRoot").objectReferenceValue = lobbyRefs.root;
            so.FindProperty("playButton").objectReferenceValue = lobbyRefs.playButton;
            so.FindProperty("playButtonRect").objectReferenceValue = lobbyRefs.playButtonRect;
            so.FindProperty("lobbyBestRecordText").objectReferenceValue = lobbyRefs.bestRecordText;
            so.FindProperty("lobbyPromptText").objectReferenceValue = lobbyRefs.promptText;
            so.FindProperty("lobbyHeroPortrait").objectReferenceValue = lobbyRefs.heroPortrait;
            so.FindProperty("lobbyEnemyPortrait").objectReferenceValue = lobbyRefs.enemyPortrait;
            so.FindProperty("lobbyVolumeSlider").objectReferenceValue = lobbyRefs.volumeSlider;
            so.FindProperty("lobbyVolumeText").objectReferenceValue = lobbyRefs.volumeText;

            SerializedProperty hudListProp = so.FindProperty("gameplayHudElements");
            hudListProp.arraySize = gameplayHudList.Count;
            for (int i = 0; i < gameplayHudList.Count; i++)
            {
                hudListProp.GetArrayElementAtIndex(i).objectReferenceValue = gameplayHudList[i];
            }

            so.FindProperty("hudPauseButton").objectReferenceValue = hudPauseBtn;
            so.FindProperty("pausePanelRoot").objectReferenceValue = pauseRefs.root;
            so.FindProperty("resumeButton").objectReferenceValue = pauseRefs.resumeButton;
            so.FindProperty("pauseRestartButton").objectReferenceValue = pauseRefs.restartButton;
            so.FindProperty("pauseLobbyButton").objectReferenceValue = pauseRefs.lobbyButton;
            so.FindProperty("pauseVolumeSlider").objectReferenceValue = pauseRefs.volumeSlider;
            so.FindProperty("pauseVolumeText").objectReferenceValue = pauseRefs.volumeText;
            so.FindProperty("endLobbyButton").objectReferenceValue = endLobbyBtn;
            so.FindProperty("transitionFadeOverlay").objectReferenceValue = fadeImg;

            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ArenaLobbyBuilder] Built Lobby Screen, Pause Menu, synced SFX sliders, and smooth transitions in MainGame.unity!");
        }

        private struct LobbyRefs
        {
            public GameObject root;
            public UnityEngine.UI.Button playButton;
            public RectTransform playButtonRect;
            public TMP_Text bestRecordText;
            public TMP_Text promptText;
            public RectTransform heroPortrait;
            public RectTransform enemyPortrait;
            public UnityEngine.UI.Slider volumeSlider;
            public TMP_Text volumeText;
        }

        private struct PauseRefs
        {
            public GameObject root;
            public UnityEngine.UI.Button resumeButton;
            public UnityEngine.UI.Button restartButton;
            public UnityEngine.UI.Button lobbyButton;
            public UnityEngine.UI.Slider volumeSlider;
            public TMP_Text volumeText;
        }

        private static UnityEngine.UI.Button BuildHudPauseButton(Transform canvasTr, Sprite roundedSprite, TMP_FontAsset font)
        {
            RectTransform rt = CreateRect("PauseButton", canvasTr);
            int upgradeIdx = canvasTr.Find("UpgradePanel") != null ? canvasTr.Find("UpgradePanel").GetSiblingIndex() : canvasTr.childCount - 1;
            rt.SetSiblingIndex(Mathf.Max(1, upgradeIdx));

            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-264f, -38f);
            rt.sizeDelta = new Vector2(54f, 44f);

            UnityEngine.UI.Image img = AddSlicedImage(rt.gameObject, roundedSprite, PanelDark, raycastTarget: true);
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.colors = BuildButtonColors(PanelDark, AccentSlateBtn, DarkInk);

            TMP_Text lbl = CreateTMP("Label", rt, "||", 22f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            StretchAll(lbl.rectTransform, 0f, 0f, 0f, 0f);
            return btn;
        }

        private static LobbyRefs BuildLobbyPanel(
            Transform canvasTr,
            Sprite roundedSprite,
            Sprite fillSprite,
            Sprite glowSprite,
            Sprite playerSprite,
            Sprite enemySprite,
            TMP_FontAsset font)
        {
            var refs = new LobbyRefs();

            RectTransform rootRT = CreateRect("LobbyPanel", canvasTr);
            StretchAll(rootRT, 0f, 0f, 0f, 0f);
            AddImage(rootRT.gameObject, fillSprite, ScrimDark, raycastTarget: true);
            refs.root = rootRT.gameObject;

            // Top badge pill
            RectTransform badgeRT = CreateRect("TopBadge", rootRT);
            SetCenter(badgeRT, new Vector2(0f, 385f), new Vector2(430f, 38f));
            AddSlicedImage(badgeRT.gameObject, roundedSprite, PanelDark, raycastTarget: false);
            TMP_Text badgeTxt = CreateTMP("BadgeText", badgeRT, "2D HYBRID-CASUAL ARENA SURVIVAL", 18f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center, font);
            StretchAll(badgeTxt.rectTransform, 12f, 12f, 4f, 4f);

            // Title shadow + Main Title
            TMP_Text titleShadow = CreateTMP("TitleShadow", rootRT, "MÈO ROBOT ĐẠI CHIẾN ZOMBIE", 66f, FontStyles.Bold, new Color(0.02f, 0.04f, 0.08f, 0.9f), TextAlignmentOptions.Center, font);
            SetCenter(titleShadow.rectTransform, new Vector2(4f, 304f), new Vector2(1400f, 92f));

            TMP_Text titleText = CreateTMP("GameTitle", rootRT, "MÈO ROBOT ĐẠI CHIẾN ZOMBIE", 66f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            SetCenter(titleText.rectTransform, new Vector2(0f, 308f), new Vector2(1400f, 92f));

            TMP_Text subText = CreateTMP("Subtitle", rootRT, "HOLD THE CITY INTERSECTION  |  SURVIVE 02:00 TO WIN", 24f, FontStyles.Bold, AccentGold, TextAlignmentOptions.Center, font);
            SetCenter(subText.rectTransform, new Vector2(0f, 240f), new Vector2(1100f, 40f));

            // Left Showcase Portrait — Cyber-Cat with soft cyan aura
            if (glowSprite != null)
            {
                RectTransform heroAura = CreateRect("HeroAura", rootRT);
                SetCenter(heroAura, new Vector2(-525f, 15f), new Vector2(360f, 360f));
                AddImage(heroAura.gameObject, glowSprite, new Color(AccentCyan.r, AccentCyan.g, AccentCyan.b, 0.34f), raycastTarget: false);
            }

            RectTransform heroRT = CreateRect("HeroPortrait", rootRT);
            SetCenter(heroRT, new Vector2(-525f, 15f), new Vector2(290f, 290f));
            UnityEngine.UI.Image heroImg = AddImage(heroRT.gameObject, playerSprite, Color.white, raycastTarget: false);
            heroImg.preserveAspect = true;
            refs.heroPortrait = heroRT;

            // Right Showcase Portrait — Zombie facing left toward Cyber-Cat with slime-green aura
            if (glowSprite != null)
            {
                RectTransform enemyAura = CreateRect("EnemyAura", rootRT);
                SetCenter(enemyAura, new Vector2(525f, 10f), new Vector2(340f, 340f));
                AddImage(enemyAura.gameObject, glowSprite, new Color(ArenaPalette.EnemyPrimary.r, ArenaPalette.EnemyPrimary.g, ArenaPalette.EnemyPrimary.b, 0.30f), raycastTarget: false);
            }

            RectTransform enemyRT = CreateRect("EnemyPortrait", rootRT);
            SetCenter(enemyRT, new Vector2(525f, 10f), new Vector2(265f, 265f));
            enemyRT.localScale = new Vector3(-1f, 1f, 1f); // Flip to face Cyber-Cat
            UnityEngine.UI.Image enemyImg = AddImage(enemyRT.gameObject, enemySprite, Color.white, raycastTarget: false);
            enemyImg.preserveAspect = true;
            refs.enemyPortrait = enemyRT;

            // Center Lobby Info & Settings Card
            RectTransform cardRT = CreateRect("LobbyInfoCard", rootRT);
            SetCenter(cardRT, new Vector2(0f, 10f), new Vector2(680f, 320f));
            AddSlicedImage(cardRT.gameObject, roundedSprite, CardBg, raycastTarget: false);

            RectTransform accentRT = CreateRect("CardTopAccent", cardRT);
            SetStretchTop(accentRT, 8f, 0f);
            AddImage(accentRT.gameObject, fillSprite, AccentCyan, raycastTarget: false);

            // Personal Best Banner inside card
            RectTransform bestBg = CreateRect("BestRecordBar", cardRT);
            SetTopCenter(bestBg, new Vector2(0f, -26f), new Vector2(616f, 46f));
            AddSlicedImage(bestBg.gameObject, roundedSprite, PanelDark, raycastTarget: false);
            TMP_Text bestTxt = CreateTMP("BestRecordText", bestBg, "BEST TIME  00:00    |    BEST KILLS  0", 21f, FontStyles.Bold, AccentGold, TextAlignmentOptions.Center, font);
            StretchAll(bestTxt.rectTransform, 12f, 12f, 4f, 4f);
            refs.bestRecordText = bestTxt;

            // Crisp gameplay highlights
            TMP_Text line1 = CreateTMP("InfoMove", cardRT, "MOVE:  WASD / Arrow Keys   |   PAUSE:  ESC / P", 21f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            SetTopCenter(line1.rectTransform, new Vector2(0f, -94f), new Vector2(620f, 32f));

            TMP_Text line2 = CreateTMP("InfoWeapons", cardRT, "WEAPONS:  Air Cannon + Shotgun + Laser + Orbit Orbs", 20f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center, font);
            SetTopCenter(line2.rectTransform, new Vector2(0f, -134f), new Vector2(620f, 30f));

            TMP_Text line3 = CreateTMP("InfoItems", cardRT, "STREET DROPS:  Weapon Crates, Magnet, Shield & Medkit", 20f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center, font);
            SetTopCenter(line3.rectTransform, new Vector2(0f, -170f), new Vector2(620f, 30f));

            // SFX Volume slider row at bottom of card
            BuildVolumeSliderRow(cardRT, new Vector2(0f, -242f), roundedSprite, fillSprite, font, out refs.volumeSlider, out refs.volumeText);

            // Prominent pulsing PLAY NOW button
            RectTransform playRT = CreateRect("PlayButton", rootRT);
            SetCenter(playRT, new Vector2(0f, -245f), new Vector2(390f, 88f));
            UnityEngine.UI.Image playImg = AddSlicedImage(playRT.gameObject, roundedSprite, AccentCyan, raycastTarget: true);
            var playBtn = playRT.gameObject.AddComponent<UnityEngine.UI.Button>();
            playBtn.targetGraphic = playImg;
            playBtn.colors = BuildButtonColors(AccentCyan, new Color(0.45f, 0.92f, 1f, 1f), new Color(0.06f, 0.62f, 0.76f, 1f));

            TMP_Text playLbl = CreateTMP("PlayLabel", playRT, "PLAY NOW", 36f, FontStyles.Bold, DarkInk, TextAlignmentOptions.Center, font);
            StretchAll(playLbl.rectTransform, 12f, 12f, 8f, 8f);

            refs.playButton = playBtn;
            refs.playButtonRect = playRT;

            // Pulsing press-to-start prompt
            TMP_Text promptTxt = CreateTMP("PressPrompt", rootRT, "PRESS SPACE / ENTER OR CLICK PLAY TO START", 19f, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center, font);
            SetCenter(promptTxt.rectTransform, new Vector2(0f, -325f), new Vector2(820f, 34f));
            refs.promptText = promptTxt;

            return refs;
        }

        private static PauseRefs BuildPausePanel(Transform canvasTr, Sprite roundedSprite, Sprite fillSprite, TMP_FontAsset font)
        {
            var refs = new PauseRefs();

            RectTransform rootRT = CreateRect("PausePanel", canvasTr);
            StretchAll(rootRT, 0f, 0f, 0f, 0f);
            AddImage(rootRT.gameObject, fillSprite, PauseScrim, raycastTarget: true);
            refs.root = rootRT.gameObject;

            RectTransform cardRT = CreateRect("PauseCard", rootRT);
            SetCenter(cardRT, Vector2.zero, new Vector2(540f, 470f));
            AddSlicedImage(cardRT.gameObject, roundedSprite, CardBg, raycastTarget: false);

            RectTransform accentRT = CreateRect("TopAccent", cardRT);
            SetStretchTop(accentRT, 8f, 0f);
            AddImage(accentRT.gameObject, fillSprite, AccentCyan, raycastTarget: false);

            TMP_Text title = CreateTMP("PauseTitle", cardRT, "PAUSED", 48f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            SetTopCenter(title.rectTransform, new Vector2(0f, -34f), new Vector2(460f, 60f));

            BuildVolumeSliderRow(cardRT, new Vector2(0f, -124f), roundedSprite, fillSprite, font, out refs.volumeSlider, out refs.volumeText);

            refs.resumeButton = CreateModalButton(cardRT, "ResumeButton", "RESUME", new Vector2(0f, -206f), new Vector2(320f, 64f), AccentCyan, DarkInk, roundedSprite, font);
            refs.restartButton = CreateModalButton(cardRT, "PauseRestartButton", "RESTART", new Vector2(0f, -286f), new Vector2(320f, 60f), AccentSlateBtn, TextPrimary, roundedSprite, font);
            refs.lobbyButton = CreateModalButton(cardRT, "PauseLobbyButton", "BACK TO LOBBY", new Vector2(0f, -362f), new Vector2(320f, 60f), PanelDark, TextMuted, roundedSprite, font);

            rootRT.gameObject.SetActive(false);
            return refs;
        }

        private static UnityEngine.UI.Button UpgradeEndPanelWithLobbyButton(Transform canvasTr, Sprite roundedSprite, TMP_FontAsset font)
        {
            Transform goPanel = canvasTr.Find("GameOverPanel");
            if (goPanel == null) return null;
            Transform card = goPanel.Find("GameOverCard");
            if (card == null) return null;

            DestroyChildIfExists(card, "EndLobbyButton");

            // Shift RestartButton slightly left so Restart & Lobby sit side-by-side cleanly
            Transform restartTr = card.Find("RestartButton");
            if (restartTr != null && restartTr.TryGetComponent(out RectTransform restartRT))
            {
                restartRT.anchoredPosition = new Vector2(-134f, 48f);
                restartRT.sizeDelta = new Vector2(246f, 68f);
            }

            RectTransform lobbyRT = CreateRect("EndLobbyButton", card);
            lobbyRT.anchorMin = new Vector2(0.5f, 0f);
            lobbyRT.anchorMax = new Vector2(0.5f, 0f);
            lobbyRT.pivot = new Vector2(0.5f, 0f);
            lobbyRT.anchoredPosition = new Vector2(134f, 48f);
            lobbyRT.sizeDelta = new Vector2(246f, 68f);

            UnityEngine.UI.Image img = AddSlicedImage(lobbyRT.gameObject, roundedSprite, AccentSlateBtn, raycastTarget: true);
            var btn = lobbyRT.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.colors = BuildButtonColors(AccentSlateBtn, new Color(0.26f, 0.35f, 0.50f, 1f), PanelDark);

            TMP_Text lbl = CreateTMP("Label", lobbyRT, "LOBBY", 28f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            StretchAll(lbl.rectTransform, 10f, 10f, 6f, 6f);

            return btn;
        }

        private static UnityEngine.UI.Image BuildTransitionOverlay(Transform canvasTr, Sprite fillSprite)
        {
            RectTransform rt = CreateRect("TransitionFadeOverlay", canvasTr);
            StretchAll(rt, 0f, 0f, 0f, 0f);
            rt.SetAsLastSibling();
            return AddImage(rt.gameObject, fillSprite, new Color(ArenaPalette.FloorDeep.r, ArenaPalette.FloorDeep.g, ArenaPalette.FloorDeep.b, 0f), raycastTarget: false);
        }

        private static void BuildVolumeSliderRow(
            Transform parent,
            Vector2 anchoredPos,
            Sprite roundedSprite,
            Sprite fillSprite,
            TMP_FontAsset font,
            out UnityEngine.UI.Slider slider,
            out TMP_Text labelText)
        {
            RectTransform rowRT = CreateRect("VolumeRow", parent);
            SetTopCenter(rowRT, anchoredPos, new Vector2(460f, 46f));

            labelText = CreateTMP("VolumeLabel", rowRT, "SFX  45%", 20f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Left, font);
            labelText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            labelText.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            labelText.rectTransform.pivot = new Vector2(0f, 0.5f);
            labelText.rectTransform.anchoredPosition = Vector2.zero;
            labelText.rectTransform.sizeDelta = new Vector2(140f, 36f);

            RectTransform sliderRT = CreateRect("SfxSlider", rowRT);
            sliderRT.anchorMin = new Vector2(1f, 0.5f);
            sliderRT.anchorMax = new Vector2(1f, 0.5f);
            sliderRT.pivot = new Vector2(1f, 0.5f);
            sliderRT.anchoredPosition = Vector2.zero;
            sliderRT.sizeDelta = new Vector2(300f, 34f);

            // Track background
            RectTransform bgRT = CreateRect("Background", sliderRT);
            bgRT.anchorMin = new Vector2(0f, 0.32f);
            bgRT.anchorMax = new Vector2(1f, 0.68f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            AddSlicedImage(bgRT.gameObject, roundedSprite, PanelDark, raycastTarget: false);

            // Fill area
            RectTransform fillArea = CreateRect("FillArea", sliderRT);
            fillArea.anchorMin = new Vector2(0f, 0.32f);
            fillArea.anchorMax = new Vector2(1f, 0.68f);
            fillArea.offsetMin = new Vector2(4f, 0f);
            fillArea.offsetMax = new Vector2(-4f, 0f);

            RectTransform fillRT = CreateRect("Fill", fillArea);
            StretchAll(fillRT, 0f, 0f, 0f, 0f);
            AddImage(fillRT.gameObject, fillSprite, AccentCyan, raycastTarget: false);

            // Handle slide area
            RectTransform handleArea = CreateRect("HandleSlideArea", sliderRT);
            StretchAll(handleArea, 12f, 12f, 0f, 0f);

            RectTransform handleRT = CreateRect("Handle", handleArea);
            handleRT.sizeDelta = new Vector2(26f, 26f);
            UnityEngine.UI.Image handleImg = AddSlicedImage(handleRT.gameObject, roundedSprite, TextPrimary, raycastTarget: true);

            slider = sliderRT.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.45f;
            slider.fillRect = fillRT;
            slider.handleRect = handleRT;
            slider.targetGraphic = handleImg;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
        }

        private static UnityEngine.UI.Button CreateModalButton(
            Transform parent,
            string name,
            string text,
            Vector2 topCenterPos,
            Vector2 size,
            Color bgColor,
            Color labelColor,
            Sprite roundedSprite,
            TMP_FontAsset font)
        {
            RectTransform rt = CreateRect(name, parent);
            SetTopCenter(rt, topCenterPos, size);
            UnityEngine.UI.Image img = AddSlicedImage(rt.gameObject, roundedSprite, bgColor, raycastTarget: true);
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.colors = BuildButtonColors(
                bgColor,
                Color.Lerp(bgColor, Color.white, 0.18f),
                Color.Lerp(bgColor, Color.black, 0.22f));

            TMP_Text lbl = CreateTMP("Label", rt, text, 26f, FontStyles.Bold, labelColor, TextAlignmentOptions.Center, font);
            StretchAll(lbl.rectTransform, 10f, 10f, 4f, 4f);
            return btn;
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
            cb.fadeDuration = 0.10f;
            return cb;
        }

        private static void AddChildIfPresent(Transform parent, string name, List<GameObject> targetList)
        {
            Transform child = parent.Find(name);
            if (child != null) targetList.Add(child.gameObject);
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
            RectTransform rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchAll(RectTransform rt, float left, float right, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void SetStretchTop(RectTransform rt, float height, float topOffset)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -topOffset);
            rt.sizeDelta = new Vector2(0f, height);
        }

        private static void SetTopCenter(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetCenter(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
