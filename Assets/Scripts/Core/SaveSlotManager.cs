using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using SeekingForJade.Economy;
using SeekingForJade.Environment;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Core
{
    /// <summary>
    /// JSON persistence service for Host workshop save slots (cash, playtime, and procedural/crafted rocks).
    /// </summary>
    public static class SaveSlotManager
    {
        [Serializable]
        public class SavedRockRecord
        {
            public Vector3 position;
            public Quaternion rotation;
            public int rockSeed;
            public string rockDataName;
            public float weightKg;
            public JadeRarity rarity;
            public float translucency;
            public float purity;
            public float crackSeverity;
            public Color primaryColor;
            public Color veinColor;
            public float basePricePerKg;
            public bool isSliced;
            public bool isTapeWrapped;
            public CutMethod cutMethod;
            public float cutEfficiency;
            public Vector3 sliceLocalPoint;
            public Vector3 sliceLocalNormal;
            public bool isPositiveSide;
            public bool hasWindow;
            public float windowQuality;
            public float polishLevel;
            public CraftedForm craftedForm;
            public float craftQuality;
            public bool hasCoreDrilled;
            public BoulderOrigin boulderOrigin;
            public float originValueMultiplier = 1.0f;
            public ushort modifiers;
            public JadeDeityRelic relicType;

            public static SavedRockRecord FromRock(ProceduralRock rock)
            {
                return FromNetworkState(rock.CaptureNetworkState(), rock.transform.position, rock.transform.rotation);
            }

            public static SavedRockRecord FromNetworkState(RockNetworkState s, Vector3 pos = default, Quaternion rot = default)
            {
                return new SavedRockRecord
                {
                    position = pos,
                    rotation = rot,
                    rockSeed = s.RockSeed,
                    rockDataName = s.RockDataName.ToString(),
                    weightKg = s.WeightKg,
                    rarity = s.Rarity,
                    translucency = s.Translucency,
                    purity = s.Purity,
                    crackSeverity = s.CrackSeverity,
                    primaryColor = s.PrimaryColor,
                    veinColor = s.VeinColor,
                    basePricePerKg = s.BasePricePerKg,
                    isSliced = s.IsSliced,
                    isTapeWrapped = s.IsTapeWrapped,
                    cutMethod = s.CutMethod,
                    cutEfficiency = s.CutEfficiency,
                    sliceLocalPoint = s.SliceLocalPoint,
                    sliceLocalNormal = s.SliceLocalNormal,
                    isPositiveSide = s.IsPositiveSide,
                    hasWindow = s.HasWindow,
                    windowQuality = s.WindowQuality,
                    polishLevel = s.PolishLevel,
                    craftedForm = s.CraftedForm,
                    craftQuality = s.CraftQuality,
                    hasCoreDrilled = s.HasCoreDrilled,
                    boulderOrigin = s.Origin,
                    originValueMultiplier = s.OriginValueMultiplier > 0.01f ? s.OriginValueMultiplier : 1.0f,
                    modifiers = (ushort)s.Modifiers,
                    relicType = s.RelicType
                };
            }

            public RockNetworkState ToNetworkState()
            {
                return new RockNetworkState
                {
                    RockSeed = rockSeed,
                    RockDataName = string.IsNullOrEmpty(rockDataName) ? default : new FixedString64Bytes(rockDataName),
                    WeightKg = weightKg,
                    Rarity = rarity,
                    Translucency = translucency,
                    Purity = purity,
                    CrackSeverity = crackSeverity,
                    PrimaryColor = primaryColor,
                    VeinColor = veinColor,
                    BasePricePerKg = basePricePerKg,
                    IsInitialized = true,
                    IsSliced = isSliced,
                    IsTapeWrapped = isTapeWrapped,
                    CutMethod = cutMethod,
                    CutEfficiency = cutEfficiency,
                    IsMarketDisplay = false,
                    MarketPrice = 0,
                    SliceLocalPoint = sliceLocalPoint,
                    SliceLocalNormal = sliceLocalNormal,
                    IsPositiveSide = isPositiveSide,
                    HasWindow = hasWindow,
                    WindowQuality = windowQuality,
                    PolishLevel = polishLevel,
                    CraftedForm = craftedForm,
                    CraftQuality = craftQuality,
                    HasCoreDrilled = hasCoreDrilled,
                    Origin = boulderOrigin,
                    OriginValueMultiplier = originValueMultiplier > 0.01f ? originValueMultiplier : 1.0f,
                    Modifiers = (JadeModifier)modifiers,
                    RelicType = relicType
                };
            }
        }

        [Serializable]
        public class SavedTrophySlot
        {
            public int slotIndex;
            public SavedRockRecord rock;
        }

        [Serializable]
        public class SavedContractRecord
        {
            public int contractId;
            public int category;
            public string buyerName;
            public CraftedForm requiredForm;
            public JadeRarity minRarity;
            public ushort requiredModifier;
            public bool requireMirrorPolish;
            public byte targetCount;
            public byte currentCount;
            public float timeRemaining;
            public int bonusPercent;
            public int flatBonusCash;
        }

        [Serializable]
        public class GameSaveData
        {
            public string slotId;
            public string saveName;
            public string createdUtc;
            public string lastPlayedUtc;
            public float playTimeSeconds;
            public string startingMode;
            public int hostCash;
            public int savedRockCount;
            public int hostLifetimeEarnings;
            public int hostTotalSales;
            public int hostTotalCrafted;
            public bool hasUvTorchUpgrade;
            public bool hasLaserWireSaw;
            public bool hasHydraulicClamps;
            public int workshopCharmMask;
            public int questExamIndex;
            public bool questStep0;
            public bool questStep1;
            public bool questStep2;
            public bool questAllExamsCompleted;
            public int questOrdersCompleted;
            public int questActiveOrderSeed;
            public int questPinnedSlot;
            public List<SavedContractRecord> questActiveContracts = new List<SavedContractRecord>();
            public List<SavedContractRecord> questBoardContracts = new List<SavedContractRecord>();
            public bool zoneRiverbedUnlocked;
            public bool zoneQuarryUnlocked;
            public int currentDayNumber = 1;
            public int quotaCycleIndex = 1;
            public int quotasPaidCount = 0;
            public bool zoneLaoKengUnlocked;
            public int compendiumOriginMask;
            public int compendiumRarityMask;
            public int compendiumFormMask;
            public int compendiumHighestSale;
            public int compendiumTotalTrophies;
            public int compendiumModifierMask;
            public int compendiumRelicMask;
            public List<CompendiumGalleryEntry> compendiumGallery = new List<CompendiumGalleryEntry>();
            public float timeOfDay01 = 0.36f;
            public int curiositiesUnlockedMask;
            public int fireworkCharges;
            public int hostEquippedCostume;
            public List<SavedTrophySlot> trophySlots = new List<SavedTrophySlot>();
            public List<SavedRockRecord> handcartRocks = new List<SavedRockRecord>();
            public List<SavedRockRecord> rocks = new List<SavedRockRecord>();
        }

        public static GameSaveData ActiveSave { get; private set; }
        public static bool IsLoadingExistingSave { get; private set; }
        public static bool HasActiveSave => ActiveSave != null;

        private static string SavesDirectory => Path.Combine(Application.persistentDataPath, "Saves");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveSave = null;
            IsLoadingExistingSave = false;
        }

        public static List<GameSaveData> ListAllSaves()
        {
            List<GameSaveData> results = new List<GameSaveData>();
            string dir = SavesDirectory;
            if (!Directory.Exists(dir))
            {
                return results;
            }

            string[] files = Directory.GetFiles(dir, "*.json");
            for (int i = 0; i < files.Length; i++)
            {
                try
                {
                    string json = File.ReadAllText(files[i]);
                    if (string.IsNullOrWhiteSpace(json)) continue;

                    GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                    if (data != null && !string.IsNullOrEmpty(data.slotId))
                    {
                        results.Add(data);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveSlotManager] Skipped unreadable save file '{files[i]}': {ex.Message}");
                }
            }

            results.Sort((a, b) => string.CompareOrdinal(b.lastPlayedUtc, a.lastPlayedUtc));
            return results;
        }

        public static GameSaveData GetMostRecentSave()
        {
            List<GameSaveData> saves = ListAllSaves();
            return saves.Count > 0 ? saves[0] : null;
        }

        public static GameSaveData CreateNewSave(string saveName, int startingCash, string startingMode)
        {
            string cleanName = string.IsNullOrWhiteSpace(saveName) ? "Jade Workshop" : saveName.Trim();
            string nowIso = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

            GameSaveData data = new GameSaveData
            {
                slotId = "save_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmssfff", CultureInfo.InvariantCulture),
                saveName = cleanName,
                createdUtc = nowIso,
                lastPlayedUtc = nowIso,
                playTimeSeconds = 0f,
                startingMode = string.IsNullOrWhiteSpace(startingMode) ? "Standard" : startingMode,
                hostCash = Mathf.Max(0, startingCash),
                savedRockCount = 0,
                rocks = new List<SavedRockRecord>()
            };

            WriteSaveFile(data);
            ActiveSave = data;
            IsLoadingExistingSave = false;
            return data;
        }

        public static bool SelectExistingSave(string slotId)
        {
            if (string.IsNullOrEmpty(slotId)) return false;

            string path = GetSavePath(slotId);
            if (!File.Exists(path)) return false;

            try
            {
                string json = File.ReadAllText(path);
                GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null || string.IsNullOrEmpty(data.slotId)) return false;

                if (data.rocks == null)
                {
                    data.rocks = new List<SavedRockRecord>();
                }

                ActiveSave = data;
                IsLoadingExistingSave = true;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSlotManager] Failed to load save '{slotId}': {ex.Message}");
                return false;
            }
        }

        public static bool DeleteSave(string slotId)
        {
            if (string.IsNullOrEmpty(slotId)) return false;

            string path = GetSavePath(slotId);
            if (ActiveSave != null && ActiveSave.slotId == slotId)
            {
                ClearActiveSession();
            }

            if (File.Exists(path))
            {
                File.Delete(path);
                CompendiumPhotoStudio.DeleteSlotPhotos(slotId);
                return true;
            }
            CompendiumPhotoStudio.DeleteSlotPhotos(slotId);
            return false;
        }

        public static bool SaveCurrentWorldState(float additionalPlayTimeSeconds = 0f)
        {
            if (ActiveSave == null) return false;
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && !NetworkManager.Singleton.IsServer)
            {
                return false;
            }

            PlayerWallet hostWallet = GetHostWallet();
            if (hostWallet != null)
            {
                ActiveSave.hostCash = hostWallet.Cash;
            }

            PlayerProgression hostProg = GetHostProgression();
            if (hostProg != null)
            {
                ActiveSave.hostLifetimeEarnings = hostProg.LifetimeEarnings;
                ActiveSave.hostTotalSales = hostProg.TotalSalesCount;
                ActiveSave.hostTotalCrafted = hostProg.TotalCraftedCount;
            }

            if (WorkshopUpgradeStation.Instance != null)
            {
                ActiveSave.hasUvTorchUpgrade = WorkshopUpgradeStation.Instance.IsUvTorchUnlocked;
                ActiveSave.hasLaserWireSaw = WorkshopUpgradeStation.Instance.IsLaserWireSawUnlocked;
                ActiveSave.hasHydraulicClamps = WorkshopUpgradeStation.Instance.IsHydraulicClampsUnlocked;
                ActiveSave.workshopCharmMask = WorkshopUpgradeStation.Instance.CaptureCharmMask();
            }

            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.CaptureSaveData(
                    out ActiveSave.questExamIndex,
                    out ActiveSave.questStep0,
                    out ActiveSave.questStep1,
                    out ActiveSave.questStep2,
                    out ActiveSave.questAllExamsCompleted,
                    out ActiveSave.questOrdersCompleted,
                    out ActiveSave.questActiveOrderSeed
                );
                QuestManager.Instance.CaptureContractsSaveData(
                    out ActiveSave.questActiveContracts,
                    out ActiveSave.questBoardContracts,
                    out ActiveSave.questPinnedSlot
                );
            }

            if (ValleyZoneManager.Instance != null)
            {
                ValleyZoneManager.Instance.CaptureSaveData(
                    out ActiveSave.zoneRiverbedUnlocked,
                    out ActiveSave.zoneQuarryUnlocked,
                    out ActiveSave.zoneLaoKengUnlocked
                );
            }

            if (JadeCompendiumManager.Instance != null)
            {
                JadeCompendiumManager.Instance.CaptureSaveData(
                    out ActiveSave.compendiumOriginMask,
                    out ActiveSave.compendiumRarityMask,
                    out ActiveSave.compendiumFormMask,
                    out ActiveSave.compendiumHighestSale,
                    out ActiveSave.compendiumTotalTrophies,
                    out ActiveSave.compendiumModifierMask,
                    out ActiveSave.compendiumRelicMask
                );
                ActiveSave.compendiumGallery = JadeCompendiumManager.Instance.CaptureGallerySaveData();
            }

            if (DayNightCycleManager.Instance != null)
            {
                DayNightCycleManager.Instance.CaptureSaveData(out ActiveSave.timeOfDay01);
                DayNightCycleManager.Instance.CaptureQuotaSaveData(
                    out ActiveSave.currentDayNumber,
                    out ActiveSave.quotaCycleIndex,
                    out ActiveSave.quotasPaidCount
                );
            }

            if (CuriositiesShop.Instance != null)
            {
                CuriositiesShop.Instance.CaptureSaveData(out ActiveSave.curiositiesUnlockedMask, out ActiveSave.fireworkCharges);
            }

            if (PlayerToysController.LocalInstance != null)
            {
                ActiveSave.hostEquippedCostume = (int)PlayerToysController.LocalInstance.EquippedCostume;
            }

            if (ActiveSave.handcartRocks == null) ActiveSave.handcartRocks = new List<SavedRockRecord>();
            else ActiveSave.handcartRocks.Clear();
            if (BazaarHandcart.Instance != null)
            {
                List<RockNetworkState> cartStates = BazaarHandcart.Instance.CaptureSaveRocks();
                for (int c = 0; c < cartStates.Count; c++)
                {
                    ActiveSave.handcartRocks.Add(SavedRockRecord.FromNetworkState(cartStates[c]));
                }
            }

            if (ActiveSave.trophySlots == null) ActiveSave.trophySlots = new List<SavedTrophySlot>();
            else ActiveSave.trophySlots.Clear();

            if (TrophyShowcaseStation.Instance != null)
            {
                for (int s = 0; s < TrophyShowcaseStation.SlotCount; s++)
                {
                    RockNetworkState slotState = TrophyShowcaseStation.Instance.GetSlotState(s);
                    if (!slotState.IsInitialized) continue;

                    ActiveSave.trophySlots.Add(new SavedTrophySlot
                    {
                        slotIndex = s,
                        rock = SavedRockRecord.FromNetworkState(slotState)
                    });
                }
            }

            if (ActiveSave.rocks == null)
            {
                ActiveSave.rocks = new List<SavedRockRecord>();
            }
            else
            {
                ActiveSave.rocks.Clear();
            }

            ProceduralRock[] allRocks = UnityEngine.Object.FindObjectsByType<ProceduralRock>();
            for (int i = 0; i < allRocks.Length; i++)
            {
                ProceduralRock rock = allRocks[i];
                if (rock == null || rock.IsMarketDisplay) continue;
                ActiveSave.rocks.Add(SavedRockRecord.FromRock(rock));
            }

            ActiveSave.savedRockCount = ActiveSave.rocks.Count;
            ActiveSave.playTimeSeconds += Mathf.Max(0f, additionalPlayTimeSeconds);
            ActiveSave.lastPlayedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

            WriteSaveFile(ActiveSave);
            return true;
        }

        public static void ApplyLoadedSaveToServerWorld()
        {
            if (ActiveSave == null) return;
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && !NetworkManager.Singleton.IsServer)
            {
                return;
            }

            PlayerWallet hostWallet = GetHostWallet();
            if (hostWallet != null)
            {
                hostWallet.ServerSetCash(ActiveSave.hostCash);
            }

            PlayerProgression hostProg = GetHostProgression();
            if (hostProg != null)
            {
                hostProg.ServerRestoreProgression(
                    ActiveSave.hostLifetimeEarnings,
                    ActiveSave.hostTotalSales,
                    ActiveSave.hostTotalCrafted
                );
            }

            if (WorkshopUpgradeStation.Instance != null)
            {
                WorkshopUpgradeStation.Instance.ServerRestoreUpgrades(
                    ActiveSave.hasUvTorchUpgrade,
                    ActiveSave.hasLaserWireSaw,
                    ActiveSave.hasHydraulicClamps,
                    ActiveSave.workshopCharmMask
                );
            }

            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.ServerRestoreState(
                    ActiveSave.questExamIndex,
                    ActiveSave.questStep0,
                    ActiveSave.questStep1,
                    ActiveSave.questStep2,
                    ActiveSave.questAllExamsCompleted,
                    ActiveSave.questOrdersCompleted,
                    ActiveSave.questActiveOrderSeed
                );
                QuestManager.Instance.ServerRestoreContracts(
                    ActiveSave.questActiveContracts,
                    ActiveSave.questBoardContracts,
                    ActiveSave.questPinnedSlot
                );
            }

            if (ValleyZoneManager.Instance != null)
            {
                ValleyZoneManager.Instance.ServerRestoreState(
                    ActiveSave.zoneRiverbedUnlocked,
                    ActiveSave.zoneQuarryUnlocked,
                    ActiveSave.zoneLaoKengUnlocked
                );
            }

            if (JadeCompendiumManager.Instance != null)
            {
                JadeCompendiumManager.Instance.ServerRestoreState(
                    ActiveSave.compendiumOriginMask,
                    ActiveSave.compendiumRarityMask,
                    ActiveSave.compendiumFormMask,
                    ActiveSave.compendiumHighestSale,
                    ActiveSave.compendiumTotalTrophies,
                    ActiveSave.compendiumModifierMask,
                    ActiveSave.compendiumRelicMask
                );
                JadeCompendiumManager.Instance.ServerRestoreGallery(ActiveSave.compendiumGallery);
            }

            if (DayNightCycleManager.Instance != null)
            {
                if (ActiveSave.timeOfDay01 > 0.001f)
                {
                    DayNightCycleManager.Instance.ServerRestoreState(ActiveSave.timeOfDay01);
                }
                DayNightCycleManager.Instance.ServerRestoreQuotaState(
                    ActiveSave.currentDayNumber > 0 ? ActiveSave.currentDayNumber : 1,
                    ActiveSave.quotaCycleIndex > 0 ? ActiveSave.quotaCycleIndex : 1,
                    ActiveSave.quotasPaidCount
                );
            }

            if (CuriositiesShop.Instance != null)
            {
                CuriositiesShop.Instance.ServerRestoreState(ActiveSave.curiositiesUnlockedMask, ActiveSave.fireworkCharges);
            }

            if (PlayerToysController.LocalInstance != null && ActiveSave.hostEquippedCostume > 0)
            {
                ArtisanCostumeType savedCostume = (ArtisanCostumeType)ActiveSave.hostEquippedCostume;
                if (CuriositiesShop.IsCostumeUnlocked(savedCostume))
                {
                    PlayerToysController.LocalInstance.SetCostumeLocal(savedCostume);
                }
            }

            if (BazaarHandcart.Instance != null)
            {
                List<RockNetworkState> restoredCart = new List<RockNetworkState>(BazaarHandcart.MaxCapacity);
                if (ActiveSave.handcartRocks != null)
                {
                    for (int c = 0; c < ActiveSave.handcartRocks.Count && c < BazaarHandcart.MaxCapacity; c++)
                    {
                        if (ActiveSave.handcartRocks[c] != null)
                        {
                            restoredCart.Add(ActiveSave.handcartRocks[c].ToNetworkState());
                        }
                    }
                }
                BazaarHandcart.Instance.ServerRestoreRocks(restoredCart);
            }

            if (TrophyShowcaseStation.Instance != null)
            {
                for (int s = 0; s < TrophyShowcaseStation.SlotCount; s++)
                {
                    TrophyShowcaseStation.Instance.ServerSetSlotState(s, default);
                }
                if (ActiveSave.trophySlots != null)
                {
                    for (int s = 0; s < ActiveSave.trophySlots.Count; s++)
                    {
                        SavedTrophySlot entry = ActiveSave.trophySlots[s];
                        if (entry != null && entry.rock != null)
                        {
                            TrophyShowcaseStation.Instance.ServerSetSlotState(entry.slotIndex, entry.rock.ToNetworkState());
                        }
                    }
                }
            }

            if (IsLoadingExistingSave && ActiveSave.rocks != null)
            {
                ProceduralRock[] existing = UnityEngine.Object.FindObjectsByType<ProceduralRock>();
                for (int i = 0; i < existing.Length; i++)
                {
                    ProceduralRock rock = existing[i];
                    if (rock == null || rock.IsMarketDisplay) continue;

                    if (rock.TryGetComponent<NetworkObject>(out var netObj) && netObj.IsSpawned)
                    {
                        netObj.Despawn(true);
                    }
                    else
                    {
                        UnityEngine.Object.Destroy(rock.gameObject);
                    }
                }

                for (int i = 0; i < ActiveSave.rocks.Count; i++)
                {
                    SavedRockRecord rec = ActiveSave.rocks[i];
                    if (rec == null) continue;

                    RockData data = ProceduralRockGenerator.GetRockDataByName(rec.rockDataName);
                    GameObject rockObj = ProceduralRockGenerator.CreateRockGameObject(data, rec.rockSeed, rec.position);
                    if (rockObj == null) continue;

                    rockObj.transform.rotation = rec.rotation;
                    if (rockObj.TryGetComponent<ProceduralRock>(out var spawnedRock))
                    {
                        spawnedRock.ServerRestoreSavedState(rec.ToNetworkState());
                    }
                }
            }

            IsLoadingExistingSave = false;
        }

        public static void ClearActiveSession()
        {
            ActiveSave = null;
            IsLoadingExistingSave = false;
            CompendiumPhotoStudio.ClearMemoryCache();
        }

        public static string FormatPlayTime(float seconds)
        {
            int totalMinutes = Mathf.Max(0, Mathf.FloorToInt(seconds / 60f));
            int hours = totalMinutes / 60;
            int mins = totalMinutes % 60;
            return hours > 0 ? $"{hours}h {mins}m" : $"{mins}m";
        }

        public static string FormatDateLabel(string utcIso)
        {
            if (DateTime.TryParse(utcIso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
            {
                return parsed.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            }
            return "Unknown";
        }

        private static PlayerWallet GetHostWallet()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                return PlayerWallet.GetForClient(NetworkManager.ServerClientId);
            }
            return PlayerWallet.LocalInstance;
        }

        private static PlayerProgression GetHostProgression()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                return PlayerProgression.GetForClient(NetworkManager.ServerClientId);
            }
            return PlayerProgression.LocalInstance;
        }

        private static string GetSavePath(string slotId)
        {
            return Path.Combine(SavesDirectory, $"{slotId}.json");
        }

        private static void WriteSaveFile(GameSaveData data)
        {
            Directory.CreateDirectory(SavesDirectory);
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(GetSavePath(data.slotId), json);
        }
    }
}
