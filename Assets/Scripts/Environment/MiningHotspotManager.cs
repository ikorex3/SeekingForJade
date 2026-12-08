using System.Collections.Generic;
using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Server-authoritative coordinator that spawns rarer, strictly timed, rarity-tiered
    /// Mining Hotspots (Common Glow, Rare Surge, Mythic Leyline) across Quarry outcrops
    /// every 2-4 minutes per unlocked zone for 45-75s active windows.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class MiningHotspotManager : NetworkBehaviour
    {
        public static MiningHotspotManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private class ZoneHotspotState
        {
            public readonly List<MiningPile> Nodes = new();
            public int ActiveIndex = -1;
            public HotspotTier ActiveTier = HotspotTier.None;
            public int RemainingHotspotExtractions;
            public float ActiveTimer;
            public float CooldownTimer;
            public float SyncTimer;
        }

        [Header("Tiered Hotspot Timing")]
        [SerializeField] private float minSpawnIntervalSeconds = 120f; // 2 min
        [SerializeField] private float maxSpawnIntervalSeconds = 240f; // 4 min
        [SerializeField] private float commonDurationSeconds = 70f;
        [SerializeField] private float rareDurationSeconds = 58f;
        [SerializeField] private float mythicDurationSeconds = 48f;
        [SerializeField] private int hotspotExtractionsPerRotation = 2;

        private readonly Dictionary<ValleyZoneId, ZoneHotspotState> zoneStates = new();
        private readonly List<ValleyZoneId> zoneKeys = new();
        private bool initialized;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
            {
                EnsureCollectedAndSeeded();
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                EnsureCollectedAndSeeded();
            }
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        private void EnsureCollectedAndSeeded()
        {
            if (initialized) return;
            initialized = true;

            zoneStates.Clear();
            zoneKeys.Clear();

            MiningPile[] allNodes = FindObjectsByType<MiningPile>();
            for (int i = 0; i < allNodes.Length; i++)
            {
                MiningPile node = allNodes[i];
                if (node == null) continue;

                if (!zoneStates.TryGetValue(node.ZoneId, out ZoneHotspotState state))
                {
                    state = new ZoneHotspotState
                    {
                        // Give StarterCourtyard a quick 30s initial warmup, deeper zones 75-150s
                        CooldownTimer = node.ZoneId == ValleyZoneId.StarterCourtyard
                            ? 30f
                            : Random.Range(75f, 150f)
                    };
                    zoneStates[node.ZoneId] = state;
                    zoneKeys.Add(node.ZoneId);
                }

                state.Nodes.Add(node);
                node.ServerSetTieredHotspot(HotspotTier.None, MiningHotspotType.None, 0f);
            }
        }

        private void Update()
        {
            if (IsSpawned && !IsServer) return;
            if (!initialized) EnsureCollectedAndSeeded();

            float dt = Time.deltaTime;
            float cooldownSpeedMult = TrophyShowcaseStation.GetRelicEventFrequencyMultiplier() *
                                      WorkshopUpgradeStation.GetCharmEventFrequencyMultiplier();

            for (int k = 0; k < zoneKeys.Count; k++)
            {
                ValleyZoneId zone = zoneKeys[k];
                ZoneHotspotState state = zoneStates[zone];
                if (state.Nodes.Count == 0) continue;

                if (ValleyZoneManager.Instance != null && !ValleyZoneManager.Instance.IsZoneUnlocked(zone))
                {
                    continue;
                }

                if (state.ActiveTier != HotspotTier.None && state.ActiveIndex >= 0 && state.ActiveIndex < state.Nodes.Count)
                {
                    state.ActiveTimer -= dt;
                    state.SyncTimer -= dt;

                    MiningPile activeNode = state.Nodes[state.ActiveIndex];
                    if (state.SyncTimer <= 0f)
                    {
                        state.SyncTimer = 0.5f;
                        activeNode?.ServerUpdateHotspotRemaining(state.ActiveTimer);
                    }

                    if (state.ActiveTimer <= 0f)
                    {
                        ExpireHotspotForZone(state);
                    }
                }
                else
                {
                    state.CooldownTimer -= dt * cooldownSpeedMult;
                    if (state.CooldownTimer <= 0f)
                    {
                        SpawnTieredHotspotForZone(zone, state);
                    }
                }
            }
        }

        public void ServerNotifyHotspotMined(MiningPile node)
        {
            if (IsSpawned && !IsServer) return;
            if (node == null || !initialized) return;

            if (!zoneStates.TryGetValue(node.ZoneId, out ZoneHotspotState state)) return;
            if (state.ActiveIndex < 0 || state.ActiveIndex >= state.Nodes.Count) return;
            if (state.Nodes[state.ActiveIndex] != node) return;

            state.RemainingHotspotExtractions--;
            if (state.RemainingHotspotExtractions <= 0)
            {
                ExpireHotspotForZone(state);
            }
        }

        public void ServerForceSpawnHotspot(ValleyZoneId zone, HotspotTier tier)
        {
            if (IsSpawned && !IsServer) return;
            if (!initialized) EnsureCollectedAndSeeded();
            if (!zoneStates.TryGetValue(zone, out ZoneHotspotState state) || state.Nodes.Count == 0) return;

            ExpireHotspotForZone(state);
            ActivateHotspotOnZone(zone, state, tier);
        }

        private void SpawnTieredHotspotForZone(ValleyZoneId zone, ZoneHotspotState state)
        {
            bool hasPhoenixFan = TrophyShowcaseStation.HasMountedRelic(JadeDeityRelic.EmperorsPhoenixFan);
            float roll = Random.value;

            float mythicCut = zone >= ValleyZoneId.HighlandMountainQuarry ? 0.20f : 0.12f;
            float rareCut = (zone >= ValleyZoneId.HighlandMountainQuarry ? 0.40f : 0.33f) + mythicCut;
            if (hasPhoenixFan)
            {
                mythicCut += 0.06f;
                rareCut += 0.12f;
            }

            HotspotTier tier = roll < mythicCut
                ? HotspotTier.MythicLeyline
                : (roll < rareCut ? HotspotTier.RareSurge : HotspotTier.CommonGlow);

            ActivateHotspotOnZone(zone, state, tier);
        }

        private void ActivateHotspotOnZone(ValleyZoneId zone, ZoneHotspotState state, HotspotTier tier)
        {
            if (state.Nodes.Count == 0) return;

            int nextIdx = 0;
            if (state.Nodes.Count > 1)
            {
                int attempts = 0;
                do
                {
                    nextIdx = Random.Range(0, state.Nodes.Count);
                    attempts++;
                } while (nextIdx == state.ActiveIndex && attempts < 8);
            }

            bool hasPhoenixFan = TrophyShowcaseStation.HasMountedRelic(JadeDeityRelic.EmperorsPhoenixFan);
            float duration = tier switch
            {
                HotspotTier.MythicLeyline => mythicDurationSeconds,
                HotspotTier.RareSurge => rareDurationSeconds,
                _ => commonDurationSeconds
            };
            MiningHotspotType legacyType = tier == HotspotTier.CommonGlow
                ? MiningHotspotType.ValueSurge
                : MiningHotspotType.LuckyVein;

            state.ActiveIndex = nextIdx;
            state.ActiveTier = tier;
            state.ActiveTimer = duration;
            state.SyncTimer = 0.5f;
            state.RemainingHotspotExtractions = Mathf.Max(1, hotspotExtractionsPerRotation + (hasPhoenixFan ? 1 : 0));

            MiningPile chosen = state.Nodes[nextIdx];
            chosen?.ServerSetTieredHotspot(tier, legacyType, duration);

            if (tier != HotspotTier.CommonGlow && chosen != null)
            {
                string tierName = tier == HotspotTier.MythicLeyline ? "MYTHIC LEYLINE" : "RARE SURGE";
                string msg = $"{tierName} ignited at {chosen.NodeDisplayName} ({ValleyZoneManager.GetZoneDisplayName(zone)}) for {Mathf.RoundToInt(duration)}s!";
                if (IsSpawned) BroadcastHotspotAlertClientRpc(msg);
                else GameHUD.EnsureExists().ShowToast(msg, true, 4.2f);
            }
        }

        private void ExpireHotspotForZone(ZoneHotspotState state)
        {
            if (state.ActiveIndex >= 0 && state.ActiveIndex < state.Nodes.Count && state.Nodes[state.ActiveIndex] != null)
            {
                state.Nodes[state.ActiveIndex].ServerSetTieredHotspot(HotspotTier.None, MiningHotspotType.None, 0f);
            }

            state.ActiveTier = HotspotTier.None;
            state.ActiveTimer = 0f;
            state.RemainingHotspotExtractions = 0;
            state.CooldownTimer = Random.Range(minSpawnIntervalSeconds, maxSpawnIntervalSeconds);
        }

        [ClientRpc]
        private void BroadcastHotspotAlertClientRpc(string message)
        {
            GameHUD.EnsureExists().ShowToast(message, true, 4.2f);
        }
    }
}
