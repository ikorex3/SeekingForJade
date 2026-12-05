using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace SeekingForJade.Workstations
{
    public enum LatheState : byte
    {
        Idle = 0,
        Loaded = 1,
        Carving = 2,
        Complete = 3
    }

    public enum LatheRecipe : byte
    {
        Pendant = 0,
        Bangle = 1
    }

    [RequireComponent(typeof(NetworkObject))]
    public class CarvingLatheStation : NetworkBehaviour
    {
        [Header("Mount & Tool References")]
        [SerializeField] private Transform chuckMountPoint;
        [SerializeField] private Transform spindleRotor;
        [SerializeField] private Transform chiselTool;

        [Header("FX & Audio")]
        [SerializeField] private ParticleSystem carvingDustFx;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip chiselHitSound;
        [SerializeField] private AudioClip completeSound;
        [SerializeField] private AudioClip clampSound;

        [Header("Tuning")]
        [SerializeField] private float spindleSpinSpeed = 900f;

        private readonly NetworkVariable<LatheState> netState = new(
            LatheState.Idle,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<LatheRecipe> netRecipe = new(
            LatheRecipe.Bangle,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<int> netPassesCompleted = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<int> netTotalPasses = new(
            4,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netAverageQuality = new(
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
        private Vector3 initialChiselLocalPos;
        private float qualitySum;

        private LatheState localState = LatheState.Idle;
        private LatheRecipe localRecipe = LatheRecipe.Bangle;
        private int localPassesCompleted;
        private int localTotalPasses = 4;
        private float localAverageQuality;

        public LatheState State => IsSpawned ? netState.Value : localState;
        public LatheRecipe Recipe => IsSpawned ? netRecipe.Value : localRecipe;
        public int PassesCompleted => IsSpawned ? netPassesCompleted.Value : localPassesCompleted;
        public int TotalPasses => IsSpawned ? netTotalPasses.Value : localTotalPasses;
        public float AverageQuality => IsSpawned ? netAverageQuality.Value : localAverageQuality;

        private void Awake()
        {
            if (chiselTool != null)
            {
                initialChiselLocalPos = chiselTool.localPosition;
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
                localState = netState.Value;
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

        private void HandleStateChanged(LatheState previousValue, LatheState newValue)
        {
            localState = newValue;
            if (newValue == LatheState.Idle)
            {
                mountedRock = null;
            }
        }

        private void Update()
        {
            LatheState activeState = State;

            if (activeState == LatheState.Loaded || activeState == LatheState.Carving)
            {
                if (spindleRotor != null)
                {
                    spindleRotor.Rotate(Vector3.right, spindleSpinSpeed * Time.deltaTime, Space.Self);
                }

                if (mountedRock != null && chuckMountPoint != null)
                {
                    mountedRock.transform.Rotate(Vector3.right, spindleSpinSpeed * 0.5f * Time.deltaTime, Space.World);
                }

                if (chiselTool != null)
                {
                    float offset = (GetCurrentCursor01() - 0.5f) * 0.24f;
                    chiselTool.localPosition = initialChiselLocalPos + new Vector3(offset, 0f, 0f);
                }
            }
            else if (chiselTool != null)
            {
                chiselTool.localPosition = Vector3.Lerp(chiselTool.localPosition, initialChiselLocalPos, Time.deltaTime * 8f);
            }
        }

        public float GetCurrentCursor01()
        {
            float speed = Recipe == LatheRecipe.Bangle ? 1.55f : 1.15f;
            return Mathf.PingPong(Time.time * speed, 1f);
        }

        public void GetSweetZone(out float sweetMin, out float sweetMax)
        {
            if (Recipe == LatheRecipe.Bangle)
            {
                sweetMin = 0.39f;
                sweetMax = 0.61f;
            }
            else
            {
                sweetMin = 0.32f;
                sweetMax = 0.68f;
            }

            if (WorkshopUpgradeStation.HasHydraulicClamps)
            {
                sweetMin = Mathf.Max(0.05f, sweetMin - 0.06f);
                sweetMax = Mathf.Min(0.95f, sweetMax + 0.06f);
            }
        }

        public bool ServerLoadRock(ProceduralRock rock)
        {
            if (IsSpawned && !IsServer) return false;
            if (State != LatheState.Idle || rock == null) return false;
            if (rock.Form != CraftedForm.CutSlab && rock.Form != CraftedForm.CylindricalCore) return false;

            mountedRock = rock;
            localPassesCompleted = 0;
            localTotalPasses = Recipe == LatheRecipe.Bangle ? 4 : 3;
            localAverageQuality = 0f;
            qualitySum = 0f;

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

            rock.transform.position = chuckMountPoint != null ? chuckMountPoint.position : transform.position + Vector3.up;
            rock.transform.rotation = chuckMountPoint != null ? chuckMountPoint.rotation : Quaternion.identity;

            if (IsSpawned)
            {
                netMountedRock.Value = rock.NetworkObject;
                netPassesCompleted.Value = 0;
                netTotalPasses.Value = localTotalPasses;
                netAverageQuality.Value = 0f;
                netState.Value = LatheState.Loaded;
                PlayClampAudioClientRpc();
            }
            else
            {
                localState = LatheState.Loaded;
                if (audioSource != null && clampSound != null) audioSource.PlayOneShot(clampSound, 0.85f);
            }

            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void ToggleRecipeServerRpc()
        {
            ServerToggleRecipe();
        }

        public void ToggleRecipeLocal()
        {
            if (IsSpawned) ToggleRecipeServerRpc();
            else ServerToggleRecipe();
        }

        private void ServerToggleRecipe()
        {
            if (State != LatheState.Loaded || PassesCompleted > 0) return;

            LatheRecipe next = Recipe == LatheRecipe.Bangle ? LatheRecipe.Pendant : LatheRecipe.Bangle;
            localRecipe = next;
            localTotalPasses = next == LatheRecipe.Bangle ? 4 : 3;

            if (IsSpawned)
            {
                netRecipe.Value = next;
                netTotalPasses.Value = localTotalPasses;
                PlayClampAudioClientRpc();
            }
            else if (audioSource != null && clampSound != null)
            {
                audioSource.PlayOneShot(clampSound, 0.6f);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void SubmitChiselPassServerRpc(float cursorPos01, RpcParams rpcParams = default)
        {
            ServerSubmitChiselPass(cursorPos01, rpcParams.Receive.SenderClientId);
        }

        public void SubmitChiselPassLocal(float cursorPos01)
        {
            if (IsSpawned) SubmitChiselPassServerRpc(cursorPos01);
            else ServerSubmitChiselPass(cursorPos01, 0);
        }

        private void ServerSubmitChiselPass(float cursorPos01, ulong clientId)
        {
            if (State != LatheState.Loaded && State != LatheState.Carving) return;

            if (mountedRock == null && IsSpawned && netMountedRock.Value.TryGet(out NetworkObject netObj))
            {
                netObj.TryGetComponent(out mountedRock);
            }
            if (mountedRock == null)
            {
                ResetToIdle();
                return;
            }

            float pos = Mathf.Clamp01(cursorPos01);
            GetSweetZone(out float sweetMin, out float sweetMax);
            bool hitSweet = pos >= sweetMin && pos <= sweetMax;

            float passScore;
            if (hitSweet)
            {
                passScore = 1f;
            }
            else
            {
                float dist = pos < sweetMin ? sweetMin - pos : pos - sweetMax;
                passScore = Mathf.Clamp01(1f - dist * 2.2f);
            }

            qualitySum += passScore;
            localPassesCompleted++;
            localAverageQuality = Mathf.Clamp01(qualitySum / localPassesCompleted);

            if (IsSpawned)
            {
                netPassesCompleted.Value = localPassesCompleted;
                netAverageQuality.Value = localAverageQuality;
                if (netState.Value != LatheState.Carving) netState.Value = LatheState.Carving;
                PlayChiselPassClientRpc(hitSweet);
            }
            else
            {
                localState = LatheState.Carving;
                PlayChiselEffectsLocal(hitSweet);
            }

            if (localPassesCompleted >= localTotalPasses)
            {
                CraftedForm targetForm = Recipe == LatheRecipe.Bangle ? CraftedForm.CarvedBangle : CraftedForm.CarvedPendant;
                mountedRock.ServerApplyCarvedForm(targetForm, localAverageQuality);
                PlayerProgression.GetForClient(clientId)?.ServerRecordCraftedPiece();
                QuestManager.Instance?.ServerNotifyJewelryCarved();
                JadeCompendiumManager.Instance?.ServerRecordRockDiscovery(mountedRock, true);

                if (IsSpawned)
                {
                    netState.Value = LatheState.Complete;
                    PlayCompleteClientRpc();
                }
                else
                {
                    localState = LatheState.Complete;
                    if (audioSource != null && completeSound != null) audioSource.PlayOneShot(completeSound);
                }
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestCollectCarvedPieceServerRpc(RpcParams rpcParams = default)
        {
            ServerCollectCarvedPiece(rpcParams.Receive.SenderClientId, isNetworked: true);
        }

        public void CollectCarvedPieceLocal()
        {
            ServerCollectCarvedPiece(0, isNetworked: false);
        }

        private void ServerCollectCarvedPiece(ulong clientId, bool isNetworked)
        {
            if (mountedRock == null && isNetworked && netMountedRock.Value.TryGet(out NetworkObject netObj))
            {
                netObj.TryGetComponent(out mountedRock);
            }

            ProceduralRock releaseRock = mountedRock;
            ResetToIdle();

            if (releaseRock == null) return;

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

        private void ResetToIdle()
        {
            mountedRock = null;
            localPassesCompleted = 0;
            localAverageQuality = 0f;
            qualitySum = 0f;
            localState = LatheState.Idle;

            if (IsSpawned && IsServer)
            {
                netMountedRock.Value = default;
                netPassesCompleted.Value = 0;
                netAverageQuality.Value = 0f;
                netState.Value = LatheState.Idle;
            }
        }

        private void PlayChiselEffectsLocal(bool hitSweet)
        {
            if (carvingDustFx != null) carvingDustFx.Play();
            if (audioSource != null && chiselHitSound != null)
            {
                audioSource.pitch = hitSweet ? 1.08f : 0.86f;
                audioSource.PlayOneShot(chiselHitSound, 0.85f);
            }
        }

        [ClientRpc]
        private void PlayClampAudioClientRpc()
        {
            if (audioSource != null && clampSound != null)
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(clampSound, 0.85f);
            }
        }

        [ClientRpc]
        private void PlayChiselPassClientRpc(bool hitSweet)
        {
            PlayChiselEffectsLocal(hitSweet);
        }

        [ClientRpc]
        private void PlayCompleteClientRpc()
        {
            if (audioSource != null && completeSound != null)
            {
                audioSource.pitch = 1f;
                audioSource.PlayOneShot(completeSound);
            }
        }
    }
}
