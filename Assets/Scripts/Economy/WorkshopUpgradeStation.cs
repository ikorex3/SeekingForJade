using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    public enum WorkshopUpgradeType
    {
        HighPowerUvTorch = 0,
        LaserWireSaw = 1,
        HydraulicClamps = 2
    }

    [RequireComponent(typeof(NetworkObject))]
    public class WorkshopUpgradeStation : NetworkBehaviour
    {
        public static WorkshopUpgradeStation Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Upgrade Pricing")]
        [SerializeField] private int uvTorchCost = 450;
        [SerializeField] private int laserWireSawCost = 950;
        [SerializeField] private int hydraulicClampsCost = 1400;

        [Header("Optional Bench Indicators")]
        [SerializeField] private GameObject uvIndicatorVisual;
        [SerializeField] private GameObject laserIndicatorVisual;
        [SerializeField] private GameObject hydraulicIndicatorVisual;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip purchaseChimeSound;

        [Header("Offline State Fallback")]
        [SerializeField] private bool localUvTorchUnlocked = false;
        [SerializeField] private bool localLaserWireSawUnlocked = false;
        [SerializeField] private bool localHydraulicClampsUnlocked = false;

        private readonly NetworkVariable<bool> netHasUvTorchUpgrade = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<bool> netHasLaserWireSaw = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<bool> netHasHydraulicClamps = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private int selectedIndex = 0;

        public bool IsUvTorchUnlocked => IsSpawned ? netHasUvTorchUpgrade.Value : localUvTorchUnlocked;
        public bool IsLaserWireSawUnlocked => IsSpawned ? netHasLaserWireSaw.Value : localLaserWireSawUnlocked;
        public bool IsHydraulicClampsUnlocked => IsSpawned ? netHasHydraulicClamps.Value : localHydraulicClampsUnlocked;

        public static bool HasUvTorchUpgrade => Instance != null && Instance.IsUvTorchUnlocked;
        public static bool HasLaserWireSaw => Instance != null && Instance.IsLaserWireSawUnlocked;
        public static bool HasHydraulicClamps => Instance != null && Instance.IsHydraulicClampsUnlocked;

        public WorkshopUpgradeType SelectedUpgrade => (WorkshopUpgradeType)(selectedIndex % 3);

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

            RefreshBenchVisuals();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;

            netHasUvTorchUpgrade.OnValueChanged += OnUpgradeFlagChanged;
            netHasLaserWireSaw.OnValueChanged += OnUpgradeFlagChanged;
            netHasHydraulicClamps.OnValueChanged += OnUpgradeFlagChanged;

            if (IsServer)
            {
                netHasUvTorchUpgrade.Value = localUvTorchUnlocked;
                netHasLaserWireSaw.Value = localLaserWireSawUnlocked;
                netHasHydraulicClamps.Value = localHydraulicClampsUnlocked;
            }
            else
            {
                localUvTorchUnlocked = netHasUvTorchUpgrade.Value;
                localLaserWireSawUnlocked = netHasLaserWireSaw.Value;
                localHydraulicClampsUnlocked = netHasHydraulicClamps.Value;
            }

            RefreshBenchVisuals();
        }

        public override void OnNetworkDespawn()
        {
            netHasUvTorchUpgrade.OnValueChanged -= OnUpgradeFlagChanged;
            netHasLaserWireSaw.OnValueChanged -= OnUpgradeFlagChanged;
            netHasHydraulicClamps.OnValueChanged -= OnUpgradeFlagChanged;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnUpgradeFlagChanged(bool previousValue, bool newValue)
        {
            localUvTorchUnlocked = netHasUvTorchUpgrade.Value;
            localLaserWireSawUnlocked = netHasLaserWireSaw.Value;
            localHydraulicClampsUnlocked = netHasHydraulicClamps.Value;
            RefreshBenchVisuals();
        }

        public void CycleSelectionLocal()
        {
            selectedIndex = (selectedIndex + 1) % 3;
        }

        public void SelectUpgradeIndexLocal(int index)
        {
            selectedIndex = ((index % 3) + 3) % 3;
        }

        public Vector3 GetExhibitWorldPosition(WorkshopUpgradeType upgradeType)
        {
            switch (upgradeType)
            {
                case WorkshopUpgradeType.HighPowerUvTorch:
                    return uvIndicatorVisual != null
                        ? uvIndicatorVisual.transform.position
                        : transform.TransformPoint(new Vector3(-0.62f, 1.05f, 0.02f));
                case WorkshopUpgradeType.LaserWireSaw:
                    return laserIndicatorVisual != null
                        ? laserIndicatorVisual.transform.position
                        : transform.TransformPoint(new Vector3(0f, 1.08f, 0.02f));
                default:
                    return hydraulicIndicatorVisual != null
                        ? hydraulicIndicatorVisual.transform.position
                        : transform.TransformPoint(new Vector3(0.62f, 1.08f, 0.02f));
            }
        }

        public static string GetDescription(WorkshopUpgradeType upgradeType)
        {
            return upgradeType switch
            {
                WorkshopUpgradeType.HighPowerUvTorch => "4.5m UV Pro beam, deep clarity/fissure readout & partial tape penetration.",
                WorkshopUpgradeType.LaserWireSaw => "1.35s laser-guided precision cuts yielding 115% (+15%) slab value.",
                WorkshopUpgradeType.HydraulicClamps => "Auto-starts drop saw and grants +25% speed + wider sweet spots on all benches.",
                _ => "Co-op workshop equipment upgrade."
            };
        }

        public bool IsOwned(WorkshopUpgradeType upgradeType)
        {
            return upgradeType switch
            {
                WorkshopUpgradeType.HighPowerUvTorch => IsUvTorchUnlocked,
                WorkshopUpgradeType.LaserWireSaw => IsLaserWireSawUnlocked,
                WorkshopUpgradeType.HydraulicClamps => IsHydraulicClampsUnlocked,
                _ => false
            };
        }

        public int GetCost(WorkshopUpgradeType upgradeType)
        {
            return upgradeType switch
            {
                WorkshopUpgradeType.HighPowerUvTorch => uvTorchCost,
                WorkshopUpgradeType.LaserWireSaw => laserWireSawCost,
                WorkshopUpgradeType.HydraulicClamps => hydraulicClampsCost,
                _ => 500
            };
        }

        public LapidaryRank GetRequiredRank(WorkshopUpgradeType upgradeType)
        {
            return upgradeType switch
            {
                WorkshopUpgradeType.HighPowerUvTorch => LapidaryRank.Apprentice,
                WorkshopUpgradeType.LaserWireSaw => LapidaryRank.Cutter,
                WorkshopUpgradeType.HydraulicClamps => LapidaryRank.Cutter,
                _ => LapidaryRank.Apprentice
            };
        }

        public static string GetDisplayName(WorkshopUpgradeType upgradeType)
        {
            return upgradeType switch
            {
                WorkshopUpgradeType.HighPowerUvTorch => "High-Power 365nm UV Torch",
                WorkshopUpgradeType.LaserWireSaw => "Laser-Guided Wire Saw (+15% Yield)",
                WorkshopUpgradeType.HydraulicClamps => "Automated Hydraulic Clamps (+25% Speed)",
                _ => "Workshop Upgrade"
            };
        }

        public string GetInteractionPrompt(LapidaryRank playerRank, int playerCash)
        {
            WorkshopUpgradeType selected = SelectedUpgrade;
            string name = GetDisplayName(selected);
            int idxDisplay = (selectedIndex % 3) + 1;

            if (IsOwned(selected))
            {
                return $"{name} [OWNED]  ·  [R] Next Upgrade ({idxDisplay}/3)";
            }

            LapidaryRank reqRank = GetRequiredRank(selected);
            int cost = GetCost(selected);
            if (playerRank < reqRank)
            {
                return $"{name} (${cost:N0}) · Requires {PlayerProgression.GetRankTitle(reqRank)} Rank  ·  [R] Next ({idxDisplay}/3)";
            }

            if (playerCash < cost)
            {
                return $"{name} · Need ${cost:N0} (Have ${playerCash:N0})  ·  [R] Next ({idxDisplay}/3)";
            }

            return $"[E] Upgrade {name} for ${cost:N0}  ·  [R] Next ({idxDisplay}/3)";
        }

        public void RequestPurchaseSelectedLocal()
        {
            WorkshopUpgradeType selected = SelectedUpgrade;
            if (IsSpawned)
            {
                RequestPurchaseUpgradeServerRpc(selected);
            }
            else
            {
                ServerPurchaseUpgrade(selected, 0, isNetworked: false);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestPurchaseUpgradeServerRpc(WorkshopUpgradeType upgradeType, RpcParams rpcParams = default)
        {
            ServerPurchaseUpgrade(upgradeType, rpcParams.Receive.SenderClientId, isNetworked: true);
        }

        private void ServerPurchaseUpgrade(WorkshopUpgradeType upgradeType, ulong buyerClientId, bool isNetworked)
        {
            PlayerWallet buyerWallet = isNetworked ? PlayerWallet.GetForClient(buyerClientId) : PlayerWallet.LocalInstance;
            PlayerProgression buyerProg = isNetworked ? PlayerProgression.GetForClient(buyerClientId) : PlayerProgression.LocalInstance;

            if (IsOwned(upgradeType))
            {
                buyerWallet?.ServerNotifyToast($"{GetDisplayName(upgradeType)} is already installed!", false);
                return;
            }

            LapidaryRank buyerRank = buyerProg != null ? buyerProg.Rank : LapidaryRank.Apprentice;
            LapidaryRank reqRank = GetRequiredRank(upgradeType);
            if (buyerRank < reqRank)
            {
                buyerWallet?.ServerNotifyToast($"Requires {PlayerProgression.GetRankTitle(reqRank)} rank!", false);
                return;
            }

            int cost = GetCost(upgradeType);
            string label = GetDisplayName(upgradeType);
            if (buyerWallet == null || !buyerWallet.ServerTrySpendMoney(cost, label))
            {
                buyerWallet?.ServerNotifyToast($"Need ${cost:N0} for {label}!", false);
                return;
            }

            switch (upgradeType)
            {
                case WorkshopUpgradeType.HighPowerUvTorch:
                    localUvTorchUnlocked = true;
                    if (isNetworked) netHasUvTorchUpgrade.Value = true;
                    break;
                case WorkshopUpgradeType.LaserWireSaw:
                    localLaserWireSawUnlocked = true;
                    if (isNetworked) netHasLaserWireSaw.Value = true;
                    break;
                case WorkshopUpgradeType.HydraulicClamps:
                    localHydraulicClampsUnlocked = true;
                    if (isNetworked) netHasHydraulicClamps.Value = true;
                    break;
            }

            RefreshBenchVisuals();
            QuestManager.Instance?.ServerNotifyUpgradePurchased();

            if (isNetworked)
            {
                AnnounceUpgradeUnlockedClientRpc(label);
            }
            else
            {
                if (audioSource != null && purchaseChimeSound != null)
                {
                    audioSource.PlayOneShot(purchaseChimeSound, 0.9f);
                }
                GameHUD.EnsureExists().ShowToast($"Workshop Upgraded: {label}!", true, 4.2f);
            }
        }

        public void ServerRestoreUpgrades(bool uvTorch, bool laserSaw, bool hydraulicClamps)
        {
            if (IsSpawned && !IsServer) return;

            localUvTorchUnlocked = uvTorch;
            localLaserWireSawUnlocked = laserSaw;
            localHydraulicClampsUnlocked = hydraulicClamps;

            if (IsSpawned)
            {
                netHasUvTorchUpgrade.Value = uvTorch;
                netHasLaserWireSaw.Value = laserSaw;
                netHasHydraulicClamps.Value = hydraulicClamps;
            }

            RefreshBenchVisuals();
        }

        private void RefreshBenchVisuals()
        {
            if (uvIndicatorVisual != null) uvIndicatorVisual.SetActive(IsUvTorchUnlocked);
            if (laserIndicatorVisual != null) laserIndicatorVisual.SetActive(IsLaserWireSawUnlocked);
            if (hydraulicIndicatorVisual != null) hydraulicIndicatorVisual.SetActive(IsHydraulicClampsUnlocked);
        }

        [ClientRpc]
        private void AnnounceUpgradeUnlockedClientRpc(string upgradeLabel)
        {
            if (audioSource != null && purchaseChimeSound != null)
            {
                audioSource.PlayOneShot(purchaseChimeSound, 0.9f);
            }
            GameHUD.EnsureExists().ShowToast($"Workshop Upgraded: {upgradeLabel}!", true, 4.2f);
        }
    }
}
