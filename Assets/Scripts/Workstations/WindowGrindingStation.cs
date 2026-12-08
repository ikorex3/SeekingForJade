using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SeekingForJade.Workstations
{
    public enum GrinderState : byte
    {
        Idle = 0,
        Loaded = 1,
        Grinding = 2,
        Complete = 3
    }

    [RequireComponent(typeof(NetworkObject))]
    public class WindowGrindingStation : NetworkBehaviour
    {
        public const float SweetMin = 0.32f;
        public const float SweetMax = 0.76f;

        public static float EffectiveSweetMin => WorkshopUpgradeStation.HasHydraulicClamps ? Mathf.Max(0.05f, SweetMin - 0.06f) : SweetMin;
        public static float EffectiveSweetMax => WorkshopUpgradeStation.HasHydraulicClamps ? Mathf.Min(0.95f, SweetMax + 0.06f) : SweetMax;

        [Header("Mount & Tool References")]
        [SerializeField] private Transform rockMountPoint;
        [SerializeField] private Transform grinderArm;
        [SerializeField] private Transform burrTip;

        [Header("FX & Audio")]
        [SerializeField] private ParticleSystem grindingSparkFx;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip grindLoopSound;
        [SerializeField] private AudioClip completeSound;
        [SerializeField] private AudioClip clampSound;

        [Header("Tuning")]
        [SerializeField] private float armTravelDistance = 0.22f;
        [SerializeField] private float burrSpinSpeed = 1600f;

        private readonly NetworkVariable<GrinderState> netState = new(
            GrinderState.Idle,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netProgress = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netHeat = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netQuality = new(
            0.75f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<NetworkObjectReference> netMountedRock = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private ProceduralRock mountedRock;
        private Vector3 initialArmLocalPos;
        private bool serverGrindHeld;
        private float qualitySamplesSum;
        private int qualitySamplesCount;

        public GrinderState State => IsSpawned ? netState.Value : localState;
        public float Progress => IsSpawned ? netProgress.Value : localProgress;
        public float Heat => IsSpawned ? netHeat.Value : localHeat;
        public float Quality => IsSpawned ? netQuality.Value : localQuality;

        public bool HoldsRock(ProceduralRock rock)
        {
            if (rock == null || State == GrinderState.Idle) return false;
            if (mountedRock == rock) return true;
            return IsSpawned && netMountedRock.Value.TryGet(out NetworkObject netObj) && netObj.gameObject == rock.gameObject;
        }

        // Offline fallback state
        private GrinderState localState = GrinderState.Idle;
        private float localProgress;
        private float localHeat;
        private float localQuality = 0.75f;

        private void Awake()
        {
            if (grinderArm != null)
            {
                initialArmLocalPos = grinderArm.localPosition;
            }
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
                HandleStateChanged(GrinderState.Idle, netState.Value);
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

        private void HandleStateChanged(GrinderState previousValue, GrinderState newValue)
        {
            localState = newValue;
            if (newValue == GrinderState.Grinding)
            {
                StartGrindingFeedback();
            }
            else if (previousValue == GrinderState.Grinding)
            {
                StopGrindingFeedback();
            }

            if (newValue == GrinderState.Idle)
            {
                mountedRock = null;
            }
        }

        private void Update()
        {
            GrinderState activeState = State;

            if ((!IsSpawned || IsServer) && (activeState == GrinderState.Loaded || activeState == GrinderState.Grinding))
            {
                UpdateProcessingTick(Time.deltaTime);
            }

            if (activeState == GrinderState.Grinding && burrTip != null)
            {
                burrTip.Rotate(Vector3.up, burrSpinSpeed * Time.deltaTime, Space.Self);
            }

            if (grinderArm != null)
            {
                float targetOffset = activeState == GrinderState.Grinding ? armTravelDistance : 0f;
                Vector3 targetPos = initialArmLocalPos + Vector3.down * targetOffset;
                grinderArm.localPosition = Vector3.Lerp(grinderArm.localPosition, targetPos, Time.deltaTime * 10f);
            }
        }

        private void UpdateProcessingTick(float dt)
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

            if (serverGrindHeld)
            {
                bool hydraulic = WorkshopUpgradeStation.HasHydraulicClamps;
                float speedMult = hydraulic ? 1.25f : 1.0f;
                float sMin = EffectiveSweetMin;
                float sMax = EffectiveSweetMax;

                localProgress = Mathf.Min(1f, localProgress + dt * 0.32f * speedMult);
                localHeat = Mathf.Clamp01(localHeat + dt * 0.38f);

                float sampleScore;
                if (localHeat >= sMin && localHeat <= sMax)
                {
                    sampleScore = 1f;
                }
                else if (localHeat > 0.85f)
                {
                    sampleScore = Mathf.Lerp(0.45f, 0.1f, Mathf.InverseLerp(0.85f, 1f, localHeat));
                }
                else
                {
                    sampleScore = Mathf.Lerp(0.55f, 0.9f, Mathf.InverseLerp(0f, sMin, localHeat));
                }

                qualitySamplesSum += sampleScore;
                qualitySamplesCount++;
                localQuality = Mathf.Clamp01(qualitySamplesSum / Mathf.Max(1, qualitySamplesCount));

                if (IsSpawned)
                {
                    if (netState.Value != GrinderState.Grinding) netState.Value = GrinderState.Grinding;
                    netProgress.Value = localProgress;
                    netHeat.Value = localHeat;
                    netQuality.Value = localQuality;
                }
                else if (localState != GrinderState.Grinding)
                {
                    HandleStateChanged(localState, GrinderState.Grinding);
                }

                if (localProgress >= 1f)
                {
                    FinishWindowGrinding();
                }
            }
            else
            {
                localHeat = Mathf.Max(0f, localHeat - dt * 0.45f);
                if (IsSpawned)
                {
                    if (netState.Value == GrinderState.Grinding) netState.Value = GrinderState.Loaded;
                    netHeat.Value = localHeat;
                }
                else if (localState == GrinderState.Grinding)
                {
                    HandleStateChanged(localState, GrinderState.Loaded);
                }
            }
        }

        public bool ServerLoadRock(ProceduralRock rock)
        {
            if (IsSpawned && !IsServer) return false;
            if (State != GrinderState.Idle || rock == null || rock.IsStationMounted) return false;
            if (rock.IsSliced || rock.HasWindow || rock.Form != CraftedForm.RawBoulder) return false;

            mountedRock = rock;
            rock.ServerSetStationMounted(true);
            localProgress = 0f;
            localHeat = 0f;
            localQuality = 0.75f;
            qualitySamplesSum = 0f;
            qualitySamplesCount = 0;
            serverGrindHeld = false;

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

            rock.transform.position = rockMountPoint != null ? rockMountPoint.position : transform.position + Vector3.up;
            rock.transform.rotation = rockMountPoint != null ? rockMountPoint.rotation : Quaternion.identity;

            if (IsSpawned)
            {
                netMountedRock.Value = rock.NetworkObject;
                netProgress.Value = 0f;
                netHeat.Value = 0f;
                netQuality.Value = 0.75f;
                netState.Value = GrinderState.Loaded;
                PlayClampAudioClientRpc();
            }
            else
            {
                localState = GrinderState.Loaded;
                if (audioSource != null && clampSound != null) audioSource.PlayOneShot(clampSound, 0.85f);
            }

            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void SetGrindingActiveServerRpc(bool active)
        {
            if (State != GrinderState.Loaded && State != GrinderState.Grinding)
            {
                serverGrindHeld = false;
                return;
            }
            serverGrindHeld = active;
        }

        public void SetGrindingActiveLocal(bool active)
        {
            if (IsSpawned)
            {
                SetGrindingActiveServerRpc(active);
            }
            else if (State == GrinderState.Loaded || State == GrinderState.Grinding)
            {
                serverGrindHeld = active;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestEjectRockServerRpc(RpcParams rpcParams = default)
        {
            ServerEjectRock(rpcParams.Receive.SenderClientId, isNetworked: true);
        }

        public void EjectRockLocal()
        {
            ServerEjectRock(0, isNetworked: false);
        }

        private void ServerEjectRock(ulong clientId, bool isNetworked)
        {
            if (mountedRock == null && isNetworked && netMountedRock.Value.TryGet(out NetworkObject netObj))
            {
                netObj.TryGetComponent(out mountedRock);
            }

            ProceduralRock releaseRock = mountedRock;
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

        private void FinishWindowGrinding()
        {
            serverGrindHeld = false;

            if (mountedRock != null)
            {
                mountedRock.ServerApplyWindow(localQuality);
                QuestManager.Instance?.ServerNotifyWindowGround();
                JadeCompendiumManager.Instance?.ServerRecordRockDiscovery(mountedRock, true);
            }

            if (IsSpawned)
            {
                netState.Value = GrinderState.Complete;
                PlayCompleteClientRpc();
            }
            else
            {
                HandleStateChanged(localState, GrinderState.Complete);
                if (audioSource != null && completeSound != null) audioSource.PlayOneShot(completeSound);
            }
        }

        private void ResetToIdle()
        {
            serverGrindHeld = false;
            mountedRock = null;
            localProgress = 0f;
            localHeat = 0f;
            localState = GrinderState.Idle;

            if (IsSpawned && IsServer)
            {
                netMountedRock.Value = default;
                netProgress.Value = 0f;
                netHeat.Value = 0f;
                netState.Value = GrinderState.Idle;
            }
            else
            {
                StopGrindingFeedback();
            }
        }

        private void StartGrindingFeedback()
        {
            if (grindingSparkFx != null) grindingSparkFx.Play();
            if (audioSource != null && grindLoopSound != null)
            {
                audioSource.clip = grindLoopSound;
                audioSource.loop = true;
                audioSource.Play();
            }
        }

        private void StopGrindingFeedback()
        {
            if (grindingSparkFx != null) grindingSparkFx.Stop();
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
            StopGrindingFeedback();
            if (audioSource != null && completeSound != null)
            {
                audioSource.PlayOneShot(completeSound);
            }
        }
    }
}
