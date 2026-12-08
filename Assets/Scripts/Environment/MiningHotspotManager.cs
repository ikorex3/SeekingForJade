using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Server-authoritative coordinator that rotates temporary Mining Hotspots
    /// (+35% Value Surge or +1 Rarity Tier Lucky Vein) across Quarry outcrops in each Valley Zone
    /// so players explore multiple extraction nodes rather than camping a single rock.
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
            public int RemainingHotspotExtractions;
            public float RotateTimer;
        }

        [Header("Rotation Cadence")]
        [SerializeField] private float hotspotDurationSeconds = 55f;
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
                    state = new ZoneHotspotState();
                    zoneStates[node.ZoneId] = state;
                    zoneKeys.Add(node.ZoneId);
                }

                state.Nodes.Add(node);
                node.ServerSetHotspot(MiningHotspotType.None);
            }

            for (int k = 0; k < zoneKeys.Count; k++)
            {
                RotateHotspotForZone(zoneStates[zoneKeys[k]]);
            }
        }

        private void Update()
        {
            if (IsSpawned && !IsServer) return;
            if (!initialized) EnsureCollectedAndSeeded();

            float dt = Time.deltaTime * SeekingForJade.Economy.TrophyShowcaseStation.GetRelicEventFrequencyMultiplier();
            for (int k = 0; k < zoneKeys.Count; k++)
            {
                ZoneHotspotState state = zoneStates[zoneKeys[k]];
                if (state.Nodes.Count <= 1) continue;

                state.RotateTimer -= dt;
                if (state.RotateTimer <= 0f)
                {
                    RotateHotspotForZone(state);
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
                RotateHotspotForZone(state);
            }
        }

        private void RotateHotspotForZone(ZoneHotspotState state)
        {
            if (state.Nodes.Count == 0) return;

            if (state.ActiveIndex >= 0 && state.ActiveIndex < state.Nodes.Count && state.Nodes[state.ActiveIndex] != null)
            {
                state.Nodes[state.ActiveIndex].ServerSetHotspot(MiningHotspotType.None);
            }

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

            bool hasPhoenixFan = SeekingForJade.Economy.TrophyShowcaseStation.HasMountedRelic(SeekingForJade.Jade.JadeDeityRelic.EmperorsPhoenixFan);
            state.ActiveIndex = nextIdx;
            state.RemainingHotspotExtractions = Mathf.Max(1, hotspotExtractionsPerRotation + (hasPhoenixFan ? 1 : 0));
            state.RotateTimer = Mathf.Max(15f, hotspotDurationSeconds);

            float luckyChance = hasPhoenixFan ? 0.60f : 0.45f;
            MiningHotspotType bonusType = Random.value < luckyChance
                ? MiningHotspotType.LuckyVein
                : MiningHotspotType.ValueSurge;

            state.Nodes[nextIdx]?.ServerSetHotspot(bonusType);
        }
    }
}
