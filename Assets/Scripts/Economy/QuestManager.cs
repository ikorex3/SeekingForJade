using System;
using System.Collections.Generic;
using SeekingForJade.Core;
using SeekingForJade.Jade;
using SeekingForJade.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    public enum ContractCategory : byte
    {
        TimedRush = 0,
        RareModifier = 1,
        ChainOrder = 2
    }

    [Serializable]
    public struct QuestContractState : INetworkSerializable, IEquatable<QuestContractState>
    {
        public int ContractId;
        public ContractCategory Category;
        public FixedString32Bytes BuyerName;
        public CraftedForm RequiredForm;
        public JadeRarity MinRarity;
        public JadeModifier RequiredModifier;
        public bool RequireMirrorPolish;
        public byte TargetCount;
        public byte CurrentCount;
        public float TimeRemaining;
        public int BonusPercent;
        public int FlatBonusCash;

        public bool IsEmpty => ContractId == 0;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ContractId);
            serializer.SerializeValue(ref Category);
            serializer.SerializeValue(ref BuyerName);
            serializer.SerializeValue(ref RequiredForm);
            serializer.SerializeValue(ref MinRarity);
            serializer.SerializeValue(ref RequiredModifier);
            serializer.SerializeValue(ref RequireMirrorPolish);
            serializer.SerializeValue(ref TargetCount);
            serializer.SerializeValue(ref CurrentCount);
            serializer.SerializeValue(ref TimeRemaining);
            serializer.SerializeValue(ref BonusPercent);
            serializer.SerializeValue(ref FlatBonusCash);
        }

        public bool Equals(QuestContractState other)
        {
            return ContractId == other.ContractId &&
                   Category == other.Category &&
                   BuyerName.Equals(other.BuyerName) &&
                   RequiredForm == other.RequiredForm &&
                   MinRarity == other.MinRarity &&
                   RequiredModifier == other.RequiredModifier &&
                   RequireMirrorPolish == other.RequireMirrorPolish &&
                   TargetCount == other.TargetCount &&
                   CurrentCount == other.CurrentCount &&
                   Mathf.RoundToInt(TimeRemaining) == Mathf.RoundToInt(other.TimeRemaining) &&
                   BonusPercent == other.BonusPercent &&
                   FlatBonusCash == other.FlatBonusCash;
        }
    }

    [RequireComponent(typeof(NetworkObject))]
    public class QuestManager : NetworkBehaviour
    {
        public const int BoardOfferCount = 5;
        public const int MaxActiveContracts = 3;

        public static QuestManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private static readonly string[] OrderBuyers =
        {
            "Baron Wu",
            "Lady Lin",
            "Collector Zhao",
            "Merchant Song",
            "Guildmaster Shen",
            "Patron Mei"
        };

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip questCompleteSound;

        private readonly NetworkVariable<int> netExamIndex = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<bool> netExamStep0 = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<bool> netExamStep1 = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<bool> netExamStep2 = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<bool> netAllExamsCompleted = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<int> netOrdersCompleted = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        // 5 Board Offers
        private readonly NetworkVariable<QuestContractState> netBoard0 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<QuestContractState> netBoard1 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<QuestContractState> netBoard2 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<QuestContractState> netBoard3 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<QuestContractState> netBoard4 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        // 3 Co-op Active Contracts
        private readonly NetworkVariable<QuestContractState> netActive0 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<QuestContractState> netActive1 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<QuestContractState> netActive2 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<int> netPinnedActiveSlot = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        // Local mirrors (offline fallback & server backup)
        private int localExamIndex;
        private bool localStep0;
        private bool localStep1;
        private bool localStep2;
        private bool localAllExamsCompleted;
        private int localOrdersCompleted;
        private int localPinnedActiveSlot;

        private readonly QuestContractState[] localBoardContracts = new QuestContractState[BoardOfferCount];
        private readonly QuestContractState[] localActiveContracts = new QuestContractState[MaxActiveContracts];

        private float orderRefreshCooldown;
        private float serverSecondTickTimer;
        private float rankCheckTimer = 0.5f;
        private bool hudTrackerVisible = true;
        private int lastUiHash;

        public int ExamIndex => IsSpawned ? netExamIndex.Value : localExamIndex;
        public bool Step0 => IsSpawned ? netExamStep0.Value : localStep0;
        public bool Step1 => IsSpawned ? netExamStep1.Value : localStep1;
        public bool Step2 => IsSpawned ? netExamStep2.Value : localStep2;
        public bool AllExamsCompleted => IsSpawned ? netAllExamsCompleted.Value : localAllExamsCompleted;
        public int OrdersCompleted => IsSpawned ? netOrdersCompleted.Value : localOrdersCompleted;
        public int PinnedActiveSlot => IsSpawned ? netPinnedActiveSlot.Value : localPinnedActiveSlot;
        public bool IsHudTrackerVisible => hudTrackerVisible;
        public float RefreshCooldownRemaining => orderRefreshCooldown;

        public event Action OnContractsChanged;

        public int ActiveContractCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < MaxActiveContracts; i++)
                {
                    if (!GetActiveContract(i).IsEmpty) count++;
                }
                return count;
            }
        }

        private void Awake()
        {
            if (Instance == null || Instance == this)
            {
                Instance = this;
            }

            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
            }

            EnsureBoardPopulatedLocal();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;

            netExamIndex.OnValueChanged += HandleIntStateChanged;
            netExamStep0.OnValueChanged += HandleBoolStateChanged;
            netExamStep1.OnValueChanged += HandleBoolStateChanged;
            netExamStep2.OnValueChanged += HandleBoolStateChanged;
            netAllExamsCompleted.OnValueChanged += HandleBoolStateChanged;
            netOrdersCompleted.OnValueChanged += HandleIntStateChanged;
            netPinnedActiveSlot.OnValueChanged += HandleIntStateChanged;
            netBoard0.OnValueChanged += HandleContractChanged;
            netBoard1.OnValueChanged += HandleContractChanged;
            netBoard2.OnValueChanged += HandleContractChanged;
            netBoard3.OnValueChanged += HandleContractChanged;
            netBoard4.OnValueChanged += HandleContractChanged;
            netActive0.OnValueChanged += HandleContractChanged;
            netActive1.OnValueChanged += HandleContractChanged;
            netActive2.OnValueChanged += HandleContractChanged;

            if (IsServer)
            {
                EnsureBoardPopulatedLocal();

                netExamIndex.Value = localExamIndex;
                netExamStep0.Value = localStep0;
                netExamStep1.Value = localStep1;
                netExamStep2.Value = localStep2;
                netAllExamsCompleted.Value = localAllExamsCompleted;
                netOrdersCompleted.Value = localOrdersCompleted;
                netPinnedActiveSlot.Value = localPinnedActiveSlot;

                for (int i = 0; i < BoardOfferCount; i++) PushBoardVar(i, localBoardContracts[i]);
                for (int i = 0; i < MaxActiveContracts; i++) PushActiveVar(i, localActiveContracts[i]);
            }

            lastUiHash = 0;
            PushQuestTrackerToHud();
            OnContractsChanged?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            netExamIndex.OnValueChanged -= HandleIntStateChanged;
            netExamStep0.OnValueChanged -= HandleBoolStateChanged;
            netExamStep1.OnValueChanged -= HandleBoolStateChanged;
            netExamStep2.OnValueChanged -= HandleBoolStateChanged;
            netAllExamsCompleted.OnValueChanged -= HandleBoolStateChanged;
            netOrdersCompleted.OnValueChanged -= HandleIntStateChanged;
            netPinnedActiveSlot.OnValueChanged -= HandleIntStateChanged;
            netBoard0.OnValueChanged -= HandleContractChanged;
            netBoard1.OnValueChanged -= HandleContractChanged;
            netBoard2.OnValueChanged -= HandleContractChanged;
            netBoard3.OnValueChanged -= HandleContractChanged;
            netBoard4.OnValueChanged -= HandleContractChanged;
            netActive0.OnValueChanged -= HandleContractChanged;
            netActive1.OnValueChanged -= HandleContractChanged;
            netActive2.OnValueChanged -= HandleContractChanged;

            GameHUD.Instance?.SetQuestTracker(false, null, null, null, null);
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandleIntStateChanged(int prev, int next) { lastUiHash = 0; OnContractsChanged?.Invoke(); }
        private void HandleBoolStateChanged(bool prev, bool next) { lastUiHash = 0; OnContractsChanged?.Invoke(); }
        private void HandleContractChanged(QuestContractState prev, QuestContractState next) { lastUiHash = 0; OnContractsChanged?.Invoke(); }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (orderRefreshCooldown > 0f)
            {
                orderRefreshCooldown = Mathf.Max(0f, orderRefreshCooldown - dt);
            }

            if (!IsSpawned || IsServer)
            {
                serverSecondTickTimer += dt;
                if (serverSecondTickTimer >= 1.0f)
                {
                    float elapsed = serverSecondTickTimer;
                    serverSecondTickTimer = 0f;
                    TickTimedContracts(elapsed);
                }

                rankCheckTimer -= dt;
                if (rankCheckTimer <= 0f)
                {
                    rankCheckTimer = 1.0f;
                    if (!AllExamsCompleted && Step0 && Step1 && Step2)
                    {
                        TryCompleteCurrentExam();
                    }
                }
            }

            PushQuestTrackerToHud();
        }

        public void SetHudTrackerVisible(bool visible)
        {
            hudTrackerVisible = visible;
            lastUiHash = 0;
            PushQuestTrackerToHud();
        }

        public QuestContractState GetBoardContract(int index)
        {
            if (index < 0 || index >= BoardOfferCount) return default;
            if (!IsSpawned) return localBoardContracts[index];
            return index switch
            {
                0 => netBoard0.Value,
                1 => netBoard1.Value,
                2 => netBoard2.Value,
                3 => netBoard3.Value,
                _ => netBoard4.Value
            };
        }

        public QuestContractState GetActiveContract(int slot)
        {
            if (slot < 0 || slot >= MaxActiveContracts) return default;
            if (!IsSpawned) return localActiveContracts[slot];
            return slot switch
            {
                0 => netActive0.Value,
                1 => netActive1.Value,
                _ => netActive2.Value
            };
        }

        private void SetBoardSlot(int index, QuestContractState value)
        {
            if (index < 0 || index >= BoardOfferCount) return;
            localBoardContracts[index] = value;
            if (IsSpawned) PushBoardVar(index, value);
        }

        private void SetActiveSlot(int slot, QuestContractState value)
        {
            if (slot < 0 || slot >= MaxActiveContracts) return;
            localActiveContracts[slot] = value;
            if (IsSpawned) PushActiveVar(slot, value);
        }

        private void PushBoardVar(int index, QuestContractState value)
        {
            switch (index)
            {
                case 0: netBoard0.Value = value; break;
                case 1: netBoard1.Value = value; break;
                case 2: netBoard2.Value = value; break;
                case 3: netBoard3.Value = value; break;
                case 4: netBoard4.Value = value; break;
            }
        }

        private void PushActiveVar(int slot, QuestContractState value)
        {
            switch (slot)
            {
                case 0: netActive0.Value = value; break;
                case 1: netActive1.Value = value; break;
                case 2: netActive2.Value = value; break;
            }
        }

        private void EnsureBoardPopulatedLocal()
        {
            for (int i = 0; i < BoardOfferCount; i++)
            {
                if (localBoardContracts[i].IsEmpty)
                {
                    ContractCategory cat = i < 2
                        ? ContractCategory.TimedRush
                        : (i < 4 ? ContractCategory.RareModifier : ContractCategory.ChainOrder);
                    localBoardContracts[i] = GenerateContract(UnityEngine.Random.Range(1000, 999999) + i * 31, cat);
                }
            }
        }

        private void TickTimedContracts(float elapsed)
        {
            bool changed = false;
            for (int i = 0; i < MaxActiveContracts; i++)
            {
                QuestContractState c = GetActiveContract(i);
                if (c.IsEmpty || c.Category != ContractCategory.TimedRush) continue;

                c.TimeRemaining -= elapsed;
                if (c.TimeRemaining <= 0f)
                {
                    string expiredName = $"{c.BuyerName}'s {FormatFormName(c.RequiredForm)}";
                    SetActiveSlot(i, default);
                    EnsureValidPinnedSlot();
                    changed = true;
                    BroadcastToast($"CONTRACT EXPIRED: {expiredName} timer ran out!", isPositive: false);
                }
                else
                {
                    SetActiveSlot(i, c);
                    changed = true;
                }
            }

            if (changed)
            {
                lastUiHash = 0;
                OnContractsChanged?.Invoke();
            }
        }

        // --- Rank Threshold Helpers ---

        public static LapidaryRank GetRequiredRankForExam(int examIndex)
        {
            return examIndex switch
            {
                0 => LapidaryRank.Cutter,
                1 => LapidaryRank.MasterAppraiser,
                _ => LapidaryRank.JadeTycoon
            };
        }

        public bool IsCurrentExamRankMet()
        {
            if (AllExamsCompleted) return true;
            LapidaryRank reqRank = GetRequiredRankForExam(ExamIndex);

            LapidaryRank best = LapidaryRank.Apprentice;
            PlayerProgression[] allProgs = FindObjectsByType<PlayerProgression>();
            for (int i = 0; i < allProgs.Length; i++)
            {
                if (allProgs[i] != null && allProgs[i].Rank > best)
                {
                    best = allProgs[i].Rank;
                }
            }
            return best >= reqRank;
        }

        // --- Server Activity Notifications ---

        public void ServerNotifyWindowGround()
        {
            if (IsSpawned && !IsServer) return;
            if (!AllExamsCompleted && ExamIndex == 0 && !Step0)
            {
                SetExamStep(0, true);
            }
            AdvanceActiveChainContracts(targetStageFrom: 0, targetStageTo: 1, "Cutting / Grinding step logged for Chain Contract!");
        }

        public void ServerNotifySawCut()
        {
            if (IsSpawned && !IsServer) return;
            if (!AllExamsCompleted && ExamIndex == 0 && !Step1)
            {
                SetExamStep(1, true);
            }
            AdvanceActiveChainContracts(targetStageFrom: 0, targetStageTo: 1, "Cut step logged for Chain Contract!");
        }

        public void ServerNotifyCoreDrilled()
        {
            if (IsSpawned && !IsServer) return;
            if (!AllExamsCompleted && ExamIndex == 1 && !Step0)
            {
                SetExamStep(0, true);
            }
        }

        public void ServerNotifyJewelryCarved()
        {
            if (IsSpawned && !IsServer) return;
            if (!AllExamsCompleted && ExamIndex == 1 && !Step1)
            {
                SetExamStep(1, true);
            }
            AdvanceActiveChainContracts(targetStageFrom: 1, targetStageTo: 2, "Carving step done — deliver finished piece to Master Chen!");
        }

        public void ServerNotifyMirrorPolished()
        {
            if (IsSpawned && !IsServer) return;
            if (!AllExamsCompleted && ExamIndex == 1 && !Step2)
            {
                SetExamStep(2, true);
            }
            AdvanceActiveChainContracts(targetStageFrom: 1, targetStageTo: 2, "Mirror polish done — deliver finished piece to Master Chen!");
        }

        public void ServerNotifyUpgradePurchased()
        {
            if (IsSpawned && !IsServer) return;
            if (!AllExamsCompleted && ExamIndex == 2 && !Step0)
            {
                SetExamStep(0, true);
            }
        }

        public void ServerNotifyAuctionBidPlaced()
        {
            if (IsSpawned && !IsServer) return;
            if (!AllExamsCompleted && ExamIndex == 2 && !Step1)
            {
                SetExamStep(1, true);
            }
        }

        private void AdvanceActiveChainContracts(byte targetStageFrom, byte targetStageTo, string toastMsg)
        {
            bool anyUpdated = false;
            for (int i = 0; i < MaxActiveContracts; i++)
            {
                QuestContractState c = GetActiveContract(i);
                if (c.IsEmpty || c.Category != ContractCategory.ChainOrder) continue;

                if (c.CurrentCount == targetStageFrom)
                {
                    c.CurrentCount = targetStageTo;
                    SetActiveSlot(i, c);
                    anyUpdated = true;
                }
            }

            if (anyUpdated)
            {
                lastUiHash = 0;
                OnContractsChanged?.Invoke();
                BroadcastToast(toastMsg, isPositive: true);
            }
        }

        public void ServerEvaluateScaleSale(HashSet<ProceduralRock> soldRocks, ulong sellerClientId)
        {
            if (IsSpawned && !IsServer) return;
            if (soldRocks == null || soldRocks.Count == 0) return;

            bool hasAnyCraftedJewelry = false;
            foreach (ProceduralRock rock in soldRocks)
            {
                if (rock != null && CraftedFormUtility.IsHeirloomJewelry(rock.Form))
                {
                    hasAnyCraftedJewelry = true;
                    break;
                }
            }

            if (!AllExamsCompleted)
            {
                if (ExamIndex == 0 && !Step2)
                {
                    SetExamStep(2, true);
                }
                else if (ExamIndex == 2 && hasAnyCraftedJewelry && !Step2)
                {
                    SetExamStep(2, true);
                }
            }

            // Evaluate all active co-op contracts across sold rocks
            bool contractsDirty = false;
            for (int slot = 0; slot < MaxActiveContracts; slot++)
            {
                QuestContractState contract = GetActiveContract(slot);
                if (contract.IsEmpty) continue;

                if (contract.Category == ContractCategory.ChainOrder && contract.CurrentCount < 2)
                {
                    // Auto-recognize finished heirloom jewelry carved/polished prior or during sale? Require Stage 2 ready
                    continue;
                }

                int matchedValue = 0;
                bool contractUpdated = false;
                bool completedNow = false;

                foreach (ProceduralRock rock in soldRocks)
                {
                    if (rock == null) continue;
                    if (!DoesRockMatchContract(rock, contract)) continue;

                    matchedValue += rock.GetEstimatedValue();
                    contract.CurrentCount++;
                    contractUpdated = true;

                    if (contract.CurrentCount >= contract.TargetCount)
                    {
                        completedNow = true;
                        break;
                    }
                }

                if (completedNow)
                {
                    int bonusTotal = Mathf.RoundToInt(matchedValue * (contract.BonusPercent / 100f)) + contract.FlatBonusCash;
                    string buyer = contract.BuyerName.ToString();
                    string title = FormatContractTitle(contract);
                    GrantCoopReward(bonusTotal, $"Co-op Contract ({buyer})");

                    localOrdersCompleted = OrdersCompleted + 1;
                    if (IsSpawned) netOrdersCompleted.Value = localOrdersCompleted;

                    SetActiveSlot(slot, default);
                    EnsureValidPinnedSlot();
                    contractsDirty = true;

                    BroadcastQuestCelebration($"CONTRACT COMPLETE: {buyer} — {title}! Co-op Bonus +${bonusTotal:N0}");
                }
                else if (contractUpdated)
                {
                    SetActiveSlot(slot, contract);
                    contractsDirty = true;
                    BroadcastToast($"Contract progress ({contract.BuyerName}): {contract.CurrentCount}/{contract.TargetCount}", isPositive: true);
                }
            }

            if (contractsDirty)
            {
                lastUiHash = 0;
                OnContractsChanged?.Invoke();
            }
        }

        private static bool DoesRockMatchContract(ProceduralRock rock, QuestContractState contract)
        {
            if (contract.IsEmpty) return false;
            if (contract.RequiredForm != CraftedForm.RawBoulder && rock.Form != contract.RequiredForm) return false;
            if (!JadeRarityUtility.IsAtLeast(rock.Quality.rarity, contract.MinRarity)) return false;
            if (contract.RequiredModifier != JadeModifier.None && (rock.Modifiers & contract.RequiredModifier) == 0) return false;
            if (contract.RequireMirrorPolish && rock.PolishLevel < 0.90f) return false;
            return true;
        }

        private void SetExamStep(int stepIdx, bool done)
        {
            switch (stepIdx)
            {
                case 0:
                    localStep0 = done;
                    if (IsSpawned) netExamStep0.Value = done;
                    break;
                case 1:
                    localStep1 = done;
                    if (IsSpawned) netExamStep1.Value = done;
                    break;
                case 2:
                    localStep2 = done;
                    if (IsSpawned) netExamStep2.Value = done;
                    break;
            }

            lastUiHash = 0;
            OnContractsChanged?.Invoke();
            TryCompleteCurrentExam();
        }

        private void TryCompleteCurrentExam()
        {
            if (AllExamsCompleted || !Step0 || !Step1 || !Step2) return;
            if (!IsCurrentExamRankMet()) return;

            int completedIdx = ExamIndex;
            string examTitle = GetExamTitle(completedIdx);
            int reward = GetExamReward(completedIdx);

            GrantCoopReward(reward, examTitle);

            if (completedIdx >= 2)
            {
                localAllExamsCompleted = true;
                if (IsSpawned) netAllExamsCompleted.Value = true;
            }
            else
            {
                localExamIndex = completedIdx + 1;
                localStep0 = false;
                localStep1 = false;
                localStep2 = false;

                if (IsSpawned)
                {
                    netExamIndex.Value = localExamIndex;
                    netExamStep0.Value = false;
                    netExamStep1.Value = false;
                    netExamStep2.Value = false;
                }
            }

            lastUiHash = 0;
            OnContractsChanged?.Invoke();
            BroadcastQuestCelebration($"PROMOTION EXAM PASSED: {examTitle}! Co-op Reward +${reward:N0}");
            SeekingForJade.Environment.ValleyZoneManager.Instance?.ServerEvaluateUnlocks();
        }

        private void GrantCoopReward(int cashReward, string reason)
        {
            if (cashReward <= 0) return;

            if (IsSpawned && NetworkManager.Singleton != null && NetworkManager.Singleton.ConnectedClientsList != null)
            {
                var clients = NetworkManager.Singleton.ConnectedClientsList;
                for (int i = 0; i < clients.Count; i++)
                {
                    NetworkObject playerObj = clients[i].PlayerObject;
                    if (playerObj == null) continue;

                    if (playerObj.TryGetComponent<PlayerWallet>(out var wallet))
                    {
                        wallet.ServerAddMoney(cashReward, reason);
                    }
                    if (playerObj.TryGetComponent<PlayerProgression>(out var prog))
                    {
                        prog.ServerRecordSale(cashReward, 0, 0);
                    }
                }
            }
            else
            {
                PlayerWallet.LocalInstance?.ServerAddMoney(cashReward, reason);
                PlayerProgression.LocalInstance?.ServerRecordSale(cashReward, 0, 0);
            }
        }

        // --- Player & Board Interactions ---

        public string GetBoardInteractionPrompt()
        {
            string cooldownNote = orderRefreshCooldown > 0.1f
                ? $"Refresh in {Mathf.CeilToInt(orderRefreshCooldown)}s"
                : "[R] Refresh Offers";
            return $"[E] Open Bazaar Contract Board ({ActiveContractCount}/{MaxActiveContracts} Active)  ·  {cooldownNote}  ·  [J] Quest Journal";
        }

        public void ShowDetailedBoardDialogue()
        {
            GameMenuController.Instance?.OpenQuestBoard();
        }

        public void RequestAcceptBoardContractLocal(int boardIndex)
        {
            if (IsSpawned) RequestAcceptBoardContractServerRpc(boardIndex);
            else ServerAcceptBoardContract(boardIndex, 0, isNetworked: false);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestAcceptBoardContractServerRpc(int boardIndex, RpcParams rpcParams = default)
        {
            ServerAcceptBoardContract(boardIndex, rpcParams.Receive.SenderClientId, isNetworked: true);
        }

        private void ServerAcceptBoardContract(int boardIndex, ulong requesterId, bool isNetworked)
        {
            if (boardIndex < 0 || boardIndex >= BoardOfferCount) return;

            QuestContractState offer = GetBoardContract(boardIndex);
            if (offer.IsEmpty) return;

            int freeSlot = -1;
            for (int i = 0; i < MaxActiveContracts; i++)
            {
                if (GetActiveContract(i).IsEmpty)
                {
                    freeSlot = i;
                    break;
                }
            }

            if (freeSlot < 0)
            {
                PlayerWallet caller = isNetworked ? PlayerWallet.GetForClient(requesterId) : PlayerWallet.LocalInstance;
                caller?.ServerNotifyToast($"Room already holds {MaxActiveContracts}/{MaxActiveContracts} active contracts! Abandon or finish one first.", false);
                return;
            }

            SetActiveSlot(freeSlot, offer);
            SetBoardSlot(boardIndex, GenerateContract(UnityEngine.Random.Range(1000, 999999) + boardIndex * 17, offer.Category));

            if (GetActiveContract(PinnedActiveSlot).IsEmpty)
            {
                localPinnedActiveSlot = freeSlot;
                if (IsSpawned) netPinnedActiveSlot.Value = freeSlot;
            }

            lastUiHash = 0;
            OnContractsChanged?.Invoke();
            BroadcastToast($"Contract Accepted: {offer.BuyerName} — {FormatContractTitle(offer)}!", isPositive: true);
        }

        public void RequestAbandonActiveContractLocal(int activeSlot)
        {
            if (IsSpawned) RequestAbandonActiveContractServerRpc(activeSlot);
            else ServerAbandonActiveContract(activeSlot);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestAbandonActiveContractServerRpc(int activeSlot, RpcParams rpcParams = default)
        {
            ServerAbandonActiveContract(activeSlot);
        }

        private void ServerAbandonActiveContract(int activeSlot)
        {
            if (activeSlot < 0 || activeSlot >= MaxActiveContracts) return;
            QuestContractState current = GetActiveContract(activeSlot);
            if (current.IsEmpty) return;

            SetActiveSlot(activeSlot, default);
            EnsureValidPinnedSlot();
            lastUiHash = 0;
            OnContractsChanged?.Invoke();
            BroadcastToast($"Abandoned contract for {current.BuyerName}.", isPositive: false);
        }

        public void RequestPinActiveContractLocal(int activeSlot)
        {
            if (IsSpawned) RequestPinActiveContractServerRpc(activeSlot);
            else ServerPinActiveContract(activeSlot);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestPinActiveContractServerRpc(int activeSlot, RpcParams rpcParams = default)
        {
            ServerPinActiveContract(activeSlot);
        }

        private void ServerPinActiveContract(int activeSlot)
        {
            if (activeSlot < 0 || activeSlot >= MaxActiveContracts) return;
            if (GetActiveContract(activeSlot).IsEmpty) return;

            localPinnedActiveSlot = activeSlot;
            if (IsSpawned) netPinnedActiveSlot.Value = activeSlot;
            lastUiHash = 0;
            OnContractsChanged?.Invoke();
        }

        private void EnsureValidPinnedSlot()
        {
            if (!GetActiveContract(PinnedActiveSlot).IsEmpty) return;
            for (int i = 0; i < MaxActiveContracts; i++)
            {
                if (!GetActiveContract(i).IsEmpty)
                {
                    localPinnedActiveSlot = i;
                    if (IsSpawned) netPinnedActiveSlot.Value = i;
                    return;
                }
            }
            localPinnedActiveSlot = 0;
            if (IsSpawned) netPinnedActiveSlot.Value = 0;
        }

        public void RequestRefreshOrderLocal()
        {
            if (IsSpawned) RequestRefreshOrderServerRpc();
            else ServerRefreshOrder(0, isNetworked: false);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestRefreshOrderServerRpc(RpcParams rpcParams = default)
        {
            ServerRefreshOrder(rpcParams.Receive.SenderClientId, isNetworked: true);
        }

        private void ServerRefreshOrder(ulong requesterId, bool isNetworked)
        {
            if (orderRefreshCooldown > 0f)
            {
                PlayerWallet caller = isNetworked ? PlayerWallet.GetForClient(requesterId) : PlayerWallet.LocalInstance;
                caller?.ServerNotifyToast($"Wait {Mathf.CeilToInt(orderRefreshCooldown)}s before refreshing board offers.", false);
                return;
            }

            orderRefreshCooldown = 12f;
            int seedBase = UnityEngine.Random.Range(1000, 999999);
            for (int i = 0; i < BoardOfferCount; i++)
            {
                ContractCategory cat = i < 2
                    ? ContractCategory.TimedRush
                    : (i < 4 ? ContractCategory.RareModifier : ContractCategory.ChainOrder);
                SetBoardSlot(i, GenerateContract(seedBase + i * 73, cat));
            }

            lastUiHash = 0;
            OnContractsChanged?.Invoke();
            BroadcastToast("Guild Board refreshed with 5 new Co-op Contracts!", isPositive: true);
        }

        // --- Persistence Helpers ---

        public void CaptureSaveData(out int savedExamIdx, out bool s0, out bool s1, out bool s2, out bool allDone, out int ordersDone, out int orderSeed)
        {
            savedExamIdx = ExamIndex;
            s0 = Step0;
            s1 = Step1;
            s2 = Step2;
            allDone = AllExamsCompleted;
            ordersDone = OrdersCompleted;
            orderSeed = GetActiveContract(PinnedActiveSlot).ContractId;
        }

        public void ServerRestoreState(int savedExamIdx, bool s0, bool s1, bool s2, bool allDone, int ordersDone, int orderSeed)
        {
            if (IsSpawned && !IsServer) return;

            localExamIndex = Mathf.Clamp(savedExamIdx, 0, 2);
            localStep0 = s0;
            localStep1 = s1;
            localStep2 = s2;
            localAllExamsCompleted = allDone;
            localOrdersCompleted = Mathf.Max(0, ordersDone);

            if (IsSpawned)
            {
                netExamIndex.Value = localExamIndex;
                netExamStep0.Value = localStep0;
                netExamStep1.Value = localStep1;
                netExamStep2.Value = localStep2;
                netAllExamsCompleted.Value = localAllExamsCompleted;
                netOrdersCompleted.Value = localOrdersCompleted;
            }

            lastUiHash = 0;
            OnContractsChanged?.Invoke();
            PushQuestTrackerToHud();
        }

        public void CaptureContractsSaveData(
            out List<SaveSlotManager.SavedContractRecord> active,
            out List<SaveSlotManager.SavedContractRecord> board,
            out int pinnedSlot)
        {
            active = new List<SaveSlotManager.SavedContractRecord>(MaxActiveContracts);
            for (int i = 0; i < MaxActiveContracts; i++)
            {
                QuestContractState c = GetActiveContract(i);
                if (!c.IsEmpty) active.Add(ToSavedRecord(c));
            }

            board = new List<SaveSlotManager.SavedContractRecord>(BoardOfferCount);
            for (int i = 0; i < BoardOfferCount; i++)
            {
                QuestContractState c = GetBoardContract(i);
                if (!c.IsEmpty) board.Add(ToSavedRecord(c));
            }

            pinnedSlot = PinnedActiveSlot;
        }

        public void ServerRestoreContracts(
            List<SaveSlotManager.SavedContractRecord> active,
            List<SaveSlotManager.SavedContractRecord> board,
            int pinnedSlot)
        {
            if (IsSpawned && !IsServer) return;

            for (int i = 0; i < MaxActiveContracts; i++)
            {
                QuestContractState c = (active != null && i < active.Count && active[i] != null)
                    ? FromSavedRecord(active[i])
                    : default;
                SetActiveSlot(i, c);
            }

            for (int i = 0; i < BoardOfferCount; i++)
            {
                if (board != null && i < board.Count && board[i] != null && board[i].contractId != 0)
                {
                    SetBoardSlot(i, FromSavedRecord(board[i]));
                }
                else
                {
                    ContractCategory cat = i < 2
                        ? ContractCategory.TimedRush
                        : (i < 4 ? ContractCategory.RareModifier : ContractCategory.ChainOrder);
                    SetBoardSlot(i, GenerateContract(UnityEngine.Random.Range(1000, 999999) + i * 31, cat));
                }
            }

            localPinnedActiveSlot = Mathf.Clamp(pinnedSlot, 0, MaxActiveContracts - 1);
            if (IsSpawned) netPinnedActiveSlot.Value = localPinnedActiveSlot;
            EnsureValidPinnedSlot();

            lastUiHash = 0;
            OnContractsChanged?.Invoke();
            PushQuestTrackerToHud();
        }

        private static SaveSlotManager.SavedContractRecord ToSavedRecord(QuestContractState c)
        {
            return new SaveSlotManager.SavedContractRecord
            {
                contractId = c.ContractId,
                category = (int)c.Category,
                buyerName = c.BuyerName.ToString(),
                requiredForm = c.RequiredForm,
                minRarity = c.MinRarity,
                requiredModifier = (ushort)c.RequiredModifier,
                requireMirrorPolish = c.RequireMirrorPolish,
                targetCount = c.TargetCount,
                currentCount = c.CurrentCount,
                timeRemaining = c.TimeRemaining,
                bonusPercent = c.BonusPercent,
                flatBonusCash = c.FlatBonusCash
            };
        }

        private static QuestContractState FromSavedRecord(SaveSlotManager.SavedContractRecord r)
        {
            return new QuestContractState
            {
                ContractId = r.contractId,
                Category = (ContractCategory)Mathf.Clamp(r.category, 0, 2),
                BuyerName = new FixedString32Bytes(r.buyerName ?? "Patron"),
                RequiredForm = r.requiredForm,
                MinRarity = r.minRarity,
                RequiredModifier = (JadeModifier)r.requiredModifier,
                RequireMirrorPolish = r.requireMirrorPolish,
                TargetCount = r.targetCount > 0 ? r.targetCount : (byte)1,
                CurrentCount = r.currentCount,
                TimeRemaining = r.timeRemaining,
                BonusPercent = r.bonusPercent,
                FlatBonusCash = r.flatBonusCash
            };
        }

        // --- HUD & Formatting ---

        private void PushQuestTrackerToHud()
        {
            QuestContractState pinned = GetActiveContract(PinnedActiveSlot);
            int timeSec = pinned.Category == ContractCategory.TimedRush ? Mathf.CeilToInt(pinned.TimeRemaining) : 0;
            int hash = System.HashCode.Combine(
                hudTrackerVisible,
                ExamIndex,
                Step0,
                Step1,
                Step2,
                AllExamsCompleted,
                IsCurrentExamRankMet(),
                System.HashCode.Combine(ActiveContractCount, PinnedActiveSlot, pinned.ContractId, pinned.CurrentCount, timeSec)
            );
            if (hash == lastUiHash) return;
            lastUiHash = hash;

            if (!hudTrackerVisible)
            {
                GameHUD.Instance?.SetQuestTracker(false, null, null, null, null);
                return;
            }

            GetExamSummary(out string examHdr, out string examBody);
            GetPinnedTrackerSummary(out string orderHdr, out string orderBody);
            GameHUD.EnsureExists().SetQuestTracker(true, examHdr, examBody, orderHdr, orderBody);
        }

        public void GetExamDetails(out string header, out string body, out string unlockNote)
        {
            GetExamSummary(out header, out body);
            if (AllExamsCompleted)
            {
                unlockNote = "All Valley Expansion Zones (Riverbed, Snowy Peaks & Old Mine Lao Keng) are UNLOCKED!";
            }
            else
            {
                unlockNote = ExamIndex switch
                {
                    0 => "Completing Exam I unlocks: Hpakant Riverbed Archipelago",
                    1 => "Completing Exam II unlocks: Highland Mountain Quarry",
                    _ => "Completing Exam III unlocks: Old Mine Lao Keng Vault"
                };
            }
        }

        private void GetExamSummary(out string header, out string body)
        {
            if (AllExamsCompleted)
            {
                header = "PROMOTION EXAMS  ·  ALL CERTIFIED";
                body = "<color=#6EEB82>[x] Cutter  [x] Appraiser  [x] Tycoon</color>";
                return;
            }

            int idx = Mathf.Clamp(ExamIndex, 0, 2);
            header = $"{GetExamTitle(idx)}  (+${GetExamReward(idx):N0})";

            string stepA;
            string stepB;
            string stepC;
            if (idx == 0)
            {
                stepA = "Grind Kai Chuang window";
                stepB = "Cut boulder on Drop Saw";
                stepC = "Sell jade on Chen's scale";
            }
            else if (idx == 1)
            {
                stepA = "Drill core on Drill Press";
                stepB = "Carve jewelry on Lathe";
                stepC = "Mirror-polish on Buff Wheel";
            }
            else
            {
                stepA = "Buy a Workshop Upgrade";
                stepB = "Bid at VIP Auction Pavilion";
                stepC = "Sell Pendant, Ring or Bangle";
            }

            LapidaryRank reqRank = GetRequiredRankForExam(idx);
            bool rankMet = IsCurrentExamRankMet();
            int reqEarnings = PlayerProgression.GetThresholdForRank(reqRank);
            string stepRank = $"Reach {PlayerProgression.GetRankTitle(reqRank)} Rank (${reqEarnings:N0})";

            body = $"{FormatStep(Step0, stepA)}\n{FormatStep(Step1, stepB)}\n{FormatStep(Step2, stepC)}\n{FormatStep(rankMet, stepRank)}";
        }

        private void GetPinnedTrackerSummary(out string header, out string body)
        {
            QuestContractState pinned = GetActiveContract(PinnedActiveSlot);
            if (pinned.IsEmpty)
            {
                header = $"CO-OP CONTRACTS ({ActiveContractCount}/{MaxActiveContracts})  ·  [J] Journal";
                body = "Visit the Bazaar Contract Board [E] to accept up to 3 contracts.";
                return;
            }

            string badge = GetCategoryBadge(pinned.Category);
            header = $"{badge} ({pinned.BuyerName})  ·  +{pinned.BonusPercent}% +${pinned.FlatBonusCash:N0}";
            string req = FormatContractRequirement(pinned);
            string prog = FormatContractProgress(pinned);
            body = $"{req}\n<color=#88D9AA>{prog}  ·  Active: {ActiveContractCount}/{MaxActiveContracts} [J]</color>";
        }

        public static string GetCategoryBadge(ContractCategory cat)
        {
            return cat switch
            {
                ContractCategory.TimedRush => "TIMED RUSH",
                ContractCategory.RareModifier => "SPECIALTY ORDER",
                ContractCategory.ChainOrder => "3-STAGE CHAIN",
                _ => "CONTRACT"
            };
        }

        public static string FormatContractTitle(QuestContractState c)
        {
            string mod = c.RequiredModifier != JadeModifier.None ? $"[{JadeModifierUtility.GetShortTags(c.RequiredModifier)}] " : "";
            string form = c.RequiredForm == CraftedForm.RawBoulder ? "Exposed Jade" : FormatFormName(c.RequiredForm);
            return $"{mod}{FormatRarityName(c.MinRarity)}+ {form}";
        }

        public static string FormatContractRequirement(QuestContractState c)
        {
            string polish = c.RequireMirrorPolish ? " + Mirror Polish" : "";
            if (c.Category == ContractCategory.ChainOrder)
            {
                return $"Forge & sell {FormatContractTitle(c)}{polish} (Cut -> Carve -> Sell)";
            }
            string countText = c.TargetCount > 1 ? $"{c.TargetCount}x " : "";
            return $"Deliver {countText}{FormatContractTitle(c)}{polish}";
        }

        public static string FormatContractProgress(QuestContractState c)
        {
            if (c.Category == ContractCategory.TimedRush)
            {
                int secs = Mathf.Max(0, Mathf.CeilToInt(c.TimeRemaining));
                int mins = secs / 60;
                int rem = secs % 60;
                return $"Delivered: {c.CurrentCount}/{c.TargetCount}  ·  Time Left: {mins}:{rem:00}";
            }
            if (c.Category == ContractCategory.ChainOrder)
            {
                string stageDesc = c.CurrentCount switch
                {
                    0 => "Stage 1/3: Cut or Grind boulder",
                    1 => "Stage 2/3: Carve or Polish jade",
                    _ => "Stage 3/3: Sell finished piece!"
                };
                return stageDesc;
            }
            return $"Progress: {c.CurrentCount}/{c.TargetCount}";
        }

        private static string FormatStep(bool done, string label)
        {
            return done
                ? $"<color=#6EEB82>[x] {label}</color>"
                : $"<color=#FBF0D9>[ ] {label}</color>";
        }

        private static string GetExamTitle(int idx)
        {
            return idx switch
            {
                0 => "EXAM I · CUTTER",
                1 => "EXAM II · MASTER APPRAISER",
                _ => "EXAM III · JADE TYCOON"
            };
        }

        private static int GetExamReward(int idx)
        {
            return idx switch
            {
                0 => 250,
                1 => 600,
                _ => 1500
            };
        }

        private static QuestContractState GenerateContract(int seed, ContractCategory category)
        {
            var rng = new System.Random(seed);
            string buyer = OrderBuyers[rng.Next(0, OrderBuyers.Length)];

            CraftedForm[] forms =
            {
                CraftedForm.CutSlab,
                CraftedForm.CylindricalCore,
                CraftedForm.CarvedPendant,
                CraftedForm.CarvedRing,
                CraftedForm.CarvedBangle,
                CraftedForm.CarvedNecklace,
                CraftedForm.CarvedFigurine,
                CraftedForm.CarvedCeremonialHat
            };

            CraftedForm[] jewelryForms =
            {
                CraftedForm.CarvedPendant,
                CraftedForm.CarvedRing,
                CraftedForm.CarvedBangle,
                CraftedForm.CarvedNecklace,
                CraftedForm.CarvedFigurine,
                CraftedForm.CarvedCeremonialHat
            };

            JadeRarity[] rarities =
            {
                JadeRarity.BeanGreen,
                JadeRarity.AppleGreen,
                JadeRarity.IceWhite,
                JadeRarity.Lavender,
                JadeRarity.HoneyAmber
            };

            JadeModifier[] specialMods =
            {
                JadeModifier.StarlightFlecked,
                JadeModifier.DragonVein,
                JadeModifier.FrostCore,
                JadeModifier.ThunderCharged,
                JadeModifier.AncientMoss,
                JadeModifier.Moonlit
            };

            CraftedForm chosenForm;
            JadeRarity minRarity;
            JadeModifier reqMod = JadeModifier.None;
            bool requirePolish;
            byte targetCount = 1;
            float timerSec = 0f;
            int bonusPct;
            int flatCash;

            if (category == ContractCategory.TimedRush)
            {
                chosenForm = rng.NextDouble() < 0.6
                    ? (rng.NextDouble() < 0.5 ? CraftedForm.CutSlab : CraftedForm.CylindricalCore)
                    : jewelryForms[rng.Next(0, jewelryForms.Length)];
                minRarity = rarities[rng.Next(0, 3)]; // Accessible Bean -> IceWhite for rush
                requirePolish = CraftedFormUtility.IsHeirloomJewelry(chosenForm) || rng.NextDouble() < 0.3;
                targetCount = 1;
                timerSec = 180f + rng.Next(0, 4) * 30f; // 180s - 270s
                bonusPct = 45 + rng.Next(0, 3) * 10;
                flatCash = 320 + rng.Next(0, 6) * 80;
            }
            else if (category == ContractCategory.RareModifier)
            {
                bool isMultiVolume = rng.NextDouble() < 0.45;
                if (isMultiVolume)
                {
                    chosenForm = rng.NextDouble() < 0.5 ? CraftedForm.CutSlab : forms[rng.Next(0, 5)];
                    minRarity = rarities[rng.Next(0, 4)];
                    targetCount = (byte)rng.Next(2, 4); // 2 or 3 pieces
                    requirePolish = false;
                    bonusPct = 40 + rng.Next(0, 3) * 10;
                    flatCash = 380 + targetCount * 140;
                }
                else
                {
                    chosenForm = forms[rng.Next(0, forms.Length)];
                    minRarity = rarities[rng.Next(1, rarities.Length)];
                    reqMod = specialMods[rng.Next(0, specialMods.Length)];
                    targetCount = 1;
                    requirePolish = CraftedFormUtility.IsHeirloomJewelry(chosenForm);
                    bonusPct = 55 + rng.Next(0, 3) * 10;
                    flatCash = 480 + rng.Next(0, 6) * 100;
                }
            }
            else
            {
                // ChainOrder: Cut/Grind -> Carve/Polish -> Sell Heirloom Piece
                chosenForm = jewelryForms[rng.Next(0, jewelryForms.Length)];
                minRarity = rarities[rng.Next(0, 4)];
                requirePolish = rng.NextDouble() < 0.55;
                targetCount = 3; // Stages 0 -> 1 -> 2 -> Complete (on sale increments >= 2->3)
                bonusPct = 65 + rng.Next(0, 3) * 10;
                flatCash = 560 + rng.Next(0, 6) * 110;
            }

            return new QuestContractState
            {
                ContractId = seed,
                Category = category,
                BuyerName = new FixedString32Bytes(buyer),
                RequiredForm = chosenForm,
                MinRarity = minRarity,
                RequiredModifier = reqMod,
                RequireMirrorPolish = requirePolish,
                TargetCount = targetCount,
                CurrentCount = 0,
                TimeRemaining = timerSec,
                BonusPercent = bonusPct,
                FlatBonusCash = flatCash
            };
        }

        private static string FormatFormName(CraftedForm form) => CraftedFormUtility.GetDisplayName(form);
        private static string FormatRarityName(JadeRarity rarity) => JadeRarityUtility.GetDisplayName(rarity);

        private void BroadcastToast(string msg, bool isPositive)
        {
            if (IsSpawned) BroadcastToastClientRpc(msg, isPositive);
            else GameHUD.EnsureExists().ShowToast(msg, isPositive, 3.6f);
        }

        [ClientRpc]
        private void BroadcastToastClientRpc(string message, bool isPositive)
        {
            GameHUD.EnsureExists().ShowToast(message, isPositive, 3.6f);
        }

        private void BroadcastQuestCelebration(string announcement)
        {
            if (IsSpawned)
            {
                BroadcastQuestCelebrationClientRpc(announcement);
            }
            else
            {
                if (audioSource != null && questCompleteSound != null) audioSource.PlayOneShot(questCompleteSound, 0.9f);
                GameHUD.EnsureExists().ShowToast(announcement, true, 4.5f);
            }
        }

        [ClientRpc]
        private void BroadcastQuestCelebrationClientRpc(string announcement)
        {
            if (audioSource != null && questCompleteSound != null) audioSource.PlayOneShot(questCompleteSound, 0.9f);
            GameHUD.EnsureExists().ShowToast(announcement, true, 4.5f);
        }
    }
}
