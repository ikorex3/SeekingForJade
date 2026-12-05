using System.Collections.Generic;
using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using SeekingForJade.Slicing;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Co-op multi-boulder wooden handcart capable of hauling up to 5 jade boulders or slabs across the valley
    /// and carrying a shrunken (0.45x) teammate in the bed.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class BazaarHandcart : NetworkBehaviour
    {
        public const int MaxCapacity = 5;
        public const ulong NoClient = ulong.MaxValue;

        public static BazaarHandcart Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Scene Anchors")]
        [SerializeField] private Transform[] rockSlotAnchors = new Transform[MaxCapacity];
        [SerializeField] private Transform leftWheel;
        [SerializeField] private Transform rightWheel;
        [SerializeField] private Transform passengerSeatAnchor;
        [SerializeField] private Vector3 homePosition = new Vector3(-7.2f, 0f, -7.8f);
        [SerializeField] private float homeYaw = 42f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip loadSound;

        private readonly NetworkVariable<ulong> netPusherClientId = new(
            NoClient,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<ulong> netPassengerClientId = new(
            NoClient,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<RockNetworkState> netRock0 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<RockNetworkState> netRock1 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<RockNetworkState> netRock2 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<RockNetworkState> netRock3 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<RockNetworkState> netRock4 = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly RockNetworkState[] localRocks = new RockNetworkState[MaxCapacity];
        private readonly GameObject[] slotVisuals = new GameObject[MaxCapacity];
        private ulong localPusherId = NoClient;
        private ulong localPassengerId = NoClient;

        private Vector3 lastFramePos;
        private Material cachedJadeInternalMat;

        public ulong PusherClientId => IsSpawned ? netPusherClientId.Value : localPusherId;
        public ulong PassengerClientId => IsSpawned ? netPassengerClientId.Value : localPassengerId;

        public int RockCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < MaxCapacity; i++)
                {
                    if (GetRockState(i).IsInitialized) count++;
                }
                return count;
            }
        }

        public bool IsFull => RockCount >= MaxCapacity;
        public bool IsClientPushing(ulong clientId) => PusherClientId == clientId;
        public bool IsClientRiding(ulong clientId) => PassengerClientId == clientId;

        private void Awake()
        {
            if (Instance == null || Instance == this)
            {
                Instance = this;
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

            lastFramePos = transform.position;
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;

            netPusherClientId.OnValueChanged += HandlePusherChanged;
            netPassengerClientId.OnValueChanged += HandlePassengerChanged;
            netRock0.OnValueChanged += HandleRock0Changed;
            netRock1.OnValueChanged += HandleRock1Changed;
            netRock2.OnValueChanged += HandleRock2Changed;
            netRock3.OnValueChanged += HandleRock3Changed;
            netRock4.OnValueChanged += HandleRock4Changed;

            if (IsServer)
            {
                netPusherClientId.Value = localPusherId;
                netPassengerClientId.Value = localPassengerId;
                netRock0.Value = localRocks[0];
                netRock1.Value = localRocks[1];
                netRock2.Value = localRocks[2];
                netRock3.Value = localRocks[3];
                netRock4.Value = localRocks[4];
            }
            else
            {
                localPusherId = netPusherClientId.Value;
                localPassengerId = netPassengerClientId.Value;
                localRocks[0] = netRock0.Value;
                localRocks[1] = netRock1.Value;
                localRocks[2] = netRock2.Value;
                localRocks[3] = netRock3.Value;
                localRocks[4] = netRock4.Value;
            }

            RebuildAllSlotVisuals();
        }

        public override void OnNetworkDespawn()
        {
            netPusherClientId.OnValueChanged -= HandlePusherChanged;
            netPassengerClientId.OnValueChanged -= HandlePassengerChanged;
            netRock0.OnValueChanged -= HandleRock0Changed;
            netRock1.OnValueChanged -= HandleRock1Changed;
            netRock2.OnValueChanged -= HandleRock2Changed;
            netRock3.OnValueChanged -= HandleRock3Changed;
            netRock4.OnValueChanged -= HandleRock4Changed;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandlePusherChanged(ulong prev, ulong next) => localPusherId = next;
        private void HandlePassengerChanged(ulong prev, ulong next) => localPassengerId = next;
        private void HandleRock0Changed(RockNetworkState prev, RockNetworkState next) { localRocks[0] = next; RebuildSlotVisual(0); }
        private void HandleRock1Changed(RockNetworkState prev, RockNetworkState next) { localRocks[1] = next; RebuildSlotVisual(1); }
        private void HandleRock2Changed(RockNetworkState prev, RockNetworkState next) { localRocks[2] = next; RebuildSlotVisual(2); }
        private void HandleRock3Changed(RockNetworkState prev, RockNetworkState next) { localRocks[3] = next; RebuildSlotVisual(3); }
        private void HandleRock4Changed(RockNetworkState prev, RockNetworkState next) { localRocks[4] = next; RebuildSlotVisual(4); }

        private void Update()
        {
            bool isServerOrOffline = !IsSpawned || IsServer;
            if (isServerOrOffline)
            {
                UpdateServerPushFollow(Time.deltaTime);
            }

            UpdateWheelSpinVisuals();
            UpdateLocalPassengerRide();
        }

        private void UpdateServerPushFollow(float dt)
        {
            ulong pusherId = PusherClientId;
            if (pusherId == NoClient) return;

            Transform pusherTf = FindClientTransform(pusherId);
            if (pusherTf == null)
            {
                SetPusherInternal(NoClient);
                return;
            }

            if (pusherTf.TryGetComponent<PlayerInteraction>(out var pusherInt) && pusherInt.IsCarryingRock)
            {
                SetPusherInternal(NoClient);
                return;
            }

            if (Vector3.Distance(transform.position, pusherTf.position) > 6.5f)
            {
                SetPusherInternal(NoClient);
                return;
            }

            Vector3 flatForward = new Vector3(pusherTf.forward.x, 0f, pusherTf.forward.z);
            if (flatForward.sqrMagnitude < 0.001f) flatForward = transform.forward;
            flatForward.Normalize();

            Vector3 desiredPos = pusherTf.position + flatForward * 2.15f;
            desiredPos.y = SampleSupportHeight(desiredPos.x, desiredPos.z, pusherTf.position.y);

            transform.position = Vector3.Lerp(transform.position, desiredPos, dt * 9.0f);
            Quaternion targetRot = Quaternion.LookRotation(flatForward, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * 9.0f);
        }

        private void UpdateWheelSpinVisuals()
        {
            Vector3 currentPos = transform.position;
            Vector3 delta = currentPos - lastFramePos;
            lastFramePos = currentPos;

            float planarDist = new Vector2(delta.x, delta.z).magnitude;
            if (planarDist > 0.0005f)
            {
                float sign = Vector3.Dot(delta, transform.forward) >= 0f ? 1f : -1f;
                const float wheelRadius = 0.38f;
                float deg = sign * (planarDist / wheelRadius) * Mathf.Rad2Deg;
                if (leftWheel != null) leftWheel.Rotate(Vector3.right, deg, Space.Self);
                if (rightWheel != null) rightWheel.Rotate(Vector3.right, deg, Space.Self);
            }
        }

        private void UpdateLocalPassengerRide()
        {
            ulong localId = (IsSpawned && NetworkManager.Singleton != null) ? NetworkManager.Singleton.LocalClientId : 0;
            if (!IsClientRiding(localId)) return;

            PlayerToysController localToys = PlayerToysController.LocalInstance;
            if (localToys == null) return;

            CharacterController cc = localToys.GetComponent<CharacterController>();
            Vector3 seatPos = passengerSeatAnchor != null
                ? passengerSeatAnchor.position
                : transform.TransformPoint(new Vector3(0f, 0.56f, 0.08f));

            // Adjust Y so shrunk character feet rest neatly on cart bed floor
            Vector3 targetRootPos = seatPos + Vector3.up * 0.98f;
            if (cc != null) cc.enabled = false;
            localToys.transform.position = targetRootPos;
            if (cc != null) cc.enabled = true;

            Keyboard kb = Keyboard.current;
            if (kb != null && !GameMenuController.IsGameplayBlocked &&
                (kb.spaceKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame))
            {
                RequestToggleRideLocal();
            }
        }

        public string GetPromptText(PlayerInteraction player, PlayerToysController toys)
        {
            if (!CuriositiesShop.HasHandcart)
            {
                return $"Bazaar Handcart [LOCKED] — Unlock for ${CuriositiesShop.GetCost(CuriosityItemType.HandcartUnlock):N0} at Curiosities Stall!";
            }

            int count = RockCount;
            ulong localId = (IsSpawned && NetworkManager.Singleton != null) ? NetworkManager.Singleton.LocalClientId : 0;

            if (player != null && player.IsCarryingRock)
            {
                return IsFull
                    ? $"Bazaar Handcart ({count}/{MaxCapacity} FULL)"
                    : $"[E] Load Boulder onto Handcart ({count}/{MaxCapacity})";
            }

            string pushTag = IsClientPushing(localId) ? "[E] Release Handcart" : "[E] Push Handcart";
            string unloadTag = count > 0 ? $"  |  [R] Unload ({count}/{MaxCapacity})" : $"  |  Empty ({count}/{MaxCapacity})";

            if (toys != null && toys.IsShrunk && !IsClientPushing(localId))
            {
                string rideTag = IsClientRiding(localId) ? "  |  [B] Hop Out" : "  |  [B] Ride in Cart!";
                return pushTag + unloadTag + rideTag;
            }

            return pushTag + unloadTag;
        }

        public void LoadRockLocal(PlayerInteraction player)
        {
            if (!CuriositiesShop.HasHandcart || player == null) return;

            if (IsSpawned)
            {
                RequestLoadRockServerRpc();
            }
            else if (player.ServerConsumeCarriedRock(out ProceduralRock rock) && rock != null)
            {
                int slot = FindFirstEmptySlot();
                if (slot < 0)
                {
                    player.PickUpPurchasedOffline(rock);
                    return;
                }
                RockNetworkState state = rock.CaptureNetworkState();
                Destroy(rock.gameObject);
                SetSlotStateInternal(slot, state);
                PlayLoadSoundLocal();
            }
        }

        public void UnloadRockLocal(PlayerInteraction player)
        {
            if (!CuriositiesShop.HasHandcart || player == null) return;

            if (IsSpawned)
            {
                RequestUnloadRockServerRpc();
            }
            else
            {
                int slot = FindLastOccupiedSlot();
                if (slot < 0) return;

                RockNetworkState state = GetRockState(slot);
                SetSlotStateInternal(slot, default);
                SpawnUnloadedRock(state, player, isNetworked: false);
                PlayLoadSoundLocal();
            }
        }

        public void TogglePushLocal()
        {
            if (!CuriositiesShop.HasHandcart) return;

            if (IsSpawned)
            {
                RequestTogglePushServerRpc();
            }
            else
            {
                localPusherId = localPusherId == 0 ? NoClient : 0;
            }
        }

        public void RequestToggleRideLocal()
        {
            if (!CuriositiesShop.HasHandcart) return;

            if (IsSpawned)
            {
                RequestToggleRideServerRpc();
            }
            else
            {
                localPassengerId = localPassengerId == 0 ? NoClient : 0;
                if (localPassengerId == NoClient && PlayerToysController.LocalInstance != null)
                {
                    PlaceRiderSafelyNextToCart(PlayerToysController.LocalInstance.transform);
                }
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestLoadRockServerRpc(RpcParams rpcParams = default)
        {
            if (!CuriositiesShop.HasHandcart) return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            if (!TryGetClientInteraction(senderId, out var interaction)) return;
            if (Vector3.Distance(interaction.transform.position, transform.position) > 5.5f) return;

            int slot = FindFirstEmptySlot();
            if (slot < 0)
            {
                PlayerWallet.GetForClient(senderId)?.ServerNotifyToast($"Handcart is full ({MaxCapacity}/{MaxCapacity})!", false);
                return;
            }

            if (!interaction.ServerConsumeCarriedRock(out ProceduralRock rock) || rock == null) return;

            RockNetworkState state = rock.CaptureNetworkState();
            if (rock.TryGetComponent<NetworkObject>(out var netObj) && netObj.IsSpawned)
            {
                netObj.Despawn(true);
            }
            else
            {
                Destroy(rock.gameObject);
            }

            SetSlotStateInternal(slot, state);
            NotifyLoadAudioClientRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestUnloadRockServerRpc(RpcParams rpcParams = default)
        {
            if (!CuriositiesShop.HasHandcart) return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            if (!TryGetClientInteraction(senderId, out var interaction)) return;
            if (Vector3.Distance(interaction.transform.position, transform.position) > 5.5f) return;

            if (interaction.IsCarryingRock)
            {
                PlayerWallet.GetForClient(senderId)?.ServerNotifyToast("Hands full — drop or clamp your current rock first!", false);
                return;
            }

            int slot = FindLastOccupiedSlot();
            if (slot < 0)
            {
                PlayerWallet.GetForClient(senderId)?.ServerNotifyToast("Handcart is empty!", false);
                return;
            }

            RockNetworkState state = GetRockState(slot);
            SetSlotStateInternal(slot, default);
            SpawnUnloadedRock(state, interaction, isNetworked: true);
            NotifyLoadAudioClientRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestTogglePushServerRpc(RpcParams rpcParams = default)
        {
            if (!CuriositiesShop.HasHandcart) return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            if (!TryGetClientInteraction(senderId, out var interaction)) return;

            if (PusherClientId == senderId)
            {
                SetPusherInternal(NoClient);
                return;
            }

            if (PusherClientId != NoClient)
            {
                PlayerWallet.GetForClient(senderId)?.ServerNotifyToast("Another player is currently pushing the handcart!", false);
                return;
            }

            if (Vector3.Distance(interaction.transform.position, transform.position) > 5.5f) return;
            if (PassengerClientId == senderId) SetPassengerInternal(NoClient);

            SetPusherInternal(senderId);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestToggleRideServerRpc(RpcParams rpcParams = default)
        {
            if (!CuriositiesShop.HasHandcart) return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            if (!TryGetClientInteraction(senderId, out var interaction)) return;

            if (PassengerClientId == senderId)
            {
                SetPassengerInternal(NoClient);
                PlaceRiderSafelyNextToCart(interaction.transform);
                return;
            }

            if (interaction.TryGetComponent<PlayerToysController>(out var toys) && !toys.IsShrunk)
            {
                PlayerWallet.GetForClient(senderId)?.ServerNotifyToast("Only shrunken (0.45x) artisans fit inside the handcart!", false);
                return;
            }

            if (PassengerClientId != NoClient)
            {
                PlayerWallet.GetForClient(senderId)?.ServerNotifyToast("Someone is already riding in the handcart!", false);
                return;
            }

            if (Vector3.Distance(interaction.transform.position, transform.position) > 5.5f) return;
            if (PusherClientId == senderId) SetPusherInternal(NoClient);

            SetPassengerInternal(senderId);
        }

        public void ServerRecallToHome()
        {
            if (IsSpawned && !IsServer) return;

            SetPusherInternal(NoClient);
            SetPassengerInternal(NoClient);
            transform.position = homePosition;
            transform.rotation = Quaternion.Euler(0f, homeYaw, 0f);
        }

        public List<RockNetworkState> CaptureSaveRocks()
        {
            List<RockNetworkState> result = new List<RockNetworkState>(MaxCapacity);
            for (int i = 0; i < MaxCapacity; i++)
            {
                RockNetworkState s = GetRockState(i);
                if (s.IsInitialized) result.Add(s);
            }
            return result;
        }

        public void ServerRestoreRocks(List<RockNetworkState> savedRocks)
        {
            if (IsSpawned && !IsServer) return;

            for (int i = 0; i < MaxCapacity; i++)
            {
                RockNetworkState state = (savedRocks != null && i < savedRocks.Count) ? savedRocks[i] : default;
                SetSlotStateInternal(i, state);
            }
        }

        private void SpawnUnloadedRock(RockNetworkState state, PlayerInteraction recipient, bool isNetworked)
        {
            RockData data = ProceduralRockGenerator.GetRockDataByName(state.RockDataName.ToString());
            GameObject rockObj = ProceduralRockGenerator.CreateRockGameObject(data, state.RockSeed, transform.position + Vector3.up * 0.9f);
            if (rockObj == null || !rockObj.TryGetComponent<ProceduralRock>(out var rock)) return;

            rock.ApplyNetworkState(state);

            if (isNetworked && rockObj.TryGetComponent<NetworkObject>(out var netObj))
            {
                if (!netObj.IsSpawned)
                {
                    netObj.Spawn(true);
                }
                rock.PushLocalStateToNetwork();
                recipient.ServerGiveRockToPlayer(netObj);
            }
            else
            {
                recipient.PickUpPurchasedOffline(rock);
            }
        }

        public RockNetworkState GetRockState(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= MaxCapacity) return default;
            if (!IsSpawned) return localRocks[slotIndex];

            return slotIndex switch
            {
                0 => netRock0.Value,
                1 => netRock1.Value,
                2 => netRock2.Value,
                3 => netRock3.Value,
                4 => netRock4.Value,
                _ => default
            };
        }

        private void SetSlotStateInternal(int slotIndex, RockNetworkState state)
        {
            if (slotIndex < 0 || slotIndex >= MaxCapacity) return;

            localRocks[slotIndex] = state;
            if (IsSpawned)
            {
                switch (slotIndex)
                {
                    case 0: netRock0.Value = state; break;
                    case 1: netRock1.Value = state; break;
                    case 2: netRock2.Value = state; break;
                    case 3: netRock3.Value = state; break;
                    case 4: netRock4.Value = state; break;
                }
            }
            RebuildSlotVisual(slotIndex);
        }

        private void SetPusherInternal(ulong clientId)
        {
            localPusherId = clientId;
            if (IsSpawned) netPusherClientId.Value = clientId;
        }

        private void SetPassengerInternal(ulong clientId)
        {
            localPassengerId = clientId;
            if (IsSpawned) netPassengerClientId.Value = clientId;
        }

        private int FindFirstEmptySlot()
        {
            for (int i = 0; i < MaxCapacity; i++)
            {
                if (!GetRockState(i).IsInitialized) return i;
            }
            return -1;
        }

        private int FindLastOccupiedSlot()
        {
            for (int i = MaxCapacity - 1; i >= 0; i--)
            {
                if (GetRockState(i).IsInitialized) return i;
            }
            return -1;
        }

        [ClientRpc]
        private void NotifyLoadAudioClientRpc()
        {
            PlayLoadSoundLocal();
        }

        private void PlayLoadSoundLocal()
        {
            if (audioSource != null && loadSound != null)
            {
                audioSource.PlayOneShot(loadSound, 0.8f);
            }
        }

        private void PlaceRiderSafelyNextToCart(Transform riderTransform)
        {
            if (riderTransform == null) return;
            Vector3 exitPos = transform.position + transform.right * 1.35f + Vector3.up * 1.0f;
            if (riderTransform.TryGetComponent<CharacterController>(out var cc))
            {
                cc.enabled = false;
                riderTransform.position = exitPos;
                cc.enabled = true;
            }
            else
            {
                riderTransform.position = exitPos;
            }
        }

        private float SampleSupportHeight(float wx, float wz, float fallbackY)
        {
            Vector3 rayOrigin = new Vector3(wx, Mathf.Max(fallbackY, transform.position.y) + 3.0f, wz);
            RaycastHit[] hits = Physics.RaycastAll(rayOrigin, Vector3.down, 8.0f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.MinValue;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTf = hits[i].collider.transform;
                if (hitTf.IsChildOf(transform) || hitTf.GetComponentInParent<CharacterController>() != null) continue;
                if (hits[i].point.y > bestY)
                {
                    bestY = hits[i].point.y;
                }
            }

            if (bestY > float.MinValue) return bestY;
            return LowPolyMeshGenerator.EvaluateExpandedValleyHeight(wx, wz);
        }

        private static Transform FindClientTransform(ulong clientId)
        {
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
            {
                return null;
            }
            return client.PlayerObject != null ? client.PlayerObject.transform : null;
        }

        private static bool TryGetClientInteraction(ulong clientId, out PlayerInteraction interaction)
        {
            interaction = null;
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
            {
                return false;
            }
            return client.PlayerObject != null && client.PlayerObject.TryGetComponent(out interaction);
        }

        private void RebuildAllSlotVisuals()
        {
            for (int i = 0; i < MaxCapacity; i++)
            {
                RebuildSlotVisual(i);
            }
        }

        private void RebuildSlotVisual(int slotIndex)
        {
            if (slotVisuals[slotIndex] != null)
            {
                Destroy(slotVisuals[slotIndex]);
                slotVisuals[slotIndex] = null;
            }

            RockNetworkState state = GetRockState(slotIndex);
            if (!state.IsInitialized) return;

            Transform anchor = rockSlotAnchors != null && slotIndex < rockSlotAnchors.Length && rockSlotAnchors[slotIndex] != null
                ? rockSlotAnchors[slotIndex]
                : transform;

            GameObject preview = new GameObject($"CartBoulder_{slotIndex}");
            preview.transform.SetParent(anchor, false);
            preview.transform.localPosition = Vector3.zero;
            preview.transform.localScale = Vector3.one * 0.72f;

            MeshFilter mf = preview.AddComponent<MeshFilter>();
            MeshRenderer mr = preview.AddComponent<MeshRenderer>();
            Material jadeMat = LoadJadeInternalMaterial();

            bool isCrafted = state.CraftedForm == CraftedForm.CylindricalCore ||
                             state.CraftedForm == CraftedForm.CarvedPendant ||
                             state.CraftedForm == CraftedForm.CarvedBangle;

            if (isCrafted)
            {
                mf.sharedMesh = LapidaryMeshGenerator.GenerateForForm(state.CraftedForm);
                mr.sharedMaterial = jadeMat;
            }
            else
            {
                mf.sharedMesh = ProceduralRockGenerator.GenerateMeshForSeed(state.RockSeed != 0 ? state.RockSeed : 123456);
                RockData data = ProceduralRockGenerator.GetRockDataByName(state.RockDataName.ToString());
                Material crustMat = data != null && data.crustMaterial != null ? data.crustMaterial : jadeMat;
                mr.sharedMaterial = crustMat;

                if (state.IsSliced && state.SliceLocalNormal != Vector3.zero)
                {
                    MeshSlicer.SliceSingleSideLocal(preview, state.SliceLocalPoint, state.SliceLocalNormal, jadeMat, state.IsPositiveSide);
                    if (preview.TryGetComponent<Collider>(out var sliceCol))
                    {
                        Destroy(sliceCol);
                    }
                }
            }

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            mr.GetPropertyBlock(block, 0);
            block.SetColor("_JadePrimaryColor", state.PrimaryColor);
            block.SetColor("_JadeVeinColor", state.VeinColor);
            block.SetFloat("_JadeTranslucency", state.Translucency);
            block.SetFloat("_JadePurity", state.Purity);
            block.SetFloat("_JadeCracks", state.CrackSeverity);
            block.SetFloat("_Smoothness", Mathf.Lerp(0.45f, 0.98f, state.PolishLevel));
            if (isCrafted)
            {
                block.SetColor("_BaseColor", state.PrimaryColor);
                block.SetColor("_Color", state.PrimaryColor);
            }
            mr.SetPropertyBlock(block, 0);

            slotVisuals[slotIndex] = preview;
        }

        private Material LoadJadeInternalMaterial()
        {
            if (cachedJadeInternalMat == null)
            {
#if UNITY_EDITOR
                cachedJadeInternalMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Jade_Internal.mat");
#endif
                if (cachedJadeInternalMat == null)
                {
                    cachedJadeInternalMat = Resources.Load<Material>("M_Jade_Internal");
                }
            }
            return cachedJadeInternalMat;
        }
    }
}
