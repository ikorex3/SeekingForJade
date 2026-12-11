using System;
using System.Collections;
using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.Slicing;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SeekingForJade.Workstations
{
    public enum SawState
    {
        Idle,
        RockLoaded,
        Cutting,
        CutComplete
    }

    [RequireComponent(typeof(NetworkObject))]
    public class CuttingSawStation : NetworkBehaviour
    {
        [Header("Mount Points & References")]
        [SerializeField] private Transform rockClampPoint;
        [SerializeField] private Transform sawArm;
        [SerializeField] private Transform sawBlade;
        [SerializeField] private Material jadeCapMaterial;

        [Header("Cutting Animation Settings")]
        [SerializeField] private float sawBladeSpinSpeed = 1200f;
        [SerializeField] private float cutDuration = 2.5f;
        [SerializeField] private float sawTravelDistance = 0.8f;
        [SerializeField] private Vector3 cutPlaneNormal = Vector3.right; // Slices along X plane

        [Header("Feedback & FX")]
        [SerializeField] private ParticleSystem waterDustFx;
        [SerializeField] private LineRenderer laserGuideLine;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip sawMotorSound;
        [SerializeField] private AudioClip sawCutSound;
        [SerializeField] private AudioClip sliceSuccessSound;
        [SerializeField] private AudioClip clampSound;

        [Header("Current State")]
        [SerializeField] private SawState state = SawState.Idle;
        [SerializeField] private ProceduralRock clampedRock;
        [SerializeField] private float cutProgress = 0f;

        private readonly NetworkVariable<SawState> netState = new(
            SawState.Idle,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<float> netArmProgress = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<NetworkObjectReference> netClampedRock = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private Vector3 initialSawArmPos;

        public SawState State => IsSpawned ? netState.Value : state;
        public ProceduralRock ClampedRock => clampedRock;

        public bool HoldsRock(ProceduralRock rock)
        {
            if (rock == null || State == SawState.Idle) return false;
            if (clampedRock == rock) return true;
            return IsSpawned && netClampedRock.Value.TryGet(out NetworkObject netObj) && netObj.gameObject == rock.gameObject;
        }

        public event Action<ProceduralRock> OnRockLoaded;
        public event Action<GameObject, GameObject> OnRockSliced;

        private void Awake()
        {
            if (sawArm != null)
            {
                initialSawArmPos = sawArm.localPosition;
            }

            if (laserGuideLine == null)
            {
                Transform laserTf = transform.Find("LaserGuideBeam");
                if (laserTf != null)
                {
                    laserTf.TryGetComponent(out laserGuideLine);
                }
            }

            if (laserGuideLine != null)
            {
                laserGuideLine.enabled = false;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (audioSource != null)
            {
                audioSource.spatialBlend = 1.0f;
                audioSource.playOnAwake = false;
            }
        }

        public override void OnNetworkSpawn()
        {
            netState.OnValueChanged += HandleSawStateChanged;
            netArmProgress.OnValueChanged += HandleArmProgressChanged;

            if (IsServer)
            {
                netState.Value = state;
                netArmProgress.Value = cutProgress;
            }
            else
            {
                HandleSawStateChanged(SawState.Idle, netState.Value);
                ApplyArmProgress(netArmProgress.Value);
                if (netClampedRock.Value.TryGet(out NetworkObject rockNetObj))
                {
                    rockNetObj.TryGetComponent(out clampedRock);
                }
            }
        }

        public override void OnNetworkDespawn()
        {
            netState.OnValueChanged -= HandleSawStateChanged;
            netArmProgress.OnValueChanged -= HandleArmProgressChanged;
        }

        private void HandleSawStateChanged(SawState previousValue, SawState newValue)
        {
            state = newValue;

            if (newValue == SawState.Cutting)
            {
                StartCuttingFeedback();
            }
            else if (previousValue == SawState.Cutting)
            {
                StopCuttingFeedback();
            }

            if (newValue == SawState.CutComplete)
            {
                SeekingForJade.Core.TutorialManager.Instance?.NotifyRockSliced();
            }

            if (newValue == SawState.Idle)
            {
                clampedRock = null;
            }
        }

        private void HandleArmProgressChanged(float previousValue, float newValue)
        {
            cutProgress = newValue;
            ApplyArmProgress(newValue);
        }

        private void Update()
        {
            SawState activeState = State;

            if (laserGuideLine != null)
            {
                bool showLaser = WorkshopUpgradeStation.HasLaserWireSaw &&
                                 (activeState == SawState.RockLoaded || activeState == SawState.Cutting);
                if (laserGuideLine.enabled != showLaser)
                {
                    laserGuideLine.enabled = showLaser;
                }
            }

            // Spin blade while cutting (local Y is cylinder axle)
            if (activeState == SawState.Cutting && sawBlade != null)
            {
                sawBlade.Rotate(Vector3.up, sawBladeSpinSpeed * Time.deltaTime, Space.Self);
            }

            float activeProgress = IsSpawned ? netArmProgress.Value : cutProgress;
            ApplyArmProgress(activeProgress);
        }

        private void ApplyArmProgress(float progress)
        {
            if (sawArm == null) return;
            Vector3 startArmPos = initialSawArmPos;
            Vector3 targetArmPos = initialSawArmPos + Vector3.down * sawTravelDistance;
            sawArm.localPosition = Vector3.Lerp(startArmPos, targetArmPos, Mathf.Clamp01(progress));
        }

        public bool TryLoadRock(ProceduralRock rock)
        {
            return ServerLoadRock(rock);
        }

        public bool ServerLoadRock(ProceduralRock rock)
        {
            if (IsSpawned && !IsServer) return false;
            if (State != SawState.Idle || rock == null || rock.IsSliced || rock.IsStationMounted) return false;

            clampedRock = rock;
            state = SawState.RockLoaded;
            rock.ServerSetStationMounted(true);

            if (rock.TryGetComponent<Collider>(out var col))
            {
                col.enabled = true;
            }

            if (rock.TryGetComponent<NetworkTransform>(out var netTransform))
            {
                netTransform.enabled = true;
            }

            if (rock.TryGetComponent<Rigidbody>(out var rb))
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }

            rock.transform.position = rockClampPoint != null ? rockClampPoint.position : transform.position;
            rock.transform.rotation = rockClampPoint != null ? rockClampPoint.rotation : transform.rotation;

            if (IsSpawned)
            {
                if (rock.TryGetComponent<NetworkObject>(out var rockNetObj))
                {
                    netClampedRock.Value = rockNetObj;
                }
                netState.Value = SawState.RockLoaded;
                PlayClampAudioClientRpc();
            }
            else if (audioSource != null && clampSound != null)
            {
                audioSource.PlayOneShot(clampSound, 0.85f);
            }

            OnRockLoaded?.Invoke(rock);

            if (WorkshopUpgradeStation.HasHydraulicClamps)
            {
                StartCoroutine(ExecuteCutRoutine());
            }

            return true;
        }

        public void StartCut()
        {
            if (IsSpawned && !IsServer)
            {
                RequestStartCutServerRpc();
                return;
            }

            if (State != SawState.RockLoaded || clampedRock == null) return;
            StartCoroutine(ExecuteCutRoutine());
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestStartCutServerRpc()
        {
            if (State != SawState.RockLoaded) return;

            if (clampedRock == null && netClampedRock.Value.TryGet(out NetworkObject rockNetObj))
            {
                rockNetObj.TryGetComponent(out clampedRock);
            }

            if (clampedRock == null) return;
            StartCoroutine(ExecuteCutRoutine());
        }

        private IEnumerator ExecuteCutRoutine()
        {
            state = SawState.Cutting;
            cutProgress = 0f;

            if (IsSpawned)
            {
                netState.Value = SawState.Cutting;
                netArmProgress.Value = 0f;
            }
            else
            {
                StartCuttingFeedback();
            }

            float effectiveDuration = WorkshopUpgradeStation.HasLaserWireSaw ? 1.35f : cutDuration;
            while (cutProgress < 1f)
            {
                cutProgress = Mathf.Min(1f, cutProgress + Time.deltaTime / effectiveDuration);
                if (IsSpawned)
                {
                    netArmProgress.Value = cutProgress;
                }
                yield return null;
            }

            // Perform dynamic mesh slice at clamp center on server/host
            PerformSlice();

            // Retract saw arm
            float retractDuration = WorkshopUpgradeStation.HasHydraulicClamps ? 0.45f : 0.8f;
            float armPos = 1f;
            while (armPos > 0f)
            {
                armPos = Mathf.Max(0f, armPos - Time.deltaTime / retractDuration);
                cutProgress = armPos;
                if (IsSpawned)
                {
                    netArmProgress.Value = armPos;
                }
                yield return null;
            }

            state = SawState.CutComplete;
            if (IsSpawned)
            {
                netState.Value = SawState.CutComplete;
                PlaySliceSuccessClientRpc();
            }
            else
            {
                StopCuttingFeedback();
                if (audioSource != null && sliceSuccessSound != null)
                {
                    audioSource.PlayOneShot(sliceSuccessSound);
                }
            }
        }

        private void StartCuttingFeedback()
        {
            if (waterDustFx != null) waterDustFx.Play();
            if (audioSource != null)
            {
                AudioClip loopClip = sawCutSound != null ? sawCutSound : sawMotorSound;
                if (loopClip != null)
                {
                    audioSource.clip = loopClip;
                    audioSource.loop = true;
                    audioSource.Play();
                }
            }
        }

        private void StopCuttingFeedback()
        {
            if (waterDustFx != null) waterDustFx.Stop();
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop();
                audioSource.loop = false;
            }
        }

        private void PerformSlice()
        {
            if (clampedRock == null) return;

            GameObject rockObj = clampedRock.gameObject;
            Vector3 slicePoint = rockClampPoint != null ? rockClampPoint.position : rockObj.transform.position;
            Vector3 worldNormal = transform.TransformDirection(cutPlaneNormal).normalized;

            var sliceResult = MeshSlicer.Slice(rockObj, slicePoint, worldNormal, jadeCapMaterial);

            if (sliceResult.success)
            {
                GameObject pieceA = sliceResult.positiveSideObject;
                GameObject pieceB = sliceResult.negativeSideObject;

                float efficiency = WorkshopUpgradeStation.HasLaserWireSaw ? 1.15f : 1.0f;

                // Configure piece A
                if (pieceA.TryGetComponent<ProceduralRock>(out var rockA))
                {
                    rockA.SetSliceData(sliceResult.localPlanePoint, sliceResult.localPlaneNormal, true);
                    rockA.MarkAsSawCut(efficiency);
                    rockA.ServerSetStationMounted(false);
                }

                // Configure piece B
                if (!pieceB.TryGetComponent<ProceduralRock>(out var rockB))
                {
                    rockB = pieceB.AddComponent<ProceduralRock>();
                }
                rockB.CopyFromParent(clampedRock, clampedRock.WeightKg * 0.5f);
                rockB.SetSliceData(sliceResult.localPlanePoint, sliceResult.localPlaneNormal, false);
                rockB.MarkAsSawCut(efficiency);
                rockB.ServerSetStationMounted(false);

                // Ensure piece B is network-spawned when running under NGO server
                if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.IsServer)
                {
                    if (!pieceB.TryGetComponent<NetworkObject>(out var netObjB))
                    {
                        netObjB = pieceB.AddComponent<NetworkObject>();
                    }
                    if (!pieceB.TryGetComponent<NetworkTransform>(out var netTransformB))
                    {
                        netTransformB = pieceB.AddComponent<NetworkTransform>();
                        netTransformB.InLocalSpace = false;
                        netTransformB.Interpolate = true;
                    }
                    if (!netObjB.IsSpawned)
                    {
                        netObjB.Spawn();
                        rockB.PushLocalStateToNetwork();
                    }
                }

                // Unfreeze rigidbodies & ensure colliders + NetworkTransform active on both halves
                EnableSlicedPiecePhysics(pieceA);
                EnableSlicedPiecePhysics(pieceB);

                QuestManager.Instance?.ServerNotifySawCut();
                JadeCompendiumManager.Instance?.ServerRecordRockDiscovery(clampedRock, true);
                OnRockSliced?.Invoke(pieceA, pieceB);
            }
            else if (clampedRock != null)
            {
                clampedRock.ServerSetStationMounted(false);
            }

            clampedRock = null;
            if (IsSpawned && IsServer)
            {
                netClampedRock.Value = default;
            }
        }

        private static void EnableSlicedPiecePhysics(GameObject piece)
        {
            if (piece == null) return;
            if (piece.TryGetComponent<Collider>(out var col)) col.enabled = true;
            if (piece.TryGetComponent<NetworkTransform>(out var nt)) nt.enabled = true;
            if (piece.TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = false;
        }

        public void ResetStation()
        {
            if (IsSpawned && !IsServer)
            {
                RequestResetStationServerRpc();
                return;
            }

            ServerResetStation();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestResetStationServerRpc()
        {
            ServerResetStation();
        }

        private void ServerResetStation()
        {
            if (clampedRock != null)
            {
                clampedRock.ServerSetStationMounted(false);
            }
            state = SawState.Idle;
            clampedRock = null;
            cutProgress = 0f;

            if (IsSpawned && IsServer)
            {
                netClampedRock.Value = default;
                netArmProgress.Value = 0f;
                netState.Value = SawState.Idle;
            }

            if (sawArm != null) sawArm.localPosition = initialSawArmPos;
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
        private void PlaySliceSuccessClientRpc()
        {
            StopCuttingFeedback();
            if (audioSource != null && sliceSuccessSound != null)
            {
                audioSource.PlayOneShot(sliceSuccessSound);
            }
        }
    }
}
