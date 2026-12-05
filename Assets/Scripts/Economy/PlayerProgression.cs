using System;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    public enum LapidaryRank
    {
        Apprentice = 0,
        Cutter = 1,
        MasterAppraiser = 2,
        JadeTycoon = 3
    }

    public class PlayerProgression : NetworkBehaviour
    {
        public static PlayerProgression LocalInstance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            LocalInstance = null;
        }

        [Header("Progression Totals (Server Initialized)")]
        [SerializeField] private int lifetimeEarnings = 0;
        [SerializeField] private int totalSalesCount = 0;
        [SerializeField] private int totalCraftedCount = 0;
        [SerializeField] private LapidaryRank rank = LapidaryRank.Apprentice;

        private readonly NetworkVariable<int> netLifetimeEarnings = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netTotalSalesCount = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<int> netTotalCraftedCount = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<LapidaryRank> netRank = new(
            LapidaryRank.Apprentice,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public int LifetimeEarnings => IsSpawned ? netLifetimeEarnings.Value : lifetimeEarnings;
        public int TotalSalesCount => IsSpawned ? netTotalSalesCount.Value : totalSalesCount;
        public int TotalCraftedCount => IsSpawned ? netTotalCraftedCount.Value : totalCraftedCount;
        public LapidaryRank Rank => IsSpawned ? netRank.Value : rank;

        public event Action<LapidaryRank> OnRankChanged;

        private void Awake()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                if (LocalInstance == null)
                {
                    LocalInstance = this;
                }
            }
        }

        private void Start()
        {
            if (!IsSpawned && (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening))
            {
                PushRankToHud();
            }
        }

        public override void OnNetworkSpawn()
        {
            netLifetimeEarnings.OnValueChanged += HandleEarningsChanged;
            netRank.OnValueChanged += HandleRankChanged;

            if (IsServer)
            {
                rank = EvaluateRankForEarnings(lifetimeEarnings);
                netLifetimeEarnings.Value = lifetimeEarnings;
                netTotalSalesCount.Value = totalSalesCount;
                netTotalCraftedCount.Value = totalCraftedCount;
                netRank.Value = rank;
            }
            else
            {
                lifetimeEarnings = netLifetimeEarnings.Value;
                totalSalesCount = netTotalSalesCount.Value;
                totalCraftedCount = netTotalCraftedCount.Value;
                rank = netRank.Value;
            }

            if (IsOwner)
            {
                LocalInstance = this;
                PushRankToHud();
            }
        }

        public override void OnNetworkDespawn()
        {
            netLifetimeEarnings.OnValueChanged -= HandleEarningsChanged;
            netRank.OnValueChanged -= HandleRankChanged;

            if (LocalInstance == this)
            {
                LocalInstance = null;
            }
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (LocalInstance == this)
            {
                LocalInstance = null;
            }
        }

        private void HandleEarningsChanged(int previousValue, int newValue)
        {
            lifetimeEarnings = newValue;
            if (IsOwner)
            {
                PushRankToHud();
            }
        }

        private void HandleRankChanged(LapidaryRank previousValue, LapidaryRank newValue)
        {
            rank = newValue;
            if (IsOwner)
            {
                PushRankToHud();
                OnRankChanged?.Invoke(newValue);
            }
        }

        public float GetAppraisalMultiplier()
        {
            return GetAppraisalMultiplierForRank(Rank);
        }

        public int GetAppraisalBonusPercent()
        {
            return GetAppraisalBonusPercentForRank(Rank);
        }

        public int GetNextRankThreshold()
        {
            return Rank switch
            {
                LapidaryRank.Apprentice => 1200,
                LapidaryRank.Cutter => 4500,
                LapidaryRank.MasterAppraiser => 12000,
                _ => -1
            };
        }

        public float GetProgressToNextRank01()
        {
            int currentFloor = GetThresholdForRank(Rank);
            int nextThreshold = GetNextRankThreshold();
            if (nextThreshold <= 0) return 1f;
            return Mathf.Clamp01(Mathf.InverseLerp(currentFloor, nextThreshold, LifetimeEarnings));
        }

        public void ServerRecordSale(int grossAmount, int piecesSold, int craftedPiecesSold)
        {
            if (IsSpawned && !IsServer) return;
            if (grossAmount <= 0 && piecesSold <= 0) return;

            LapidaryRank previousRank = Rank;
            lifetimeEarnings += Mathf.Max(0, grossAmount);
            totalSalesCount += Mathf.Max(0, piecesSold);
            totalCraftedCount += Mathf.Max(0, craftedPiecesSold);

            LapidaryRank updatedRank = EvaluateRankForEarnings(lifetimeEarnings);
            rank = updatedRank;

            SeekingForJade.Environment.ValleyZoneManager.Instance?.ServerEvaluateUnlocks();

            if (IsSpawned)
            {
                netLifetimeEarnings.Value = lifetimeEarnings;
                netTotalSalesCount.Value = totalSalesCount;
                netTotalCraftedCount.Value = totalCraftedCount;
                netRank.Value = updatedRank;

                if (updatedRank > previousRank)
                {
                    int bonusPct = GetAppraisalBonusPercentForRank(updatedRank);
                    NotifyRankUpClientRpc(updatedRank, bonusPct, BuildOwnerClientRpcParams());
                }
            }
            else
            {
                if (updatedRank > previousRank)
                {
                    int bonusPct = GetAppraisalBonusPercentForRank(updatedRank);
                    GameHUD.EnsureExists().ShowToast($"RANK UP! {GetRankTitle(updatedRank)} (+{bonusPct}% Appraisal)", true, 4.5f);
                    OnRankChanged?.Invoke(updatedRank);
                }
                PushRankToHud();
            }
        }

        public void ServerRecordCraftedPiece()
        {
            if (IsSpawned && !IsServer) return;

            totalCraftedCount++;
            if (IsSpawned)
            {
                netTotalCraftedCount.Value = totalCraftedCount;
            }
        }

        public void ServerRestoreProgression(int savedLifetimeEarnings, int savedTotalSales, int savedTotalCrafted)
        {
            if (IsSpawned && !IsServer) return;

            lifetimeEarnings = Mathf.Max(0, savedLifetimeEarnings);
            totalSalesCount = Mathf.Max(0, savedTotalSales);
            totalCraftedCount = Mathf.Max(0, savedTotalCrafted);
            rank = EvaluateRankForEarnings(lifetimeEarnings);

            if (IsSpawned)
            {
                netLifetimeEarnings.Value = lifetimeEarnings;
                netTotalSalesCount.Value = totalSalesCount;
                netTotalCraftedCount.Value = totalCraftedCount;
                netRank.Value = rank;
            }

            if (IsOwner || !IsSpawned)
            {
                PushRankToHud();
            }
        }

        public void PushRankToHud()
        {
            LapidaryRank activeRank = Rank;
            string title = GetRankTitle(activeRank);
            int bonusPct = GetAppraisalBonusPercentForRank(activeRank);
            string rankLabel = bonusPct > 0 ? $"{title.ToUpperInvariant()}  ·  +{bonusPct}%" : title.ToUpperInvariant();

            int nextThreshold = GetNextRankThreshold();
            string progressLabel = nextThreshold > 0
                ? $"${LifetimeEarnings:N0} / ${nextThreshold:N0}"
                : $"MAX  ·  ${LifetimeEarnings:N0}";

            GameHUD.EnsureExists().SetRankStatus(
                rankLabel,
                progressLabel,
                GetProgressToNextRank01(),
                GetRankColor(activeRank)
            );
        }

        public static LapidaryRank EvaluateRankForEarnings(int earnings)
        {
            if (earnings >= 12000) return LapidaryRank.JadeTycoon;
            if (earnings >= 4500) return LapidaryRank.MasterAppraiser;
            if (earnings >= 1200) return LapidaryRank.Cutter;
            return LapidaryRank.Apprentice;
        }

        public static int GetThresholdForRank(LapidaryRank r)
        {
            return r switch
            {
                LapidaryRank.Apprentice => 0,
                LapidaryRank.Cutter => 1200,
                LapidaryRank.MasterAppraiser => 4500,
                LapidaryRank.JadeTycoon => 12000,
                _ => 0
            };
        }

        public static float GetAppraisalMultiplierForRank(LapidaryRank r)
        {
            return r switch
            {
                LapidaryRank.Cutter => 1.05f,
                LapidaryRank.MasterAppraiser => 1.12f,
                LapidaryRank.JadeTycoon => 1.20f,
                _ => 1.00f
            };
        }

        public static int GetAppraisalBonusPercentForRank(LapidaryRank r)
        {
            return r switch
            {
                LapidaryRank.Cutter => 5,
                LapidaryRank.MasterAppraiser => 12,
                LapidaryRank.JadeTycoon => 20,
                _ => 0
            };
        }

        public static string GetRankTitle(LapidaryRank r)
        {
            return r switch
            {
                LapidaryRank.Apprentice => "Apprentice",
                LapidaryRank.Cutter => "Cutter",
                LapidaryRank.MasterAppraiser => "Master Appraiser",
                LapidaryRank.JadeTycoon => "Jade Tycoon",
                _ => "Apprentice"
            };
        }

        public static Color GetRankColor(LapidaryRank r)
        {
            return r switch
            {
                LapidaryRank.Apprentice => new Color(0.76f, 0.78f, 0.73f, 1f),
                LapidaryRank.Cutter => new Color(0.32f, 0.85f, 0.56f, 1f),
                LapidaryRank.MasterAppraiser => new Color(0.91f, 0.72f, 0.29f, 1f),
                LapidaryRank.JadeTycoon => new Color(1.00f, 0.84f, 0.40f, 1f),
                _ => new Color(0.76f, 0.78f, 0.73f, 1f)
            };
        }

        public static PlayerProgression GetForClient(ulong clientId)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                return LocalInstance;
            }

            if (NetworkManager.Singleton.ConnectedClients != null &&
                NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
                client.PlayerObject != null &&
                client.PlayerObject.TryGetComponent<PlayerProgression>(out var progression))
            {
                return progression;
            }

            return null;
        }

        private ClientRpcParams BuildOwnerClientRpcParams()
        {
            return new ClientRpcParams
            {
                Send = new ClientRpcSendParams
                {
                    TargetClientIds = new[] { OwnerClientId }
                }
            };
        }

        [ClientRpc]
        private void NotifyRankUpClientRpc(LapidaryRank newRank, int bonusPct, ClientRpcParams rpcParams = default)
        {
            GameHUD hud = GameHUD.EnsureExists();
            hud.ShowToast($"RANK UP! {GetRankTitle(newRank)} (+{bonusPct}% Appraisal Bonus)", true, 4.5f);
            PushRankToHud();
        }
    }
}
