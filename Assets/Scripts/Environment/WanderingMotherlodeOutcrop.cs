using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.UI;
using SeekingForJade.VFX;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Temporary ephemeral "Wandering Motherlode" outcrop spawned by ValleyWorldEventManager
    /// inside pre-validated clear spots across unlocked Valley Zones.
    /// Grants guaranteed high-tier, modifier-infused jade boulders with elevated Relic odds.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class WanderingMotherlodeOutcrop : NetworkBehaviour
    {
        public static WanderingMotherlodeOutcrop Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Visual & Audio References")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Transform crystalCluster;
        [SerializeField] private Transform skyBeaconColumn;
        [SerializeField] private Light beaconLight;
        [SerializeField] private Collider interactionCollider;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip spawnChimeSound;
        [SerializeField] private AudioClip mineSound;

        private readonly NetworkVariable<bool> netIsActive = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<ValleyZoneId> netZoneId = new(
            ValleyZoneId.StarterCourtyard,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netRemainingSeconds = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<int> netExtractionsLeft = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<Vector3> netWorldPosition = new(
            Vector3.zero,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private bool localIsActive;
        private ValleyZoneId localZoneId = ValleyZoneId.StarterCourtyard;
        private float localRemainingSeconds;
        private int localExtractionsLeft;
        private Vector3 localWorldPosition;
        private float crystalBaseY;
        private bool hasCachedCrystalY;

        public bool IsActive => IsSpawned ? netIsActive.Value : localIsActive;
        public ValleyZoneId ZoneId => IsSpawned ? netZoneId.Value : localZoneId;
        public float RemainingSeconds => IsSpawned ? netRemainingSeconds.Value : localRemainingSeconds;
        public int ExtractionsLeft => IsSpawned ? netExtractionsLeft.Value : localExtractionsLeft;

        private void Awake()
        {
            Instance = this;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.spatialBlend = 1.0f;
                audioSource.playOnAwake = false;
            }
            if (crystalCluster != null)
            {
                crystalBaseY = crystalCluster.localPosition.y;
                hasCachedCrystalY = true;
            }
            ApplyActiveStateVisuals(false, Vector3.zero);
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            netIsActive.OnValueChanged += HandleActiveChanged;
            netWorldPosition.OnValueChanged += HandlePositionChanged;

            if (IsServer)
            {
                netIsActive.Value = localIsActive;
                netZoneId.Value = localZoneId;
                netRemainingSeconds.Value = localRemainingSeconds;
                netExtractionsLeft.Value = localExtractionsLeft;
                netWorldPosition.Value = localWorldPosition;
            }
            else
            {
                localIsActive = netIsActive.Value;
                localZoneId = netZoneId.Value;
                localRemainingSeconds = netRemainingSeconds.Value;
                localExtractionsLeft = netExtractionsLeft.Value;
                localWorldPosition = netWorldPosition.Value;
            }

            ApplyActiveStateVisuals(IsActive, IsSpawned ? netWorldPosition.Value : localWorldPosition);
        }

        public override void OnNetworkDespawn()
        {
            netIsActive.OnValueChanged -= HandleActiveChanged;
            netWorldPosition.OnValueChanged -= HandlePositionChanged;
            if (Instance == this) Instance = null;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (Instance == this) Instance = null;
        }

        private void HandleActiveChanged(bool prev, bool next)
        {
            localIsActive = next;
            ApplyActiveStateVisuals(next, IsSpawned ? netWorldPosition.Value : localWorldPosition);
        }

        private void HandlePositionChanged(Vector3 prev, Vector3 next)
        {
            localWorldPosition = next;
            if (IsActive) transform.position = next;
        }

        private void Update()
        {
            if (!IsActive) return;

            float dt = Time.deltaTime;
            if (!IsSpawned || IsServer)
            {
                localRemainingSeconds = Mathf.Max(0f, localRemainingSeconds - dt);
                if (IsSpawned) netRemainingSeconds.Value = localRemainingSeconds;

                if (localRemainingSeconds <= 0f)
                {
                    ServerDeactivate(depleted: false);
                    return;
                }
            }

            if (crystalCluster != null)
            {
                if (!hasCachedCrystalY)
                {
                    crystalBaseY = crystalCluster.localPosition.y;
                    hasCachedCrystalY = true;
                }
                float bob = Mathf.Sin(Time.time * 2.6f) * 0.08f;
                crystalCluster.localPosition = new Vector3(0f, crystalBaseY + bob, 0f);
                crystalCluster.Rotate(Vector3.up, dt * 48f, Space.Self);
            }

            if (skyBeaconColumn != null)
            {
                float rem = RemainingSeconds;
                float urgentPulse = rem <= 15f ? (0.65f + 0.35f * Mathf.Sin(Time.time * 8f)) : 1.0f;
                float xzScale = 0.28f * urgentPulse;
                skyBeaconColumn.localScale = new Vector3(xzScale, skyBeaconColumn.localScale.y, xzScale);
            }

            if (beaconLight != null)
            {
                float rem = RemainingSeconds;
                beaconLight.intensity = rem <= 15f
                    ? 2.2f + 1.4f * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f))
                    : 3.4f;
            }
        }

        public void ServerActivateAt(ValleyZoneId zone, Vector3 position, float durationSeconds, int maxExtractions)
        {
            if (IsSpawned && !IsServer) return;

            localZoneId = zone;
            localWorldPosition = position;
            localRemainingSeconds = Mathf.Max(30f, durationSeconds);
            localExtractionsLeft = Mathf.Max(1, maxExtractions);
            localIsActive = true;

            if (IsSpawned)
            {
                netZoneId.Value = localZoneId;
                netWorldPosition.Value = localWorldPosition;
                netRemainingSeconds.Value = localRemainingSeconds;
                netExtractionsLeft.Value = localExtractionsLeft;
                netIsActive.Value = true;
                BroadcastMotherlodeSpawnClientRpc(zone, position);
            }
            else
            {
                ApplyActiveStateVisuals(true, position);
                NotifySpawnEffectsLocal(zone);
            }
        }

        public void ServerDeactivate(bool depleted)
        {
            if (IsSpawned && !IsServer) return;
            if (!IsActive) return;

            localIsActive = false;
            localRemainingSeconds = 0f;
            localExtractionsLeft = 0;

            if (IsSpawned)
            {
                netRemainingSeconds.Value = 0f;
                netExtractionsLeft.Value = 0;
                netIsActive.Value = false;
                BroadcastMotherlodeEndedClientRpc(depleted);
            }
            else
            {
                ApplyActiveStateVisuals(false, localWorldPosition);
                GameHUD.EnsureExists().ShowToast(
                    depleted ? "Wandering Motherlode depleted!" : "Wandering Motherlode crystal vein vanished.",
                    false,
                    3.2f
                );
            }
        }

        public void TryMineLocal()
        {
            if (IsSpawned)
            {
                RequestMineMotherlodeServerRpc();
            }
            else
            {
                ServerPerformMine(0, isNetworked: false);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestMineMotherlodeServerRpc(RpcParams rpcParams = default)
        {
            ServerPerformMine(rpcParams.Receive.SenderClientId, isNetworked: true);
        }

        private void ServerPerformMine(ulong minerClientId, bool isNetworked)
        {
            if (!IsActive || ExtractionsLeft <= 0) return;

            if (isNetworked && NetworkManager.Singleton != null &&
                NetworkManager.Singleton.ConnectedClients.TryGetValue(minerClientId, out var client) &&
                client.PlayerObject != null &&
                Vector3.Distance(client.PlayerObject.transform.position, transform.position) > 6.0f)
            {
                return;
            }

            RockData data = PickRichDataForZone(ZoneId);
            int seed = Random.Range(100000, 999999);
            Vector3 spawnPos = transform.position + Vector3.up * 1.4f;
            GameObject rockObj = ProceduralRockGenerator.CreateRockGameObject(data, seed, spawnPos);

            if (rockObj != null && rockObj.TryGetComponent<ProceduralRock>(out var rockComp))
            {
                rockComp.ServerApplyHotspotBonus(
                    raritySteps: 1,
                    extraValueMultiplier: 1.50f,
                    extraModifierLuck: 0.65f,
                    guaranteeModifier: true
                );

                float luckBonus = TrophyShowcaseStation.GetRelicModifierLuckBonus() + WorkshopUpgradeStation.GetCharmModifierLuckBonus();
                float relicMult = 2.5f * WorkshopUpgradeStation.GetCharmRelicChanceMultiplier() * (data != null ? data.relicChanceMultiplier : 1.0f);
                JadeDeityRelic rolledRelic = JadeRelicUtility.TryRollRelicDiscovery(seed ^ 0x55AA11, (int)ZoneId, isHotspot: true, luckBonus, relicMult);
                if (rolledRelic != JadeDeityRelic.None)
                {
                    rockComp.ServerConfigureAsDeityRelic(rolledRelic);
                    string relicTitle = JadeRelicUtility.GetDisplayName(rolledRelic);
                    string auraDesc = JadeRelicUtility.GetAuraTitle(rolledRelic);
                    if (isNetworked) BroadcastRelicClientRpc(relicTitle, auraDesc);
                    else GameHUD.EnsureExists().ShowToast($"MOTHERLODE RELIC: {relicTitle}! (Aura: {auraDesc})", true, 5.2f);
                }

                JadeCompendiumManager.Instance?.ServerRecordRockDiscovery(rockComp, true);
            }

            if (rockObj != null && rockObj.TryGetComponent<Rigidbody>(out var rb))
            {
                Vector3 dir = (Vector3.up * 2.0f + Random.insideUnitSphere * 0.45f).normalized;
                rb.AddForce(dir * 3.8f, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 3.0f, ForceMode.Impulse);
            }

            localExtractionsLeft = Mathf.Max(0, ExtractionsLeft - 1);
            if (isNetworked) netExtractionsLeft.Value = localExtractionsLeft;

            if (isNetworked) PlayMotherlodeMineVfxClientRpc(transform.position + Vector3.up * 0.8f);
            else PlayMineEffectsLocal(transform.position + Vector3.up * 0.8f);

            if (localExtractionsLeft <= 0)
            {
                ServerDeactivate(depleted: true);
            }
        }

        private static RockData PickRichDataForZone(ValleyZoneId zone)
        {
            string preferred = zone switch
            {
                ValleyZoneId.OldMineLaoKeng => "ImperialSanctumBoulder",
                ValleyZoneId.HighlandMountainQuarry => "SnowPeakFrostBoulder",
                ValleyZoneId.HpakantRiverbed => "MoShaBlackBoulder",
                _ => "OldMineLaoKengBoulder"
            };
            RockData d = ProceduralRockGenerator.GetRockDataByName(preferred);
            if (d != null) return d;
            return ProceduralRockGenerator.GetRockDataByName("HpakantRiverBoulder");
        }

        public string GetPromptText()
        {
            if (!IsActive) return "";
            int secs = Mathf.CeilToInt(RemainingSeconds);
            return $"[E] Mine WANDERING MOTHERLODE ({ExtractionsLeft} left · {secs}s) [Guaranteed Trait & High Rarity!]";
        }

        private void ApplyActiveStateVisuals(bool active, Vector3 worldPos)
        {
            transform.position = worldPos;
            if (visualRoot != null) visualRoot.SetActive(active);
            if (interactionCollider != null) interactionCollider.enabled = active;
            if (beaconLight != null) beaconLight.enabled = active;
        }

        [ClientRpc]
        private void BroadcastMotherlodeSpawnClientRpc(ValleyZoneId zone, Vector3 position)
        {
            localWorldPosition = position;
            ApplyActiveStateVisuals(true, position);
            NotifySpawnEffectsLocal(zone);
        }

        [ClientRpc]
        private void BroadcastMotherlodeEndedClientRpc(bool depleted)
        {
            ApplyActiveStateVisuals(false, localWorldPosition);
            GameHUD.EnsureExists().ShowToast(
                depleted ? "Wandering Motherlode depleted!" : "Wandering Motherlode crystal vein vanished.",
                false,
                3.2f
            );
        }

        [ClientRpc]
        private void BroadcastRelicClientRpc(string relicTitle, string auraDesc)
        {
            GameHUD.EnsureExists().ShowToast($"MOTHERLODE RELIC: {relicTitle}! (Aura: {auraDesc})", true, 5.2f);
        }

        [ClientRpc]
        private void PlayMotherlodeMineVfxClientRpc(Vector3 fxPos)
        {
            PlayMineEffectsLocal(fxPos);
        }

        private void PlayMineEffectsLocal(Vector3 fxPos)
        {
            RockVFXManager.SpawnSmashImpactVFX(fxPos, Vector3.up);
            if (audioSource != null && mineSound != null)
            {
                audioSource.PlayOneShot(mineSound, 0.9f);
            }
        }

        private void NotifySpawnEffectsLocal(ValleyZoneId zone)
        {
            if (audioSource != null && spawnChimeSound != null)
            {
                audioSource.PlayOneShot(spawnChimeSound, 0.92f);
            }
            GameHUD.EnsureExists().ShowToast(
                $"WANDERING MOTHERLODE appeared in {ValleyZoneManager.GetZoneDisplayName(zone)}! Follow the emerald sky beacon!",
                true,
                5.5f
            );
        }
    }
}
