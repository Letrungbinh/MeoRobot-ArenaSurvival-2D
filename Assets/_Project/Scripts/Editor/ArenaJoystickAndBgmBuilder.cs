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
    /// One-click Editor tool that adds:
    /// 1. Floating Virtual Joystick (Mouse Drag + Touch) to HUDCanvas, running in parallel with WASD/Arrows.
    /// 2. Separate BGM (Nhạc nền) & SFX (Hiệu ứng) sliders and toggle buttons in both Lobby AudioModal and PausePanel.
    /// 3. Updated GuideModal instructions mentioning Mouse/Touch Virtual Joystick controls.
    /// </summary>
    public static class ArenaJoystickAndBgmBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string UiArtDir = "Assets/_Project/Art/UI";
        private const string RoundedPanelPath = UiArtDir + "/UI_RoundedPanel.png";
        private const string BarFillPath = UiArtDir + "/UI_BarFill.png";
        private const string JoyRingPath = UiArtDir + "/UI_JoystickRing.png";
        private const string JoyKnobPath = UiArtDir + "/UI_JoystickKnob.png";
        private const string VnFontPath = "Assets/_Project/Art/Fonts/InterSemiBold_VN_SDF.asset";
        private const string FallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private static readonly Color CardBg = new(0.07f, 0.11f, 0.20f, 0.97f);
        private static readonly Color InnerRowBg = new(0.04f, 0.07f, 0.13f, 0.94f);
        private static readonly Color AccentCyan = new(0.13f, 0.83f, 0.93f, 1f);
        private static readonly Color AccentEmerald = new(0.16f, 0.84f, 0.56f, 1f);
        private static readonly Color AccentGold = new(0.98f, 0.80f, 0.08f, 1f);
        private static readonly Color SlateBtn = new(0.16f, 0.23f, 0.35f, 1f);
        private static readonly Color TextPrimary = new(0.97f, 0.98f, 1.00f, 1f);
        private static readonly Color TextMuted = new(0.74f, 0.82f, 0.92f, 1f);
        private static readonly Color DarkInk = new(0.04f, 0.08f, 0.14f, 1f);

        [MenuItem("Tools/ArenaSurvival/Add Virtual Joystick & BGM Controls")]
        public static void BuildJoystickAndBgmControls()
        {
            if (!File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Debug.LogError("[ArenaJoystickAndBgmBuilder] MainGame.unity not found.");
                return;
            }

            // 1. Generate sleek procedural Joystick Ring & Thumb Knob sprites
            Sprite ringSprite = CreateJoystickRingSprite(JoyRingPath);
            Sprite knobSprite = CreateJoystickKnobSprite(JoyKnobPath);
            Sprite roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPanelPath);
            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BarFillPath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(VnFontPath)
                                 ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            HUDManager hud = Object.FindAnyObjectByType<HUDManager>();
            GameObject canvasGO = GameObject.Find("HUDCanvas");
            if (hud == null || canvasGO == null)
            {
                Debug.LogError("[ArenaJoystickAndBgmBuilder] HUDCanvas or HUDManager not found.");
                return;
            }

            Transform canvasTr = canvasGO.transform;

            // 2. Build VirtualJoystickZone at the bottom of HUDCanvas sibling order (behind buttons & modals)
            GameObject joystickZone = BuildVirtualJoystick(canvasTr, ringSprite, knobSprite);

            // 3. Rebuild Lobby AudioModal with separate BGM + SFX sliders & toggles
            AudioModalRefs audioRefs = RebuildLobbyAudioModal(canvasTr, roundedSprite, fillSprite, font);

            // 4. Upgrade PausePanel with separate BGM + SFX sliders
            PauseAudioRefs pauseRefs = UpgradePausePanelWithBgmSlider(canvasTr, roundedSprite, fillSprite, font);

            // 5. Update Lobby GuideModal controls text to mention Mouse/Touch Virtual Joystick
            UpdateGuideModalControlsText(canvasTr);

            // 6. Wire all references onto HUDManager
            var so = new SerializedObject(hud);

            if (audioRefs.sfxSlider != null) so.FindProperty("lobbyVolumeSlider").objectReferenceValue = audioRefs.sfxSlider;
            if (audioRefs.sfxLabel != null) so.FindProperty("lobbyVolumeText").objectReferenceValue = audioRefs.sfxLabel;
            if (audioRefs.bgmSlider != null) so.FindProperty("lobbyBgmSlider").objectReferenceValue = audioRefs.bgmSlider;
            if (audioRefs.bgmLabel != null) so.FindProperty("lobbyBgmText").objectReferenceValue = audioRefs.bgmLabel;
            if (audioRefs.sfxToggleBtn != null) so.FindProperty("audioMuteButton").objectReferenceValue = audioRefs.sfxToggleBtn;
            if (audioRefs.sfxToggleLbl != null) so.FindProperty("audioMuteButtonLabel").objectReferenceValue = audioRefs.sfxToggleLbl;
            if (audioRefs.bgmToggleBtn != null) so.FindProperty("audioBgmToggleButton").objectReferenceValue = audioRefs.bgmToggleBtn;
            if (audioRefs.bgmToggleLbl != null) so.FindProperty("audioBgmToggleButtonLabel").objectReferenceValue = audioRefs.bgmToggleLbl;
            if (audioRefs.testSfxBtn != null) so.FindProperty("audioTestSfxButton").objectReferenceValue = audioRefs.testSfxBtn;
            if (audioRefs.closeBtn != null) so.FindProperty("audioCloseButton").objectReferenceValue = audioRefs.closeBtn;

            if (pauseRefs.sfxSlider != null) so.FindProperty("pauseVolumeSlider").objectReferenceValue = pauseRefs.sfxSlider;
            if (pauseRefs.sfxLabel != null) so.FindProperty("pauseVolumeText").objectReferenceValue = pauseRefs.sfxLabel;
            if (pauseRefs.bgmSlider != null) so.FindProperty("pauseBgmSlider").objectReferenceValue = pauseRefs.bgmSlider;
            if (pauseRefs.bgmLabel != null) so.FindProperty("pauseBgmText").objectReferenceValue = pauseRefs.bgmLabel;

            // Ensure VirtualJoystickZone is in gameplayHudElements so it hides in Lobby and activates in Playing
            SerializedProperty hudListProp = so.FindProperty("gameplayHudElements");
            if (hudListProp != null && joystickZone != null)
            {
                var existing = new List<Object>();
                for (int i = 0; i < hudListProp.arraySize; i++)
                {
                    Object obj = hudListProp.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (obj != null && obj != joystickZone && !existing.Contains(obj))
                    {
                        existing.Add(obj);
                    }
                }
                existing.Add(joystickZone);
                hudListProp.arraySize = existing.Count;
                for (int i = 0; i < existing.Count; i++)
                {
                    hudListProp.GetArrayElementAtIndex(i).objectReferenceValue = existing[i];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(hud);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ArenaJoystickAndBgmBuilder] Added floating Virtual Joystick (Mouse Drag + Touch) and separate BGM + SFX controls in Lobby & Pause Menu!");
        }

        private static GameObject BuildVirtualJoystick(Transform canvasTr, Sprite ringSprite, Sprite knobSprite)
        {
            Transform old = canvasTr.Find("VirtualJoystickZone");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            RectTransform zoneRT = CreateRect("VirtualJoystickZone", canvasTr);
            StretchAll(zoneRT, 0f, 0f, 0f, 0f);
            // Place at index 0 so it sits BEHIND all HUD buttons and modal overlays
            zoneRT.SetSiblingIndex(0);

            // Transparent full-screen raycast receiver
            UnityEngine.UI.Image zoneImg = zoneRT.gameObject.AddComponent<UnityEngine.UI.Image>();
            zoneImg.color = new Color(0f, 0f, 0f, 0f);
            zoneImg.raycastTarget = true;

            RectTransform ringRT = CreateRect("JoystickRing", zoneRT);
            SetCenter(ringRT, Vector2.zero, new Vector2(164f, 164f));
            UnityEngine.UI.Image ringImg = AddImage(ringRT.gameObject, ringSprite, new Color(1f, 1f, 1f, 0.85f), raycastTarget: false);
            ringImg.preserveAspect = true;

            RectTransform knobRT = CreateRect("JoystickKnob", ringRT);
            SetCenter(knobRT, Vector2.zero, new Vector2(68f, 68f));
            UnityEngine.UI.Image knobImg = AddImage(knobRT.gameObject, knobSprite, Color.white, raycastTarget: false);
            knobImg.preserveAspect = true;

            ringRT.gameObject.SetActive(false);

            var joystick = zoneRT.gameObject.AddComponent<VirtualJoystick>();
            var so = new SerializedObject(joystick);
            so.FindProperty("touchZoneRect").objectReferenceValue = zoneRT;
            so.FindProperty("backgroundRing").objectReferenceValue = ringRT;
            so.FindProperty("thumbKnob").objectReferenceValue = knobRT;
            so.FindProperty("handleRange").floatValue = 68f;
            so.FindProperty("deadZone").floatValue = 0.08f;
            so.FindProperty("dynamicOriginFollow").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();

            return zoneRT.gameObject;
        }

        private struct AudioModalRefs
        {
            public UnityEngine.UI.Slider bgmSlider;
            public TMP_Text bgmLabel;
            public UnityEngine.UI.Slider sfxSlider;
            public TMP_Text sfxLabel;
            public UnityEngine.UI.Button bgmToggleBtn;
            public TMP_Text bgmToggleLbl;
            public UnityEngine.UI.Button sfxToggleBtn;
            public TMP_Text sfxToggleLbl;
            public UnityEngine.UI.Button testSfxBtn;
            public UnityEngine.UI.Button closeBtn;
        }

        private static AudioModalRefs RebuildLobbyAudioModal(Transform canvasTr, Sprite roundedSprite, Sprite fillSprite, TMP_FontAsset font)
        {
            var refs = new AudioModalRefs();
            Transform lobbyTr = canvasTr.Find("LobbyPanel");
            if (lobbyTr == null) return refs;
            Transform modalTr = lobbyTr.Find("AudioModal");
            if (modalTr == null) return refs;
            Transform cardTr = modalTr.Find("Card");
            if (cardTr == null) return refs;

            // Clear old card contents except TopAccent
            for (int i = cardTr.childCount - 1; i >= 0; i--)
            {
                Transform child = cardTr.GetChild(i);
                if (child.name != "TopAccent")
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            if (cardTr.TryGetComponent(out RectTransform cardRT))
            {
                cardRT.sizeDelta = new Vector2(650f, 540f);
            }

            TMP_Text header = CreateTMP("Title", cardTr, "CÀI ĐẶT ÂM THANH", 40f, FontStyles.Bold, AccentCyan, TextAlignmentOptions.Center, font);
            SetTopCenter(header.rectTransform, new Vector2(0f, -30f), new Vector2(580f, 52f));

            TMP_Text desc = CreateTMP("Subtitle", cardTr, "Chỉnh riêng Nhạc nền (BGM) & Hiệu ứng chiến đấu (SFX)", 18.5f, FontStyles.Normal, TextMuted, TextAlignmentOptions.Center, font);
            SetTopCenter(desc.rectTransform, new Vector2(0f, -88f), new Vector2(580f, 30f));

            // Row 1: BGM Volume Slider Box
            RectTransform bgmBox = CreateRect("BgmVolumeBox", cardTr);
            SetTopCenter(bgmBox, new Vector2(0f, -134f), new Vector2(566f, 74f));
            AddSlicedImage(bgmBox.gameObject, roundedSprite, InnerRowBg, raycastTarget: false);
            BuildSliderRow(bgmBox, "BgmRow", "BgmSlider", "NHẠC NỀN  35%", 0.35f, AccentEmerald, roundedSprite, fillSprite, font, 524f, 186f, 322f, out refs.bgmSlider, out refs.bgmLabel);

            // Row 2: SFX Volume Slider Box
            RectTransform sfxBox = CreateRect("SfxVolumeBox", cardTr);
            SetTopCenter(sfxBox, new Vector2(0f, -222f), new Vector2(566f, 74f));
            AddSlicedImage(sfxBox.gameObject, roundedSprite, InnerRowBg, raycastTarget: false);
            BuildSliderRow(sfxBox, "VolumeRow", "SfxSlider", "HIỆU ỨNG  45%", 0.45f, AccentCyan, roundedSprite, fillSprite, font, 524f, 186f, 322f, out refs.sfxSlider, out refs.sfxLabel);

            // Row 3: 3 Quick Action Buttons ([TẮT NHẠC NỀN] [TẮT HIỆU ỨNG] [THỬ SFX])
            refs.bgmToggleBtn = CreateSolidButton(cardTr, "BgmToggleButton", "TẮT NHẠC NỀN", new Vector2(-194f, -326f), new Vector2(180f, 58f), SlateBtn, TextPrimary, roundedSprite, font, 17.5f, out refs.bgmToggleLbl);
            refs.sfxToggleBtn = CreateSolidButton(cardTr, "MuteToggleButton", "TẮT HIỆU ỨNG", new Vector2(0f, -326f), new Vector2(180f, 58f), SlateBtn, TextPrimary, roundedSprite, font, 17.5f, out refs.sfxToggleLbl);
            refs.testSfxBtn = CreateSolidButton(cardTr, "TestSfxButton", "THỬ SFX", new Vector2(194f, -326f), new Vector2(180f, 58f), AccentGold, DarkInk, roundedSprite, font, 19f, out _);

            // Bottom Close CTA
            refs.closeBtn = CreateSolidButton(cardTr, "CloseAudioButton", "ĐÓNG", new Vector2(0f, -432f), new Vector2(320f, 60f), AccentCyan, DarkInk, roundedSprite, font, 24f, out _);

            return refs;
        }

        private struct PauseAudioRefs
        {
            public UnityEngine.UI.Slider bgmSlider;
            public TMP_Text bgmLabel;
            public UnityEngine.UI.Slider sfxSlider;
            public TMP_Text sfxLabel;
        }

        private static PauseAudioRefs UpgradePausePanelWithBgmSlider(Transform canvasTr, Sprite roundedSprite, Sprite fillSprite, TMP_FontAsset font)
        {
            var refs = new PauseAudioRefs();
            Transform pausePanel = canvasTr.Find("PausePanel");
            if (pausePanel == null) return refs;
            Transform card = pausePanel.Find("PauseCard");
            if (card == null) return refs;

            if (card.TryGetComponent(out RectTransform cardRT))
            {
                cardRT.sizeDelta = new Vector2(560f, 550f);
            }

            // Remove old VolumeRow & any prior BgmRow
            Transform oldVol = card.Find("VolumeRow");
            if (oldVol != null) Object.DestroyImmediate(oldVol.gameObject);
            Transform oldBgm = card.Find("PauseBgmRow");
            if (oldBgm != null) Object.DestroyImmediate(oldBgm.gameObject);
            Transform oldSfx = card.Find("PauseSfxRow");
            if (oldSfx != null) Object.DestroyImmediate(oldSfx.gameObject);

            // Build crisp BGM & SFX slider rows inside PauseCard
            RectTransform bgmContainer = CreateRect("PauseBgmRow", card);
            SetTopCenter(bgmContainer, new Vector2(0f, -112f), new Vector2(486f, 52f));
            AddSlicedImage(bgmContainer.gameObject, roundedSprite, InnerRowBg, raycastTarget: false);
            BuildSliderRow(bgmContainer, "BgmInner", "PauseBgmSlider", "NHẠC NỀN  35%", 0.35f, AccentEmerald, roundedSprite, fillSprite, font, 456f, 174f, 268f, out refs.bgmSlider, out refs.bgmLabel);

            RectTransform sfxContainer = CreateRect("PauseSfxRow", card);
            SetTopCenter(sfxContainer, new Vector2(0f, -176f), new Vector2(486f, 52f));
            AddSlicedImage(sfxContainer.gameObject, roundedSprite, InnerRowBg, raycastTarget: false);
            BuildSliderRow(sfxContainer, "SfxInner", "PauseSfxSlider", "HIỆU ỨNG  45%", 0.45f, AccentCyan, roundedSprite, fillSprite, font, 456f, 174f, 268f, out refs.sfxSlider, out refs.sfxLabel);

            // Reposition Pause buttons cleanly below the 2 sliders
            MoveRectIfPresent(card, "ResumeButton", new Vector2(0f, -264f));
            MoveRectIfPresent(card, "PauseRestartButton", new Vector2(0f, -344f));
            MoveRectIfPresent(card, "PauseLobbyButton", new Vector2(0f, -420f));

            return refs;
        }

        private static void UpdateGuideModalControlsText(Transform canvasTr)
        {
            Transform lobbyTr = canvasTr.Find("LobbyPanel");
            if (lobbyTr == null) return;
            Transform bodyTr = lobbyTr.Find("GuideModal/Card/GuideControls/Body");
            if (bodyTr != null && bodyTr.TryGetComponent(out TMP_Text txt))
            {
                txt.text = "Dùng WASD / Phím mũi tên HOẶC giữ kéo chuột trái / chạm màn hình (Joystick ảo) để di chuyển né Zombie. Mèo Robot tự động ngắm & bắn mục tiêu gần nhất. Nhấn ESC / P để tạm dừng.";
                EditorUtility.SetDirty(txt);
            }
        }

        // ==================== PROCEDURAL SPRITES & HELPERS ====================

        private static Sprite CreateJoystickRingSprite(string assetPath)
        {
            const int s = 192;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[s * s]);
            float c = (s - 1) * 0.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color px = Color.clear;

                    // Soft dark translucent glass disk inside ring
                    if (r < 78f)
                    {
                        float innerFade = Mathf.Clamp01(1f - (r / 78f) * 0.35f);
                        px = new Color(0.05f, 0.11f, 0.20f, 0.30f * innerFade);
                    }

                    // Crisp glowing cyan ring border (radius 76..84)
                    float ringDist = Mathf.Abs(r - 80f);
                    if (ringDist < 7f)
                    {
                        float core = Mathf.Clamp01(1f - ringDist / 3.8f);
                        float glow = Mathf.Clamp01(1f - ringDist / 7f);
                        Color ringCol = Color.Lerp(AccentCyan, Color.white, core * 0.35f);
                        float a = Mathf.Max(core * 0.92f, glow * 0.35f);
                        px = BlendOver(px, new Color(ringCol.r, ringCol.g, ringCol.b, a));
                    }

                    // Subtle 4 directional chevron ticks at N/S/E/W (radius 64..70)
                    if (r > 62f && r < 71f && (Mathf.Abs(dx) < 3.2f || Mathf.Abs(dy) < 3.2f))
                    {
                        px = BlendOver(px, new Color(0.65f, 0.95f, 1f, 0.55f));
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 100f);
        }

        private static Sprite CreateJoystickKnobSprite(string assetPath)
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[s * s]);
            float c = (s - 1) * 0.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 58f) continue;

                    Color px = Color.clear;
                    if (r > 46f)
                    {
                        // Soft outer cyan halo
                        float g = Mathf.Clamp01(1f - (r - 46f) / 12f);
                        px = new Color(AccentCyan.r, AccentCyan.g, AccentCyan.b, g * g * 0.45f);
                    }
                    else
                    {
                        // Glossy bright cyan-white core knob
                        float t = r / 46f;
                        Color baseCol = Color.Lerp(new Color(0.85f, 0.98f, 1f, 1f), AccentCyan, t * 0.85f);
                        if (r > 41f) baseCol = Color.Lerp(baseCol, Color.white, 0.55f);
                        // Subtle top-left specular highlight
                        float specDist = Vector2.Distance(new Vector2(dx, dy), new Vector2(-12f, 14f));
                        if (specDist < 16f)
                        {
                            float sp = 1f - (specDist / 16f);
                            baseCol = Color.Lerp(baseCol, Color.white, sp * sp * 0.55f);
                        }
                        px = new Color(baseCol.r, baseCol.g, baseCol.b, 0.94f);
                    }

                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 100f);
        }

        private static Color BlendOver(Color dst, Color src)
        {
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return Color.clear;
            return new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA,
                outA);
        }

        private static Sprite SaveSprite(Texture2D tex, string assetPath, float ppu)
        {
            string fullPath = Path.GetFullPath(assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? string.Empty);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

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

        private static void BuildSliderRow(
            Transform parent,
            string rowName,
            string sliderName,
            string defaultLabel,
            float defaultValue,
            Color fillColor,
            Sprite roundedSprite,
            Sprite fillSprite,
            TMP_FontAsset font,
            float rowWidth,
            float labelWidth,
            float sliderWidth,
            out UnityEngine.UI.Slider slider,
            out TMP_Text labelText)
        {
            RectTransform rowRT = CreateRect(rowName, parent);
            SetCenter(rowRT, Vector2.zero, new Vector2(rowWidth, 42f));

            labelText = CreateTMP("Label", rowRT, defaultLabel, 18f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Left, font);
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            labelText.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            labelText.rectTransform.pivot = new Vector2(0f, 0.5f);
            labelText.rectTransform.anchoredPosition = Vector2.zero;
            labelText.rectTransform.sizeDelta = new Vector2(labelWidth, 34f);

            RectTransform sliderRT = CreateRect(sliderName, rowRT);
            sliderRT.anchorMin = new Vector2(1f, 0.5f);
            sliderRT.anchorMax = new Vector2(1f, 0.5f);
            sliderRT.pivot = new Vector2(1f, 0.5f);
            sliderRT.anchoredPosition = Vector2.zero;
            sliderRT.sizeDelta = new Vector2(sliderWidth, 32f);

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
            AddImage(fillRT.gameObject, fillSprite, fillColor, raycastTarget: false);

            RectTransform handleArea = CreateRect("HandleSlideArea", sliderRT);
            StretchAll(handleArea, 12f, 12f, 0f, 0f);

            RectTransform handleRT = CreateRect("Handle", handleArea);
            handleRT.sizeDelta = new Vector2(24f, 24f);
            UnityEngine.UI.Image handleImg = AddSlicedImage(handleRT.gameObject, roundedSprite, TextPrimary, raycastTarget: true);

            slider = sliderRT.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = defaultValue;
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

            UnityEngine.UI.ColorBlock cb = UnityEngine.UI.ColorBlock.defaultColorBlock;
            cb.normalColor = bgColor;
            cb.highlightedColor = Color.Lerp(bgColor, Color.white, 0.22f);
            cb.pressedColor = Color.Lerp(bgColor, Color.black, 0.22f);
            cb.selectedColor = cb.highlightedColor;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            labelTmp = CreateTMP("Label", rt, label, fontSize, FontStyles.Bold, textColor, TextAlignmentOptions.Center, font);
            StretchAll(labelTmp.rectTransform, 6f, 6f, 4f, 4f);
            return btn;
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
    }
}
