using System.Collections;
using System.Collections.Generic;
using SeekingForJade.Economy;
using SeekingForJade.UI;
using SeekingForJade.VFX;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    public enum ValleyWorldEventType : byte
    {
        None = 0,
        LightningStrike = 1,
        ValleyTremor = 2,
        MoonlitJadeMist = 3
    }

    /// <summary>
    /// Server-authoritative coordinator for rare elemental valley events
    /// (Lightning Strike, Valley Tremor, Moonlit Jade Mist) and temporary Wandering Motherlode spawns.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class ValleyWorldEventManager : NetworkBehaviour
    {
        public static ValleyWorldEventManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private struct MotherlodeAnchor
        {
            public ValleyZoneId Zone;
            public Vector3 Position;
            public MotherlodeAnchor(ValleyZoneId z, Vector3 p) { Zone = z; Position = p; }
        }

        // Pre-validated obstacle-free clearings across all 4 Valley Zones
        private static readonly MotherlodeAnchor[] ValidatedAnchors =
        {
            new(ValleyZoneId.StarterCourtyard, new Vector3(-6.0f, 0.00f, 8.0f)),
            new(ValleyZoneId.StarterCourtyard, new Vector3(6.0f, 0.00f, -5.5f)),
            new(ValleyZoneId.HpakantRiverbed, new Vector3(-52.0f, 0.67f, 0.0f)),
            new(ValleyZoneId.HighlandMountainQuarry, new Vector3(6.2f, 4.56f, 41.2f)),
            new(ValleyZoneId.HighlandMountainQuarry, new Vector3(2.2f, 5.36f, 49.0f)),
            new(ValleyZoneId.OldMineLaoKeng, new Vector3(31.5f, 0.04f, -2.0f)),
            new(ValleyZoneId.OldMineLaoKeng, new Vector3(31.5f, 0.04f, -0.5f))
        };

        [Header("Scene Links")]
        [SerializeField] private WanderingMotherlodeOutcrop motherlodeOutcrop;

        [Header("Event Cadence (Seconds)")]
        [SerializeField] private float minWorldEventCooldown = 210f;
        [SerializeField] private float maxWorldEventCooldown = 360f;
        [SerializeField] private float minMotherlodeCooldown = 360f;
        [SerializeField] private float maxMotherlodeCooldown = 600f;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip thunderclapSound;
        [SerializeField] private AudioClip tremorSound;
        [SerializeField] private AudioClip mistSound;

        private readonly NetworkVariable<ValleyWorldEventType> netActiveEvent = new(
            ValleyWorldEventType.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<ValleyZoneId> netEventZone = new(
            ValleyZoneId.StarterCourtyard,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<float> netEventRemaining = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );
        private readonly NetworkVariable<FixedString64Bytes> netEventLabel = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private ValleyWorldEventType localActiveEvent = ValleyWorldEventType.None;
        private ValleyZoneId localEventZone = ValleyZoneId.StarterCourtyard;
        private float localEventRemaining;
        private float localEventDuration = 90f;
        private string localEventLabel = "";

        private float nextWorldEventTimer = 95f;
        private float nextMotherlodeTimer = 150f;
        private MiningPile[] cachedPiles;
        private readonly List<MiningPile> pileScratch = new();
        private readonly List<MotherlodeAnchor> anchorScratch = new();
        private int lastHudHash = -1;

        public ValleyWorldEventType ActiveEvent => IsSpawned ? netActiveEvent.Value : localActiveEvent;
        public ValleyZoneId EventZone => IsSpawned ? netEventZone.Value : localEventZone;
        public float EventRemaining => IsSpawned ? netEventRemaining.Value : localEventRemaining;

        private void Awake()
        {
            Instance = this;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.spatialBlend = 0f;
                audioSource.playOnAwake = false;
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                netActiveEvent.Value = localActiveEvent;
                netEventZone.Value = localEventZone;
                netEventRemaining.Value = localEventRemaining;
                netEventLabel.Value = new FixedString64Bytes(localEventLabel ?? "");
            }
            lastHudHash = -1;
            PushBannerToHud();
        }

        public override void OnNetworkDespawn()
        {
            GameHUD.Instance?.SetWorldEventBanner(false, null, null, null, Color.white);
            if (Instance == this) Instance = null;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (Instance == this) Instance = null;
        }

        public bool IsTremorActiveInZone(ValleyZoneId zone)
        {
            return ActiveEvent == ValleyWorldEventType.ValleyTremor && EventZone == zone && EventRemaining > 0f;
        }

        public bool IsMoonlitMistActiveInZone(ValleyZoneId zone)
        {
            return ActiveEvent == ValleyWorldEventType.MoonlitJadeMist && EventZone == zone && EventRemaining > 0f;
        }

        public float GetMistFogBlend01()
        {
            if (ActiveEvent != ValleyWorldEventType.MoonlitJadeMist || EventRemaining <= 0f) return 0f;
            float fadeIn = Mathf.Clamp01((localEventDuration - EventRemaining) / 4.0f);
            float fadeOut = Mathf.Clamp01(EventRemaining / 5.0f);
            return Mathf.Min(fadeIn, fadeOut);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool isServerOrOffline = !IsSpawned || IsServer;

            if (isServerOrOffline)
            {
                float freqMult = TrophyShowcaseStation.GetRelicEventFrequencyMultiplier() *
                                 WorkshopUpgradeStation.GetCharmEventFrequencyMultiplier();

                if (localActiveEvent != ValleyWorldEventType.None)
                {
                    localEventRemaining = Mathf.Max(0f, localEventRemaining - dt);
                    if (IsSpawned) netEventRemaining.Value = localEventRemaining;

                    if (localEventRemaining <= 0f)
                    {
                        ClearActiveEvent();
                    }
                }
                else
                {
                    nextWorldEventTimer -= dt * freqMult;
                    if (nextWorldEventTimer <= 0f)
                    {
                        TriggerRandomWorldEvent();
                        nextWorldEventTimer = Random.Range(minWorldEventCooldown, maxWorldEventCooldown);
                    }
                }

                WanderingMotherlodeOutcrop outcrop = ResolveMotherlodeOutcrop();
                if (outcrop != null && !outcrop.IsActive)
                {
                    nextMotherlodeTimer -= dt * freqMult;
                    if (nextMotherlodeTimer <= 0f)
                    {
                        ValleyZoneId randomZone = PickRandomUnlockedZone();
                        ServerTriggerMotherlode(randomZone);
                        nextMotherlodeTimer = Random.Range(minMotherlodeCooldown, maxMotherlodeCooldown);
                    }
                }
            }

            PushBannerToHud();
        }

        public void ServerTriggerWorldEvent(ValleyWorldEventType evt, ValleyZoneId zone)
        {
            if (IsSpawned && !IsServer) return;
            if (evt == ValleyWorldEventType.None)
            {
                ClearActiveEvent();
                return;
            }

            EnsurePilesCached();
            if (evt == ValleyWorldEventType.LightningStrike)
            {
                MiningPile targetPile = PickRandomPileInZone(zone);
                if (targetPile == null && cachedPiles != null && cachedPiles.Length > 0)
                {
                    targetPile = cachedPiles[0];
                    zone = targetPile.ZoneId;
                }
                if (targetPile == null) return;

                const float duration = 90f;
                targetPile.ServerSetLightningInfused(duration);
                SetActiveEventState(ValleyWorldEventType.LightningStrike, zone, duration, targetPile.NodeDisplayName);

                Vector3 strikePos = targetPile.transform.position + Vector3.up * 0.9f;
                if (IsSpawned) BroadcastLightningStrikeClientRpc(strikePos, targetPile.NodeDisplayName, zone);
                else PlayLightningEffectsLocal(strikePos, targetPile.NodeDisplayName, zone);
            }
            else if (evt == ValleyWorldEventType.ValleyTremor)
            {
                const float duration = 75f;
                SetActiveEventState(ValleyWorldEventType.ValleyTremor, zone, duration, ValleyZoneManager.GetZoneDisplayName(zone));
                if (IsSpawned) BroadcastTremorClientRpc(zone);
                else PlayTremorEffectsLocal(zone);
            }
            else if (evt == ValleyWorldEventType.MoonlitJadeMist)
            {
                const float duration = 90f;
                SetActiveEventState(ValleyWorldEventType.MoonlitJadeMist, zone, duration, ValleyZoneManager.GetZoneDisplayName(zone));
                if (IsSpawned) BroadcastMistClientRpc(zone);
                else PlayMistEffectsLocal(zone);
            }
        }

        public void ServerTriggerMotherlode(ValleyZoneId zone)
        {
            if (IsSpawned && !IsServer) return;

            WanderingMotherlodeOutcrop outcrop = ResolveMotherlodeOutcrop();
            if (outcrop == null) return;

            anchorScratch.Clear();
            for (int i = 0; i < ValidatedAnchors.Length; i++)
            {
                if (ValidatedAnchors[i].Zone == zone)
                {
                    anchorScratch.Add(ValidatedAnchors[i]);
                }
            }
            if (anchorScratch.Count == 0)
            {
                anchorScratch.Add(ValidatedAnchors[0]);
                zone = ValidatedAnchors[0].Zone;
            }

            MotherlodeAnchor chosen = anchorScratch[Random.Range(0, anchorScratch.Count)];
            float duration = Random.Range(95f, 120f);
            outcrop.ServerActivateAt(chosen.Zone, chosen.Position, duration, 4);
        }

        private void TriggerRandomWorldEvent()
        {
            ValleyZoneId zone = PickRandomUnlockedZone();
            bool nightActive = DayNightCycleManager.Instance != null && DayNightCycleManager.Instance.IsNightMarketActive;

            float roll = Random.value;
            ValleyWorldEventType evt;
            if (nightActive && roll < 0.50f)
            {
                evt = ValleyWorldEventType.MoonlitJadeMist;
            }
            else if (roll < 0.45f)
            {
                evt = ValleyWorldEventType.LightningStrike;
            }
            else if (roll < 0.80f)
            {
                evt = ValleyWorldEventType.ValleyTremor;
            }
            else
            {
                evt = ValleyWorldEventType.MoonlitJadeMist;
            }

            ServerTriggerWorldEvent(evt, zone);
        }

        private void SetActiveEventState(ValleyWorldEventType evt, ValleyZoneId zone, float duration, string label)
        {
            localActiveEvent = evt;
            localEventZone = zone;
            localEventRemaining = duration;
            localEventDuration = duration;
            localEventLabel = label ?? "";

            if (IsSpawned)
            {
                netActiveEvent.Value = localActiveEvent;
                netEventZone.Value = localEventZone;
                netEventRemaining.Value = localEventRemaining;
                netEventLabel.Value = new FixedString64Bytes(localEventLabel);
            }
        }

        private void ClearActiveEvent()
        {
            localActiveEvent = ValleyWorldEventType.None;
            localEventRemaining = 0f;
            localEventLabel = "";
            if (IsSpawned)
            {
                netActiveEvent.Value = ValleyWorldEventType.None;
                netEventRemaining.Value = 0f;
                netEventLabel.Value = default;
            }
        }

        private void PushBannerToHud()
        {
            ValleyWorldEventType evt = ActiveEvent;
            WanderingMotherlodeOutcrop mother = ResolveMotherlodeOutcrop();
            bool hasMother = mother != null && mother.IsActive;

            if (evt == ValleyWorldEventType.None && !hasMother)
            {
                if (lastHudHash != 0)
                {
                    lastHudHash = 0;
                    GameHUD.Instance?.SetWorldEventBanner(false, null, null, null, Color.white);
                }
                return;
            }

            int evtSecs = Mathf.CeilToInt(EventRemaining);
            int motherSecs = hasMother ? Mathf.CeilToInt(mother.RemainingSeconds) : 0;
            int motherLeft = hasMother ? mother.ExtractionsLeft : 0;
            string label = IsSpawned ? netEventLabel.Value.ToString() : localEventLabel;

            int hash = System.HashCode.Combine((int)evt, (int)EventZone, evtSecs, hasMother, mother != null ? (int)mother.ZoneId : 0, motherSecs, motherLeft, label);
            if (hash == lastHudHash) return;
            lastHudHash = hash;

            if (evt != ValleyWorldEventType.None)
            {
                string title = evt switch
                {
                    ValleyWorldEventType.LightningStrike => "LIGHTNING STRIKE",
                    ValleyWorldEventType.ValleyTremor => "VALLEY TREMOR",
                    ValleyWorldEventType.MoonlitJadeMist => "MOONLIT JADE MIST",
                    _ => "VALLEY EVENT"
                };

                string details = evt switch
                {
                    ValleyWorldEventType.LightningStrike => $"{label} ({ValleyZoneManager.GetZoneDisplayName(EventZone)}) · Guarantees [Thunder-Charged]",
                    ValleyWorldEventType.ValleyTremor => $"{label} · +1 Rarity Tier & 3x Relic Discovery Odds",
                    _ => $"{label} · High [Moonlit] & [Frost Core] Trait Odds"
                };
                if (hasMother)
                {
                    details += $"  |  Motherlode ({ValleyZoneManager.GetZoneDisplayName(mother.ZoneId)}): {motherLeft} left ({motherSecs}s)";
                }

                Color accent = evt switch
                {
                    ValleyWorldEventType.LightningStrike => new Color(0.62f, 0.54f, 0.96f, 1f),
                    ValleyWorldEventType.ValleyTremor => new Color(0.92f, 0.64f, 0.24f, 1f),
                    _ => new Color(0.42f, 0.88f, 0.72f, 1f)
                };

                GameHUD.EnsureExists().SetWorldEventBanner(true, title, details, $"{evtSecs}s", accent);
            }
            else if (hasMother)
            {
                string zoneName = ValleyZoneManager.GetZoneDisplayName(mother.ZoneId);
                GameHUD.EnsureExists().SetWorldEventBanner(
                    true,
                    "WANDERING MOTHERLODE",
                    $"{zoneName} · {motherLeft} rich extractions remaining (Guaranteed Trait!)",
                    $"{motherSecs}s",
                    new Color(0.32f, 0.85f, 0.56f, 1f)
                );
            }
        }

        private WanderingMotherlodeOutcrop ResolveMotherlodeOutcrop()
        {
            if (motherlodeOutcrop == null)
            {
                motherlodeOutcrop = WanderingMotherlodeOutcrop.Instance != null
                    ? WanderingMotherlodeOutcrop.Instance
                    : FindAnyObjectByType<WanderingMotherlodeOutcrop>(FindObjectsInactive.Include);
            }
            return motherlodeOutcrop;
        }

        private void EnsurePilesCached()
        {
            if (cachedPiles == null || cachedPiles.Length == 0)
            {
                cachedPiles = FindObjectsByType<MiningPile>(FindObjectsInactive.Include);
            }
        }

        private MiningPile PickRandomPileInZone(ValleyZoneId zone)
        {
            EnsurePilesCached();
            pileScratch.Clear();
            for (int i = 0; i < cachedPiles.Length; i++)
            {
                if (cachedPiles[i] != null && cachedPiles[i].ZoneId == zone)
                {
                    pileScratch.Add(cachedPiles[i]);
                }
            }
            return pileScratch.Count > 0 ? pileScratch[Random.Range(0, pileScratch.Count)] : null;
        }

        private static ValleyZoneId PickRandomUnlockedZone()
        {
            ValleyZoneManager zm = ValleyZoneManager.Instance;
            if (zm == null) return ValleyZoneId.StarterCourtyard;

            int unlockedCount = 1;
            if (zm.RiverbedUnlocked) unlockedCount++;
            if (zm.QuarryUnlocked) unlockedCount++;
            if (zm.LaoKengUnlocked) unlockedCount++;

            int pick = Random.Range(0, unlockedCount);
            if (pick == 0) return ValleyZoneId.StarterCourtyard;
            int idx = 1;
            if (zm.RiverbedUnlocked && pick == idx++) return ValleyZoneId.HpakantRiverbed;
            if (zm.QuarryUnlocked && pick == idx++) return ValleyZoneId.HighlandMountainQuarry;
            return ValleyZoneId.OldMineLaoKeng;
        }

        [ClientRpc]
        private void BroadcastLightningStrikeClientRpc(Vector3 strikePos, string nodeName, ValleyZoneId zone)
        {
            PlayLightningEffectsLocal(strikePos, nodeName, zone);
        }

        [ClientRpc]
        private void BroadcastTremorClientRpc(ValleyZoneId zone)
        {
            PlayTremorEffectsLocal(zone);
        }

        [ClientRpc]
        private void BroadcastMistClientRpc(ValleyZoneId zone)
        {
            PlayMistEffectsLocal(zone);
        }

        private void PlayLightningEffectsLocal(Vector3 strikePos, string nodeName, ValleyZoneId zone)
        {
            if (audioSource != null && thunderclapSound != null)
            {
                audioSource.PlayOneShot(thunderclapSound, 0.90f);
            }
            StartCoroutine(LightningBoltVisualRoutine(strikePos));
            RockVFXManager.SpawnSmashImpactVFX(strikePos, Vector3.up);
            GameHUD.EnsureExists().ShowToast(
                $"LIGHTNING STRIKE hit {nodeName} ({ValleyZoneManager.GetZoneDisplayName(zone)})! Mining it guarantees [Thunder-Charged]!",
                true,
                5.0f
            );
        }

        private void PlayTremorEffectsLocal(ValleyZoneId zone)
        {
            if (audioSource != null && tremorSound != null)
            {
                audioSource.PlayOneShot(tremorSound, 0.85f);
            }
            StartCoroutine(TremorCameraShakeRoutine());
            GameHUD.EnsureExists().ShowToast(
                $"VALLEY TREMOR shook {ValleyZoneManager.GetZoneDisplayName(zone)}! +1 Rarity & 3x Relic Odds active!",
                true,
                5.0f
            );
        }

        private void PlayMistEffectsLocal(ValleyZoneId zone)
        {
            if (audioSource != null && mistSound != null)
            {
                audioSource.PlayOneShot(mistSound, 0.80f);
            }
            GameHUD.EnsureExists().ShowToast(
                $"MOONLIT JADE MIST blankets {ValleyZoneManager.GetZoneDisplayName(zone)}! High [Moonlit] & [Frost Core] odds!",
                true,
                5.0f
            );
        }

        private static IEnumerator LightningBoltVisualRoutine(Vector3 impactPos)
        {
            GameObject boltGo = new GameObject("VFX_WorldLightningBolt");
            LineRenderer lr = boltGo.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 8;
            lr.startWidth = 0.22f;
            lr.endWidth = 0.08f;
            Shader s = SeekingForJade.Core.RuntimeAssetRegistry.GetShader("Universal Render Pipeline/Unlit")
                ?? SeekingForJade.Core.RuntimeAssetRegistry.GetShader("Universal Render Pipeline/Lit");
            Material mat = new Material(s);
            mat.SetColor("_BaseColor", new Color(0.74f, 0.68f, 1.0f, 1.0f));
            lr.material = mat;

            Vector3 topPos = impactPos + Vector3.up * 26f;
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f;
                Vector3 p = Vector3.Lerp(topPos, impactPos, t);
                if (i > 0 && i < 7)
                {
                    p += new Vector3(Random.Range(-1.1f, 1.1f), 0f, Random.Range(-1.1f, 1.1f));
                }
                lr.SetPosition(i, p);
            }

            GameObject flashGo = new GameObject("LightningFlash");
            flashGo.transform.position = impactPos + Vector3.up * 2.2f;
            Light flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 16f;
            flash.intensity = 6.5f;
            flash.color = new Color(0.68f, 0.62f, 1.0f);
            flash.shadows = LightShadows.None;

            float elapsed = 0f;
            while (elapsed < 0.42f)
            {
                elapsed += Time.deltaTime;
                float a = 1f - (elapsed / 0.42f);
                flash.intensity = 6.5f * a;
                lr.widthMultiplier = a;
                yield return null;
            }

            Destroy(flashGo);
            Destroy(mat);
            Destroy(boltGo);
        }

        private static IEnumerator TremorCameraShakeRoutine()
        {
            Camera cam = Camera.main;
            if (cam == null) yield break;

            Transform camTf = cam.transform;
            Vector3 originLocal = camTf.localPosition;
            float elapsed = 0f;
            const float shakeDur = 1.6f;

            while (elapsed < shakeDur)
            {
                elapsed += Time.deltaTime;
                float amp = Mathf.Lerp(0.055f, 0f, elapsed / shakeDur);
                camTf.localPosition = originLocal + new Vector3(
                    Random.Range(-amp, amp),
                    Random.Range(-amp * 0.6f, amp * 0.6f),
                    0f
                );
                yield return null;
            }

            camTf.localPosition = originLocal;
        }
    }
}
