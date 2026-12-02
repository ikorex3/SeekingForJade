#if UNITY_EDITOR
using SeekingForJade.Tools;
using SeekingForJade.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SeekingForJade.Editor
{
    public static class VisualImprovementsSetup
    {
        private const string TexDir = "Assets/Textures/Stylized";

        [MenuItem("SeekingForJade/Apply Visual Improvements")]
        public static void ApplyAllVisualImprovements()
        {
            // 1. Ensure TextMeshPro Essential Resources are installed (non-interactive)
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
            }

            // 2. Configure texture import settings
            ConfigureStylizedTextures();

            // 3. Upgrade project URP materials with stylized textures
            UpgradeStylizedMaterials();

            // 4. Update Player.prefab (URP Post-Processing ON + calibrated flashlight + cookie)
            UpgradePlayerPrefab();

            // 5. Dress TraderStall, Workshop, and Bazaar clearing in active scene + ensure GameHUD
            ApplyVisualUpgradesToScene();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            Debug.Log("<color=green><b>[VisualImprovementsSetup]</b></color> Applied stylized textures, bazaar canopy & dressing, calibrated URP flashlight + ACES Volume, and cozy uGUI GameHUD!");
        }

        private static void ConfigureStylizedTextures()
        {
            string[] tileableTextures = new string[]
            {
                $"{TexDir}/T_Stylized_WoodPlanks.png",
                $"{TexDir}/T_Stylized_RoofShingles.png",
                $"{TexDir}/T_Stylized_Metal.png",
                $"{TexDir}/T_Stylized_Brass.png",
                $"{TexDir}/T_Stylized_EmeraldCanopy.png",
                $"{TexDir}/T_Stylized_DirtPath.png",
                $"{TexDir}/T_Stylized_Grass.png"
            };

            foreach (string path in tileableTextures)
            {
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                imp.textureType = TextureImporterType.Default;
                imp.sRGBTexture = true;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Bilinear;
                imp.anisoLevel = 4;
                imp.SaveAndReimport();
            }

            // Flashlight cookie (non-sRGB, clamp, no mipmaps for clean URP spotlight cookie)
            TextureImporter cookieImp = AssetImporter.GetAtPath($"{TexDir}/T_Flashlight_Cookie.png") as TextureImporter;
            if (cookieImp != null)
            {
                cookieImp.textureType = TextureImporterType.Default;
                cookieImp.sRGBTexture = false;
                cookieImp.wrapMode = TextureWrapMode.Clamp;
                cookieImp.filterMode = FilterMode.Bilinear;
                cookieImp.mipmapEnabled = false;
                cookieImp.alphaSource = TextureImporterAlphaSource.FromInput;
                cookieImp.SaveAndReimport();
            }

            // 9-slice rounded UI panel sprite
            TextureImporter uiImp = AssetImporter.GetAtPath($"{TexDir}/T_UI_RoundedPanel.png") as TextureImporter;
            if (uiImp != null)
            {
                uiImp.textureType = TextureImporterType.Sprite;
                uiImp.spriteImportMode = SpriteImportMode.Single;
                uiImp.spriteBorder = new Vector4(14f, 14f, 14f, 14f);
                uiImp.mipmapEnabled = false;
                uiImp.filterMode = FilterMode.Bilinear;
                uiImp.SaveAndReimport();
            }
        }

        private static void UpgradeStylizedMaterials()
        {
            ApplyTextureToMaterial("Assets/Materials/M_Stylized_Wood.mat", $"{TexDir}/T_Stylized_WoodPlanks.png", Color.white, 0.22f, 0f, new Vector2(1.5f, 1.5f));
            ApplyTextureToMaterial("Assets/Materials/M_Stylized_Roof.mat", $"{TexDir}/T_Stylized_RoofShingles.png", Color.white, 0.18f, 0f, new Vector2(2.2f, 2.2f));
            ApplyTextureToMaterial("Assets/Materials/M_Stylized_Metal.mat", $"{TexDir}/T_Stylized_Metal.png", Color.white, 0.58f, 0.78f, new Vector2(1.5f, 1.5f));
            ApplyTextureToMaterial("Assets/Materials/M_Stylized_Gold.mat", $"{TexDir}/T_Stylized_Brass.png", Color.white, 0.62f, 0.72f, new Vector2(1f, 1f));
            ApplyTextureToMaterial("Assets/Materials/M_Stylized_DirtPath.mat", $"{TexDir}/T_Stylized_DirtPath.png", Color.white, 0.10f, 0f, new Vector2(3f, 3f));
            ApplyTextureToMaterial("Assets/Materials/M_Stylized_Grass.mat", $"{TexDir}/T_Stylized_Grass.png", Color.white, 0.12f, 0f, new Vector2(10f, 10f));

            // Create Emerald & Gold Bazaar Canopy Material (double-sided for clean underside)
            Material canopyMat = EnsureMaterial("Assets/Materials/M_Stylized_EmeraldCanopy.mat");
            Texture2D canopyTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/T_Stylized_EmeraldCanopy.png");
            if (canopyMat != null && canopyTex != null)
            {
                canopyMat.SetTexture("_BaseMap", canopyTex);
                canopyMat.SetColor("_BaseColor", Color.white);
                canopyMat.SetFloat("_Smoothness", 0.22f);
                canopyMat.SetFloat("_Metallic", 0.05f);
                canopyMat.SetFloat("_Cull", 0f); // Double-sided cloth awning
                canopyMat.SetTextureScale("_BaseMap", new Vector2(2f, 1f));
                EditorUtility.SetDirty(canopyMat);
            }

            // Ensure White Salt crust isn't overly glossy or pure white
            Material whiteSalt = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_WhiteSalt_Crust.mat");
            if (whiteSalt != null)
            {
                whiteSalt.SetFloat("_Smoothness", 0.15f);
                EditorUtility.SetDirty(whiteSalt);
            }
        }

        private static Material EnsureMaterial(string matPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            return mat;
        }

        private static void ApplyTextureToMaterial(string matPath, string texPath, Color tint, float smoothness, float metallic, Vector2 tiling)
        {
            Material mat = EnsureMaterial(matPath);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (mat == null || tex == null) return;

            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetTextureScale("_BaseMap", tiling);
            EditorUtility.SetDirty(mat);
        }

        private static void UpgradePlayerPrefab()
        {
            string prefabPath = "Assets/Player.prefab";
            GameObject playerPrefab = PrefabUtility.LoadPrefabContents(prefabPath);
            if (playerPrefab == null) return;

            Texture2D cookie = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/T_Flashlight_Cookie.png");

            Camera cam = playerPrefab.GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                if (cam.TryGetComponent<UniversalAdditionalCameraData>(out var camData))
                {
                    camData.renderPostProcessing = true;
                }

                Light spot = cam.GetComponentInChildren<Light>(true);
                if (spot != null)
                {
                    spot.type = LightType.Spot;
                    spot.intensity = 7.5f;
                    spot.range = 4.8f;
                    spot.spotAngle = 28f;
                    spot.innerSpotAngle = 14f;
                    if (cookie != null) spot.cookie = cookie;
                }

                if (cam.TryGetComponent<InspectionFlashlight>(out var flashlight))
                {
                    SerializedObject so = new SerializedObject(flashlight);
                    if (spot != null) so.FindProperty("spotLight").objectReferenceValue = spot;
                    if (cookie != null) so.FindProperty("beamCookie").objectReferenceValue = cookie;
                    so.FindProperty("maxInspectionDistance").floatValue = 3.0f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(playerPrefab, prefabPath);
            PrefabUtility.UnloadPrefabContents(playerPrefab);
        }

        public static void ApplyVisualUpgradesToScene()
        {
            Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Stylized_Wood.mat");
            Material brassMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Stylized_Gold.mat");
            Material canopyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Stylized_EmeraldCanopy.mat");
            Material metalMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Stylized_Metal.mat");

            // 1. Upgrade TraderStall with antique brass scale, wooden counter trim, and emerald-gold canopy
            GameObject traderStall = GameObject.Find("TraderStall");
            if (traderStall != null)
            {
                // Make AppraisalScalePlate gleam like antique merchant brass
                Transform scaleTf = traderStall.transform.Find("AppraisalScalePlate");
                if (scaleTf != null && scaleTf.TryGetComponent<MeshRenderer>(out var scaleMr) && brassMat != null)
                {
                    scaleMr.sharedMaterial = brassMat;
                }

                // Build or rebuild StallCanopy child container cleanly
                Transform oldCanopy = traderStall.transform.Find("StallCanopy");
                if (oldCanopy != null) Object.DestroyImmediate(oldCanopy.gameObject);

                GameObject canopy = new GameObject("StallCanopy");
                canopy.transform.SetParent(traderStall.transform, false);

                // 4 corner timber posts supporting the merchant canopy
                Vector3[] posts = new Vector3[]
                {
                    new Vector3(-1.62f, 1.38f, -0.78f),
                    new Vector3( 1.62f, 1.38f, -0.78f),
                    new Vector3(-1.62f, 1.28f,  1.45f),
                    new Vector3( 1.62f, 1.28f,  1.45f)
                };
                for (int i = 0; i < posts.Length; i++)
                {
                    CreateStyledBox(canopy.transform, $"CanopyPost_{i}", posts[i], Quaternion.identity, new Vector3(0.13f, i < 2 ? 2.76f : 2.56f, 0.13f), woodMat, true);
                }

                // Top header beams & side rafters
                CreateStyledBox(canopy.transform, "FrontBeam", new Vector3(0f, 2.72f, -0.78f), Quaternion.identity, new Vector3(3.46f, 0.12f, 0.12f), woodMat, false);
                CreateStyledBox(canopy.transform, "BackBeam", new Vector3(0f, 2.52f, 1.45f), Quaternion.identity, new Vector3(3.46f, 0.12f, 0.12f), woodMat, false);
                CreateStyledBox(canopy.transform, "LeftRafter", new Vector3(-1.62f, 2.62f, 0.34f), Quaternion.Euler(5.1f, 0f, 0f), new Vector3(0.11f, 0.11f, 2.40f), woodMat, false);
                CreateStyledBox(canopy.transform, "RightRafter", new Vector3(1.62f, 2.62f, 0.34f), Quaternion.Euler(5.1f, 0f, 0f), new Vector3(0.11f, 0.11f, 2.40f), woodMat, false);

                // Sloped Emerald & Gold Bazaar Fabric Awning
                CreateStyledBox(canopy.transform, "EmeraldAwningTop", new Vector3(0f, 2.70f, 0.34f), Quaternion.Euler(5.1f, 0f, 0f), new Vector3(3.72f, 0.06f, 2.68f), canopyMat, false);

                // Front & side decorative valances (gives the authentic market stall silhouette!)
                CreateStyledBox(canopy.transform, "FrontValance", new Vector3(0f, 2.56f, -0.98f), Quaternion.identity, new Vector3(3.72f, 0.24f, 0.04f), canopyMat, false);
                CreateStyledBox(canopy.transform, "FrontGoldTrim", new Vector3(0f, 2.44f, -0.99f), Quaternion.identity, new Vector3(3.74f, 0.045f, 0.05f), brassMat, false);

                // Decorative lower counter apron & brass corner brackets so the table looks hand-crafted
                CreateStyledBox(canopy.transform, "CounterFrontApron", new Vector3(0f, 0.44f, -0.64f), Quaternion.identity, new Vector3(2.86f, 0.68f, 0.06f), woodMat, false);
                CreateStyledBox(canopy.transform, "CounterFrontGoldBand", new Vector3(0f, 0.78f, -0.76f), Quaternion.identity, new Vector3(3.22f, 0.04f, 0.04f), brassMat, false);
                CreateStyledBox(canopy.transform, "CounterLeftBracket", new Vector3(-1.58f, 0.85f, -0.74f), Quaternion.identity, new Vector3(0.10f, 0.12f, 0.10f), metalMat, false);
                CreateStyledBox(canopy.transform, "CounterRightBracket", new Vector3(1.58f, 0.85f, -0.74f), Quaternion.identity, new Vector3(0.10f, 0.12f, 0.10f), metalMat, false);

                // Place medieval street-lamp Lantern_01_LITE cleanly on the ground beside the stall corner (never poking through the canopy!)
                Transform lanternTf = traderStall.transform.Find("Lantern_01_LITE");
                if (lanternTf != null)
                {
                    lanternTf.localPosition = new Vector3(1.95f, 0f, -0.95f);
                    lanternTf.localRotation = Quaternion.Euler(0f, -135f, 0f);
                }

                // Also move WorkshopShelter's street-lamp Lantern_01_LITE cleanly beside the shelter entrance on the ground
                GameObject shelter = GameObject.Find("WorkshopShelter");
                if (shelter != null)
                {
                    Transform shelterLantern = shelter.transform.Find("Lantern_01_LITE");
                    if (shelterLantern != null)
                    {
                        shelterLantern.localPosition = new Vector3(-2.05f, 0f, -1.35f);
                        shelterLantern.localRotation = Quaternion.Euler(0f, 35f, 0f);
                    }
                }

                // Cozy counter candles & merchant sacks/bottles from LowPolyMedievalPropsLite
                GameObject candle = SpawnPrefab("Assets/LowPolyMedievalPropsLite/Prefabs/Candle_01.prefab", canopy.transform, new Vector3(1.42f, 0.90f, 0.35f), Quaternion.identity, Vector3.one * 1.15f);
                if (candle != null)
                {
                    Light cl = candle.AddComponent<Light>();
                    cl.type = LightType.Point;
                    cl.color = new Color(1.0f, 0.74f, 0.36f);
                    cl.intensity = 1.1f;
                    cl.range = 2.8f;
                    cl.shadows = LightShadows.None;
                }
                SpawnPrefab("Assets/LowPolyMedievalPropsLite/Prefabs/Candle_02.prefab", canopy.transform, new Vector3(-1.45f, 0.90f, 0.45f), Quaternion.Euler(0f, 25f, 0f), Vector3.one * 1.05f);
                SpawnPrefab("Assets/LowPolyMedievalPropsLite/Prefabs/Bag_01.prefab", canopy.transform, new Vector3(-1.95f, 0f, 0.45f), Quaternion.Euler(0f, 28f, 0f), Vector3.one * 1.1f);
                SpawnPrefab("Assets/LowPolyMedievalPropsLite/Prefabs/Bag_01.prefab", canopy.transform, new Vector3(-1.72f, 0f, 1.05f), Quaternion.Euler(0f, -15f, 0f), Vector3.one * 0.95f);
                SpawnPrefab("Assets/LowPolyMedievalPropsLite/Prefabs/Bottle_01.prefab", canopy.transform, new Vector3(1.38f, 0.90f, 0.10f), Quaternion.identity, Vector3.one * 0.95f);
                SpawnPrefab("Assets/LowPolyMedievalPropsLite/Prefabs/Plate_01.prefab", canopy.transform, new Vector3(-1.32f, 0.90f, -0.10f), Quaternion.identity, Vector3.one * 0.85f);
            }

            // 2. Build Bazaar & Clearing Visual Dressing (using downloaded store assets!)
            GameObject oldDressing = GameObject.Find("VisualDressing_Bazaar");
            if (oldDressing != null) Object.DestroyImmediate(oldDressing);

            GameObject dressing = new GameObject("VisualDressing_Bazaar");

            // Woven market carpet in front of Master Chen's counter
            SpawnPrefab("Assets/LowPolyMedievalPropsLite/Prefabs/Carpet_01.prefab", dressing.transform, new Vector3(3.8f, 0.025f, 0.95f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.35f, 1f, 1.45f));

            // Cobblestone / flagstone plaza pads linking Trader Stall and Workshop
            SpawnPrefab("Assets/FantasyMedievalTown_LITE/Prefabs/Floor_01_LITE.prefab", dressing.transform, new Vector3(3.8f, 0.015f, 2.6f), Quaternion.identity, new Vector3(1.35f, 0.5f, 1.35f));
            SpawnPrefab("Assets/FantasyMedievalTown_LITE/Prefabs/Floor_01_LITE.prefab", dressing.transform, new Vector3(0.0f, 0.015f, 3.5f), Quaternion.identity, new Vector3(1.25f, 0.5f, 1.15f));

            // Wooden Bazaar Crossroads Signpost between Workshop, Trader, and Quarry
            SpawnPrefab("Assets/LowPolyMedievalPropsLite/Prefabs/Pointer_01.prefab", dressing.transform, new Vector3(1.9f, 0f, 1.0f), Quaternion.Euler(0f, -25f, 0f), Vector3.one * 1.05f);

            // Cozy Merchant Cottage (House_01_LITE) on the clearing edge behind Trader Stall
            Vector3 cottagePos = new Vector3(9.2f, 0.15f, 7.6f);
            SpawnPrefab("Assets/FantasyMedievalTown_LITE/Prefabs/House_01_LITE.prefab", dressing.transform, cottagePos, Quaternion.Euler(0f, -142f, 0f), Vector3.one * 0.95f);
            SpawnPrefab("Assets/FantasyMedievalTown_LITE/Prefabs/Barrel_01_LITE.prefab", dressing.transform, new Vector3(6.8f, 0.05f, 5.4f), Quaternion.Euler(0f, 20f, 0f), Vector3.one);
            SpawnPrefab("Assets/FantasyMedievalTown_LITE/Prefabs/FlowerPot_03_LITE.prefab", dressing.transform, new Vector3(6.2f, 0.05f, 5.1f), Quaternion.Euler(0f, -30f, 0f), Vector3.one);

            // Clear any perimeter vegetation that overlaps the cottage footprint so zero leaves poke through the roof
            GameObject vegGroup = GameObject.Find("Environment_Vegetation");
            if (vegGroup != null)
            {
                for (int i = vegGroup.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = vegGroup.transform.GetChild(i);
                    float distXZ = Vector2.Distance(new Vector2(child.position.x, child.position.z), new Vector2(cottagePos.x, cottagePos.z));
                    if (distXZ < 4.2f)
                    {
                        child.gameObject.SetActive(false);
                    }
                }
            }

            // Side merchant table near cottage & barrel beside workshop (keeping campfire completely open!)
            SpawnPrefab("Assets/LowPolyMedievalPropsLite/Prefabs/Furniture_01.prefab", dressing.transform, new Vector3(6.8f, 0.05f, 6.4f), Quaternion.Euler(0f, -50f, 0f), Vector3.one * 0.95f);
            SpawnPrefab("Assets/LowPolyMedievalPropsLite/Prefabs/Barrel_01.prefab", dressing.transform, new Vector3(2.0f, 0f, 4.4f), Quaternion.identity, Vector3.one);

            // Lush grass tufts & wildflowers scattered along path borders and clearing perimeter
            var rng = new System.Random(2026);
            Vector3[] grassAnchors = new Vector3[]
            {
                new Vector3(2.4f, 0f, -0.3f), new Vector3(5.8f, 0f, 0.6f), new Vector3(6.1f, 0f, 3.8f),
                new Vector3(1.7f, 0f, 5.3f), new Vector3(-2.1f, 0f, 5.4f), new Vector3(-5.6f, 0f, 3.6f),
                new Vector3(-5.4f, 0f, 0.2f), new Vector3(-2.2f, 0f, -1.2f), new Vector3(1.6f, 0f, -1.6f),
                new Vector3(4.9f, 0f, -1.1f), new Vector3(-4.1f, 0f, 5.0f), new Vector3(3.1f, 0f, 5.4f)
            };

            for (int i = 0; i < grassAnchors.Length; i++)
            {
                string grassPath = (i % 2 == 0)
                    ? "Assets/SimpleNaturePack/Prefabs/Grass_01.prefab"
                    : "Assets/SimpleNaturePack/Prefabs/Grass_02.prefab";
                float rotY = (float)rng.NextDouble() * 360f;
                float scl = Mathf.Lerp(0.85f, 1.35f, (float)rng.NextDouble());
                SpawnPrefab(grassPath, dressing.transform, grassAnchors[i], Quaternion.Euler(0f, rotY, 0f), Vector3.one * scl);

                if (i % 3 == 0)
                {
                    string flowerPath = (i % 6 == 0)
                        ? "Assets/SimpleNaturePack/Prefabs/Flowers_01.prefab"
                        : "Assets/SimpleNaturePack/Prefabs/Flowers_02.prefab";
                    Vector3 offset = new Vector3(((float)rng.NextDouble() - 0.5f) * 0.9f, 0f, ((float)rng.NextDouble() - 0.5f) * 0.9f);
                    SpawnPrefab(flowerPath, dressing.transform, grassAnchors[i] + offset, Quaternion.Euler(0f, rotY + 45f, 0f), Vector3.one * 0.9f);
                }
            }

            // 3. Ensure GameHUD exists in scene with 9-slice sprite wired
            GameHUD hud = Object.FindAnyObjectByType<GameHUD>();
            if (hud == null)
            {
                GameObject hudObj = new GameObject("GameHUD");
                hud = hudObj.AddComponent<GameHUD>();
            }
            Sprite roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{TexDir}/T_UI_RoundedPanel.png");
            if (roundedSprite != null)
            {
                SerializedObject soHud = new SerializedObject(hud);
                soHud.FindProperty("roundedPanelSprite").objectReferenceValue = roundedSprite;
                soHud.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject CreateStyledBox(Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            if (mat != null && go.TryGetComponent<MeshRenderer>(out var mr))
            {
                mr.sharedMaterial = mat;
            }
            if (!keepCollider && go.TryGetComponent<Collider>(out var col))
            {
                Object.DestroyImmediate(col);
            }
            return go;
        }

        private static GameObject SpawnPrefab(string assetPath, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[VisualImprovementsSetup] Missing prefab: {assetPath}");
                return null;
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (parent != null && parent.name == "StallCanopy")
            {
                instance.transform.localPosition = pos;
                instance.transform.localRotation = rot;
            }
            else
            {
                instance.transform.position = pos;
                instance.transform.rotation = rot;
            }
            instance.transform.localScale = scale;
            return instance;
        }
    }
}
#endif
