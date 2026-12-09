using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaSurvival.Editor
{
    /// <summary>
    /// Transforms the arena floor into a detailed 2D top-down Dusk City Street map:
    /// - 512x512 seamless tiled asphalt avenues + 4-way intersections + zebra crosswalks
    ///   + yellow dashed lane lines + paved concrete sidewalks + curb trim (8x8 world units per block).
    /// - Grid-aligned urban props: iron manhole covers on roads, warm amber streetlamp glow pools
    ///   at intersection corners, sidewalk greenery planters, traffic cones, and road wear cracks.
    /// </summary>
    public static class ArenaStreetMapBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/MainGame.unity";
        private const string StreetArtDir = "Assets/_Project/Art/Street";
        private const float TileWorldSize = 32f; // 1024 px / 32 PPU = 32 world units per city block (grand boulevard scale)

        // Dusk Urban Street palette (high contrast for teal-white Cyber-Cat, green Zombies, gold/cyan blasts)
        private static readonly Color AsphaltBase = Hex("#1E2430");
        private static readonly Color AsphaltDark = Hex("#171C26");
        private static readonly Color AsphaltLight = Hex("#262D3C");
        private static readonly Color CurbLight = Hex("#4B5568");
        private static readonly Color CurbShadow = Hex("#12161F");
        private static readonly Color SidewalkBase = Hex("#313A4A");
        private static readonly Color SidewalkSeam = Hex("#252C3A");
        private static readonly Color SidewalkTileAlt = Hex("#374152");
        private static readonly Color LaneYellow = Hex("#EAB308");
        private static readonly Color CrosswalkWhite = Hex("#CBD5E1");
        private static readonly Color LampGlowWarm = new(1.00f, 0.78f, 0.36f, 0.24f);

        [MenuItem("Tools/ArenaSurvival/Apply City Street Map")]
        public static void ApplyCityStreetMap()
        {
            if (!File.Exists(Path.GetFullPath(MainScenePath)))
            {
                Debug.LogError("[ArenaStreetMapBuilder] MainGame.unity not found.");
                return;
            }

            EnsureFolder(StreetArtDir);

            // 1. Generate seamless 512x512 city street intersection tile + urban street prop sprites
            Sprite streetTileSprite = CreateCityStreetTileSprite(StreetArtDir + "/CityStreetTile.png");
            Sprite manholeSprite = CreateManholeSprite(StreetArtDir + "/Prop_Manhole.png");
            Sprite coneSprite = CreateTrafficConeSprite(StreetArtDir + "/Prop_TrafficCone.png");
            Sprite planterSprite = CreatePlanterBushSprite(StreetArtDir + "/Prop_PlanterBush.png");
            Sprite lampPostSprite = CreateStreetLampSprite(StreetArtDir + "/Prop_StreetLamp.png");
            Sprite lampGlowSprite = CreateWarmLightPoolSprite(StreetArtDir + "/Prop_LampGlow.png");
            Sprite crackSprite = CreateAsphaltCrackSprite(StreetArtDir + "/Prop_RoadCrack.png");

            // 2. Apply to MainGame.unity
            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

            GameObject floorGO = GameObject.Find("ArenaFloor");
            if (floorGO == null)
            {
                floorGO = new GameObject("ArenaFloor");
            }

            floorGO.transform.position = Vector3.zero;
            var floorSR = floorGO.GetComponent<SpriteRenderer>();
            if (floorSR == null) floorSR = floorGO.AddComponent<SpriteRenderer>();
            floorSR.sprite = streetTileSprite;
            floorSR.color = Color.white;
            floorSR.drawMode = SpriteDrawMode.Tiled;
            // Odd multiple of TileWorldSize (19 * 32 = 608) keeps world origin (0,0) dead-center
            // on a grand 4-way intersection so all grid-aligned streetlamps, planters & manholes align pixel-perfectly.
            floorSR.size = new Vector2(608f, 608f);
            floorSR.sortingOrder = -10;

            // Remove old cyber ArenaProps and build grid-aligned CityStreetProps
            GameObject oldProps = GameObject.Find("ArenaProps");
            if (oldProps != null) Object.DestroyImmediate(oldProps);
            GameObject oldStreetProps = GameObject.Find("CityStreetProps");
            if (oldStreetProps != null) Object.DestroyImmediate(oldStreetProps);

            BuildAlignedCityProps(manholeSprite, coneSprite, planterSprite, lampPostSprite, lampGlowSprite, crackSprite);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.backgroundColor = AsphaltDark;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[ArenaStreetMapBuilder] Applied Dusk City Street map with asphalt lanes, zebra crosswalks, sidewalks, manholes, planters, traffic cones, and warm streetlamp pools!");
        }

        private static void BuildAlignedCityProps(
            Sprite manholeSprite,
            Sprite coneSprite,
            Sprite planterSprite,
            Sprite lampPostSprite,
            Sprite lampGlowSprite,
            Sprite crackSprite)
        {
            var root = new GameObject("CityStreetProps");
            var rng = new System.Random(20261209);

            // Tile layout (1024px / 32 PPU = 32 world units, centered at (gx*32, gy*32)):
            // - Grand 2-way boulevards run through the CENTER of each tile (local x,y in [-8.0, +8.0], 16 units wide)
            // - Shared 16x16 concrete sidewalk plazas sit at (cx + 16, cy + 16)
            const int gridRadius = 3; // Covers [-96, +96] world units around spawn

            for (int gy = -gridRadius; gy <= gridRadius; gy++)
            {
                for (int gx = -gridRadius; gx <= gridRadius; gx++)
                {
                    float cx = gx * TileWorldSize;
                    float cy = gy * TileWorldSize;

                    // 1. Large iron manhole cover placed cleanly in a road lane past the crosswalk
                    if (rng.NextDouble() < 0.65)
                    {
                        bool horizontalLane = rng.Next(2) == 0;
                        float mx = horizontalLane ? cx + (rng.Next(2) == 0 ? -12.8f : 12.8f) : cx + 3.8f;
                        float my = horizontalLane ? cy - 3.8f : cy + (rng.Next(2) == 0 ? -12.8f : 12.8f);
                        SpawnProp("Manhole", manholeSprite, new Vector3(mx, my, 0f), 2.4f, rng.Next(0, 4) * 90f, -9, root.transform);
                    }

                    // 2. Large asphalt wear cracks on the boulevard
                    if (rng.NextDouble() < 0.60)
                    {
                        float rx = cx + (float)(rng.NextDouble() * 8.0 - 4.0);
                        float ry = cy + (float)(rng.NextDouble() * 8.0 - 4.0);
                        SpawnProp("RoadCrack", crackSprite, new Vector3(rx, ry, 0f), 3.8f, (float)(rng.NextDouble() * 360.0), -9, root.transform);
                    }

                    // 3. Shared 16x16 concrete sidewalk plaza centered at (cx + 16, cy + 16)
                    float blockCenterX = cx + 16f;
                    float blockCenterY = cy + 16f;

                    // Warm streetlamps at the 4 rounded sidewalk corners of each block
                    SpawnStreetLamp(new Vector3(blockCenterX - 6.0f, blockCenterY - 6.0f, 0f), lampPostSprite, lampGlowSprite, root.transform);
                    SpawnStreetLamp(new Vector3(blockCenterX + 6.0f, blockCenterY + 6.0f, 0f), lampPostSprite, lampGlowSprite, root.transform);
                    if ((gx + gy) % 2 == 0)
                    {
                        SpawnStreetLamp(new Vector3(blockCenterX - 6.0f, blockCenterY + 6.0f, 0f), lampPostSprite, lampGlowSprite, root.transform);
                        SpawnStreetLamp(new Vector3(blockCenterX + 6.0f, blockCenterY - 6.0f, 0f), lampPostSprite, lampGlowSprite, root.transform);
                    }

                    // Grand lush sidewalk planter bush centerpiece in the sidewalk plaza
                    if (rng.NextDouble() < 0.85)
                    {
                        SpawnProp(
                            "SidewalkPlanter",
                            planterSprite,
                            new Vector3(blockCenterX, blockCenterY, 0f),
                            4.6f,
                            rng.Next(0, 4) * 90f,
                            -8,
                            root.transform);
                    }

                    // Big chunky orange traffic cones near curbs
                    if (rng.NextDouble() < 0.55)
                    {
                        float coneX = blockCenterX + (rng.Next(2) == 0 ? -6.7f : 6.7f);
                        float coneY = blockCenterY + (rng.Next(2) == 0 ? 5.1f : -5.1f);
                        SpawnProp("TrafficCone", coneSprite, new Vector3(coneX, coneY, 0f), 2.3f, 0f, -7, root.transform);
                    }
                }
            }
        }

        private static void SpawnStreetLamp(Vector3 position, Sprite postSprite, Sprite glowSprite, Transform parent)
        {
            var glowGO = new GameObject("StreetLampGlow");
            glowGO.transform.SetParent(parent, false);
            glowGO.transform.position = position;
            glowGO.transform.localScale = new Vector3(15.0f, 15.0f, 1f);
            var glowSR = glowGO.AddComponent<SpriteRenderer>();
            glowSR.sprite = glowSprite;
            glowSR.sortingOrder = -7;

            var postGO = new GameObject("StreetLampPost");
            postGO.transform.SetParent(parent, false);
            postGO.transform.position = position;
            postGO.transform.localScale = new Vector3(2.6f, 2.6f, 1f);
            var postSR = postGO.AddComponent<SpriteRenderer>();
            postSR.sprite = postSprite;
            postSR.sortingOrder = -6;
        }

        private static void SpawnProp(string name, Sprite sprite, Vector3 pos, float scale, float rotZ, int sortingOrder, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
        }

        // ==================== SEAMLESS 1024x1024 GRAND CITY STREET TILE ====================

        private static Sprite CreateCityStreetTileSprite(string assetPath)
        {
            const int s = 1024;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[s * s];

            // Road runs centered at [256..768] in both X and Y (512 px / 32 PPU = 16 world units wide)
            // Corner sidewalk blocks occupy [0..256) and [768..1024)
            const int roadMin = 256;
            const int roadMax = 768;
            const int curbWidth = 20;
            const int center = 512;

            for (int y = 0; y < s; y++)
            {
                int rowOffset = y * s;
                for (int x = 0; x < s; x++)
                {
                    bool inRoadX = x >= roadMin && x < roadMax;
                    bool inRoadY = y >= roadMin && y < roadMax;
                    bool isRoad = inRoadX || inRoadY;

                    float grain = Hash01(x / 2, y / 2);

                    if (!isRoad)
                    {
                        int cornerDx = x < roadMin ? (roadMin - x) : (x - roadMax + 1);
                        int cornerDy = y < roadMin ? (roadMin - y) : (y - roadMax + 1);

                        const int cornerRadius = 44;
                        if (cornerDx < cornerRadius && cornerDy < cornerRadius)
                        {
                            float dist = Mathf.Sqrt(
                                (cornerRadius - cornerDx) * (cornerRadius - cornerDx) +
                                (cornerRadius - cornerDy) * (cornerRadius - cornerDy));
                            if (dist > cornerRadius)
                            {
                                pixels[rowOffset + x] = GetAsphaltPixel(x, y, grain);
                                continue;
                            }
                            if (dist > cornerRadius - curbWidth)
                            {
                                pixels[rowOffset + x] = Color.Lerp(CurbLight, SidewalkSeam, (dist - (cornerRadius - curbWidth)) / curbWidth * 0.45f);
                                continue;
                            }
                        }

                        if (cornerDx <= curbWidth || cornerDy <= curbWidth)
                        {
                            bool curbJoint = ((x % 64) < 2 && cornerDy <= curbWidth) || ((y % 64) < 2 && cornerDx <= curbWidth);
                            bool curbEdgeShadow = cornerDx <= 4 || cornerDy <= 4;
                            Color c = curbEdgeShadow ? CurbShadow : (curbJoint ? SidewalkSeam : CurbLight);
                            pixels[rowOffset + x] = Color.Lerp(c, AsphaltLight, grain * 0.08f);
                            continue;
                        }

                        // Big crisp concrete sidewalk slabs (64x64 px = 2x2 world units each)
                        bool altSlab = ((x / 64) + (y / 64)) % 2 == 0;
                        bool slabSeam = (x % 64) < 3 || (y % 64) < 3;
                        Color sw = slabSeam ? SidewalkSeam : (altSlab ? SidewalkBase : SidewalkTileAlt);
                        sw = Color.Lerp(sw, CurbLight, (grain - 0.5f) * 0.08f);
                        pixels[rowOffset + x] = sw;
                        continue;
                    }

                    Color px = GetAsphaltPixel(x, y, grain);

                    int edgeDistX = inRoadX ? Mathf.Min(x - roadMin, roadMax - 1 - x) : 999;
                    int edgeDistY = inRoadY ? Mathf.Min(y - roadMin, roadMax - 1 - y) : 999;
                    if ((!inRoadY && edgeDistX < 14) || (!inRoadX && edgeDistY < 14))
                    {
                        px = Color.Lerp(px, CurbShadow, 0.42f);
                    }

                    // Bold Zebra Crosswalks at all 4 intersection approaches
                    bool inCrosswalkTop = inRoadX && x >= roadMin + 36 && x < roadMax - 36 && y >= roadMax + 12 && y <= roadMax + 92;
                    bool inCrosswalkBottom = inRoadX && x >= roadMin + 36 && x < roadMax - 36 && y >= roadMin - 92 && y <= roadMin - 12;
                    bool inCrosswalkRight = inRoadY && y >= roadMin + 36 && y < roadMax - 36 && x >= roadMax + 12 && x <= roadMax + 92;
                    bool inCrosswalkLeft = inRoadY && y >= roadMin + 36 && y < roadMax - 36 && x >= roadMin - 92 && x <= roadMin - 12;

                    if ((inCrosswalkTop || inCrosswalkBottom) && ((x - roadMin) % 56) < 30)
                    {
                        px = Color.Lerp(px, CrosswalkWhite, 0.82f - grain * 0.12f);
                    }
                    else if ((inCrosswalkRight || inCrosswalkLeft) && ((y - roadMin) % 56) < 30)
                    {
                        px = Color.Lerp(px, CrosswalkWhite, 0.82f - grain * 0.12f);
                    }

                    // Bold dashed golden-yellow center lane dividers
                    bool isVertLaneSegment = !inRoadY && (y < roadMin - 112 || y > roadMax + 112);
                    bool isHorizLaneSegment = !inRoadX && (x < roadMin - 112 || x > roadMax + 112);

                    if (isVertLaneSegment && Mathf.Abs(x - center) <= 7 && ((y + 32) % 88) < 52)
                    {
                        px = Color.Lerp(px, LaneYellow, 0.90f - grain * 0.10f);
                    }
                    else if (isHorizLaneSegment && Mathf.Abs(y - center) <= 7 && ((x + 32) % 88) < 52)
                    {
                        px = Color.Lerp(px, LaneYellow, 0.90f - grain * 0.10f);
                    }

                    // Thick stop line bars before crosswalks
                    bool stopBarTop = inRoadX && x > center + 12 && x < roadMax - 28 && y >= roadMax + 100 && y <= roadMax + 110;
                    bool stopBarBottom = inRoadX && x > roadMin + 28 && x < center - 12 && y >= roadMin - 110 && y <= roadMin - 100;
                    bool stopBarRight = inRoadY && y > roadMin + 28 && y < center - 12 && x >= roadMax + 100 && x <= roadMax + 110;
                    bool stopBarLeft = inRoadY && y > center + 12 && y < roadMax - 28 && x >= roadMin - 110 && x <= roadMin - 100;
                    if (stopBarTop || stopBarBottom || stopBarRight || stopBarLeft)
                    {
                        px = Color.Lerp(px, CrosswalkWhite, 0.70f);
                    }

                    pixels[rowOffset + x] = px;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return SaveSprite(tex, assetPath, 32f, tiled: true);
        }

        private static Color GetAsphaltPixel(int x, int y, float grain)
        {
            float laneDistX = Mathf.Abs(Mathf.Abs(x - 512) - 124);
            float laneDistY = Mathf.Abs(Mathf.Abs(y - 512) - 124);
            float wear = (laneDistX < 40f || laneDistY < 40f) ? 0.25f : 0f;

            Color c = Color.Lerp(AsphaltBase, AsphaltDark, wear);
            c = Color.Lerp(c, grain > 0.5f ? AsphaltLight : AsphaltDark, Mathf.Abs(grain - 0.5f) * 0.34f);
            return c;
        }

        // ==================== URBAN STREET PROP SPRITES ====================

        private static Sprite CreateManholeSprite(string assetPath)
        {
            const int s = 64;
            var tex = NewClearTex(s);
            float c = 31.5f;
            Color iron = Hex("#374151");
            Color ironDark = Hex("#1F2937");
            Color ironHighlight = Hex("#4B5563");

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 26f) continue;

                    Color px = iron;
                    if (r > 23f) px = CurbShadow;
                    else if (r > 20f) px = ironHighlight;
                    else if (Mathf.Abs(r - 12f) < 1.5f || ((x % 7 == 0 || y % 7 == 0) && r < 18f)) px = ironDark;
                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 64f, tiled: false);
        }

        private static Sprite CreateTrafficConeSprite(string assetPath)
        {
            const int s = 64;
            var tex = NewClearTex(s);
            float c = 31.5f;
            Color orange = Hex("#F97316");
            Color orangeDark = Hex("#C2410C");
            Color stripe = Hex("#F8FAFC");

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    // Soft ground shadow offset
                    float sr = Vector2.Distance(new Vector2(dx - 3f, dy + 3f), Vector2.zero);
                    if (sr < 24f)
                    {
                        tex.SetPixel(x, y, new Color(0.03f, 0.04f, 0.07f, (1f - sr / 24f) * 0.45f));
                    }

                    // Square rubber cone base
                    if (Mathf.Abs(dx) <= 17f && Mathf.Abs(dy) <= 17f)
                    {
                        tex.SetPixel(x, y, orangeDark);
                    }

                    // Round tapered cone body seen top-down
                    if (r <= 14.5f)
                    {
                        Color px = (r >= 6.5f && r <= 10.5f) ? stripe : orange;
                        if (r < 3.5f) px = CurbShadow; // Hollow top tip
                        tex.SetPixel(x, y, px);
                    }
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 64f, tiled: false);
        }

        private static Sprite CreatePlanterBushSprite(string assetPath)
        {
            const int s = 128;
            var tex = NewClearTex(s);
            float c = 63.5f;
            Color stone = Hex("#475569");
            Color soil = Hex("#292524");
            Color leafDark = Hex("#14532D");
            Color leafMid = Hex("#166534");
            Color leafLight = Hex("#22C55E");

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;

                    // Stone planter box with rounded corners
                    float qx = Mathf.Max(Mathf.Abs(dx) - 34f, 0f);
                    float qy = Mathf.Max(Mathf.Abs(dy) - 34f, 0f);
                    bool inBox = (qx * qx + qy * qy) <= 10f * 10f;
                    if (inBox)
                    {
                        bool rim = Mathf.Abs(dx) > 36f || Mathf.Abs(dy) > 36f;
                        tex.SetPixel(x, y, rim ? stone : soil);
                    }

                    // Clustered top-down leafy bush lobes
                    float d1 = Vector2.Distance(new Vector2(dx, dy), new Vector2(0f, 0f));
                    float d2 = Vector2.Distance(new Vector2(dx, dy), new Vector2(-16f, 12f));
                    float d3 = Vector2.Distance(new Vector2(dx, dy), new Vector2(17f, 10f));
                    float d4 = Vector2.Distance(new Vector2(dx, dy), new Vector2(-12f, -15f));
                    float d5 = Vector2.Distance(new Vector2(dx, dy), new Vector2(14f, -14f));
                    float minD = Mathf.Min(d1, Mathf.Min(Mathf.Min(d2, d3), Mathf.Min(d4, d5)));

                    if (minD < 21f)
                    {
                        float shade = Mathf.Clamp01((dy + 28f) / 56f);
                        Color px = Color.Lerp(leafDark, leafMid, shade);
                        if (minD < 11f && dy > -4f) px = Color.Lerp(leafMid, leafLight, 0.55f);
                        if (minD > 18.5f) px = CurbShadow;
                        tex.SetPixel(x, y, px);
                    }
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 64f, tiled: false);
        }

        private static Sprite CreateStreetLampSprite(string assetPath)
        {
            const int s = 64;
            var tex = NewClearTex(s);
            float c = 31.5f;
            Color metal = Hex("#64748B");
            Color bulb = Hex("#FEF08A");

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 13f) continue;

                    Color px = r > 10.5f ? CurbShadow : (r > 6.5f ? metal : bulb);
                    tex.SetPixel(x, y, px);
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 64f, tiled: false);
        }

        private static Sprite CreateWarmLightPoolSprite(string assetPath)
        {
            const int s = 128;
            var tex = NewClearTex(s);
            float c = 63.5f;
            float maxR = 62f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / maxR;
                    if (r >= 1f) continue;

                    float falloff = Mathf.Pow(1f - r, 2.2f);
                    tex.SetPixel(x, y, new Color(LampGlowWarm.r, LampGlowWarm.g, LampGlowWarm.b, LampGlowWarm.a * falloff));
                }
            }

            tex.Apply();
            return SaveSprite(tex, assetPath, 64f, tiled: false);
        }

        private static Sprite CreateAsphaltCrackSprite(string assetPath)
        {
            const int s = 96;
            var tex = NewClearTex(s);
            Color crackColor = new(0.06f, 0.08f, 0.12f, 0.65f);

            // Jagged multi-branch crack line
            DrawCrackLine(tex, 18, 48, 42, 54, crackColor);
            DrawCrackLine(tex, 42, 54, 68, 44, crackColor);
            DrawCrackLine(tex, 68, 44, 80, 52, crackColor);
            DrawCrackLine(tex, 42, 54, 52, 72, crackColor);
            DrawCrackLine(tex, 56, 48, 46, 28, crackColor);

            tex.Apply();
            return SaveSprite(tex, assetPath, 64f, tiled: false);
        }

        private static void DrawCrackLine(Texture2D tex, int x0, int y0, int x1, int y1, Color color)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps > 0 ? (float)i / steps : 0f;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                for (int oy = -1; oy <= 0; oy++)
                {
                    for (int ox = -1; ox <= 0; ox++)
                    {
                        int px = Mathf.Clamp(x + ox, 0, tex.width - 1);
                        int py = Mathf.Clamp(y + oy, 0, tex.height - 1);
                        tex.SetPixel(px, py, color);
                    }
                }
            }
        }

        private static float Hash01(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFFu) / 65535f;
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.gray;
        }

        private static Texture2D NewClearTex(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels(new Color[size * size]);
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
                importer.alphaIsTransparency = true;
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
