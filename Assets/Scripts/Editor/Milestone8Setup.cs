#if UNITY_EDITOR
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
    /// Editor automation for Milestone 8:
    /// - Re-layouts the Starter Courtyard with spacious 3.5–4.5m walkways and logical activity grouping
    ///   (Craft Hub + Trophies North, Market/Upgrades/Quests/TimeBell East, VIP Auction South, 3 Starter Quarries West).
    /// - Expands terrain to a ~115m x 115m single-scene valley with 3 seamlessly connected unlockable zones:
    ///   West Hpakant Riverbed, North Highland Mountain Quarry, and East Old Mine Lao Keng Vault.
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
            Debug.Log("<color=green><b>[SeekingForJade]</b></color> Milestone 8 Expanded Valley, Spacious Courtyard, Trophy Showcase & Day/Night Time Bell configured!");
        }

        public static void SetupMilestone8()
        {
            Material woodMat = LoadMaterial("Assets/Materials/M_Stylized_Wood.mat", new Color(0.42f, 0.28f, 0.18f), 0.22f, 0f);
            Material darkWoodMat = LoadMaterial("Assets/Materials/M_Dark_Floor.mat", new Color(0.27f, 0.18f, 0.13f), 0.20f, 0f);
            Material metalMat = LoadMaterial("Assets/Materials/M_Stylized_Metal.mat", new Color(0.28f, 0.30f, 0.32f), 0.58f, 0.78f);
            Material brassMat = LoadMaterial("Assets/Materials/M_Stylized_Gold.mat", new Color(0.55f, 0.46f, 0.04f), 0.58f, 0.55f);
            Material canopyMat = LoadMaterial("Assets/Materials/M_Stylized_EmeraldCanopy.mat", new Color(0.10f, 0.29f, 0.21f), 0.26f, 0f);
            Material silkMat = LoadMaterial("Assets/Materials/M_Stylized_MerchantSilk.mat", new Color(0.09f, 0.31f, 0.20f), 0.25f, 0f);
            Material roofMat = LoadMaterial("Assets/Materials/M_Stylized_Roof.mat", new Color(0.52f, 0.26f, 0.16f), 0.20f, 0f);
            Material lanternMat = LoadMaterial("Assets/Materials/M_Stylized_Lantern.mat", new Color(0.80f, 0.58f, 0.24f), 0.35f, 0.10f);
            Material grassMat = LoadMaterial("Assets/Materials/M_Stylized_Grass.mat", new Color(0.32f, 0.54f, 0.28f), 0.14f, 0f);
            Material dirtMat = LoadMaterial("Assets/Materials/M_Stylized_DirtPath.mat", new Color(0.55f, 0.44f, 0.32f), 0.12f, 0f);
            Material stoneMat = EnsureUrpLitMaterial("Assets/Materials/M_ValleyStone.mat", new Color(0.38f, 0.39f, 0.41f), 0.18f, 0f);
            Material riverWaterMat = EnsureTransparentWaterMaterial("Assets/Materials/M_RiverWater.mat", new Color(0.14f, 0.54f, 0.58f, 0.80f));
            Material laoKengSeamMat = EnsureUrpLitMaterial("Assets/Materials/M_LaoKengSeam.mat", new Color(0.14f, 0.56f, 0.36f), 0.65f, 0.05f, new Color(0.05f, 0.28f, 0.16f));

            RockData riverData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/HpakantRiverBoulder.asset");
            RockData whiteSaltData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/WhiteSaltBoulder.asset");
            RockData mountainData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/MountainQuarryBoulder.asset");
            RockData oldMineData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/OldMineLaoKengBoulder.asset");
            RockData moShaData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/MoShaBlackBoulder.asset");

            EnsureCharacterControllerClimbSettings();
            RebuildExpandedTerrainAndPaths(grassMat, dirtMat);
            RepositionSpaciousCourtyard();
            SetupStarterQuarryNodes(dirtMat, metalMat, lanternMat, riverData, whiteSaltData);

            BuildTrophyShowcaseStand(
                new Vector3(-5.8f, 0f, 9.2f),
                Quaternion.Euler(0f, -25f, 0f),
                darkWoodMat,
                brassMat,
                canopyMat,
                lanternMat
            );

            BuildTimeBellStation(
                new Vector3(4.8f, 0f, -8.2f),
                Quaternion.Euler(0f, -35f, 0f),
                woodMat,
                darkWoodMat,
                roofMat,
                brassMat,
                lanternMat
            );

            EnsureWorldNetworkManagers();

            BuildRiverbedZone(woodMat, darkWoodMat, brassMat, lanternMat, dirtMat, stoneMat, riverWaterMat, riverData);
            BuildMountainQuarryZone(woodMat, darkWoodMat, brassMat, lanternMat, dirtMat, stoneMat, mountainData);
            BuildLaoKengZone(darkWoodMat, brassMat, lanternMat, dirtMat, stoneMat, laoKengSeamMat, oldMineData, moShaData);

            RebuildSpaciousVegetationAndDressing(woodMat, brassMat, canopyMat, stoneMat, grassMat, dirtMat);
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
            Mesh terrainMesh = LowPolyMeshGenerator.GenerateExpandedValleyTerrain(72, 1.6f);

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

            // Rebuild DirtPaths connecting all spacious courtyard hubs & the 3 expansion zones
            GameObject oldPaths = GameObject.Find("DirtPaths");
            if (oldPaths != null) Object.DestroyImmediate(oldPaths);

            GameObject pathsRoot = new GameObject("DirtPaths");
            AddPathSegment(pathsRoot.transform, "Path_WestToEastMain", dirtMat, 1.85f, new[]
            {
                new Vector3(-34.0f, 0f, 0f),
                new Vector3(-20.0f, 0f, 0f),
                new Vector3(-9.0f, 0f, 0f),
                new Vector3(0f, 0f, 0f),
                new Vector3(8.0f, 0f, 0f),
                new Vector3(20.0f, 0f, 0f),
                new Vector3(31.0f, 0f, 0f)
            });

            AddPathSegment(pathsRoot.transform, "Path_SouthToNorthPlateau", dirtMat, 1.75f, new[]
            {
                new Vector3(-1.6f, 0f, -9.2f),
                new Vector3(-0.4f, 0f, 0.5f),
                new Vector3(-1.2f, 0f, 5.2f),
                new Vector3(0f, 0f, 14.4f),
                new Vector3(0f, 0f, 18.0f),
                new Vector3(0f, 0f, 22.0f),
                new Vector3(0f, 0f, 26.5f),
                new Vector3(0f, 0f, 31.5f)
            });

            AddPathSegment(pathsRoot.transform, "Path_MarketPlazaLoop", dirtMat, 1.45f, new[]
            {
                new Vector3(4.8f, 0f, -8.2f),
                new Vector3(6.8f, 0f, -5.8f),
                new Vector3(7.2f, 0f, -2.4f),
                new Vector3(7.0f, 0f, 1.4f),
                new Vector3(5.4f, 0f, 4.8f)
            });

            AddPathSegment(pathsRoot.transform, "Path_WestQuarryEdge", dirtMat, 1.35f, new[]
            {
                new Vector3(-7.6f, 0f, -6.8f),
                new Vector3(-8.8f, 0f, -3.2f),
                new Vector3(-8.4f, 0f, 1.2f),
                new Vector3(-5.8f, 0f, 5.2f)
            });
        }

        private static void AddPathSegment(Transform parent, string name, Material mat, float width, Vector3[] rawWaypoints)
        {
            Vector3[] sampled = new Vector3[rawWaypoints.Length];
            for (int i = 0; i < rawWaypoints.Length; i++)
            {
                float h = LowPolyMeshGenerator.EvaluateExpandedValleyHeight(rawWaypoints[i].x, rawWaypoints[i].z);
                sampled[i] = new Vector3(rawWaypoints[i].x, Mathf.Max(-0.08f, h) + 0.02f, rawWaypoints[i].z);
            }

            GameObject seg = new GameObject(name);
            seg.transform.SetParent(parent, false);
            MeshFilter mf = seg.AddComponent<MeshFilter>();
            MeshRenderer mr = seg.AddComponent<MeshRenderer>();
            mf.sharedMesh = LowPolyMeshGenerator.GeneratePathRibbon(sampled, width);
            mr.sharedMaterial = mat;
        }

        private static void RepositionSpaciousCourtyard()
        {
            // Craft & Lapidary Hub (North Arc — all 5 processing stations grouped together cleanly)
            Vector3 oldBenchPos = Vector3.zero;
            GameObject oldBench = GameObject.Find("CuttingWorkbench");
            if (oldBench != null) oldBenchPos = oldBench.transform.position;

            Vector3 newBenchPos = new Vector3(-1.6f, 0f, 7.2f);
            Vector3 benchDelta = newBenchPos - oldBenchPos;

            MoveRoot("CuttingWorkbench", newBenchPos, Quaternion.Euler(0f, 0f, 0f));
            MoveRoot("WorkshopShelter", newBenchPos, Quaternion.Euler(0f, 0f, 0f));
            MoveRoot("WindowGrindingStation", new Vector3(-5.6f, 0f, 5.8f), Quaternion.Euler(0f, 150f, 0f));
            MoveRoot("BuffingWheelStation", new Vector3(-8.0f, 0f, 3.2f), Quaternion.Euler(0f, 120f, 0f));
            MoveRoot("CoreDrillingStation", new Vector3(2.2f, 0f, 6.8f), Quaternion.Euler(0f, -155f, 0f));
            MoveRoot("CarvingLatheStation", new Vector3(5.6f, 0f, 5.4f), Quaternion.Euler(0f, -132f, 0f));

            // Keep loose starter sample boulders resting on the relocated CuttingWorkbench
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

            // Market & Guild Plaza (East Side — Master Chen + Upgrade Bench + Quest Board grouped)
            MoveRoot("TraderStall", new Vector3(8.4f, 0f, 1.4f), Quaternion.Euler(0f, 90f, 0f));
            MoveRoot("UpgradeBenchStation", new Vector3(8.4f, 0f, -2.6f), Quaternion.Euler(0f, 90f, 0f));
            MoveRoot("QuestBoardStation", new Vector3(7.6f, 0f, -6.4f), Quaternion.Euler(0f, -52f, 0f));

            // Standalone VIP Auction Pavilion (South Terrace)
            MoveRoot("VipAuctionPavilion", new Vector3(-1.6f, 0f, -9.2f), Quaternion.Euler(0f, 8f, 0f));

            // Open Center Campfire & LobbyCamera framing the spacious bazaar
            MoveRoot("Campfire_Hearth", new Vector3(-0.4f, 0.05f, 1.8f), Quaternion.identity);
            MoveRoot("LobbyCamera", new Vector3(0f, 6.8f, -15.4f), Quaternion.Euler(24f, 0f, 0f));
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
                primary.transform.position = new Vector3(-9.2f, 0f, 0.8f);
                primary.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
                ConfigureMiningNode(primary, ValleyZoneId.StarterCourtyard, "North Yard Outcrop", riverData, metalMat, lanternMat);
            }

            BuildOutcropNode(
                "MiningQuarry_StarterB",
                new Vector3(-9.6f, 0f, -3.4f),
                Quaternion.Euler(0f, 85f, 0f),
                741,
                ValleyZoneId.StarterCourtyard,
                "West Yard Outcrop",
                whiteSaltData != null ? whiteSaltData : riverData,
                dirtMat,
                metalMat,
                lanternMat
            );

            BuildOutcropNode(
                "MiningQuarry_StarterC",
                new Vector3(-7.6f, 0f, -7.2f),
                Quaternion.Euler(0f, 145f, 0f),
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

            // Plinth bench & emerald velvet showcase runner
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

            // Twin showcase brass lantern posts flanking stand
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

            // Belfry frame + pitched cedar cap + hanging brass bell
            CreatePart(PrimitiveType.Cube, "BellBaseStone", root.transform, new Vector3(0f, 0.12f, 0f), Quaternion.identity, new Vector3(1.55f, 0.24f, 0.90f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "BellPost_L", root.transform, new Vector3(-0.56f, 1.32f, 0f), Quaternion.identity, new Vector3(0.14f, 2.30f, 0.14f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "BellPost_R", root.transform, new Vector3(0.56f, 1.32f, 0f), Quaternion.identity, new Vector3(0.14f, 2.30f, 0.14f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "BellCrossbeam", root.transform, new Vector3(0f, 2.35f, 0f), Quaternion.identity, new Vector3(1.42f, 0.14f, 0.18f), darkWoodMat, removeCollider: true);

            CreatePart(PrimitiveType.Cube, "BellRoof_F", root.transform, new Vector3(0f, 2.66f, 0.18f), Quaternion.Euler(26f, 0f, 0f), new Vector3(1.66f, 0.06f, 0.56f), roofMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "BellRoof_B", root.transform, new Vector3(0f, 2.66f, -0.18f), Quaternion.Euler(-26f, 0f, 0f), new Vector3(1.66f, 0.06f, 0.56f), roofMat, removeCollider: true);

            // Hanging brass bell + striker log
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

        private static void BuildRiverbedZone(
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material lanternMat,
            Material dirtMat,
            Material stoneMat,
            Material riverWaterMat,
            RockData riverData)
        {
            GameObject existing = GameObject.Find("Zone_HpakantRiverbed");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject zone = new GameObject("Zone_HpakantRiverbed");

            // Physical unlockable Wooden River Gate at (-14.4, 0, 0)
            BuildSwingGate(
                zone.transform,
                "Gate_Riverbed",
                new Vector3(-14.4f, 0f, 0f),
                Quaternion.Euler(0f, 90f, 0f),
                ValleyZoneId.HpakantRiverbed,
                woodMat,
                darkWoodMat,
                brassMat,
                lanternMat
            );

            // Turquoise low-poly shallow river channel at X = -27.5
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cube);
            water.name = "Riverbed_WaterPlane";
            water.transform.SetParent(zone.transform, false);
            water.transform.position = new Vector3(-27.5f, -0.18f, 0f);
            water.transform.localScale = new Vector3(5.8f, 0.06f, 22.0f);
            Object.DestroyImmediate(water.GetComponent<Collider>());
            water.GetComponent<Renderer>().sharedMaterial = riverWaterMat;

            // Cozy timber plank footbridge crossing the river
            GameObject bridge = new GameObject("Riverbed_TimberFootbridge");
            bridge.transform.SetParent(zone.transform, false);
            bridge.transform.position = new Vector3(-27.5f, 0.12f, 0f);
            CreatePart(PrimitiveType.Cube, "BridgeDeck", bridge.transform, Vector3.zero, Quaternion.identity, new Vector3(6.6f, 0.14f, 3.2f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "BridgeRail_N", bridge.transform, new Vector3(0f, 0.45f, 1.50f), Quaternion.identity, new Vector3(6.5f, 0.10f, 0.10f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "BridgeRail_S", bridge.transform, new Vector3(0f, 0.45f, -1.50f), Quaternion.identity, new Vector3(6.5f, 0.10f, 0.10f), darkWoodMat, removeCollider: false);
            AddZoneLanternPost(zone.transform, "RiverLantern_W", new Vector3(-23.8f, 0f, 1.8f), darkWoodMat, brassMat, lanternMat);
            AddZoneLanternPost(zone.transform, "RiverLantern_E", new Vector3(-31.2f, 0f, -1.8f), darkWoodMat, brassMat, lanternMat);

            // Smooth river cobbles along banks
            for (int i = 0; i < 6; i++)
            {
                float z = -7.5f + i * 3.0f;
                float x = (i % 2 == 0) ? -24.0f : -31.0f;
                CreateDecorationBoulder(zone.transform, $"RiverPebble_{i}", new Vector3(x, LowPolyMeshGenerator.EvaluateExpandedValleyHeight(x, z) + 0.12f, z), 210 + i, 0.42f, stoneMat);
            }

            // 3 RiverGravel outcrops
            BuildOutcropNode("Riverbed_Outcrop_1", new Vector3(-20.8f, 0f, -3.6f), Quaternion.Euler(0f, 25f, 0f), 1101, ValleyZoneId.HpakantRiverbed, "Riverbank Outcrop", riverData, dirtMat, brassMat, lanternMat);
            BuildOutcropNode("Riverbed_Outcrop_2", new Vector3(-23.2f, 0f, 4.0f), Quaternion.Euler(0f, 130f, 0f), 1102, ValleyZoneId.HpakantRiverbed, "Fording Shallow Vein", riverData, dirtMat, brassMat, lanternMat);
            BuildOutcropNode("Riverbed_Outcrop_3", new Vector3(-33.2f, 0f, -1.2f), Quaternion.Euler(0f, 260f, 0f), 1103, ValleyZoneId.HpakantRiverbed, "West Bank Cobble Mound", riverData, dirtMat, brassMat, lanternMat);
        }

        private static void BuildMountainQuarryZone(
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material lanternMat,
            Material dirtMat,
            Material stoneMat,
            RockData mountainData)
        {
            GameObject existing = GameObject.Find("Zone_HighlandQuarry");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject zone = new GameObject("Zone_HighlandQuarry");

            BuildSwingGate(
                zone.transform,
                "Gate_MountainQuarry",
                new Vector3(0f, 0f, 14.4f),
                Quaternion.identity,
                ValleyZoneId.HighlandMountainQuarry,
                woodMat,
                darkWoodMat,
                brassMat,
                lanternMat
            );

            // Ramp lanterns leading smoothly up from Z=15.5 to cliff plateau at Y=3.0m
            AddZoneLanternPost(zone.transform, "QuarryRampLantern_L", new Vector3(-3.4f, LowPolyMeshGenerator.EvaluateExpandedValleyHeight(-3.4f, 19.2f), 19.2f), darkWoodMat, brassMat, lanternMat);
            AddZoneLanternPost(zone.transform, "QuarryRampLantern_R", new Vector3(3.4f, LowPolyMeshGenerator.EvaluateExpandedValleyHeight(3.4f, 23.2f), 23.2f), darkWoodMat, brassMat, lanternMat);

            for (int i = 0; i < 6; i++)
            {
                float x = i < 3 ? -8.4f : 8.4f;
                float z = 25.5f + (i % 3) * 3.8f;
                CreateDecorationBoulder(zone.transform, $"CliffBoulder_{i}", new Vector3(x, LowPolyMeshGenerator.EvaluateExpandedValleyHeight(x, z) + 0.3f, z), 320 + i, 0.95f, stoneMat);
            }

            BuildOutcropNode("Quarry_Outcrop_1", new Vector3(-5.0f, 3.0f, 27.8f), Quaternion.Euler(0f, 40f, 0f), 2101, ValleyZoneId.HighlandMountainQuarry, "West Cliff Seam", mountainData, stoneMat, brassMat, lanternMat);
            BuildOutcropNode("Quarry_Outcrop_2", new Vector3(0.2f, 3.0f, 32.2f), Quaternion.Euler(0f, 165f, 0f), 2102, ValleyZoneId.HighlandMountainQuarry, "Highland Ridge Lode", mountainData, stoneMat, brassMat, lanternMat);
            BuildOutcropNode("Quarry_Outcrop_3", new Vector3(5.0f, 3.0f, 27.2f), Quaternion.Euler(0f, 290f, 0f), 2103, ValleyZoneId.HighlandMountainQuarry, "East Quarry Face", mountainData, stoneMat, brassMat, lanternMat);
        }

        private static void BuildLaoKengZone(
            Material darkWoodMat,
            Material brassMat,
            Material lanternMat,
            Material dirtMat,
            Material stoneMat,
            Material seamMat,
            RockData oldMineData,
            RockData moShaData)
        {
            GameObject existing = GameObject.Find("Zone_OldMineLaoKeng");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject zone = new GameObject("Zone_OldMineLaoKeng");

            // Heavy carved ancient stone slab seal gate at (14.4, 0, 0)
            BuildStoneSealGate(
                zone.transform,
                "Gate_LaoKeng",
                new Vector3(14.4f, 0f, 0f),
                Quaternion.Euler(0f, 90f, 0f),
                ValleyZoneId.OldMineLaoKeng,
                stoneMat,
                brassMat,
                seamMat
            );

            // Ancient jade seam crystal pillars flanking Lao Keng hollow
            Vector3[] crystalSpots =
            {
                new Vector3(20.5f, 0f, 5.2f),
                new Vector3(26.0f, 0f, -5.4f),
                new Vector3(31.8f, 0f, 4.4f),
                new Vector3(32.5f, 0f, -4.0f)
            };
            for (int i = 0; i < crystalSpots.Length; i++)
            {
                CreatePart(PrimitiveType.Cube, $"JadeSeamCrystal_{i}", zone.transform, crystalSpots[i] + Vector3.up * 0.9f, Quaternion.Euler(8f, i * 42f, -10f), new Vector3(0.55f, 1.85f, 0.55f), seamMat, removeCollider: false);
            }

            AddZoneLanternPost(zone.transform, "LaoKengLantern_A", new Vector3(19.5f, 0f, 2.2f), darkWoodMat, brassMat, lanternMat);
            AddZoneLanternPost(zone.transform, "LaoKengLantern_B", new Vector3(27.0f, 0f, -2.4f), darkWoodMat, brassMat, lanternMat);

            BuildOutcropNode("LaoKeng_Outcrop_1", new Vector3(21.2f, 0f, -3.6f), Quaternion.Euler(0f, 50f, 0f), 3101, ValleyZoneId.OldMineLaoKeng, "Lao Keng Ancient Vein", oldMineData, stoneMat, brassMat, lanternMat);
            BuildOutcropNode("LaoKeng_Outcrop_2", new Vector3(25.6f, 0f, 3.6f), Quaternion.Euler(0f, 185f, 0f), 3102, ValleyZoneId.OldMineLaoKeng, "Mo-Sha Obsidian Seam", moShaData != null ? moShaData : oldMineData, stoneMat, brassMat, lanternMat);
            BuildOutcropNode("LaoKeng_Outcrop_3", new Vector3(29.8f, 0f, -0.4f), Quaternion.Euler(0f, 305f, 0f), 3103, ValleyZoneId.OldMineLaoKeng, "Deep Imperial Seam", oldMineData, stoneMat, brassMat, lanternMat);
        }

        private static void BuildSwingGate(
            Transform parent,
            string name,
            Vector3 pos,
            Quaternion rot,
            ValleyZoneId zoneId,
            Material woodMat,
            Material darkWoodMat,
            Material brassMat,
            Material lanternMat)
        {
            GameObject gateRoot = new GameObject(name);
            gateRoot.transform.SetParent(parent, false);
            gateRoot.transform.position = pos;
            gateRoot.transform.rotation = rot;

            // Flanking arch posts & crossbeam
            CreatePart(PrimitiveType.Cube, "GatePost_L", gateRoot.transform, new Vector3(-2.3f, 1.45f, 0f), Quaternion.identity, new Vector3(0.28f, 2.9f, 0.28f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "GatePost_R", gateRoot.transform, new Vector3(2.3f, 1.45f, 0f), Quaternion.identity, new Vector3(0.28f, 2.9f, 0.28f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "GateHeader", gateRoot.transform, new Vector3(0f, 2.88f, 0f), Quaternion.identity, new Vector3(5.2f, 0.24f, 0.36f), woodMat, removeCollider: true);

            // Pivoted doors
            GameObject leftPivot = new GameObject("LeftDoorPivot");
            leftPivot.transform.SetParent(gateRoot.transform, false);
            leftPivot.transform.localPosition = new Vector3(-2.12f, 0f, 0f);
            CreatePart(PrimitiveType.Cube, "LeftDoorLeaf", leftPivot.transform, new Vector3(1.04f, 1.12f, 0f), Quaternion.identity, new Vector3(2.04f, 2.15f, 0.14f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "LeftDoorBand", leftPivot.transform, new Vector3(1.04f, 1.12f, 0f), Quaternion.identity, new Vector3(2.02f, 0.14f, 0.18f), brassMat, removeCollider: true);

            GameObject rightPivot = new GameObject("RightDoorPivot");
            rightPivot.transform.SetParent(gateRoot.transform, false);
            rightPivot.transform.localPosition = new Vector3(2.12f, 0f, 0f);
            CreatePart(PrimitiveType.Cube, "RightDoorLeaf", rightPivot.transform, new Vector3(-1.04f, 1.12f, 0f), Quaternion.identity, new Vector3(2.04f, 2.15f, 0.14f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "RightDoorBand", rightPivot.transform, new Vector3(-1.04f, 1.12f, 0f), Quaternion.identity, new Vector3(2.02f, 0.14f, 0.18f), brassMat, removeCollider: true);

            GameObject lockSign = CreatePart(PrimitiveType.Cube, "LockPlaque", gateRoot.transform, new Vector3(0f, 1.55f, 0f), Quaternion.identity, new Vector3(0.92f, 0.48f, 0.24f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "GateLantern", gateRoot.transform, new Vector3(0f, 2.52f, 0.22f), Quaternion.identity, new Vector3(0.18f, 0.22f, 0.18f), lanternMat, removeCollider: true);

            BoxCollider col = gateRoot.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.35f, 0f);
            col.size = new Vector3(4.6f, 2.7f, 0.65f);

            ValleyZoneGate gateComp = gateRoot.AddComponent<ValleyZoneGate>();
            SerializedObject so = new SerializedObject(gateComp);
            so.FindProperty("zoneId").enumValueIndex = (int)zoneId;
            so.FindProperty("leftDoor").objectReferenceValue = leftPivot.transform;
            so.FindProperty("rightDoor").objectReferenceValue = rightPivot.transform;
            so.FindProperty("blockingCollider").objectReferenceValue = col;
            so.FindProperty("lockSignVisual").objectReferenceValue = lockSign;
            so.FindProperty("isVerticalStoneSeal").boolValue = false;
            so.ApplyModifiedProperties();
        }

        private static void BuildStoneSealGate(
            Transform parent,
            string name,
            Vector3 pos,
            Quaternion rot,
            ValleyZoneId zoneId,
            Material stoneMat,
            Material brassMat,
            Material seamMat)
        {
            GameObject gateRoot = new GameObject(name);
            gateRoot.transform.SetParent(parent, false);
            gateRoot.transform.position = pos;
            gateRoot.transform.rotation = rot;

            CreatePart(PrimitiveType.Cube, "ArchPillar_L", gateRoot.transform, new Vector3(-2.35f, 1.65f, 0f), Quaternion.identity, new Vector3(0.55f, 3.3f, 0.65f), stoneMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "ArchPillar_R", gateRoot.transform, new Vector3(2.35f, 1.65f, 0f), Quaternion.identity, new Vector3(0.55f, 3.3f, 0.65f), stoneMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "ArchLintel", gateRoot.transform, new Vector3(0f, 3.35f, 0f), Quaternion.identity, new Vector3(5.6f, 0.48f, 0.72f), stoneMat, removeCollider: true);

            GameObject slab = CreatePart(PrimitiveType.Cube, "StoneSealSlab", gateRoot.transform, new Vector3(0f, 1.45f, 0f), Quaternion.identity, new Vector3(4.1f, 2.9f, 0.42f), stoneMat, removeCollider: true);
            GameObject lockGlyph = CreatePart(PrimitiveType.Cube, "LaoKengSealGlyph", gateRoot.transform, new Vector3(0f, 1.65f, 0f), Quaternion.identity, new Vector3(0.75f, 0.75f, 0.48f), seamMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "SealRingTrim", gateRoot.transform, new Vector3(0f, 3.12f, 0f), Quaternion.identity, new Vector3(1.2f, 0.14f, 0.78f), brassMat, removeCollider: true);

            BoxCollider col = gateRoot.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.5f, 0f);
            col.size = new Vector3(4.6f, 3.0f, 0.75f);

            ValleyZoneGate gateComp = gateRoot.AddComponent<ValleyZoneGate>();
            SerializedObject so = new SerializedObject(gateComp);
            so.FindProperty("zoneId").enumValueIndex = (int)zoneId;
            so.FindProperty("leftDoor").objectReferenceValue = slab.transform;
            so.FindProperty("blockingCollider").objectReferenceValue = col;
            so.FindProperty("lockSignVisual").objectReferenceValue = lockGlyph;
            so.FindProperty("isVerticalStoneSeal").boolValue = true;
            so.FindProperty("sealDropDistance").floatValue = 3.2f;
            so.ApplyModifiedProperties();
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

        private static void RebuildSpaciousVegetationAndDressing(
            Material woodMat,
            Material brassMat,
            Material canopyMat,
            Material stoneMat,
            Material grassMat,
            Material dirtMat)
        {
            // Keep courtyard completely clutter-free: relocate VisualDressing_Bazaar props cleanly to corners / beside relocated structures
            GameObject dressing = GameObject.Find("VisualDressing_Bazaar");
            if (dressing != null)
            {
                for (int i = dressing.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = dressing.transform.GetChild(i);
                    string n = child.name;
                    if (n == "Carpet_01")
                    {
                        // Merchant carpet in front of East TraderStall
                        child.position = new Vector3(6.8f, 0.01f, 1.4f);
                        child.rotation = Quaternion.Euler(0f, 90f, 0f);
                    }
                    else if (n.StartsWith("House_01"))
                    {
                        child.position = new Vector3(13.2f, 0.25f, 12.8f);
                        child.rotation = Quaternion.Euler(0f, -135f, 0f);
                    }
                    else if (n.StartsWith("Floor_01") || n == "Pointer_01" || n.StartsWith("Barrel") || n.StartsWith("FlowerPot") || n.StartsWith("Furniture"))
                    {
                        Object.DestroyImmediate(child.gameObject);
                    }
                }
            }

            // Rebuild perimeter vegetation outside walkways (courtyard r>16m & corridors clear)
            GameObject oldVeg = GameObject.Find("Environment_Vegetation");
            if (oldVeg != null) Object.DestroyImmediate(oldVeg);

            GameObject vegRoot = new GameObject("Environment_Vegetation");
            var rng = new System.Random(808);
            int treeIdx = 0;

            for (int ring = 0; ring < 34; ring++)
            {
                float angle = (ring / 34f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.14f;
                float radius = 18.5f + (float)rng.NextDouble() * 20.0f;
                float wx = Mathf.Cos(angle) * radius;
                float wz = Mathf.Sin(angle) * radius;

                // Keep all 3 expansion corridors & clearings completely unobstructed
                if (wx < -12f && Mathf.Abs(wz) < 11.2f) continue;
                if (wx > 12f && Mathf.Abs(wz) < 11.2f) continue;
                if (Mathf.Abs(wx) < 12.2f && wz > 12f) continue;

                float wy = LowPolyMeshGenerator.EvaluateExpandedValleyHeight(wx, wz);
                bool isPine = (treeIdx % 2 == 0);
                treeIdx++;

                GameObject tree = new GameObject($"ValleyTree_{treeIdx}");
                tree.transform.SetParent(vegRoot.transform, false);
                tree.transform.position = new Vector3(wx, wy, wz);
                tree.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

                MeshFilter tmf = tree.AddComponent<MeshFilter>();
                MeshRenderer tmr = tree.AddComponent<MeshRenderer>();
                tmf.sharedMesh = isPine
                    ? LowPolyMeshGenerator.GeneratePineTree(500 + treeIdx, 4.6f + (float)rng.NextDouble() * 1.4f)
                    : LowPolyMeshGenerator.GenerateDeciduousTree(600 + treeIdx, 4.0f + (float)rng.NextDouble() * 1.0f);
                tmr.sharedMaterials = new[] { woodMat, isPine ? canopyMat : grassMat };
            }
        }

        private static void AddZoneLanternPost(Transform parent, string name, Vector3 pos, Material darkWoodMat, Material brassMat, Material lanternMat)
        {
            GameObject post = new GameObject(name);
            post.transform.SetParent(parent, false);
            post.transform.position = pos;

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
            b.transform.position = pos;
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
