using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SeekingForJade.Workstations
{
    public enum BuffState : byte
    {
        Idle = 0,
        Loaded = 1,
        Buffing = 2,
        Complete = 3
    }

    [RequireComponent(typeof(NetworkObject))]
    public class BuffingWheelStation : NetworkBehaviour
    {
        [Header("Mount & Tool References")]
        [SerializeField] private Transform pieceMountPoint;
        [SerializeField] private Transform buffWheel;

        [Header("FX & Audio")]
        [SerializeField] private ParticleSystem sparkleFx;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip buffLoopSound;
        [SerializeField] private AudioClip completeSound;
        [SerializeField] private AudioClip clampSound;

        [Header("Tuning")]
        [SerializeField] private float wheelSpinSpeed = 1800f;

        private readonly NetworkVariable<BuffState> netState = new(
            BuffState.Idle,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netPolishProgress = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<NetworkObjectReference> netMountedRock = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private ProceduralRock mountedRock;
        private bool serverBuffHeld;
        private float lastSyncedRockPolish;

        private BuffState localState = BuffState.Idle;
        private float localProgress;

        public BuffState State => IsSpawned ? netState.Value : localState;
        public float PolishProgress => IsSpawned ? netPolishProgress.Value : localProgress;

        public bool HoldsRock(ProceduralRock rock)
        {
            if (rock == null || State == BuffState.Idle) return false;
            if (mountedRock == rock) return true;
            return IsSpawned && netMountedRock.Value.TryGet(out NetworkObject netObj) && netObj.gameObject == rock.gameObject;
        }

        private void Awake()
        {
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
            }
        }

        public override void OnNetworkSpawn()
        {
            netState.OnValueChanged += HandleStateChanged;
            if (!IsServer)
            {
                HandleStateChanged(BuffState.Idle, netState.Value);
                if (netMountedRock.Value.TryGet(out NetworkObject rockNet))
                {
                    rockNet.TryGetComponent(out mountedRock);
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            netState.OnValueChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(BuffState previousValue, BuffState newValue)
        {
            localState = newValue;
            if (newValue == BuffState.Buffing)
            {
                StartBuffFeedback();
            }
            else if (previousValue == BuffState.Buffing)
            {
                StopBuffFeedback();
            }

            if (newValue == BuffState.Idle)
            {
                mountedRock = null;
            }
        }

        private void Update()
        {
            BuffState activeState = State;

            if ((!IsSpawned || IsServer) && (activeState == BuffState.Loaded || activeState == BuffState.Buffing))
            {
                UpdateBuffingTick(Time.deltaTime);
            }

            if (activeState == BuffState.Buffing && buffWheel != null)
            {
                buffWheel.Rotate(Vector3.up, wheelSpinSpeed * Time.deltaTime, Space.Self);
            }
        }

        private void UpdateBuffingTick(float dt)
        {
            if (mountedRock == null)
            {
                if (IsSpawned && netMountedRock.Value.TryGet(out NetworkObject netObj))
                {
                    netObj.TryGetComponent(out mountedRock);
                }
                if (mountedRock == null)
                {
                    ResetToIdle();
                    return;
                }
            }

            if (serverBuffHeld)
            {
                float speedMult = WorkshopUpgradeStation.HasHydraulicClamps ? 1.25f : 1.0f;
                localProgress = Mathf.Min(1f, localProgress + dt * 0.36f * speedMult);

                if (localProgress - lastSyncedRockPolish >= 0.08f)
                {
                    lastSyncedRockPolish = localProgress;
                    mountedRock.ServerSetPolishLevel(localProgress);
                }

                if (IsSpawned)
                {
                    if (netState.Value != BuffState.Buffing) netState.Value = BuffState.Buffing;
                    netPolishProgress.Value = localProgress;
                }
                else if (localState != BuffState.Buffing)
                {
                    HandleStateChanged(localState, BuffState.Buffing);
                }

                if (localProgress >= 1f)
                {
                    FinishBuffing();
                }
            }
            else
            {
                if (IsSpawned)
                {
                    if (netState.Value == BuffState.Buffing) netState.Value = BuffState.Loaded;
                }
                else if (localState == BuffState.Buffing)
                {
                    HandleStateChanged(localState, BuffState.Loaded);
                }
            }
        }

        public bool ServerLoadRock(ProceduralRock rock)
        {
            if (IsSpawned && !IsServer) return false;
            if (State != BuffState.Idle || rock == null || rock.IsStationMounted) return false;
            if (!rock.HasExposedJade || rock.PolishLevel >= 0.99f) return false;

            mountedRock = rock;
            rock.ServerSetStationMounted(true);
            localProgress = rock.PolishLevel;
            lastSyncedRockPolish = localProgress;
            serverBuffHeld = false;

            if (rock.TryGetComponent<Collider>(out var col)) col.enabled = true;
            if (rock.TryGetComponent<NetworkTransform>(out var nt)) nt.enabled = true;
            if (rock.TryGetComponent<Rigidbody>(out var rb))
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }

            rock.transform.position = pieceMountPoint != null ? pieceMountPoint.position : transform.position + Vector3.up;
            rock.transform.rotation = pieceMountPoint != null ? pieceMountPoint.rotation : Quaternion.identity;

            if (IsSpawned)
            {
                netMountedRock.Value = rock.NetworkObject;
                netPolishProgress.Value = localProgress;
                netState.Value = BuffState.Loaded;
                PlayClampAudioClientRpc();
            }
            else
            {
                localState = BuffState.Loaded;
                if (audioSource != null && clampSound != null) audioSource.PlayOneShot(clampSound, 0.85f);
            }

            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void SetBuffingActiveServerRpc(bool active)
        {
            if (State != BuffState.Loaded && State != BuffState.Buffing)
            {
                serverBuffHeld = false;
                return;
            }
            serverBuffHeld = active;
        }

        public void SetBuffingActiveLocal(bool active)
        {
            if (IsSpawned)
            {
                SetBuffingActiveServerRpc(active);
            }
            else if (State == BuffState.Loaded || State == BuffState.Buffing)
            {
                serverBuffHeld = active;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCollectPolishedPieceServerRpc(RpcParams rpcParams = default)
        {
            ServerCollectPolishedPiece(rpcParams.Receive.SenderClientId, isNetworked: true);
        }

        public void CollectPolishedPieceLocal()
        {
            ServerCollectPolishedPiece(0, isNetworked: false);
        }

        private void ServerCollectPolishedPiece(ulong clientId, bool isNetworked)
        {
            if (mountedRock == null && isNetworked && netMountedRock.Value.TryGet(out NetworkObject netObj))
            {
                netObj.TryGetComponent(out mountedRock);
            }

            ProceduralRock releaseRock = mountedRock;
            if (releaseRock != null)
            {
                releaseRock.ServerSetPolishLevel(localProgress);
            }
            ResetToIdle();

            if (releaseRock == null) return;
            releaseRock.ServerSetStationMounted(false);

            if (isNetworked &&
                NetworkManager.Singleton != null &&
                NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) &&
                client.PlayerObject != null &&
                client.PlayerObject.TryGetComponent<PlayerInteraction>(out var player) &&
                !player.IsCarryingRock)
            {
                player.ServerGiveRockToPlayer(releaseRock.NetworkObject);
            }
            else
            {
                if (releaseRock.TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = false;
                if (releaseRock.TryGetComponent<Collider>(out var col)) col.enabled = true;
                if (releaseRock.TryGetComponent<NetworkTransform>(out var nt)) nt.enabled = true;
            }
        }

        private void FinishBuffing()
        {
            serverBuffHeld = false;
            localProgress = 1f;

            if (mountedRock != null)
            {
                mountedRock.ServerSetPolishLevel(1f);
                QuestManager.Instance?.ServerNotifyMirrorPolished();
            }

            if (IsSpawned)
            {
                netPolishProgress.Value = 1f;
                netState.Value = BuffState.Complete;
                PlayCompleteClientRpc();
            }
            else
            {
                HandleStateChanged(localState, BuffState.Complete);
                if (audioSource != null && completeSound != null) audioSource.PlayOneShot(completeSound);
            }
        }

        private void ResetToIdle()
        {
            serverBuffHeld = false;
            mountedRock = null;
            localProgress = 0f;
            lastSyncedRockPolish = 0f;
            localState = BuffState.Idle;

            if (IsSpawned && IsServer)
            {
                netMountedRock.Value = default;
                netPolishProgress.Value = 0f;
                netState.Value = BuffState.Idle;
            }
            else
            {
                StopBuffFeedback();
            }
        }

        private void StartBuffFeedback()
        {
            if (sparkleFx != null) sparkleFx.Play();
            if (audioSource != null && buffLoopSound != null)
            {
                audioSource.clip = buffLoopSound;
                audioSource.loop = true;
                audioSource.Play();
            }
        }

        private void StopBuffFeedback()
        {
            if (sparkleFx != null) sparkleFx.Stop();
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
                audioSource.loop = false;
            }
        }

        [ClientRpc]
        private void PlayClampAudioClientRpc()
        {
            if (audioSource != null && clampSound != null)
            {
                audioSource.PlayOneShot(clampSound, 0.85f);
            }
        }

        [ClientRpc]
        private void PlayCompleteClientRpc()
        {
            StopBuffFeedback();
            SeekingForJade.Core.TutorialManager.Instance?.NotifyRockPolished();
            if (audioSource != null && completeSound != null)
            {
                audioSource.PlayOneShot(completeSound);
            }
        }
    }
}
