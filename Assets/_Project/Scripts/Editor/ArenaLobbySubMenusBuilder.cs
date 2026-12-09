using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Editor
{
    /// <summary>
    /// One-click Editor tool that refactors the Lobby into a clean, spacious Title Screen:
    /// - Removes the crowded center info box so Cyber-Cat, Zombie, and the live City Street shine.
    /// - Places 3 dedicated menu buttons right alongside "CHƠI NGAY":
    ///   [KỶ LỤC]  |  [ÂM THANH]  |  [HƯỚNG DẪN]
    /// - Builds 3 polished Vietnamese modal popups (RecordsModal, AudioModal, GuideModal) and wires HUDManager.
    /// </summary>
    public static class ArenaLobbySubMenusBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string RoundedPanelPath = "Assets/_Project/Art/UI/UI_RoundedPanel.png";
        private const string BarFillPath = "Assets/_Project/Art/UI/UI_BarFill.png";
        private const string VnFontPath = "Assets/_Project/Art/Fonts/InterSemiBold_VN_SDF.asset";
        private const string FallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private static readonly Color ModalScrim = new(0.01f, 0.03f, 0.07f, 0.84f);
        private static readonly Color CardBg = new(0.07f, 0.11f, 0.20f, 0.97f);
        private static readonly Color InnerRowBg = new(0.04f, 0.07f, 0.13f, 0.94f);
        private static readonly Color AccentCyan = new(0.13f, 0.83f, 0.93f, 1f);
        private static readonly Color AccentGold = new(0.98f, 0.80f, 0.08f, 1f);
        private static readonly Color AccentEmerald = new(0.16f, 0.84f, 0.56f, 1f);
        private static readonly Color AccentCrimson = new(0.88f, 0.24f, 0.30f, 1f);
        private static readonly Color AccentViolet = new(0.70f, 0.48f, 1.00f, 1f);
        private static readonly Color SlateBtn = new(0.16f, 0.23f, 0.35f, 1f);
        private static readonly Color TextPrimary = new(0.97f, 0.98f, 1.00f, 1f);
        private static readonly Color TextMuted = new(0.74f, 0.82f, 0.92f, 1f);
        private static readonly Color DarkInk = new(0.04f, 0.08f, 0.14f, 1f);

        [MenuItem("Tools/ArenaSurvival/Build Separate Lobby Menus")]
        public static void BuildSeparateLobbyMenus()
        {
            if (!File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Debug.LogError("[ArenaLobbySubMenusBuilder] MainGame.unity not found.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            HUDManager hud = Object.FindAnyObjectByType<HUDManager>();
            GameObject canvasGO = GameObject.Find("HUDCanvas");
            if (hud == null || canvasGO == null)
            {
                Debug.LogError("[ArenaLobbySubMenusBuilder] HUDCanvas or HUDManager not found.");
                return;
            }

            Transform lobbyTr = canvasGO.transform.Find("LobbyPanel");
            if (lobbyTr == null)
            {
                Debug.LogError("[ArenaLobbySubMenusBuilder] LobbyPanel not found. Run Build Lobby & Pause Menu first.");
                return;
            }

            Sprite roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPanelPath);
            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BarFillPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(VnFontPath)
                                 ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);

            // 1. Clean old crowded center card & any previous builds of our new menus/modals
            DestroyChildIfExists(lobbyTr, "LobbyInfoCard");
            DestroyChildIfExists(lobbyTr, "StageSelectorLabel");
            DestroyChildIfExists(lobbyTr, "LobbyMenuRow");
            DestroyChildIfExists(lobbyTr, "RecordsModal");
            DestroyChildIfExists(lobbyTr, "AudioModal");
            DestroyChildIfExists(lobbyTr, "GuideModal");

            // 2. Refine Lobby composition so the center stage is open and clean
            MoveRectIfPresent(lobbyTr, "TopBadge", new Vector2(0f, 424f));
            MoveRectIfPresent(lobbyTr, "TitleShadow", new Vector2(4f, 346f));
            MoveRectIfPresent(lobbyTr, "GameTitle", new Vector2(0f, 350f));
            MoveRectIfPresent(lobbyTr, "Subtitle", new Vector2(0f, 278f));

            MoveRectIfPresent(lobbyTr, "HeroAura", new Vector2(-565f, 10f));
            MoveRectIfPresent(lobbyTr, "HeroPortrait", new Vector2(-565f, 10f));
            MoveRectIfPresent(lobbyTr, "EnemyAura", new Vector2(565f, 5f));
            MoveRectIfPresent(lobbyTr, "EnemyPortrait", new Vector2(565f, 5f));

            // Stage Selector section header & reposition existing StageSelectorRow cleanly above PLAY NOW
            TMP_Text stageHeading = CreateTMP("StageSelectorLabel", lobbyTr, "CHỌN MÀN CHƠI", 19f, FontStyles.Bold, TextMuted, TextAlignmentOptions.Center, font);
            SetCenter(stageHeading.rectTransform, new Vector2(0f, 174f), new Vector2(420f, 30f));

            MoveRectIfPresent(lobbyTr, "StageSelectorRow", new Vector2(0f, 106f));

            // Prominent Primary CTA — CHƠI NGAY
            Transform playTr = lobbyTr.Find("PlayButton");
            if (playTr != null && playTr.TryGetComponent(out RectTransform playRT))
            {
                playRT.anchoredPosition = new Vector2(0f, -24f);
                playRT.sizeDelta = new Vector2(440f, 92f);
            }

            // 3. Separate Dedicated Menu Buttons Row: [KỶ LỤC]  [ÂM THANH]  [HƯỚNG DẪN]
            RectTransform menuRow = CreateRect("LobbyMenuRow", lobbyTr);
            SetCenter(menuRow, new Vector2(0f, -138f), new Vector2(736f, 70f));
            var hlg = menuRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            UnityEngine.UI.Button recordsMenuBtn = CreateOutlineMenuButton(menuRow, "RecordsMenuButton", "KỶ LỤC", AccentGold, roundedSprite, font);
            UnityEngine.UI.Button audioMenuBtn = CreateOutlineMenuButton(menuRow, "AudioMenuButton", "ÂM THANH", AccentCyan, roundedSprite, font);
            UnityEngine.UI.Button guideMenuBtn = CreateOutlineMenuButton(menuRow, "GuideMenuButton", "HƯỚNG DẪN", AccentEmerald, roundedSprite, font);

            MoveRectIfPresent(lobbyTr, "PressPrompt", new Vector2(0f, -220f));

            // 4. Build the 3 Dedicated Modal Overlays on top of LobbyPanel
            RecordsRefs recordsRefs = BuildRecordsModal(lobbyTr, roundedSprite, fillSprite, font);
            AudioRefs audioRefs = BuildAudioModal(lobbyTr, roundedSprite, fillSprite, font);
            GuideRefs guideRefs = BuildGuideModal(lobbyTr, roundedSprite, fillSprite, font);

            // 5. Wire HUDManager serialized references
            var so = new SerializedObject(hud);
            so.FindProperty("lobbyBestRecordText").objectReferenceValue = null;
            so.FindProperty("lobbyVolumeSlider").objectReferenceValue = audioRefs.volumeSlider;
            so.FindProperty("lobbyVolumeText").objectReferenceValue = audioRefs.volumeLabel;

            so.FindProperty("lobbyRecordsButton").objectReferenceValue = recordsMenuBtn;
            so.FindProperty("lobbyAudioButton").objectReferenceValue = audioMenuBtn;
            so.FindProperty("lobbyGuideButton").objectReferenceValue = guideMenuBtn;

            so.FindProperty("recordsModalRoot").objectReferenceValue = recordsRefs.root;
            so.FindProperty("recordsBestTimeText").objectReferenceValue = recordsRefs.bestTimeText;
            so.FindProperty("recordsBestKillsText").objectReferenceValue = recordsRefs.bestKillsText;
            so.FindProperty("recordsBestLevelText").objectReferenceValue = recordsRefs.bestLevelText;
            so.FindProperty("recordsStageClearedText").objectReferenceValue = recordsRefs.stageClearedText;
            so.FindProperty("recordsResetButton").objectReferenceValue = recordsRefs.resetButton;
            so.FindProperty("recordsCloseButton").objectReferenceValue = recordsRefs.closeButton;

            so.FindProperty("audioModalRoot").objectReferenceValue = audioRefs.root;
            so.FindProperty("audioMuteButton").objectReferenceValue = audioRefs.muteButton;
            so.FindProperty("audioMuteButtonLabel").objectReferenceValue = audioRefs.muteButtonLabel;
            so.FindProperty("audioTestSfxButton").objectReferenceValue = audioRefs.testSfxButton;
            so.FindProperty("audioCloseButton").objectReferenceValue = audioRefs.closeButton;

            so.FindProperty("guideModalRoot").objectReferenceValue = guideRefs.root;
            so.FindProperty("guideCloseButton").objectReferenceValue = guideRefs.closeButton;

            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ArenaLobbySubMenusBuilder] Built clean Lobby with separate KỶ LỤC, ÂM THANH, HƯỚNG DẪN menu buttons and dedicated modals!");
        }

        private struct RecordsRefs
        {
            public GameObject root;
            public TMP_Text bestTimeText;
            public TMP_Text bestKillsText;
            public TMP_Text bestLevelText;
            public TMP_Text stageClearedText;
            public UnityEngine.UI.Button resetButton;
            public UnityEngine.UI.Button closeButton;
        }

        private struct AudioRefs
        {
            public GameObject root;
            public UnityEngine.UI.Slider volumeSlider;
            public TMP_Text volumeLabel;
            public UnityEngine.UI.Button muteButton;
            public TMP_Text muteButtonLabel;
            public UnityEngine.UI.Button testSfxButton;
            public UnityEngine.UI.Button closeButton;
        }

        private struct GuideRefs
        {
            public GameObject root;
            public UnityEngine.UI.Button closeButton;
        }

        private static RecordsRefs BuildRecordsModal(Transform lobbyTr, Sprite roundedSprite, Sprite fillSprite, TMP_FontAsset font)
        {
            var refs = new RecordsRefs();
            RectTransform modalRoot = CreateModalBackdrop("RecordsModal", lobbyTr, fillSprite);
            refs.root = modalRoot.gameObject;

            RectTransform card = CreateModalCard(modalRoot, new Vector2(660f, 520f), AccentGold, roundedSprite, fillSprite);

            TMP_Text header = CreateTMP("Title", card, "KỶ LỤC CÁ NHÂN", 40f, FontStyles.Bold, AccentGold, TextAlignmentOptions.Center, font);
            SetTopCenter(header.rectTransform, new Vector2(0f, -32f), new Vector2(580f, 52f));

            refs.bestTimeText = CreateRecordStatRow(card, "RowBestTime", "THỜI GIAN SINH TỒN TỐT NHẤT", "00:00", AccentGold, -108f, roundedSprite, font);
            refs.bestKillsText = CreateRecordStatRow(card, "RowBestKills", "ZOMBIE HẠ GỤC TỐT NHẤT", "0 ZOMBIE", AccentCyan, -176f, roundedSprite, font);
            refs.bestLevelText = CreateRecordStatRow(card, "RowBestLevel", "CẤP ĐỘ CAO NHẤT ĐẠT ĐƯỢC", "CẤP 1", AccentEmerald, -244f, roundedSprite, font);
            refs.stageClearedText = CreateRecordStatRow(card, "RowStageCleared", "TIẾN ĐỘ CHIẾN DỊCH", "CHƯA VƯỢT MÀN", AccentViolet, -312f, roundedSprite, font);

            refs.resetButton = CreateSolidButton(card, "ResetRecordsButton", "XÓA KỶ LỤC", new Vector2(-140f, -422f), new Vector2(248f, 60f), AccentCrimson, TextPrimary, roundedSprite, font, 22f, out _);
            refs.closeButton = CreateSolidButton(card, "CloseRecordsButton", "ĐÓNG", new Vector2(140f, -422f), new Vector2(248f, 60f), AccentCyan, DarkInk, roundedSprite, font, 24f, out _);

            modalRoot.gameObject.SetActive(false);
            return refs;
        }

        private static AudioRefs BuildAudioModal(Transform lobbyTr, Sprite roundedSprite, Sprite fillSprite, TMP_FontAsset font)
        {
            var refs = new AudioRefs();
            RectTransform modalRoot = CreateModalBackdrop("AudioModal", lobbyTr, fillSprite);
            refs.root = modalRoot.gameObject;

            RectTransform card = CreateModalCard(modalRoot, new Vector2(600f, 440f), AccentCyan, roundedSprite, fillSprite);

            TMP_Text header = CreateTMP("Title", card, "CÀI ĐẶT ÂM THANH", 40f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center, font);
            SetTopCenter(header.rectTransform, new Vector2(0f, -32f), new Vector2(520f, 52f));

            TMP_Text desc = CreateTMP("Subtitle", card, "Tùy chỉnh âm lượng hiệu ứng bắn súng, nổ & lên cấp", 19f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center, font);
            SetTopCenter(desc.rectTransform, new Vector2(0f, -92f), new Vector2(520f, 32f));

            // Inner container for volume slider
            RectTransform sliderBox = CreateRect("VolumeBox", card);
            SetTopCenter(sliderBox, new Vector2(0f, -142f), new Vector2(516f, 78f));
            AddSlicedImage(sliderBox.gameObject, roundedSprite, InnerRowBg, raycastTarget: false);

            BuildVolumeSliderRow(sliderBox, roundedSprite, fillSprite, font, out refs.volumeSlider, out refs.volumeLabel);

            refs.muteButton = CreateSolidButton(card, "MuteToggleButton", "TẮT ÂM THANH", new Vector2(-128f, -252f), new Vector2(244f, 58f), SlateBtn, TextPrimary, roundedSprite, font, 21f, out refs.muteButtonLabel);
            refs.testSfxButton = CreateSolidButton(card, "TestSfxButton", "THỬ ÂM THANH", new Vector2(128f, -252f), new Vector2(244f, 58f), AccentGold, DarkInk, roundedSprite, font, 21f, out _);

            refs.closeButton = CreateSolidButton(card, "CloseAudioButton", "ĐÓNG", new Vector2(0f, -342f), new Vector2(300f, 60f), AccentCyan, DarkInk, roundedSprite, font, 24f, out _);

            modalRoot.gameObject.SetActive(false);
            return refs;
        }

        private static GuideRefs BuildGuideModal(Transform lobbyTr, Sprite roundedSprite, Sprite fillSprite, TMP_FontAsset font)
        {
            var refs = new GuideRefs();
            RectTransform modalRoot = CreateModalBackdrop("GuideModal", lobbyTr, fillSprite);
            refs.root = modalRoot.gameObject;

            RectTransform card = CreateModalCard(modalRoot, new Vector2(860f, 670f), AccentEmerald, roundedSprite, fillSprite);

            TMP_Text header = CreateTMP("Title", card, "HƯỚNG DẪN CHƠI", 40f, FontStyles.Bold, AccentEmerald, TextAlignmentOptions.Center, font);
            SetTopCenter(header.rectTransform, new Vector2(0f, -28f), new Vector2(760f, 50f));

            CreateGuideSection(
                card, "GuideControls", -96f, 94f, AccentCyan,
                "1. ĐIỀU KHIỂN CƠ BẢN",
                "Dùng WASD / Phím mũi tên HOẶC giữ kéo chuột trái / chạm màn hình (Joystick ảo) để di chuyển né Zombie. Mèo Robot tự động ngắm & bắn mục tiêu gần nhất. Nhấn ESC / P để tạm dừng.",
                roundedSprite, font);

            CreateGuideSection(
                card, "GuideWeapons", -204f, 114f, AccentGold,
                "2. HỆ THỐNG 4 VŨ KHÍ HOẠT ĐỘNG ĐỒNG THỜI",
                "Khởi đầu với Đại Bác Khí. Nhặt Hộp Vũ Khí rơi trên đường để mở khóa & nâng cấp (tối đa Cấp 5): Súng Chùm (bắn tỏa), Tia Laser (xuyên thấu) và Cầu Xoay (năng lượng xoay quanh người). Toàn bộ vũ khí cùng hoạt động một lúc!",
                roundedSprite, font);

            CreateGuideSection(
                card, "GuidePickups", -332f, 102f, AccentEmerald,
                "3. VẬT PHẨM HỖ TRỢ TRÊN ĐƯỜNG PHỐ",
                "Nam Châm (hút toàn bộ ngọc EXP trên bản đồ)  •  Khiên Bảo Vệ (6 giây miễn sát thương, đẩy lùi Zombie & chặn cầu độc)  •  Hộp Cứu Thương (hồi ngay +35 Máu).",
                roundedSprite, font);

            CreateGuideSection(
                card, "GuideCampaign", -448f, 106f, AccentCrimson,
                "4. CHIẾN DỊCH 3 MÀN CHƠI & BOSS CUỐI",
                "Màn 1: Phố Hoàng Hôn (01:00)  →  Màn 2: Đêm Neon (01:15)  →  Màn 3: Trăng Máu — trụ vững 45 giây rồi hạ gục Vua Zombie Titan (20,000 HP) với đòn gồng húc & vòng cầu độc để phá đảo!",
                roundedSprite, font);

            refs.closeButton = CreateSolidButton(card, "CloseGuideButton", "ĐÃ HIỂU — ĐÓNG", new Vector2(0f, -580f), new Vector2(320f, 58f), AccentEmerald, DarkInk, roundedSprite, font, 23f, out _);

            modalRoot.gameObject.SetActive(false);
            return refs;
        }

        // ==================== UI BUILDER HELPERS ====================

        private static UnityEngine.UI.Button CreateOutlineMenuButton(
            Transform parent,
            string name,
            string label,
            Color accentColor,
            Sprite roundedSprite,
            TMP_FontAsset font)
        {
            RectTransform rt = CreateRect(name, parent);
            rt.sizeDelta = new Vector2(228f, 66f);

            UnityEngine.UI.Image borderImg = AddSlicedImage(rt.gameObject, roundedSprite, accentColor, raycastTarget: true);
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = borderImg;
            btn.colors = BuildButtonColors(
                accentColor,
                Color.Lerp(accentColor, Color.white, 0.30f),
                Color.Lerp(accentColor, Color.black, 0.25f));

            RectTransform inner = CreateRect("Inner", rt);
            StretchAll(inner, 3.5f, 3.5f, 3.5f, 3.5f);
            AddSlicedImage(inner.gameObject, roundedSprite, InnerRowBg, raycastTarget: false);

            TMP_Text lbl = CreateTMP("Label", inner, label, 23f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, font);
            StretchAll(lbl.rectTransform, 8f, 8f, 4f, 4f);
            return btn;
        }

        private static RectTransform CreateModalBackdrop(string name, Transform parent, Sprite fillSprite)
        {
            RectTransform root = CreateRect(name, parent);
            StretchAll(root, 0f, 0f, 0f, 0f);
            root.SetAsLastSibling();
            AddImage(root.gameObject, fillSprite, ModalScrim, raycastTarget: true);
            return root;
        }

        private static RectTransform CreateModalCard(RectTransform parent, Vector2 size, Color topAccent, Sprite roundedSprite, Sprite fillSprite)
        {
            RectTransform card = CreateRect("Card", parent);
            SetCenter(card, Vector2.zero, size);
            AddSlicedImage(card.gameObject, roundedSprite, CardBg, raycastTarget: true);

            RectTransform bar = CreateRect("TopAccent", card);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.offsetMin = new Vector2(0f, -8f);
            bar.offsetMax = Vector2.zero;
            AddImage(bar.gameObject, fillSprite, topAccent, raycastTarget: false);
            return card;
        }

        private static TMP_Text CreateRecordStatRow(
            Transform parent,
            string name,
            string title,
            string defaultVal,
            Color valColor,
            float yOffset,
            Sprite roundedSprite,
            TMP_FontAsset font)
        {
            RectTransform row = CreateRect(name, parent);
            SetTopCenter(row, new Vector2(0f, yOffset), new Vector2(560f, 56f));
            AddSlicedImage(row.gameObject, roundedSprite, InnerRowBg, raycastTarget: false);

            TMP_Text lbl = CreateTMP("Label", row, title, 19f, FontStyles.Bold, TextMuted, TextAlignmentOptions.Left, font);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.60f, 1f);
            lbl.rectTransform.offsetMin = new Vector2(20f, 4f);
            lbl.rectTransform.offsetMax = new Vector2(-6f, -4f);

            TMP_Text val = CreateTMP("Value", row, defaultVal, 22f, FontStyles.Bold, valColor, TextAlignmentOptions.Right, font);
            val.rectTransform.anchorMin = new Vector2(0.54f, 0f);
            val.rectTransform.anchorMax = new Vector2(1f, 1f);
            val.rectTransform.offsetMin = new Vector2(6f, 4f);
            val.rectTransform.offsetMax = new Vector2(-20f, -4f);
            val.enableAutoSizing = true;
            val.fontSizeMin = 15f;
            val.fontSizeMax = 22f;
            return val;
        }

        private static void CreateGuideSection(
            Transform parent,
            string name,
            float yOffset,
            float height,
            Color titleColor,
            string heading,
            string body,
            Sprite roundedSprite,
            TMP_FontAsset font)
        {
            RectTransform box = CreateRect(name, parent);
            SetTopCenter(box, new Vector2(0f, yOffset), new Vector2(780f, height));
            AddSlicedImage(box.gameObject, roundedSprite, InnerRowBg, raycastTarget: false);

            TMP_Text headTxt = CreateTMP("Heading", box, heading, 20f, FontStyles.Bold, titleColor, TextAlignmentOptions.Left, font);
            headTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            headTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            headTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            headTxt.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            headTxt.rectTransform.sizeDelta = new Vector2(-36f, 28f);

            TMP_Text bodyTxt = CreateTMP("Body", box, body, 17.5f, FontStyles.Normal, TextPrimary, TextAlignmentOptions.TopLeft, font);
            bodyTxt.textWrappingMode = TextWrappingModes.Normal;
            bodyTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            bodyTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            bodyTxt.rectTransform.offsetMin = new Vector2(18f, 8f);
            bodyTxt.rectTransform.offsetMax = new Vector2(-18f, -40f);
        }

        private static void BuildVolumeSliderRow(
            Transform parent,
            Sprite roundedSprite,
            Sprite fillSprite,
            TMP_FontAsset font,
            out UnityEngine.UI.Slider slider,
            out TMP_Text labelText)
        {
            RectTransform rowRT = CreateRect("VolumeRow", parent);
            SetCenter(rowRT, Vector2.zero, new Vector2(476f, 46f));

            labelText = CreateTMP("VolumeLabel", rowRT, "ÂM THANH  45%", 19f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Left, font);
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            labelText.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            labelText.rectTransform.pivot = new Vector2(0f, 0.5f);
            labelText.rectTransform.anchoredPosition = Vector2.zero;
            labelText.rectTransform.sizeDelta = new Vector2(174f, 36f);

            RectTransform sliderRT = CreateRect("SfxSlider", rowRT);
            sliderRT.anchorMin = new Vector2(1f, 0.5f);
            sliderRT.anchorMax = new Vector2(1f, 0.5f);
            sliderRT.pivot = new Vector2(1f, 0.5f);
            sliderRT.anchoredPosition = Vector2.zero;
            sliderRT.sizeDelta = new Vector2(288f, 34f);

            RectTransform bgRT = CreateRect("Background", sliderRT);
            bgRT.anchorMin = new Vector2(0f, 0.30f);
            bgRT.anchorMax = new Vector2(1f, 0.70f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            AddSlicedImage(bgRT.gameObject, roundedSprite, CardBg, raycastTarget: false);

            RectTransform fillArea = CreateRect("FillArea", sliderRT);
            fillArea.anchorMin = new Vector2(0f, 0.30f);
            fillArea.anchorMax = new Vector2(1f, 0.70f);
            fillArea.offsetMin = new Vector2(4f, 0f);
            fillArea.offsetMax = new Vector2(-4f, 0f);

            RectTransform fillRT = CreateRect("Fill", fillArea);
            StretchAll(fillRT, 0f, 0f, 0f, 0f);
            AddImage(fillRT.gameObject, fillSprite, AccentCyan, raycastTarget: false);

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

        private static UnityEngine.UI.Button CreateSolidButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            Color bgColor,
            Color textColor,
            Sprite roundedSprite,
            TMP_FontAsset font,
            float fontSize,
            out TMP_Text labelTmp)
        {
            RectTransform rt = CreateRect(name, parent);
            SetTopCenter(rt, anchoredPos, size);
            UnityEngine.UI.Image img = AddSlicedImage(rt.gameObject, roundedSprite, bgColor, raycastTarget: true);
            var btn = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            btn.colors = BuildButtonColors(
                bgColor,
                Color.Lerp(bgColor, Color.white, 0.22f),
                Color.Lerp(bgColor, Color.black, 0.22f));

            labelTmp = CreateTMP("Label", rt, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center, font);
            StretchAll(labelTmp.rectTransform, 8f, 8f, 4f, 4f);
            return btn;
        }

        private static void DestroyChildIfExists(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child != null) Object.DestroyImmediate(child.gameObject);
        }

        private static void MoveRectIfPresent(Transform parent, string childName, Vector2 pos)
        {
            Transform child = parent.Find(childName);
            if (child != null && child.TryGetComponent(out RectTransform rt))
            {
                rt.anchoredPosition = pos;
            }
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static void StretchAll(RectTransform rt, float left, float right, float bottom, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void SetCenter(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetTopCenter(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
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
            if (sprite != null) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        private static TMP_Text CreateTMP(
            string name,
            Transform parent,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment,
            TMP_FontAsset font)
        {
            RectTransform rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.ColorBlock BuildButtonColors(Color normal, Color highlighted, Color pressed)
        {
            UnityEngine.UI.ColorBlock cb = UnityEngine.UI.ColorBlock.defaultColorBlock;
            cb.normalColor = normal;
            cb.highlightedColor = highlighted;
            cb.pressedColor = pressed;
            cb.selectedColor = highlighted;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            return cb;
        }
    }
}
