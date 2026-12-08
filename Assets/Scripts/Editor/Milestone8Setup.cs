#if UNITY_EDITOR
using System.Collections.Generic;
using SeekingForJade.Economy;
using SeekingForJade.Environment;
using SeekingForJade.Jade;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SeekingForJade.Editor
{
    /// <summary>
    /// Milestone 8 World & Biome Architect:
    /// - Zone 1 (Central Jade Valley): Unobstructed 6.2m Ring Road & 4 radial spokes around central campfire island;
    ///   Craft Hub grouped along North-West arc, Master Chen + Trophy Showcase + Upgrade Bench + Quest Board + Paid Bell ($400) on East Plaza,
    ///   VIP Auction standalone South, 3 Starter Quarries South-West, all encircled by steep impassable mountain walls.
    /// - Zone 2 (Hpakant Riverbed Archipelago): Collapsed bridge barrier (BrokenBridge) -> 3 islands joined by footbridges, lily pads, lotuses & hanging vines.
    /// - Zone 3 (Snowy Highland Peaks): Rockslide barrier -> 3 elevated snow-dusted peaks joined by suspension bridges over a deep chasm.
    /// - Zone 4 (Subterranean Old Mine Lao Keng): Flooded & boarded tunnel -> 100% enclosed cavern inside the mountain with rails, minecarts, lanterns, pickaxes & hardhats.
    /// </summary>
    public static class Milestone8Setup
    {
        [MenuItem("SeekingForJade/Setup Milestone 8 (Expanded Valley, Trophies & Day-Night)")]
        public static void SetupMilestone8AndAudio()
        {
            SetupMilestone8();
            AudioAssetGenerator.GenerateAndWireAllAudio();

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("<color=green><b>[SeekingForJade]</b></color> Milestone 8 Impassable Mountain Valley, Clear Ring Courtyard & 4 Stylized Biomes configured!");
        }

        public static void SetupMilestone8()
        {
            Material woodMat = LoadMaterial("Assets/Materials/M_Stylized_Wood.mat", new Color(0.42f, 0.28f, 0.18f), 0.22f, 0f);
            Material darkWoodMat = LoadMaterial("Assets/Materials/M_Dark_Floor.mat", new Color(0.27f, 0.18f, 0.13f), 0.20f, 0f);
            Material metalMat = LoadMaterial("Assets/Materials/M_Stylized_Metal.mat", new Color(0.28f, 0.30f, 0.32f), 0.58f, 0.78f);
            Material brassMat = LoadMaterial("Assets/Materials/M_Stylized_Gold.mat", new Color(0.55f, 0.46f, 0.04f), 0.58f, 0.55f);
            Material canopyMat = LoadMaterial("Assets/Materials/M_Stylized_EmeraldCanopy.mat", new Color(0.10f, 0.29f, 0.21f), 0.26f, 0f);
            Material roofMat = LoadMaterial("Assets/Materials/M_Stylized_Roof.mat", new Color(0.52f, 0.26f, 0.16f), 0.20f, 0f);
            Material lanternMat = EnsureUrpLitMaterial("Assets/Materials/M_Stylized_Lantern.mat", new Color(0.76f, 0.58f, 0.24f), 0.35f, 0.10f, new Color(0.02f, 0.015f, 0.005f));
            lanternMat.EnableKeyword("_EMISSION");
            lanternMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            Material mineLanternMat = EnsureUrpLitMaterial("Assets/Materials/M_MineLantern.mat", new Color(0.76f, 0.58f, 0.24f), 0.35f, 0.10f, new Color(1.35f, 0.85f, 0.30f));
            Material grassMat = LoadMaterial("Assets/Materials/M_Stylized_Grass.mat", new Color(0.32f, 0.54f, 0.28f), 0.14f, 0f);
            Material dirtMat = LoadMaterial("Assets/Materials/M_Stylized_DirtPath.mat", new Color(0.55f, 0.44f, 0.32f), 0.12f, 0f);

            Material stoneMat = EnsureUrpLitMaterial("Assets/Materials/M_ValleyStone.mat", new Color(0.38f, 0.39f, 0.41f), 0.18f, 0f);
            Material riverWaterMat = EnsureTransparentWaterMaterial("Assets/Materials/M_RiverWater.mat", new Color(0.14f, 0.54f, 0.58f, 0.80f));
            Material floodWaterMat = EnsureTransparentWaterMaterial("Assets/Materials/M_FloodWaterDark.mat", new Color(0.08f, 0.20f, 0.24f, 0.86f));
            Material laoKengSeamMat = EnsureUrpLitMaterial("Assets/Materials/M_LaoKengSeam.mat", new Color(0.14f, 0.56f, 0.36f), 0.65f, 0.05f, new Color(0.05f, 0.28f, 0.16f));
            Material snowMat = EnsureUrpLitMaterial("Assets/Materials/M_AlpineSnow.mat", new Color(0.73f, 0.78f, 0.82f), 0.18f, 0f);
            Material pineFoliageMat = EnsureUrpLitMaterial("Assets/Materials/M_PineFoliage.mat", new Color(0.14f, 0.36f, 0.20f), 0.16f, 0f);
            Material lilyPadMat = EnsureUrpLitMaterial("Assets/Materials/M_LilyPad.mat", new Color(0.18f, 0.46f, 0.22f), 0.22f, 0f);
            Material lotusPetalMat = EnsureUrpLitMaterial("Assets/Materials/M_LotusPetal.mat", new Color(0.78f, 0.54f, 0.62f), 0.25f, 0f);
            Material vineMat = EnsureUrpLitMaterial("Assets/Materials/M_JungleVine.mat", new Color(0.14f, 0.38f, 0.16f), 0.18f, 0f);
            Material mineRockMat = EnsureUrpLitMaterial("Assets/Materials/M_MineRockDark.mat", new Color(0.19f, 0.20f, 0.22f), 0.15f, 0f);
            Material hardhatMat = EnsureUrpLitMaterial("Assets/Materials/M_HardhatYellow.mat", new Color(0.78f, 0.62f, 0.14f), 0.48f, 0.05f);

            RockData riverData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/HpakantRiverBoulder.asset");
            RockData whiteSaltData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/WhiteSaltBoulder.asset");
            RockData mountainData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/MountainQuarryBoulder.asset");
            RockData oldMineData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/OldMineLaoKengBoulder.asset");
            RockData moShaData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/MoShaBlackBoulder.asset");

            EnsureCharacterControllerClimbSettings();
            RebuildExpandedTerrainAndPaths(grassMat, dirtMat);
            RepositionUnobstructedCourtyard(woodMat, stoneMat);
            SetupStarterQuarryNodes(dirtMat, metalMat, lanternMat, riverData, whiteSaltData);

            // TrophyShowcaseStand placed beside Master Chen's TraderStall & dedicated AppraisalSideCounter on East Plaza
            Vector3 trophyPos = new Vector3(7.4f, 0f, 10.1f);
            BuildTrophyShowcaseStand(
                trophyPos,
                FaceCourtyardCenter(trophyPos, frontIsNegativeZ: true),
                darkWoodMat,
                brassMat,
                canopyMat,
                lanternMat
            );

            // Paid Courtyard Time Bell ($400) beside Quest Board
            Vector3 bellPos = new Vector3(6.4f, 0f, -10.8f);
            BuildTimeBellStation(
                bellPos,
                FaceCourtyardCenter(bellPos, frontIsNegativeZ: true),
                woodMat,
                darkWoodMat,
                roofMat,
                brassMat,
                lanternMat
            );

            EnsureWorldNetworkManagers();

            BuildRiverbedZone(woodMat, darkWoodMat, brassMat, lanternMat, dirtMat, stoneMat, riverWaterMat, lilyPadMat, lotusPetalMat, vineMat, pineFoliageMat, riverData);
            BuildMountainQuarryZone(woodMat, darkWoodMat, brassMat, lanternMat, stoneMat, snowMat, pineFoliageMat, mountainData);
            BuildLaoKengZone(woodMat, darkWoodMat, metalMat, brassMat, mineLanternMat, mineRockMat, grassMat, floodWaterMat, laoKengSeamMat, hardhatMat, oldMineData, moShaData);

            BuildCourtyardPerimeterLanterns(darkWoodMat, brassMat, lanternMat);
            RebuildCourtyardFoliageAndMountains(woodMat, pineFoliageMat, stoneMat, grassMat);
        }

        private static Quaternion FaceCourtyardCenter(Vector3 pos, bool frontIsNegativeZ)
        {
            Vector3 outward = new Vector3(pos.x, 0f, pos.z);
            if (outward.sqrMagnitude < 0.01f) outward = Vector3.forward;
            outward.Normalize();
            return Quaternion.LookRotation(frontIsNegativeZ ? outward : -outward, Vector3.up);
        }

        private static void EnsureCharacterControllerClimbSettings()
        {
            const string playerPath = "Assets/Player.prefab";
            GameObject playerRoot = PrefabUtility.LoadPrefabContents(playerPath);
            if (playerRoot == null) return;

            if (playerRoot.TryGetComponent<CharacterController>(out var cc))
            {
                cc.slopeLimit = 50f;
                cc.stepOffset = 0.42f;
            }

            PrefabUtility.SaveAsPrefabAsset(playerRoot, playerPath);
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        private static void RebuildExpandedTerrainAndPaths(Material grassMat, Material dirtMat)
        {
            const string terrainAssetPath = "Assets/Settings/ExpandedValleyTerrain.asset";
            Mesh terrainMesh = LowPolyMeshGenerator.GenerateExpandedValleyTerrain(90, 1.6f);

            Mesh existingAsset = AssetDatabase.LoadAssetAtPath<Mesh>(terrainAssetPath);
            if (existingAsset != null)
            {
                existingAsset.Clear();
                EditorUtility.CopySerialized(terrainMesh, existingAsset);
                terrainMesh = existingAsset;
                EditorUtility.SetDirty(terrainMesh);
            }
            else
            {
                AssetDatabase.CreateAsset(terrainMesh, terrainAssetPath);
            }

            GameObject terrainGo = GameObject.Find("FacetedTerrain");
            if (terrainGo == null) terrainGo = new GameObject("FacetedTerrain");
            terrainGo.transform.position = Vector3.zero;
            terrainGo.transform.rotation = Quaternion.identity;

            MeshFilter mf = terrainGo.GetComponent<MeshFilter>() ?? terrainGo.AddComponent<MeshFilter>();
            MeshRenderer mr = terrainGo.GetComponent<MeshRenderer>() ?? terrainGo.AddComponent<MeshRenderer>();
            MeshCollider mc = terrainGo.GetComponent<MeshCollider>() ?? terrainGo.AddComponent<MeshCollider>();
            mf.sharedMesh = terrainMesh;
            mr.sharedMaterial = grassMat;
            mc.sharedMesh = null;
            mc.sharedMesh = terrainMesh;

            // Unobstructed Courtyard Ring Road (r=6.2m) + 4 clear radial spokes + branch paths
            GameObject oldPaths = GameObject.Find("DirtPaths");
            if (oldPaths != null) Object.DestroyImmediate(oldPaths);

            GameObject pathsRoot = new GameObject("DirtPaths");

            // Circular ring road around the center welcome plaza & hearth island
            const int ringSegments = 16;
            const float ringRadius = 6.2f;
            Vector3[] ringPts = new Vector3[ringSegments + 1];
            for (int i = 0; i <= ringSegments; i++)
            {
                float ang = (i / (float)ringSegments) * Mathf.PI * 2f;
                ringPts[i] = new Vector3(Mathf.Cos(ang) * ringRadius, 0f, Mathf.Sin(ang) * ringRadius);
            }
            AddPathSegment(pathsRoot.transform, "Path_CourtyardRing", dirtMat, 2.0f, ringPts);

            // 4 totally clear radial spokes starting at r=6.2m
            AddPathSegment(pathsRoot.transform, "Spoke_WestRiverbed", dirtMat, 1.8f, new[]
            {
                new Vector3(-6.2f, 0f, 0f),
                new Vector3(-13.0f, 0f, 0f),
                new Vector3(-19.5f, 0f, 0f)
            });

            AddPathSegment(pathsRoot.transform, "Spoke_NorthMountain", dirtMat, 1.8f, new[]
            {
                new Vector3(0f, 0f, 6.2f),
                new Vector3(0f, 0f, 18.0f),
                new Vector3(0f, 0f, 18.8f),
                new Vector3(0f, 0f, 19.6f),
                new Vector3(0f, 0f, 20.4f),
                new Vector3(0f, 0f, 21.2f),
                new Vector3(0f, 0f, 22.0f),
                new Vector3(0f, 0f, 22.8f),
                new Vector3(0f, 0f, 23.55f)
            }, 0.045f);

            AddPathSegment(pathsRoot.transform, "Spoke_EastMine", dirtMat, 1.8f, new[]
            {
                new Vector3(6.2f, 0f, 0f),
                new Vector3(13.0f, 0f, 0f),
                new Vector3(19.8f, 0f, 0f)
            });

            AddPathSegment(pathsRoot.transform, "Spoke_SouthAuction", dirtMat, 1.8f, new[]
            {
                new Vector3(0f, 0f, -6.2f),
                new Vector3(0f, 0f, -10.8f)
            });

            // Mine Rail gravel spine in Zone 4 (water-bridging Island trails removed so islands use bridges + lawns cleanly)
            AddPathSegment(pathsRoot.transform, "Path_LaoKengTunnelFloor", dirtMat, 2.2f, new[]
            {
                new Vector3(19.8f, 0f, 0f),
                new Vector3(34.0f, 0f, 0f),
                new Vector3(46.0f, 0f, 0f)
            }, 0.02f);
        }

        private static void AddPathSegment(Transform parent, string name, Material mat, float width, Vector3[] rawWaypoints, float extraY = 0.01f)
        {
            Vector3[] sampled = new Vector3[rawWaypoints.Length];
            for (int i = 0; i < rawWaypoints.Length; i++)
            {
                float h = LowPolyMeshGenerator.EvaluateExpandedValleyHeight(rawWaypoints[i].x, rawWaypoints[i].z);
                sampled[i] = new Vector3(rawWaypoints[i].x, h + extraY, rawWaypoints[i].z);
            }

            GameObject seg = new GameObject(name);
            seg.transform.SetParent(parent, false);
            MeshFilter mf = seg.AddComponent<MeshFilter>();
            MeshRenderer mr = seg.AddComponent<MeshRenderer>();
            mf.sharedMesh = LowPolyMeshGenerator.GeneratePathRibbon(sampled, width);
            mr.sharedMaterial = mat;
        }

        private static void RepositionUnobstructedCourtyard(Material woodMat, Material stoneMat)
        {
            // NW Craft & Processing Arc (all 5 machines grouped closely at r=13.2m, clear of both West & North spokes)
            Vector3 oldBenchPos = Vector3.zero;
            GameObject oldBench = GameObject.Find("CuttingWorkbench");
            if (oldBench != null) oldBenchPos = oldBench.transform.position;

            Vector3 pBuff = new Vector3(-12.8f, 0f, 4.2f);
            Vector3 pGrind = new Vector3(-11.4f, 0f, 7.6f);
            Vector3 pCut = new Vector3(-9.0f, 0f, 10.6f);
            Vector3 pDrill = new Vector3(-6.0f, 0f, 12.4f);
            Vector3 pLathe = new Vector3(-3.0f, 0f, 13.4f);

            Quaternion rCut = FaceCourtyardCenter(pCut, frontIsNegativeZ: true);

            MoveRoot("BuffingWheelStation", pBuff, FaceCourtyardCenter(pBuff, frontIsNegativeZ: true));
            MoveRoot("WindowGrindingStation", pGrind, FaceCourtyardCenter(pGrind, frontIsNegativeZ: true));
            MoveRoot("CuttingWorkbench", pCut, rCut);
            MoveRoot("WorkshopShelter", pCut, rCut);
            MoveRoot("CoreDrillingStation", pDrill, FaceCourtyardCenter(pDrill, frontIsNegativeZ: true));
            MoveRoot("CarvingLatheStation", pLathe, FaceCourtyardCenter(pLathe, frontIsNegativeZ: true));

            Vector3 benchDelta = pCut - oldBenchPos;
            if (benchDelta.sqrMagnitude > 0.01f)
            {
                Scene activeScene = SceneManager.GetActiveScene();
                GameObject[] roots = activeScene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i].name.StartsWith("Boulder_"))
                    {
                        roots[i].transform.position += benchDelta;
                    }
                }
            }

            // East Market, Trophy & Guild Plaza (clear of East spoke Z=0!)
            Vector3 pTrader = new Vector3(11.6f, 0f, 5.2f);
            Vector3 pUpgrade = new Vector3(11.4f, 0f, -4.4f);
            Vector3 pQuest = new Vector3(9.4f, 0f, -8.2f);

            MoveRoot("TraderStall", pTrader, FaceCourtyardCenter(pTrader, frontIsNegativeZ: true));
            MoveRoot("UpgradeBenchStation", pUpgrade, FaceCourtyardCenter(pUpgrade, frontIsNegativeZ: true));
            MoveRoot("QuestBoardStation", pQuest, FaceCourtyardCenter(pQuest, frontIsNegativeZ: false));

            // Standalone VIP Auction Pavilion (South Terrace at end of South spoke)
            MoveRoot("VipAuctionPavilion", new Vector3(0f, 0f, -13.4f), Quaternion.identity);

            // Central Campfire Hearth tucked neatly inside the central lawn at Z=2.4m (keeps spawn origin (0,0,0) and all paths clear!)
            MoveRoot("Campfire_Hearth", new Vector3(0f, 0.05f, 2.4f), Quaternion.identity);

            // Cozy courtyard benches facing the Campfire_Hearth inside the ring road
            GameObject oldBenchDecor = GameObject.Find("CourtyardSeating");
            if (oldBenchDecor != null) Object.DestroyImmediate(oldBenchDecor);
            GameObject seating = new GameObject("CourtyardSeating");
            seating.transform.position = new Vector3(0f, 0f, 2.4f);
            CreatePart(PrimitiveType.Cube, "Bench_L", seating.transform, new Vector3(-2.1f, 0.25f, 0f), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.5f, 0.42f, 0.48f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Bench_R", seating.transform, new Vector3(2.1f, 0.25f, 0f), Quaternion.Euler(0f, -90f, 0f), new Vector3(1.5f, 0.42f, 0.48f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cylinder, "HearthStoneRing", seating.transform, new Vector3(0f, 0.06f, 0f), Quaternion.identity, new Vector3(1.5f, 0.10f, 1.5f), stoneMat, removeCollider: true);

            MoveRoot("LobbyCamera", new Vector3(0f, 8.2f, -17.5f), Quaternion.Euler(25f, 0f, 0f));
        }

        private static void SetupStarterQuarryNodes(
            Material dirtMat,
            Material metalMat,
            Material lanternMat,
            RockData riverData,
            RockData whiteSaltData)
        {
            GameObject primary = GameObject.Find("MiningQuarry");
            if (primary != null)
            {
                primary.transform.position = new Vector3(-12.2f, 0f, -4.2f);
                primary.transform.rotation = Quaternion.Euler(0f, 42f, 0f);
                ConfigureMiningNode(primary, ValleyZoneId.StarterCourtyard, "West Yard Outcrop", riverData, metalMat, lanternMat);
            }

            BuildOutcropNode(
                "MiningQuarry_StarterB",
                new Vector3(-11.2f, 0f, -8.8f),
                Quaternion.Euler(0f, 95f, 0f),
                741,
                ValleyZoneId.StarterCourtyard,
                "Ridge Yard Outcrop",
                whiteSaltData != null ? whiteSaltData : riverData,
                dirtMat,
                metalMat,
                lanternMat
            );

            BuildOutcropNode(
                "MiningQuarry_StarterC",
                new Vector3(-7.4f, 0f, -12.4f),
                Quaternion.Euler(0f, 150f, 0f),
                912,
                ValleyZoneId.StarterCourtyard,
                "South Yard Outcrop",
                riverData,
                dirtMat,
                metalMat,
                lanternMat
            );
        }

        private static void BuildTrophyShowcaseStand(
            Vector3 pos,
            Quaternion rot,
            Material darkWoodMat,
            Material brassMat,
            Material canopyMat,
            Material lanternMat)
        {
            GameObject existing = GameObject.Find("TrophyShowcaseStand");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = new GameObject("TrophyShowcaseStand");
            root.transform.position = pos;
            root.transform.rotation = rot;

            CreatePart(PrimitiveType.Cube, "TrophyPlinthBase", root.transform, new Vector3(0f, 0.42f, 0f), Quaternion.identity, new Vector3(3.15f, 0.84f, 0.92f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "VelvetRunner", root.transform, new Vector3(0f, 0.86f, 0f), Quaternion.identity, new Vector3(2.96f, 0.05f, 0.78f), canopyMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "FrontBrassTrim", root.transform, new Vector3(0f, 0.86f, -0.44f), Quaternion.identity, new Vector3(3.18f, 0.05f, 0.05f), brassMat, removeCollider: true);

            Transform[] displayPoints = new Transform[3];
            Collider[] pedCols = new Collider[3];

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.94f;
                GameObject ped = CreatePart(PrimitiveType.Cylinder, $"TrophyPedestal_{i}", root.transform, new Vector3(x, 0.96f, 0f), Quaternion.identity, new Vector3(0.56f, 0.14f, 0.56f), darkWoodMat, removeCollider: false);
                pedCols[i] = ped.GetComponent<Collider>();

                CreatePart(PrimitiveType.Cylinder, $"BrassCollar_{i}", root.transform, new Vector3(x, 0.90f, 0f), Quaternion.identity, new Vector3(0.60f, 0.03f, 0.60f), brassMat, removeCollider: true);
                CreatePart(PrimitiveType.Cylinder, $"VelvetTop_{i}", root.transform, new Vector3(x, 1.035f, 0f), Quaternion.identity, new Vector3(0.48f, 0.02f, 0.48f), canopyMat, removeCollider: true);

                GameObject dispPt = new GameObject($"PedestalDisplayPoint_{i}");
                dispPt.transform.SetParent(root.transform, false);
                dispPt.transform.localPosition = new Vector3(x, 1.08f, 0f);
                displayPoints[i] = dispPt.transform;
            }

            CreatePart(PrimitiveType.Cube, "Post_L", root.transform, new Vector3(-1.48f, 1.45f, 0.36f), Quaternion.identity, new Vector3(0.10f, 1.25f, 0.10f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Lantern_L", root.transform, new Vector3(-1.48f, 2.02f, 0.24f), Quaternion.identity, new Vector3(0.16f, 0.20f, 0.16f), lanternMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Post_R", root.transform, new Vector3(1.48f, 1.45f, 0.36f), Quaternion.identity, new Vector3(0.10f, 1.25f, 0.10f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Lantern_R", root.transform, new Vector3(1.48f, 2.02f, 0.24f), Quaternion.identity, new Vector3(0.16f, 0.20f, 0.16f), lanternMat, removeCollider: true);

            GameObject lightObj = new GameObject("TrophyShowcaseLanternLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 2.10f, 0.10f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.86f, 0.64f);
            l.intensity = 3.2f;
            l.range = 6.0f;
            l.shadows = LightShadows.None;

            root.AddComponent<NetworkObject>();
            AudioSource src = root.AddComponent<AudioSource>();
            TrophyShowcaseStation trophy = root.AddComponent<TrophyShowcaseStation>();

            SerializedObject so = new SerializedObject(trophy);
            SerializedProperty ptsProp = so.FindProperty("pedestalDisplayPoints");
            SerializedProperty colsProp = so.FindProperty("pedestalColliders");
            ptsProp.arraySize = 3;
            colsProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                ptsProp.GetArrayElementAtIndex(i).objectReferenceValue = displayPoints[i];
                colsProp.GetArrayElementAtIndex(i).objectReferenceValue = pedCols[i];
            }
            so.FindProperty("audioSource").objectReferenceValue = src;
            so.ApplyModifiedProperties();
        }

        private static void BuildTimeBellStation(
            Vector3 pos,
            Quaternion rot,
            Material woodMat,
            Material darkWoodMat,
            Material roofMat,
            Material brassMat,
            Material lanternMat)
        {
            GameObject existing = GameObject.Find("TimeBellStation");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = new GameObject("TimeBellStation");
            root.transform.position = pos;
            root.transform.rotation = rot;

            CreatePart(PrimitiveType.Cube, "BellBaseStone", root.transform, new Vector3(0f, 0.12f, 0f), Quaternion.identity, new Vector3(1.55f, 0.24f, 0.90f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "BellPost_L", root.transform, new Vector3(-0.56f, 1.32f, 0f), Quaternion.identity, new Vector3(0.14f, 2.30f, 0.14f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "BellPost_R", root.transform, new Vector3(0.56f, 1.32f, 0f), Quaternion.identity, new Vector3(0.14f, 2.30f, 0.14f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "BellCrossbeam", root.transform, new Vector3(0f, 2.35f, 0f), Quaternion.identity, new Vector3(1.42f, 0.14f, 0.18f), darkWoodMat, removeCollider: true);

            CreatePart(PrimitiveType.Cube, "BellRoof_F", root.transform, new Vector3(0f, 2.66f, 0.18f), Quaternion.Euler(26f, 0f, 0f), new Vector3(1.66f, 0.06f, 0.56f), roofMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "BellRoof_B", root.transform, new Vector3(0f, 2.66f, -0.18f), Quaternion.Euler(-26f, 0f, 0f), new Vector3(1.66f, 0.06f, 0.56f), roofMat, removeCollider: true);

            CreatePart(PrimitiveType.Cylinder, "BellRope", root.transform, new Vector3(0f, 2.12f, 0f), Quaternion.identity, new Vector3(0.05f, 0.22f, 0.05f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "BrassBellBody", root.transform, new Vector3(0f, 1.66f, 0f), Quaternion.identity, new Vector3(0.42f, 0.28f, 0.42f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "BrassBellLip", root.transform, new Vector3(0f, 1.40f, 0f), Quaternion.identity, new Vector3(0.52f, 0.05f, 0.52f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "BellLantern", root.transform, new Vector3(0.68f, 2.02f, 0.16f), Quaternion.identity, new Vector3(0.15f, 0.20f, 0.15f), lanternMat, removeCollider: true);

            GameObject lightObj = new GameObject("TimeBellLanternLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0.68f, 1.94f, 0.26f);
            Light bellLamp = lightObj.AddComponent<Light>();
            bellLamp.type = LightType.Point;
            bellLamp.color = new Color(1.0f, 0.82f, 0.56f);
            bellLamp.intensity = 3.0f;
            bellLamp.range = 5.5f;
            bellLamp.shadows = LightShadows.None;

            BoxCollider interactCol = root.AddComponent<BoxCollider>();
            interactCol.center = new Vector3(0f, 1.30f, 0f);
            interactCol.size = new Vector3(1.6f, 2.4f, 1.0f);

            root.AddComponent<NetworkObject>();
            AudioSource src = root.AddComponent<AudioSource>();
            DayNightCycleManager dayNight = root.AddComponent<DayNightCycleManager>();

            SerializedObject so = new SerializedObject(dayNight);
            Light sun = FindSceneDirectionalLight();
            if (sun != null) so.FindProperty("sunLight").objectReferenceValue = sun;
            so.FindProperty("bellRingCost").intValue = 400;
            so.FindProperty("audioSource").objectReferenceValue = src;
            so.ApplyModifiedProperties();
        }

        private static void EnsureWorldNetworkManagers()
        {
            GameObject zoneObj = GameObject.Find("ValleyZoneManager");
            if (zoneObj == null) zoneObj = new GameObject("ValleyZoneManager");
            if (!zoneObj.TryGetComponent<NetworkObject>(out _)) zoneObj.AddComponent<NetworkObject>();
            if (!zoneObj.TryGetComponent<AudioSource>(out _)) zoneObj.AddComponent<AudioSource>();
            if (!zoneObj.TryGetComponent<ValleyZoneManager>(out _)) zoneObj.AddComponent<ValleyZoneManager>();

            GameObject hotspotObj = GameObject.Find("MiningHotspotManager");
            if (hotspotObj == null) hotspotObj = new GameObject("MiningHotspotManager");
            if (!hotspotObj.TryGetComponent<NetworkObject>(out _)) hotspotObj.AddComponent<NetworkObject>();
            if (!hotspotObj.TryGetComponent<MiningHotspotManager>(out _)) hotspotObj.AddComponent<MiningHotspotManager>();

            GameObject compObj = GameObject.Find("JadeCompendiumManager");
            if (compObj == null) compObj = new GameObject("JadeCompendiumManager");
            if (!compObj.TryGetComponent<NetworkObject>(out _)) compObj.AddComponent<NetworkObject>();
            if (!compObj.TryGetComponent<JadeCompendiumManager>(out _)) compObj.AddComponent<JadeCompendiumManager>();
        }

        // =========================================================================
        // ZONE 2: HPAKANT RIVERBED ARCHIPELAGO (Broken Bridge -> Islands, Lily Pads & Vines)
        // =========================================================================

        private static void BuildRiverbedZone(
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material lanternMat,
            Material dirtMat,
            Material stoneMat,
            Material riverWaterMat,
            Material lilyPadMat,
            Material lotusPetalMat,
            Material vineMat,
            Material canopyMat,
            RockData riverData)
        {
            GameObject existing = GameObject.Find("Zone_HpakantRiverbed");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject zone = new GameObject("Zone_HpakantRiverbed");

            // Unswimmable turquoise river surface covering the basin
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cube);
            water.name = "Riverbed_WaterPlane";
            water.transform.SetParent(zone.transform, false);
            water.transform.position = new Vector3(-37.5f, -0.35f, 0f);
            water.transform.localScale = new Vector3(36f, 0.08f, 38f);
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.GetComponent<Renderer>().sharedMaterial = riverWaterMat;

            // Hazard respawn trigger beneath the river surface -> returns falling players/rocks safely to West bank
            GameObject safeBank = new GameObject("Riverbed_SafeReturnPoint");
            safeBank.transform.SetParent(zone.transform, false);
            safeBank.transform.position = new Vector3(-17.8f, 0.25f, 0f);

            GameObject waterHazard = new GameObject("Riverbed_WaterHazardTrigger");
            waterHazard.transform.SetParent(zone.transform, false);
            waterHazard.transform.position = new Vector3(-37.5f, -1.05f, 0f);
            BoxCollider hazardCol = waterHazard.AddComponent<BoxCollider>();
            hazardCol.isTrigger = true;
            hazardCol.size = new Vector3(35f, 1.0f, 36f);
            ValleyHazardRespawn respawn = waterHazard.AddComponent<ValleyHazardRespawn>();
            SerializedObject soHaz = new SerializedObject(respawn);
            soHaz.FindProperty("safeReturnPoint").objectReferenceValue = safeBank.transform;
            soHaz.FindProperty("returnToastMessage").stringValue = "River current too strong — returned safely to the bank!";
            soHaz.ApplyModifiedProperties();

            // Broken/Restored River Entry Bridge (-19.2 -> -27.2 along Z=0)
            BuildBrokenBridgeBarrier(zone.transform, new Vector3(-23.2f, 0f, 0f), woodMat, darkWoodMat, brassMat, lanternMat);

            // Restored West Landing Pier meeting Gorge Bridge flush (E & S sides open; N & W outer rails + submerged pilings)
            GameObject landingPier = new GameObject("RiverLandingDeck");
            landingPier.transform.SetParent(zone.transform, false);
            landingPier.transform.position = new Vector3(-28.2f, 0.14f, 0f);
            CreatePart(PrimitiveType.Cube, "Deck", landingPier.transform, Vector3.zero, Quaternion.identity, new Vector3(3.0f, 0.18f, 3.0f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Rail_North", landingPier.transform, new Vector3(0f, 0.55f, 1.38f), Quaternion.identity, new Vector3(2.85f, 0.10f, 0.10f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Rail_West", landingPier.transform, new Vector3(-1.38f, 0.55f, 0f), Quaternion.identity, new Vector3(0.10f, 0.10f, 2.85f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Post_NW", landingPier.transform, new Vector3(-1.38f, 0.45f, 1.38f), Quaternion.identity, new Vector3(0.16f, 1.05f, 0.16f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Post_NE", landingPier.transform, new Vector3(1.38f, 0.45f, 1.38f), Quaternion.identity, new Vector3(0.16f, 1.05f, 0.16f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Post_SW", landingPier.transform, new Vector3(-1.38f, 0.45f, -1.38f), Quaternion.identity, new Vector3(0.16f, 1.05f, 0.16f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Post_SE", landingPier.transform, new Vector3(1.38f, 0.45f, -1.38f), Quaternion.identity, new Vector3(0.16f, 1.05f, 0.16f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Piling_NW", landingPier.transform, new Vector3(-1.35f, -1.05f, 1.35f), Quaternion.identity, new Vector3(0.22f, 2.1f, 0.22f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Piling_NE", landingPier.transform, new Vector3(1.35f, -1.05f, 1.35f), Quaternion.identity, new Vector3(0.22f, 2.1f, 0.22f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Piling_SW", landingPier.transform, new Vector3(-1.35f, -1.05f, -1.35f), Quaternion.identity, new Vector3(0.22f, 2.1f, 0.22f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Piling_SE", landingPier.transform, new Vector3(1.35f, -1.05f, -1.35f), Quaternion.identity, new Vector3(0.22f, 2.1f, 0.22f), darkWoodMat, removeCollider: true);

            // Clean perpendicular N-S footbridge from RiverLandingDeck (-28.2, -1.45) onto Island 1 dry flat bank (-28.2, -3.65)
            BuildTimberBridge(zone.transform, "Bridge_EntryToIsland1", new Vector3(-28.2f, 0.14f, -1.45f), new Vector3(-28.2f, 0.16f, -3.65f), 2.5f, woodMat, darkWoodMat, brassMat);
            BuildTrimmedTimberBridge(zone.transform, "Bridge_Island1ToIsland2", new Vector3(-31.0f, 0.22f, -5.0f), new Vector3(-39.5f, 0.22f, 6.0f), 4.25f, 4.25f, 2.4f, woodMat, darkWoodMat, brassMat);
            BuildTrimmedTimberBridge(zone.transform, "Bridge_Island2ToIsland3", new Vector3(-39.5f, 0.22f, 6.0f), new Vector3(-46.5f, 0.22f, -5.5f), 4.25f, 4.25f, 2.4f, woodMat, darkWoodMat, brassMat);
            BuildTrimmedTimberBridge(zone.transform, "Bridge_Island1ToIsland3", new Vector3(-31.0f, 0.22f, -5.0f), new Vector3(-46.5f, 0.22f, -5.5f), 4.25f, 4.25f, 2.2f, woodMat, darkWoodMat, brassMat);

            // Grounded Vine Arches framing the two main island footbridges + outer-rim Lantern Posts (zero path blocking)
            Quaternion arch1Rot = Quaternion.LookRotation(new Vector3(-39.5f - (-31.0f), 0f, 6.0f - (-5.0f)).normalized, Vector3.up);
            Quaternion arch2Rot = Quaternion.LookRotation(new Vector3(-46.5f - (-39.5f), 0f, -5.5f - 6.0f).normalized, Vector3.up);
            AddVineArch(zone.transform, "VineArch_Island1", new Vector3(-35.25f, 0.22f, 0.50f), arch1Rot, woodMat, darkWoodMat, brassMat, vineMat, lanternMat);
            AddVineArch(zone.transform, "VineArch_Island2", new Vector3(-43.00f, 0.22f, 0.25f), arch2Rot, woodMat, darkWoodMat, brassMat, vineMat, lanternMat);
            AddZoneLanternPost(zone.transform, "RiverLantern_Island1", new Vector3(-28.0f, 0.15f, -7.2f), 135f, darkWoodMat, brassMat, lanternMat);
            AddZoneLanternPost(zone.transform, "RiverLantern_Island2", new Vector3(-39.5f, 0.15f, 9.6f), 90f, darkWoodMat, brassMat, lanternMat);
            AddZoneLanternPost(zone.transform, "RiverLantern_Island3", new Vector3(-49.6f, 0.15f, -5.5f), 0f, darkWoodMat, brassMat, lanternMat);

            // Floating Lily Pads & Lotus Blossoms across the water
            Vector3[] lilyPositions =
            {
                new Vector3(-26.5f, -0.29f, 4.2f), new Vector3(-27.8f, -0.29f, 5.1f), new Vector3(-25.8f, -0.29f, -5.8f),
                new Vector3(-34.5f, -0.29f, -7.8f), new Vector3(-36.0f, -0.29f, -6.5f), new Vector3(-33.0f, -0.29f, 5.6f),
                new Vector3(-34.8f, -0.29f, 7.2f), new Vector3(-42.5f, -0.29f, -1.8f), new Vector3(-43.8f, -0.29f, -0.6f),
                new Vector3(-44.5f, -0.29f, 7.8f), new Vector3(-47.5f, -0.29f, 2.8f), new Vector3(-49.2f, -0.29f, 1.4f),
                new Vector3(-38.0f, -0.29f, -8.8f), new Vector3(-29.2f, -0.29f, 7.6f)
            };
            for (int i = 0; i < lilyPositions.Length; i++)
            {
                GameObject pad = new GameObject($"LilyPad_{i}");
                pad.transform.SetParent(zone.transform, false);
                pad.transform.position = lilyPositions[i];
                MeshFilter pmf = pad.AddComponent<MeshFilter>();
                MeshRenderer pmr = pad.AddComponent<MeshRenderer>();
                pmf.sharedMesh = LowPolyMeshGenerator.GenerateLilyPad(100 + i, 0.45f + (i % 3) * 0.14f);
                pmr.sharedMaterial = lilyPadMat;

                if (i % 3 == 0)
                {
                    CreatePart(PrimitiveType.Cylinder, $"Lotus_{i}", pad.transform, new Vector3(0.05f, 0.06f, 0.04f), Quaternion.identity, new Vector3(0.24f, 0.08f, 0.24f), lotusPetalMat, removeCollider: true);
                }
            }

            // Island rim vegetation (bushes & river stones)
            Vector3[] islandEdgeSpots =
            {
                new Vector3(-33.4f, 0.15f, -7.5f), new Vector3(-28.4f, 0.15f, -7.0f),
                new Vector3(-41.8f, 0.15f, 8.2f), new Vector3(-37.0f, 0.15f, 8.0f),
                new Vector3(-48.8f, 0.15f, -7.6f), new Vector3(-44.2f, 0.15f, -7.8f)
            };
            for (int i = 0; i < islandEdgeSpots.Length; i++)
            {
                CreateBush(zone.transform, $"RiverBush_{i}", islandEdgeSpots[i], 200 + i, 0.65f, canopyMat);
                CreateDecorationBoulder(zone.transform, $"RiverCobble_{i}", islandEdgeSpots[i] + new Vector3(0.9f, 0.06f, 0.4f), 250 + i, 0.36f, stoneMat);
            }

            // 3 RiverGravel Outcrops on the 3 islands
            BuildOutcropNode("Riverbed_Outcrop_1", new Vector3(-31.2f, 0.15f, -5.2f), Quaternion.Euler(0f, 25f, 0f), 1101, ValleyZoneId.HpakantRiverbed, "South Island Vein", riverData, dirtMat, brassMat, lanternMat);
            BuildOutcropNode("Riverbed_Outcrop_2", new Vector3(-39.5f, 0.15f, 6.2f), Quaternion.Euler(0f, 130f, 0f), 1102, ValleyZoneId.HpakantRiverbed, "North Island Vein", riverData, dirtMat, brassMat, lanternMat);
            BuildOutcropNode("Riverbed_Outcrop_3", new Vector3(-46.5f, 0.15f, -5.5f), Quaternion.Euler(0f, 260f, 0f), 1103, ValleyZoneId.HpakantRiverbed, "Far Shoal Vein", riverData, dirtMat, brassMat, lanternMat);
        }

        private static void BuildBrokenBridgeBarrier(
            Transform parent,
            Vector3 centerPos,
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material lanternMat)
        {
            GameObject gateRoot = new GameObject("Gate_Riverbed");
            gateRoot.transform.SetParent(parent, false);
            gateRoot.transform.position = centerPos;

            // Canyon-spanning invisible wall when broken bridge is locked (keeps players on East bank!)
            BoxCollider sealCol = gateRoot.AddComponent<BoxCollider>();
            sealCol.center = new Vector3(1.8f, 2.2f, 0f);
            sealCol.size = new Vector3(2.8f, 5.5f, 13.0f);

            // Locked group: collapsed splintered wooden bridge stubs + danger barricade
            GameObject lockedGroup = new GameObject("Locked_CollapsedBridge");
            lockedGroup.transform.SetParent(gateRoot.transform, false);
            CreatePart(PrimitiveType.Cube, "BankPost_L", lockedGroup.transform, new Vector3(3.4f, 1.0f, -1.6f), Quaternion.identity, new Vector3(0.26f, 2.2f, 0.26f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "BankPost_R", lockedGroup.transform, new Vector3(3.4f, 1.0f, 1.6f), Quaternion.identity, new Vector3(0.26f, 2.2f, 0.26f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "WarningBar", lockedGroup.transform, new Vector3(3.4f, 1.15f, 0f), Quaternion.Euler(4f, 0f, 0f), new Vector3(0.14f, 0.16f, 3.4f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "CollapsedDeck_East", lockedGroup.transform, new Vector3(2.2f, -0.35f, 0f), Quaternion.Euler(0f, 0f, 24f), new Vector3(3.2f, 0.14f, 2.6f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "CollapsedDeck_West", lockedGroup.transform, new Vector3(-2.6f, -0.45f, 0.15f), Quaternion.Euler(4f, 8f, -28f), new Vector3(3.0f, 0.14f, 2.5f), woodMat, removeCollider: true);

            // Unlocked group: full sturdy restored timber footbridge flush from East bank (-19.0) to RiverLandingDeck (-26.75)
            GameObject unlockedGroup = new GameObject("Unlocked_RestoredBridge");
            unlockedGroup.transform.SetParent(gateRoot.transform, false);
            BuildTimberBridge(unlockedGroup.transform, "RestoredGorgeBridgeDeck", new Vector3(4.2f, 0.14f, 0f), new Vector3(-3.55f, 0.14f, 0f), 2.8f, woodMat, darkWoodMat, brassMat);
            AddZoneLanternPost(unlockedGroup.transform, "BridgeLantern_E", new Vector3(3.6f, 0.08f, 1.80f), 90f, darkWoodMat, brassMat, lanternMat);
            AddZoneLanternPost(unlockedGroup.transform, "BridgeLantern_W", new Vector3(-3.0f, 0.08f, 1.80f), 90f, darkWoodMat, brassMat, lanternMat);
            unlockedGroup.SetActive(false);

            ValleyZoneGate gateComp = gateRoot.AddComponent<ValleyZoneGate>();
            SerializedObject so = new SerializedObject(gateComp);
            so.FindProperty("zoneId").enumValueIndex = (int)ValleyZoneId.HpakantRiverbed;
            so.FindProperty("barrierStyle").enumValueIndex = (int)ValleyBarrierStyle.BrokenBridge;
            so.FindProperty("lockedObstacleGroup").objectReferenceValue = lockedGroup;
            so.FindProperty("unlockedPassageGroup").objectReferenceValue = unlockedGroup;
            so.FindProperty("blockingCollider").objectReferenceValue = sealCol;
            so.ApplyModifiedProperties();
        }

        // =========================================================================
        // ZONE 3: SNOWY HIGHLAND PEAKS & SUSPENSION BRIDGES
        // =========================================================================

        private static void BuildMountainQuarryZone(
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material lanternMat,
            Material stoneMat,
            Material snowMat,
            Material canopyMat,
            RockData mountainData)
        {
            GameObject existing = GameObject.Find("Zone_HighlandQuarry");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject zone = new GameObject("Zone_HighlandQuarry");

            // Chasm hazard respawn floor -> safely returns fallen climbers to North Pass landing ledge
            GameObject safeLedge = new GameObject("Quarry_SafeReturnPoint");
            safeLedge.transform.SetParent(zone.transform, false);
            safeLedge.transform.position = new Vector3(0f, 2.95f, 25.0f);

            GameObject chasmHazard = new GameObject("Quarry_ChasmHazardTrigger");
            chasmHazard.transform.SetParent(zone.transform, false);
            chasmHazard.transform.position = new Vector3(0f, -3.2f, 40.5f);
            BoxCollider chasmCol = chasmHazard.AddComponent<BoxCollider>();
            chasmCol.isTrigger = true;
            chasmCol.size = new Vector3(36f, 2.0f, 34f);
            ValleyHazardRespawn respawn = chasmHazard.AddComponent<ValleyHazardRespawn>();
            SerializedObject soHaz = new SerializedObject(respawn);
            soHaz.FindProperty("safeReturnPoint").objectReferenceValue = safeLedge.transform;
            soHaz.FindProperty("returnToastMessage").stringValue = "Slipped into the snowy gorge — climbed back to the mountain ledge!";
            soHaz.ApplyModifiedProperties();

            // Rockslide Barrier blocking North Mountain Pass at Z=23.2
            BuildRockslideBarrier(zone.transform, new Vector3(0f, 2.3f, 23.2f), woodMat, stoneMat, snowMat);

            // North Pass Landing Cap (top at Y=2.81m, flush with 2.80m ramp crest -> zero jump required!)
            GameObject passCap = CreatePart(PrimitiveType.Cylinder, "PassLandingCap", zone.transform, new Vector3(0f, 2.57f, 25.2f), Quaternion.identity, new Vector3(5.6f, 0.24f, 3.8f), stoneMat, removeCollider: false);
            ReplaceCylinderColliderWithMeshCollider(passCap);
            CreatePart(PrimitiveType.Cylinder, "PassLandingSnow", zone.transform, new Vector3(0f, 2.82f, 25.2f), Quaternion.identity, new Vector3(5.0f, 0.015f, 3.2f), snowMat, removeCollider: true);

            // 3 High-Altitude Rim-to-Rim Hanging Rope Suspension Bridges with Pylon Night Lanterns
            BuildTrimmedSuspensionBridge(zone.transform, "SuspensionBridge_PassToPeak1", new Vector3(0f, 2.82f, 25.2f), new Vector3(-8.5f, 3.76f, 34.5f), 1.75f, 4.15f, woodMat, darkWoodMat, brassMat, lanternMat);
            BuildTrimmedSuspensionBridge(zone.transform, "SuspensionBridge_Peak1ToPeak2", new Vector3(-8.5f, 3.76f, 34.5f), new Vector3(8.5f, 4.56f, 40.5f), 4.15f, 4.15f, woodMat, darkWoodMat, brassMat, lanternMat);
            BuildTrimmedSuspensionBridge(zone.transform, "SuspensionBridge_Peak2ToPeak3", new Vector3(8.5f, 4.56f, 40.5f), new Vector3(-1.0f, 5.36f, 50.0f), 4.15f, 4.15f, woodMat, darkWoodMat, brassMat, lanternMat);

            // Snowy Alpine Peak caps, Snowdrifts, Frost Boulders & Night Lanterns placed in strictly bridge-clear safe sectors
            Vector3[] peaks =
            {
                new Vector3(-8.5f, 3.6f, 34.5f),
                new Vector3(8.5f, 4.4f, 40.5f),
                new Vector3(-1.0f, 5.2f, 50.0f)
            };
            Vector3[] rockAOffsets = { new Vector3(-3.1f, 0.45f, 1.5f), new Vector3(3.1f, 0.45f, 1.4f), new Vector3(-3.1f, 0.45f, 1.2f) };
            Vector3[] rockBOffsets = { new Vector3(-2.7f, 0.35f, -2.0f), new Vector3(2.6f, 0.35f, -2.3f), new Vector3(-2.7f, 0.35f, -2.0f) };
            Vector3[] pineOffsets = { new Vector3(-3.4f, 0.16f, -0.3f), new Vector3(3.4f, 0.16f, -0.6f), new Vector3(-3.4f, 0.16f, -0.5f) };
            Vector3[] lanternOffsets = { new Vector3(-2.2f, 0.16f, -2.6f), new Vector3(0.6f, 0.16f, -3.4f), new Vector3(-0.6f, 0.16f, -3.4f) };
            float[] lanternYaws = { 45f, -90f, -90f };

            for (int p = 0; p < peaks.Length; p++)
            {
                // Flat snow-dusted granite cap with exact MeshCollider (fixes inflated CapsuleCollider floating!)
                GameObject peakCap = CreatePart(PrimitiveType.Cylinder, $"PeakCap_{p}", zone.transform, peaks[p] - Vector3.up * 0.14f, Quaternion.identity, new Vector3(9.4f, 0.30f, 9.4f), stoneMat, removeCollider: false);
                ReplaceCylinderColliderWithMeshCollider(peakCap);
                CreatePart(PrimitiveType.Cylinder, $"PeakSnowBlanket_{p}", zone.transform, peaks[p] + Vector3.up * 0.15f, Quaternion.identity, new Vector3(8.6f, 0.02f, 8.6f), snowMat, removeCollider: true);

                CreateDecorationBoulder(zone.transform, $"SnowRock_{p}_A", peaks[p] + rockAOffsets[p], 320 + p * 3, 0.72f, snowMat);
                CreateDecorationBoulder(zone.transform, $"SnowRock_{p}_B", peaks[p] + rockBOffsets[p], 321 + p * 3, 0.58f, stoneMat);
                AddZoneLanternPost(zone.transform, $"PeakLantern_{p}", peaks[p] + lanternOffsets[p], lanternYaws[p], darkWoodMat, brassMat, lanternMat);

                GameObject pine = CreatePineTree(zone.transform, $"AlpinePine_{p}", peaks[p] + pineOffsets[p], 410 + p, 4.4f, woodMat, snowMat);
                pine.transform.localScale = Vector3.one * 0.86f;
            }

            // Alpine pines & shrubs planted on the high outer ridge crests (outside the deep chasm floor)
            Vector3[] cliffPines =
            {
                new Vector3(-20.8f, LowPolyMeshGenerator.EvaluateExpandedValleyHeight(-20.8f, 30f), 30f),
                new Vector3(20.8f, LowPolyMeshGenerator.EvaluateExpandedValleyHeight(20.8f, 35f), 35f),
                new Vector3(-20.8f, LowPolyMeshGenerator.EvaluateExpandedValleyHeight(-20.8f, 45f), 45f),
                new Vector3(20.8f, LowPolyMeshGenerator.EvaluateExpandedValleyHeight(20.8f, 52f), 52f)
            };
            for (int i = 0; i < cliffPines.Length; i++)
            {
                CreatePineTree(zone.transform, $"CliffAlpinePine_{i}", cliffPines[i], 450 + i, 5.2f, woodMat, snowMat);
                CreateBush(zone.transform, $"SnowShrub_{i}", cliffPines[i] + new Vector3(1.5f, 0f, -1.2f), 470 + i, 0.70f, canopyMat);
            }

            BuildOutcropNode("Quarry_Outcrop_1", peaks[0] + new Vector3(-0.4f, 0f, 0.2f), Quaternion.Euler(0f, 40f, 0f), 2101, ValleyZoneId.HighlandMountainQuarry, "West Peak Seam", mountainData, stoneMat, brassMat, lanternMat);
            BuildOutcropNode("Quarry_Outcrop_2", peaks[1] + new Vector3(0.4f, 0f, 0.2f), Quaternion.Euler(0f, 165f, 0f), 2102, ValleyZoneId.HighlandMountainQuarry, "East Spire Lode", mountainData, stoneMat, brassMat, lanternMat);
            BuildOutcropNode("Quarry_Outcrop_3", peaks[2] + new Vector3(0f, 0f, 0.4f), Quaternion.Euler(0f, 290f, 0f), 2103, ValleyZoneId.HighlandMountainQuarry, "Summit Crest Vein", mountainData, stoneMat, brassMat, lanternMat);
        }

        private static void BuildRockslideBarrier(
            Transform parent,
            Vector3 pos,
            Material woodMat,
            Material stoneMat,
            Material snowMat)
        {
            GameObject gateRoot = new GameObject("Gate_MountainQuarry");
            gateRoot.transform.SetParent(parent, false);
            gateRoot.transform.position = pos;

            BoxCollider sealCol = gateRoot.AddComponent<BoxCollider>();
            sealCol.center = new Vector3(0f, 1.8f, 0f);
            sealCol.size = new Vector3(9.6f, 5.5f, 3.2f);

            GameObject lockedGroup = new GameObject("Locked_Rockslide");
            lockedGroup.transform.SetParent(gateRoot.transform, false);

            Vector3[] boulderOffsets =
            {
                new Vector3(-2.6f, 0.6f, 0.2f), new Vector3(-1.1f, 0.9f, -0.3f), new Vector3(0.4f, 0.8f, 0.3f),
                new Vector3(2.0f, 0.65f, -0.2f), new Vector3(-0.3f, 2.0f, 0.0f), new Vector3(1.1f, 1.8f, 0.2f),
                new Vector3(-1.6f, 1.7f, -0.2f)
            };
            for (int i = 0; i < boulderOffsets.Length; i++)
            {
                CreateDecorationBoulder(lockedGroup.transform, $"RockslideBoulder_{i}", boulderOffsets[i], 510 + i, 1.25f, i % 2 == 0 ? stoneMat : snowMat);
            }
            CreatePart(PrimitiveType.Cylinder, "FallenTimber_L", lockedGroup.transform, new Vector3(-1.8f, 1.1f, 0.9f), Quaternion.Euler(14f, 28f, 74f), new Vector3(0.24f, 2.2f, 0.24f), woodMat, removeCollider: true);

            ValleyZoneGate gateComp = gateRoot.AddComponent<ValleyZoneGate>();
            SerializedObject so = new SerializedObject(gateComp);
            so.FindProperty("zoneId").enumValueIndex = (int)ValleyZoneId.HighlandMountainQuarry;
            so.FindProperty("barrierStyle").enumValueIndex = (int)ValleyBarrierStyle.Rockslide;
            so.FindProperty("lockedObstacleGroup").objectReferenceValue = lockedGroup;
            so.FindProperty("animatedObstacleRoot").objectReferenceValue = lockedGroup.transform;
            so.FindProperty("blockingCollider").objectReferenceValue = sealCol;
            so.ApplyModifiedProperties();
        }

        // =========================================================================
        // ZONE 4: SUBTERRANEAN OLD MINE LAO KENG (Flooded Entry -> 100% Enclosed Cavern)
        // =========================================================================

        private static void BuildLaoKengZone(
            Material woodMat,
            Material darkWoodMat,
            Material metalMat,
            Material brassMat,
            Material lanternMat,
            Material mineRockMat,
            Material grassMat,
            Material floodWaterMat,
            Material seamMat,
            Material hardhatMat,
            RockData oldMineData,
            RockData moShaData)
        {
            GameObject existing = GameObject.Find("Zone_OldMineLaoKeng");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject zone = new GameObject("Zone_OldMineLaoKeng");

            // Flooded & Sealed Mine Entrance Barrier at X = 20.4
            BuildFloodedMineBarrier(zone.transform, new Vector3(20.4f, 0f, 0f), darkWoodMat, floodWaterMat, mineRockMat, brassMat, lanternMat);

            // 100% Enclosed Mountain Shell & Dark Slate Cavern Interior (zero green grass & zero sky leak!)
            CreatePart(PrimitiveType.Cube, "Mine_FloorSlab", zone.transform, new Vector3(35.4f, 0.0f, 0f), Quaternion.identity, new Vector3(31.2f, 0.08f, 20.6f), mineRockMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Mine_CeilingSlab", zone.transform, new Vector3(35.8f, 4.65f, 0f), Quaternion.identity, new Vector3(30.0f, 0.9f, 20.4f), mineRockMat, removeCollider: false);

            // Sculpted broad faceted mountain ridge dome over the cavern burying all structural slabs completely
            const string mineCapAssetPath = "Assets/Settings/MineMountainCapMesh.asset";
            Mesh capMesh = LowPolyMeshGenerator.GenerateMountainCapMesh(904, 32.0f, 34.0f, 16.5f);
            Mesh existingCap = AssetDatabase.LoadAssetAtPath<Mesh>(mineCapAssetPath);
            if (existingCap != null)
            {
                existingCap.Clear();
                EditorUtility.CopySerialized(capMesh, existingCap);
                capMesh = existingCap;
                EditorUtility.SetDirty(capMesh);
            }
            else
            {
                AssetDatabase.CreateAsset(capMesh, mineCapAssetPath);
            }
            GameObject mountainCap = new GameObject("Mine_MountainCrown");
            mountainCap.transform.SetParent(zone.transform, false);
            mountainCap.transform.position = new Vector3(35.4f, 0f, 0f);
            mountainCap.AddComponent<MeshFilter>().sharedMesh = capMesh;
            mountainCap.AddComponent<MeshRenderer>().sharedMaterial = grassMat;
            mountainCap.AddComponent<MeshCollider>().sharedMesh = capMesh;

            CreatePart(PrimitiveType.Cube, "Mine_NorthWall", zone.transform, new Vector3(36.0f, 2.4f, 9.8f), Quaternion.identity, new Vector3(28.4f, 5.0f, 1.8f), mineRockMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Mine_SouthWall", zone.transform, new Vector3(36.0f, 2.4f, -9.8f), Quaternion.identity, new Vector3(28.4f, 5.0f, 1.8f), mineRockMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Mine_BackWall", zone.transform, new Vector3(47.6f, 2.4f, 0f), Quaternion.identity, new Vector3(2.4f, 5.0f, 21.0f), mineRockMat, removeCollider: false);

            // Sealed entrance side walls & brow tucked strictly inside green mountain ridge & boulders (doorway clear [-3.15..+3.15])
            CreatePart(PrimitiveType.Cube, "Mine_EntryWall_N", zone.transform, new Vector3(22.8f, 2.25f, 6.2f), Quaternion.identity, new Vector3(2.8f, 4.5f, 6.1f), mineRockMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Mine_EntryWall_S", zone.transform, new Vector3(22.8f, 2.25f, -6.2f), Quaternion.identity, new Vector3(2.8f, 4.5f, 6.1f), mineRockMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Mine_EntryBrow", zone.transform, new Vector3(21.4f, 4.45f, 0f), Quaternion.identity, new Vector3(2.2f, 1.2f, 9.0f), mineRockMat, removeCollider: false);

            CreatePart(PrimitiveType.Cube, "MinePortalPost_N", zone.transform, new Vector3(19.3f, 2.0f, 3.25f), Quaternion.identity, new Vector3(0.45f, 4.0f, 0.45f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "MinePortalPost_S", zone.transform, new Vector3(19.3f, 2.0f, -3.25f), Quaternion.identity, new Vector3(0.45f, 4.0f, 0.45f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "MinePortalLintel", zone.transform, new Vector3(19.3f, 3.88f, 0f), Quaternion.identity, new Vector3(0.55f, 0.48f, 7.6f), darkWoodMat, removeCollider: false);

            Vector3[] portalRocks =
            {
                new Vector3(19.4f, 1.3f, 4.5f), new Vector3(19.8f, 2.9f, 4.9f), new Vector3(19.5f, 4.2f, 3.8f),
                new Vector3(19.4f, 1.3f, -4.5f), new Vector3(19.8f, 2.9f, -4.9f), new Vector3(19.5f, 4.2f, -3.8f),
                new Vector3(19.9f, 4.3f, -1.8f), new Vector3(20.0f, 4.4f, 0.0f), new Vector3(19.9f, 4.3f, 1.8f),
                new Vector3(19.4f, 0.6f, 5.2f)
            };
            float[] portalRockRadii = { 1.20f, 1.35f, 1.15f, 1.20f, 1.35f, 1.15f, 1.05f, 1.25f, 1.05f, 0.95f };
            for (int r = 0; r < portalRocks.Length; r++)
            {
                CreateDecorationBoulder(zone.transform, $"MinePortalRock_{r}", portalRocks[r], 620 + r, portalRockRadii[r], mineRockMat);
            }

            // Heavy Timber Mine Support Arches along the tunnel + hanging warm lanterns
            for (int a = 0; a < 5; a++)
            {
                float ax = 22.0f + a * 5.6f;
                GameObject arch = new GameObject($"MineTimberArch_{a}");
                arch.transform.SetParent(zone.transform, false);
                arch.transform.position = new Vector3(ax, 0f, 0f);
                CreatePart(PrimitiveType.Cube, "Pillar_N", arch.transform, new Vector3(0f, 2.2f, 3.6f), Quaternion.identity, new Vector3(0.32f, 4.4f, 0.32f), darkWoodMat, removeCollider: false);
                CreatePart(PrimitiveType.Cube, "Pillar_S", arch.transform, new Vector3(0f, 2.2f, -3.6f), Quaternion.identity, new Vector3(0.32f, 4.4f, 0.32f), darkWoodMat, removeCollider: false);
                CreatePart(PrimitiveType.Cube, "CrossBeam", arch.transform, new Vector3(0f, 4.35f, 0f), Quaternion.identity, new Vector3(0.36f, 0.34f, 7.8f), darkWoodMat, removeCollider: true);

                // Warm hanging mine lantern on alternating sides
                float lz = (a % 2 == 0) ? 2.8f : -2.8f;
                CreatePart(PrimitiveType.Cube, "MineLantern", arch.transform, new Vector3(0f, 3.65f, lz), Quaternion.identity, new Vector3(0.22f, 0.28f, 0.22f), lanternMat, removeCollider: true);
                GameObject lObj = new GameObject($"MineLanternLight_{a}");
                lObj.transform.SetParent(arch.transform, false);
                lObj.transform.localPosition = new Vector3(0f, 3.45f, lz);
                Light l = lObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.78f, 0.44f);
                l.intensity = 3.6f;
                l.range = 10.5f;
                l.shadows = LightShadows.None;
            }

            // Steel Mine Rails & Wooden Sleepers down center spine
            CreatePart(PrimitiveType.Cube, "MineRail_N", zone.transform, new Vector3(33.5f, 0.08f, 0.48f), Quaternion.identity, new Vector3(26.5f, 0.08f, 0.08f), metalMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "MineRail_S", zone.transform, new Vector3(33.5f, 0.08f, -0.48f), Quaternion.identity, new Vector3(26.5f, 0.08f, 0.08f), metalMat, removeCollider: true);
            for (int s = 0; s < 22; s++)
            {
                float sx = 21.0f + s * 1.2f;
                CreatePart(PrimitiveType.Cube, $"Sleeper_{s}", zone.transform, new Vector3(sx, 0.03f, 0f), Quaternion.identity, new Vector3(0.18f, 0.06f, 1.38f), darkWoodMat, removeCollider: true);
            }

            // Two Ore Minecarts filled with glowing jade chunks
            BuildMinecart(zone.transform, "Minecart_Alpha", new Vector3(27.5f, 0.08f, 0f), woodMat, metalMat, seamMat);
            BuildMinecart(zone.transform, "Minecart_Beta", new Vector3(40.5f, 0.08f, 0f), woodMat, metalMat, seamMat);

            // Mining Props: Pickaxes leaning against crates & Yellow Hardhats
            BuildMinerSupplyStation(zone.transform, "MinerCrate_A", new Vector3(24.5f, 0f, -4.6f), woodMat, metalMat, hardhatMat);
            BuildMinerSupplyStation(zone.transform, "MinerCrate_B", new Vector3(35.5f, 0f, 5.2f), woodMat, metalMat, hardhatMat);

            // Glowing emerald jade veins protruding from dark cavern walls
            Vector3[] crystalSpots =
            {
                new Vector3(26.5f, 0.9f, 8.4f), new Vector3(34.0f, 1.1f, -8.5f),
                new Vector3(43.0f, 1.0f, 8.4f), new Vector3(46.2f, 1.2f, -3.5f),
                new Vector3(46.2f, 1.0f, 4.2f)
            };
            for (int i = 0; i < crystalSpots.Length; i++)
            {
                CreatePart(PrimitiveType.Cube, $"JadeSeamCrystal_{i}", zone.transform, crystalSpots[i], Quaternion.Euler(12f, i * 48f, -14f), new Vector3(0.55f, 1.95f, 0.55f), seamMat, removeCollider: false);
            }

            BuildOutcropNode("LaoKeng_Outcrop_1", new Vector3(28.5f, 0f, -6.6f), Quaternion.Euler(0f, 50f, 0f), 3101, ValleyZoneId.OldMineLaoKeng, "Lao Keng Gallery Vein", oldMineData, mineRockMat, brassMat, lanternMat);
            BuildOutcropNode("LaoKeng_Outcrop_2", new Vector3(37.5f, 0f, 6.4f), Quaternion.Euler(0f, 185f, 0f), 3102, ValleyZoneId.OldMineLaoKeng, "Mo-Sha Obsidian Seam", moShaData != null ? moShaData : oldMineData, mineRockMat, brassMat, lanternMat);
            BuildOutcropNode("LaoKeng_Outcrop_3", new Vector3(44.2f, 0f, -0.5f), Quaternion.Euler(0f, 305f, 0f), 3103, ValleyZoneId.OldMineLaoKeng, "Deep Imperial Chamber", oldMineData, mineRockMat, brassMat, lanternMat);
        }

        private static void BuildFloodedMineBarrier(
            Transform parent,
            Vector3 pos,
            Material darkWoodMat,
            Material floodWaterMat,
            Material mineRockMat,
            Material brassMat,
            Material lanternMat)
        {
            GameObject gateRoot = new GameObject("Gate_LaoKeng");
            gateRoot.transform.SetParent(parent, false);
            gateRoot.transform.position = pos;

            BoxCollider sealCol = gateRoot.AddComponent<BoxCollider>();
            sealCol.center = new Vector3(0f, 2.2f, 0f);
            sealCol.size = new Vector3(2.8f, 5.0f, 8.0f);

            GameObject lockedGroup = new GameObject("Locked_FloodedTunnel");
            lockedGroup.transform.SetParent(gateRoot.transform, false);

            // Rising murky floodwater blocking the sunken tunnel floor + heavy crossed timber barricade
            CreatePart(PrimitiveType.Cube, "FloodPool", lockedGroup.transform, new Vector3(0f, 1.15f, 0f), Quaternion.identity, new Vector3(3.2f, 2.3f, 7.0f), floodWaterMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "BarricadePlank_1", lockedGroup.transform, new Vector3(-1.35f, 1.35f, 0f), Quaternion.Euler(14f, 0f, 0f), new Vector3(0.22f, 0.28f, 6.8f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "BarricadePlank_2", lockedGroup.transform, new Vector3(-1.35f, 2.35f, 0f), Quaternion.Euler(-12f, 0f, 0f), new Vector3(0.22f, 0.28f, 6.8f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "MineLockPlaque", lockedGroup.transform, new Vector3(-1.50f, 1.85f, 0f), Quaternion.identity, new Vector3(0.18f, 0.65f, 1.1f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "SubmergedBoulders", lockedGroup.transform, new Vector3(0.3f, 0.6f, 0f), Quaternion.Euler(10f, 22f, 5f), new Vector3(2.0f, 1.2f, 4.5f), mineRockMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "WarningLantern", lockedGroup.transform, new Vector3(-1.55f, 2.95f, -2.5f), Quaternion.identity, new Vector3(0.2f, 0.24f, 0.2f), lanternMat, removeCollider: true);

            ValleyZoneGate gateComp = gateRoot.AddComponent<ValleyZoneGate>();
            SerializedObject so = new SerializedObject(gateComp);
            so.FindProperty("zoneId").enumValueIndex = (int)ValleyZoneId.OldMineLaoKeng;
            so.FindProperty("barrierStyle").enumValueIndex = (int)ValleyBarrierStyle.FloodedMineBlockade;
            so.FindProperty("lockedObstacleGroup").objectReferenceValue = lockedGroup;
            so.FindProperty("animatedObstacleRoot").objectReferenceValue = lockedGroup.transform;
            so.FindProperty("blockingCollider").objectReferenceValue = sealCol;
            so.ApplyModifiedProperties();
        }

        private static void BuildMinecart(Transform parent, string name, Vector3 pos, Material woodMat, Material metalMat, Material seamMat)
        {
            GameObject cart = new GameObject(name);
            cart.transform.SetParent(parent, false);
            cart.transform.position = pos;

            CreatePart(PrimitiveType.Cube, "CartTub", cart.transform, new Vector3(0f, 0.62f, 0f), Quaternion.identity, new Vector3(1.55f, 0.72f, 0.96f), metalMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "CartTrim", cart.transform, new Vector3(0f, 0.98f, 0f), Quaternion.identity, new Vector3(1.62f, 0.08f, 1.04f), woodMat, removeCollider: true);
            for (int w = 0; w < 4; w++)
            {
                float wx = w < 2 ? -0.52f : 0.52f;
                float wz = (w % 2 == 0) ? -0.48f : 0.48f;
                CreatePart(PrimitiveType.Cylinder, $"Wheel_{w}", cart.transform, new Vector3(wx, 0.20f, wz), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.32f, 0.06f, 0.32f), metalMat, removeCollider: true);
            }
            // Jade ore pile inside cart
            CreatePart(PrimitiveType.Cube, "OreA", cart.transform, new Vector3(-0.25f, 1.05f, 0.08f), Quaternion.Euler(22f, 35f, 12f), new Vector3(0.45f, 0.42f, 0.45f), seamMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "OreB", cart.transform, new Vector3(0.28f, 1.02f, -0.10f), Quaternion.Euler(-15f, 60f, 20f), new Vector3(0.38f, 0.36f, 0.38f), seamMat, removeCollider: true);
        }

        private static void BuildMinerSupplyStation(Transform parent, string name, Vector3 pos, Material woodMat, Material metalMat, Material hardhatMat)
        {
            GameObject crateGroup = new GameObject(name);
            crateGroup.transform.SetParent(parent, false);
            crateGroup.transform.position = pos;

            CreatePart(PrimitiveType.Cube, "SupplyCrate", crateGroup.transform, new Vector3(0f, 0.38f, 0f), Quaternion.identity, new Vector3(0.95f, 0.76f, 0.85f), woodMat, removeCollider: false);
            // Yellow miner's hardhat sitting cleanly on crate top
            CreatePart(PrimitiveType.Sphere, "MinerHardhat", crateGroup.transform, new Vector3(0.10f, 0.84f, 0.05f), Quaternion.identity, new Vector3(0.34f, 0.24f, 0.38f), hardhatMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "HardhatBrim", crateGroup.transform, new Vector3(0.10f, 0.78f, 0.05f), Quaternion.identity, new Vector3(0.40f, 0.02f, 0.44f), hardhatMat, removeCollider: true);

            // Pickaxe leaning beside crate
            GameObject pick = new GameObject("MinerPickaxe");
            pick.transform.SetParent(crateGroup.transform, false);
            pick.transform.localPosition = new Vector3(-0.56f, 0.48f, 0.10f);
            pick.transform.localRotation = Quaternion.Euler(0f, 18f, -18f);
            CreatePart(PrimitiveType.Cylinder, "Handle", pick.transform, Vector3.zero, Quaternion.identity, new Vector3(0.06f, 0.58f, 0.06f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "PickHead", pick.transform, new Vector3(0f, 0.50f, 0f), Quaternion.Euler(0f, 0f, 6f), new Vector3(0.66f, 0.09f, 0.08f), metalMat, removeCollider: true);
        }

        // =========================================================================
        // SHARED BRIDGE BUILDERS & VEGETATION
        // =========================================================================

        private static void BuildTrimmedTimberBridge(
            Transform parent,
            string name,
            Vector3 centerA,
            Vector3 centerB,
            float trimStart,
            float trimEnd,
            float width,
            Material woodMat,
            Material darkWoodMat,
            Material brassMat)
        {
            Vector3 flat = centerB - centerA;
            flat.y = 0f;
            Vector3 dir = flat.sqrMagnitude > 0.001f ? flat.normalized : Vector3.forward;
            BuildTimberBridge(parent, name, centerA + dir * trimStart, centerB - dir * trimEnd, width, woodMat, darkWoodMat, brassMat);
        }

        private static void BuildTimberBridge(
            Transform parent,
            string name,
            Vector3 startPos,
            Vector3 endPos,
            float width,
            Material woodMat,
            Material darkWoodMat,
            Material brassMat)
        {
            GameObject bridge = new GameObject(name);
            bridge.transform.SetParent(parent, false);

            Vector3 mid = (startPos + endPos) * 0.5f;
            Vector3 dir = endPos - startPos;
            float length = dir.magnitude;
            bridge.transform.localPosition = mid;
            bridge.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);

            float railLen = Mathf.Max(0.4f, length - 0.50f);
            CreatePart(PrimitiveType.Cube, "Deck", bridge.transform, Vector3.zero, Quaternion.identity, new Vector3(width, 0.16f, length), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Rail_L", bridge.transform, new Vector3(-width * 0.46f, 0.55f, 0f), Quaternion.identity, new Vector3(0.10f, 0.10f, railLen), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Rail_R", bridge.transform, new Vector3(width * 0.46f, 0.55f, 0f), Quaternion.identity, new Vector3(0.10f, 0.10f, railLen), darkWoodMat, removeCollider: false);

            int posts = Mathf.Max(2, Mathf.RoundToInt(length / 3.2f) + 1);
            for (int p = 0; p < posts; p++)
            {
                float z = Mathf.Lerp(-length * 0.44f, length * 0.44f, p / (float)(posts - 1));
                CreatePart(PrimitiveType.Cube, $"Post_L_{p}", bridge.transform, new Vector3(-width * 0.46f, 0.45f, z), Quaternion.identity, new Vector3(0.14f, 1.05f, 0.14f), brassMat, removeCollider: true);
                CreatePart(PrimitiveType.Cube, $"Post_R_{p}", bridge.transform, new Vector3(width * 0.46f, 0.45f, z), Quaternion.identity, new Vector3(0.14f, 1.05f, 0.14f), brassMat, removeCollider: true);
            }
        }

        private static void BuildTrimmedSuspensionBridge(
            Transform parent,
            string name,
            Vector3 centerA,
            Vector3 centerB,
            float trimStart,
            float trimEnd,
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material lanternMat)
        {
            Vector3 flat = centerB - centerA;
            flat.y = 0f;
            Vector3 dir = flat.sqrMagnitude > 0.001f ? flat.normalized : Vector3.forward;
            BuildSuspensionBridge(parent, name, centerA + dir * trimStart, centerB - dir * trimEnd, woodMat, darkWoodMat, brassMat, lanternMat);
        }

        private static void BuildSuspensionBridge(
            Transform parent,
            string name,
            Vector3 startPos,
            Vector3 endPos,
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material lanternMat)
        {
            GameObject bridge = new GameObject(name);
            bridge.transform.SetParent(parent, false);

            const float width = 2.5f;
            float flatLen = Vector3.Distance(startPos, endPos);
            int plankCount = Mathf.Max(10, Mathf.RoundToInt(flatLen * 2.1f));

            // Tall timber anchor pylons with miniature night-reactive lanterns at start & end
            Vector3 dir = (endPos - startPos).normalized;
            Quaternion alignRot = Quaternion.LookRotation(dir, Vector3.up);
            Vector3 right = Vector3.Cross(Vector3.up, new Vector3(dir.x, 0f, dir.z)).normalized;
            BuildSuspensionPylon(bridge.transform, "Pylon_Start", startPos, alignRot, width, darkWoodMat, brassMat, lanternMat);
            BuildSuspensionPylon(bridge.transform, "Pylon_End", endPos, alignRot, width, darkWoodMat, brassMat, lanternMat);

            // Smooth stepped planks + vertical rope hangers parented cleanly to bridge (unscaled)
            for (int i = 0; i < plankCount; i++)
            {
                float t = (i + 0.5f) / plankCount;
                float sag = -Mathf.Sin(t * Mathf.PI) * 0.28f;
                Vector3 plankPos = Vector3.Lerp(startPos, endPos, t) + Vector3.up * sag;
                CreatePart(PrimitiveType.Cube, $"Plank_{i}", bridge.transform, plankPos, alignRot, new Vector3(width, 0.12f, 0.42f), woodMat, removeCollider: true);
                if (i % 3 == 0)
                {
                    float tieHeight = Mathf.Max(0.25f, 0.92f - sag);
                    Vector3 tieCenterOffset = Vector3.up * (0.46f - sag * 0.5f);
                    CreatePart(PrimitiveType.Cube, $"RopeTie_L_{i}", bridge.transform, plankPos - right * (width * 0.46f) + tieCenterOffset, alignRot, new Vector3(0.045f, tieHeight, 0.045f), brassMat, removeCollider: true);
                    CreatePart(PrimitiveType.Cube, $"RopeTie_R_{i}", bridge.transform, plankPos + right * (width * 0.46f) + tieCenterOffset, alignRot, new Vector3(0.045f, tieHeight, 0.045f), brassMat, removeCollider: true);
                }
            }

            // Smooth walkable deck BoxCollider + invisible safety rail colliders spanning start->end
            GameObject spanHolder = new GameObject("BridgeWalkSpan");
            spanHolder.transform.SetParent(bridge.transform, false);
            spanHolder.transform.position = (startPos + endPos) * 0.5f - Vector3.up * 0.10f;
            spanHolder.transform.rotation = alignRot;

            CreatePart(PrimitiveType.Cube, "DeckCollider", spanHolder.transform, Vector3.zero, Quaternion.identity, new Vector3(width, 0.24f, flatLen), woodMat, removeCollider: false).GetComponent<Renderer>().enabled = false;
            CreatePart(PrimitiveType.Cube, "Cable_L", spanHolder.transform, new Vector3(-width * 0.46f, 0.92f, 0f), Quaternion.identity, new Vector3(0.07f, 0.07f, flatLen), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Cable_R", spanHolder.transform, new Vector3(width * 0.46f, 0.92f, 0f), Quaternion.identity, new Vector3(0.07f, 0.07f, flatLen), darkWoodMat, removeCollider: true);

            float guardLen = Mathf.Max(0.5f, flatLen - 0.85f);
            GameObject guardL = CreatePart(PrimitiveType.Cube, "SafetyGuard_L", spanHolder.transform, new Vector3(-width * 0.50f, 0.65f, 0f), Quaternion.identity, new Vector3(0.14f, 1.35f, guardLen), darkWoodMat, removeCollider: false);
            guardL.GetComponent<Renderer>().enabled = false;
            GameObject guardR = CreatePart(PrimitiveType.Cube, "SafetyGuard_R", spanHolder.transform, new Vector3(width * 0.50f, 0.65f, 0f), Quaternion.identity, new Vector3(0.14f, 1.35f, guardLen), darkWoodMat, removeCollider: false);
            guardR.GetComponent<Renderer>().enabled = false;
        }

        private static void BuildSuspensionPylon(Transform parent, string name, Vector3 pos, Quaternion rot, float width, Material darkWoodMat, Material brassMat, Material lanternMat)
        {
            GameObject p = new GameObject(name);
            p.transform.SetParent(parent, false);
            p.transform.position = pos;
            p.transform.rotation = rot;
            CreatePart(PrimitiveType.Cube, "Post_L", p.transform, new Vector3(-width * 0.46f, 0.72f, 0f), Quaternion.identity, new Vector3(0.20f, 1.65f, 0.20f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Post_R", p.transform, new Vector3(width * 0.46f, 0.72f, 0f), Quaternion.identity, new Vector3(0.20f, 1.65f, 0.20f), darkWoodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Cap_L", p.transform, new Vector3(-width * 0.46f, 1.58f, 0f), Quaternion.identity, new Vector3(0.25f, 0.12f, 0.25f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Cap_R", p.transform, new Vector3(width * 0.46f, 1.58f, 0f), Quaternion.identity, new Vector3(0.25f, 0.12f, 0.25f), brassMat, removeCollider: true);

            // Miniature hanging pylon lanterns illuminating bridge crossings at night
            CreatePart(PrimitiveType.Cube, "PylonLanternArm_L", p.transform, new Vector3(-width * 0.46f + 0.18f, 1.46f, 0f), Quaternion.identity, new Vector3(0.32f, 0.06f, 0.06f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "PylonLanternArm_R", p.transform, new Vector3(width * 0.46f - 0.18f, 1.46f, 0f), Quaternion.identity, new Vector3(0.32f, 0.06f, 0.06f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "PylonLantern_L", p.transform, new Vector3(-width * 0.46f + 0.28f, 1.32f, 0f), Quaternion.identity, new Vector3(0.14f, 0.18f, 0.14f), lanternMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "PylonLantern_R", p.transform, new Vector3(width * 0.46f - 0.28f, 1.32f, 0f), Quaternion.identity, new Vector3(0.14f, 0.18f, 0.14f), lanternMat, removeCollider: true);

            GameObject lObj = new GameObject("PylonBridgeLanternLight");
            lObj.transform.SetParent(p.transform, false);
            lObj.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            Light l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.78f, 0.46f);
            l.intensity = 2.6f;
            l.range = 6.5f;
            l.shadows = LightShadows.None;
        }

        private static void AddVineArch(Transform parent, string name, Vector3 pos, Quaternion rot, Material woodMat, Material darkWoodMat, Material brassMat, Material vineMat, Material lanternMat)
        {
            GameObject arch = new GameObject(name);
            arch.transform.SetParent(parent, false);
            arch.transform.position = pos;
            arch.transform.rotation = rot;

            // Twin grounded timber columns reaching riverbed/bank cleanly outside the 2.4m bridge deck
            CreatePart(PrimitiveType.Cube, "ArchPost_L", arch.transform, new Vector3(-1.55f, 0.55f, 0f), Quaternion.identity, new Vector3(0.22f, 4.70f, 0.22f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "ArchPost_R", arch.transform, new Vector3(1.55f, 0.55f, 0f), Quaternion.identity, new Vector3(0.22f, 4.70f, 0.22f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "PostCap_L", arch.transform, new Vector3(-1.55f, 2.94f, 0f), Quaternion.identity, new Vector3(0.28f, 0.12f, 0.28f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "PostCap_R", arch.transform, new Vector3(1.55f, 2.94f, 0f), Quaternion.identity, new Vector3(0.28f, 0.12f, 0.28f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Brace_L", arch.transform, new Vector3(-1.26f, 2.52f, 0f), Quaternion.Euler(0f, 0f, -45f), new Vector3(0.14f, 0.75f, 0.14f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Brace_R", arch.transform, new Vector3(1.26f, 2.52f, 0f), Quaternion.Euler(0f, 0f, 45f), new Vector3(0.14f, 0.75f, 0.14f), woodMat, removeCollider: true);

            CreatePart(PrimitiveType.Cube, "ArchBeam", arch.transform, new Vector3(0f, 2.85f, 0f), Quaternion.identity, new Vector3(3.4f, 0.20f, 0.22f), woodMat, removeCollider: true);
            for (int v = 0; v < 5; v++)
            {
                float vx = -1.1f + v * 0.55f;
                float len = 0.65f + (v % 3) * 0.28f;
                CreatePart(PrimitiveType.Cube, $"VineStrand_{v}", arch.transform, new Vector3(vx, 2.75f - len * 0.5f, 0.12f), Quaternion.identity, new Vector3(0.09f, len, 0.09f), vineMat, removeCollider: true);
            }
            CreatePart(PrimitiveType.Cube, "VineLantern", arch.transform, new Vector3(0f, 2.52f, 0f), Quaternion.identity, new Vector3(0.18f, 0.22f, 0.18f), lanternMat, removeCollider: true);

            GameObject lObj = new GameObject("VineArchLanternLight");
            lObj.transform.SetParent(arch.transform, false);
            lObj.transform.localPosition = new Vector3(0f, 2.40f, 0f);
            Light l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.80f, 0.50f);
            l.intensity = 2.6f;
            l.range = 6.5f;
            l.shadows = LightShadows.None;
        }

        private static void BuildOutcropNode(
            string name,
            Vector3 pos,
            Quaternion rot,
            int meshSeed,
            ValleyZoneId zoneId,
            string displayName,
            RockData rockData,
            Material moundMat,
            Material metalMat,
            Material lanternMat)
        {
            GameObject existing = GameObject.Find(name);
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject quarry = new GameObject(name);
            quarry.transform.position = pos;
            quarry.transform.rotation = rot;

            GameObject mound = new GameObject("RockMound");
            mound.transform.SetParent(quarry.transform, false);
            mound.transform.localPosition = new Vector3(0f, 0.05f, 0f);

            MeshFilter qmf = mound.AddComponent<MeshFilter>();
            MeshRenderer qmr = mound.AddComponent<MeshRenderer>();
            MeshCollider qmc = mound.AddComponent<MeshCollider>();
            Mesh outcropMesh = LowPolyMeshGenerator.GenerateQuarryRockOutcrop(meshSeed);
            qmf.sharedMesh = outcropMesh;
            qmc.sharedMesh = outcropMesh;
            qmr.sharedMaterial = moundMat;

            for (int i = 0; i < 3; i++)
            {
                float ang = i * 2.1f;
                GameObject qb = new GameObject($"QuarryBoulder_{i}");
                qb.transform.SetParent(quarry.transform, false);
                qb.transform.localPosition = new Vector3(Mathf.Cos(ang) * 1.45f, 0.1f, Mathf.Sin(ang) * 1.45f);
                MeshFilter bmf = qb.AddComponent<MeshFilter>();
                MeshRenderer bmr = qb.AddComponent<MeshRenderer>();
                bmf.sharedMesh = LowPolyMeshGenerator.GenerateLowPolyBoulder(meshSeed + 30 + i, 0.42f);
                bmr.sharedMaterial = moundMat;
            }

            ConfigureMiningNode(quarry, zoneId, displayName, rockData, metalMat, lanternMat);
        }

        private static void ConfigureMiningNode(
            GameObject quarry,
            ValleyZoneId zoneId,
            string displayName,
            RockData rockData,
            Material crystalMat,
            Material lanternMat)
        {
            Transform spawnPt = quarry.transform.Find("RockSpawnPoint");
            if (spawnPt == null)
            {
                GameObject sp = new GameObject("RockSpawnPoint");
                sp.transform.SetParent(quarry.transform, false);
                sp.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                spawnPt = sp.transform;
            }

            Transform oldBeacon = quarry.transform.Find("HotspotBeacon");
            if (oldBeacon != null) Object.DestroyImmediate(oldBeacon.gameObject);

            GameObject beacon = new GameObject("HotspotBeacon");
            beacon.transform.SetParent(quarry.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 2.35f, 0f);

            GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "HotspotCrystal";
            crystal.transform.SetParent(beacon.transform, false);
            crystal.transform.localRotation = Quaternion.Euler(45f, 35f, 45f);
            crystal.transform.localScale = new Vector3(0.30f, 0.44f, 0.30f);
            Object.DestroyImmediate(crystal.GetComponent<Collider>());
            MeshRenderer crystalRenderer = crystal.GetComponent<MeshRenderer>();
            crystalRenderer.sharedMaterial = lanternMat != null ? lanternMat : crystalMat;

            GameObject lightObj = new GameObject("HotspotLight");
            lightObj.transform.SetParent(beacon.transform, false);
            Light beaconLight = lightObj.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.intensity = 3.4f;
            beaconLight.range = 4.6f;
            beaconLight.shadows = LightShadows.None;

            beacon.SetActive(false);

            if (!quarry.TryGetComponent<NetworkObject>(out _)) quarry.AddComponent<NetworkObject>();
            MiningPile pile = quarry.GetComponent<MiningPile>() ?? quarry.AddComponent<MiningPile>();

            SerializedObject so = new SerializedObject(pile);
            if (rockData != null) so.FindProperty("rawRockData").objectReferenceValue = rockData;
            so.FindProperty("rockSpawnPoint").objectReferenceValue = spawnPt;
            so.FindProperty("zoneId").enumValueIndex = (int)zoneId;
            so.FindProperty("nodeDisplayName").stringValue = displayName;
            so.FindProperty("hotspotBeaconRoot").objectReferenceValue = beacon;
            so.FindProperty("hotspotBeaconLight").objectReferenceValue = beaconLight;
            so.FindProperty("hotspotCrystalRenderer").objectReferenceValue = crystalRenderer;
            so.ApplyModifiedProperties();
        }

        private static void RebuildCourtyardFoliageAndMountains(
            Material woodMat,
            Material canopyMat,
            Material stoneMat,
            Material grassMat)
        {
            GameObject dressing = GameObject.Find("VisualDressing_Bazaar");
            if (dressing != null)
            {
                for (int i = dressing.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = dressing.transform.GetChild(i);
                    string n = child.name;
                    if (n == "Carpet_01")
                    {
                        // Merchant rug right in front of East TraderStall
                        child.position = new Vector3(10.0f, 0.01f, 4.5f);
                        child.rotation = Quaternion.Euler(0f, 65f, 0f);
                    }
                    else if (n.StartsWith("House_01"))
                    {
                        child.position = new Vector3(13.8f, 0.0f, 12.2f);
                        child.rotation = Quaternion.Euler(0f, -138f, 0f);
                    }
                    else if (n.StartsWith("Floor_01") || n == "Pointer_01" || n.StartsWith("Barrel") || n.StartsWith("FlowerPot") || n.StartsWith("Furniture"))
                    {
                        Object.DestroyImmediate(child.gameObject);
                    }
                }
            }

            GameObject oldVeg = GameObject.Find("Environment_Vegetation");
            if (oldVeg != null) Object.DestroyImmediate(oldVeg);

            GameObject vegRoot = new GameObject("Environment_Vegetation");
            var rng = new System.Random(888);
            int idx = 0;

            // Zone 1 Lush Perimeter Trees, Bushes & Boulders strictly around outer edge (clear of House_01_LITE, passes & hubs)
            float[] edgeAngles = { 14f, 60f, 118f, 144f, 165f, 198f, 248f, 296f, 326f, 348f };
            for (int i = 0; i < edgeAngles.Length; i++)
            {
                float rad = edgeAngles[i] * Mathf.Deg2Rad;
                float r = 16.4f + (i % 2) * 0.8f;
                float x = Mathf.Cos(rad) * r;
                float z = Mathf.Sin(rad) * r;
                float y = LowPolyMeshGenerator.EvaluateExpandedValleyHeight(x, z);

                if (i % 2 == 0) CreatePineTree(vegRoot.transform, $"YardPine_{i}", new Vector3(x, y, z), 700 + i, 4.8f, woodMat, canopyMat);
                else CreateDeciduousTree(vegRoot.transform, $"YardOak_{i}", new Vector3(x, y, z), 730 + i, 4.1f, woodMat, grassMat);

                CreateBush(vegRoot.transform, $"YardBush_{i}", new Vector3(x * 0.93f - Mathf.Sin(rad) * 0.9f, y, z * 0.93f + Mathf.Cos(rad) * 0.9f), 760 + i, 0.68f, canopyMat);
                CreateDecorationBoulder(vegRoot.transform, $"YardStone_{i}", new Vector3(x * 0.96f + Mathf.Sin(rad) * 1.1f, y + 0.14f, z * 0.96f - Mathf.Cos(rad) * 1.1f), 790 + i, 0.50f, stoneMat);
            }

            // Outer Mountain Rim Trees crowning the impassable cliffs
            for (int ring = 0; ring < 36; ring++)
            {
                float angle = (ring / 36f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.12f;
                float radius = 23.0f + (float)rng.NextDouble() * 24.0f;
                float wx = Mathf.Cos(angle) * radius;
                float wz = Mathf.Sin(angle) * radius;

                // Keep the 3 expansion zones themselves clear of rim clutter
                if (wx < -16f && Mathf.Abs(wz) < 18.5f) continue;
                if (wx > 16f && Mathf.Abs(wz) < 14.5f) continue;
                if (Mathf.Abs(wx) < 22f && wz > 17f) continue;

                float wy = LowPolyMeshGenerator.EvaluateExpandedValleyHeight(wx, wz);
                idx++;
                if (idx % 2 == 0)
                {
                    CreatePineTree(vegRoot.transform, $"MountainPine_{idx}", new Vector3(wx, wy, wz), 800 + idx, 5.2f + (float)rng.NextDouble() * 1.6f, woodMat, canopyMat);
                }
                else
                {
                    CreateDeciduousTree(vegRoot.transform, $"MountainOak_{idx}", new Vector3(wx, wy, wz), 850 + idx, 4.2f + (float)rng.NextDouble() * 1.1f, woodMat, grassMat);
                }
            }
        }

        private static GameObject CreatePineTree(Transform parent, string name, Vector3 pos, int seed, float height, Material trunkMat, Material foliageMat)
        {
            GameObject t = new GameObject(name);
            t.transform.SetParent(parent, false);
            t.transform.position = pos;
            t.transform.rotation = Quaternion.Euler(0f, seed * 37f, 0f);
            MeshFilter mf = t.AddComponent<MeshFilter>();
            MeshRenderer mr = t.AddComponent<MeshRenderer>();
            mf.sharedMesh = LowPolyMeshGenerator.GeneratePineTree(seed, height);
            mr.sharedMaterials = new[] { trunkMat, foliageMat };
            CapsuleCollider trunkCol = t.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, height * 0.36f, 0f);
            trunkCol.radius = Mathf.Clamp(height * 0.085f, 0.28f, 0.48f);
            trunkCol.height = height * 0.72f;
            trunkCol.direction = 1;
            return t;
        }

        private static GameObject CreateDeciduousTree(Transform parent, string name, Vector3 pos, int seed, float height, Material trunkMat, Material foliageMat)
        {
            GameObject t = new GameObject(name);
            t.transform.SetParent(parent, false);
            t.transform.position = pos;
            t.transform.rotation = Quaternion.Euler(0f, seed * 53f, 0f);
            MeshFilter mf = t.AddComponent<MeshFilter>();
            MeshRenderer mr = t.AddComponent<MeshRenderer>();
            mf.sharedMesh = LowPolyMeshGenerator.GenerateDeciduousTree(seed, height);
            mr.sharedMaterials = new[] { trunkMat, foliageMat };
            CapsuleCollider trunkCol = t.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, height * 0.36f, 0f);
            trunkCol.radius = Mathf.Clamp(height * 0.095f, 0.30f, 0.50f);
            trunkCol.height = height * 0.72f;
            trunkCol.direction = 1;
            return t;
        }

        private static void CreateBush(Transform parent, string name, Vector3 pos, int seed, float radius, Material mat)
        {
            GameObject b = new GameObject(name);
            b.transform.SetParent(parent, false);
            b.transform.position = pos;
            MeshFilter mf = b.AddComponent<MeshFilter>();
            MeshRenderer mr = b.AddComponent<MeshRenderer>();
            mf.sharedMesh = LowPolyMeshGenerator.GenerateLowPolyBush(seed, radius);
            mr.sharedMaterial = mat;
        }

        private static void BuildCourtyardPerimeterLanterns(Material darkWoodMat, Material brassMat, Material lanternMat)
        {
            const string groupName = "Courtyard_PerimeterLanterns";
            GameObject existing = GameObject.Find(groupName);
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = new GameObject(groupName);

            AddZoneLanternPost(root.transform, "CourtyardLantern_W_N", new Vector3(-9.2f, 0f, 1.85f), 90f, darkWoodMat, brassMat, lanternMat);
            AddZoneLanternPost(root.transform, "CourtyardLantern_W_S", new Vector3(-9.2f, 0f, -1.85f), -90f, darkWoodMat, brassMat, lanternMat);

            AddZoneLanternPost(root.transform, "CourtyardLantern_N_W", new Vector3(-1.85f, 0f, 9.4f), 0f, darkWoodMat, brassMat, lanternMat);
            AddZoneLanternPost(root.transform, "CourtyardLantern_N_E", new Vector3(1.85f, 0f, 9.4f), 180f, darkWoodMat, brassMat, lanternMat);

            AddZoneLanternPost(root.transform, "CourtyardLantern_E_N", new Vector3(9.2f, 0f, 1.85f), 90f, darkWoodMat, brassMat, lanternMat);
            AddZoneLanternPost(root.transform, "CourtyardLantern_E_S", new Vector3(9.2f, 0f, -1.85f), -90f, darkWoodMat, brassMat, lanternMat);

            AddZoneLanternPost(root.transform, "CourtyardLantern_S_W", new Vector3(-1.85f, 0f, -9.2f), 0f, darkWoodMat, brassMat, lanternMat);
            AddZoneLanternPost(root.transform, "CourtyardLantern_S_E", new Vector3(1.85f, 0f, -9.2f), 180f, darkWoodMat, brassMat, lanternMat);
        }

        private static void ReplaceCylinderColliderWithMeshCollider(GameObject go)
        {
            if (go == null) return;
            if (go.TryGetComponent<CapsuleCollider>(out var cap))
            {
                Object.DestroyImmediate(cap);
            }
            if (go.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
            {
                if (!go.TryGetComponent<MeshCollider>(out var mc))
                {
                    mc = go.AddComponent<MeshCollider>();
                }
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = true;
            }
        }

        private static void AddZoneLanternPost(Transform parent, string name, Vector3 pos, Material darkWoodMat, Material brassMat, Material lanternMat)
        {
            AddZoneLanternPost(parent, name, pos, 0f, darkWoodMat, brassMat, lanternMat);
        }

        private static void AddZoneLanternPost(Transform parent, string name, Vector3 pos, float yawDeg, Material darkWoodMat, Material brassMat, Material lanternMat)
        {
            GameObject post = new GameObject(name);
            post.transform.SetParent(parent, false);
            post.transform.localPosition = pos;
            post.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            CreatePart(PrimitiveType.Cube, "Post", post.transform, new Vector3(0f, 1.35f, 0f), Quaternion.identity, new Vector3(0.14f, 2.7f, 0.14f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "Arm", post.transform, new Vector3(0.24f, 2.55f, 0f), Quaternion.identity, new Vector3(0.55f, 0.10f, 0.10f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Lantern", post.transform, new Vector3(0.45f, 2.32f, 0f), Quaternion.identity, new Vector3(0.18f, 0.24f, 0.18f), lanternMat, removeCollider: true);

            GameObject lObj = new GameObject("ZoneLanternLight");
            lObj.transform.SetParent(post.transform, false);
            lObj.transform.localPosition = new Vector3(0.45f, 2.24f, 0f);
            Light l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.80f, 0.52f);
            l.intensity = 3.1f;
            l.range = 6.5f;
            l.shadows = LightShadows.None;
        }

        private static void CreateDecorationBoulder(Transform parent, string name, Vector3 pos, int seed, float radius, Material mat)
        {
            GameObject b = new GameObject(name);
            b.transform.SetParent(parent, false);
            b.transform.localPosition = pos;
            MeshFilter mf = b.AddComponent<MeshFilter>();
            MeshRenderer mr = b.AddComponent<MeshRenderer>();
            mf.sharedMesh = LowPolyMeshGenerator.GenerateLowPolyBoulder(seed, radius);
            mr.sharedMaterial = mat;
        }

        private static void MoveRoot(string objectName, Vector3 targetPos, Quaternion targetRot)
        {
            GameObject go = GameObject.Find(objectName);
            if (go == null) return;
            go.transform.position = targetPos;
            go.transform.rotation = targetRot;
        }

        private static Light FindSceneDirectionalLight()
        {
            Light[] lights = Object.FindObjectsByType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional) return lights[i];
            }
            return null;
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

            if (removeCollider && go.TryGetComponent<Collider>(out Collider col))
            {
                Object.DestroyImmediate(col);
            }

            if (mat != null && go.TryGetComponent<Renderer>(out Renderer r))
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

        private static Material EnsureUrpLitMaterial(string path, Color baseColor, float smoothness, float metallic, Color? emission = null)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(litShader);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material EnsureTransparentWaterMaterial(string path, Color waterColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(litShader);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetColor("_BaseColor", waterColor);
            mat.SetFloat("_Smoothness", 0.85f);
            mat.renderQueue = 3000;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
#endif
