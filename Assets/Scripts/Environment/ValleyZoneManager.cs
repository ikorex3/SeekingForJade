using System;
using SeekingForJade.Economy;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    public enum ValleyZoneId : byte
    {
        StarterCourtyard = 0,
        HpakantRiverbed = 1,
        HighlandMountainQuarry = 2,
        OldMineLaoKeng = 3
    }

    /// <summary>
    /// Server-authoritative manager tracking unlocked Valley expansion areas
    /// (Hpakant Riverbed, Highland Mountain Quarry, and Old Mine Lao Keng).
    /// Zones unlock seamlessly when either the matching Promotion Exam completes OR a peer reaches the matching Rank.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class ValleyZoneManager : NetworkBehaviour
    {
        public static ValleyZoneManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip gateUnlockSound;

        private readonly NetworkVariable<bool> netRiverbedUnlocked = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<bool> netQuarryUnlocked = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<bool> netLaoKengUnlocked = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private bool localRiverbedUnlocked;
        private bool localQuarryUnlocked;
        private bool localLaoKengUnlocked;
        private float evaluateTimer = 0.5f;

        public bool RiverbedUnlocked => IsSpawned ? netRiverbedUnlocked.Value : localRiverbedUnlocked;
        public bool QuarryUnlocked => IsSpawned ? netQuarryUnlocked.Value : localQuarryUnlocked;
        public bool LaoKengUnlocked => IsSpawned ? netLaoKengUnlocked.Value : localLaoKengUnlocked;

        public event Action<ValleyZoneId> OnZoneUnlocked;

        private void Awake()
        {
            Instance = this;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;

            if (IsServer)
            {
                netRiverbedUnlocked.Value = localRiverbedUnlocked;
                netQuarryUnlocked.Value = localQuarryUnlocked;
                netLaoKengUnlocked.Value = localLaoKengUnlocked;
                ServerEvaluateUnlocks(suppressBroadcast: true);
            }
            else
            {
                localRiverbedUnlocked = netRiverbedUnlocked.Value;
                localQuarryUnlocked = netQuarryUnlocked.Value;
                localLaoKengUnlocked = netLaoKengUnlocked.Value;
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (IsSpawned && !IsServer) return;

            evaluateTimer -= Time.deltaTime;
            if (evaluateTimer <= 0f)
            {
                evaluateTimer = 1.5f;
                ServerEvaluateUnlocks(suppressBroadcast: false);
            }
        }

        public bool IsZoneUnlocked(ValleyZoneId zone)
        {
            return zone switch
            {
                ValleyZoneId.StarterCourtyard => true,
                ValleyZoneId.HpakantRiverbed => RiverbedUnlocked,
                ValleyZoneId.HighlandMountainQuarry => QuarryUnlocked,
                ValleyZoneId.OldMineLaoKeng => LaoKengUnlocked,
                _ => false
            };
        }

        public int GetUnlockedExpansionCount()
        {
            int count = 0;
            if (RiverbedUnlocked) count++;
            if (QuarryUnlocked) count++;
            if (LaoKengUnlocked) count++;
            return count;
        }

        public static string GetZoneDisplayName(ValleyZoneId zone)
        {
            return zone switch
            {
                ValleyZoneId.StarterCourtyard => "Jade Bazaar Courtyard",
                ValleyZoneId.HpakantRiverbed => "Hpakant Riverbed",
                ValleyZoneId.HighlandMountainQuarry => "Highland Mountain Quarry",
                ValleyZoneId.OldMineLaoKeng => "Old Mine Lao Keng Vault",
                _ => "Valley Zone"
            };
        }

        public static string GetUnlockRequirementLabel(ValleyZoneId zone)
        {
            return zone switch
            {
                ValleyZoneId.HpakantRiverbed => "Complete Exam I (Cutter) or reach Cutter Rank to unlock",
                ValleyZoneId.HighlandMountainQuarry => "Complete Exam II (Master Appraiser) or reach Master Appraiser Rank to unlock",
                ValleyZoneId.OldMineLaoKeng => "Complete Exam III (Jade Tycoon) or reach Jade Tycoon Rank to unlock",
                _ => ""
            };
        }

        public void ServerEvaluateUnlocks(bool suppressBroadcast = false)
        {
            if (IsSpawned && !IsServer) return;

            bool examCutterDone = false;
            bool examAppraiserDone = false;
            bool examTycoonDone = false;

            if (QuestManager.Instance != null)
            {
                examCutterDone = QuestManager.Instance.AllExamsCompleted || QuestManager.Instance.ExamIndex >= 1;
                examAppraiserDone = QuestManager.Instance.AllExamsCompleted || QuestManager.Instance.ExamIndex >= 2;
                examTycoonDone = QuestManager.Instance.AllExamsCompleted;
            }

            LapidaryRank bestRank = LapidaryRank.Apprentice;
            PlayerProgression[] progressions = FindObjectsByType<PlayerProgression>();
            for (int i = 0; i < progressions.Length; i++)
            {
                if (progressions[i] != null && progressions[i].Rank > bestRank)
                {
                    bestRank = progressions[i].Rank;
                }
            }

            if (!RiverbedUnlocked && (examCutterDone || bestRank >= LapidaryRank.Cutter))
            {
                SetZoneUnlocked(ValleyZoneId.HpakantRiverbed, true, !suppressBroadcast);
            }

            if (!QuarryUnlocked && (examAppraiserDone || bestRank >= LapidaryRank.MasterAppraiser))
            {
                SetZoneUnlocked(ValleyZoneId.HighlandMountainQuarry, true, !suppressBroadcast);
            }

            if (!LaoKengUnlocked && (examTycoonDone || bestRank >= LapidaryRank.JadeTycoon))
            {
                SetZoneUnlocked(ValleyZoneId.OldMineLaoKeng, true, !suppressBroadcast);
            }
        }

        private void SetZoneUnlocked(ValleyZoneId zone, bool unlocked, bool broadcast)
        {
            switch (zone)
            {
                case ValleyZoneId.HpakantRiverbed:
                    localRiverbedUnlocked = unlocked;
                    if (IsSpawned) netRiverbedUnlocked.Value = unlocked;
                    break;
                case ValleyZoneId.HighlandMountainQuarry:
                    localQuarryUnlocked = unlocked;
                    if (IsSpawned) netQuarryUnlocked.Value = unlocked;
                    break;
                case ValleyZoneId.OldMineLaoKeng:
                    localLaoKengUnlocked = unlocked;
                    if (IsSpawned) netLaoKengUnlocked.Value = unlocked;
                    break;
            }

            if (unlocked && broadcast)
            {
                if (IsSpawned)
                {
                    BroadcastZoneUnlockedClientRpc(zone);
                }
                else
                {
                    NotifyZoneUnlockedLocal(zone);
                }
            }
        }

        public void CaptureSaveData(out bool riverbed, out bool quarry, out bool laoKeng)
        {
            riverbed = RiverbedUnlocked;
            quarry = QuarryUnlocked;
            laoKeng = LaoKengUnlocked;
        }

        public void ServerRestoreState(bool riverbed, bool quarry, bool laoKeng)
        {
            if (IsSpawned && !IsServer) return;

            localRiverbedUnlocked = riverbed;
            localQuarryUnlocked = quarry;
            localLaoKengUnlocked = laoKeng;

            if (IsSpawned)
            {
                netRiverbedUnlocked.Value = riverbed;
                netQuarryUnlocked.Value = quarry;
                netLaoKengUnlocked.Value = laoKeng;
            }

            ServerEvaluateUnlocks(suppressBroadcast: true);
        }

        [ClientRpc]
        private void BroadcastZoneUnlockedClientRpc(ValleyZoneId zone)
        {
            NotifyZoneUnlockedLocal(zone);
        }

        private void NotifyZoneUnlockedLocal(ValleyZoneId zone)
        {
            if (audioSource != null && gateUnlockSound != null)
            {
                audioSource.PlayOneShot(gateUnlockSound);
            }

            GameHUD.EnsureExists().ShowToast($"VALLEY UNLOCKED: {GetZoneDisplayName(zone)} is now open!", true, 5.0f);
            OnZoneUnlocked?.Invoke(zone);
        }
    }
}
