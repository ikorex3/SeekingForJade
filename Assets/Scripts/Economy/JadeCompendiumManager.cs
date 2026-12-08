using System;
using SeekingForJade.Jade;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    /// <summary>
    /// Server-authoritative Collector's Jade Compendium tracking discovered BoulderOrigins,
    /// JadeRarities, CraftedForms, highest single sale, and showcased trophies across the workshop.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class JadeCompendiumManager : NetworkBehaviour
    {
        public static JadeCompendiumManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private readonly NetworkVariable<int> netOriginMask = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netRarityMask = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netFormMask = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netHighestSingleSale = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netTotalTrophiesMounted = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netModifierMask = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netRelicMask = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private int localOriginMask;
        private int localRarityMask;
        private int localFormMask;
        private int localHighestSingleSale;
        private int localTotalTrophiesMounted;
        private int localModifierMask;
        private int localRelicMask;

        public int OriginMask => IsSpawned ? netOriginMask.Value : localOriginMask;
        public int RarityMask => IsSpawned ? netRarityMask.Value : localRarityMask;
        public int FormMask => IsSpawned ? netFormMask.Value : localFormMask;
        public int HighestSingleSale => IsSpawned ? netHighestSingleSale.Value : localHighestSingleSale;
        public int TotalTrophiesMounted => IsSpawned ? netTotalTrophiesMounted.Value : localTotalTrophiesMounted;
        public int ModifierMask => IsSpawned ? netModifierMask.Value : localModifierMask;
        public int RelicMask => IsSpawned ? netRelicMask.Value : localRelicMask;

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
