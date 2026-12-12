using SeekingForJade.Core;
using SeekingForJade.Environment;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeekingForJade.Economy
{
    /// <summary>
    /// Final Endgame Objective stationed inside Zone 4 (Old Mine Lao Keng).
    /// Players must accumulate $25,000 and possess at least 1 Mythic Deity Relic
    /// (carried in hand or mounted on the Trophy Showcase Stand) to board the Escape Minecart and win.
    /// </summary>
    public class EscapeMinecartStation : MonoBehaviour
    {
        public const int EscapeCashCost = 25000;
        public static readonly Vector3 StationWorldPosition = new Vector3(42.0f, 0.08f, 2.8f);

        public static EscapeMinecartStation Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private Transform beaconDiamond;
        private AudioSource sfxSource;
        private AudioClip victoryClip;

        public static EscapeMinecartStation EnsureExists()
        {
            if (Instance != null) return Instance;

            EscapeMinecartStation existing = FindAnyObjectByType<EscapeMinecartStation>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("EscapeMinecartStation");
            go.transform.position = StationWorldPosition;
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Instance = go.AddComponent<EscapeMinecartStation>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SetupAudio();
            BuildVisuals();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (beaconDiamond != null)
            {
                float bob = Mathf.Sin(Time.time * 2.6f) * 0.14f;
                beaconDiamond.localPosition = new Vector3(0f, 2.55f + bob, 0f);
                beaconDiamond.Rotate(0f, 55f * Time.deltaTime, 0f, Space.Self);
            }
        }

        public static bool HasAnyRelicReady(ProceduralRock carriedRock)
        {
            if (carriedRock != null && carriedRock.IsDeityRelic) return true;

            return TrophyShowcaseStation.HasMountedRelic(JadeDeityRelic.JadeDragonSeal) ||
                   TrophyShowcaseStation.HasMountedRelic(JadeDeityRelic.CelestialLotusOrb) ||
                   TrophyShowcaseStation.HasMountedRelic(JadeDeityRelic.EmperorsPhoenixFan);
        }

        public static int GetAvailableCash()
        {
            PlayerWallet local = PlayerWallet.LocalInstance != null
                ? PlayerWallet.LocalInstance
                : FindAnyObjectByType<PlayerWallet>();
            return local != null ? local.Cash : 0;
        }

        public string GetPromptText(ProceduralRock carriedRock)
        {
            int cash = GetAvailableCash();
            bool hasCash = cash >= EscapeCashCost;
            bool hasRelic = HasAnyRelicReady(carriedRock);

            if (hasCash && hasRelic)
            {
                return $"[E] BOARD ESCAPE MINECART — Pay ${EscapeCashCost:N0} & Escape Jade Valley! (VICTORY)";
            }

            string cashPart = hasCash
                ? $"${EscapeCashCost:N0} [OK]"
                : $"${EscapeCashCost:N0} (Have ${cash:N0})";
            string relicPart = hasRelic
                ? "Deity Relic [OK]"
                : "1 Deity Relic (Carry or Showcase)";

            return $"Escape Minecart · Need: {cashPart} + {relicPart}";
        }

        public void TryTriggerEscape(PlayerInteraction player, ProceduralRock carriedRock)
        {
            int cash = GetAvailableCash();
            bool hasCash = cash >= EscapeCashCost;
            bool hasRelic = HasAnyRelicReady(carriedRock);

            if (!hasCash || !hasRelic)
            {
                string missing = !hasCash && !hasRelic
                    ? $"Need ${EscapeCashCost:N0} and at least 1 Deity Relic (carried or showcased) to escape!"
                    : (!hasCash
                        ? $"Need ${EscapeCashCost:N0} (Have ${cash:N0}) to buy passage out of Jade Valley!"
                        : "Bring or showcase at least 1 Mythic Deity Relic (Lotus Orb, Dragon Seal, or Phoenix Fan) to escape!");
                GameHUD.EnsureExists().ShowToast(missing, false, 4.2f);
                return;
            }

            // Deduct escape passage cost
            PlayerWallet wallet = PlayerWallet.LocalInstance != null
                ? PlayerWallet.LocalInstance
                : FindAnyObjectByType<PlayerWallet>();
            wallet?.ServerTrySpendMoney(EscapeCashCost, "Escape Minecart Passage");

            if (sfxSource != null && victoryClip != null)
            {
                sfxSource.PlayOneShot(victoryClip, Mathf.Clamp01(GameSettingsManager.SfxVolume) * 0.8f);
            }

            // Gather victory run stats
            int daysSurvived = DayNightCycleManager.Instance != null ? DayNightCycleManager.Instance.CurrentDayNumber : 1;
            int quotasPaid = DayNightCycleManager.Instance != null ? DayNightCycleManager.Instance.QuotasPaidCount : 0;
            int lifetimeEarnings = PlayerProgression.LocalInstance != null ? PlayerProgression.LocalInstance.LifetimeEarnings : cash;

            int relicsCount = 0;
            if (TrophyShowcaseStation.HasMountedRelic(JadeDeityRelic.JadeDragonSeal)) relicsCount++;
            if (TrophyShowcaseStation.HasMountedRelic(JadeDeityRelic.CelestialLotusOrb)) relicsCount++;
            if (TrophyShowcaseStation.HasMountedRelic(JadeDeityRelic.EmperorsPhoenixFan)) relicsCount++;
            if (carriedRock != null && carriedRock.IsDeityRelic && relicsCount == 0) relicsCount = 1;

            GameMenuController.Instance?.ShowVictoryScreen(daysSurvived, quotasPaid, lifetimeEarnings, Mathf.Max(1, relicsCount));
        }

        // =========================================================================
        // PROCEDURAL LOW-POLY ESCAPE MINECART & BEACON
        // =========================================================================

        private void BuildVisuals()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");

            Material darkWood = CreateMat(urpLit, new Color(0.28f, 0.19f, 0.11f), 0.2f);
            Material ironMat = CreateMat(urpLit, new Color(0.26f, 0.28f, 0.30f), 0.55f);
            Material goldMat = CreateMat(urpLit, new Color(0.80f, 0.64f, 0.22f), 0.7f, new Color(0.32f, 0.24f, 0.06f));
            Material emeraldGlow = CreateMat(urpLit, new Color(0.18f, 0.78f, 0.48f), 0.75f, new Color(0.14f, 0.65f, 0.38f));

            // Interaction collider
            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.75f, 0f);
            col.size = new Vector3(2.2f, 1.5f, 1.4f);

            // Short steel rail spur under the escape cart
            MakeBox("Rail_N", new Vector3(0f, 0.04f, 0.44f), new Vector3(3.6f, 0.08f, 0.08f), ironMat);
            MakeBox("Rail_S", new Vector3(0f, 0.04f, -0.44f), new Vector3(3.6f, 0.08f, 0.08f), ironMat);
            for (int i = -2; i <= 2; i++)
            {
                MakeBox($"Sleeper_{i}", new Vector3(i * 0.75f, 0.01f, 0f), new Vector3(0.16f, 0.05f, 1.25f), darkWood);
            }

            // Minecart chassis & golden-trimmed body
            MakeBox("CartBase", new Vector3(0f, 0.34f, 0f), new Vector3(1.75f, 0.14f, 1.05f), ironMat);
            MakeBox("CartSide_N", new Vector3(0f, 0.72f, 0.48f), new Vector3(1.82f, 0.66f, 0.10f), darkWood);
            MakeBox("CartSide_S", new Vector3(0f, 0.72f, -0.48f), new Vector3(1.82f, 0.66f, 0.10f), darkWood);
            MakeBox("CartEnd_W", new Vector3(-0.86f, 0.72f, 0f), new Vector3(0.10f, 0.66f, 1.05f), darkWood);
            MakeBox("CartEnd_E", new Vector3(0.86f, 0.72f, 0f), new Vector3(0.10f, 0.66f, 1.05f), darkWood);

            // Golden escape trim rails
            MakeBox("GoldTrim_N", new Vector3(0f, 1.08f, 0.48f), new Vector3(1.88f, 0.08f, 0.13f), goldMat);
            MakeBox("GoldTrim_S", new Vector3(0f, 1.08f, -0.48f), new Vector3(1.88f, 0.08f, 0.13f), goldMat);

            // 4 iron wheels
            MakeBox("Wheel_FL", new Vector3(0.55f, 0.22f, 0.50f), new Vector3(0.32f, 0.32f, 0.10f), ironMat);
            MakeBox("Wheel_FR", new Vector3(0.55f, 0.22f, -0.50f), new Vector3(0.32f, 0.32f, 0.10f), ironMat);
            MakeBox("Wheel_BL", new Vector3(-0.55f, 0.22f, 0.50f), new Vector3(0.32f, 0.32f, 0.10f), ironMat);
            MakeBox("Wheel_BR", new Vector3(-0.55f, 0.22f, -0.50f), new Vector3(0.32f, 0.32f, 0.10f), ironMat);

            // Headlamp lantern on the front of the cart
            MakeBox("Headlamp", new Vector3(-0.96f, 0.85f, 0f), new Vector3(0.18f, 0.22f, 0.22f), goldMat);

            // Floating rotating emerald-gold beacon diamond above the cart
            GameObject diamond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            diamond.name = "EscapeBeaconDiamond";
            diamond.transform.SetParent(transform, false);
            diamond.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            diamond.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            diamond.transform.localScale = new Vector3(0.36f, 0.36f, 0.36f);
            if (diamond.TryGetComponent<Collider>(out var dc)) Destroy(dc);
            if (diamond.TryGetComponent<MeshRenderer>(out var dmr))
            {
                dmr.sharedMaterial = emeraldGlow;
                dmr.shadowCastingMode = ShadowCastingMode.Off;
            }
            beaconDiamond = diamond.transform;

            // Warm emerald-gold beacon light
            GameObject lightObj = new GameObject("EscapeBeaconLight");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.45f, 0.95f, 0.65f);
            l.intensity = 4.2f;
            l.range = 9.0f;
            l.shadows = LightShadows.None;
        }

        private void MakeBox(string partName, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = partName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (go.TryGetComponent<Collider>(out var c)) Destroy(c);
            if (go.TryGetComponent<MeshRenderer>(out var mr))
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.On;
            }
        }

        private static Material CreateMat(Shader shader, Color baseColor, float smoothness, Color? emission = null)
        {
            Material m = new Material(shader);
            m.color = baseColor;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            return m;
        }

        private void SetupAudio()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.spatialBlend = 0f;
            sfxSource.playOnAwake = false;

            const int sr = 22050;
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
            float dur = 0.85f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            float noteDur = dur / notes.Length;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sr;
                int idx = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t / noteDur));
                float lt = t - idx * noteDur;
                float env = Mathf.Exp(-lt * 6.5f) * Mathf.Clamp01(lt / 0.01f);
                float f = notes[idx];
                data[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.25f) * env * 0.5f;
            }

            victoryClip = AudioClip.Create("VictoryFanfare", samples, 1, sr, false);
            victoryClip.SetData(data, 0);
        }
    }
}
