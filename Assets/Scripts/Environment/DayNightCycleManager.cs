using System.Collections.Generic;
using SeekingForJade.Economy;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Server-authoritative Day/Night Bazaar cycle (~8 min total: 5 min Day, 3 min Dusk & Night Market),
    /// animating sun/moon directional lighting, sky/ambient tint, courtyard lantern glow,
    /// and a courtyard Time Bell that peers can ring to jump between Day and Night Lantern Market.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public partial class DayNightCycleManager : NetworkBehaviour
    {
        public static DayNightCycleManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private const float DaySegmentStart = 0.25f;   // 06:00
        private const float DaySegmentEnd = 0.77f;     // 18:28
        private const float DayDurationSeconds = 150f; // 2.5 min Day
        private const float NightDurationSeconds = 90f; // 1.5 min Dusk + Night (4 min total/day)

        [Header("Scene Lighting References")]
        [SerializeField] private Light sunLight;
        [SerializeField] private Camera fallbackSkyCamera;

        [Header("Courtyard Time Bell")]
        [SerializeField] private int bellRingCost = 400;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip timeBellSound;

        public int BellRingCost => EffectiveBellRingCost;
        public int EffectiveBellRingCost => WorkshopUpgradeStation.HasMoonlitMerchantTalisman
            ? Mathf.Max(50, bellRingCost / 2)
            : bellRingCost;

        private readonly NetworkVariable<float> netTimeOfDay01 = new(
            0.36f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private float localTimeOfDay01 = 0.36f;
        private float netSyncTimer;
        private float bellCooldownTimer;

        private readonly List<Light> outdoorLanternLights = new();
        private readonly List<float> outdoorLanternBaseIntensities = new();
        private readonly List<Light> hearthFireLights = new();
        private readonly List<float> hearthFireBaseIntensities = new();
        private readonly List<MeshRenderer> outdoorLanternRenderers = new();
        private MaterialPropertyBlock lanternPropBlock;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private bool lanternsCollected;

        private int lastHudMinute = -1;
        private bool lastHudNightState;
        private bool hasPushedInitialHud;

        public float TimeOfDay01 => localTimeOfDay01;
        public bool IsNightMarketActive => localTimeOfDay01 >= 0.79f || localTimeOfDay01 < 0.22f;

        private void Awake()
        {
            Instance = this;
            lanternPropBlock = new MaterialPropertyBlock();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
        }

        private void Start()
        {
            CacheLightsOnce();
            ApplyAtmosphereForTime(localTimeOfDay01);
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            netTimeOfDay01.OnValueChanged += HandleNetTimeChanged;

            if (IsServer)
            {
                netTimeOfDay01.Value = localTimeOfDay01;
            }
            else
            {
                localTimeOfDay01 = netTimeOfDay01.Value;
            }

            OnQuotaNetworkSpawn();
            CacheLightsOnce();
            ApplyAtmosphereForTime(localTimeOfDay01);
        }

        public override void OnNetworkDespawn()
        {
            netTimeOfDay01.OnValueChanged -= HandleNetTimeChanged;
            OnQuotaNetworkDespawn();
            if (Instance == this) Instance = null;
        }

        private void HandleNetTimeChanged(float previousValue, float newValue)
        {
            if (IsServer) return;

            float delta = Mathf.Abs(Mathf.DeltaAngle(localTimeOfDay01 * 360f, newValue * 360f));
            if (delta > 15f)
            {
                localTimeOfDay01 = newValue;
            }
            else
            {
                localTimeOfDay01 = Mathf.Repeat(Mathf.Lerp(localTimeOfDay01, newValue, 0.35f), 1f);
            }
        }

        private void CacheLightsOnce()
        {
            if (sunLight == null)
            {
                Light[] allLights = FindObjectsByType<Light>();
                for (int i = 0; i < allLights.Length; i++)
                {
                    if (allLights[i] != null && allLights[i].type == LightType.Directional)
                    {
                        sunLight = allLights[i];
                        break;
                    }
                }
            }

            if (lanternsCollected) return;
            lanternsCollected = true;
            outdoorLanternLights.Clear();
            outdoorLanternBaseIntensities.Clear();
            hearthFireLights.Clear();
            hearthFireBaseIntensities.Clear();
            outdoorLanternRenderers.Clear();

            Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include);
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null || l.type != LightType.Point) continue;

                string n = l.gameObject.name;
                if (n.Contains("Mine")) continue;

                if (n.Contains("Fire") || n.Contains("Hearth") || n.Contains("Candle"))
                {
                    hearthFireLights.Add(l);
                    hearthFireBaseIntensities.Add(Mathf.Max(1.0f, l.intensity));
                }
                else if (n.Contains("Lantern") || n.Contains("Lamp") || n.Contains("ScaleDesk"))
                {
                    outdoorLanternLights.Add(l);
                    outdoorLanternBaseIntensities.Add(Mathf.Max(1.0f, l.intensity));
                }
            }

            MeshRenderer[] renderers = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer r = renderers[i];
                if (r == null || r.sharedMaterial == null) continue;
                string n = r.gameObject.name;
                if (n.Contains("Mine") || n.Contains("Post") || n.Contains("Arm") || n.Contains("Cap") || n.Contains("Bracket") || n.Contains("Light")) continue;
                if (r.sharedMaterial.name == "M_Stylized_Lantern" && (n.Contains("Lantern") || n.Contains("LampShade")))
                {
                    r.sharedMaterial.EnableKeyword("_EMISSION");
                    outdoorLanternRenderers.Add(r);
                }
            }
        }

        public void RefreshRegisteredLanterns()
        {
            lanternsCollected = false;
            CacheLightsOnce();
            ApplyAtmosphereForTime(localTimeOfDay01);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (bellCooldownTimer > 0f) bellCooldownTimer = Mathf.Max(0f, bellCooldownTimer - dt);

            bool isDayWindow = localTimeOfDay01 >= DaySegmentStart && localTimeOfDay01 < DaySegmentEnd;
            float speedPerSecond = isDayWindow
                ? (DaySegmentEnd - DaySegmentStart) / DayDurationSeconds
                : (1f - (DaySegmentEnd - DaySegmentStart)) / NightDurationSeconds;

            float prevTime01 = localTimeOfDay01;
            bool pauseClock = IsQuotaClockPaused();
            if (!pauseClock)
            {
                localTimeOfDay01 = Mathf.Repeat(localTimeOfDay01 + dt * speedPerSecond, 1f);
            }

            if (IsSpawned && IsServer)
            {
                if (!pauseClock && CrossedMidnight(prevTime01, localTimeOfDay01))
                {
                    ServerAdvanceNewDay();
                }

                netSyncTimer += dt;
                if (netSyncTimer >= 1.0f)
                {
                    netSyncTimer = 0f;
                    netTimeOfDay01.Value = localTimeOfDay01;
                }
            }
            else if (!IsSpawned && !pauseClock && CrossedMidnight(prevTime01, localTimeOfDay01))
            {
                ServerAdvanceNewDay();
            }

            ApplyAtmosphereForTime(localTimeOfDay01);
            PushClockToHud();
            PushQuotaToHudThrottled(dt);
        }

        private void ApplyAtmosphereForTime(float t)
        {
            // Normalized sun elevation: -1 midnight -> 0 dawn/dusk -> +1 noon
            float sunAngleRad = (t - 0.25f) * Mathf.PI * 2f;
            float sunElev = Mathf.Sin(sunAngleRad);
            float dayFactor = Mathf.Clamp01((sunElev + 0.12f) / 0.48f);
            float duskBand = Mathf.Clamp01(1f - Mathf.Abs(sunElev - 0.04f) / 0.28f);

            if (sunLight != null)
            {
                float pitch = Mathf.Lerp(-12f, 56f, Mathf.Clamp01(sunElev * 0.5f + 0.5f));
                if (sunElev < -0.05f)
                {
                    pitch = Mathf.Lerp(18f, 44f, Mathf.Clamp01(-sunElev));
                }
                float yaw = Mathf.Lerp(35f, 325f, t);
                sunLight.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

                Color daySun = new Color(1.00f, 0.96f, 0.88f);
                Color duskSun = new Color(0.98f, 0.62f, 0.34f);
                Color moonTint = new Color(0.42f, 0.52f, 0.78f);

                Color baseSun = Color.Lerp(moonTint, daySun, dayFactor);
                sunLight.color = Color.Lerp(baseSun, duskSun, duskBand * 0.68f);
                sunLight.intensity = Mathf.Lerp(0.24f, 1.35f, dayFactor);
            }

            Color nightAmbient = new Color(0.11f, 0.14f, 0.22f);
            Color duskAmbient = new Color(0.34f, 0.25f, 0.26f);
            Color dayAmbient = new Color(0.45f, 0.48f, 0.52f);
            Color targetAmbient = Color.Lerp(nightAmbient, dayAmbient, dayFactor);
            RenderSettings.ambientLight = Color.Lerp(targetAmbient, duskAmbient, duskBand * 0.55f);

            Color nightSky = new Color(0.06f, 0.08f, 0.14f);
            Color duskSky = new Color(0.44f, 0.26f, 0.28f);
            Color daySky = new Color(0.48f, 0.68f, 0.86f);
            Color targetSky = Color.Lerp(nightSky, daySky, dayFactor);
            targetSky = Color.Lerp(targetSky, duskSky, duskBand * 0.65f);

            RenderSettings.fogColor = targetSky;

            float mistBlend = ValleyWorldEventManager.Instance != null
                ? ValleyWorldEventManager.Instance.GetMistFogBlend01()
                : 0f;
            if (mistBlend > 0.01f)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = Color.Lerp(targetSky, new Color(0.42f, 0.64f, 0.58f), mistBlend * 0.78f);
                RenderSettings.fogDensity = Mathf.Lerp(0.004f, 0.018f, mistBlend);
            }
            else if (RenderSettings.fog)
            {
                RenderSettings.fogDensity = 0.004f;
            }

            Camera activeCam = Camera.main != null ? Camera.main : fallbackSkyCamera;
            if (activeCam != null && activeCam.clearFlags == CameraClearFlags.SolidColor)
            {
                activeCam.backgroundColor = targetSky;
            }

            float nightLanternFactor = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((dayFactor - 0.10f) / 0.48f));
            bool lanternsActive = nightLanternFactor > 0.01f;

            for (int i = 0; i < outdoorLanternLights.Count; i++)
            {
                Light l = outdoorLanternLights[i];
                if (l == null) continue;
                l.intensity = outdoorLanternBaseIntensities[i] * (nightLanternFactor * 1.25f);
                l.enabled = lanternsActive;
            }

            float hearthWeight = Mathf.Lerp(1.25f, 0.55f, dayFactor);
            for (int i = 0; i < hearthFireLights.Count; i++)
            {
                Light l = hearthFireLights[i];
                if (l == null) continue;
                l.intensity = hearthFireBaseIntensities[i] * hearthWeight;
            }

            if (lanternPropBlock == null) lanternPropBlock = new MaterialPropertyBlock();
            Color emissionGlow = Color.Lerp(Color.black, new Color(2.6f, 1.7f, 0.45f), nightLanternFactor);
            lanternPropBlock.SetColor(EmissionColorId, emissionGlow);
            for (int i = 0; i < outdoorLanternRenderers.Count; i++)
            {
                MeshRenderer r = outdoorLanternRenderers[i];
                if (r == null) continue;
                r.SetPropertyBlock(lanternPropBlock);
            }
        }

        private void PushClockToHud()
        {
            int totalMinutes = Mathf.FloorToInt(localTimeOfDay01 * 1440f) % 1440;
            int displayStep = totalMinutes / 5; // refresh badge cleanly every 5 in-game minutes
            bool night = IsNightMarketActive;

            if (hasPushedInitialHud && displayStep == lastHudMinute && night == lastHudNightState)
            {
                return;
            }

            hasPushedInitialHud = true;
            lastHudMinute = displayStep;
            lastHudNightState = night;

            int hours = (displayStep * 5) / 60;
            int mins = (displayStep * 5) % 60;
            string clockLabel = night
                ? $"NIGHT MARKET  ·  {hours:00}:{mins:00}"
                : $"DAYLIGHT  ·  {hours:00}:{mins:00}";

            GameHUD.Instance?.SetTimeOfDay(clockLabel, night);
        }

        public string GetBellPrompt()
        {
            int cost = EffectiveBellRingCost;
            string discountTag = WorkshopUpgradeStation.HasMoonlitMerchantTalisman ? " [50% Moonlit Talisman!]" : "";
            string targetLabel = IsNightMarketActive ? "Morning Daylight" : "Night Lantern Market";
            return $"[E] Ring Bazaar Time Bell (${cost:N0}{discountTag}) — Advance to {targetLabel}";
        }

        public void RingBellLocal()
        {
            if (IsSpawned)
            {
                RequestRingTimeBellServerRpc();
                return;
            }

            int cost = EffectiveBellRingCost;
            PlayerWallet wallet = PlayerWallet.LocalInstance;
            if (wallet == null || !wallet.ServerTrySpendMoney(cost, "Bazaar Time Bell"))
            {
                GameHUD.EnsureExists().ShowToast($"Need ${cost:N0} to ring the Bazaar Time Bell!", false, 3.0f);
                return;
            }

            ServerToggleDayNight();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestRingTimeBellServerRpc(RpcParams rpcParams = default)
        {
            if (bellCooldownTimer > 0f) return;

            int cost = EffectiveBellRingCost;
            ulong senderId = rpcParams.Receive.SenderClientId;
            PlayerWallet callerWallet = PlayerWallet.GetForClient(senderId);
            if (callerWallet == null || !callerWallet.ServerTrySpendMoney(cost, "Bazaar Time Bell"))
            {
                callerWallet?.ServerNotifyToast($"Need ${cost:N0} to ring the Bazaar Time Bell!", false);
                return;
            }

            bellCooldownTimer = 6.0f;
            ServerToggleDayNight();
        }

        private void ServerToggleDayNight()
        {
            float prevTime = localTimeOfDay01;
            bool shiftToNight = !IsNightMarketActive;
            localTimeOfDay01 = shiftToNight ? 0.835f : 0.34f; // 20:02 Night Market or 08:10 Morning

            if (!shiftToNight && prevTime >= 0.5f)
            {
                ServerAdvanceNewDay();
            }

            if (IsSpawned)
            {
                netTimeOfDay01.Value = localTimeOfDay01;
                BroadcastTimeBellClientRpc(shiftToNight);
            }
            else
            {
                PlayBellEffectsLocal(shiftToNight);
            }

            ApplyAtmosphereForTime(localTimeOfDay01);
            PushClockToHud();
        }

        [ClientRpc]
        private void BroadcastTimeBellClientRpc(bool shiftedToNight)
        {
            localTimeOfDay01 = shiftedToNight ? 0.835f : 0.34f;
            ApplyAtmosphereForTime(localTimeOfDay01);
            PushClockToHud();
            PlayBellEffectsLocal(shiftedToNight);
        }

        private void PlayBellEffectsLocal(bool shiftedToNight)
        {
            if (audioSource != null && timeBellSound != null)
            {
                audioSource.PlayOneShot(timeBellSound, 0.92f);
            }

            string msg = shiftedToNight
                ? "NIGHT LANTERN MARKET BEGINS — Shadow Auctions & Lanterns Active!"
                : "MORNING DAWNS OVER JADE VALLEY!";
            GameHUD.EnsureExists().ShowToast(msg, true, 4.2f);
        }

        public void CaptureSaveData(out float savedTime01)
        {
            savedTime01 = localTimeOfDay01;
        }

        public void ServerRestoreState(float savedTime01)
        {
            if (IsSpawned && !IsServer) return;

            localTimeOfDay01 = Mathf.Repeat(savedTime01, 1f);
            if (IsSpawned)
            {
                netTimeOfDay01.Value = localTimeOfDay01;
            }
            ApplyAtmosphereForTime(localTimeOfDay01);
            PushClockToHud();
        }
    }
}
