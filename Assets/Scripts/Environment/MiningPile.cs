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

    public class MiningPile : NetworkBehaviour
    {
        private static readonly int BaseColorShaderId = Shader.PropertyToID("_BaseColor");
        private static readonly Color ValueSurgeColor = new(0.84f, 0.64f, 0.16f);
        private static readonly Color LuckyVeinColor = new(0.16f, 0.78f, 0.44f);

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

        private MiningHotspotType localHotspotType = MiningHotspotType.None;
        private MaterialPropertyBlock crystalPropertyBlock;
        private Vector3 beaconBaseLocalPos;
        private bool hasCachedBeaconPos;

        public ValleyZoneId ZoneId => zoneId;
        public string NodeDisplayName => string.IsNullOrEmpty(nodeDisplayName) ? "Raw Rock Outcrop" : nodeDisplayName;
        public MiningHotspotType ActiveHotspot => IsSpawned ? netHotspotType.Value : localHotspotType;
        public bool IsZoneUnlocked => ValleyZoneManager.Instance == null || ValleyZoneManager.Instance.IsZoneUnlocked(zoneId);
        public bool IsReady => IsZoneUnlocked;
        public float RemainingCooldown => 0f;

        public event Action OnMined;

        private void Awake()
        {
            crystalPropertyBlock = new MaterialPropertyBlock();
            if (hotspotBeaconRoot != null)
            {
                beaconBaseLocalPos = hotspotBeaconRoot.transform.localPosition;
                hasCachedBeaconPos = true;
            }
            ApplyHotspotVisual(ActiveHotspot);
        }

        public override void OnNetworkSpawn()
        {
            netHotspotType.OnValueChanged += HandleHotspotChanged;

            if (IsServer)
            {
                netHotspotType.Value = localHotspotType;
            }
            else
            {
                localHotspotType = netHotspotType.Value;
            }

            ApplyHotspotVisual(ActiveHotspot);
        }

        public override void OnNetworkDespawn()
        {
            netHotspotType.OnValueChanged -= HandleHotspotChanged;
        }

        private void HandleHotspotChanged(MiningHotspotType previousValue, MiningHotspotType newValue)
        {
            localHotspotType = newValue;
            ApplyHotspotVisual(newValue);
        }

        private void Update()
        {
            if (hotspotBeaconRoot == null || !hotspotBeaconRoot.activeSelf) return;

            if (!hasCachedBeaconPos)
            {
                beaconBaseLocalPos = hotspotBeaconRoot.transform.localPosition;
                hasCachedBeaconPos = true;
            }

            float bob = Mathf.Sin(Time.time * 2.4f) * 0.10f;
            hotspotBeaconRoot.transform.localPosition = beaconBaseLocalPos + Vector3.up * bob;
            hotspotBeaconRoot.transform.Rotate(Vector3.up, Time.deltaTime * 42f, Space.Self);
        }

        public void ServerSetHotspot(MiningHotspotType type)
        {
            if (IsSpawned && !IsServer) return;

            localHotspotType = type;
            if (IsSpawned)
            {
                netHotspotType.Value = type;
            }

            ApplyHotspotVisual(type);
        }

        private void ApplyHotspotVisual(MiningHotspotType type)
        {
            bool active = type != MiningHotspotType.None;
            if (hotspotBeaconRoot != null)
            {
                hotspotBeaconRoot.SetActive(active);
            }

            if (!active) return;

            Color tint = type == MiningHotspotType.LuckyVein ? LuckyVeinColor : ValueSurgeColor;

            if (hotspotBeaconLight != null)
            {
                hotspotBeaconLight.color = tint;
                hotspotBeaconLight.intensity = 3.4f;
                hotspotBeaconLight.range = 4.6f;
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
            if (!IsZoneUnlocked) return false;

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

            if (spawnedRock != null && spawnedRock.TryGetComponent<ProceduralRock>(out var rockComp))
            {
                if (currentHotspot == MiningHotspotType.ValueSurge)
                {
                    rockComp.ServerApplyHotspotBonus(boostRarity: false, extraValueMultiplier: 1.35f);
                }
                else if (currentHotspot == MiningHotspotType.LuckyVein)
                {
                    rockComp.ServerApplyHotspotBonus(boostRarity: true, extraValueMultiplier: 1.0f);
                }

                float relicMult = rawRockData != null ? rawRockData.relicChanceMultiplier : 1.0f;
                JadeDeityRelic rolledRelic = JadeRelicUtility.TryRollRelicDiscovery(
                    randomSeed ^ 0x77123,
                    (int)zoneId,
                    currentHotspot != MiningHotspotType.None,
                    TrophyShowcaseStation.GetRelicModifierLuckBonus(),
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

            if (currentHotspot != MiningHotspotType.None)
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

            return ActiveHotspot switch
            {
                MiningHotspotType.ValueSurge => $"[E] Mine {NodeDisplayName}  [HOTSPOT: +35% Value!]",
                MiningHotspotType.LuckyVein => $"[E] Mine {NodeDisplayName}  [HOTSPOT: +1 Rarity Tier!]",
                _ => $"[E] Mine {NodeDisplayName}"
            };
        }
    }
}
