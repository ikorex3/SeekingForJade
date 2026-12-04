#if UNITY_EDITOR
using System.Collections.Generic;
using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.Workstations;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SeekingForJade.Editor
{
    public static class Milestone5Setup
    {
        [MenuItem("SeekingForJade/Setup Milestone 5 (Progression, Upgrades & VIP Auction)")]
        public static void SetupMilestone5AndAudio()
        {
            SetupMilestone5();
            AudioAssetGenerator.GenerateAndWireAllAudio();

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("<color=green><b>[SeekingForJade]</b></color> Milestone 5 scene, origins, progression, upgrades & VIP Auction Pavilion configured!");
        }

        public static void SetupMilestone5()
        {
            RockData mountainData;
            RockData oldMineData;
            RockData moShaData;
            ConfigureRockOriginsAndCatalog(out mountainData, out oldMineData, out moShaData);
            EnsurePlayerProgressionOnPrefab();
            ConfigureCuttingSawLaserBeam();

            Material woodMat = LoadMaterial("Assets/Materials/M_Stylized_Wood.mat", new Color(0.42f, 0.28f, 0.18f));
            Material darkWoodMat = LoadMaterial("Assets/Materials/M_Dark_Floor.mat", new Color(0.27f, 0.18f, 0.13f));
            Material metalMat = LoadMaterial("Assets/Materials/M_Stylized_Metal.mat", new Color(0.28f, 0.30f, 0.32f));
            Material brassMat = LoadMaterial("Assets/Materials/M_Stylized_Gold.mat", new Color(0.55f, 0.46f, 0.04f));
            Material canopyMat = LoadMaterial("Assets/Materials/M_Stylized_EmeraldCanopy.mat", new Color(0.10f, 0.29f, 0.21f));
            Material silkMat = LoadMaterial("Assets/Materials/M_Stylized_MerchantSilk.mat", new Color(0.09f, 0.31f, 0.20f));
            Material roofMat = LoadMaterial("Assets/Materials/M_Stylized_Roof.mat", new Color(0.52f, 0.26f, 0.16f));
            Material lanternMat = LoadMaterial("Assets/Materials/M_Stylized_Lantern.mat", new Color(0.80f, 0.58f, 0.24f));

            BuildUpgradeBenchStation(
                new Vector3(-5.6f, 0f, 0.2f),
                Quaternion.Euler(0f, 68f, 0f),
                woodMat,
                darkWoodMat,
                metalMat,
                brassMat,
                canopyMat
            );

            BuildVipAuctionPavilion(
                new Vector3(5.8f, 0f, -2.95f),
                Quaternion.Euler(0f, -54f, 0f),
                woodMat,
                darkWoodMat,
                metalMat,
                brassMat,
                canopyMat,
                silkMat,
                roofMat,
                lanternMat,
                oldMineData,
                moShaData,
                mountainData
            );
        }

        private static void ConfigureRockOriginsAndCatalog(out RockData mountainData, out RockData oldMineData, out RockData moShaData)
        {
            RockData riverData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/HpakantRiverBoulder.asset");
            if (riverData != null)
            {
                riverData.origin = BoulderOrigin.RiverGravel;
                riverData.originValueMultiplier = 1.0f;
                riverData.translucencyBonus = 0.05f;
                riverData.purityBonus = 0.0f;
                riverData.crackRiskModifier = -0.05f;
                riverData.isVipAuctionEligible = false;
                EditorUtility.SetDirty(riverData);
            }

            RockData whiteSaltData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/WhiteSaltBoulder.asset");
            if (whiteSaltData != null)
            {
                whiteSaltData.origin = BoulderOrigin.MountainQuarry;
                whiteSaltData.originValueMultiplier = 1.05f;
                whiteSaltData.translucencyBonus = 0.02f;
                whiteSaltData.purityBonus = 0.08f;
                whiteSaltData.crackRiskModifier = 0.04f;
                whiteSaltData.isVipAuctionEligible = false;
                EditorUtility.SetDirty(whiteSaltData);
            }

            moShaData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/MoShaBlackBoulder.asset");
            if (moShaData != null)
            {
                moShaData.origin = BoulderOrigin.MoSha;
                moShaData.originValueMultiplier = 1.18f;
                moShaData.translucencyBonus = 0.08f;
                moShaData.purityBonus = 0.04f;
                moShaData.crackRiskModifier = 0.10f;
                moShaData.isVipAuctionEligible = true;
                EditorUtility.SetDirty(moShaData);
            }

            RockData tapeData = AssetDatabase.LoadAssetAtPath<RockData>("Assets/Settings/TapeWrappedMysteryBoulder.asset");
            if (tapeData != null)
            {
                tapeData.origin = BoulderOrigin.RiverGravel;
                tapeData.originValueMultiplier = 1.10f;
                tapeData.isVipAuctionEligible = false;
                EditorUtility.SetDirty(tapeData);
            }

            Material mountainCrustMat = EnsureUrpLitMaterial(
                "Assets/Materials/M_Crust_MountainQuarry.mat",
                new Color(0.34f, 0.37f, 0.40f),
                0.22f
            );
            Material oldMineCrustMat = EnsureUrpLitMaterial(
                "Assets/Materials/M_Crust_OldMineLaoKeng.mat",
                new Color(0.29f, 0.34f, 0.25f),
                0.26f
            );

            mountainData = EnsureRockDataAsset("Assets/Settings/MountainQuarryBoulder.asset");
            mountainData.rockName = "Mountain Quarry Boulder";
            mountainData.origin = BoulderOrigin.MountainQuarry;
            mountainData.description = "Heavy jagged boulder mined high above the river valley. Thick grey slate crust hides dense jade pockets alongside higher fissure risk.";
            mountainData.minWeightKg = 6.0f;
            mountainData.maxWeightKg = 16.0f;
            mountainData.basePurchasePrice = 220f;
            mountainData.crustMaterial = mountainCrustMat;
            mountainData.crustTint = new Color(0.38f, 0.41f, 0.44f);
            mountainData.isTapeWrappedDefault = false;
            mountainData.originValueMultiplier = 1.15f;
            mountainData.translucencyBonus = 0.03f;
            mountainData.purityBonus = 0.06f;
            mountainData.crackRiskModifier = 0.12f;
            mountainData.isVipAuctionEligible = true;
            mountainData.rarityTable = new RarityWeight[]
            {
                new RarityWeight { rarity = JadeRarity.BrickStone, weight = 35 },
                new RarityWeight { rarity = JadeRarity.BeanGreen, weight = 35 },
                new RarityWeight { rarity = JadeRarity.AppleGreen, weight = 18 },
                new RarityWeight { rarity = JadeRarity.Lavender, weight = 9 },
                new RarityWeight { rarity = JadeRarity.ImperialGlass, weight = 3 }
            };
            EditorUtility.SetDirty(mountainData);

            oldMineData = EnsureRockDataAsset("Assets/Settings/OldMineLaoKengBoulder.asset");
            oldMineData.rockName = "Old Mine Lao Keng Boulder";
            oldMineData.origin = BoulderOrigin.OldMineLaoKeng;
            oldMineData.description = "Centuries-weathered mossy bronze crust from legendary Old Mine seams. Exceptionally translucent glass-water jade commanding top collector prices.";
            oldMineData.minWeightKg = 3.5f;
            oldMineData.maxWeightKg = 9.5f;
            oldMineData.basePurchasePrice = 520f;
            oldMineData.crustMaterial = oldMineCrustMat;
            oldMineData.crustTint = new Color(0.32f, 0.37f, 0.28f);
            oldMineData.isTapeWrappedDefault = false;
            oldMineData.originValueMultiplier = 1.35f;
            oldMineData.translucencyBonus = 0.16f;
            oldMineData.purityBonus = 0.14f;
            oldMineData.crackRiskModifier = -0.10f;
            oldMineData.isVipAuctionEligible = true;
            oldMineData.rarityTable = new RarityWeight[]
            {
                new RarityWeight { rarity = JadeRarity.BrickStone, weight = 10 },
                new RarityWeight { rarity = JadeRarity.BeanGreen, weight = 28 },
                new RarityWeight { rarity = JadeRarity.AppleGreen, weight = 34 },
                new RarityWeight { rarity = JadeRarity.Lavender, weight = 18 },
                new RarityWeight { rarity = JadeRarity.ImperialGlass, weight = 10 }
            };
            EditorUtility.SetDirty(oldMineData);

            // Add Mountain Quarry boulder to Master Chen's stall catalog if not already present
            JadeTraderNPC trader = Object.FindAnyObjectByType<JadeTraderNPC>();
            if (trader != null)
            {
                SerializedObject so = new SerializedObject(trader);
                SerializedProperty bouldersProp = so.FindProperty("availableBoulders");
                SerializedProperty pricesProp = so.FindProperty("boulderPrices");
                if (bouldersProp != null && pricesProp != null)
                {
                    bool hasMountain = false;
                    for (int i = 0; i < bouldersProp.arraySize; i++)
                    {
                        if (bouldersProp.GetArrayElementAtIndex(i).objectReferenceValue == mountainData)
                        {
                            hasMountain = true;
                            break;
                        }
                    }

                    if (!hasMountain)
                    {
                        int nextIdx = bouldersProp.arraySize;
                        bouldersProp.InsertArrayElementAtIndex(nextIdx);
                        bouldersProp.GetArrayElementAtIndex(nextIdx).objectReferenceValue = mountainData;

                        pricesProp.InsertArrayElementAtIndex(pricesProp.arraySize);
                        pricesProp.GetArrayElementAtIndex(pricesProp.arraySize - 1).intValue = 220;
                        so.ApplyModifiedProperties();
                    }
                }
            }
        }

        private static void EnsurePlayerProgressionOnPrefab()
        {
            const string playerPath = "Assets/Player.prefab";
            GameObject playerRoot = PrefabUtility.LoadPrefabContents(playerPath);
            if (playerRoot == null) return;

            if (playerRoot.GetComponent<PlayerProgression>() == null)
            {
                playerRoot.AddComponent<PlayerProgression>();
            }

            PrefabUtility.SaveAsPrefabAsset(playerRoot, playerPath);
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        private static void ConfigureCuttingSawLaserBeam()
        {
            CuttingSawStation saw = Object.FindAnyObjectByType<CuttingSawStation>();
            if (saw == null) return;

            Transform existing = saw.transform.Find("LaserGuideBeam");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            GameObject beamObj = new GameObject("LaserGuideBeam");
            beamObj.transform.SetParent(saw.transform, false);
            beamObj.transform.localPosition = Vector3.zero;

            LineRenderer lr = beamObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.SetPosition(0, new Vector3(0f, 1.38f, -0.45f));
            lr.SetPosition(1, new Vector3(0f, 0.92f, 0.45f));
            lr.startWidth = 0.014f;
            lr.endWidth = 0.014f;
            lr.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"))
            {
                color = new Color(0.95f, 0.22f, 0.18f, 0.9f)
            };
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.enabled = false;

            SerializedObject so = new SerializedObject(saw);
            so.FindProperty("laserGuideLine").objectReferenceValue = lr;
            so.ApplyModifiedProperties();
        }

        private static void BuildUpgradeBenchStation(
            Vector3 pos,
            Quaternion rot,
            Material woodMat,
            Material darkWoodMat,
            Material metalMat,
            Material brassMat,
            Material canopyMat)
        {
            GameObject existing = GameObject.Find("UpgradeBenchStation");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = new GameObject("UpgradeBenchStation");
            root.transform.position = pos;
            root.transform.rotation = rot;

            // Timber legs & heavy tabletop
            Vector3 topSize = new Vector3(2.15f, 0.12f, 1.05f);
            float tableHeight = 0.92f;
            CreatePart(PrimitiveType.Cube, "Tabletop", root.transform, new Vector3(0f, tableHeight, 0f), Quaternion.identity, topSize, darkWoodMat, removeCollider: false);

            float legX = 0.92f;
            float legZ = 0.38f;
            CreatePart(PrimitiveType.Cube, "Leg_FL", root.transform, new Vector3(-legX, tableHeight * 0.5f, -legZ), Quaternion.identity, new Vector3(0.11f, tableHeight, 0.11f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Leg_FR", root.transform, new Vector3(legX, tableHeight * 0.5f, -legZ), Quaternion.identity, new Vector3(0.11f, tableHeight, 0.11f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Leg_BL", root.transform, new Vector3(-legX, tableHeight * 0.5f, legZ), Quaternion.identity, new Vector3(0.11f, tableHeight, 0.11f), woodMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "Leg_BR", root.transform, new Vector3(legX, tableHeight * 0.5f, legZ), Quaternion.identity, new Vector3(0.11f, tableHeight, 0.11f), woodMat, removeCollider: true);

            // Tool pegboard & emerald awning
            CreatePart(PrimitiveType.Cube, "PegboardBack", root.transform, new Vector3(0f, 1.48f, 0.44f), Quaternion.identity, new Vector3(1.96f, 0.96f, 0.08f), metalMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "PegboardTrim", root.transform, new Vector3(0f, 1.98f, 0.44f), Quaternion.identity, new Vector3(2.04f, 0.06f, 0.12f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "AwningSlope", root.transform, new Vector3(0f, 2.15f, 0.02f), Quaternion.Euler(14f, 0f, 0f), new Vector3(2.26f, 0.07f, 1.18f), canopyMat, removeCollider: true);

            // Exhibit 1: UV Torch prop + Violet Indicator
            CreatePart(PrimitiveType.Cylinder, "Exhibit_UvTorchBody", root.transform, new Vector3(-0.62f, 1.03f, 0.02f), Quaternion.Euler(0f, 0f, 82f), new Vector3(0.08f, 0.22f, 0.08f), metalMat, removeCollider: true);
            Material uvGlowMat = EnsureUrpLitMaterial("Assets/Materials/M_Upgrade_UVGlow.mat", new Color(0.55f, 0.25f, 0.80f), 0.65f);
            GameObject uvIndicator = CreatePart(PrimitiveType.Sphere, "UVIndicatorCrystal", root.transform, new Vector3(-0.42f, 1.05f, 0.02f), Quaternion.identity, Vector3.one * 0.11f, uvGlowMat, removeCollider: true);

            // Exhibit 2: Diamond Wire Saw Spool + Crimson Indicator
            CreatePart(PrimitiveType.Cylinder, "Exhibit_LaserSpool", root.transform, new Vector3(0f, 1.05f, 0.02f), Quaternion.identity, new Vector3(0.24f, 0.08f, 0.24f), brassMat, removeCollider: true);
            Material laserGlowMat = EnsureUrpLitMaterial("Assets/Materials/M_Upgrade_LaserGlow.mat", new Color(0.76f, 0.16f, 0.14f), 0.60f);
            GameObject laserIndicator = CreatePart(PrimitiveType.Cube, "LaserIndicatorBar", root.transform, new Vector3(0f, 1.13f, 0.02f), Quaternion.identity, new Vector3(0.28f, 0.04f, 0.04f), laserGlowMat, removeCollider: true);

            // Exhibit 3: Hydraulic Piston Blocks + Emerald Indicator
            CreatePart(PrimitiveType.Cube, "Exhibit_HydraulicBase", root.transform, new Vector3(0.62f, 1.02f, 0.02f), Quaternion.identity, new Vector3(0.28f, 0.10f, 0.20f), metalMat, removeCollider: true);
            Material jadeGlowMat = EnsureUrpLitMaterial("Assets/Materials/M_Upgrade_HydraulicGlow.mat", new Color(0.18f, 0.68f, 0.44f), 0.60f);
            GameObject hydraulicIndicator = CreatePart(PrimitiveType.Cylinder, "HydraulicIndicatorBeacon", root.transform, new Vector3(0.62f, 1.14f, 0.02f), Quaternion.identity, new Vector3(0.09f, 0.07f, 0.09f), jadeGlowMat, removeCollider: true);

            // Warm calibrated work light
            GameObject lightObj = new GameObject("BenchWorkLamp");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.92f, -0.18f);
            Light benchLight = lightObj.AddComponent<Light>();
            benchLight.type = LightType.Point;
            benchLight.color = new Color(1.0f, 0.84f, 0.62f);
            benchLight.intensity = 4.2f;
            benchLight.range = 5.5f;
            benchLight.shadows = LightShadows.None;

            BoxCollider interactionCol = root.AddComponent<BoxCollider>();
            interactionCol.center = new Vector3(0f, 1.05f, 0f);
            interactionCol.size = new Vector3(2.25f, 1.9f, 1.25f);

            root.AddComponent<NetworkObject>();
            AudioSource src = root.AddComponent<AudioSource>();
            WorkshopUpgradeStation station = root.AddComponent<WorkshopUpgradeStation>();

            SerializedObject so = new SerializedObject(station);
            so.FindProperty("uvIndicatorVisual").objectReferenceValue = uvIndicator;
            so.FindProperty("laserIndicatorVisual").objectReferenceValue = laserIndicator;
            so.FindProperty("hydraulicIndicatorVisual").objectReferenceValue = hydraulicIndicator;
            so.FindProperty("audioSource").objectReferenceValue = src;
            so.ApplyModifiedProperties();
        }

        private static void BuildVipAuctionPavilion(
            Vector3 pos,
            Quaternion rot,
            Material woodMat,
            Material darkWoodMat,
            Material metalMat,
            Material brassMat,
            Material canopyMat,
            Material silkMat,
            Material roofMat,
            Material lanternMat,
            RockData oldMineData,
            RockData moShaData,
            RockData mountainData)
        {
            GameObject existing = GameObject.Find("VipAuctionPavilion");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject root = new GameObject("VipAuctionPavilion");
            root.transform.position = pos;
            root.transform.rotation = rot;

            // Stepped timber dais
            CreatePart(PrimitiveType.Cube, "DaisLower", root.transform, new Vector3(0f, 0.12f, 0f), Quaternion.identity, new Vector3(3.15f, 0.24f, 2.75f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cube, "DaisBrassTrim", root.transform, new Vector3(0f, 0.25f, 0f), Quaternion.identity, new Vector3(3.20f, 0.04f, 2.80f), brassMat, removeCollider: true);

            // Four teak corner pillars + brass capitals
            Vector3[] pillarOffsets =
            {
                new Vector3(-1.32f, 1.38f, -1.12f),
                new Vector3(1.32f, 1.38f, -1.12f),
                new Vector3(-1.32f, 1.38f, 1.12f),
                new Vector3(1.32f, 1.38f, 1.12f)
            };
            for (int i = 0; i < pillarOffsets.Length; i++)
            {
                CreatePart(PrimitiveType.Cylinder, $"Pillar_{i}", root.transform, pillarOffsets[i], Quaternion.identity, new Vector3(0.14f, 1.18f, 0.14f), woodMat, removeCollider: false);
                CreatePart(PrimitiveType.Cylinder, $"PillarCap_{i}", root.transform, new Vector3(pillarOffsets[i].x, 2.52f, pillarOffsets[i].z), Quaternion.identity, new Vector3(0.20f, 0.06f, 0.20f), brassMat, removeCollider: true);
            }

            // Tiered emerald pagoda roof & cedar ridge
            CreatePart(PrimitiveType.Cube, "PavilionRoofLower", root.transform, new Vector3(0f, 2.66f, 0f), Quaternion.identity, new Vector3(3.55f, 0.16f, 3.15f), canopyMat, removeCollider: true);
            CreatePart(PrimitiveType.Cube, "PavilionRoofUpper", root.transform, new Vector3(0f, 2.86f, 0f), Quaternion.identity, new Vector3(2.45f, 0.18f, 2.15f), roofMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "RoofFinial", root.transform, new Vector3(0f, 3.06f, 0f), Quaternion.identity, new Vector3(0.18f, 0.14f, 0.18f), brassMat, removeCollider: true);

            // Central velvet display pedestal
            CreatePart(PrimitiveType.Cylinder, "AuctionPedestalBase", root.transform, new Vector3(0f, 0.62f, 0f), Quaternion.identity, new Vector3(0.82f, 0.40f, 0.82f), darkWoodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cylinder, "AuctionPedestalSilk", root.transform, new Vector3(0f, 1.03f, 0f), Quaternion.identity, new Vector3(0.86f, 0.04f, 0.86f), silkMat, removeCollider: false);
            CreatePart(PrimitiveType.Cylinder, "AuctionPedestalBrassRing", root.transform, new Vector3(0f, 0.99f, 0f), Quaternion.identity, new Vector3(0.90f, 0.02f, 0.90f), brassMat, removeCollider: true);

            GameObject pedestalPoint = new GameObject("PedestalPoint");
            pedestalPoint.transform.SetParent(root.transform, false);
            pedestalPoint.transform.localPosition = new Vector3(0f, 1.32f, 0f);

            // Auctioneer podium + miniature gavel + brass bell
            CreatePart(PrimitiveType.Cube, "AuctioneerLectern", root.transform, new Vector3(-0.98f, 0.72f, -0.55f), Quaternion.Euler(0f, 20f, 0f), new Vector3(0.48f, 0.96f, 0.42f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cylinder, "BrassAuctionBell", root.transform, new Vector3(-0.92f, 1.24f, -0.58f), Quaternion.identity, new Vector3(0.13f, 0.05f, 0.13f), brassMat, removeCollider: true);
            CreatePart(PrimitiveType.Cylinder, "GavelHead", root.transform, new Vector3(-1.08f, 1.25f, -0.48f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.06f, 0.09f, 0.06f), darkWoodMat, removeCollider: true);

            // Winner delivery tray
            CreatePart(PrimitiveType.Cube, "DeliveryTray", root.transform, new Vector3(1.02f, 0.88f, -0.48f), Quaternion.identity, new Vector3(0.62f, 0.06f, 0.56f), woodMat, removeCollider: false);
            CreatePart(PrimitiveType.Cylinder, "DeliveryLeg", root.transform, new Vector3(1.02f, 0.54f, -0.48f), Quaternion.identity, new Vector3(0.14f, 0.34f, 0.14f), metalMat, removeCollider: true);

            GameObject deliveryPoint = new GameObject("DeliveryPoint");
            deliveryPoint.transform.SetParent(root.transform, false);
            deliveryPoint.transform.localPosition = new Vector3(1.02f, 1.15f, -0.48f);

            // Warm hanging lantern + calibrated URP light
            CreatePart(PrimitiveType.Cylinder, "PavilionLantern", root.transform, new Vector3(0f, 2.38f, 0f), Quaternion.identity, new Vector3(0.22f, 0.16f, 0.22f), lanternMat, removeCollider: true);
            GameObject lightObj = new GameObject("PavilionLanternLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 2.18f, 0f);
            Light pavLight = lightObj.AddComponent<Light>();
            pavLight.type = LightType.Point;
            pavLight.color = new Color(1.0f, 0.80f, 0.48f);
            pavLight.intensity = 5.2f;
            pavLight.range = 7.5f;
            pavLight.shadows = LightShadows.None;

            BoxCollider interactionCol = root.AddComponent<BoxCollider>();
            interactionCol.center = new Vector3(0f, 1.1f, -0.2f);
            interactionCol.size = new Vector3(2.9f, 2.1f, 2.3f);

            root.AddComponent<NetworkObject>();
            AudioSource src = root.AddComponent<AudioSource>();
            VipAuctionHouse auction = root.AddComponent<VipAuctionHouse>();

            SerializedObject so = new SerializedObject(auction);
            so.FindProperty("pedestalPoint").objectReferenceValue = pedestalPoint.transform;
            so.FindProperty("deliveryPoint").objectReferenceValue = deliveryPoint.transform;
            so.FindProperty("audioSource").objectReferenceValue = src;

            List<RockData> catalog = new List<RockData>();
            if (oldMineData != null) catalog.Add(oldMineData);
            if (moShaData != null) catalog.Add(moShaData);
            if (mountainData != null) catalog.Add(mountainData);

            SerializedProperty catProp = so.FindProperty("vipLotCatalog");
            catProp.arraySize = catalog.Count;
            for (int i = 0; i < catalog.Count; i++)
            {
                catProp.GetArrayElementAtIndex(i).objectReferenceValue = catalog[i];
            }

            so.ApplyModifiedProperties();
        }

        private static RockData EnsureRockDataAsset(string path)
        {
            RockData existing = AssetDatabase.LoadAssetAtPath<RockData>(path);
            if (existing != null) return existing;

            RockData created = ScriptableObject.CreateInstance<RockData>();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        private static Material EnsureUrpLitMaterial(string path, Color baseColor, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreatePart(
            PrimitiveType primitiveType,
            string name,
            Transform parent,
            Vector3 localPos,
            Quaternion localRot,
            Vector3 scale,
            Material material,
            bool removeCollider)
        {
            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;

            if (removeCollider && go.TryGetComponent<Collider>(out var col))
            {
                Object.DestroyImmediate(col);
            }

            if (material != null && go.TryGetComponent<MeshRenderer>(out var mr))
            {
                mr.sharedMaterial = material;
            }

            return go;
        }

        private static Material LoadMaterial(string path, Color fallbackColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material fallback = new Material(shader);
            fallback.SetColor("_BaseColor", fallbackColor);
            return fallback;
        }
    }
}
#endif
