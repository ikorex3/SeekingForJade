using SeekingForJade.Jade;
using SeekingForJade.Player;
using SeekingForJade.Slicing;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Economy
{
    /// <summary>
    /// Three velvet showcase pedestals in the workshop where players mount favorite jade
    /// masterpieces (synced across NGO peers, saved in JSON, granting up to +12% Master Chen appraisal prestige).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class TrophyShowcaseStation : NetworkBehaviour
    {
        public const int SlotCount = 3;
        public const int MaxPrestigeBonusPercent = 12;

        public static TrophyShowcaseStation Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public static int GetActivePrestigeBonusPercent()
        {
            return Instance != null ? Instance.GetTotalPrestigeBonusPercent() : 0;
        }

        public static bool HasMountedRelic(JadeDeityRelic relic)
        {
            if (relic == JadeDeityRelic.None || Instance == null) return false;
            for (int i = 0; i < SlotCount; i++)
            {
                RockNetworkState s = Instance.GetSlotState(i);
                if (s.IsInitialized && s.RelicType == relic) return true;
            }
            return false;
        }

        public static int GetRelicAppraisalBonusPercent()
        {
            return HasMountedRelic(JadeDeityRelic.JadeDragonSeal) ? 20 : 0;
        }

        public static float GetRelicModifierLuckBonus()
        {
            return HasMountedRelic(JadeDeityRelic.CelestialLotusOrb) ? 0.15f : 0f;
        }

        public static float GetRelicEventFrequencyMultiplier()
        {
            return HasMountedRelic(JadeDeityRelic.EmperorsPhoenixFan) ? 1.25f : 1.0f;
        }

        public static string GetActiveRelicAuraSummary()
        {
            System.Text.StringBuilder sb = new System.Text.StringBuilder(96);
            if (HasMountedRelic(JadeDeityRelic.JadeDragonSeal)) sb.Append("Dragon Seal (+20% Appraisals)");
            if (HasMountedRelic(JadeDeityRelic.CelestialLotusOrb))
            {
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append("Lotus Orb (+15% Trait Luck)");
            }
            if (HasMountedRelic(JadeDeityRelic.EmperorsPhoenixFan))
            {
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append("Phoenix Fan (+25% Hotspots)");
            }
            return sb.Length > 0 ? sb.ToString() : "None (Showcase a Deity Relic to activate)";
        }

        [Header("Pedestal Setup")]
        [SerializeField] private Transform[] pedestalDisplayPoints = new Transform[SlotCount];
        [SerializeField] private Collider[] pedestalColliders = new Collider[SlotCount];

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip mountSound;

        private readonly NetworkVariable<RockNetworkState> netSlot0 = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<RockNetworkState> netSlot1 = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<RockNetworkState> netSlot2 = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly RockNetworkState[] localSlots = new RockNetworkState[SlotCount];
        private readonly GameObject[] previewObjects = new GameObject[SlotCount];
        private Material cachedJadeInternalMat;

        private void Awake()
        {
            Instance = this;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;

            netSlot0.OnValueChanged += HandleSlot0Changed;
            netSlot1.OnValueChanged += HandleSlot1Changed;
            netSlot2.OnValueChanged += HandleSlot2Changed;

            if (IsServer)
            {
                netSlot0.Value = localSlots[0];
                netSlot1.Value = localSlots[1];
                netSlot2.Value = localSlots[2];
            }
            else
            {
                localSlots[0] = netSlot0.Value;
                localSlots[1] = netSlot1.Value;
                localSlots[2] = netSlot2.Value;
            }

            RebuildAllPreviews();
        }

        public override void OnNetworkDespawn()
        {
            netSlot0.OnValueChanged -= HandleSlot0Changed;
            netSlot1.OnValueChanged -= HandleSlot1Changed;
            netSlot2.OnValueChanged -= HandleSlot2Changed;

            if (Instance == this) Instance = null;
        }

        private void HandleSlot0Changed(RockNetworkState prev, RockNetworkState next)
        {
            localSlots[0] = next;
            RebuildPreviewVisual(0);
        }

        private void HandleSlot1Changed(RockNetworkState prev, RockNetworkState next)
        {
            localSlots[1] = next;
            RebuildPreviewVisual(1);
        }

        private void HandleSlot2Changed(RockNetworkState prev, RockNetworkState next)
        {
            localSlots[2] = next;
            RebuildPreviewVisual(2);
        }

        private void Update()
        {
            float spin = 20f * Time.deltaTime;
            for (int i = 0; i < SlotCount; i++)
            {
                if (previewObjects[i] != null && previewObjects[i].activeSelf)
                {
                    previewObjects[i].transform.Rotate(Vector3.up, spin, Space.World);
                }
            }
        }

        public int GetSlotIndexForCollider(Collider col)
        {
            if (col == null) return -1;

            if (pedestalColliders != null)
            {
                for (int i = 0; i < pedestalColliders.Length && i < SlotCount; i++)
                {
                    if (pedestalColliders[i] == col) return i;
                }
            }

            string colName = col.gameObject.name;
            if (colName.Contains("0")) return 0;
            if (colName.Contains("1")) return 1;
            if (colName.Contains("2")) return 2;

            // Closest pedestal fallback
            int bestIdx = 0;
            float bestDist = float.MaxValue;
            Vector3 hitPos = col.bounds.center;
            for (int i = 0; i < SlotCount; i++)
            {
                if (pedestalDisplayPoints[i] == null) continue;
                float d = Vector3.SqrMagnitude(pedestalDisplayPoints[i].position - hitPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        public RockNetworkState GetSlotState(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount) return default;
            if (!IsSpawned) return localSlots[slotIndex];

            return slotIndex switch
            {
                0 => netSlot0.Value,
                1 => netSlot1.Value,
                2 => netSlot2.Value,
                _ => default
            };
        }

        public bool IsSlotOccupied(int slotIndex)
        {
            return GetSlotState(slotIndex).IsInitialized;
        }

        public int GetTotalPrestigeBonusPercent()
        {
            int total = 0;
            for (int i = 0; i < SlotCount; i++)
            {
                RockNetworkState s = GetSlotState(i);
                if (!s.IsInitialized) continue;
                total += GetPrestigeBonusForState(s);
            }
            return Mathf.Clamp(total, 0, MaxPrestigeBonusPercent);
        }

        public static int GetPrestigeBonusForState(RockNetworkState s)
        {
            if (!s.IsInitialized) return 0;
            if (s.CraftedForm == CraftedForm.FlawedCarving) return 0;
            if (s.RelicType != JadeDeityRelic.None) return 5;

            bool isJewelry = CraftedFormUtility.IsHeirloomJewelry(s.CraftedForm);
            if (JadeRarityUtility.IsAtLeast(s.Rarity, JadeRarity.ImperialGlass) || (isJewelry && s.PolishLevel >= 0.90f))
            {
                return 4;
            }
            if (JadeRarityUtility.IsAtLeast(s.Rarity, JadeRarity.Lavender) || isJewelry || s.CraftedForm == CraftedForm.CylindricalCore)
            {
                return 3;
            }
            return 2;
        }

        public string GetPromptForSlot(int slotIndex, ProceduralRock carriedRock)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount) return "";

            int totalBonus = GetTotalPrestigeBonusPercent();
            string prestigeTag = totalBonus > 0 ? $"  (Trophy +{totalBonus}%)" : "";
            RockNetworkState state = GetSlotState(slotIndex);

            if (carriedRock != null)
            {
                if (state.IsInitialized)
                {
                    return $"Pedestal #{slotIndex + 1} holds {FormatSlotTitle(state)} — empty hands first to retrieve";
                }
                if (!carriedRock.HasExposedJade)
                {
                    return $"Trophy Pedestal #{slotIndex + 1} requires exposed, crafted jade, or a Deity Relic";
                }

                if (carriedRock.IsDeityRelic)
                {
                    string auraDesc = JadeRelicUtility.GetAuraTitle(carriedRock.RelicType);
                    return $"[E] Mount RELIC {JadeRelicUtility.GetDisplayName(carriedRock.RelicType)} on Pedestal #{slotIndex + 1} ({auraDesc} +5% Prestige)";
                }

                int slotPct = GetPrestigeBonusForState(carriedRock.CaptureNetworkState());
                return $"[E] Mount {carriedRock.GetDisplayLabel()} on Trophy Pedestal #{slotIndex + 1} (+{slotPct}% Appraisal Prestige)";
            }

            if (state.IsInitialized)
            {
                string auraNote = state.RelicType != JadeDeityRelic.None
                    ? $"  [Aura Active: {JadeRelicUtility.GetAuraShortTag(state.RelicType)}]"
                    : "";
                return $"[E] Retrieve {FormatSlotTitle(state)} from Pedestal #{slotIndex + 1}{auraNote}{prestigeTag}";
            }

            return $"Trophy Pedestal #{slotIndex + 1} Empty — Mount crafted jade or Relics of the Jade Deity{prestigeTag}";
        }

        public void MountOrRetrieveLocal(int slotIndex, PlayerInteraction player)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount || player == null) return;

            if (IsSpawned)
            {
                if (player.IsCarryingRock) RequestMountTrophyServerRpc(slotIndex);
                else RequestRetrieveTrophyServerRpc(slotIndex);
                return;
            }

            if (player.IsCarryingRock)
            {
                if (localSlots[slotIndex].IsInitialized) return;
                if (!player.ServerConsumeCarriedRock(out ProceduralRock carried) || carried == null || !carried.HasExposedJade) return;

                RockNetworkState state = carried.CaptureNetworkState();
                int estPrice = carried.GetEstimatedValue();
                state.IsMarketDisplay = false;
                Destroy(carried.gameObject);
                ServerSetSlotState(slotIndex, state);
                JadeCompendiumManager.Instance?.ServerRecordTrophyMounted();
                JadeCompendiumManager.Instance?.ServerRecordGalleryMasterpiece(state, estPrice, isShowcased: true);
                NotifyTrophyEventLocal(slotIndex, state, mounted: true);
            }
            else if (localSlots[slotIndex].IsInitialized)
            {
                RockNetworkState state = localSlots[slotIndex];
                ServerSetSlotState(slotIndex, default);
                SpawnRetrievedRock(slotIndex, state, player);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestMountTrophyServerRpc(int slotIndex, RpcParams rpcParams = default)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount) return;
            if (IsSlotOccupied(slotIndex)) return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.ConnectedClients.TryGetValue(senderId, out var client)) return;
            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent<PlayerInteraction>(out var interaction)) return;

            if (Vector3.Distance(client.PlayerObject.transform.position, transform.position) > 5.5f) return;
            if (!interaction.ServerConsumeCarriedRock(out ProceduralRock carried) || carried == null) return;

            if (!carried.HasExposedJade)
            {
                // Return rock if unexposed
                if (carried.TryGetComponent<NetworkObject>(out var netObj))
                {
                    interaction.ServerGiveRockToPlayer(netObj);
                }
                PlayerWallet.GetForClient(senderId)?.ServerNotifyToast("Only exposed or crafted jade can be showcased as a trophy!", false);
                return;
            }

            RockNetworkState captured = carried.CaptureNetworkState();
            int estPrice = carried.GetEstimatedValue();
            captured.IsMarketDisplay = false;
            captured.MarketPrice = 0;

            if (carried.TryGetComponent<NetworkObject>(out var carriedNetObj) && carriedNetObj.IsSpawned)
            {
                carriedNetObj.Despawn(true);
            }
            else
            {
                Destroy(carried.gameObject);
            }

            ServerSetSlotState(slotIndex, captured);
            JadeCompendiumManager.Instance?.ServerRecordTrophyMounted();
            JadeCompendiumManager.Instance?.ServerRecordGalleryMasterpiece(captured, estPrice, isShowcased: true);
            BroadcastTrophyMountedClientRpc(slotIndex, FormatSlotTitle(captured), GetTotalPrestigeBonusPercent());
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestRetrieveTrophyServerRpc(int slotIndex, RpcParams rpcParams = default)
        {
            if (slotIndex < 0 || slotIndex >= SlotCount) return;

            RockNetworkState state = GetSlotState(slotIndex);
            if (!state.IsInitialized) return;

            ulong senderId = rpcParams.Receive.SenderClientId;
            if (NetworkManager.Singleton == null || !NetworkManager.Singleton.ConnectedClients.TryGetValue(senderId, out var client)) return;
            if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent<PlayerInteraction>(out var interaction)) return;

            if (Vector3.Distance(client.PlayerObject.transform.position, transform.position) > 5.5f) return;
            if (interaction.IsCarryingRock)
            {
                PlayerWallet.GetForClient(senderId)?.ServerNotifyToast("Hands full — drop or clamp your current rock first!", false);
                return;
            }

            ServerSetSlotState(slotIndex, default);
            SpawnRetrievedRock(slotIndex, state, interaction);
        }

        public void ServerSetSlotState(int slotIndex, RockNetworkState state)
        {
            if (IsSpawned && !IsServer) return;
            if (slotIndex < 0 || slotIndex >= SlotCount) return;

            localSlots[slotIndex] = state;
            if (IsSpawned)
            {
                switch (slotIndex)
                {
                    case 0: netSlot0.Value = state; break;
                    case 1: netSlot1.Value = state; break;
                    case 2: netSlot2.Value = state; break;
                }
            }

            RebuildPreviewVisual(slotIndex);
        }

        private void SpawnRetrievedRock(int slotIndex, RockNetworkState state, PlayerInteraction recipient)
        {
            Transform pt = pedestalDisplayPoints != null && slotIndex < pedestalDisplayPoints.Length && pedestalDisplayPoints[slotIndex] != null
                ? pedestalDisplayPoints[slotIndex]
                : transform;

            RockData data = ProceduralRockGenerator.GetRockDataByName(state.RockDataName.ToString());
            GameObject rockObj = ProceduralRockGenerator.CreateRockGameObject(data, state.RockSeed, pt.position + Vector3.up * 0.2f);
            if (rockObj == null || !rockObj.TryGetComponent<ProceduralRock>(out var rock)) return;

            rock.ApplyNetworkState(state);

            if (IsSpawned && rockObj.TryGetComponent<NetworkObject>(out var netObj))
            {
                netObj.Spawn(true);
                rock.PushLocalStateToNetwork();
                recipient?.ServerGiveRockToPlayer(netObj);
            }
            else
            {
                recipient?.PickUpPurchasedOffline(rock);
            }
        }

        private void RebuildAllPreviews()
        {
            for (int i = 0; i < SlotCount; i++)
            {
                RebuildPreviewVisual(i);
            }
        }

        private void RebuildPreviewVisual(int slotIndex)
        {
            if (previewObjects[slotIndex] != null)
            {
                Destroy(previewObjects[slotIndex]);
                previewObjects[slotIndex] = null;
            }

            RockNetworkState state = GetSlotState(slotIndex);
            if (!state.IsInitialized) return;

            Transform anchor = pedestalDisplayPoints != null && slotIndex < pedestalDisplayPoints.Length && pedestalDisplayPoints[slotIndex] != null
                ? pedestalDisplayPoints[slotIndex]
                : transform;

            GameObject preview = new GameObject($"TrophyPreview_{slotIndex}");
            preview.transform.SetParent(anchor, false);
            preview.transform.localPosition = Vector3.up * 0.12f;
            preview.transform.localScale = Vector3.one * 0.85f;

            MeshFilter mf = preview.AddComponent<MeshFilter>();
            MeshRenderer mr = preview.AddComponent<MeshRenderer>();
            MaterialPropertyBlock block = new MaterialPropertyBlock();

            bool isSolidJade = CraftedFormUtility.IsSolidJadeForm(state.CraftedForm);
            Material jadeMat = LoadJadeInternalMaterial();

            if (isSolidJade)
            {
                mf.sharedMesh = LapidaryMeshGenerator.GenerateForForm(state.CraftedForm, state.RelicType);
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

            ProceduralRock.ApplyJadeMaterialProperties(mr, 0, state, setBaseColor: isSolidJade, block);

            if (!isSolidJade && mr.sharedMaterials != null && mr.sharedMaterials.Length > 1)
            {
                ProceduralRock.ApplyJadeMaterialProperties(mr, 1, state, setBaseColor: true, block);
            }

            if (state.RelicType != JadeDeityRelic.None)
            {
                GameObject auraObj = new GameObject("RelicAuraLight");
                auraObj.transform.SetParent(preview.transform, false);
                auraObj.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                Light auraLight = auraObj.AddComponent<Light>();
                auraLight.type = LightType.Point;
                auraLight.range = 2.0f;
                auraLight.intensity = 0.85f;
                auraLight.shadows = LightShadows.None;
                auraLight.color = JadeRelicUtility.GetAuraLightColor(state.RelicType);
            }

            previewObjects[slotIndex] = preview;
        }

        private Material LoadJadeInternalMaterial()
        {
            if (cachedJadeInternalMat == null)
            {
                cachedJadeInternalMat = SeekingForJade.Core.RuntimeAssetRegistry.GetJadeInternalMaterial();
                if (cachedJadeInternalMat == null)
                {
#if UNITY_EDITOR
                    cachedJadeInternalMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Jade_Internal.mat");
#else
                    cachedJadeInternalMat = Resources.Load<Material>("M_Jade_Internal");
#endif
                }
                if (cachedJadeInternalMat == null)
                {
                    Shader s = SeekingForJade.Core.RuntimeAssetRegistry.GetShader("SeekingForJade/JadeInternalURP")
                        ?? SeekingForJade.Core.RuntimeAssetRegistry.GetShader("Universal Render Pipeline/Lit");
                    cachedJadeInternalMat = new Material(s);
                }
            }
            return cachedJadeInternalMat;
        }

        private static string FormatSlotTitle(RockNetworkState s)
        {
            if (s.RelicType != JadeDeityRelic.None)
            {
                return $"RELIC: {JadeRelicUtility.GetDisplayName(s.RelicType)}";
            }

            string rarityName = JadeRarityUtility.GetDisplayName(s.Rarity);
            string form = CraftedFormUtility.GetDisplayName(s.CraftedForm);
            return $"{rarityName} {form}";
        }

        [ClientRpc]
        private void BroadcastTrophyMountedClientRpc(int slotIndex, string title, int totalPrestigePct)
        {
            if (audioSource != null && mountSound != null)
            {
                audioSource.PlayOneShot(mountSound);
            }
            GameHUD.EnsureExists().ShowToast($"TROPHY MOUNTED (#{slotIndex + 1}): {title} · Active Prestige +{totalPrestigePct}%!", true, 4.2f);
        }

        private void NotifyTrophyEventLocal(int slotIndex, RockNetworkState state, bool mounted)
        {
            if (audioSource != null && mountSound != null)
            {
                audioSource.PlayOneShot(mountSound);
            }
            if (mounted)
            {
                GameHUD.EnsureExists().ShowToast($"TROPHY MOUNTED (#{slotIndex + 1}): {FormatSlotTitle(state)} · +{GetTotalPrestigeBonusPercent()}% Prestige!", true, 4.2f);
            }
        }
    }
}
