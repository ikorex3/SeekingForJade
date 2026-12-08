#if UNITY_EDITOR
using System.IO;
using SeekingForJade.Economy;
using SeekingForJade.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SeekingForJade.Editor
{
    /// <summary>
    /// Milestone 10 Editor Builder:
    /// - Rebuilds repaired valley terrain, bridges, and tree colliders (Milestone8Setup)
    /// - Audits and removes degenerate zero-scale BoxColliders & calibrates URP material luminances
    /// - Extracts Master Chen's weighing scale onto a dedicated, animated AppraisalSideCounter
    /// - Adds rich micro-dressing & atmospheric props across all 4 stylized Valley biomes
    /// - Re-wires workshop/bazaar audio cleanly
    /// </summary>
    public static class Milestone10Setup
    {
        [MenuItem("SeekingForJade/Setup Milestone 10 (Valley QA, Biome Dressing & Appraisal Counter)")]
        public static void SetupMilestone10()
        {
            // 1. Rebuild valley geometry with fixed bridges, tree colliders, and grounded props
            Milestone8Setup.SetupMilestone8();

            // 2. Load canonical stylized URP materials + ensure calibrated accent swatches
            Material woodMat = LoadMaterial("Assets/Materials/M_Stylized_Wood.mat", new Color(0.42f, 0.28f, 0.18f), 0.22f, 0f);
            Material darkWoodMat = LoadMaterial("Assets/Materials/M_Dark_Floor.mat", new Color(0.27f, 0.18f, 0.13f), 0.20f, 0f);
            Material metalMat = LoadMaterial("Assets/Materials/M_Stylized_Metal.mat", new Color(0.28f, 0.30f, 0.32f), 0.58f, 0.78f);
            Material brassMat = LoadMaterial("Assets/Materials/M_Stylized_Gold.mat", new Color(0.55f, 0.46f, 0.04f), 0.58f, 0.55f);
            Material canopyMat = LoadMaterial("Assets/Materials/M_Stylized_EmeraldCanopy.mat", new Color(0.10f, 0.29f, 0.21f), 0.26f, 0f);
            Material roofMat = LoadMaterial("Assets/Materials/M_Stylized_Roof.mat", new Color(0.52f, 0.26f, 0.16f), 0.20f, 0f);
            Material lanternMat = CalibrateLanternMaterial("Assets/Materials/M_Stylized_Lantern.mat");
            Material stoneMat = LoadMaterial("Assets/Materials/M_ValleyStone.mat", new Color(0.38f, 0.39f, 0.41f), 0.18f, 0f);
            Material snowMat = LoadMaterial("Assets/Materials/M_AlpineSnow.mat", new Color(0.73f, 0.78f, 0.82f), 0.18f, 0f);
            Material vineMat = LoadMaterial("Assets/Materials/M_JungleVine.mat", new Color(0.14f, 0.38f, 0.16f), 0.18f, 0f);
            Material seamMat = LoadMaterial("Assets/Materials/M_LaoKengSeam.mat", new Color(0.14f, 0.56f, 0.36f), 0.65f, 0.05f);
            Material hardhatMat = LoadMaterial("Assets/Materials/M_HardhatYellow.mat", new Color(0.78f, 0.62f, 0.14f), 0.48f, 0.05f);

            Material flagstoneMat = EnsureUrpLitMaterial("Assets/Materials/M_FlagstoneGrey.mat", new Color(0.34f, 0.36f, 0.38f), 0.15f, 0f);
            Material reedMat = EnsureUrpLitMaterial("Assets/Materials/M_MossReed.mat", new Color(0.18f, 0.44f, 0.19f), 0.16f, 0f);
            Material flagCrimsonMat = EnsureUrpLitMaterial("Assets/Materials/M_FlagCrimson.mat", new Color(0.62f, 0.18f, 0.16f), 0.22f, 0f);
            Material flagTealMat = EnsureUrpLitMaterial("Assets/Materials/M_FlagTeal.mat", new Color(0.14f, 0.48f, 0.46f), 0.25f, 0f);

            // 3. Remove degenerate BoxColliders (e.g. Glass_01 inside HouseWall_11_LITE with lossyScale.z == 0)
            int removedBadCols = StripDegenerateBoxColliders();

            // 4. Separate Master Chen's scale onto a dedicated Appraisal Side-Counter & clean shop counter clutter
            BuildDedicatedAppraisalCounter(woodMat, darkWoodMat, brassMat, canopyMat, stoneMat, lanternMat);

            // 5. Build deeper micro-dressing across all 4 biomes
            BuildZone1CourtyardDressing(woodMat, darkWoodMat, brassMat, canopyMat, roofMat, flagstoneMat, lanternMat, stoneMat);
            BuildZone2RiverbedDressing(woodMat, darkWoodMat, brassMat, reedMat, stoneMat, caneMat: roofMat, lanternMat: lanternMat);
            BuildZone3SnowyPeaksDressing(woodMat, darkWoodMat, brassMat, stoneMat, snowMat, flagCrimsonMat, flagTealMat, canopyMat);
            BuildZone4OldMineDressing(woodMat, darkWoodMat, metalMat, brassMat, seamMat, stoneMat, hardhatMat);

            // 6. Re-wire scene & prefab audio cleanly
            AudioAssetGenerator.GenerateAndWireAllAudio();

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#52D98F><b>[SeekingForJade]</b></color> Milestone 10 built cleanly! Removed {removedBadCols} degenerate BoxCollider(s), calibrated materials, built Dedicated Appraisal Counter & 4-biome micro-dressing.");
        }

        private static int StripDegenerateBoxColliders()
        {
            int stripped = 0;
            BoxCollider[] boxes = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include);
            for (int i = 0; i < boxes.Length; i++)
            {
                BoxCollider bc = boxes[i];
                if (bc == null) continue;
                Vector3 ls = bc.transform.lossyScale;
                Vector3 sz = bc.size;
                bool badScale = Mathf.Abs(ls.x) < 0.005f || Mathf.Abs(ls.y) < 0.005f || Mathf.Abs(ls.z) < 0.005f || ls.x < 0f || ls.y < 0f || ls.z < 0f;
                bool badSize = sz.x <= 0.001f || sz.y <= 0.001f || sz.z <= 0.001f;
                if (badScale || badSize)
                {
                    Object.DestroyImmediate(bc);
                    stripped++;
                }
            }
            return stripped;
        }

        private static Material CalibrateLanternMaterial(string path)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                return EnsureUrpLitMaterial(path, new Color(0.76f, 0.58f, 0.24f), 0.35f, 0.10f, new Color(0.85f, 0.56f, 0.18f));
            }

            // Clamp diffuse _BaseColor into calibrated SKILL.md luminance <= 0.82 and preserve _EMISSION keyword with non-zero epsilon for runtime PropertyBlock modulation
            mat.SetColor("_BaseColor", new Color(0.76f, 0.58f, 0.24f, 1f));
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.76f, 0.58f, 0.24f, 1f));
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.02f, 0.015f, 0.005f, 1f));
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildDedicatedAppraisalCounter(
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material canopyMat,
            Material stoneMat,
            Material lanternMat)
        {
            GameObject traderObj = GameObject.Find("TraderStall");
            if (traderObj == null)
            {
                Debug.LogWarning("[Milestone10Setup] TraderStall not found; skipping AppraisalSideCounter.");
                return;
            }

            // 1. Clean up cramped legacy scale plate & stray prop BoxColliders on TraderStall counter
            Transform oldScalePlate = traderObj.transform.Find("AppraisalScalePlate");
            if (oldScalePlate != null) Object.DestroyImmediate(oldScalePlate.gameObject);

            Transform oldSideCounter = traderObj.transform.Find("AppraisalSideCounter");
            if (oldSideCounter != null) Object.DestroyImmediate(oldSideCounter.gameObject);

            string[] decorativeClutter = { "Coin_01", "Coin_02", "Coin_03", "Jug_01", "Cup_01", "Box_01", "Plate_01" };
            for (int i = 0; i < decorativeClutter.Length; i++)
            {
                Transform item = traderObj.transform.Find(decorativeClutter[i]);
                if (item != null && item.TryGetComponent<Collider>(out var c))
                {
                    Object.DestroyImmediate(c);
                }
            }

            // Re-space the 4 MarketSlot display coasters evenly across the main shop counter
            float[] balancedSlotX = { -0.96f, -0.32f, 0.32f, 0.96f };
            for (int s = 0; s < 4; s++)
            {
                Transform slot = traderObj.transform.Find($"MarketSlot_{s}");
                if (slot != null) slot.localPosition = new Vector3(balancedSlotX[s], 0.98f, 0.05f);
                Transform coaster = traderObj.transform.Find($"DisplayCoaster_{s}");
                if (coaster != null) coaster.localPosition = new Vector3(balancedSlotX[s], 0.92f, 0.05f);
            }

            // 2. Build dedicated AppraisalSideCounter clearly separated between TraderStall and TrophyShowcaseStand
            Vector3 counterWorldPos = new Vector3(9.45f, 0f, 7.85f);
            Quaternion counterWorldRot = FaceCourtyardCenter(counterWorldPos, frontIsNegativeZ: true);

            GameObject counter = new GameObject("AppraisalSideCounter");
            counter.transform.position = counterWorldPos;
            counter.transform.rotation = counterWorldRot;
            counter.transform.SetParent(traderObj.transform, worldPositionStays: true);

            // Single clean hit volume named "AppraisalScaleCounterCollider" flush with tabletop so placed stones rest squarely on VelvetWeighMat
            BoxCollider scaleCollider = counter.AddComponent<BoxCollider>();
            scaleCollider.center = new Vector3(0f, 0.46f, 0f);
            scaleCollider.size = new Vector3(1.58f, 0.93f, 0.92f);

            // Stone Plinth & Timber Counter Frame
            CreatePart(PrimitiveType.Cube, "CounterPlinth", counter.transform, new Vector3(0f, 0.06f, 0f), Quaternion.identity, new Vector3(1.56f, 0.12f, 0.92f), stoneMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "CounterBody", counter.transform, new Vector3(0f, 0.48f, 0f), Quaternion.identity, new Vector3(1.36f, 0.74f, 0.72f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "CounterTop", counter.transform, new Vector3(0f, 0.88f, 0f), Quaternion.identity, new Vector3(1.52f, 0.08f, 0.86f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "GoldTrimFront", counter.transform, new Vector3(0f, 0.84f, -0.44f), Quaternion.identity, new Vector3(1.54f, 0.04f, 0.03f), brassMat, removeCollider: true);

            // Emerald Velvet Weighing Mat on Left-Front Half (matching AppraisalScaleZone center)
            CreatePart(PrimitiveType.Cube, "VelvetWeighMat", counter.transform, new Vector3(-0.30f, 0.93f, -0.10f), Quaternion.identity, new Vector3(0.68f, 0.025f, 0.52f), canopyMat, removeCollider: true);

            // Sculpted Animated Two-Pan Brass Balance Scale positioned cleanly behind the mat
            GameObject scaleRig = new GameObject("BrassBalanceScaleVisual");
            scaleRig.transform.SetParent(counter.transform, false);
            scaleRig.transform.localPosition = new Vector3(0.24f, 0.92f, 0.16f);

            CreatePart(PrimitiveType.Cylinder, "ScaleBase", scaleRig.transform, new Vector3(0f, 0.03f, 0f), Quaternion.identity, new Vector3(0.28f, 0.03f, 0.28f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "ScalePillar", scaleRig.transform, new Vector3(0f, 0.28f, 0f), Quaternion.identity, new Vector3(0.055f, 0.25f, 0.055f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Sphere, "ScaleFulcrumCap", scaleRig.transform, new Vector3(0f, 0.55f, 0f), Quaternion.identity, new Vector3(0.09f, 0.09f, 0.09f), brassMat, removeCollider: true);

            GameObject beamPivot = new GameObject("ScaleBeamPivot");
            beamPivot.transform.SetParent(scaleRig.transform, false);
            beamPivot.transform.localPosition = new Vector3(0f, 0.53f, 0f);
            CreatePart(PrimitiveType.Cube, "BeamBar", beamPivot.transform, Vector3.zero, Quaternion.identity, new Vector3(0.92f, 0.045f, 0.045f), brassMat, removeCollider: true);

            // Left Pan (weighing pan extending smoothly above VelvetWeighMat)
            GameObject leftPan = new GameObject("ScaleLeftPan");
            leftPan.transform.SetParent(beamPivot.transform, false);
            leftPan.transform.localPosition = new Vector3(-0.44f, 0f, 0f);
            CreatePart(PrimitiveType.Cylinder, "Rod_L1", leftPan.transform, new Vector3(0f, -0.18f, 0.11f), Quaternion.Euler(20f, 0f, 0f), new Vector3(0.016f, 0.19f, 0.016f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "Rod_L2", leftPan.transform, new Vector3(0f, -0.18f, -0.11f), Quaternion.Euler(-20f, 0f, 0f), new Vector3(0.016f, 0.19f, 0.016f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "PanDish_L", leftPan.transform, new Vector3(0f, -0.35f, 0f), Quaternion.identity, new Vector3(0.36f, 0.025f, 0.36f), brassMat, removeCollider: true);

            // Right Pan (counterweight brass pan with calibration weights)
            GameObject rightPan = new GameObject("ScaleRightPan");
            rightPan.transform.SetParent(beamPivot.transform, false);
            rightPan.transform.localPosition = new Vector3(0.44f, 0f, 0f);
            CreatePart(PrimitiveType.Cylinder, "Rod_R1", rightPan.transform, new Vector3(0f, -0.18f, 0.10f), Quaternion.Euler(18f, 0f, 0f), new Vector3(0.016f, 0.19f, 0.016f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "Rod_R2", rightPan.transform, new Vector3(0f, -0.18f, -0.10f), Quaternion.Euler(-18f, 0f, 0f), new Vector3(0.016f, 0.19f, 0.016f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "PanDish_R", rightPan.transform, new Vector3(0f, -0.35f, 0f), Quaternion.identity, new Vector3(0.32f, 0.025f, 0.32f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "CounterWeight_A", rightPan.transform, new Vector3(-0.04f, -0.30f, 0.02f), Quaternion.identity, new Vector3(0.09f, 0.05f, 0.09f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "CounterWeight_B", rightPan.transform, new Vector3(0.06f, -0.31f, -0.04f), Quaternion.identity, new Vector3(0.07f, 0.04f, 0.07f), brassMat, removeCollider: true);

            // Soft Desk Lantern illuminating the Appraisal Tray
            CreatePart(PrimitiveType.Cube, "ScaleLampPost", counter.transform, new Vector3(0.60f, 1.12f, 0.26f), Quaternion.identity, new Vector3(0.06f, 0.42f, 0.06f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "ScaleLampShade", counter.transform, new Vector3(0.56f, 1.32f, 0.20f), Quaternion.identity, new Vector3(0.16f, 0.18f, 0.16f), lanternMat, removeCollider: true);
            GameObject deskLightObj = new GameObject("ScaleDeskLight");
            deskLightObj.transform.SetParent(counter.transform, false);
            deskLightObj.transform.localPosition = new Vector3(0.45f, 1.24f, 0.14f);
            Light deskLight = deskLightObj.AddComponent<Light>();
            deskLight.type = LightType.Point;
            deskLight.color = new Color(1.0f, 0.82f, 0.48f);
            deskLight.intensity = 2.0f;
            deskLight.range = 4.2f;
            deskLight.shadows = LightShadows.None;

            // Dedicated Scale Zone Anchor wired into JadeTraderNPC
            GameObject scaleZoneObj = new GameObject("AppraisalScaleZone");
            scaleZoneObj.transform.SetParent(counter.transform, false);
            scaleZoneObj.transform.localPosition = new Vector3(-0.30f, 0.95f, -0.10f);

            JadeTraderNPC traderNpc = traderObj.GetComponent<JadeTraderNPC>();
            if (traderNpc != null)
            {
                SerializedObject so = new SerializedObject(traderNpc);
                so.FindProperty("scaleZone").objectReferenceValue = scaleZoneObj.transform;
                so.FindProperty("scaleCheckRadius").floatValue = 0.85f;
                so.FindProperty("scaleBeamPivot").objectReferenceValue = beamPivot.transform;
                so.FindProperty("scaleLeftPan").objectReferenceValue = leftPan.transform;
                so.FindProperty("scaleRightPan").objectReferenceValue = rightPan.transform;
                so.ApplyModifiedProperties();
            }
        }

        // =========================================================================
        // BIOME 1 MICRO-DRESSING (COURTYARD HUB)
        // =========================================================================

        private static void BuildZone1CourtyardDressing(
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material canopyMat,
            Material roofMat,
            Material flagstoneMat,
            Material lanternMat,
            Material stoneMat)
        {
            const string groupName = "BiomeDressing_Zone1_Courtyard";
            GameObject old = GameObject.Find(groupName);
            if (old != null) Object.DestroyImmediate(old);

            GameObject root = new GameObject(groupName);

            // Low Flagstone Pads grounding major market & craft hubs aligned to each station's yaw
            AddFlagstonePad(root.transform, "FlagPad_TraderStall", new Vector3(11.6f, 0.008f, 5.2f), 65.85f, 3.6f, 3.2f, flagstoneMat);
            AddFlagstonePad(root.transform, "FlagPad_AppraisalCounter", new Vector3(9.45f, 0.008f, 7.85f), 50.3f, 2.1f, 1.5f, flagstoneMat);
            AddFlagstonePad(root.transform, "FlagPad_TrophyStand", new Vector3(7.4f, 0.008f, 10.1f), 36.2f, 3.4f, 2.2f, flagstoneMat);
            AddFlagstonePad(root.transform, "FlagPad_Curiosities", new Vector3(4.2f, 0.008f, 12.6f), 18.4f, 3.4f, 2.2f, flagstoneMat);
            AddFlagstonePad(root.transform, "FlagPad_CuttingBench", new Vector3(-9.0f, 0.008f, 10.6f), -40.3f, 4.0f, 3.2f, flagstoneMat);

            GameObject carpet = GameObject.Find("Carpet_01");
            if (carpet != null)
            {
                Vector3 cp = carpet.transform.position;
                carpet.transform.position = new Vector3(cp.x, 0.032f, cp.z);
            }

            // High Timber Lantern Arch framing East Market Plaza flanks (clear of fences, counters & walkways)
            BuildHangingLanternGarland(root.transform, "MarketPlazaGarland", new Vector3(12.2f, 0f, 2.4f), new Vector3(6.4f, 0f, 11.4f), 3.75f, darkWoodMat, brassMat, lanternMat, flagCrimsonMat: roofMat, canopyMat: canopyMat);

            // Tea-time stool & Jade Teapot between Campfire benches inside central lawn
            GameObject teaSet = new GameObject("CourtyardTeaSet");
            teaSet.transform.SetParent(root.transform, false);
            teaSet.transform.position = new Vector3(-1.35f, 0f, 3.45f);
            CreatePart(PrimitiveType.Cylinder, "TeaTable", teaSet.transform, new Vector3(0f, 0.24f, 0f), Quaternion.identity, new Vector3(0.56f, 0.46f, 0.56f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Sphere, "JadeTeapot", teaSet.transform, new Vector3(-0.04f, 0.54f, 0.03f), Quaternion.identity, new Vector3(0.20f, 0.16f, 0.20f), canopyMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "TeaSpout", teaSet.transform, new Vector3(0.08f, 0.56f, 0.03f), Quaternion.Euler(0f, 0f, -55f), new Vector3(0.04f, 0.08f, 0.04f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "TeaCup_A", teaSet.transform, new Vector3(0.14f, 0.50f, -0.10f), Quaternion.identity, new Vector3(0.08f, 0.05f, 0.08f), stoneMat, removeCollider: true);

            // Stacked Merchant Cargo Crates tucked behind Upgrade Bench & Curiosities Stall (clear of paths)
            BuildCargoStack(root.transform, "CargoBehindCuriosities", new Vector3(4.8f, 0f, 14.3f), 18f, woodMat, darkWoodMat, brassMat);
            BuildCargoStack(root.transform, "CargoBehindUpgradeBench", new Vector3(13.2f, 0f, -4.9f), 111f, woodMat, darkWoodMat, brassMat);
        }

        // =========================================================================
        // BIOME 2 MICRO-DRESSING (HPAKANT RIVERBED ARCHIPELAGO)
        // =========================================================================

        private static void BuildZone2RiverbedDressing(
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material reedMat,
            Material stoneMat,
            Material caneMat,
            Material lanternMat)
        {
            const string groupName = "BiomeDressing_Zone2_Riverbed";
            GameObject old = GameObject.Find(groupName);
            if (old != null) Object.DestroyImmediate(old);

            GameObject root = new GameObject(groupName);

            // Riverside Reed Clusters along the wet shoreline margins clear of all bridges & footpaths
            Vector3[] reedSpots =
            {
                new Vector3(-26.4f, -0.25f, -6.2f), new Vector3(-33.8f, -0.25f, -9.2f),
                new Vector3(-35.4f, -0.25f, 8.8f),  new Vector3(-43.6f, -0.25f, 8.8f),
                new Vector3(-44.8f, -0.25f, -9.8f), new Vector3(-50.8f, -0.25f, -3.8f)
            };
            for (int i = 0; i < reedSpots.Length; i++)
            {
                GameObject clump = new GameObject($"RiversideReeds_{i}");
                clump.transform.SetParent(root.transform, false);
                clump.transform.position = reedSpots[i];
                for (int r = 0; r < 5; r++)
                {
                    float rx = (r - 2) * 0.18f;
                    float rz = ((r % 2) - 0.5f) * 0.22f;
                    float h = 0.85f + (r % 3) * 0.32f;
                    CreatePart(PrimitiveType.Cylinder, $"Reed_{r}", clump.transform, new Vector3(rx, h * 0.5f, rz), Quaternion.Euler((r - 2) * 5f, r * 32f, 4f), new Vector3(0.055f, h * 0.5f, 0.055f), reedMat, removeCollider: true);
                    if (r % 2 == 0)
                    {
                        CreatePart(PrimitiveType.Capsule, $"Cattail_{r}", clump.transform, new Vector3(rx, h + 0.06f, rz), Quaternion.identity, new Vector3(0.08f, 0.12f, 0.08f), caneMat, removeCollider: true);
                    }
                }
            }

            // Wooden Mooring Bollards & River Cargo tucked on dry corners clear of all bridges
            Vector3[] bollards =
            {
                new Vector3(-29.5f, 0.14f, 1.15f),
                new Vector3(-32.8f, 0.15f, -7.8f),
                new Vector3(-36.2f, 0.15f, 7.8f)
            };
            for (int b = 0; b < bollards.Length; b++)
            {
                GameObject post = new GameObject($"MooringBollard_{b}");
                post.transform.SetParent(root.transform, false);
                post.transform.position = bollards[b];
                CreatePart(PrimitiveType.Cylinder, "Post", post.transform, new Vector3(0f, 0.36f, 0f), Quaternion.identity, new Vector3(0.22f, 0.36f, 0.22f), darkWoodMat, removeCollider: false);
                CreatePart(PrimitiveType.Cylinder, "RopeCoil", post.transform, new Vector3(0f, 0.42f, 0f), Quaternion.identity, new Vector3(0.28f, 0.08f, 0.28f), brassMat, removeCollider: true);
                CreatePart(PrimitiveType.Cube, "DockCrate", post.transform, new Vector3(0.48f, 0.22f, 0.25f), Quaternion.Euler(0f, 22f * b, 0f), new Vector3(0.46f, 0.42f, 0.46f), woodMat, removeCollider: false);
                CreatePart(PrimitiveType.Cube, "PierLantern", post.transform, new Vector3(0f, 0.80f, 0f), Quaternion.identity, new Vector3(0.16f, 0.18f, 0.16f), lanternMat, removeCollider: true);
            }
        }

        // =========================================================================
        // BIOME 3 MICRO-DRESSING (SNOWY HIGHLAND PEAKS)
        // =========================================================================

        private static void BuildZone3SnowyPeaksDressing(
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material stoneMat,
            Material snowMat,
            Material flagCrimsonMat,
            Material flagTealMat,
            Material canopyMat)
        {
            const string groupName = "BiomeDressing_Zone3_SnowyPeaks";
            GameObject old = GameObject.Find(groupName);
            if (old != null) Object.DestroyImmediate(old);

            GameObject root = new GameObject(groupName);

            Vector3[] peaks =
            {
                new Vector3(-8.5f, 3.6f, 34.5f),
                new Vector3(8.5f, 4.4f, 40.5f),
                new Vector3(-1.0f, 5.2f, 50.0f)
            };

            Vector3[] cairnOffsets =
            {
                new Vector3(-1.4f, 0.16f, -3.1f),
                new Vector3(1.8f, 0.16f, 2.8f),
                new Vector3(2.8f, 0.16f, 2.0f)
            };
            Vector3[] flagPoleAOffsets =
            {
                new Vector3(-3.0f, 0.16f, 2.2f),
                new Vector3(0.8f, 0.16f, 3.4f),
                new Vector3(-2.2f, 0.16f, 2.8f)
            };
            Vector3[] flagPoleBOffsets =
            {
                new Vector3(1.2f, 0.16f, 3.4f),
                new Vector3(3.4f, 0.16f, 0.4f),
                new Vector3(2.2f, 0.16f, 2.8f)
            };

            for (int p = 0; p < peaks.Length; p++)
            {
                // 3-Tier Stacked Alpine Stone Cairn near safe peak rim (clear of bridges & boulders)
                GameObject cairn = new GameObject($"AlpineCairn_{p}");
                cairn.transform.SetParent(root.transform, false);
                cairn.transform.position = peaks[p] + cairnOffsets[p];
                CreatePart(PrimitiveType.Cylinder, "Tier1", cairn.transform, new Vector3(0f, 0.14f, 0f), Quaternion.identity, new Vector3(0.68f, 0.14f, 0.64f), stoneMat, removeCollider: false);
                CreatePart(PrimitiveType.Cylinder, "Tier2", cairn.transform, new Vector3(0.02f, 0.36f, -0.01f), Quaternion.identity, new Vector3(0.46f, 0.11f, 0.44f), stoneMat, removeCollider: true);
                CreatePart(PrimitiveType.Cylinder, "Tier3", cairn.transform, new Vector3(-0.01f, 0.54f, 0.01f), Quaternion.identity, new Vector3(0.28f, 0.09f, 0.28f), stoneMat, removeCollider: true);
                CreatePart(PrimitiveType.Sphere, "SnowCap", cairn.transform, new Vector3(0f, 0.65f, 0f), Quaternion.identity, new Vector3(0.22f, 0.08f, 0.22f), snowMat, removeCollider: true);

                // Overhead Mountain Prayer Flag Garland strung along outer rim (100% clear of all bridge crossings)
                BuildPrayerFlagSpan(root.transform, $"PrayerFlags_Peak_{p}", peaks[p] + flagPoleAOffsets[p], peaks[p] + flagPoleBOffsets[p], 2.75f, darkWoodMat, brassMat, flagCrimsonMat, flagTealMat, canopyMat, snowMat);
            }

            // Weathered Alpine Trail Signpost on Peak 1 (placed clear of SE bridge & boulders)
            GameObject sign = new GameObject("AlpineTrailSignpost");
            sign.transform.SetParent(root.transform, false);
            sign.transform.position = peaks[0] + new Vector3(-0.3f, 0.16f, -3.5f);
            sign.transform.rotation = Quaternion.Euler(0f, 22f, 0f);
            CreatePart(PrimitiveType.Cylinder, "SignPost", sign.transform, new Vector3(0f, 0.90f, 0f), Quaternion.identity, new Vector3(0.14f, 0.90f, 0.14f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "SignBlade_Summit", sign.transform, new Vector3(0.26f, 1.56f, 0f), Quaternion.Euler(0f, 0f, -5f), new Vector3(0.84f, 0.20f, 0.06f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "SignBlade_Spire", sign.transform, new Vector3(-0.22f, 1.24f, 0f), Quaternion.Euler(0f, 0f, 6f), new Vector3(0.76f, 0.18f, 0.06f), brassMat, removeCollider: true);
        }

        // =========================================================================
        // BIOME 4 MICRO-DRESSING (SUBTERRANEAN OLD MINE LAO KENG)
        // =========================================================================

        private static void BuildZone4OldMineDressing(
            Material woodMat,
            Material darkWoodMat,
            Material metalMat,
            Material brassMat,
            Material seamMat,
            Material stoneMat,
            Material hardhatMat)
        {
            const string groupName = "BiomeDressing_Zone4_OldMine";
            GameObject old = GameObject.Find(groupName);
            if (old != null) Object.DestroyImmediate(old);

            GameObject root = new GameObject(groupName);

            // Wooden Mine Gallery Warning Signposts positioned clear of walls and angled toward incoming miners
            Vector3[] signSpots =
            {
                new Vector3(24.0f, 0f, 2.85f),
                new Vector3(24.0f, 0f, -2.85f),
                new Vector3(42.2f, 0f, -3.6f)
            };
            float[] signYaws = { 72f, 108f, 115f };
            for (int i = 0; i < signSpots.Length; i++)
            {
                GameObject sign = new GameObject($"MineWarningSign_{i}");
                sign.transform.SetParent(root.transform, false);
                sign.transform.position = signSpots[i];
                sign.transform.rotation = Quaternion.Euler(0f, signYaws[i], 0f);
                CreatePart(PrimitiveType.Cube, "Post", sign.transform, new Vector3(0f, 0.72f, 0f), Quaternion.identity, new Vector3(0.11f, 1.44f, 0.11f), darkWoodMat, removeCollider: false);
                CreatePart(PrimitiveType.Cube, "Placard", sign.transform, new Vector3(0f, 1.25f, -0.07f), Quaternion.Euler(6f, 0f, 0f), new Vector3(0.68f, 0.36f, 0.05f), woodMat, removeCollider: true);
                CreatePart(PrimitiveType.Cube, "WarningTrim", sign.transform, new Vector3(0f, 1.25f, -0.10f), Quaternion.identity, new Vector3(0.54f, 0.06f, 0.02f), hardhatMat, removeCollider: true);
            }

            // Wooden Ore Wheelbarrow beside LaoKeng_Outcrop_1
            GameObject barrow = new GameObject("MineOreWheelbarrow");
            barrow.transform.SetParent(root.transform, false);
            barrow.transform.position = new Vector3(31.2f, 0f, -5.6f);
            barrow.transform.rotation = Quaternion.Euler(0f, 65f, 0f);
            CreatePart(PrimitiveType.Cube, "Hopper", barrow.transform, new Vector3(0f, 0.46f, 0f), Quaternion.Euler(-8f, 0f, 0f), new Vector3(0.72f, 0.36f, 0.96f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cylinder, "FrontWheel", barrow.transform, new Vector3(0f, 0.24f, 0.58f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.46f, 0.10f, 0.46f), metalMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Handle_L", barrow.transform, new Vector3(-0.28f, 0.46f, -0.68f), Quaternion.Euler(-10f, 0f, 0f), new Vector3(0.07f, 0.07f, 0.66f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Handle_R", barrow.transform, new Vector3(0.28f, 0.46f, -0.68f), Quaternion.Euler(-10f, 0f, 0f), new Vector3(0.07f, 0.07f, 0.66f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "JadeOreChunk", barrow.transform, new Vector3(0f, 0.66f, 0.05f), Quaternion.Euler(14f, 30f, 18f), new Vector3(0.36f, 0.28f, 0.38f), seamMat, removeCollider: true);

            // Stacked Spare Timber Beams & Coiled Winch Spools tucked against cavern North & South walls
            BuildCargoStack(root.transform, "MineTimberReserve_N", new Vector3(31.0f, 0f, 7.6f), 0f, woodMat, darkWoodMat, brassMat);
            GameObject spool = new GameObject("MineCableSpool_S");
            spool.transform.SetParent(root.transform, false);
            spool.transform.position = new Vector3(39.0f, 0.45f, -7.6f);
            CreatePart(PrimitiveType.Cylinder, "Flange_A", spool.transform, new Vector3(0f, 0f, 0.28f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.90f, 0.06f, 0.90f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cylinder, "Flange_B", spool.transform, new Vector3(0f, 0f, -0.28f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.90f, 0.06f, 0.90f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "CableCore", spool.transform, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(0.62f, 0.26f, 0.62f), metalMat, removeCollider: true);

            // Glistening Floor Stalagmites & Ceiling Emerald Stalactites framing the Deep Imperial Chamber
            Vector3[] formationSpots =
            {
                new Vector3(42.0f, 0f, 6.2f), new Vector3(45.5f, 0f, 5.4f),
                new Vector3(45.6f, 0f, -5.2f), new Vector3(26.2f, 0f, 6.5f)
            };
            for (int i = 0; i < formationSpots.Length; i++)
            {
                Vector3 p = formationSpots[i];
                CreatePart(PrimitiveType.Cylinder, $"Stalagmite_{i}", root.transform, p + new Vector3(0f, 0.42f, 0f), Quaternion.Euler(4f * (i % 2), i * 35f, -3f), new Vector3(0.32f, 0.45f, 0.32f), seamMat, removeCollider: false);
                CreatePart(PrimitiveType.Cylinder, $"Stalactite_{i}", root.transform, new Vector3(p.x, 3.85f, p.z), Quaternion.Euler(0f, i * 40f, 6f), new Vector3(0.24f, 0.40f, 0.24f), stoneMat, removeCollider: true);
            }
        }

        // =========================================================================
        // SHARED DRESSING HELPERS
        // =========================================================================

        private static void AddFlagstonePad(Transform parent, string name, Vector3 pos, float yawDeg, float width, float depth, Material mat)
        {
            CreatePart(PrimitiveType.Cube, name, parent, pos, Quaternion.Euler(0f, yawDeg, 0f), new Vector3(width, 0.03f, depth), mat, removeCollider: true);
        }

        private static void BuildCargoStack(Transform parent, string name, Vector3 pos, float yawDeg, Material woodMat, Material darkWoodMat, Material brassMat)
        {
            GameObject stack = new GameObject(name);
            stack.transform.SetParent(parent, false);
            stack.transform.position = pos;
            stack.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            CreatePart(PrimitiveType.Cube, "Crate_Base", stack.transform, new Vector3(-0.32f, 0.32f, 0f), Quaternion.identity, new Vector3(0.64f, 0.64f, 0.64f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Crate_Top", stack.transform, new Vector3(-0.28f, 0.86f, 0.04f), Quaternion.Euler(0f, 18f, 0f), new Vector3(0.44f, 0.44f, 0.44f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cylinder, "SupplyKeg", stack.transform, new Vector3(0.38f, 0.36f, -0.08f), Quaternion.identity, new Vector3(0.52f, 0.36f, 0.52f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cylinder, "KegBand", stack.transform, new Vector3(0.38f, 0.48f, -0.08f), Quaternion.identity, new Vector3(0.54f, 0.03f, 0.54f), brassMat, removeCollider: true);
        }

        private static void BuildHangingLanternGarland(
            Transform parent,
            string name,
            Vector3 startPos,
            Vector3 endPos,
            float heightY,
            Material darkWoodMat,
            Material brassMat,
            Material lanternMat,
            Material flagCrimsonMat,
            Material canopyMat)
        {
            GameObject garland = new GameObject(name);
            garland.transform.SetParent(parent, false);

            CreatePart(PrimitiveType.Cube, "Pole_A", garland.transform, startPos + Vector3.up * (heightY * 0.5f), Quaternion.identity, new Vector3(0.16f, heightY, 0.16f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Pole_B", garland.transform, endPos + Vector3.up * (heightY * 0.5f), Quaternion.identity, new Vector3(0.16f, heightY, 0.16f), darkWoodMat, removeCollider: false);

            Vector3 topA = startPos + Vector3.up * (heightY - 0.12f);
            Vector3 topB = endPos + Vector3.up * (heightY - 0.12f);
            Vector3 mid = (topA + topB) * 0.5f;
            float span = Vector3.Distance(topA, topB);
            Quaternion rot = Quaternion.LookRotation((topB - topA).normalized, Vector3.up);
            CreatePart(PrimitiveType.Cube, "RopeSpan", garland.transform, mid, rot, new Vector3(0.05f, 0.05f, span), brassMat, removeCollider: true);

            for (int i = 0; i < 5; i++)
            {
                float t = (i + 1) / 6f;
                Vector3 pt = Vector3.Lerp(topA, topB, t);
                if (i % 2 == 1)
                {
                    CreatePart(PrimitiveType.Cube, $"GarlandLantern_{i}", garland.transform, pt - Vector3.up * 0.22f, Quaternion.identity, new Vector3(0.20f, 0.26f, 0.20f), lanternMat, removeCollider: true);
                }
                else
                {
                    CreatePart(PrimitiveType.Cube, $"GarlandPennant_{i}", garland.transform, pt - Vector3.up * 0.16f, rot, new Vector3(0.04f, 0.26f, 0.22f), i == 2 ? flagCrimsonMat : canopyMat, removeCollider: true);
                }
            }
        }

        private static void BuildPrayerFlagSpan(
            Transform parent,
            string name,
            Vector3 poleAPos,
            Vector3 poleBPos,
            float heightOffset,
            Material darkWoodMat,
            Material brassMat,
            Material colorA,
            Material colorB,
            Material colorC,
            Material colorD)
        {
            GameObject span = new GameObject(name);
            span.transform.SetParent(parent, false);

            CreatePart(PrimitiveType.Cylinder, "FlagPole_A", span.transform, poleAPos + Vector3.up * (heightOffset * 0.5f), Quaternion.identity, new Vector3(0.11f, heightOffset * 0.5f, 0.11f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cylinder, "FlagPole_B", span.transform, poleBPos + Vector3.up * (heightOffset * 0.5f), Quaternion.identity, new Vector3(0.11f, heightOffset * 0.5f, 0.11f), darkWoodMat, removeCollider: false);

            Vector3 topA = poleAPos + Vector3.up * (heightOffset - 0.1f);
            Vector3 topB = poleBPos + Vector3.up * (heightOffset - 0.1f);

            // Segmented catenary rope so every pennant clips cleanly directly onto the sagging cord
            const int ropeSegs = 7;
            Vector3 prevPt = topA;
            for (int r = 1; r <= ropeSegs; r++)
            {
                float t = r / (float)ropeSegs;
                float sag = -Mathf.Sin(t * Mathf.PI) * 0.22f;
                Vector3 nextPt = Vector3.Lerp(topA, topB, t) + Vector3.up * sag;
                Vector3 segVec = nextPt - prevPt;
                Quaternion segRot = Quaternion.LookRotation(segVec.normalized, Vector3.up);
                CreatePart(PrimitiveType.Cube, $"StringSeg_{r}", span.transform, (prevPt + nextPt) * 0.5f, segRot, new Vector3(0.032f, 0.032f, segVec.magnitude + 0.02f), brassMat, removeCollider: true);
                prevPt = nextPt;
            }

            Quaternion spanRot = Quaternion.LookRotation((topB - topA).normalized, Vector3.up);
            Material[] palette = { colorA, colorB, colorC, colorD };
            for (int f = 0; f < 6; f++)
            {
                float t = (f + 1) / 7f;
                float sag = -Mathf.Sin(t * Mathf.PI) * 0.22f;
                Vector3 ropePt = Vector3.Lerp(topA, topB, t) + Vector3.up * sag;
                CreatePart(PrimitiveType.Cube, $"PrayerPennant_{f}", span.transform, ropePt - Vector3.up * 0.13f, spanRot * Quaternion.Euler(0f, 0f, (f % 2 == 0 ? 5f : -5f)), new Vector3(0.03f, 0.26f, 0.20f), palette[f % palette.Length], removeCollider: true);
            }
        }

        private static Quaternion FaceCourtyardCenter(Vector3 pos, bool frontIsNegativeZ)
        {
            Vector3 outward = new Vector3(pos.x, 0f, pos.z);
            if (outward.sqrMagnitude < 0.01f) outward = Vector3.forward;
            outward.Normalize();
            return Quaternion.LookRotation(frontIsNegativeZ ? outward : -outward, Vector3.up);
        }

        private static GameObject CreatePart(
            PrimitiveType type,
            string name,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 localScale,
            Material mat,
            bool removeCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            if (removeCollider && go.TryGetComponent<Collider>(out var col))
            {
                Object.DestroyImmediate(col);
            }
            if (mat != null && go.TryGetComponent<Renderer>(out var r))
            {
                r.sharedMaterial = mat;
            }
            return go;
        }

        private static Material LoadMaterial(string path, Color fallbackColor, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            return EnsureUrpLitMaterial(path, fallbackColor, smoothness, metallic);
        }

        private static Material EnsureUrpLitMaterial(string path, Color color, float smoothness, float metallic, Color? emission = null)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(lit);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
#endif
