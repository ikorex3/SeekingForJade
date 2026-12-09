using System;
using System.Collections.Generic;
using SeekingForJade.Core;
using SeekingForJade.Jade;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    /// <summary>
    /// Server-authoritative Collector's Jade Compendium tracking discovered BoulderOrigins,
    /// JadeRarities, CraftedForms, Rare Modifiers, Deity Relics, highest single sale, showcased trophies,
    /// and an illustrated 3D Masterpiece Photo Gallery (up to 30 featured entries).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class JadeCompendiumManager : NetworkBehaviour
    {
        public const int MaxGalleryEntries = 30;

        public static JadeCompendiumManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private readonly NetworkVariable<int> netOriginMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netRarityMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netFormMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netHighestSingleSale = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netTotalTrophiesMounted = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netModifierMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<int> netRelicMask = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private int localOriginMask;
        private int localRarityMask;
        private int localFormMask;
        private int localHighestSingleSale;
        private int localTotalTrophiesMounted;
        private int localModifierMask;
        private int localRelicMask;
        private int nextEntrySeq = 1;

        private readonly List<CompendiumGalleryEntry> galleryEntries = new List<CompendiumGalleryEntry>(MaxGalleryEntries);

        public int OriginMask => IsSpawned ? netOriginMask.Value : localOriginMask;
        public int RarityMask => IsSpawned ? netRarityMask.Value : localRarityMask;
        public int FormMask => IsSpawned ? netFormMask.Value : localFormMask;
        public int HighestSingleSale => IsSpawned ? netHighestSingleSale.Value : localHighestSingleSale;
        public int TotalTrophiesMounted => IsSpawned ? netTotalTrophiesMounted.Value : localTotalTrophiesMounted;
        public int ModifierMask => IsSpawned ? netModifierMask.Value : localModifierMask;
        public int RelicMask => IsSpawned ? netRelicMask.Value : localRelicMask;
        public IReadOnlyList<CompendiumGalleryEntry> GalleryEntries => galleryEntries;

        public event Action OnGalleryUpdated;

        private void Awake()
        {
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;

            if (IsServer)
            {
                netOriginMask.Value = localOriginMask;
                netRarityMask.Value = localRarityMask;
                netFormMask.Value = localFormMask;
                netHighestSingleSale.Value = localHighestSingleSale;
                netTotalTrophiesMounted.Value = localTotalTrophiesMounted;
                netModifierMask.Value = localModifierMask;
                netRelicMask.Value = localRelicMask;
            }
            else
            {
                localOriginMask = netOriginMask.Value;
                localRarityMask = netRarityMask.Value;
                localFormMask = netFormMask.Value;
                localHighestSingleSale = netHighestSingleSale.Value;
                localTotalTrophiesMounted = netTotalTrophiesMounted.Value;
                localModifierMask = netModifierMask.Value;
                localRelicMask = netRelicMask.Value;
                RequestGallerySyncServerRpc();
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        public bool IsOriginDiscovered(BoulderOrigin origin) => (OriginMask & (1 << (int)origin)) != 0;
        public bool IsRarityDiscovered(JadeRarity rarity) => (RarityMask & (1 << (int)rarity)) != 0;
        public bool IsFormDiscovered(CraftedForm form) => (FormMask & (1 << (int)form)) != 0;
        public bool IsModifierDiscovered(JadeModifier modifierFlag) => modifierFlag != JadeModifier.None && (ModifierMask & (int)modifierFlag) != 0;
        public bool IsRelicDiscovered(JadeDeityRelic relic) => relic != JadeDeityRelic.None && (RelicMask & (1 << ((int)relic - 1))) != 0;

        public void ServerRecordRockDiscovery(ProceduralRock rock, bool revealRarityAndForm = false)
        {
            if (IsSpawned && !IsServer) return;
            if (rock == null) return;

            int originBit = 1 << Mathf.Clamp((int)rock.Origin, 0, 15);
            bool newOrigin = (OriginMask & originBit) == 0;
            if (newOrigin)
            {
                localOriginMask = OriginMask | originBit;
                if (IsSpawned) netOriginMask.Value = localOriginMask;
                NotifyDiscovery($"COMPENDIUM: Logged {BoulderOriginUtility.GetDisplayName(rock.Origin)} Origin!");
            }

            if (revealRarityAndForm || rock.HasExposedJade)
            {
                int rarityBit = 1 << Mathf.Clamp((int)rock.Quality.rarity, 0, 15);
                bool newRarity = (RarityMask & rarityBit) == 0;
                if (newRarity)
                {
                    localRarityMask = RarityMask | rarityBit;
                    if (IsSpawned) netRarityMask.Value = localRarityMask;
                    if (JadeRarityUtility.IsAtLeast(rock.Quality.rarity, JadeRarity.AppleGreen))
                    {
                        NotifyDiscovery($"COMPENDIUM: Discovered {JadeRarityUtility.GetDisplayName(rock.Quality.rarity)} Jade!");
                    }
                }

                if (rock.Form != CraftedForm.DeityRelic)
                {
                    int formBit = 1 << Mathf.Clamp((int)rock.Form, 0, 15);
                    if ((FormMask & formBit) == 0)
                    {
                        localFormMask = FormMask | formBit;
                        if (IsSpawned) netFormMask.Value = localFormMask;
                    }
                }

                if (rock.Modifiers != JadeModifier.None)
                {
                    int newModBits = (int)rock.Modifiers & ~ModifierMask;
                    if (newModBits != 0)
                    {
                        localModifierMask = ModifierMask | (int)rock.Modifiers;
                        if (IsSpawned) netModifierMask.Value = localModifierMask;
                        NotifyDiscovery($"COMPENDIUM: Logged Rare Trait [{JadeModifierUtility.GetShortTags((JadeModifier)newModBits)}]!");
                    }
                }

                if (rock.RelicType != JadeDeityRelic.None)
                {
                    int relicBit = 1 << ((int)rock.RelicType - 1);
                    if ((RelicMask & relicBit) == 0)
                    {
                        localRelicMask = RelicMask | relicBit;
                        if (IsSpawned) netRelicMask.Value = localRelicMask;
                        NotifyDiscovery($"COMPENDIUM: Mythic Relic Logged — {JadeRelicUtility.GetDisplayName(rock.RelicType)}!");
                    }
                }
            }
        }

        public void ServerRecordGalleryMasterpiece(ProceduralRock rock, int appraisedPrice, bool isShowcased)
        {
            if (IsSpawned && !IsServer) return;
            if (rock == null || !rock.HasExposedJade) return;
            ServerRecordGalleryMasterpiece(rock.CaptureNetworkState(), appraisedPrice, isShowcased);
        }

        public void ServerRecordGalleryMasterpiece(RockNetworkState state, int appraisedPrice, bool isShowcased)
        {
            if (IsSpawned && !IsServer) return;
            if (!state.IsInitialized) return;
            if (state.CraftedForm == CraftedForm.RawBoulder && !state.HasWindow && !state.IsSliced && state.RelicType == JadeDeityRelic.None)
            {
                return;
            }

            string id = $"g_{DateTime.UtcNow:yyyyMMddHHmmss}_{state.RockSeed}_{nextEntrySeq++}";
            string title = state.RelicType != JadeDeityRelic.None
                ? JadeRelicUtility.GetDisplayName(state.RelicType)
                : CraftedFormUtility.GetDisplayName(state.CraftedForm);

            CompendiumGalleryEntry entry = new CompendiumGalleryEntry
            {
                entryId = id,
                rockSeed = state.RockSeed,
                rockDataName = state.RockDataName.ToString(),
                title = title,
                origin = state.Origin,
                rarity = state.Rarity,
                form = state.CraftedForm,
                modifiers = (ushort)state.Modifiers,
                relicType = state.RelicType,
                polishLevel = state.PolishLevel,
                translucency = state.Translucency,
                purity = state.Purity,
                crackSeverity = state.CrackSeverity,
                primaryColor = state.PrimaryColor,
                veinColor = state.VeinColor,
                isSliced = state.IsSliced,
                sliceLocalPoint = state.SliceLocalPoint,
                sliceLocalNormal = state.SliceLocalNormal,
                isPositiveSide = state.IsPositiveSide,
                price = Mathf.Max(0, appraisedPrice),
                isShowcased = isShowcased,
                photoFileName = $"{id}.png"
            };

            if (IsSpawned)
            {
                RecordGalleryEntryClientRpc(
                    entry.entryId,
                    entry.rockSeed,
                    entry.rockDataName,
                    entry.title,
                    (byte)entry.origin,
                    (byte)entry.rarity,
                    (byte)entry.form,
                    entry.modifiers,
                    (byte)entry.relicType,
                    entry.polishLevel,
                    entry.translucency,
                    entry.purity,
                    entry.crackSeverity,
                    entry.primaryColor,
                    entry.veinColor,
                    entry.isSliced,
                    entry.sliceLocalPoint,
                    entry.sliceLocalNormal,
                    entry.isPositiveSide,
                    entry.price,
                    entry.isShowcased
                );
            }
            else
            {
                AppendGalleryEntryLocal(entry);
            }
        }

        private void AppendGalleryEntryLocal(CompendiumGalleryEntry entry)
        {
            if (entry == null || string.IsNullOrEmpty(entry.entryId)) return;

            for (int i = 0; i < galleryEntries.Count; i++)
            {
                if (galleryEntries[i].entryId == entry.entryId) return;
            }

            galleryEntries.Insert(0, entry);
            TrimGalleryToCap();

            string slotId = SaveSlotManager.ActiveSave != null ? SaveSlotManager.ActiveSave.slotId : "";
            CompendiumPhotoStudio.CaptureOrLoadSnapshot(entry, slotId);
            OnGalleryUpdated?.Invoke();
        }

        private void TrimGalleryToCap()
        {
            while (galleryEntries.Count > MaxGalleryEntries)
            {
                // Preserve newest entry (index 0) and Deity Relics when dropping lowest-value older entries
                int dropIdx = galleryEntries.Count - 1;
                int lowestScore = int.MaxValue;
                for (int i = 1; i < galleryEntries.Count; i++)
                {
                    CompendiumGalleryEntry candidate = galleryEntries[i];
                    int score = candidate.price + (candidate.relicType != JadeDeityRelic.None ? 1000000 : 0);
                    if (score <= lowestScore)
                    {
                        lowestScore = score;
                        dropIdx = i;
                    }
                }
                galleryEntries.RemoveAt(dropIdx);
            }
        }

        [ClientRpc]
        private void RecordGalleryEntryClientRpc(
            string entryId,
            int rockSeed,
            string rockDataName,
            string title,
            byte origin,
            byte rarity,
            byte form,
            ushort modifiers,
            byte relicType,
            float polishLevel,
            float translucency,
            float purity,
            float crackSeverity,
            Color primaryColor,
            Color veinColor,
            bool isSliced,
            Vector3 sliceLocalPoint,
            Vector3 sliceLocalNormal,
            bool isPositiveSide,
            int price,
            bool isShowcased)
        {
            AppendGalleryEntryLocal(new CompendiumGalleryEntry
            {
                entryId = entryId,
                rockSeed = rockSeed,
                rockDataName = rockDataName,
                title = title,
                origin = (BoulderOrigin)origin,
                rarity = (JadeRarity)rarity,
                form = (CraftedForm)form,
                modifiers = modifiers,
                relicType = (JadeDeityRelic)relicType,
                polishLevel = polishLevel,
                translucency = translucency,
                purity = purity,
                crackSeverity = crackSeverity,
                primaryColor = primaryColor,
                veinColor = veinColor,
                isSliced = isSliced,
                sliceLocalPoint = sliceLocalPoint,
                sliceLocalNormal = sliceLocalNormal,
                isPositiveSide = isPositiveSide,
                price = price,
                isShowcased = isShowcased,
                photoFileName = $"{entryId}.png"
            });
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void RequestGallerySyncServerRpc(RpcParams rpcParams = default)
        {
            ulong clientId = rpcParams.Receive.SenderClientId;
            if (clientId == NetworkManager.ServerClientId) return;

            ClientRpcParams target = new ClientRpcParams
            {
                Send = new ClientRpcSendParams { TargetClientIds = new[] { clientId } }
            };

            // Send oldest to newest so Insert(0, ...) preserves order cleanly
            for (int i = galleryEntries.Count - 1; i >= 0; i--)
            {
                CompendiumGalleryEntry e = galleryEntries[i];
                SyncSingleGalleryEntryToClientRpc(
                    e.entryId, e.rockSeed, e.rockDataName, e.title,
                    (byte)e.origin, (byte)e.rarity, (byte)e.form, e.modifiers, (byte)e.relicType,
                    e.polishLevel, e.translucency, e.purity, e.crackSeverity,
                    e.primaryColor, e.veinColor, e.isSliced, e.sliceLocalPoint, e.sliceLocalNormal,
                    e.isPositiveSide, e.price, e.isShowcased, target);
            }
        }

        [ClientRpc]
        private void SyncSingleGalleryEntryToClientRpc(
            string entryId, int rockSeed, string rockDataName, string title,
            byte origin, byte rarity, byte form, ushort modifiers, byte relicType,
            float polishLevel, float translucency, float purity, float crackSeverity,
            Color primaryColor, Color veinColor, bool isSliced, Vector3 sliceLocalPoint, Vector3 sliceLocalNormal,
            bool isPositiveSide, int price, bool isShowcased, ClientRpcParams rpcParams = default)
        {
            AppendGalleryEntryLocal(new CompendiumGalleryEntry
            {
                entryId = entryId,
                rockSeed = rockSeed,
                rockDataName = rockDataName,
                title = title,
                origin = (BoulderOrigin)origin,
                rarity = (JadeRarity)rarity,
                form = (CraftedForm)form,
                modifiers = modifiers,
                relicType = (JadeDeityRelic)relicType,
                polishLevel = polishLevel,
                translucency = translucency,
                purity = purity,
                crackSeverity = crackSeverity,
                primaryColor = primaryColor,
                veinColor = veinColor,
                isSliced = isSliced,
                sliceLocalPoint = sliceLocalPoint,
                sliceLocalNormal = sliceLocalNormal,
                isPositiveSide = isPositiveSide,
                price = price,
                isShowcased = isShowcased,
                photoFileName = $"{entryId}.png"
            });
        }

        public void ServerRecordSale(int grossSaleAmount)
        {
            if (IsSpawned && !IsServer) return;
            if (grossSaleAmount <= HighestSingleSale) return;

            localHighestSingleSale = grossSaleAmount;
            if (IsSpawned) netHighestSingleSale.Value = localHighestSingleSale;
        }

        public void ServerRecordTrophyMounted()
        {
            if (IsSpawned && !IsServer) return;

            localTotalTrophiesMounted = TotalTrophiesMounted + 1;
            if (IsSpawned) netTotalTrophiesMounted.Value = localTotalTrophiesMounted;
        }

        public void CaptureSaveData(
            out int originMask,
            out int rarityMask,
            out int formMask,
            out int highestSale,
            out int totalTrophies,
            out int modifierMask,
            out int relicMask)
        {
            originMask = OriginMask;
            rarityMask = RarityMask;
            formMask = FormMask;
            highestSale = HighestSingleSale;
            totalTrophies = TotalTrophiesMounted;
            modifierMask = ModifierMask;
            relicMask = RelicMask;
        }

        public List<CompendiumGalleryEntry> CaptureGallerySaveData()
        {
            return new List<CompendiumGalleryEntry>(galleryEntries);
        }

        public void ServerRestoreState(
            int originMask,
            int rarityMask,
            int formMask,
            int highestSale,
            int totalTrophies,
            int modifierMask = 0,
            int relicMask = 0)
        {
            if (IsSpawned && !IsServer) return;

            localOriginMask = originMask;
            localRarityMask = rarityMask;
            localFormMask = formMask;
            localHighestSingleSale = Mathf.Max(0, highestSale);
            localTotalTrophiesMounted = Mathf.Max(0, totalTrophies);
            localModifierMask = modifierMask;
            localRelicMask = relicMask;

            if (IsSpawned)
            {
                netOriginMask.Value = localOriginMask;
                netRarityMask.Value = localRarityMask;
                netFormMask.Value = localFormMask;
                netHighestSingleSale.Value = localHighestSingleSale;
                netTotalTrophiesMounted.Value = localTotalTrophiesMounted;
                netModifierMask.Value = localModifierMask;
                netRelicMask.Value = localRelicMask;
            }
        }

        public void ServerRestoreGallery(List<CompendiumGalleryEntry> savedEntries)
        {
            if (IsSpawned && !IsServer) return;

            galleryEntries.Clear();
            if (savedEntries != null)
            {
                for (int i = 0; i < savedEntries.Count && galleryEntries.Count < MaxGalleryEntries; i++)
                {
                    if (savedEntries[i] != null && !string.IsNullOrEmpty(savedEntries[i].entryId))
                    {
                        galleryEntries.Add(savedEntries[i]);
                    }
                }
            }
            OnGalleryUpdated?.Invoke();
        }

        private void NotifyDiscovery(string msg)
        {
            if (IsSpawned)
            {
                BroadcastCompendiumToastClientRpc(msg);
            }
            else
            {
                GameHUD.EnsureExists().ShowToast(msg, true, 3.6f);
            }
        }

        [ClientRpc]
        private void BroadcastCompendiumToastClientRpc(string message)
        {
            GameHUD.EnsureExists().ShowToast(message, true, 3.6f);
        }
    }
}
