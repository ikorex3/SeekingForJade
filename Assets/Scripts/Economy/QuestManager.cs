using System;
using System.Collections.Generic;
using SeekingForJade.Jade;
using SeekingForJade.UI;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SeekingForJade.Economy
{
    [Serializable]
    public struct CollectorOrderState : INetworkSerializable, IEquatable<CollectorOrderState>
    {
        public int OrderSeed;
        public FixedString32Bytes BuyerName;
        public CraftedForm RequiredForm;
        public JadeRarity MinRarity;
        public bool RequireMirrorPolish;
        public int BonusPercent;
        public int FlatBonusCash;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref OrderSeed);
            serializer.SerializeValue(ref BuyerName);
            serializer.SerializeValue(ref RequiredForm);
            serializer.SerializeValue(ref MinRarity);
            serializer.SerializeValue(ref RequireMirrorPolish);
            serializer.SerializeValue(ref BonusPercent);
            serializer.SerializeValue(ref FlatBonusCash);
        }

        public bool Equals(CollectorOrderState other)
        {
            return OrderSeed == other.OrderSeed &&
                   BuyerName.Equals(other.BuyerName) &&
                   RequiredForm == other.RequiredForm &&
                   MinRarity == other.MinRarity &&
                   RequireMirrorPolish == other.RequireMirrorPolish &&
                   BonusPercent == other.BonusPercent &&
                   FlatBonusCash == other.FlatBonusCash;
        }
    }

    [RequireComponent(typeof(NetworkObject))]
    public class QuestManager : NetworkBehaviour
    {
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
            "Merchant Song"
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
        private readonly NetworkVariable<CollectorOrderState> netActiveOrder = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        // Local mirrors (for offline play and server backup)
        private int localExamIndex;
        private bool localStep0;
        private bool localStep1;
        private bool localStep2;
        private bool localAllExamsCompleted;
        private int localOrdersCompleted;
        private CollectorOrderState localActiveOrder;

        private float orderRefreshCooldown;
        private bool hudTrackerVisible = true;
        private int lastUiHash;

        public int ExamIndex => IsSpawned ? netExamIndex.Value : localExamIndex;
        public bool Step0 => IsSpawned ? netExamStep0.Value : localStep0;
        public bool Step1 => IsSpawned ? netExamStep1.Value : localStep1;
        public bool Step2 => IsSpawned ? netExamStep2.Value : localStep2;
        public bool AllExamsCompleted => IsSpawned ? netAllExamsCompleted.Value : localAllExamsCompleted;
        public int OrdersCompleted => IsSpawned ? netOrdersCompleted.Value : localOrdersCompleted;
        public CollectorOrderState ActiveOrder => IsSpawned ? netActiveOrder.Value : localActiveOrder;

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

            if (localActiveOrder.OrderSeed == 0)
            {
                localActiveOrder = GenerateOrderFromSeed(1042);
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;

            if (IsServer)
            {
                if (localActiveOrder.OrderSeed == 0)
                {
                    localActiveOrder = GenerateOrderFromSeed(UnityEngine.Random.Range(1000, 999999));
                }

                netExamIndex.Value = localExamIndex;
                netExamStep0.Value = localStep0;
                netExamStep1.Value = localStep1;
                netExamStep2.Value = localStep2;
                netAllExamsCompleted.Value = localAllExamsCompleted;
                netOrdersCompleted.Value = localOrdersCompleted;
                netActiveOrder.Value = localActiveOrder;
            }

            lastUiHash = 0;
            PushQuestTrackerToHud();
        }

        public override void OnNetworkDespawn()
        {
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

        private void Update()
        {
            if (orderRefreshCooldown > 0f)
            {
                orderRefreshCooldown = Mathf.Max(0f, orderRefreshCooldown - Time.deltaTime);
            }

            if (!GameMenuController.IsGameplayBlocked)
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.jKey.wasPressedThisFrame)
                {
                    hudTrackerVisible = !hudTrackerVisible;
                    lastUiHash = 0;
                }
            }

            PushQuestTrackerToHud();
        }

        // --- Server Activity Notifications ---

        public void ServerNotifyWindowGround()
        {
            if (IsSpawned && !IsServer) return;
            if (!AllExamsCompleted && ExamIndex == 0 && !Step0)
            {
                SetExamStep(0, true);
            }
        }

        public void ServerNotifySawCut()
        {
            if (IsSpawned && !IsServer) return;
            if (!AllExamsCompleted && ExamIndex == 0 && !Step1)
            {
                SetExamStep(1, true);
            }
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
        }

        public void ServerNotifyMirrorPolished()
        {
            if (IsSpawned && !IsServer) return;
            if (!AllExamsCompleted && ExamIndex == 1 && !Step2)
            {
                SetExamStep(2, true);
            }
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

        public void ServerEvaluateScaleSale(HashSet<ProceduralRock> soldRocks, ulong sellerClientId)
        {
            if (IsSpawned && !IsServer) return;
            if (soldRocks == null || soldRocks.Count == 0) return;

            bool hasAnyCraftedJewelry = false;
            bool orderMatched = false;
            int orderBonusTotal = 0;
            CollectorOrderState currentOrder = ActiveOrder;

            foreach (ProceduralRock rock in soldRocks)
            {
                if (rock == null) continue;

                if (rock.Form == CraftedForm.CarvedPendant || rock.Form == CraftedForm.CarvedBangle)
                {
                    hasAnyCraftedJewelry = true;
                }

                if (!orderMatched && DoesRockMatchOrder(rock, currentOrder))
                {
                    orderMatched = true;
                    int estVal = rock.GetEstimatedValue();
                    orderBonusTotal = Mathf.RoundToInt(estVal * (currentOrder.BonusPercent / 100f)) + currentOrder.FlatBonusCash;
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

            if (orderMatched && orderBonusTotal > 0)
            {
                string buyer = currentOrder.BuyerName.ToString();
                string formLabel = FormatFormName(currentOrder.RequiredForm);
                GrantCoopReward(orderBonusTotal, $"Collector Order ({buyer})");

                localOrdersCompleted = OrdersCompleted + 1;
                if (IsSpawned) netOrdersCompleted.Value = localOrdersCompleted;

                CollectorOrderState nextOrder = GenerateOrderFromSeed(UnityEngine.Random.Range(1000, 999999));
                localActiveOrder = nextOrder;
                if (IsSpawned) netActiveOrder.Value = nextOrder;

                BroadcastQuestCelebration($"ORDER COMPLETE: {buyer}'s {formLabel}! Co-op Bonus +${orderBonusTotal:N0}");
            }
        }

        private static bool DoesRockMatchOrder(ProceduralRock rock, CollectorOrderState order)
        {
            if (rock.Form != order.RequiredForm) return false;
            if (rock.Quality.rarity < order.MinRarity) return false;
            if (order.RequireMirrorPolish && rock.PolishLevel < 0.90f) return false;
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

            TryCompleteCurrentExam();
        }

        private void TryCompleteCurrentExam()
        {
            if (AllExamsCompleted || !Step0 || !Step1 || !Step2) return;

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

        public string GetBoardInteractionPrompt()
        {
            string orderTitle = FormatFormName(ActiveOrder.RequiredForm);
            string cooldownNote = orderRefreshCooldown > 0.1f
                ? $"Refresh in {Mathf.CeilToInt(orderRefreshCooldown)}s"
                : "[R] New Collector Order";
            return $"[E] Inspect Contract Board ({orderTitle})  ·  {cooldownNote}  ·  [J] Toggle HUD Tracker";
        }

        public void ShowDetailedBoardDialogue()
        {
            GetExamSummary(out string examHdr, out string examBody);
            GetOrderSummary(out string orderHdr, out string orderBody);
            string msg = $"{examHdr}\n{examBody}\n\n{orderHdr}: {orderBody}";
            GameHUD.EnsureExists().ShowDialogue("Bazaar Quest & Order Board", msg, 8.5f);
        }

        public void RequestRefreshOrderLocal()
        {
            if (IsSpawned)
            {
                RequestRefreshOrderServerRpc();
            }
            else
            {
                ServerRefreshOrder(0, isNetworked: false);
            }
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
                caller?.ServerNotifyToast($"Wait {Mathf.CeilToInt(orderRefreshCooldown)}s before requesting a new order.", false);
                return;
            }

            orderRefreshCooldown = 12f;
            CollectorOrderState nextOrder = GenerateOrderFromSeed(UnityEngine.Random.Range(1000, 999999));
            localActiveOrder = nextOrder;
            if (IsSpawned)
            {
                netActiveOrder.Value = nextOrder;
                BroadcastQuestCelebration($"New Collector Order: {nextOrder.BuyerName} wants {FormatFormName(nextOrder.RequiredForm)}!");
            }
            else
            {
                GameHUD.EnsureExists().ShowToast($"New Order: {nextOrder.BuyerName} requests {FormatFormName(nextOrder.RequiredForm)}!", true, 3.2f);
            }
        }

        public void CaptureSaveData(out int savedExamIdx, out bool s0, out bool s1, out bool s2, out bool allDone, out int ordersDone, out int orderSeed)
        {
            savedExamIdx = ExamIndex;
            s0 = Step0;
            s1 = Step1;
            s2 = Step2;
            allDone = AllExamsCompleted;
            ordersDone = OrdersCompleted;
            orderSeed = ActiveOrder.OrderSeed;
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
            localActiveOrder = GenerateOrderFromSeed(orderSeed > 0 ? orderSeed : UnityEngine.Random.Range(1000, 999999));

            if (IsSpawned)
            {
                netExamIndex.Value = localExamIndex;
                netExamStep0.Value = localStep0;
                netExamStep1.Value = localStep1;
                netExamStep2.Value = localStep2;
                netAllExamsCompleted.Value = localAllExamsCompleted;
                netOrdersCompleted.Value = localOrdersCompleted;
                netActiveOrder.Value = localActiveOrder;
            }

            lastUiHash = 0;
            PushQuestTrackerToHud();
        }

        private void PushQuestTrackerToHud()
        {
            int hash = System.HashCode.Combine(
                hudTrackerVisible,
                ExamIndex,
                Step0,
                Step1,
                Step2,
                AllExamsCompleted,
                OrdersCompleted,
                ActiveOrder.OrderSeed
            );
            if (hash == lastUiHash) return;
            lastUiHash = hash;

            if (!hudTrackerVisible)
            {
                GameHUD.Instance?.SetQuestTracker(false, null, null, null, null);
                return;
            }

            GetExamSummary(out string examHdr, out string examBody);
            GetOrderSummary(out string orderHdr, out string orderBody);
            GameHUD.EnsureExists().SetQuestTracker(true, examHdr, examBody, orderHdr, orderBody);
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
                stepC = "Sell Pendant or Bangle";
            }

            body = $"{FormatStep(Step0, stepA)}\n{FormatStep(Step1, stepB)}\n{FormatStep(Step2, stepC)}";
        }

        private void GetOrderSummary(out string header, out string body)
        {
            CollectorOrderState order = ActiveOrder;
            header = $"CO-OP ORDER ({order.BuyerName})  ·  +{order.BonusPercent}% +${order.FlatBonusCash:N0}";
            string rarityLabel = FormatRarityName(order.MinRarity);
            string formLabel = FormatFormName(order.RequiredForm);
            string polishReq = order.RequireMirrorPolish ? " + Mirror Polish" : "";
            body = $"Deliver {rarityLabel}+ {formLabel}{polishReq}  ·  Done: {OrdersCompleted}";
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

        private static CollectorOrderState GenerateOrderFromSeed(int seed)
        {
            var rng = new System.Random(seed);
            string buyer = OrderBuyers[rng.Next(0, OrderBuyers.Length)];

            CraftedForm[] forms =
            {
                CraftedForm.CutSlab,
                CraftedForm.CylindricalCore,
                CraftedForm.CarvedPendant,
                CraftedForm.CarvedBangle
            };
            CraftedForm chosenForm = forms[rng.Next(0, forms.Length)];

            JadeRarity[] rarities = { JadeRarity.BeanGreen, JadeRarity.AppleGreen, JadeRarity.Lavender };
            JadeRarity minRarity = rarities[rng.Next(0, rarities.Length)];
            bool requirePolish = chosenForm == CraftedForm.CarvedPendant || chosenForm == CraftedForm.CarvedBangle || rng.NextDouble() < 0.4;
            int bonusPct = rng.Next(3, 6) * 10; // 30%, 40%, 50%
            int flatCash = 180 + rng.Next(0, 8) * 60;

            return new CollectorOrderState
            {
                OrderSeed = seed,
                BuyerName = new FixedString32Bytes(buyer),
                RequiredForm = chosenForm,
                MinRarity = minRarity,
                RequireMirrorPolish = requirePolish,
                BonusPercent = bonusPct,
                FlatBonusCash = flatCash
            };
        }

        private static string FormatFormName(CraftedForm form)
        {
            return form switch
            {
                CraftedForm.CutSlab => "Cut Jade Slab",
                CraftedForm.CylindricalCore => "Jade Core",
                CraftedForm.CarvedPendant => "Jade Pendant",
                CraftedForm.CarvedBangle => "Jade Bangle",
                _ => "Exposed Jade"
            };
        }

        private static string FormatRarityName(JadeRarity rarity)
        {
            return rarity switch
            {
                JadeRarity.BeanGreen => "Bean Green",
                JadeRarity.AppleGreen => "Apple Green",
                JadeRarity.Lavender => "Lavender",
                JadeRarity.ImperialGlass => "Imperial Glass",
                _ => "Any Jade"
            };
        }

        private void BroadcastQuestCelebration(string announcement)
        {
            if (IsSpawned)
            {
                BroadcastQuestCelebrationClientRpc(announcement);
            }
            else
            {
                if (audioSource != null && questCompleteSound != null)
                {
                    audioSource.PlayOneShot(questCompleteSound, 0.9f);
                }
                GameHUD.EnsureExists().ShowToast(announcement, true, 4.5f);
            }
        }

        [ClientRpc]
        private void BroadcastQuestCelebrationClientRpc(string announcement)
        {
            if (audioSource != null && questCompleteSound != null)
            {
                audioSource.PlayOneShot(questCompleteSound, 0.9f);
            }
            GameHUD.EnsureExists().ShowToast(announcement, true, 4.5f);
        }
    }
}
