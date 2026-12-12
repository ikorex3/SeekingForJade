using System;
using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    public enum MiningHotspotType : byte
    {
        None = 0,
        ValueSurge = 1,
        LuckyVein = 2
    }

    public enum HotspotTier : byte
    {
        None = 0,
        CommonGlow = 1,
        RareSurge = 2,
        MythicLeyline = 3
    }

    public class MiningPile : NetworkBehaviour
    {
        private static readonly int BaseColorShaderId = Shader.PropertyToID("_BaseColor");
        private static readonly Color CommonGlowColor = new(0.80f, 0.64f, 0.22f);
        private static readonly Color RareSurgeColor = new(0.14f, 0.78f, 0.46f);
        private static readonly Color MythicLeylineColor = new(0.64f, 0.32f, 0.84f);
        private static readonly Color LightningInfusedColor = new(0.48f, 0.42f, 0.88f);

        [Header("Mining Settings")]
        [SerializeField] private RockData rawRockData;
        [SerializeField] private Transform rockSpawnPoint;
        [SerializeField] private ValleyZoneId zoneId = ValleyZoneId.StarterCourtyard;
        [SerializeField] private string nodeDisplayName = "Quarry Outcrop";

        [Header("Hotspot Visuals")]
        [SerializeField] private GameObject hotspotBeaconRoot;
        [SerializeField] private Light hotspotBeaconLight;
        [SerializeField] private MeshRenderer hotspotCrystalRenderer;

        [Header("Audio & FX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip mineSound;

        private readonly NetworkVariable<MiningHotspotType> netHotspotType = new(
            MiningHotspotType.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<HotspotTier> netHotspotTier = new(
            HotspotTier.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netHotspotRemaining = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private const int MaxExtractionsPerCycle = 3;
        private const float VeinRechargeSeconds = 35f;

        private readonly NetworkVariable<float> netLightningRemaining = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<int> netExtractionsRemaining = new(
            MaxExtractionsPerCycle,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netRechargeRemaining = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private MiningHotspotType localHotspotType = MiningHotspotType.None;
        private HotspotTier localHotspotTier = HotspotTier.None;
        private float localHotspotRemaining;
        private float localLightningRemaining;
        private int localExtractionsRemaining = MaxExtractionsPerCycle;
        private float localRechargeRemaining;
        private MaterialPropertyBlock crystalPropertyBlock;
        private Vector3 beaconBaseLocalPos;
        private Vector3 beaconBaseLocalScale = Vector3.one;
        private bool hasCachedBeaconPos;

        public ValleyZoneId ZoneId => zoneId;
        public string NodeDisplayName => string.IsNullOrEmpty(nodeDisplayName) ? "Raw Rock Outcrop" : nodeDisplayName;
        public MiningHotspotType ActiveHotspot => IsSpawned ? netHotspotType.Value : localHotspotType;
        public HotspotTier ActiveHotspotTier => IsSpawned ? netHotspotTier.Value : localHotspotTier;
        public float HotspotRemainingSeconds => IsSpawned ? netHotspotRemaining.Value : localHotspotRemaining;
        public float LightningRemainingSeconds => IsSpawned ? netLightningRemaining.Value : localLightningRemaining;
        public bool IsLightningInfused => LightningRemainingSeconds > 0.05f;
        public bool IsZoneUnlocked => ValleyZoneManager.Instance == null || ValleyZoneManager.Instance.IsZoneUnlocked(zoneId);
        public int ExtractionsRemaining => IsSpawned ? netExtractionsRemaining.Value : localExtractionsRemaining;
        public float RemainingCooldown => IsSpawned ? netRechargeRemaining.Value : localRechargeRemaining;
        public bool IsReady => IsZoneUnlocked && RemainingCooldown <= 0.05f;

        public event Action OnMined;

        private void Awake()
        {
            crystalPropertyBlock = new MaterialPropertyBlock();
            if (hotspotBeaconRoot != null)
            {
                beaconBaseLocalPos = hotspotBeaconRoot.transform.localPosition;
                beaconBaseLocalScale = hotspotBeaconRoot.transform.localScale;
                hasCachedBeaconPos = true;
            }
            ApplyHotspotVisual(ActiveHotspot, ActiveHotspotTier, IsLightningInfused);
        }

        public override void OnNetworkSpawn()
        {
            netHotspotType.OnValueChanged += HandleHotspotChanged;
            netHotspotTier.OnValueChanged += HandleTierChanged;
            netLightningRemaining.OnValueChanged += HandleLightningChanged;

            if (IsServer)
            {
                netHotspotType.Value = localHotspotType;
                netHotspotTier.Value = localHotspotTier;
                netHotspotRemaining.Value = localHotspotRemaining;
                netLightningRemaining.Value = localLightningRemaining;
                netExtractionsRemaining.Value = localExtractionsRemaining;
                netRechargeRemaining.Value = localRechargeRemaining;
            }
            else
            {
                localHotspotType = netHotspotType.Value;
                localHotspotTier = netHotspotTier.Value;
                localHotspotRemaining = netHotspotRemaining.Value;
                localLightningRemaining = netLightningRemaining.Value;
                localExtractionsRemaining = netExtractionsRemaining.Value;
                localRechargeRemaining = netRechargeRemaining.Value;
            }

            ApplyHotspotVisual(ActiveHotspot, ActiveHotspotTier, IsLightningInfused);
        }

        public override void OnNetworkDespawn()
        {
            netHotspotType.OnValueChanged -= HandleHotspotChanged;
            netHotspotTier.OnValueChanged -= HandleTierChanged;
            netLightningRemaining.OnValueChanged -= HandleLightningChanged;
        }

        private void HandleHotspotChanged(MiningHotspotType previousValue, MiningHotspotType newValue)
        {
            localHotspotType = newValue;
            ApplyHotspotVisual(newValue, ActiveHotspotTier, IsLightningInfused);
        }

        private void HandleTierChanged(HotspotTier previousValue, HotspotTier newValue)
        {
            localHotspotTier = newValue;
            ApplyHotspotVisual(ActiveHotspot, newValue, IsLightningInfused);
        }

        private void HandleLightningChanged(float prev, float next)
        {
            localLightningRemaining = next;
            if ((prev > 0.05f) != (next > 0.05f))
            {
                ApplyHotspotVisual(ActiveHotspot, ActiveHotspotTier, next > 0.05f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!IsSpawned || IsServer)
            {
                if (localLightningRemaining > 0f)
                {
                    localLightningRemaining = Mathf.Max(0f, localLightningRemaining - dt);
                    if (IsSpawned) netLightningRemaining.Value = localLightningRemaining;
                    if (localLightningRemaining <= 0f)
                    {
                        ApplyHotspotVisual(ActiveHotspot, ActiveHotspotTier, false);
                    }
                }

                if (localRechargeRemaining > 0f)
                {
                    localRechargeRemaining = Mathf.Max(0f, localRechargeRemaining - dt);
                    if (localRechargeRemaining <= 0f)
                    {
                        localExtractionsRemaining = MaxExtractionsPerCycle;
                        if (IsSpawned) netExtractionsRemaining.Value = localExtractionsRemaining;
                    }
                    if (IsSpawned) netRechargeRemaining.Value = localRechargeRemaining;
                }
            }

            if (hotspotBeaconRoot == null || !hotspotBeaconRoot.activeSelf) return;

            if (!hasCachedBeaconPos)
            {
                beaconBaseLocalPos = hotspotBeaconRoot.transform.localPosition;
                beaconBaseLocalScale = hotspotBeaconRoot.transform.localScale;
                hasCachedBeaconPos = true;
            }

            HotspotTier tier = ActiveHotspotTier;
            float spinSpeed = tier switch
            {
                HotspotTier.MythicLeyline => 96f,
                HotspotTier.RareSurge => 64f,
                _ => 42f
            };
            float bob = Mathf.Sin(Time.time * 2.4f) * 0.10f;
            hotspotBeaconRoot.transform.localPosition = beaconBaseLocalPos + Vector3.up * bob;
            hotspotBeaconRoot.transform.Rotate(Vector3.up, dt * spinSpeed, Space.Self);

            float rem = HotspotRemainingSeconds;
            if (tier != HotspotTier.None && rem > 0f && rem <= 15f)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 7.5f);
                hotspotBeaconRoot.transform.localScale = beaconBaseLocalScale * pulse;
            }
            else if (hotspotBeaconRoot.transform.localScale != beaconBaseLocalScale)
            {
                hotspotBeaconRoot.transform.localScale = beaconBaseLocalScale;
            }
        }

        public void ServerSetHotspot(MiningHotspotType type)
        {
            HotspotTier defaultTier = type == MiningHotspotType.None ? HotspotTier.None : HotspotTier.CommonGlow;
            ServerSetTieredHotspot(defaultTier, type, type == MiningHotspotType.None ? 0f : 65f);
        }

        public void ServerSetTieredHotspot(HotspotTier tier, MiningHotspotType legacyType, float durationSeconds)
        {
            if (IsSpawned && !IsServer) return;

            localHotspotTier = tier;
            localHotspotType = tier == HotspotTier.None ? MiningHotspotType.None : legacyType;
            localHotspotRemaining = tier == HotspotTier.None ? 0f : Mathf.Max(0f, durationSeconds);

            if (IsSpawned)
            {
                netHotspotTier.Value = localHotspotTier;
                netHotspotType.Value = localHotspotType;
                netHotspotRemaining.Value = localHotspotRemaining;
            }

            ApplyHotspotVisual(localHotspotType, localHotspotTier, IsLightningInfused);
        }

        public void ServerUpdateHotspotRemaining(float remainingSeconds)
        {
            if (IsSpawned && !IsServer) return;
            localHotspotRemaining = Mathf.Max(0f, remainingSeconds);
            if (IsSpawned) netHotspotRemaining.Value = localHotspotRemaining;
        }

        public void ServerSetLightningInfused(float durationSeconds)
        {
            if (IsSpawned && !IsServer) return;
            localLightningRemaining = Mathf.Max(0f, durationSeconds);
            if (IsSpawned) netLightningRemaining.Value = localLightningRemaining;
            ApplyHotspotVisual(ActiveHotspot, ActiveHotspotTier, localLightningRemaining > 0.05f);
        }

        private void ApplyHotspotVisual(MiningHotspotType type, HotspotTier tier, bool lightning)
        {
            bool active = tier != HotspotTier.None || type != MiningHotspotType.None || lightning;
            if (hotspotBeaconRoot != null)
            {
                hotspotBeaconRoot.SetActive(active);
            }

            if (!active) return;

            Color tint = tier switch
            {
                HotspotTier.MythicLeyline => MythicLeylineColor,
                HotspotTier.RareSurge => RareSurgeColor,
                HotspotTier.CommonGlow => CommonGlowColor,
                _ => lightning ? LightningInfusedColor : (type == MiningHotspotType.LuckyVein ? RareSurgeColor : CommonGlowColor)
            };

            if (hotspotBeaconLight != null)
            {
                hotspotBeaconLight.color = tint;
                hotspotBeaconLight.intensity = tier switch
                {
                    HotspotTier.MythicLeyline => 3.8f,
                    HotspotTier.RareSurge => 3.2f,
                    _ => 2.5f
                };
                hotspotBeaconLight.range = tier == HotspotTier.MythicLeyline ? 5.6f : 4.6f;
            }

            if (hotspotCrystalRenderer != null)
            {
                if (crystalPropertyBlock == null) crystalPropertyBlock = new MaterialPropertyBlock();
                hotspotCrystalRenderer.GetPropertyBlock(crystalPropertyBlock);
                crystalPropertyBlock.SetColor(BaseColorShaderId, tint);
                hotspotCrystalRenderer.SetPropertyBlock(crystalPropertyBlock);
            }
        }

        public bool TryMineRock(out GameObject spawnedRock)
        {
            spawnedRock = null;
            if (!IsReady) return false;

            localExtractionsRemaining = Mathf.Max(0, ExtractionsRemaining - 1);
            if (localExtractionsRemaining <= 0)
            {
                localRechargeRemaining = VeinRechargeSeconds;
                if (IsSpawned) netRechargeRemaining.Value = localRechargeRemaining;
            }
            if (IsSpawned) netExtractionsRemaining.Value = localExtractionsRemaining;

            if (audioSource != null && mineSound != null)
            {
                audioSource.PlayOneShot(mineSound);
            }

            int randomSeed = UnityEngine.Random.Range(100000, 999999);
            Vector3 spawnPos = transform.position + Vector3.up * 1.5f;
            if (rockSpawnPoint != null && Vector3.Distance(rockSpawnPoint.position, transform.position) < 1.8f)
            {
                spawnPos = new Vector3(rockSpawnPoint.position.x, transform.position.y + 1.5f, rockSpawnPoint.position.z);
            }

            spawnedRock = ProceduralRockGenerator.CreateRockGameObject(rawRockData, randomSeed, spawnPos);
            MiningHotspotType currentHotspot = ActiveHotspot;
            HotspotTier currentTier = ActiveHotspotTier;
            bool lightningInfused = IsLightningInfused;

            if (spawnedRock != null && spawnedRock.TryGetComponent<ProceduralRock>(out var rockComp))
            {
                float relicChanceMult = SeekingForJade.Economy.WorkshopUpgradeStation.GetCharmRelicChanceMultiplier();

                if (currentTier == HotspotTier.MythicLeyline)
                {
                    rockComp.ServerApplyHotspotBonus(raritySteps: 2, extraValueMultiplier: 1.75f, extraModifierLuck: 0.50f, guaranteeModifier: true);
                    relicChanceMult *= 2.2f;
                }
                else if (currentTier == HotspotTier.RareSurge || currentHotspot == MiningHotspotType.LuckyVein)
                {
                    rockComp.ServerApplyHotspotBonus(raritySteps: 1, extraValueMultiplier: 1.45f, extraModifierLuck: 0.28f, guaranteeModifier: false);
                }
                else if (currentTier == HotspotTier.CommonGlow || currentHotspot == MiningHotspotType.ValueSurge)
                {
                    rockComp.ServerApplyHotspotBonus(raritySteps: 0, extraValueMultiplier: 1.25f, extraModifierLuck: 0.12f, guaranteeModifier: false);
                }

                // Elemental World Event overlays
                if (lightningInfused)
                {
                    rockComp.ServerAddModifier(JadeModifier.ThunderCharged);
                }

                ValleyWorldEventManager worldEvents = ValleyWorldEventManager.Instance;
                if (worldEvents != null)
                {
                    if (worldEvents.IsTremorActiveInZone(zoneId))
                    {
                        rockComp.ServerApplyHotspotBonus(raritySteps: 1, extraValueMultiplier: 1.15f, extraModifierLuck: 0.20f, guaranteeModifier: false);
                        relicChanceMult *= 3.0f;
                    }
                    if (worldEvents.IsMoonlitMistActiveInZone(zoneId) && rockComp.Quality.rarity != JadeRarity.BrickStone)
                    {
                        JadeModifier mistMod = UnityEngine.Random.value < 0.60f ? JadeModifier.Moonlit : JadeModifier.FrostCore;
                        rockComp.ServerAddModifier(mistMod);
                    }
                }

                // Enforce strict per-zone progression ceiling so early zones cannot drop endgame jackpots
                switch (zoneId)
                {
                    case ValleyZoneId.StarterCourtyard:
                        rockComp.ServerClampToProgressionCap(JadeRarity.BeanGreen, 2.5f);
                        break;
                    case ValleyZoneId.HpakantRiverbed:
                        rockComp.ServerClampToProgressionCap(JadeRarity.IceWhite, 5.5f);
                        break;
                    case ValleyZoneId.HighlandMountainQuarry:
                        rockComp.ServerClampToProgressionCap(JadeRarity.HoneyAmber, 8.5f);
                        break;
                }

                float relicMult = (rawRockData != null ? rawRockData.relicChanceMultiplier : 1.0f) * relicChanceMult;
                JadeDeityRelic rolledRelic = JadeRelicUtility.TryRollRelicDiscovery(
                    randomSeed ^ 0x77123,
                    (int)zoneId,
                    currentTier != HotspotTier.None || currentHotspot != MiningHotspotType.None,
                    TrophyShowcaseStation.GetRelicModifierLuckBonus() + SeekingForJade.Economy.WorkshopUpgradeStation.GetCharmModifierLuckBonus(),
                    relicMult
                );
                if (rolledRelic != JadeDeityRelic.None)
                {
                    rockComp.ServerConfigureAsDeityRelic(rolledRelic);
                    string relicTitle = JadeRelicUtility.GetDisplayName(rolledRelic);
                    string auraDesc = JadeRelicUtility.GetAuraTitle(rolledRelic);
                    if (IsSpawned)
                    {
                        BroadcastRelicDiscoveryClientRpc(relicTitle, auraDesc);
                    }
                    else
                    {
                        GameHUD.EnsureExists().ShowToast($"MYTHIC DISCOVERY: {relicTitle}! (Trophy Aura: {auraDesc})", true, 5.2f);
                    }
                }

                JadeCompendiumManager.Instance?.ServerRecordRockDiscovery(rockComp, rolledRelic != JadeDeityRelic.None);
            }

            if (currentTier != HotspotTier.None || currentHotspot != MiningHotspotType.None)
            {
                MiningHotspotManager.Instance?.ServerNotifyHotspotMined(this);
            }

            // Ejection force
            Rigidbody rb = spawnedRock != null ? spawnedRock.GetComponent<Rigidbody>() : null;
            if (rb != null)
            {
                Vector3 launchDir = (Vector3.up * 2.0f + UnityEngine.Random.insideUnitSphere * 0.4f).normalized;
                rb.AddForce(launchDir * 3.5f, ForceMode.Impulse);
                rb.AddTorque(UnityEngine.Random.insideUnitSphere * 3.0f, ForceMode.Impulse);
            }

            OnMined?.Invoke();
            return true;
        }

        [ClientRpc]
        private void BroadcastRelicDiscoveryClientRpc(string relicTitle, string auraDesc)
        {
            GameHUD.EnsureExists().ShowToast($"MYTHIC DISCOVERY: {relicTitle}! (Trophy Aura: {auraDesc})", true, 5.2f);
        }

        public string GetPromptText()
        {
            if (!IsZoneUnlocked)
            {
                return $"{ValleyZoneManager.GetZoneDisplayName(zoneId)} Locked — {ValleyZoneManager.GetUnlockRequirementLabel(zoneId)}";
            }

            string lightningTag = IsLightningInfused
                ? $"  [THUNDER-CHARGED · {Mathf.CeilToInt(LightningRemainingSeconds)}s]"
                : "";

            int rem = Mathf.CeilToInt(HotspotRemainingSeconds);
            string tierTag = ActiveHotspotTier switch
            {
                HotspotTier.MythicLeyline => $"  [MYTHIC LEYLINE: +2 Rarity +75% Val + Trait! · {rem}s]",
                HotspotTier.RareSurge => $"  [RARE SURGE: +1 Rarity +45% Val · {rem}s]",
                HotspotTier.CommonGlow => $"  [COMMON GLOW: +25% Val · {rem}s]",
                _ => ""
            };

            if (RemainingCooldown > 0.05f)
            {
                return $"{NodeDisplayName} Depleted — Recharging in {Mathf.CeilToInt(RemainingCooldown)}s";
            }

            return $"[E] Mine {NodeDisplayName} ({ExtractionsRemaining}/{MaxExtractionsPerCycle}){tierTag}{lightningTag}";
        }
    }
}
