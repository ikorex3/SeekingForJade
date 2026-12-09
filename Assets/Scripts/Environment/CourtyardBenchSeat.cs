using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Server-authoritative seating manager for the Courtyard Campfire benches (4 cozy seats).
    /// Handles proximity sit validation, synced occupant tracking, disconnect cleanup, and standing exit anchors.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class CourtyardBenchSeat : NetworkBehaviour
    {
        public const int SeatCount = 4;

        public static CourtyardBenchSeat Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Bench Seating Anchors")]
        [SerializeField] private Transform[] seatAnchors = new Transform[SeatCount];
        [SerializeField] private Transform[] standAnchors = new Transform[SeatCount];
        [SerializeField] private Collider leftBenchCollider;
        [SerializeField] private Collider rightBenchCollider;

        private readonly NetworkVariable<ulong> netSeat0 = new(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<ulong> netSeat1 = new(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<ulong> netSeat2 = new(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<ulong> netSeat3 = new(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly ulong[] localSeats = { ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, ulong.MaxValue };
        private bool disconnectHooked;

        private void Awake()
        {
            Instance = this;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                for (int i = 0; i < SeatCount; i++) SetSeatOccupant(i, ulong.MaxValue);
                if (!disconnectHooked && NetworkManager.Singleton != null)
                {
                    NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
                    disconnectHooked = true;
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            if (disconnectHooked && NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
                disconnectHooked = false;
            }
            if (Instance == this) Instance = null;
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (!IsServer) return;
            for (int i = 0; i < SeatCount; i++)
            {
                if (GetSeatOccupant(i) == clientId)
                {
                    SetSeatOccupant(i, ulong.MaxValue);
                }
            }
        }

        public bool IsSeatOccupied(int seatIndex)
        {
            return GetSeatOccupant(seatIndex) != ulong.MaxValue;
        }

        public ulong GetSeatOccupant(int seatIndex)
        {
            if (seatIndex < 0 || seatIndex >= SeatCount) return ulong.MaxValue;
            if (!IsSpawned) return localSeats[seatIndex];
            return seatIndex switch
            {
                0 => netSeat0.Value,
                1 => netSeat1.Value,
                2 => netSeat2.Value,
                _ => netSeat3.Value
            };
        }

        private void SetSeatOccupant(int seatIndex, ulong clientId)
        {
            if (seatIndex < 0 || seatIndex >= SeatCount) return;
            localSeats[seatIndex] = clientId;
            if (IsSpawned)
            {
                switch (seatIndex)
                {
                    case 0: netSeat0.Value = clientId; break;
                    case 1: netSeat1.Value = clientId; break;
                    case 2: netSeat2.Value = clientId; break;
                    case 3: netSeat3.Value = clientId; break;
                }
            }
        }

        public int GetSeatIndexForCollider(Collider hitCol, Vector3 hitPoint)
        {
            int startIdx = 0;
            int endIdx = SeatCount;
            if (hitCol != null)
            {
                if (hitCol == leftBenchCollider || hitCol.name.Contains("Bench_L"))
                {
                    startIdx = 0;
                    endIdx = 2;
                }
                else if (hitCol == rightBenchCollider || hitCol.name.Contains("Bench_R"))
                {
                    startIdx = 2;
                    endIdx = 4;
                }
            }

            int bestFree = -1;
            float bestDist = float.MaxValue;
            for (int i = startIdx; i < endIdx && i < seatAnchors.Length; i++)
            {
                if (IsSeatOccupied(i)) continue;
                Transform anchor = seatAnchors[i];
                float d = anchor != null ? Vector3.SqrMagnitude(anchor.position - hitPoint) : 0f;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestFree = i;
                }
            }

            if (bestFree >= 0) return bestFree;

            // Fallback to any free seat
            for (int i = 0; i < SeatCount; i++)
            {
                if (!IsSeatOccupied(i)) return i;
            }
            return -1;
        }

        public string GetPromptForCollider(Collider hitCol, Vector3 hitPoint)
        {
            int seat = GetSeatIndexForCollider(hitCol, hitPoint);
            if (seat < 0) return "Campfire Benches Full (4/4 Players Seated)";
            return "[E] Sit by the Campfire Hearth";
        }

        public void RequestSitLocal(int preferredSeat)
        {
            if (IsSpawned) RequestSitServerRpc(preferredSeat);
            else ServerTrySit(0, preferredSeat, isNetworked: false);
        }

        public void RequestStandLocal()
        {
            if (IsSpawned) RequestStandServerRpc();
            else ServerTryStand(0, isNetworked: false);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestSitServerRpc(int preferredSeat, RpcParams rpcParams = default)
        {
            ServerTrySit(rpcParams.Receive.SenderClientId, preferredSeat, isNetworked: true);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestStandServerRpc(RpcParams rpcParams = default)
        {
            ServerTryStand(rpcParams.Receive.SenderClientId, isNetworked: true);
        }

        private void ServerTrySit(ulong clientId, int preferredSeat, bool isNetworked)
        {
            if (IsSpawned && !IsServer) return;

            // Already seated? Vacate first
            for (int i = 0; i < SeatCount; i++)
            {
                if (GetSeatOccupant(i) == clientId) SetSeatOccupant(i, ulong.MaxValue);
            }

            int chosen = (preferredSeat >= 0 && preferredSeat < SeatCount && !IsSeatOccupied(preferredSeat))
                ? preferredSeat
                : -1;
            if (chosen < 0)
            {
                for (int i = 0; i < SeatCount; i++)
                {
                    if (!IsSeatOccupied(i)) { chosen = i; break; }
                }
            }

            if (chosen < 0)
            {
                if (!isNetworked) GameHUD.EnsureExists().ShowToast("All campfire bench seats are occupied!", false, 2.2f);
                return;
            }

            Transform playerTf = null;
            if (isNetworked && NetworkManager.Singleton != null &&
                NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
                client.PlayerObject != null)
            {
                playerTf = client.PlayerObject.transform;
            }
            else if (!isNetworked)
            {
                PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
                if (pm != null) playerTf = pm.transform;
            }

            Transform anchor = seatAnchors != null && chosen < seatAnchors.Length ? seatAnchors[chosen] : transform;
            Vector3 targetPos = anchor != null ? anchor.position : transform.position;
            Quaternion targetRot = anchor != null ? anchor.rotation : Quaternion.identity;

            if (playerTf != null && Vector3.Distance(playerTf.position, targetPos) > 5.2f)
            {
                return;
            }

            SetSeatOccupant(chosen, clientId);

            if (isNetworked)
            {
                NotifySeatAssignedClientRpc(clientId, true, chosen, targetPos, targetRot);
            }
            else
            {
                ApplySeatStateLocal(clientId, true, targetPos, targetRot);
            }
        }

        private void ServerTryStand(ulong clientId, bool isNetworked)
        {
            if (IsSpawned && !IsServer) return;

            int vacatedSeat = -1;
            for (int i = 0; i < SeatCount; i++)
            {
                if (GetSeatOccupant(i) == clientId)
                {
                    SetSeatOccupant(i, ulong.MaxValue);
                    vacatedSeat = i;
                }
            }

            if (vacatedSeat < 0) return;

            Transform standTf = (standAnchors != null && vacatedSeat < standAnchors.Length && standAnchors[vacatedSeat] != null)
                ? standAnchors[vacatedSeat]
                : transform;
            Vector3 standPos = standTf.position;

            if (isNetworked)
            {
                NotifySeatAssignedClientRpc(clientId, false, vacatedSeat, standPos, standTf.rotation);
            }
            else
            {
                ApplySeatStateLocal(clientId, false, standPos, standTf.rotation);
            }
        }

        [ClientRpc]
        private void NotifySeatAssignedClientRpc(ulong clientId, bool sitDown, int seatIndex, Vector3 pos, Quaternion rot)
        {
            ApplySeatStateLocal(clientId, sitDown, pos, rot);
        }

        private void ApplySeatStateLocal(ulong targetClientId, bool sitDown, Vector3 pos, Quaternion rot)
        {
            PlayerMovement[] players = FindObjectsByType<PlayerMovement>();
            for (int i = 0; i < players.Length; i++)
            {
                PlayerMovement pm = players[i];
                if (pm == null) continue;
                bool match = IsSpawned ? pm.OwnerClientId == targetClientId : true;
                if (!match) continue;

                if (sitDown) pm.EnterSeatedState(pos, rot, this);
                else pm.ExitSeatedState(pos);
                break;
            }
        }
    }
}
