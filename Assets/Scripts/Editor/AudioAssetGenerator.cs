#if UNITY_EDITOR
using System;
using System.IO;
using SeekingForJade.Audio;
using SeekingForJade.Economy;
using SeekingForJade.Environment;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using SeekingForJade.Tools;
using SeekingForJade.VFX;
using SeekingForJade.Workstations;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SeekingForJade.Editor
{
    public static class AudioAssetGenerator
    {
        private const int SampleRate = 44100;
        private const string AudioFolder = "Assets/Audio";

        [MenuItem("SeekingForJade/Audio/Generate & Wire Workshop Audio")]
        public static void GenerateAndWireAllAudio()
        {
            if (!Directory.Exists(AudioFolder))
            {
                Directory.CreateDirectory(AudioFolder);
            }

            // 1. Generate deterministic stylized WAV audio clips
            GenerateSawBladeGrindLoop($"{AudioFolder}/SFX_SawBladeGrind_Loop.wav", 3.0f);
            GenerateSawMotorSpinLoop($"{AudioFolder}/SFX_SawMotorSpin.wav", 1.5f);
            GenerateSliceSuccessChime($"{AudioFolder}/SFX_SliceSuccess.wav", 0.9f);
            GenerateRockImpactSmash($"{AudioFolder}/SFX_RockImpactSmash.wav", 0.85f);
            GenerateRockPickupDrop($"{AudioFolder}/SFX_RockPickupDrop.wav", 0.30f);
            GenerateQuarryMine($"{AudioFolder}/SFX_QuarryMine.wav", 0.60f);
            GenerateCoinTrade($"{AudioFolder}/SFX_CoinTrade.wav", 0.65f);
            GenerateFlashlightClick($"{AudioFolder}/SFX_FlashlightClick.wav", 0.12f);
            GenerateValleyAmbienceLoop($"{AudioFolder}/AMB_BazaarValley_Loop.wav", 8.0f);
            GenerateCampfireCrackleLoop($"{AudioFolder}/AMB_CampfireCrackle_Loop.wav", 5.0f);
            GenerateGrinderBurrLoop($"{AudioFolder}/SFX_GrinderBurr_Loop.wav", 2.5f);
            GenerateCoreDrillLoop($"{AudioFolder}/SFX_CoreDrill_Loop.wav", 2.5f);
            GenerateLatheChiselHit($"{AudioFolder}/SFX_LatheChisel_Hit.wav", 0.35f);
            GenerateBuffingWheelLoop($"{AudioFolder}/SFX_BuffingWheel_Loop.wav", 2.0f);
            GenerateAuctionGavel($"{AudioFolder}/SFX_AuctionGavel.wav", 0.75f);
            GenerateUpgradeChime($"{AudioFolder}/SFX_UpgradeChime.wav", 0.95f);
            GenerateEmoteClap($"{AudioFolder}/SFX_EmoteClap.wav", 0.95f);
            GenerateEmoteCheer($"{AudioFolder}/SFX_EmoteCheer.wav", 0.85f);
            GenerateTimeBell($"{AudioFolder}/SFX_TimeBell.wav", 1.85f);
            GenerateGateUnlock($"{AudioFolder}/SFX_GateUnlock.wav", 1.15f);
            GenerateElixirDrink($"{AudioFolder}/SFX_ElixirDrink.wav", 0.55f);
            GenerateMegaphoneClick($"{AudioFolder}/SFX_MegaphoneClick.wav", 0.22f);
            GenerateFireworkLaunch($"{AudioFolder}/SFX_FireworkLaunch.wav", 0.90f);
            GenerateFireworkBoom($"{AudioFolder}/SFX_FireworkBoom.wav", 1.25f);
            GenerateFootstep($"{AudioFolder}/SFX_Footstep.wav", 0.14f);
            GenerateThunderclap($"{AudioFolder}/SFX_Thunderclap.wav", 1.60f);
            GenerateValleyTremor($"{AudioFolder}/SFX_ValleyTremor.wav", 2.20f);
            GenerateMotherlodeChime($"{AudioFolder}/SFX_MotherlodeChime.wav", 1.30f);

            AssetDatabase.Refresh();

            // 2. Configure Unity 6 AudioImporter best practices
            ConfigureAudioImporter($"{AudioFolder}/SFX_SawBladeGrind_Loop.wav", forceToMono: true, AudioClipLoadType.CompressedInMemory, 0.7f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_SawMotorSpin.wav", forceToMono: true, AudioClipLoadType.CompressedInMemory, 0.7f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_SliceSuccess.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.75f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_RockImpactSmash.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.75f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_RockPickupDrop.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.75f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_QuarryMine.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.75f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_CoinTrade.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.8f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_FlashlightClick.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.8f);
            ConfigureAudioImporter($"{AudioFolder}/AMB_BazaarValley_Loop.wav", forceToMono: false, AudioClipLoadType.Streaming, 0.65f);
            ConfigureAudioImporter($"{AudioFolder}/AMB_CampfireCrackle_Loop.wav", forceToMono: true, AudioClipLoadType.CompressedInMemory, 0.7f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_GrinderBurr_Loop.wav", forceToMono: true, AudioClipLoadType.CompressedInMemory, 0.7f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_CoreDrill_Loop.wav", forceToMono: true, AudioClipLoadType.CompressedInMemory, 0.7f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_LatheChisel_Hit.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.75f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_BuffingWheel_Loop.wav", forceToMono: true, AudioClipLoadType.CompressedInMemory, 0.7f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_AuctionGavel.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.8f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_UpgradeChime.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.8f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_EmoteClap.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.8f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_EmoteCheer.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.8f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_TimeBell.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.82f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_GateUnlock.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.82f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_ElixirDrink.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.80f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_MegaphoneClick.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.80f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_FireworkLaunch.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.80f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_FireworkBoom.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.85f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_Footstep.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.78f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_Thunderclap.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.85f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_ValleyTremor.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.82f);
            ConfigureAudioImporter($"{AudioFolder}/SFX_MotherlodeChime.wav", forceToMono: true, AudioClipLoadType.DecompressOnLoad, 0.85f);

            // 3. Wire clips into scene stations, ambient emitters, and prefabs
            WireSceneAudio();
            WirePlayerPrefabAudio();
            WireRockNetworkPrefabAudio();

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("<color=green><b>[SeekingForJade]</b></color> Generated 10 workshop/bazaar audio assets and wired scene + prefabs cleanly.");
        }

        private static void ConfigureAudioImporter(string assetPath, bool forceToMono, AudioClipLoadType loadType, float quality)
        {
            AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null) return;

            importer.forceToMono = forceToMono;
            importer.loadInBackground = loadType != AudioClipLoadType.DecompressOnLoad;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = loadType;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = quality;
            importer.defaultSampleSettings = settings;

            importer.SaveAndReimport();
        }

        private static void WireSceneAudio()
        {
            AudioClip sawGrind = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_SawBladeGrind_Loop.wav");
            AudioClip sawMotor = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_SawMotorSpin.wav");
            AudioClip sliceSuccess = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_SliceSuccess.wav");
            AudioClip pickupDrop = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_RockPickupDrop.wav");
            AudioClip quarryMine = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_QuarryMine.wav");
            AudioClip coinTrade = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_CoinTrade.wav");
            AudioClip valleyAmb = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/AMB_BazaarValley_Loop.wav");
            AudioClip campfireAmb = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/AMB_CampfireCrackle_Loop.wav");
            AudioClip grinderLoop = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_GrinderBurr_Loop.wav");
            AudioClip drillLoop = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_CoreDrill_Loop.wav");
            AudioClip chiselHit = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_LatheChisel_Hit.wav");
            AudioClip buffLoop = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_BuffingWheel_Loop.wav");

            // CuttingWorkbench
            CuttingSawStation sawStation = UnityEngine.Object.FindAnyObjectByType<CuttingSawStation>();
            if (sawStation != null)
            {
                AudioSource sawSource = EnsureAudioSource(sawStation.gameObject, spatialBlend: 1f, minDistance: 2f, maxDistance: 18f, loop: false, playOnAwake: false, volume: 0.72f);
                SerializedObject so = new SerializedObject(sawStation);
                so.FindProperty("audioSource").objectReferenceValue = sawSource;
                so.FindProperty("sawMotorSound").objectReferenceValue = sawMotor;
                so.FindProperty("sawCutSound").objectReferenceValue = sawGrind;
                so.FindProperty("sliceSuccessSound").objectReferenceValue = sliceSuccess;
                so.FindProperty("clampSound").objectReferenceValue = pickupDrop;
                so.ApplyModifiedProperties();
            }

            // TraderStall
            JadeTraderNPC trader = UnityEngine.Object.FindAnyObjectByType<JadeTraderNPC>();
            if (trader != null)
            {
                AudioSource traderSource = EnsureAudioSource(trader.gameObject, spatialBlend: 1f, minDistance: 2f, maxDistance: 14f, loop: false, playOnAwake: false, volume: 0.85f);
                SerializedObject so = new SerializedObject(trader);
                so.FindProperty("audioSource").objectReferenceValue = traderSource;
                so.FindProperty("coinSound").objectReferenceValue = coinTrade;
                so.ApplyModifiedProperties();
            }

            // All Mining Quarry Outcrops across Courtyard & Valley Expansions
            MiningPile[] miningNodes = UnityEngine.Object.FindObjectsByType<MiningPile>();
            for (int i = 0; i < miningNodes.Length; i++)
            {
                MiningPile mining = miningNodes[i];
                if (mining == null) continue;
                AudioSource mineSource = EnsureAudioSource(mining.gameObject, spatialBlend: 1f, minDistance: 2f, maxDistance: 16f, loop: false, playOnAwake: false, volume: 0.85f);
                SerializedObject so = new SerializedObject(mining);
                so.FindProperty("audioSource").objectReferenceValue = mineSource;
                so.FindProperty("mineSound").objectReferenceValue = quarryMine;
                so.ApplyModifiedProperties();
            }

            // Campfire Hearth
            GameObject campfire = GameObject.Find("Campfire_Hearth");
            if (campfire != null)
            {
                AudioSource fireSource = EnsureAudioSource(campfire, spatialBlend: 1f, minDistance: 1.5f, maxDistance: 11f, loop: true, playOnAwake: true, volume: 0.35f);
                fireSource.clip = campfireAmb;
                EditorUtility.SetDirty(fireSource);
            }

            // Valley Ambient Soundscape
            GameObject soundscapeObj = GameObject.Find("BazaarSoundscape");
            if (soundscapeObj == null)
            {
                soundscapeObj = new GameObject("BazaarSoundscape");
            }
            AudioSource ambSource = EnsureAudioSource(soundscapeObj, spatialBlend: 0f, minDistance: 1f, maxDistance: 500f, loop: true, playOnAwake: true, volume: 0.18f);
            ambSource.clip = valleyAmb;
            BazaarSoundscape soundscape = soundscapeObj.GetComponent<BazaarSoundscape>();
            if (soundscape == null)
            {
                soundscape = soundscapeObj.AddComponent<BazaarSoundscape>();
            }
            SerializedObject soAmb = new SerializedObject(soundscape);
            soAmb.FindProperty("ambientSource").objectReferenceValue = ambSource;
            soAmb.FindProperty("valleyAmbienceLoop").objectReferenceValue = valleyAmb;
            soAmb.ApplyModifiedProperties();

            // Milestone 4 Lapidary Stations
            WindowGrindingStation grinder = UnityEngine.Object.FindAnyObjectByType<WindowGrindingStation>();
            if (grinder != null)
            {
                AudioSource gSrc = EnsureAudioSource(grinder.gameObject, spatialBlend: 1f, minDistance: 1.8f, maxDistance: 14f, loop: false, playOnAwake: false, volume: 0.70f);
                SerializedObject so = new SerializedObject(grinder);
                so.FindProperty("audioSource").objectReferenceValue = gSrc;
                so.FindProperty("grindLoopSound").objectReferenceValue = grinderLoop;
                so.FindProperty("completeSound").objectReferenceValue = sliceSuccess;
                so.FindProperty("clampSound").objectReferenceValue = pickupDrop;
                so.ApplyModifiedProperties();
            }

            CoreDrillingStation drill = UnityEngine.Object.FindAnyObjectByType<CoreDrillingStation>();
            if (drill != null)
            {
                AudioSource dSrc = EnsureAudioSource(drill.gameObject, spatialBlend: 1f, minDistance: 1.8f, maxDistance: 14f, loop: false, playOnAwake: false, volume: 0.72f);
                SerializedObject so = new SerializedObject(drill);
                so.FindProperty("audioSource").objectReferenceValue = dSrc;
                so.FindProperty("drillLoopSound").objectReferenceValue = drillLoop;
                so.FindProperty("completeSound").objectReferenceValue = sliceSuccess;
                so.FindProperty("clampSound").objectReferenceValue = pickupDrop;
                so.ApplyModifiedProperties();
            }

            CarvingLatheStation lathe = UnityEngine.Object.FindAnyObjectByType<CarvingLatheStation>();
            if (lathe != null)
            {
                AudioSource lSrc = EnsureAudioSource(lathe.gameObject, spatialBlend: 1f, minDistance: 1.8f, maxDistance: 14f, loop: false, playOnAwake: false, volume: 0.80f);
                SerializedObject so = new SerializedObject(lathe);
                so.FindProperty("audioSource").objectReferenceValue = lSrc;
                so.FindProperty("chiselHitSound").objectReferenceValue = chiselHit;
                so.FindProperty("completeSound").objectReferenceValue = sliceSuccess;
                so.FindProperty("clampSound").objectReferenceValue = pickupDrop;
                so.ApplyModifiedProperties();
            }

            BuffingWheelStation buff = UnityEngine.Object.FindAnyObjectByType<BuffingWheelStation>();
            if (buff != null)
            {
                AudioSource bSrc = EnsureAudioSource(buff.gameObject, spatialBlend: 1f, minDistance: 1.8f, maxDistance: 14f, loop: false, playOnAwake: false, volume: 0.65f);
                SerializedObject so = new SerializedObject(buff);
                so.FindProperty("audioSource").objectReferenceValue = bSrc;
                so.FindProperty("buffLoopSound").objectReferenceValue = buffLoop;
                so.FindProperty("completeSound").objectReferenceValue = sliceSuccess;
                so.FindProperty("clampSound").objectReferenceValue = pickupDrop;
                so.ApplyModifiedProperties();
            }

            AudioClip gavelClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_AuctionGavel.wav");
            AudioClip upgradeChime = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_UpgradeChime.wav");

            WorkshopUpgradeStation upgradeBench = UnityEngine.Object.FindAnyObjectByType<WorkshopUpgradeStation>();
            if (upgradeBench != null)
            {
                AudioSource benchSrc = EnsureAudioSource(upgradeBench.gameObject, spatialBlend: 1f, minDistance: 2f, maxDistance: 18f, loop: false, playOnAwake: false, volume: 0.85f);
                SerializedObject so = new SerializedObject(upgradeBench);
                so.FindProperty("audioSource").objectReferenceValue = benchSrc;
                so.FindProperty("purchaseChimeSound").objectReferenceValue = upgradeChime;
                so.ApplyModifiedProperties();
            }

            VipAuctionHouse auctionHouse = UnityEngine.Object.FindAnyObjectByType<VipAuctionHouse>();
            if (auctionHouse != null)
            {
                AudioSource auctionSrc = EnsureAudioSource(auctionHouse.gameObject, spatialBlend: 1f, minDistance: 3f, maxDistance: 24f, loop: false, playOnAwake: false, volume: 0.90f);
                SerializedObject so = new SerializedObject(auctionHouse);
                so.FindProperty("audioSource").objectReferenceValue = auctionSrc;
                so.FindProperty("gavelSound").objectReferenceValue = gavelClip;
                so.FindProperty("bidChimeSound").objectReferenceValue = upgradeChime;
                so.ApplyModifiedProperties();
            }

            QuestManager questManager = UnityEngine.Object.FindAnyObjectByType<QuestManager>();
            if (questManager != null)
            {
                AudioSource questSrc = EnsureAudioSource(questManager.gameObject, spatialBlend: 1f, minDistance: 3f, maxDistance: 24f, loop: false, playOnAwake: false, volume: 0.88f);
                SerializedObject so = new SerializedObject(questManager);
                so.FindProperty("audioSource").objectReferenceValue = questSrc;
                so.FindProperty("questCompleteSound").objectReferenceValue = upgradeChime;
                so.ApplyModifiedProperties();
            }

            AudioClip timeBellClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_TimeBell.wav");
            AudioClip gateUnlockClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_GateUnlock.wav");

            DayNightCycleManager dayNight = UnityEngine.Object.FindAnyObjectByType<DayNightCycleManager>();
            if (dayNight != null)
            {
                AudioSource bellSrc = EnsureAudioSource(dayNight.gameObject, spatialBlend: 1f, minDistance: 4f, maxDistance: 36f, loop: false, playOnAwake: false, volume: 0.92f);
                SerializedObject so = new SerializedObject(dayNight);
                so.FindProperty("audioSource").objectReferenceValue = bellSrc;
                so.FindProperty("timeBellSound").objectReferenceValue = timeBellClip;
                so.ApplyModifiedProperties();
            }

            ValleyZoneManager zoneManager = UnityEngine.Object.FindAnyObjectByType<ValleyZoneManager>();
            if (zoneManager != null)
            {
                AudioSource zoneSrc = EnsureAudioSource(zoneManager.gameObject, spatialBlend: 0f, minDistance: 1f, maxDistance: 500f, loop: false, playOnAwake: false, volume: 0.90f);
                SerializedObject so = new SerializedObject(zoneManager);
                so.FindProperty("audioSource").objectReferenceValue = zoneSrc;
                so.FindProperty("gateUnlockSound").objectReferenceValue = gateUnlockClip;
                so.ApplyModifiedProperties();
            }

            AudioClip thunderClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_Thunderclap.wav");
            AudioClip tremorClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_ValleyTremor.wav");
            AudioClip mistClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/AMB_RiverStream.wav");
            AudioClip motherlodeChimeClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_MotherlodeChime.wav");
            AudioClip mineHitClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_PickaxeHit.wav");

            ValleyWorldEventManager worldEvents = UnityEngine.Object.FindAnyObjectByType<ValleyWorldEventManager>();
            if (worldEvents != null)
            {
                AudioSource eventSrc = EnsureAudioSource(worldEvents.gameObject, spatialBlend: 0f, minDistance: 1f, maxDistance: 500f, loop: false, playOnAwake: false, volume: 0.85f);
                SerializedObject so = new SerializedObject(worldEvents);
                so.FindProperty("audioSource").objectReferenceValue = eventSrc;
                so.FindProperty("thunderclapSound").objectReferenceValue = thunderClip;
                so.FindProperty("tremorSound").objectReferenceValue = tremorClip;
                so.FindProperty("mistSound").objectReferenceValue = mistClip;
                so.ApplyModifiedProperties();
            }

            WanderingMotherlodeOutcrop motherlode = UnityEngine.Object.FindAnyObjectByType<WanderingMotherlodeOutcrop>();
            if (motherlode != null)
            {
                AudioSource outcropSrc = EnsureAudioSource(motherlode.gameObject, spatialBlend: 1f, minDistance: 3f, maxDistance: 35f, loop: false, playOnAwake: false, volume: 0.85f);
                SerializedObject so = new SerializedObject(motherlode);
                so.FindProperty("audioSource").objectReferenceValue = outcropSrc;
                so.FindProperty("spawnChimeSound").objectReferenceValue = motherlodeChimeClip;
                so.FindProperty("mineSound").objectReferenceValue = mineHitClip;
                so.ApplyModifiedProperties();
            }

            TrophyShowcaseStation trophyStand = UnityEngine.Object.FindAnyObjectByType<TrophyShowcaseStation>();
            if (trophyStand != null)
            {
                AudioSource trophySrc = EnsureAudioSource(trophyStand.gameObject, spatialBlend: 1f, minDistance: 2f, maxDistance: 18f, loop: false, playOnAwake: false, volume: 0.85f);
                SerializedObject so = new SerializedObject(trophyStand);
                so.FindProperty("audioSource").objectReferenceValue = trophySrc;
                so.FindProperty("mountSound").objectReferenceValue = upgradeChime;
                so.ApplyModifiedProperties();
            }

            CuriositiesShop curiositiesShop = UnityEngine.Object.FindAnyObjectByType<CuriositiesShop>();
            if (curiositiesShop != null)
            {
                AudioSource curioSrc = EnsureAudioSource(curiositiesShop.gameObject, spatialBlend: 1f, minDistance: 2.2f, maxDistance: 20f, loop: false, playOnAwake: false, volume: 0.85f);
                SerializedObject so = new SerializedObject(curiositiesShop);
                so.FindProperty("audioSource").objectReferenceValue = curioSrc;
                so.FindProperty("purchaseChimeSound").objectReferenceValue = upgradeChime;
                so.ApplyModifiedProperties();
            }

            AudioClip fwLaunchClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_FireworkLaunch.wav");
            AudioClip fwBoomClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_FireworkBoom.wav");
            JadeFireworkLauncher fwLauncher = UnityEngine.Object.FindAnyObjectByType<JadeFireworkLauncher>();
            if (fwLauncher != null)
            {
                SerializedObject so = new SerializedObject(fwLauncher);
                so.FindProperty("launchWhistleSound").objectReferenceValue = fwLaunchClip;
                so.FindProperty("explosionBoomSound").objectReferenceValue = fwBoomClip;
                so.ApplyModifiedProperties();
            }

            BazaarHandcart handcart = UnityEngine.Object.FindAnyObjectByType<BazaarHandcart>();
            if (handcart != null)
            {
                AudioSource cartSrc = EnsureAudioSource(handcart.gameObject, spatialBlend: 1f, minDistance: 1.8f, maxDistance: 18f, loop: false, playOnAwake: false, volume: 0.80f);
                SerializedObject so = new SerializedObject(handcart);
                so.FindProperty("audioSource").objectReferenceValue = cartSrc;
                so.FindProperty("loadSound").objectReferenceValue = pickupDrop;
                so.ApplyModifiedProperties();
            }
        }

        private static void WirePlayerPrefabAudio()
        {
            const string playerPath = "Assets/Player.prefab";
            GameObject playerRoot = PrefabUtility.LoadPrefabContents(playerPath);
            if (playerRoot == null) return;

            AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_FlashlightClick.wav");
            AudioClip pickupClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_RockPickupDrop.wav");

            PlayerInteraction interaction = playerRoot.GetComponent<PlayerInteraction>();
            AudioSource rootAudio = EnsureAudioSource(playerRoot, spatialBlend: 1f, minDistance: 1.5f, maxDistance: 12f, loop: false, playOnAwake: false, volume: 0.8f);
            if (interaction != null)
            {
                SerializedObject soInt = new SerializedObject(interaction);
                soInt.FindProperty("audioSource").objectReferenceValue = rootAudio;
                soInt.FindProperty("pickupDropSound").objectReferenceValue = pickupClip;
                soInt.ApplyModifiedProperties();
            }

            AudioClip clapClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_EmoteClap.wav");
            AudioClip cheerClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_EmoteCheer.wav");
            PlayerVisuals visuals = playerRoot.GetComponent<PlayerVisuals>();
            if (visuals != null)
            {
                SerializedObject soVis = new SerializedObject(visuals);
                soVis.FindProperty("emoteAudioSource").objectReferenceValue = rootAudio;
                soVis.FindProperty("clapSound").objectReferenceValue = clapClip;
                soVis.FindProperty("cheerSound").objectReferenceValue = cheerClip;
                soVis.ApplyModifiedProperties();
            }

            if (playerRoot.GetComponent<PlayerWallet>() == null)
            {
                playerRoot.AddComponent<PlayerWallet>();
            }

            AudioClip elixirClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_ElixirDrink.wav");
            AudioClip hornClickClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_MegaphoneClick.wav");
            AudioClip footstepClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_Footstep.wav");
            PlayerToysController toysCtrl = playerRoot.GetComponent<PlayerToysController>();
            if (toysCtrl != null)
            {
                SerializedObject soToys = new SerializedObject(toysCtrl);
                soToys.FindProperty("audioSource").objectReferenceValue = rootAudio;
                soToys.FindProperty("elixirSound").objectReferenceValue = elixirClip;
                soToys.FindProperty("megaphoneClickSound").objectReferenceValue = hornClickClip;
                soToys.FindProperty("footstepSound").objectReferenceValue = footstepClip;
                soToys.ApplyModifiedProperties();
            }

            InspectionFlashlight torch = playerRoot.GetComponentInChildren<InspectionFlashlight>(true);
            if (torch != null)
            {
                AudioSource torchAudio = EnsureAudioSource(torch.gameObject, spatialBlend: 1f, minDistance: 1f, maxDistance: 10f, loop: false, playOnAwake: false, volume: 0.7f);
                SerializedObject soTorch = new SerializedObject(torch);
                soTorch.FindProperty("audioSource").objectReferenceValue = torchAudio;
                soTorch.FindProperty("clickSound").objectReferenceValue = clickClip;
                soTorch.ApplyModifiedProperties();
            }

            PrefabUtility.SaveAsPrefabAsset(playerRoot, playerPath);
            PrefabUtility.UnloadPrefabContents(playerRoot);
        }

        private static void WireRockNetworkPrefabAudio()
        {
            const string rockPath = "Assets/ProceduralRockNetwork.prefab";
            GameObject rockRoot = PrefabUtility.LoadPrefabContents(rockPath);
            if (rockRoot == null) return;

            AudioClip smashClip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/SFX_RockImpactSmash.wav");
            RockImpactBreaker breaker = rockRoot.GetComponent<RockImpactBreaker>();
            if (breaker != null)
            {
                SerializedObject so = new SerializedObject(breaker);
                so.FindProperty("smashImpactSound").objectReferenceValue = smashClip;
                so.ApplyModifiedProperties();
            }

            PrefabUtility.SaveAsPrefabAsset(rockRoot, rockPath);
            PrefabUtility.UnloadPrefabContents(rockRoot);
        }

        private static AudioSource EnsureAudioSource(GameObject target, float spatialBlend, float minDistance, float maxDistance, bool loop, bool playOnAwake, float volume)
        {
            AudioSource src = target.GetComponent<AudioSource>();
            if (src == null)
            {
                src = target.AddComponent<AudioSource>();
            }
            src.spatialBlend = spatialBlend;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = minDistance;
            src.maxDistance = maxDistance;
            src.loop = loop;
            src.playOnAwake = playOnAwake;
            src.volume = volume;
            EditorUtility.SetDirty(src);
            return src;
        }

        // --- Deterministic Procedural PCM Synthesis ---

        private static void GenerateSawBladeGrindLoop(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(101);

            float lp = 0f;
            float bp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                // Seamless loop modulation at integer cycles
                float mod = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 2f * t);
                float motor = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.14f;
                float teeth = Mathf.Sin(2f * Mathf.PI * 660f * t) * 0.12f + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.06f;

                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.22f * (white - lp);
                bp = (white - lp) * 0.45f; // Water coolant mist hiss

                float raw = (motor + teeth * mod + bp * 0.55f) * 0.52f;
                samples[i] = Mathf.Clamp(raw, -0.95f, 0.95f);
            }

            CrossfadeLoopEdges(samples, 1, 1024);
            WriteWav(path, samples, 1);
        }

        private static void GenerateSawMotorSpinLoop(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float val = Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.30f
                          + Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.15f
                          + Mathf.Sin(2f * Mathf.PI * 270f * t) * 0.07f;
                samples[i] = Mathf.Clamp(val, -0.9f, 0.9f);
            }
            CrossfadeLoopEdges(samples, 1, 512);
            WriteWav(path, samples, 1);
        }

        private static void GenerateSliceSuccessChime(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float env1 = Mathf.Exp(-t * 4.5f);
                float env2 = t > 0.09f ? Mathf.Exp(-(t - 0.09f) * 4.2f) : 0f;

                float chime1 = Mathf.Sin(2f * Mathf.PI * 784f * t) * 0.38f + Mathf.Sin(2f * Mathf.PI * 1568f * t) * 0.14f;
                float chime2 = Mathf.Sin(2f * Mathf.PI * 1174.66f * (t - 0.09f)) * 0.38f + Mathf.Sin(2f * Mathf.PI * 2349.32f * (t - 0.09f)) * 0.12f;

                samples[i] = Mathf.Clamp(chime1 * env1 + chime2 * env2, -0.95f, 0.95f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateRockImpactSmash(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(202);

            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                // Sub-bass impact thump with rapid pitch drop
                float freq = Mathf.Lerp(155f, 46f, Mathf.Clamp01(t * 10f));
                float thud = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 14f) * 0.85f;

                // Crack & pebble scatter
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.30f * (noise - lp);
                float crackEnv = Mathf.Exp(-t * 18f) * 0.65f;
                float pebbles = (t > 0.06f ? Mathf.Exp(-(t - 0.06f) * 6.5f) * 0.25f : 0f) *
                                (Mathf.Sin(t * 95f) > 0.6f ? 1f : 0.15f);

                samples[i] = Mathf.Clamp(thud + lp * crackEnv + noise * pebbles, -0.95f, 0.95f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateRockPickupDrop(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(303);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float thump = Mathf.Sin(2f * Mathf.PI * 115f * t) * Mathf.Exp(-t * 22f) * 0.55f;
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.18f * (grit - lp);
                samples[i] = Mathf.Clamp(thump + lp * Mathf.Exp(-t * 26f) * 0.35f, -0.9f, 0.9f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateQuarryMine(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(404);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                // Metallic pickaxe clink + falling gravel
                float clink = (Mathf.Sin(2f * Mathf.PI * 1480f * t) * 0.30f + Mathf.Sin(2f * Mathf.PI * 2310f * t) * 0.18f) * Mathf.Exp(-t * 15f);
                float thud = Mathf.Sin(2f * Mathf.PI * 95f * t) * Mathf.Exp(-t * 16f) * 0.45f;
                float grit = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.25f * (grit - lp);
                float gravel = lp * (t > 0.05f ? Mathf.Exp(-(t - 0.05f) * 8f) * 0.4f : 0f);
                samples[i] = Mathf.Clamp(clink + thud + gravel, -0.95f, 0.95f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateCoinTrade(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float e1 = Mathf.Exp(-t * 11f);
                float e2 = t > 0.08f ? Mathf.Exp(-(t - 0.08f) * 9f) : 0f;

                float c1 = Mathf.Sin(2f * Mathf.PI * 1975.5f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 3951f * t) * 0.12f;
                float c2 = Mathf.Sin(2f * Mathf.PI * 2637f * (t - 0.08f)) * 0.38f + Mathf.Sin(2f * Mathf.PI * 5274f * (t - 0.08f)) * 0.12f;
                samples[i] = Mathf.Clamp(c1 * e1 + c2 * e2, -0.95f, 0.95f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateFlashlightClick(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(505);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float snap = ((float)(rng.NextDouble() * 2.0 - 1.0) * 0.4f + Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.4f) * Mathf.Exp(-t * 65f);
                samples[i] = Mathf.Clamp(snap, -0.9f, 0.9f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateValleyAmbienceLoop(string path, float durationSec)
        {
            int frames = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[frames * 2];
            var rng = new System.Random(606);

            float lpL = 0f;
            float lpR = 0f;
            for (int i = 0; i < frames; i++)
            {
                float t = (float)i / SampleRate;
                float breeze = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);

                float nL = (float)(rng.NextDouble() * 2.0 - 1.0);
                float nR = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpL += 0.015f * (nL - lpL);
                lpR += 0.015f * (nR - lpR);

                samples[i * 2] = Mathf.Clamp(lpL * breeze * 1.4f, -0.8f, 0.8f);
                samples[i * 2 + 1] = Mathf.Clamp(lpR * breeze * 1.4f, -0.8f, 0.8f);
            }

            CrossfadeLoopEdges(samples, 2, 4096);
            WriteWav(path, samples, 2);
        }

        private static void GenerateCampfireCrackleLoop(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(707);

            float lp = 0f;
            float popEnv = 0f;
            for (int i = 0; i < count; i++)
            {
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.04f * (n - lp);

                if (rng.NextDouble() < 0.0007)
                {
                    popEnv = 0.6f + (float)rng.NextDouble() * 0.4f;
                }
                popEnv *= 0.992f;

                float rumble = lp * 1.3f;
                float crackle = n * popEnv * 0.45f;
                samples[i] = Mathf.Clamp((rumble + crackle) * 0.55f, -0.9f, 0.9f);
            }

            CrossfadeLoopEdges(samples, 1, 2048);
            WriteWav(path, samples, 1);
        }

        private static void GenerateGrinderBurrLoop(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(808);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float burr = Mathf.Sin(2f * Mathf.PI * 260f * t) * 0.20f + Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.14f;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.35f * (n - lp);
                float hiss = (n - lp) * 0.32f;
                samples[i] = Mathf.Clamp((burr + hiss) * 0.52f, -0.9f, 0.9f);
            }
            CrossfadeLoopEdges(samples, 1, 1024);
            WriteWav(path, samples, 1);
        }

        private static void GenerateCoreDrillLoop(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(909);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float motor = Mathf.Sin(2f * Mathf.PI * 135f * t) * 0.28f + Mathf.Sin(2f * Mathf.PI * 270f * t) * 0.14f;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.20f * (n - lp);
                samples[i] = Mathf.Clamp((motor + lp * 0.35f) * 0.55f, -0.9f, 0.9f);
            }
            CrossfadeLoopEdges(samples, 1, 1024);
            WriteWav(path, samples, 1);
        }

        private static void GenerateLatheChiselHit(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(1010);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float ping = (Mathf.Sin(2f * Mathf.PI * 1680f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 2520f * t) * 0.18f) * Mathf.Exp(-t * 18f);
                float tap = ((float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f) * Mathf.Exp(-t * 40f);
                samples[i] = Mathf.Clamp(ping + tap, -0.9f, 0.9f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateBuffingWheelLoop(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(1111);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float whir = Mathf.Sin(2f * Mathf.PI * 195f * t) * 0.18f + Mathf.Sin(2f * Mathf.PI * 390f * t) * 0.08f;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.12f * (n - lp);
                samples[i] = Mathf.Clamp((whir + lp * 0.26f) * 0.48f, -0.9f, 0.9f);
            }
            CrossfadeLoopEdges(samples, 1, 1024);
            WriteWav(path, samples, 1);
        }

        private static void GenerateAuctionGavel(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(1212);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float hit1 = (Mathf.Sin(2f * Mathf.PI * 190f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 460f * t) * 0.25f) * Mathf.Exp(-t * 22f);
                float t2 = t - 0.19f;
                float hit2 = t2 > 0f
                    ? (Mathf.Sin(2f * Mathf.PI * 205f * t2) * 0.58f + Mathf.Sin(2f * Mathf.PI * 490f * t2) * 0.26f) * Mathf.Exp(-t2 * 18f)
                    : 0f;
                float woodNoise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.15f * (Mathf.Exp(-t * 50f) + (t2 > 0f ? Mathf.Exp(-t2 * 50f) : 0f));
                samples[i] = Mathf.Clamp(hit1 + hit2 + woodNoise, -0.92f, 0.92f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateUpgradeChime(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            float[] freqs = { 587.33f, 783.99f, 1174.66f }; // D5 - G5 - D6 pentatonic jade chime
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float sum = 0f;
                for (int n = 0; n < freqs.Length; n++)
                {
                    float offset = n * 0.075f;
                    if (t >= offset)
                    {
                        float dt = t - offset;
                        sum += Mathf.Sin(2f * Mathf.PI * freqs[n] * dt) * Mathf.Exp(-dt * 4.5f) * (0.34f - n * 0.04f);
                    }
                }
                samples[i] = Mathf.Clamp(sum, -0.9f, 0.9f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateEmoteClap(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            var rng = new System.Random(1313);
            float lp = 0f;
            float[] hits = { 0.04f, 0.30f, 0.56f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += 0.45f * (n - lp);
                float body = n - lp * 0.4f;
                float sum = 0f;
                for (int h = 0; h < hits.Length; h++)
                {
                    float dt = t - hits[h];
                    if (dt >= 0f)
                    {
                        float env = Mathf.Exp(-dt * 28f);
                        float thump = Mathf.Sin(2f * Mathf.PI * 240f * dt) * 0.22f * Mathf.Exp(-dt * 42f);
                        sum += (body * 0.55f * env) + thump;
                    }
                }
                samples[i] = Mathf.Clamp(sum, -0.9f, 0.9f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateEmoteCheer(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5-E5-G5-C6 joyful arpeggio
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float sum = 0f;
                for (int n = 0; n < freqs.Length; n++)
                {
                    float onset = n * 0.06f;
                    if (t >= onset)
                    {
                        float dt = t - onset;
                        sum += Mathf.Sin(2f * Mathf.PI * freqs[n] * dt) * Mathf.Exp(-dt * 5.2f) * (0.28f - n * 0.02f);
                    }
                }
                samples[i] = Mathf.Clamp(sum, -0.9f, 0.9f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateTimeBell(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float env = Mathf.Exp(-t * 2.1f);
                float body = Mathf.Sin(2f * Mathf.PI * 293.66f * t) * 0.50f
                           + Mathf.Sin(2f * Mathf.PI * 440.00f * t) * 0.25f
                           + Mathf.Sin(2f * Mathf.PI * 587.33f * t) * 0.18f
                           + Mathf.Sin(2f * Mathf.PI * 880.00f * t) * Mathf.Exp(-t * 7.5f) * 0.22f;
                samples[i] = Mathf.Clamp(body * env, -0.92f, 0.92f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateGateUnlock(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float latch = t < 0.22f ? Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-t * 14f) * 0.45f : 0f;
                float chimeT = Mathf.Max(0f, t - 0.14f);
                float chime = t >= 0.14f
                    ? (Mathf.Sin(2f * Mathf.PI * 523.25f * chimeT) * 0.35f + Mathf.Sin(2f * Mathf.PI * 783.99f * chimeT) * 0.30f) * Mathf.Exp(-chimeT * 3.8f)
                    : 0f;
                samples[i] = Mathf.Clamp(latch + chime, -0.92f, 0.92f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateElixirDrink(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float freq = Mathf.Lerp(320f, 880f, t / durationSec) + Mathf.Sin(t * 42f) * 65f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / durationSec)) * Mathf.Exp(-t * 2.2f);
                samples[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.65f, -0.90f, 0.90f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateMegaphoneClick(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float click = Mathf.Sin(2f * Mathf.PI * 1450f * t) * Mathf.Exp(-t * 36f) * 0.55f;
                float ring = Mathf.Sin(2f * Mathf.PI * 620f * t) * Mathf.Exp(-t * 18f) * 0.30f;
                samples[i] = Mathf.Clamp(click + ring, -0.90f, 0.90f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateFireworkLaunch(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            System.Random rng = new System.Random(901);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float p = Mathf.Clamp01(t / durationSec);
                float whistle = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(540f, 1680f, p) * t) * 0.28f;
                float hiss = ((float)rng.NextDouble() * 2f - 1f) * 0.16f;
                float env = Mathf.Sin(Mathf.PI * p);
                samples[i] = Mathf.Clamp((whistle + hiss) * env, -0.90f, 0.90f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateFireworkBoom(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            System.Random rng = new System.Random(902);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float bass = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(115f, 38f, Mathf.Clamp01(t * 2.5f)) * t) * Mathf.Exp(-t * 6.0f) * 0.65f;
                float crackle = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 3.8f) * 0.45f;
                float sparkle = t > 0.12f ? Mathf.Sin(2f * Mathf.PI * 1920f * t) * Mathf.Sin(t * 38f) * Mathf.Exp(-t * 4.5f) * 0.12f : 0f;
                samples[i] = Mathf.Clamp(bass + crackle + sparkle, -0.92f, 0.92f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateFootstep(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            System.Random rng = new System.Random(903);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 65f, t / durationSec) * t) * Mathf.Exp(-t * 28f) * 0.55f;
                float grit = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 34f) * 0.28f;
                samples[i] = Mathf.Clamp(thud + grit, -0.90f, 0.90f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateThunderclap(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            System.Random rng = new System.Random(712);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float crackEnv = Mathf.Exp(-t * 14f);
                float rumbleEnv = Mathf.Exp(-t * 1.9f) * (0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 3.8f * t));
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.045f;
                float sub = Mathf.Sin(2f * Mathf.PI * (62f - t * 18f) * t) * 0.45f;
                float s = (white * crackEnv * 0.55f + (lp * 1.9f + sub) * rumbleEnv * 0.65f);
                samples[i] = Mathf.Clamp(s, -0.92f, 0.92f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateValleyTremor(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            System.Random rng = new System.Random(819);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float fadeIn = Mathf.Clamp01(t / 0.22f);
                float fadeOut = Mathf.Clamp01((durationSec - t) / 0.55f);
                float env = fadeIn * fadeOut;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.028f;
                float sub = Mathf.Sin(2f * Mathf.PI * (38f + 6f * Mathf.Sin(2f * Mathf.PI * 2.2f * t)) * t);
                float grit = white * Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 6.5f * t)) * 0.14f;
                samples[i] = Mathf.Clamp((lp * 1.6f + sub * 0.48f + grit) * env, -0.90f, 0.90f);
            }
            WriteWav(path, samples, 1);
        }

        private static void GenerateMotherlodeChime(string path, float durationSec)
        {
            int count = Mathf.RoundToInt(SampleRate * durationSec);
            float[] samples = new float[count];
            float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.50f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float s = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float start = k * 0.07f;
                    if (t >= start)
                    {
                        float dt = t - start;
                        float env = Mathf.Exp(-dt * (2.8f + k * 0.4f)) * Mathf.Clamp01(dt * 80f);
                        s += Mathf.Sin(2f * Mathf.PI * freqs[k] * dt) * env * 0.26f;
                        s += Mathf.Sin(2f * Mathf.PI * freqs[k] * 2f * dt) * env * 0.08f;
                    }
                }
                samples[i] = Mathf.Clamp(s, -0.90f, 0.90f);
            }
            WriteWav(path, samples, 1);
        }

        private static void CrossfadeLoopEdges(float[] samples, int channels, int fadeFrames)
        {
            int totalFrames = samples.Length / channels;
            int count = Mathf.Min(fadeFrames, totalFrames / 4);
            for (int f = 0; f < count; f++)
            {
                float alpha = (float)f / count;
                int tailFrame = totalFrames - count + f;
                for (int c = 0; c < channels; c++)
                {
                    float headVal = samples[f * channels + c];
                    float tailVal = samples[tailFrame * channels + c];
                    samples[f * channels + c] = Mathf.Lerp(tailVal, headVal, alpha);
                }
            }
        }

        private static void WriteWav(string path, float[] samples, int channels)
        {
            using FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using BinaryWriter bw = new BinaryWriter(fs);

            int byteRate = SampleRate * channels * 2;
            int dataSize = samples.Length * 2;

            // RIFF header
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataSize);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

            // fmt chunk
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)channels);
            bw.Write(SampleRate);
            bw.Write(byteRate);
            bw.Write((short)(channels * 2));
            bw.Write((short)16);

            // data chunk
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataSize);

            for (int i = 0; i < samples.Length; i++)
            {
                short pcm = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
                bw.Write(pcm);
            }
        }
    }
}
#endif
