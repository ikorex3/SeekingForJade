using System;
using SeekingForJade.Environment;
using SeekingForJade.Player;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    public enum CuriosityItemType : byte
    {
        ShrinkElixir = 0,
        GiantElixir = 1,
        BrassMegaphone = 2,
        JadeFireworkPack = 3,
        HandcartUnlock = 4,
        CostumeSilkCap = 5,
        CostumeMinerHelmet = 6,
        CostumeAppraiserLoupe = 7,
        CostumeTycoonRobe = 8
    }

    /// <summary>
    /// Server-authoritative Bazaar Curiosities & Novelty Stall offering co-op gold sinks:
    /// Size Elixirs, Vivox Proximity Megaphone, Celebration Jade Fireworks, Multi-Boulder Handcart,
    /// and synchronized Artisan Costumes.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class CuriositiesShop : NetworkBehaviour
    {
        public const int ItemCount = 9;
        public const int MaxFireworkCharges = 99;
        public const int FireworkPackAmount = 5;

        public static CuriositiesShop Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Offline State Fallback")]
        [SerializeField] private int localUnlockedMask = 0;
        [SerializeField] private int localFireworkCharges = 0;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip purchaseChimeSound;

        [Header("Optional Selection Highlight")]
        [SerializeField] private Transform selectionHighlightMarker;

        private readonly NetworkVariable<int> netUnlockedMask = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netFireworkCharges = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private int selectedIndex = 0;

        public int UnlockedMask => IsSpawned ? netUnlockedMask.Value : localUnlockedMask;
        public int CurrentFireworkCharges => IsSpawned ? netFireworkCharges.Value : localFireworkCharges;

        public static bool HasShrinkElixir => Instance != null && Instance.IsUnlocked(CuriosityItemType.ShrinkElixir);
        public static bool HasGiantElixir => Instance != null && Instance.IsUnlocked(CuriosityItemType.GiantElixir);
        public static bool HasMegaphone => Instance != null && Instance.IsUnlocked(CuriosityItemType.BrassMegaphone);
        public static bool HasHandcart => Instance != null && Instance.IsUnlocked(CuriosityItemType.HandcartUnlock);
        public static int FireworkCharges => Instance != null ? Instance.CurrentFireworkCharges : 0;

        public CuriosityItemType SelectedItem => (CuriosityItemType)(selectedIndex % ItemCount);

        public static bool IsCostumeUnlocked(ArtisanCostumeType costume)
        {
            if (costume == ArtisanCostumeType.None) return true;
            if (Instance == null) return false;

            return costume switch
            {
                ArtisanCostumeType.SilkCap => Instance.IsUnlocked(CuriosityItemType.CostumeSilkCap),
                ArtisanCostumeType.MinerHelmet => Instance.IsUnlocked(CuriosityItemType.CostumeMinerHelmet),
                ArtisanCostumeType.AppraiserLoupe => Instance.IsUnlocked(CuriosityItemType.CostumeAppraiserLoupe),
                ArtisanCostumeType.TycoonRobe => Instance.IsUnlocked(CuriosityItemType.CostumeTycoonRobe),
                _ => false
            };
        }

        private void Awake()
        {
            if (Instance == null || Instance == this)
            {
                Instance = this;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
            if (audioSource != null)
            {
                audioSource.spatialBlend = 1.0f;
                audioSource.playOnAwake = false;
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;

            netUnlockedMask.OnValueChanged += HandleStateChanged;
            netFireworkCharges.OnValueChanged += HandleStateChanged;

            if (IsServer)
            {
                netUnlockedMask.Value = localUnlockedMask;
                netFireworkCharges.Value = Mathf.Clamp(localFireworkCharges, 0, MaxFireworkCharges);
            }
            else
            {
                localUnlockedMask = netUnlockedMask.Value;
                localFireworkCharges = netFireworkCharges.Value;
            }

            RefreshSelectionMarker();
        }

        public override void OnNetworkDespawn()
        {
            netUnlockedMask.OnValueChanged -= HandleStateChanged;
            netFireworkCharges.OnValueChanged -= HandleStateChanged;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleStateChanged(int prev, int next)
        {
            localUnlockedMask = netUnlockedMask.Value;
            localFireworkCharges = netFireworkCharges.Value;
        }

        public bool IsUnlocked(CuriosityItemType item)
        {
            if (item == CuriosityItemType.JadeFireworkPack) return false;
            int bit = 1 << (int)item;
            return (UnlockedMask & bit) != 0;
        }

        public static bool IsRepeatable(CuriosityItemType item)
        {
            return item == CuriosityItemType.JadeFireworkPack;
        }

        public static int GetCost(CuriosityItemType item)
        {
            return item switch
            {
                CuriosityItemType.ShrinkElixir => 350,
                CuriosityItemType.GiantElixir => 550,
                CuriosityItemType.BrassMegaphone => 650,
                CuriosityItemType.JadeFireworkPack => 200,
                CuriosityItemType.HandcartUnlock => 450,
                CuriosityItemType.CostumeSilkCap => 300,
                CuriosityItemType.CostumeMinerHelmet => 450,
                CuriosityItemType.CostumeAppraiserLoupe => 600,
                CuriosityItemType.CostumeTycoonRobe => 1200,
                _ => 300
            };
        }

        public static string GetDisplayName(CuriosityItemType item)
        {
            return item switch
            {
                CuriosityItemType.ShrinkElixir => "Pocket Shrink Elixir (0.45x Scale)",
                CuriosityItemType.GiantElixir => "Tycoon Giant Elixir (1.65x Scale)",
                CuriosityItemType.BrassMegaphone => "Brass Vivox Megaphone (85m Voice)",
                CuriosityItemType.JadeFireworkPack => "Jade Firework Pack (+5 Rockets)",
                CuriosityItemType.HandcartUnlock => "Co-op 5-Boulder Handcart",
                CuriosityItemType.CostumeSilkCap => "Jade Merchant Silk Cap",
                CuriosityItemType.CostumeMinerHelmet => "Miner Headlamp Helmet",
                CuriosityItemType.CostumeAppraiserLoupe => "Master Appraiser Loupe",
                CuriosityItemType.CostumeTycoonRobe => "Jade Tycoon Robe & Crown",
                _ => "Bazaar Curiosity"
            };
        }

        public static string GetDescription(CuriosityItemType item)
        {
            return item switch
            {
                CuriosityItemType.ShrinkElixir => "Shrinks to 0.45x scale with pitched voice & lets you ride inside the Handcart ([X]).",
                CuriosityItemType.GiantElixir => "Towers at 1.65x scale with deeper stride pitch & heroic reach ([X]).",
                CuriosityItemType.BrassMegaphone => "Boosts Vivox 3D proximity voice range from 24m to 85m across the valley ([N]).",
                CuriosityItemType.JadeFireworkPack => "Adds +5 co-op sky rockets with emerald/gold URP bursts & spatial boom ([K]).",
                CuriosityItemType.HandcartUnlock => "Unlocks pushable 5-boulder wooden handcart in the SW courtyard ([E]/[R]).",
                CuriosityItemType.CostumeSilkCap => "Embroidered emerald silk pillbox cap worn across multiplayer ([U]).",
                CuriosityItemType.CostumeMinerHelmet => "Hard-hat with active cave headlamp light for Lao Keng tunnels ([U]).",
                CuriosityItemType.CostumeAppraiserLoupe => "Brass jeweler headband with glowing cyan-jade inspection lens ([U]).",
                CuriosityItemType.CostumeTycoonRobe => "Ceremonial emerald crown & gold-trimmed shoulder mantle ([U]).",
                _ => "Bazaar novelty & co-op gold sink."
            };
        }

        public static Vector3 GetExhibitLocalPosition(CuriosityItemType item)
        {
            return item switch
            {
                CuriosityItemType.ShrinkElixir => new Vector3(-0.92f, 1.12f, -0.10f),
                CuriosityItemType.GiantElixir => new Vector3(-0.56f, 1.16f, -0.12f),
                CuriosityItemType.BrassMegaphone => new Vector3(-0.14f, 1.12f, -0.12f),
                CuriosityItemType.JadeFireworkPack => new Vector3(0.36f, 1.15f, -0.10f),
                CuriosityItemType.HandcartUnlock => new Vector3(0.00f, 1.10f, -0.10f),
                CuriosityItemType.CostumeSilkCap => new Vector3(0.72f, 1.09f, -0.10f),
                CuriosityItemType.CostumeMinerHelmet => new Vector3(1.02f, 1.09f, -0.10f),
                CuriosityItemType.CostumeAppraiserLoupe => new Vector3(0.86f, 1.06f, -0.32f),
                CuriosityItemType.CostumeTycoonRobe => new Vector3(0.72f, 1.12f, -0.10f),
                _ => new Vector3(0f, 1.10f, -0.10f)
            };
        }

        public Vector3 GetExhibitWorldPosition(CuriosityItemType item)
        {
            return transform.TransformPoint(GetExhibitLocalPosition(item));
        }

        public void CycleSelectionLocal()
        {
            selectedIndex = (selectedIndex + 1) % ItemCount;
            RefreshSelectionMarker();
        }

        public void SelectIndexLocal(int index)
        {
            selectedIndex = ((index % ItemCount) + ItemCount) % ItemCount;
            RefreshSelectionMarker();
        }

        public string GetInteractionPrompt(int playerCash)
        {
            CuriosityItemType item = SelectedItem;
            string name = GetDisplayName(item);
            int idxDisplay = (selectedIndex % ItemCount) + 1;
            int cost = GetCost(item);

            if (item == CuriosityItemType.JadeFireworkPack)
            {
                int charges = CurrentFireworkCharges;
                if (playerCash < cost)
                {
                    return $"Curiosities: {name} [Charges: {charges}] · Need ${cost:N0} (Have ${playerCash:N0})  |  [R] Next ({idxDisplay}/{ItemCount})";
                }
                return $"[E] Buy {name} (${cost:N0}) [Charges: {charges}, Key K]  |  [R] Next ({idxDisplay}/{ItemCount})";
            }

            if (IsUnlocked(item))
            {
                string useVerb = item == CuriosityItemType.HandcartUnlock ? "Recall Handcart" : "Equip / Use";
                return $"[E] {useVerb}: {name} [OWNED]  |  [R] Next ({idxDisplay}/{ItemCount})";
            }

            if (playerCash < cost)
            {
                return $"Curiosities: {name} · Need ${cost:N0} (Have ${playerCash:N0})  |  [R] Next ({idxDisplay}/{ItemCount})";
            }

            return $"[E] Buy {name} (${cost:N0})  |  [R] Next ({idxDisplay}/{ItemCount})";
        }

        public void RequestPurchaseOrUseLocal(PlayerToysController localToys)
        {
            CuriosityItemType item = SelectedItem;
            if (!IsRepeatable(item) && IsUnlocked(item))
            {
                if (item == CuriosityItemType.HandcartUnlock)
                {
                    if (IsSpawned)
                    {
                        RequestRecallHandcartServerRpc();
                    }
                    else
                    {
                        BazaarHandcart.Instance?.ServerRecallToHome();
                    }
                }
                else
                {
                    localToys?.ActivateUnlockedCuriosityLocal(item);
                }
                return;
            }

            if (IsSpawned)
            {
                RequestPurchaseItemServerRpc(item);
            }
            else
            {
                ServerPurchaseItem(item, 0, isNetworked: false, localToys);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestPurchaseItemServerRpc(CuriosityItemType item, RpcParams rpcParams = default)
        {
            ServerPurchaseItem(item, rpcParams.Receive.SenderClientId, isNetworked: true, offlineToys: null);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestRecallHandcartServerRpc(RpcParams rpcParams = default)
        {
            if (!IsUnlocked(CuriosityItemType.HandcartUnlock)) return;

            BazaarHandcart cart = BazaarHandcart.Instance;
            if (cart != null)
            {
                cart.ServerRecallToHome();
            }
            PlayerWallet.GetForClient(rpcParams.Receive.SenderClientId)?.ServerNotifyToast("Recalled Bazaar Handcart to courtyard!", true);
        }

        private void ServerPurchaseItem(CuriosityItemType item, ulong buyerClientId, bool isNetworked, PlayerToysController offlineToys)
        {
            PlayerWallet buyerWallet = isNetworked ? PlayerWallet.GetForClient(buyerClientId) : PlayerWallet.LocalInstance;
            string label = GetDisplayName(item);
            int cost = GetCost(item);

            if (item == CuriosityItemType.JadeFireworkPack)
            {
                if (CurrentFireworkCharges >= MaxFireworkCharges)
                {
                    buyerWallet?.ServerNotifyToast("Firework crate is already full (99 charges)!", false);
                    return;
                }
                if (buyerWallet == null || !buyerWallet.ServerTrySpendMoney(cost, label))
                {
                    buyerWallet?.ServerNotifyToast($"Need ${cost:N0} for {label}!", false);
                    return;
                }

                int nextCharges = Mathf.Min(MaxFireworkCharges, CurrentFireworkCharges + FireworkPackAmount);
                localFireworkCharges = nextCharges;
                if (isNetworked) netFireworkCharges.Value = nextCharges;

                if (isNetworked)
                {
                    AnnouncePurchaseClientRpc(buyerClientId, item, nextCharges);
                }
                else
                {
                    PlayPurchaseChimeLocal();
                    GameHUD.EnsureExists().ShowToast($"+5 Jade Fireworks! Press [K] to launch ({nextCharges} ready)", true, 3.8f);
                }
                return;
            }

            if (IsUnlocked(item))
            {
                buyerWallet?.ServerNotifyToast($"{label} is already unlocked!", false);
                return;
            }

            if (buyerWallet == null || !buyerWallet.ServerTrySpendMoney(cost, label))
            {
                buyerWallet?.ServerNotifyToast($"Need ${cost:N0} for {label}!", false);
                return;
            }

            int updatedMask = UnlockedMask | (1 << (int)item);
            localUnlockedMask = updatedMask;
            if (isNetworked) netUnlockedMask.Value = updatedMask;

            if (isNetworked)
            {
                AnnouncePurchaseClientRpc(buyerClientId, item, CurrentFireworkCharges);
            }
            else
            {
                PlayPurchaseChimeLocal();
                offlineToys?.ActivateUnlockedCuriosityLocal(item);
                GameHUD.EnsureExists().ShowToast($"Unlocked {label}!", true, 4.0f);
            }
        }

        [ClientRpc]
        private void AnnouncePurchaseClientRpc(ulong buyerClientId, CuriosityItemType item, int updatedFireworkCharges)
        {
            PlayPurchaseChimeLocal();

            string label = GetDisplayName(item);
            bool isLocalBuyer = NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClientId == buyerClientId;

            if (isLocalBuyer)
            {
                PlayerToysController localToys = PlayerToysController.LocalInstance;
                if (item != CuriosityItemType.JadeFireworkPack && item != CuriosityItemType.HandcartUnlock)
                {
                    localToys?.ActivateUnlockedCuriosityLocal(item);
                }

                string msg = item == CuriosityItemType.JadeFireworkPack
                    ? $"+5 Jade Fireworks! Press [K] to launch ({updatedFireworkCharges} ready)"
                    : (item == CuriosityItemType.HandcartUnlock
                        ? "Co-op 5-Boulder Handcart unlocked! Load rocks & push from SW courtyard!"
                        : $"Unlocked & Equipped: {label}!");

                GameHUD.EnsureExists().ShowToast(msg, true, 4.2f);
            }
            else
            {
                string buyerTag = buyerClientId == NetworkManager.ServerClientId ? "Host" : $"Player #{buyerClientId + 1}";
                GameHUD.EnsureExists().ShowToast($"{buyerTag} unlocked {label}!", true, 3.4f);
            }
        }

        public bool ServerTryConsumeFireworkCharge()
        {
            if (IsSpawned && !IsServer) return false;
            int current = CurrentFireworkCharges;
            if (current <= 0) return false;

            localFireworkCharges = current - 1;
            if (IsSpawned) netFireworkCharges.Value = localFireworkCharges;
            return true;
        }

        public void CaptureSaveData(out int unlockedMask, out int fireworkCharges)
        {
            unlockedMask = UnlockedMask;
            fireworkCharges = CurrentFireworkCharges;
        }

        public void ServerRestoreState(int unlockedMask, int fireworkCharges)
        {
            if (IsSpawned && !IsServer) return;

            localUnlockedMask = unlockedMask;
            localFireworkCharges = Mathf.Clamp(fireworkCharges, 0, MaxFireworkCharges);
            if (IsSpawned)
            {
                netUnlockedMask.Value = localUnlockedMask;
                netFireworkCharges.Value = localFireworkCharges;
            }
        }

        private void PlayPurchaseChimeLocal()
        {
            if (audioSource != null && purchaseChimeSound != null)
            {
                audioSource.PlayOneShot(purchaseChimeSound, 0.9f);
            }
        }

        private void RefreshSelectionMarker()
        {
            if (selectionHighlightMarker == null) return;

            float localX = GetExhibitLocalPosition(SelectedItem).x;
            Vector3 lp = selectionHighlightMarker.localPosition;
            selectionHighlightMarker.localPosition = new Vector3(localX, lp.y, lp.z);
        }
    }
}
