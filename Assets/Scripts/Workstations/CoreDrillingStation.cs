using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SeekingForJade.Workstations
{
    public enum DrillState : byte
    {
        Idle = 0,
        Loaded = 1,
        Drilling = 2,
        Complete = 3
    }

    [RequireComponent(typeof(NetworkObject))]
    public class CoreDrillingStation : NetworkBehaviour
    {
        public const float SweetMin = 0.30f;
        public const float SweetMax = 0.75f;

        public static float EffectiveSweetMin => WorkshopUpgradeStation.HasHydraulicClamps ? Mathf.Max(0.05f, SweetMin - 0.06f) : SweetMin;
        public static float EffectiveSweetMax => WorkshopUpgradeStation.HasHydraulicClamps ? Mathf.Min(0.95f, SweetMax + 0.06f) : SweetMax;

        [Header("Mount & Tool References")]
        [SerializeField] private Transform slabMountPoint;
        [SerializeField] private Transform coreOutputPoint;
        [SerializeField] private Transform drillHead;
        [SerializeField] private Transform drillBit;

        [Header("FX & Audio")]
        [SerializeField] private ParticleSystem slurryFx;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip drillLoopSound;
        [SerializeField] private AudioClip completeSound;
        [SerializeField] private AudioClip clampSound;

        [Header("Tuning")]
        [SerializeField] private float headTravelDistance = 0.32f;
        [SerializeField] private float bitSpinSpeed = 1400f;

        private readonly NetworkVariable<DrillState> netState = new(
            DrillState.Idle,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netProgress = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netPressure = new(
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
        private Vector3 initialHeadLocalPos;
        private bool serverDrillHeld;
        private float qualitySamplesSum;
        private int qualitySamplesCount;

        public DrillState State => IsSpawned ? netState.Value : localState;
        public float Progress => IsSpawned ? netProgress.Value : localProgress;
        public float Pressure => IsSpawned ? netPressure.Value : localPressure;
        public float Quality => IsSpawned ? netQuality.Value : localQuality;

        public bool HoldsRock(ProceduralRock rock)
        {
            if (rock == null || State == DrillState.Idle) return false;
            if (mountedRock == rock) return true;
            return IsSpawned && netMountedRock.Value.TryGet(out NetworkObject netObj) && netObj.gameObject == rock.gameObject;
        }

        private DrillState localState = DrillState.Idle;
        private float localProgress;
        private float localPressure;
        private float localQuality = 0.75f;

        private void Awake()
        {
            if (drillHead != null)
            {
                initialHeadLocalPos = drillHead.localPosition;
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
                HandleStateChanged(DrillState.Idle, netState.Value);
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

        private void HandleStateChanged(DrillState previousValue, DrillState newValue)
        {
            localState = newValue;
            if (newValue == DrillState.Drilling)
            {
                StartDrillFeedback();
            }
            else if (previousValue == DrillState.Drilling)
            {
                StopDrillFeedback();
            }

            if (newValue == DrillState.Idle)
            {
                mountedRock = null;
            }
        }

        private void Update()
        {
            DrillState activeState = State;

            if ((!IsSpawned || IsServer) && (activeState == DrillState.Loaded || activeState == DrillState.Drilling))
            {
                UpdateDrillingTick(Time.deltaTime);
            }

            if (activeState == DrillState.Drilling && drillBit != null)
            {
                drillBit.Rotate(Vector3.up, bitSpinSpeed * Time.deltaTime, Space.Self);
            }

            if (drillHead != null)
            {
                float progressOffset = (activeState == DrillState.Drilling || activeState == DrillState.Loaded)
                    ? Progress * headTravelDistance
                    : 0f;
                Vector3 targetPos = initialHeadLocalPos + Vector3.down * progressOffset;
                drillHead.localPosition = Vector3.Lerp(drillHead.localPosition, targetPos, Time.deltaTime * 10f);
            }
        }

        private void UpdateDrillingTick(float dt)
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

            if (serverDrillHeld)
            {
                bool hydraulic = WorkshopUpgradeStation.HasHydraulicClamps;
                float speedMult = hydraulic ? 1.25f : 1.0f;
                float sMin = EffectiveSweetMin;
                float sMax = EffectiveSweetMax;

                localProgress = Mathf.Min(1f, localProgress + dt * 0.28f * speedMult);
                localPressure = Mathf.Clamp01(localPressure + dt * 0.42f);

                float sampleScore;
                if (localPressure >= sMin && localPressure <= sMax)
                {
                    sampleScore = 1f;
                }
                else if (localPressure > 0.85f)
                {
                    sampleScore = Mathf.Lerp(0.45f, 0.15f, Mathf.InverseLerp(0.85f, 1f, localPressure));
                }
                else
                {
                    sampleScore = Mathf.Lerp(0.55f, 0.90f, Mathf.InverseLerp(0f, sMin, localPressure));
                }

                qualitySamplesSum += sampleScore;
                qualitySamplesCount++;
                localQuality = Mathf.Clamp01(qualitySamplesSum / Mathf.Max(1, qualitySamplesCount));

                if (IsSpawned)
                {
                    if (netState.Value != DrillState.Drilling) netState.Value = DrillState.Drilling;
                    netProgress.Value = localProgress;
                    netPressure.Value = localPressure;
                    netQuality.Value = localQuality;
                }
                else if (localState != DrillState.Drilling)
                {
                    HandleStateChanged(localState, DrillState.Drilling);
                }

                if (localProgress >= 1f)
                {
                    FinishCoreDrilling();
                }
            }
            else
            {
                localPressure = Mathf.Max(0f, localPressure - dt * 0.48f);
                if (IsSpawned)
                {
                    if (netState.Value == DrillState.Drilling) netState.Value = DrillState.Loaded;
                    netPressure.Value = localPressure;
                }
                else if (localState == DrillState.Drilling)
                {
                    HandleStateChanged(localState, DrillState.Loaded);
                }
            }
        }

        public bool ServerLoadRock(ProceduralRock rock)
        {
            if (IsSpawned && !IsServer) return false;
            if (State != DrillState.Idle || rock == null || rock.IsStationMounted) return false;
            if (!rock.IsSliced || rock.HasCoreDrilled || rock.Form != CraftedForm.CutSlab) return false;

            mountedRock = rock;
            rock.ServerSetStationMounted(true);
            localProgress = 0f;
            localPressure = 0f;
            localQuality = 0.75f;
            qualitySamplesSum = 0f;
            qualitySamplesCount = 0;
            serverDrillHeld = false;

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

            rock.transform.position = slabMountPoint != null ? slabMountPoint.position : transform.position + Vector3.up;
            rock.transform.rotation = slabMountPoint != null ? slabMountPoint.rotation : Quaternion.identity;

            if (IsSpawned)
            {
                netMountedRock.Value = rock.NetworkObject;
                netProgress.Value = 0f;
                netPressure.Value = 0f;
                netQuality.Value = 0.75f;
                netState.Value = DrillState.Loaded;
                PlayClampAudioClientRpc();
            }
            else
            {
                localState = DrillState.Loaded;
                if (audioSource != null && clampSound != null) audioSource.PlayOneShot(clampSound, 0.85f);
            }

            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void SetDrillingActiveServerRpc(bool active)
        {
            if (State != DrillState.Loaded && State != DrillState.Drilling)
            {
                serverDrillHeld = false;
                return;
            }
            serverDrillHeld = active;
        }

        public void SetDrillingActiveLocal(bool active)
        {
            if (IsSpawned)
            {
                SetDrillingActiveServerRpc(active);
            }
            else if (State == DrillState.Loaded || State == DrillState.Drilling)
            {
                serverDrillHeld = active;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestEjectOrResetServerRpc(RpcParams rpcParams = default)
        {
            ServerEjectOrReset(rpcParams.Receive.SenderClientId, isNetworked: true);
        }

        public void EjectOrResetLocal()
        {
            ServerEjectOrReset(0, isNetworked: false);
        }

        private void ServerEjectOrReset(ulong clientId, bool isNetworked)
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

        private void FinishCoreDrilling()
        {
            serverDrillHeld = false;

            if (mountedRock != null)
            {
                Vector3 coreSpawnPos = coreOutputPoint != null
                    ? coreOutputPoint.position
                    : transform.TransformPoint(new Vector3(0.45f, 1.15f, 0f));

                GameObject coreObj = ProceduralRockGenerator.CreateRockGameObject(
                    mountedRock.Data,
                    mountedRock.Seed + 31,
                    coreSpawnPos
                );

                if (coreObj != null && coreObj.TryGetComponent<ProceduralRock>(out var coreRock))
                {
                    coreRock.ServerInitializeCraftedPiece(
                        mountedRock,
                        CraftedForm.CylindricalCore,
                        mountedRock.WeightKg * 0.45f,
                        localQuality
                    );
                    JadeCompendiumManager.Instance?.ServerRecordRockDiscovery(coreRock, true);
                }

                // Mark original slab drilled and release it to the left tray
                mountedRock.ServerMarkCoreDrilled();
                mountedRock.ServerSetStationMounted(false);
                mountedRock.transform.position = transform.TransformPoint(new Vector3(-0.42f, 1.12f, 0f));
                if (mountedRock.TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = false;
                if (mountedRock.TryGetComponent<Collider>(out var col)) col.enabled = true;
                if (mountedRock.TryGetComponent<NetworkTransform>(out var nt)) nt.enabled = true;
                mountedRock = null;
                QuestManager.Instance?.ServerNotifyCoreDrilled();
            }

            if (IsSpawned)
            {
                netMountedRock.Value = default;
                netState.Value = DrillState.Complete;
                PlayCompleteClientRpc();
            }
            else
            {
                HandleStateChanged(localState, DrillState.Complete);
                if (audioSource != null && completeSound != null) audioSource.PlayOneShot(completeSound);
            }
        }

        private void ResetToIdle()
        {
            serverDrillHeld = false;
            mountedRock = null;
            localProgress = 0f;
            localPressure = 0f;
            localState = DrillState.Idle;

            if (IsSpawned && IsServer)
            {
                netMountedRock.Value = default;
                netProgress.Value = 0f;
                netPressure.Value = 0f;
                netState.Value = DrillState.Idle;
            }
            else
            {
                StopDrillFeedback();
            }
        }

        private void StartDrillFeedback()
        {
            if (slurryFx != null) slurryFx.Play();
            if (audioSource != null && drillLoopSound != null)
            {
                audioSource.clip = drillLoopSound;
                audioSource.loop = true;
                audioSource.Play();
            }
        }

        private void StopDrillFeedback()
        {
            if (slurryFx != null) slurryFx.Stop();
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
            StopDrillFeedback();
            if (audioSource != null && completeSound != null)
            {
                audioSource.PlayOneShot(completeSound);
            }
        }
    }
}
