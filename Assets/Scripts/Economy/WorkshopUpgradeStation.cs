using System.Text;
using SeekingForJade.Environment;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    public enum WorkshopUpgradeType
    {
        HighPowerUvTorch = 0,
        LaserWireSaw = 1,
        HydraulicClamps = 2,
        JadeAppraiserSeal = 3,
        LuckyCicadaCharm = 4,
        LeylineCompassCharm = 5,
        EclipseDragonAmulet = 6,
        MoonlitMerchantTalisman = 7,
        StationWindowGrinder = 8,
        StationBuffingWheel = 9,
        StationCoreDrill = 10,
        StationCarvingLathe = 11
    }

    [RequireComponent(typeof(NetworkObject))]
    public class WorkshopUpgradeStation : NetworkBehaviour
    {
        public const int TotalCatalogCount = 12;

        public static WorkshopUpgradeStation Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Upgrade Pricing")]
        [SerializeField] private int uvTorchCost = 450;
        [SerializeField] private int laserWireSawCost = 1100;
        [SerializeField] private int hydraulicClampsCost = 1600;

        [Header("Unlockable Workstation Pricing")]
        [SerializeField] private int windowGrinderCost = 250;
        [SerializeField] private int buffingWheelCost = 500;
        [SerializeField] private int coreDrillCost = 900;
        [SerializeField] private int carvingLatheCost = 1400;

        [Header("Bench Charm & Talisman Pricing")]
        [SerializeField] private int appraiserSealCost = 2200;
        [SerializeField] private int luckyCicadaCost = 2800;
        [SerializeField] private int leylineCompassCost = 3400;
        [SerializeField] private int eclipseAmuletAuctionReserve = 3800;
        [SerializeField] private int moonlitTalismanAuctionReserve = 3200;

        [Header("Optional Bench Indicators")]
        [SerializeField] private GameObject uvIndicatorVisual;
        [SerializeField] private GameObject laserIndicatorVisual;
        [SerializeField] private GameObject hydraulicIndicatorVisual;
        [SerializeField] private GameObject appraiserSealVisual;
        [SerializeField] private GameObject luckyCicadaVisual;
        [SerializeField] private GameObject leylineCompassVisual;
        [SerializeField] private GameObject nightRelicsDisplayVisual;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip purchaseChimeSound;

        [Header("Offline State Fallback")]
        [SerializeField] private bool localUvTorchUnlocked = false;
        [SerializeField] private bool localLaserWireSawUnlocked = false;
        [SerializeField] private bool localHydraulicClampsUnlocked = false;
        [SerializeField] private int localCharmMask = 0;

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

        private readonly NetworkVariable<int> netCharmMask = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private int selectedIndex = 0;

        public bool IsUvTorchUnlocked => IsSpawned ? netHasUvTorchUpgrade.Value : localUvTorchUnlocked;
        public bool IsLaserWireSawUnlocked => IsSpawned ? netHasLaserWireSaw.Value : localLaserWireSawUnlocked;
        public bool IsHydraulicClampsUnlocked => IsSpawned ? netHasHydraulicClamps.Value : localHydraulicClampsUnlocked;
        public int CharmMask => IsSpawned ? netCharmMask.Value : localCharmMask;

        public static bool HasUvTorchUpgrade => Instance != null && Instance.IsUvTorchUnlocked;
        public static bool HasLaserWireSaw => Instance != null && Instance.IsLaserWireSawUnlocked;
        public static bool HasHydraulicClamps => Instance != null && Instance.IsHydraulicClampsUnlocked;

        public static bool HasJadeAppraiserSeal => Instance != null && Instance.IsOwned(WorkshopUpgradeType.JadeAppraiserSeal);
        public static bool HasLuckyCicadaCharm => Instance != null && Instance.IsOwned(WorkshopUpgradeType.LuckyCicadaCharm);
        public static bool HasLeylineCompassCharm => Instance != null && Instance.IsOwned(WorkshopUpgradeType.LeylineCompassCharm);
        public static bool HasEclipseDragonAmulet => Instance != null && Instance.IsOwned(WorkshopUpgradeType.EclipseDragonAmulet);
        public static bool HasMoonlitMerchantTalisman => Instance != null && Instance.IsOwned(WorkshopUpgradeType.MoonlitMerchantTalisman);

        private static bool IsStandaloneTutorialUnlocked =>
            SeekingForJade.Core.TutorialManager.Instance != null &&
            SeekingForJade.Core.TutorialManager.Instance.IsStandaloneTutorialMode;

        public static bool HasWindowGrinder => IsStandaloneTutorialUnlocked || (Instance != null && Instance.IsOwned(WorkshopUpgradeType.StationWindowGrinder));
        public static bool HasBuffingWheel => IsStandaloneTutorialUnlocked || (Instance != null && Instance.IsOwned(WorkshopUpgradeType.StationBuffingWheel));
        public static bool HasCoreDrill => IsStandaloneTutorialUnlocked || (Instance != null && Instance.IsOwned(WorkshopUpgradeType.StationCoreDrill));
        public static bool HasCarvingLathe => IsStandaloneTutorialUnlocked || (Instance != null && Instance.IsOwned(WorkshopUpgradeType.StationCarvingLathe));

        public static int GetCharmAppraisalBonusPercent(bool isNightMarket)
        {
            int pct = 0;
            if (HasJadeAppraiserSeal) pct += 12;
            if (HasEclipseDragonAmulet) pct += 15;
            if (isNightMarket && HasMoonlitMerchantTalisman) pct += 15;
            return pct;
        }

        public static float GetCharmModifierLuckBonus()
        {
            float luck = 0f;
            if (HasLuckyCicadaCharm) luck += 0.12f;
            if (HasEclipseDragonAmulet) luck += 0.15f;
            return luck;
        }

        public static float GetCharmRelicChanceMultiplier()
        {
            float mult = 1.0f;
            if (HasLuckyCicadaCharm) mult *= 1.25f;
            if (HasEclipseDragonAmulet) mult *= 1.50f;
            return mult;
        }

        public static float GetCharmEventFrequencyMultiplier()
        {
            return HasLeylineCompassCharm ? 1.30f : 1.0f;
        }

        public static bool IsNightAuctionExclusive(WorkshopUpgradeType type)
        {
            return type == WorkshopUpgradeType.EclipseDragonAmulet ||
                   type == WorkshopUpgradeType.MoonlitMerchantTalisman;
        }

        public static string GetActiveCharmSummary()
        {
            if (Instance == null) return "None";
            StringBuilder sb = new StringBuilder(96);
            if (HasJadeAppraiserSeal) sb.Append("Appraiser Seal (+12% Sales)");
            if (HasLuckyCicadaCharm) { if (sb.Length > 0) sb.Append(" · "); sb.Append("Lucky Cicada (+12% Traits)"); }
            if (HasLeylineCompassCharm) { if (sb.Length > 0) sb.Append(" · "); sb.Append("Leyline Compass (+30% Events)"); }
            if (HasEclipseDragonAmulet) { if (sb.Length > 0) sb.Append(" · "); sb.Append("Eclipse Amulet (+15% Sales & Traits)"); }
            if (HasMoonlitMerchantTalisman) { if (sb.Length > 0) sb.Append(" · "); sb.Append("Moonlit Talisman (50% Bell & Night +15%)"); }
            return sb.Length > 0 ? sb.ToString() : "None (Unlock at Upgrade Bench / Night Auctions)";
        }

        public WorkshopUpgradeType SelectedUpgrade => (WorkshopUpgradeType)(selectedIndex % TotalCatalogCount);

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
            netCharmMask.OnValueChanged += OnCharmMaskChanged;

            if (IsServer)
            {
                netHasUvTorchUpgrade.Value = localUvTorchUnlocked;
                netHasLaserWireSaw.Value = localLaserWireSawUnlocked;
                netHasHydraulicClamps.Value = localHydraulicClampsUnlocked;
                netCharmMask.Value = localCharmMask;
            }
            else
            {
                localUvTorchUnlocked = netHasUvTorchUpgrade.Value;
                localLaserWireSawUnlocked = netHasLaserWireSaw.Value;
                localHydraulicClampsUnlocked = netHasHydraulicClamps.Value;
                localCharmMask = netCharmMask.Value;
            }

            RefreshBenchVisuals();
        }

        public override void OnNetworkDespawn()
        {
            netHasUvTorchUpgrade.OnValueChanged -= OnUpgradeFlagChanged;
            netHasLaserWireSaw.OnValueChanged -= OnUpgradeFlagChanged;
            netHasHydraulicClamps.OnValueChanged -= OnUpgradeFlagChanged;
            netCharmMask.OnValueChanged -= OnCharmMaskChanged;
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

        private void OnCharmMaskChanged(int prev, int next)
        {
            localCharmMask = next;
            RefreshBenchVisuals();
        }

        public void CycleSelectionLocal()
        {
            selectedIndex = (selectedIndex + 1) % TotalCatalogCount;
        }

        public void SelectUpgradeIndexLocal(int index)
        {
            selectedIndex = ((index % TotalCatalogCount) + TotalCatalogCount) % TotalCatalogCount;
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
                case WorkshopUpgradeType.HydraulicClamps:
                    return hydraulicIndicatorVisual != null
                        ? hydraulicIndicatorVisual.transform.position
                        : transform.TransformPoint(new Vector3(0.62f, 1.08f, 0.02f));
                case WorkshopUpgradeType.JadeAppraiserSeal:
                    return appraiserSealVisual != null
                        ? appraiserSealVisual.transform.position
                        : transform.TransformPoint(new Vector3(-0.64f, 1.05f, -0.24f));
                case WorkshopUpgradeType.LuckyCicadaCharm:
                    return luckyCicadaVisual != null
                        ? luckyCicadaVisual.transform.position
                        : transform.TransformPoint(new Vector3(-0.20f, 1.05f, -0.24f));
                case WorkshopUpgradeType.LeylineCompassCharm:
                    return leylineCompassVisual != null
                        ? leylineCompassVisual.transform.position
                        : transform.TransformPoint(new Vector3(0.24f, 1.05f, -0.24f));
                default:
                    return nightRelicsDisplayVisual != null
                        ? nightRelicsDisplayVisual.transform.position
                        : transform.TransformPoint(new Vector3(0.66f, 1.05f, -0.24f));
            }
        }

        public static string GetDescription(WorkshopUpgradeType upgradeType)
        {
            return upgradeType switch
            {
                WorkshopUpgradeType.HighPowerUvTorch => "4.5m UV Pro beam, deep clarity/fissure readout & partial tape penetration.",
                WorkshopUpgradeType.LaserWireSaw => "1.35s laser-guided precision cuts yielding 115% (+15%) slab value.",
                WorkshopUpgradeType.HydraulicClamps => "Auto-starts drop saw and grants +25% speed + wider sweet spots on all benches.",
                WorkshopUpgradeType.JadeAppraiserSeal => "Workshop Talisman: Grants permanent +12% Master Chen appraisal value for all peers.",
                WorkshopUpgradeType.LuckyCicadaCharm => "Carved Jade Charm: +12% Rare Trait roll luck & 1.25x Deity Relic discovery odds.",
                WorkshopUpgradeType.LeylineCompassCharm => "Ancient Geomantic Charm: +30% faster Hotspots, Motherlodes & Valley World Events.",
                WorkshopUpgradeType.EclipseDragonAmulet => "Night Auction Exclusive: +15% Appraisal Value, +15% Trait Luck & 1.5x Relic odds.",
                WorkshopUpgradeType.MoonlitMerchantTalisman => "Night Auction Exclusive: 50% off Time Bell ($200) & +15% Night Market Sale Value.",
                WorkshopUpgradeType.StationWindowGrinder => "Unlocks the Kai Chuang Window Grinder: peek inside raw boulders and strip tape safely.",
                WorkshopUpgradeType.StationBuffingWheel => "Unlocks the Diamond Buffing Wheel: polish any exposed jade for up to +35% appraisal value.",
                WorkshopUpgradeType.StationCoreDrill => "Unlocks the Core Drilling Press: extract cylindrical jade cores (1.35x-1.75x) from cut slabs.",
                WorkshopUpgradeType.StationCarvingLathe => "Unlocks the Master Carving Lathe: carve 6 heirloom jewelry forms (up to 3.3x net value).",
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
                _ => (CharmMask & (1 << ((int)upgradeType - 3))) != 0
            };
        }

        public int GetCost(WorkshopUpgradeType upgradeType)
        {
            return upgradeType switch
            {
                WorkshopUpgradeType.HighPowerUvTorch => uvTorchCost,
                WorkshopUpgradeType.LaserWireSaw => laserWireSawCost,
                WorkshopUpgradeType.HydraulicClamps => hydraulicClampsCost,
                WorkshopUpgradeType.JadeAppraiserSeal => appraiserSealCost,
                WorkshopUpgradeType.LuckyCicadaCharm => luckyCicadaCost,
                WorkshopUpgradeType.LeylineCompassCharm => leylineCompassCost,
                WorkshopUpgradeType.EclipseDragonAmulet => eclipseAmuletAuctionReserve,
                WorkshopUpgradeType.MoonlitMerchantTalisman => moonlitTalismanAuctionReserve,
                WorkshopUpgradeType.StationWindowGrinder => windowGrinderCost,
                WorkshopUpgradeType.StationBuffingWheel => buffingWheelCost,
                WorkshopUpgradeType.StationCoreDrill => coreDrillCost,
                WorkshopUpgradeType.StationCarvingLathe => carvingLatheCost,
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
                WorkshopUpgradeType.JadeAppraiserSeal => LapidaryRank.MasterAppraiser,
                WorkshopUpgradeType.LuckyCicadaCharm => LapidaryRank.MasterAppraiser,
                WorkshopUpgradeType.LeylineCompassCharm => LapidaryRank.MasterAppraiser,
                WorkshopUpgradeType.EclipseDragonAmulet => LapidaryRank.Apprentice,
                WorkshopUpgradeType.MoonlitMerchantTalisman => LapidaryRank.Apprentice,
                WorkshopUpgradeType.StationWindowGrinder => LapidaryRank.Apprentice,
                WorkshopUpgradeType.StationBuffingWheel => LapidaryRank.Apprentice,
                WorkshopUpgradeType.StationCoreDrill => LapidaryRank.Cutter,
                WorkshopUpgradeType.StationCarvingLathe => LapidaryRank.Cutter,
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
                WorkshopUpgradeType.JadeAppraiserSeal => "Jade Appraiser Seal (+12% Sales)",
                WorkshopUpgradeType.LuckyCicadaCharm => "Lucky Cicada Charm (+12% Trait Luck)",
                WorkshopUpgradeType.LeylineCompassCharm => "Leyline Compass (+30% Events)",
                WorkshopUpgradeType.EclipseDragonAmulet => "Eclipse Dragon Amulet (Night Exclusive)",
                WorkshopUpgradeType.MoonlitMerchantTalisman => "Moonlit Talisman (Night Exclusive)",
                WorkshopUpgradeType.StationWindowGrinder => "Station: Window Grinder (Kai Chuang)",
                WorkshopUpgradeType.StationBuffingWheel => "Station: Diamond Buffing Wheel (+35%)",
                WorkshopUpgradeType.StationCoreDrill => "Station: Core Drilling Press",
                WorkshopUpgradeType.StationCarvingLathe => "Station: Master Carving Lathe",
                _ => "Workshop Upgrade"
            };
        }

        public string GetInteractionPrompt(LapidaryRank playerRank, int playerCash)
        {
            WorkshopUpgradeType selected = SelectedUpgrade;
            string name = GetDisplayName(selected);
            int idxDisplay = (selectedIndex % TotalCatalogCount) + 1;

            if (IsOwned(selected))
            {
                return $"{name} [OWNED]  ·  [R] Next ({idxDisplay}/{TotalCatalogCount})";
            }

            if (IsNightAuctionExclusive(selected))
            {
                return $"{name} — Win in Night Shadow Auction (20:00+)  ·  [R] Next ({idxDisplay}/{TotalCatalogCount})";
            }

            LapidaryRank reqRank = GetRequiredRank(selected);
            int cost = GetCost(selected);
            if (playerRank < reqRank)
            {
                return $"{name} (${cost:N0}) · Requires {PlayerProgression.GetRankTitle(reqRank)} Rank  ·  [R] Next ({idxDisplay}/{TotalCatalogCount})";
            }

            if (playerCash < cost)
            {
                return $"{name} · Need ${cost:N0} (Have ${playerCash:N0})  ·  [R] Next ({idxDisplay}/{TotalCatalogCount})";
            }

            return $"[E] Buy {name} for ${cost:N0}  ·  [R] Next ({idxDisplay}/{TotalCatalogCount})";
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

        public bool ServerGrantAuctionExclusiveCharm(WorkshopUpgradeType charm, ulong winnerClientId)
        {
            if (IsSpawned && !IsServer) return false;
            if (!IsNightAuctionExclusive(charm)) return false;

            int bit = 1 << ((int)charm - 3);
            if ((CharmMask & bit) != 0) return false;

            localCharmMask = CharmMask | bit;
            if (IsSpawned) netCharmMask.Value = localCharmMask;

            RefreshBenchVisuals();
            string label = GetDisplayName(charm);
            if (IsSpawned)
            {
                AnnounceUpgradeUnlockedClientRpc(label);
            }
            else
            {
                if (audioSource != null && purchaseChimeSound != null) audioSource.PlayOneShot(purchaseChimeSound, 0.9f);
                GameHUD.EnsureExists().ShowToast($"NIGHT AUCTION RELIC UNLOCKED: {label}!", true, 4.5f);
            }
            return true;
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

            if (IsNightAuctionExclusive(upgradeType))
            {
                buyerWallet?.ServerNotifyToast($"{GetDisplayName(upgradeType)} is only available in Night Shadow Auctions (20:00+)!", false);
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
                default:
                    int bit = 1 << ((int)upgradeType - 3);
                    localCharmMask = CharmMask | bit;
                    if (isNetworked) netCharmMask.Value = localCharmMask;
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

        public int CaptureCharmMask() => CharmMask;

        public void ServerRestoreUpgrades(bool uvTorch, bool laserSaw, bool hydraulicClamps, int charmMask = 0)
        {
            if (IsSpawned && !IsServer) return;

            localUvTorchUnlocked = uvTorch;
            localLaserWireSawUnlocked = laserSaw;
            localHydraulicClampsUnlocked = hydraulicClamps;
            localCharmMask = charmMask;

            if (IsSpawned)
            {
                netHasUvTorchUpgrade.Value = uvTorch;
                netHasLaserWireSaw.Value = laserSaw;
                netHasHydraulicClamps.Value = hydraulicClamps;
                netCharmMask.Value = charmMask;
            }

            RefreshBenchVisuals();
        }

        private void RefreshBenchVisuals()
        {
            if (uvIndicatorVisual != null) uvIndicatorVisual.SetActive(IsUvTorchUnlocked);
            if (laserIndicatorVisual != null) laserIndicatorVisual.SetActive(IsLaserWireSawUnlocked);
            if (hydraulicIndicatorVisual != null) hydraulicIndicatorVisual.SetActive(IsHydraulicClampsUnlocked);
            if (appraiserSealVisual != null) appraiserSealVisual.SetActive(HasJadeAppraiserSeal);
            if (luckyCicadaVisual != null) luckyCicadaVisual.SetActive(HasLuckyCicadaCharm);
            if (leylineCompassVisual != null) leylineCompassVisual.SetActive(HasLeylineCompassCharm);
            if (nightRelicsDisplayVisual != null) nightRelicsDisplayVisual.SetActive(HasEclipseDragonAmulet || HasMoonlitMerchantTalisman);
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
