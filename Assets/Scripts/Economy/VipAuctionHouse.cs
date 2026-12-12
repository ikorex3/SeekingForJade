using System;
using SeekingForJade.Environment;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using SeekingForJade.UI;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SeekingForJade.Economy
{
    public enum AuctionState : byte
    {
        Idle = 0,
        ActiveBidding = 1,
        SoldCooldown = 2
    }

    public enum AuctionLotKind : byte
    {
        Boulder = 0,
        ExclusiveCharm = 1,
        DeityRelic = 2
    }

    [RequireComponent(typeof(NetworkObject))]
    public class VipAuctionHouse : NetworkBehaviour
    {
        public static VipAuctionHouse Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private static readonly string[] RivalNpcNames =
        {
            "Baron Wu",
            "Lady Lin",
            "Collector Zhao",
            "Merchant Song"
        };

        [Header("VIP Catalog & Stage Transforms")]
        [SerializeField] private RockData[] vipLotCatalog;
        [SerializeField] private Transform pedestalPoint;
        [SerializeField] private Transform deliveryPoint;

        [Header("Auction Timing")]
        [SerializeField] private float biddingDuration = 26f;
        [SerializeField] private float antiSnipeExtendSeconds = 7f;
        [SerializeField] private float soldCooldownDuration = 5.5f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip gavelSound;
        [SerializeField] private AudioClip bidChimeSound;

        private readonly NetworkVariable<AuctionState> netState = new(
            AuctionState.Idle,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<FixedString64Bytes> netLotTitle = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<BoulderOrigin> netLotOrigin = new(
            BoulderOrigin.OldMineLaoKeng,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<float> netLotWeightKg = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netCurrentBid = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netBidIncrement = new(
            50,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<bool> netHasOpeningBidPlaced = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<FixedString64Bytes> netHighestBidderName = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<ulong> netHighestBidderClientId = new(
            ulong.MaxValue,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<float> netTimeRemaining = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<NetworkObjectReference> netLotRockRef = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<bool> netIsShadowAuction = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<AuctionLotKind> netLotKind = new(
            AuctionLotKind.Boulder,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<WorkshopUpgradeType> netExclusiveCharm = new(
            WorkshopUpgradeType.EclipseDragonAmulet,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<JadeDeityRelic> netLotRelic = new(
            JadeDeityRelic.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        // Local mirror + server runtime fields
        private AuctionState localState = AuctionState.Idle;
        private string localLotTitle = "";
        private BoulderOrigin localLotOrigin = BoulderOrigin.OldMineLaoKeng;
        private float localLotWeightKg = 0f;
        private int localCurrentBid = 0;
        private int localBidIncrement = 50;
        private bool localHasOpeningBidPlaced = false;
        private string localHighestBidderName = "";
        private ulong localHighestBidderClientId = ulong.MaxValue;
        private float localTimeRemaining = 0f;
        private bool localIsShadowAuction = false;
        private AuctionLotKind localLotKind = AuctionLotKind.Boulder;
        private WorkshopUpgradeType localExclusiveCharm = WorkshopUpgradeType.EclipseDragonAmulet;
        private JadeDeityRelic localLotRelic = JadeDeityRelic.None;
        private ProceduralRock activeLotRock;
        private GameObject specialLotPreviewObj;

        // Rival NPC bidding brain (server only)
        private int npcMaxCeiling = 0;
        private float npcBidTimer = 0f;
        private string currentRivalName = "Baron Wu";
        private int lotIndexCursor = 0;

        // HUD dirty-check cache (avoids per-frame string allocation)
        private AuctionState lastUiState = (AuctionState)255;
        private int lastUiBid = -1;
        private int lastUiSeconds = -1;
        private string lastUiBidder = null;
        private bool lastUiUrgent = false;

        public AuctionState State => IsSpawned ? netState.Value : localState;
        public int CurrentBid => IsSpawned ? netCurrentBid.Value : localCurrentBid;
        public int BidIncrement => IsSpawned ? netBidIncrement.Value : localBidIncrement;
        public bool HasOpeningBid => IsSpawned ? netHasOpeningBidPlaced.Value : localHasOpeningBidPlaced;
        public ulong HighestBidderClientId => IsSpawned ? netHighestBidderClientId.Value : localHighestBidderClientId;
        public float TimeRemaining => IsSpawned ? netTimeRemaining.Value : localTimeRemaining;
        public bool IsShadowAuction => IsSpawned ? netIsShadowAuction.Value : localIsShadowAuction;
        public AuctionLotKind LotKind => IsSpawned ? netLotKind.Value : localLotKind;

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

            netState.OnValueChanged += HandleAuctionStateChanged;
            netLotKind.OnValueChanged += HandleSpecialLotChanged;

            if (IsServer)
            {
                netState.Value = localState;
                netCurrentBid.Value = localCurrentBid;
                netBidIncrement.Value = localBidIncrement;
                netHasOpeningBidPlaced.Value = localHasOpeningBidPlaced;
                netHighestBidderClientId.Value = localHighestBidderClientId;
                netTimeRemaining.Value = localTimeRemaining;
                netLotKind.Value = localLotKind;
                netExclusiveCharm.Value = localExclusiveCharm;
                netLotRelic.Value = localLotRelic;
            }

            RebuildSpecialLotPreview();
            RefreshHudBanner(force: true);
        }

        public override void OnNetworkDespawn()
        {
            netState.OnValueChanged -= HandleAuctionStateChanged;
            netLotKind.OnValueChanged -= HandleSpecialLotChanged;
            ClearSpecialLotPreview();
            GameHUD.Instance?.SetAuctionBanner(false, null, null, null, false);
        }

        private void HandleAuctionStateChanged(AuctionState prev, AuctionState next)
        {
            localState = next;
            if (next != AuctionState.ActiveBidding)
            {
                ClearSpecialLotPreview();
            }
            else
            {
                RebuildSpecialLotPreview();
            }
        }

        private void HandleSpecialLotChanged(AuctionLotKind prev, AuctionLotKind next)
        {
            localLotKind = next;
            RebuildSpecialLotPreview();
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            AuctionState currentState = State;

            if (specialLotPreviewObj != null && currentState == AuctionState.ActiveBidding)
            {
                specialLotPreviewObj.transform.Rotate(Vector3.up, 28f * dt, Space.World);
            }

            if (!IsSpawned || IsServer)
            {
                if (currentState == AuctionState.ActiveBidding)
                {
                    if (activeLotRock != null)
                    {
                        activeLotRock.transform.Rotate(Vector3.up, 20f * dt, Space.World);
                    }

                    localTimeRemaining = Mathf.Max(0f, localTimeRemaining - dt);
                    if (IsSpawned) netTimeRemaining.Value = localTimeRemaining;

                    UpdateRivalNpcBidding(dt);

                    if (localTimeRemaining <= 0f)
                    {
                        ServerConcludeAuction(IsSpawned);
                    }
                }
                else if (currentState == AuctionState.SoldCooldown)
                {
                    localTimeRemaining = Mathf.Max(0f, localTimeRemaining - dt);
                    if (IsSpawned) netTimeRemaining.Value = localTimeRemaining;

                    if (localTimeRemaining <= 0f)
                    {
                        SetAuctionStateServer(AuctionState.Idle, IsSpawned);
                    }
                }
            }

            RefreshHudBanner(force: false);
        }

        public bool IsAuctionLotRock(ProceduralRock rock)
        {
            if (rock == null || State != AuctionState.ActiveBidding) return false;
            if (activeLotRock == rock) return true;
            if (IsSpawned && netLotRockRef.Value.TryGet(out NetworkObject lotObj))
            {
                return lotObj.gameObject == rock.gameObject;
            }
            return false;
        }

        public string GetInteractionPrompt(ulong localClientId)
        {
            AuctionState current = State;
            if (current == AuctionState.Idle)
            {
                bool nightActive = DayNightCycleManager.Instance != null && DayNightCycleManager.Instance.IsNightMarketActive;
                return nightActive
                    ? "[E] Start NIGHT SHADOW AUCTION  ·  Rare Mystery Lao Keng & Mo-Sha Lots!"
                    : "[E] Start VIP Jade Auction  ·  Rare Old Mine & Mo-Sha Certified Lots";
            }

            if (current == AuctionState.SoldCooldown)
            {
                string winner = IsSpawned ? netHighestBidderName.Value.ToString() : localHighestBidderName;
                return $"Gavel Closed! Sold to {winner}  ·  Next lot preparing...";
            }

            int nextStandard = GetNextBidAmount(isJumpBid: false);
            int nextJump = GetNextBidAmount(isJumpBid: true);
            bool isLeader = HasOpeningBid && HighestBidderClientId == localClientId;

            if (isLeader)
            {
                return $"YOU LEAD at ${CurrentBid:N0} ({Mathf.CeilToInt(TimeRemaining)}s)  ·  [F] Inspect Lot with Torch";
            }

            return $"[E] Bid ${nextStandard:N0}  |  [B] Jump Bid ${nextJump:N0}  |  [F] Inspect Lot";
        }

        public int GetNextBidAmount(bool isJumpBid)
        {
            if (!HasOpeningBid)
            {
                return isJumpBid ? CurrentBid + BidIncrement : CurrentBid;
            }
            return CurrentBid + (isJumpBid ? BidIncrement * 2 : BidIncrement);
        }

        public void RequestStartAuctionLocal()
        {
            if (IsSpawned)
            {
                RequestStartAuctionServerRpc();
            }
            else
            {
                ServerStartAuction(isNetworked: false);
            }
        }

        public void RequestPlaceBidLocal(bool isJumpBid)
        {
            if (IsSpawned)
            {
                RequestPlaceBidServerRpc(isJumpBid);
            }
            else
            {
                ServerPlacePlayerBid(0, isJumpBid, isNetworked: false);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestStartAuctionServerRpc(RpcParams rpcParams = default)
        {
            if (State != AuctionState.Idle) return;
            ServerStartAuction(isNetworked: true);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestPlaceBidServerRpc(bool isJumpBid, RpcParams rpcParams = default)
        {
            ServerPlacePlayerBid(rpcParams.Receive.SenderClientId, isJumpBid, isNetworked: true);
        }

        private void ServerStartAuction(bool isNetworked)
        {
            bool isNightMarket = DayNightCycleManager.Instance != null && DayNightCycleManager.Instance.IsNightMarketActive;
            AuctionLotKind chosenKind = AuctionLotKind.Boulder;
            if (isNightMarket)
            {
                bool needsExclusiveCharm = WorkshopUpgradeStation.Instance != null &&
                                           (!WorkshopUpgradeStation.HasEclipseDragonAmulet || !WorkshopUpgradeStation.HasMoonlitMerchantTalisman);
                float r = UnityEngine.Random.value;
                if (needsExclusiveCharm && r < 0.42f) chosenKind = AuctionLotKind.ExclusiveCharm;
                else if (r < 0.65f) chosenKind = AuctionLotKind.DeityRelic;
            }
            ServerStartAuctionInternal(isNetworked, isNightMarket, chosenKind);
        }

        public void ServerStartNightExclusiveAuctionForTest(AuctionLotKind kind)
        {
            if (IsSpawned && !IsServer) return;
            if (State != AuctionState.Idle) return;
            ServerStartAuctionInternal(IsSpawned, true, kind);
        }

        private void ServerStartAuctionInternal(bool isNetworked, bool isNightMarket, AuctionLotKind kind)
        {
            if (State != AuctionState.Idle) return;

            ClearSpecialLotPreview();
            localLotKind = kind;
            localIsShadowAuction = isNightMarket;
            localExclusiveCharm = WorkshopUpgradeType.EclipseDragonAmulet;
            localLotRelic = JadeDeityRelic.None;

            int baseStart;
            int increment;
            int rawEst;

            if (kind == AuctionLotKind.ExclusiveCharm)
            {
                WorkshopUpgradeType chosenCharm = !WorkshopUpgradeStation.HasEclipseDragonAmulet && !WorkshopUpgradeStation.HasMoonlitMerchantTalisman
                    ? (UnityEngine.Random.value < 0.5f ? WorkshopUpgradeType.EclipseDragonAmulet : WorkshopUpgradeType.MoonlitMerchantTalisman)
                    : (!WorkshopUpgradeStation.HasEclipseDragonAmulet ? WorkshopUpgradeType.EclipseDragonAmulet : WorkshopUpgradeType.MoonlitMerchantTalisman);

                localExclusiveCharm = chosenCharm;
                baseStart = WorkshopUpgradeStation.Instance != null ? WorkshopUpgradeStation.Instance.GetCost(chosenCharm) : 3200;
                increment = 200;
                rawEst = Mathf.RoundToInt(baseStart * 1.45f);
                localLotTitle = WorkshopUpgradeStation.GetDisplayName(chosenCharm);
                localLotOrigin = BoulderOrigin.ImperialSanctum;
                localLotWeightKg = 1.0f;
                activeLotRock = null;
            }
            else if (kind == AuctionLotKind.DeityRelic)
            {
                JadeDeityRelic[] relics = JadeRelicUtility.AllRelics;
                localLotRelic = relics[UnityEngine.Random.Range(0, relics.Length)];
                baseStart = Mathf.RoundToInt(JadeRelicUtility.GetBaseValue(localLotRelic) * 0.58f / 100f) * 100;
                increment = 250;
                rawEst = JadeRelicUtility.GetBaseValue(localLotRelic);
                localLotTitle = JadeRelicUtility.GetDisplayName(localLotRelic);
                localLotOrigin = BoulderOrigin.ImperialSanctum;
                localLotWeightKg = 3.2f;
                activeLotRock = null;
            }
            else
            {
                RockData chosenData = PickNextVipLotData(isNightMarket);
                int seed = UnityEngine.Random.Range(100000, 999999);
                Vector3 spawnPos = pedestalPoint != null ? pedestalPoint.position : transform.position + Vector3.up * 1.15f;

                GameObject lotObj = ProceduralRockGenerator.CreateRockGameObject(chosenData, seed, spawnPos);
                if (lotObj == null || !lotObj.TryGetComponent<ProceduralRock>(out activeLotRock))
                {
                    return;
                }

                if (isNightMarket)
                {
                    activeLotRock.ServerApplyHotspotBonus(boostRarity: true, extraValueMultiplier: 1.25f);
                    if (UnityEngine.Random.value < 0.55f)
                    {
                        activeLotRock.SetTapeWrapped(true);
                    }
                }

                baseStart = chosenData != null ? Mathf.Max(220, Mathf.RoundToInt(chosenData.basePurchasePrice * 0.88f)) : 320;
                baseStart = Mathf.RoundToInt(baseStart / 25f) * 25;
                increment = baseStart >= 400 ? 75 : 50;

                activeLotRock.SetMarketDisplay(true, baseStart);
                if (activeLotRock.TryGetComponent<Rigidbody>(out var rb))
                {
                    rb.isKinematic = true;
                }

                localLotTitle = chosenData != null ? chosenData.rockName : "Certified VIP Jade Boulder";
                localLotOrigin = activeLotRock.Origin;
                localLotWeightKg = activeLotRock.WeightKg;
                rawEst = Mathf.Max(baseStart + increment * 2, activeLotRock.GetEstimatedValue());
            }

            localCurrentBid = baseStart;
            localBidIncrement = increment;
            localHasOpeningBidPlaced = false;
            localHighestBidderClientId = ulong.MaxValue;
            localHighestBidderName = "Opening Reserve";
            localTimeRemaining = biddingDuration;
            localState = AuctionState.ActiveBidding;

            currentRivalName = RivalNpcNames[UnityEngine.Random.Range(0, RivalNpcNames.Length)];
            npcMaxCeiling = Mathf.Clamp(
                Mathf.RoundToInt(Mathf.Lerp(baseStart * 1.35f, rawEst * 1.15f, UnityEngine.Random.Range(0.25f, 0.72f))),
                baseStart + increment * 2,
                baseStart * 3
            );
            npcBidTimer = UnityEngine.Random.Range(3.2f, 5.0f);

            RebuildSpecialLotPreview();

            if (isNetworked)
            {
                netLotKind.Value = localLotKind;
                netExclusiveCharm.Value = localExclusiveCharm;
                netLotRelic.Value = localLotRelic;
                netLotTitle.Value = new FixedString64Bytes(localLotTitle);
                netLotOrigin.Value = localLotOrigin;
                netLotWeightKg.Value = localLotWeightKg;
                netCurrentBid.Value = localCurrentBid;
                netBidIncrement.Value = localBidIncrement;
                netHasOpeningBidPlaced.Value = false;
                netHighestBidderClientId.Value = ulong.MaxValue;
                netHighestBidderName.Value = new FixedString64Bytes(localHighestBidderName);
                netTimeRemaining.Value = localTimeRemaining;
                netLotRockRef.Value = activeLotRock != null ? activeLotRock.NetworkObject : default;
                netIsShadowAuction.Value = localIsShadowAuction;
                netState.Value = AuctionState.ActiveBidding;

                BroadcastAuctionEventClientRpc($"VIP Auction Started: {localLotTitle} (${baseStart:N0} reserve)", playGavel: true);
            }
            else
            {
                PlayAuctionAudioLocal(playGavel: true);
                GameHUD.EnsureExists().ShowToast($"VIP Auction Started: {localLotTitle}", true, 3.8f);
            }
        }

        private void ServerPlacePlayerBid(ulong bidderClientId, bool isJumpBid, bool isNetworked)
        {
            if (State != AuctionState.ActiveBidding) return;

            PlayerWallet bidderWallet = isNetworked ? PlayerWallet.GetForClient(bidderClientId) : PlayerWallet.LocalInstance;
            if (bidderWallet == null) return;

            if (localHasOpeningBidPlaced && localHighestBidderClientId == bidderClientId)
            {
                bidderWallet.ServerNotifyToast("You already hold the highest bid!", false);
                return;
            }

            int nextBid = GetNextBidAmount(isJumpBid);
            if (bidderWallet.Cash < nextBid)
            {
                bidderWallet.ServerNotifyToast($"Need ${nextBid:N0} to place that bid!", false);
                return;
            }

            localCurrentBid = nextBid;
            localHasOpeningBidPlaced = true;
            localHighestBidderClientId = bidderClientId;
            localHighestBidderName = !isNetworked || bidderClientId == NetworkManager.ServerClientId
                ? "Host"
                : $"Player #{bidderClientId + 1}";

            if (localTimeRemaining < antiSnipeExtendSeconds)
            {
                localTimeRemaining = antiSnipeExtendSeconds;
            }

            npcBidTimer = UnityEngine.Random.Range(2.4f, 4.3f);
            QuestManager.Instance?.ServerNotifyAuctionBidPlaced();

            if (isNetworked)
            {
                netCurrentBid.Value = localCurrentBid;
                netHasOpeningBidPlaced.Value = true;
                netHighestBidderClientId.Value = bidderClientId;
                netHighestBidderName.Value = new FixedString64Bytes(localHighestBidderName);
                netTimeRemaining.Value = localTimeRemaining;
                BroadcastAuctionEventClientRpc($"{localHighestBidderName} bids ${localCurrentBid:N0}!", playGavel: false);
            }
            else
            {
                PlayAuctionAudioLocal(playGavel: false);
            }
        }

        private void UpdateRivalNpcBidding(float dt)
        {
            if (localHasOpeningBidPlaced && localHighestBidderClientId == ulong.MaxValue)
            {
                // Rival NPC already leads; wait for a player challenge
                return;
            }

            npcBidTimer -= dt;
            if (npcBidTimer > 0f) return;

            int candidateBid = localHasOpeningBidPlaced ? localCurrentBid + localBidIncrement : localCurrentBid;
            if (candidateBid > npcMaxCeiling)
            {
                npcBidTimer = 999f;
                return;
            }

            localCurrentBid = candidateBid;
            localHasOpeningBidPlaced = true;
            localHighestBidderClientId = ulong.MaxValue;
            localHighestBidderName = currentRivalName;

            if (localTimeRemaining < antiSnipeExtendSeconds)
            {
                localTimeRemaining = antiSnipeExtendSeconds;
            }

            npcBidTimer = UnityEngine.Random.Range(3.0f, 5.2f);

            if (IsSpawned)
            {
                netCurrentBid.Value = localCurrentBid;
                netHasOpeningBidPlaced.Value = true;
                netHighestBidderClientId.Value = ulong.MaxValue;
                netHighestBidderName.Value = new FixedString64Bytes(currentRivalName);
                netTimeRemaining.Value = localTimeRemaining;
                BroadcastAuctionEventClientRpc($"{currentRivalName} bids ${localCurrentBid:N0}!", playGavel: false);
            }
            else
            {
                PlayAuctionAudioLocal(playGavel: false);
                GameHUD.EnsureExists().ShowToast($"{currentRivalName} bids ${localCurrentBid:N0}!", false, 2.5f);
            }
        }

        private void ServerConcludeAuction(bool isNetworked)
        {
            bool hasWinner = localHasOpeningBidPlaced;
            ulong winnerClientId = localHighestBidderClientId;
            string winnerName = localHighestBidderName;
            int winningPrice = localCurrentBid;

            ProceduralRock wonRock = activeLotRock;
            activeLotRock = null;
            AuctionLotKind wonKind = localLotKind;
            WorkshopUpgradeType wonCharm = localExclusiveCharm;
            JadeDeityRelic wonRelic = localLotRelic;
            ClearSpecialLotPreview();

            string resultAnnouncement;
            if (hasWinner && winnerClientId != ulong.MaxValue)
            {
                PlayerWallet winnerWallet = isNetworked ? PlayerWallet.GetForClient(winnerClientId) : PlayerWallet.LocalInstance;
                if (winnerWallet != null && winnerWallet.ServerTrySpendMoney(winningPrice, $"VIP Auction: {localLotTitle}"))
                {
                    if (wonKind == AuctionLotKind.ExclusiveCharm)
                    {
                        WorkshopUpgradeStation.Instance?.ServerGrantAuctionExclusiveCharm(wonCharm, winnerClientId);
                    }
                    else if (wonKind == AuctionLotKind.DeityRelic)
                    {
                        Vector3 dropPos = deliveryPoint != null
                            ? deliveryPoint.position
                            : (pedestalPoint != null ? pedestalPoint.position + Vector3.up * 0.25f : transform.position + Vector3.up * 1.2f);
                        RockData relicData = ProceduralRockGenerator.GetRockDataByName("ImperialSanctumBoulder") ?? PickNextVipLotData(true);
                        GameObject relicObj = ProceduralRockGenerator.CreateRockGameObject(relicData, UnityEngine.Random.Range(100000, 999999), dropPos);
                        if (relicObj != null && relicObj.TryGetComponent<ProceduralRock>(out var spawnedRelic))
                        {
                            spawnedRelic.ServerConfigureAsDeityRelic(wonRelic);
                            JadeCompendiumManager.Instance?.ServerRecordRockDiscovery(spawnedRelic, true);
                            DeliverLotToWinner(spawnedRelic, winnerClientId, isNetworked);
                        }
                    }
                    else if (wonRock != null)
                    {
                        DeliverLotToWinner(wonRock, winnerClientId, isNetworked);
                    }
                    resultAnnouncement = $"SOLD to {winnerName} for ${winningPrice:N0}!";
                }
                else
                {
                    DespawnLotRock(wonRock);
                    resultAnnouncement = $"Bid defaulted by {winnerName} — Lot returned to vault.";
                }
            }
            else if (hasWinner)
            {
                DespawnLotRock(wonRock);
                resultAnnouncement = $"SOLD to {winnerName} for ${winningPrice:N0}!";
            }
            else
            {
                DespawnLotRock(wonRock);
                resultAnnouncement = "Reserve not met — Lot withdrawn.";
            }

            localHighestBidderName = hasWinner ? winnerName : "Reserve Unmet";
            localTimeRemaining = soldCooldownDuration;
            SetAuctionStateServer(AuctionState.SoldCooldown, isNetworked);

            if (isNetworked)
            {
                netLotRockRef.Value = default;
                netHighestBidderName.Value = new FixedString64Bytes(localHighestBidderName);
                netTimeRemaining.Value = localTimeRemaining;
                BroadcastAuctionEventClientRpc(resultAnnouncement, playGavel: true);
            }
            else
            {
                PlayAuctionAudioLocal(playGavel: true);
                GameHUD.EnsureExists().ShowToast(resultAnnouncement, winnerClientId != ulong.MaxValue, 4.2f);
            }
        }

        private void DeliverLotToWinner(ProceduralRock rock, ulong winnerClientId, bool isNetworked)
        {
            rock.PurchaseFromMarket();

            if (isNetworked &&
                NetworkManager.Singleton != null &&
                NetworkManager.Singleton.ConnectedClients != null &&
                NetworkManager.Singleton.ConnectedClients.TryGetValue(winnerClientId, out var client) &&
                client.PlayerObject != null &&
                client.PlayerObject.TryGetComponent<PlayerInteraction>(out var interaction) &&
                !interaction.IsCarryingRock)
            {
                interaction.ServerGiveRockToPlayer(rock.NetworkObject);
                return;
            }

            Vector3 dropPos = deliveryPoint != null
                ? deliveryPoint.position
                : (pedestalPoint != null ? pedestalPoint.position + Vector3.up * 0.25f : transform.position + Vector3.up * 1.2f);
            rock.transform.position = dropPos;

            if (rock.TryGetComponent<Collider>(out var col)) col.enabled = true;
            if (rock.TryGetComponent<NetworkTransform>(out var nt)) nt.enabled = true;
            if (rock.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        private void RebuildSpecialLotPreview()
        {
            ClearSpecialLotPreview();
            if (State != AuctionState.ActiveBidding) return;

            AuctionLotKind kind = LotKind;
            if (kind == AuctionLotKind.Boulder) return;

            Transform anchor = pedestalPoint != null ? pedestalPoint : transform;
            GameObject preview = new GameObject("SpecialAuctionLotPreview");
            preview.transform.SetParent(anchor, false);
            preview.transform.localPosition = Vector3.up * 0.14f;

            MeshFilter mf = preview.AddComponent<MeshFilter>();
            MeshRenderer mr = preview.AddComponent<MeshRenderer>();
            Material jadeMat = SeekingForJade.Core.RuntimeAssetRegistry.GetJadeInternalMaterial();
            if (jadeMat == null)
            {
#if UNITY_EDITOR
                jadeMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Jade_Internal.mat");
#else
                jadeMat = Resources.Load<Material>("M_Jade_Internal");
#endif
            }
            if (jadeMat == null) jadeMat = new Material(SeekingForJade.Core.RuntimeAssetRegistry.GetShader("Universal Render Pipeline/Lit"));
            mr.sharedMaterial = jadeMat;

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            if (kind == AuctionLotKind.DeityRelic)
            {
                JadeDeityRelic relic = IsSpawned ? netLotRelic.Value : localLotRelic;
                mf.sharedMesh = LapidaryMeshGenerator.GenerateForForm(CraftedForm.DeityRelic, relic);
                Color col = JadeRelicUtility.GetPrimaryColor(relic);
                mpb.SetColor("_BaseColor", col);
                mpb.SetColor("_Color", col);
                mpb.SetFloat("_Smoothness", 0.90f);
            }
            else
            {
                mf.sharedMesh = LapidaryMeshGenerator.GenerateForForm(CraftedForm.CarvedPendant, JadeDeityRelic.None);
                preview.transform.localScale = Vector3.one * 1.45f;
                Color col = new Color(0.68f, 0.50f, 0.86f, 1f);
                mpb.SetColor("_BaseColor", col);
                mpb.SetColor("_Color", col);
                mpb.SetFloat("_Smoothness", 0.92f);
            }
            mr.SetPropertyBlock(mpb);

            GameObject lightGo = new GameObject("SpecialLotLight");
            lightGo.transform.SetParent(preview.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            Light lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.range = 2.4f;
            lt.intensity = 1.1f;
            lt.shadows = LightShadows.None;
            lt.color = kind == AuctionLotKind.DeityRelic
                ? JadeRelicUtility.GetAuraLightColor(IsSpawned ? netLotRelic.Value : localLotRelic)
                : new Color(0.76f, 0.58f, 0.98f);

            specialLotPreviewObj = preview;
        }

        private void ClearSpecialLotPreview()
        {
            if (specialLotPreviewObj != null)
            {
                Destroy(specialLotPreviewObj);
                specialLotPreviewObj = null;
            }
        }

        private static void DespawnLotRock(ProceduralRock rock)
        {
            if (rock == null) return;
            if (rock.TryGetComponent<NetworkObject>(out var netObj) && netObj.IsSpawned)
            {
                netObj.Despawn(true);
            }
            else
            {
                Destroy(rock.gameObject);
            }
        }

        private void SetAuctionStateServer(AuctionState nextState, bool isNetworked)
        {
            localState = nextState;
            if (isNetworked && IsServer)
            {
                netState.Value = nextState;
            }
        }

        private RockData PickNextVipLotData(bool preferShadowLots = false)
        {
            if (vipLotCatalog != null && vipLotCatalog.Length > 0)
            {
                if (preferShadowLots)
                {
                    for (int i = 0; i < vipLotCatalog.Length; i++)
                    {
                        int idx = (lotIndexCursor + i) % vipLotCatalog.Length;
                        RockData candidate = vipLotCatalog[idx];
                        if (candidate != null && (candidate.origin == BoulderOrigin.OldMineLaoKeng || candidate.origin == BoulderOrigin.MoSha))
                        {
                            lotIndexCursor = (idx + 1) % vipLotCatalog.Length;
                            return candidate;
                        }
                    }
                }

                for (int i = 0; i < vipLotCatalog.Length; i++)
                {
                    int idx = (lotIndexCursor + i) % vipLotCatalog.Length;
                    if (vipLotCatalog[idx] != null)
                    {
                        lotIndexCursor = (idx + 1) % vipLotCatalog.Length;
                        return vipLotCatalog[idx];
                    }
                }
            }

            RockData fallback = ProceduralRockGenerator.GetRockDataByName("OldMineLaoKengBoulder");
            if (fallback != null) return fallback;
            return ProceduralRockGenerator.GetRockDataByName("MoShaBlackBoulder");
        }

        private void RefreshHudBanner(bool force)
        {
            AuctionState s = State;
            if (s == AuctionState.Idle)
            {
                if (force || lastUiState != AuctionState.Idle)
                {
                    lastUiState = AuctionState.Idle;
                    GameHUD.Instance?.SetAuctionBanner(false, null, null, null, false);
                }
                return;
            }

            int bid = CurrentBid;
            int secs = Mathf.CeilToInt(TimeRemaining);
            string bidder = IsSpawned ? netHighestBidderName.Value.ToString() : localHighestBidderName;
            bool urgent = s == AuctionState.ActiveBidding && secs <= 7;

            if (!force &&
                s == lastUiState &&
                bid == lastUiBid &&
                secs == lastUiSeconds &&
                bidder == lastUiBidder &&
                urgent == lastUiUrgent)
            {
                return;
            }

            lastUiState = s;
            lastUiBid = bid;
            lastUiSeconds = secs;
            lastUiBidder = bidder;
            lastUiUrgent = urgent;

            BoulderOrigin origin = IsSpawned ? netLotOrigin.Value : localLotOrigin;
            string lotName = IsSpawned ? netLotTitle.Value.ToString() : localLotTitle;
            float weightKg = IsSpawned ? netLotWeightKg.Value : localLotWeightKg;
            AuctionLotKind kind = LotKind;

            string baseTitle = kind switch
            {
                AuctionLotKind.ExclusiveCharm => "NIGHT SHADOW EXCLUSIVE CHARM",
                AuctionLotKind.DeityRelic => "NIGHT SHADOW DEITY RELIC",
                _ => IsShadowAuction ? "NIGHT SHADOW AUCTION" : "VIP JADE AUCTION"
            };
            string originLabel = kind == AuctionLotKind.Boulder
                ? BoulderOriginUtility.GetShortTag(origin)
                : "NIGHT EXCLUSIVE";
            string header = s == AuctionState.SoldCooldown
                ? $"{baseTitle} CLOSED  ·  {originLabel}"
                : $"{baseTitle}  ·  {originLabel}";

            string weightTag = kind == AuctionLotKind.Boulder ? $" ({weightKg:F1} kg)" : "";
            string details = s == AuctionState.SoldCooldown
                ? $"{lotName}{weightTag}  ·  Winner: <color=#F2CB63>{bidder}</color> (${bid:N0})"
                : $"{lotName}{weightTag}  ·  Bid: <color=#6EEB82>${bid:N0}</color>  ·  Lead: <color=#F2CB63>{bidder}</color>";

            string timerText = s == AuctionState.SoldCooldown ? "CLOSED" : $"{secs}s";

            GameHUD.EnsureExists().SetAuctionBanner(true, header, details, timerText, urgent);
        }

        private void PlayAuctionAudioLocal(bool playGavel)
        {
            if (audioSource == null) return;
            AudioClip clip = playGavel ? gavelSound : bidChimeSound;
            if (clip != null)
            {
                audioSource.PlayOneShot(clip, playGavel ? 0.95f : 0.72f);
            }
        }

        [ClientRpc]
        private void BroadcastAuctionEventClientRpc(string announcement, bool playGavel)
        {
            PlayAuctionAudioLocal(playGavel);
            if (!string.IsNullOrEmpty(announcement))
            {
                GameHUD.EnsureExists().ShowToast(announcement, true, playGavel ? 4.0f : 2.5f);
            }
        }
    }
}
