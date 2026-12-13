using System.Collections;
using SeekingForJade.Economy;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.VFX
{
    /// <summary>
    /// Server-authoritative launcher for co-op Celebration Jade Fireworks.
    /// Consumes shared firework charges from CuriositiesShop and broadcasts crisp low-poly URP bursts.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class JadeFireworkLauncher : NetworkBehaviour
    {
        public static JadeFireworkLauncher Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Audio")]
        [SerializeField] private AudioClip launchWhistleSound;
        [SerializeField] private AudioClip explosionBoomSound;

        private float lastLaunchServerTime = -10f;
        private int variantCounter = 0;

        private static Mesh cachedSparkMesh;
        private static readonly System.Collections.Generic.Dictionary<int, Material> cachedSparkMaterials = new System.Collections.Generic.Dictionary<int, Material>();

        private void Awake()
        {
            if (Instance == null || Instance == this)
            {
                Instance = this;
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void TryLaunchFireworkLocal(Vector3 origin, Vector3 aimForward)
        {
            if (IsSpawned)
            {
                RequestLaunchFireworkServerRpc(origin, aimForward);
            }
            else
            {
                ServerLaunchFirework(origin, aimForward, 0, "Artisan", isNetworked: false);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        public void RequestLaunchFireworkServerRpc(Vector3 origin, Vector3 aimForward, RpcParams rpcParams = default)
        {
            ulong senderId = rpcParams.Receive.SenderClientId;
            string senderLabel = senderId == NetworkManager.ServerClientId ? "Host" : $"Player #{senderId + 1}";
            ServerLaunchFirework(origin, aimForward, senderId, senderLabel, isNetworked: true);
        }

        private void ServerLaunchFirework(Vector3 origin, Vector3 aimForward, ulong senderId, string senderLabel, bool isNetworked)
        {
            if (Time.unscaledTime - lastLaunchServerTime < 0.65f)
            {
                return;
            }

            CuriositiesShop shop = CuriositiesShop.Instance;
            if (shop == null || !shop.ServerTryConsumeFireworkCharge())
            {
                PlayerWallet.GetForClient(senderId)?.ServerNotifyToast(
                    "No Jade Fireworks left — buy a pack at the Curiosities Stall!",
                    false
                );
                return;
            }

            lastLaunchServerTime = Time.unscaledTime;
            byte variant = (byte)(variantCounter++ % 3);

            Vector3 safeForward = new Vector3(aimForward.x, 0f, aimForward.z);
            if (safeForward.sqrMagnitude < 0.01f) safeForward = Vector3.forward;
            safeForward.Normalize();

            if (isNetworked)
            {
                LaunchFireworkClientRpc(origin, safeForward, variant, senderLabel, shop.CurrentFireworkCharges);
            }
            else
            {
                SpawnFireworkEffectLocal(origin, safeForward, variant);
                GameHUD.EnsureExists().ShowToast($"Jade Firework launched! ({shop.CurrentFireworkCharges} left)", true, 2.6f);
            }
        }

        [ClientRpc]
        private void LaunchFireworkClientRpc(Vector3 origin, Vector3 forward, byte variant, string launcherLabel, int remainingCharges)
        {
            SpawnFireworkEffectLocal(origin, forward, variant);
            GameHUD.EnsureExists().ShowToast($"{launcherLabel} launched a Jade Firework! ({remainingCharges} left)", true, 2.6f);
        }

        public static void SpawnMiniCelebrationBurst(Vector3 burstPos)
        {
            GameObject burstObj = new GameObject("HoopMiniFirework");
            burstObj.transform.position = burstPos;
            FireworkRocketRunner runner = burstObj.AddComponent<FireworkRocketRunner>();
            runner.InitializeMiniBurst(
                GetSharedSparkMesh(),
                Instance != null ? Instance.explosionBoomSound : null
            );
        }

        private void SpawnFireworkEffectLocal(Vector3 origin, Vector3 forward, byte variant)
        {
            GameObject rocketObj = new GameObject($"JadeFirework_{variant}");
            rocketObj.transform.position = origin + Vector3.up * 0.45f;

            FireworkRocketRunner runner = rocketObj.AddComponent<FireworkRocketRunner>();
            runner.Initialize(
                origin + Vector3.up * 0.45f,
                forward,
                variant,
                GetSharedSparkMesh(),
                launchWhistleSound,
                explosionBoomSound
            );
        }

        private static Mesh GetSharedSparkMesh()
        {
            if (cachedSparkMesh != null) return cachedSparkMesh;

            GameObject tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (tempCube.TryGetComponent<MeshFilter>(out var mf))
            {
                cachedSparkMesh = mf.sharedMesh;
            }
            Destroy(tempCube);
            return cachedSparkMesh;
        }

        private static Material GetSharedSparkMaterial(Color glowColor)
        {
            int key = Mathf.RoundToInt(glowColor.r * 255f) << 16 | Mathf.RoundToInt(glowColor.g * 255f) << 8 | Mathf.RoundToInt(glowColor.b * 255f);
            if (cachedSparkMaterials.TryGetValue(key, out Material existing) && existing != null)
            {
                return existing;
            }

            Shader shader = SeekingForJade.Core.RuntimeAssetRegistry.GetShader("Universal Render Pipeline/Unlit")
                ?? SeekingForJade.Core.RuntimeAssetRegistry.GetShader("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Sprites/Default");

            Material mat = shader != null ? new Material(shader) : null;
            if (mat != null)
            {
                Color hdrColor = glowColor * 1.65f;
                hdrColor.a = 1f;
                mat.SetColor("_BaseColor", hdrColor);
                mat.SetColor("_Color", hdrColor);
                cachedSparkMaterials[key] = mat;
            }
            return mat;
        }

        private sealed class FireworkRocketRunner : MonoBehaviour
        {
            public void InitializeMiniBurst(Mesh sparkMesh, AudioClip boomClip)
            {
                StartCoroutine(RunMiniBurstRoutine(sparkMesh, boomClip));
            }

            public void Initialize(
                Vector3 startPos,
                Vector3 forward,
                byte variant,
                Mesh sparkMesh,
                AudioClip whistleClip,
                AudioClip boomClip)
            {
                StartCoroutine(RunFireworkRoutine(startPos, forward, variant, sparkMesh, whistleClip, boomClip));
            }

            private IEnumerator RunMiniBurstRoutine(Mesh sparkMesh, AudioClip boomClip)
            {
                Material emeraldMat = GetSharedSparkMaterial(new Color(0.24f, 0.92f, 0.54f, 1f));
                Material goldMat = GetSharedSparkMaterial(new Color(0.95f, 0.78f, 0.24f, 1f));

                if (boomClip != null)
                {
                    AudioSource src = gameObject.AddComponent<AudioSource>();
                    src.spatialBlend = 1.0f;
                    src.minDistance = 4.0f;
                    src.maxDistance = 40.0f;
                    src.playOnAwake = false;
                    src.PlayOneShot(boomClip, 0.55f);
                }

                ParticleSystem mainPs = CreateParticleEmitter("HoopBurst", transform, sparkMesh, emeraldMat, 0.14f, 0.95f, loopTrail: false);
                var mainCfg = mainPs.main;
                mainCfg.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.2f);
                mainPs.Emit(24);

                ParticleSystem accentPs = CreateParticleEmitter("HoopGold", transform, sparkMesh, goldMat, 0.11f, 0.85f, loopTrail: false);
                var accentCfg = accentPs.main;
                accentCfg.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.4f);
                accentPs.Emit(14);

                GameObject flashObj = new GameObject("HoopFlash");
                flashObj.transform.SetParent(transform, false);
                Light l = flashObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.28f, 0.92f, 0.58f, 1f);
                l.intensity = 4.5f;
                l.range = 8f;
                l.shadows = LightShadows.None;

                float elapsed = 0f;
                while (elapsed < 0.35f)
                {
                    elapsed += Time.deltaTime;
                    float k = 1f - Mathf.Clamp01(elapsed / 0.35f);
                    if (l != null) l.intensity = 4.5f * k * k;
                    yield return null;
                }
                if (l != null) l.intensity = 0f;

                yield return new WaitForSeconds(1.25f);
                Destroy(gameObject);
            }

            private IEnumerator RunFireworkRoutine(
                Vector3 startPos,
                Vector3 forward,
                byte variant,
                Mesh sparkMesh,
                AudioClip whistleClip,
                AudioClip boomClip)
            {
                Color primaryColor;
                Color accentColor;
                switch (variant % 3)
                {
                    case 1:
                        primaryColor = new Color(0.68f, 0.46f, 0.96f, 1f); // Lavender Jade
                        accentColor = new Color(0.32f, 0.92f, 0.64f, 1f);
                        break;
                    case 2:
                        primaryColor = new Color(0.95f, 0.78f, 0.24f, 1f); // Golden Dragon
                        accentColor = new Color(0.28f, 0.88f, 0.56f, 1f);
                        break;
                    default:
                        primaryColor = new Color(0.24f, 0.92f, 0.54f, 1f); // Imperial Emerald
                        accentColor = new Color(0.96f, 0.80f, 0.28f, 1f);
                        break;
                }

                Material primaryMat = GetSharedSparkMaterial(primaryColor);
                Material accentMat = GetSharedSparkMaterial(accentColor);

                // Glowing rocket head capsule
                GameObject rocketVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rocketVisual.name = "CometHead";
                rocketVisual.transform.SetParent(transform, false);
                rocketVisual.transform.localScale = new Vector3(0.16f, 0.34f, 0.16f);
                if (rocketVisual.TryGetComponent<Collider>(out var col)) Destroy(col);
                if (rocketVisual.TryGetComponent<MeshRenderer>(out var mr) && primaryMat != null)
                {
                    mr.sharedMaterial = primaryMat;
                }

                // Trailing sparks
                ParticleSystem trailPs = CreateParticleEmitter("TrailSparks", transform, sparkMesh, primaryMat, 0.14f, 0.45f, loopTrail: true);

                // Spatial audio source
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.spatialBlend = 1.0f;
                src.minDistance = 8.0f;
                src.maxDistance = 95.0f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.playOnAwake = false;
                if (whistleClip != null)
                {
                    src.PlayOneShot(whistleClip, 0.85f);
                }

                Vector3 apex = startPos + Vector3.up * 13.5f + forward * 2.5f;
                const float ascendDuration = 0.85f;
                float elapsed = 0f;

                while (elapsed < ascendDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / ascendDuration);
                    float eased = 1f - (1f - t) * (1f - t);
                    transform.position = Vector3.Lerp(startPos, apex, eased);
                    yield return null;
                }

                // Apex detonation
                transform.position = apex;
                if (trailPs != null)
                {
                    trailPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
                Destroy(rocketVisual);

                if (boomClip != null)
                {
                    src.PlayOneShot(boomClip, 0.95f);
                }

                ParticleSystem burstMain = CreateParticleEmitter("JadeBurst", transform, sparkMesh, primaryMat, 0.22f, 1.55f, loopTrail: false);
                burstMain.Emit(65);

                ParticleSystem burstHalo = CreateParticleEmitter("GoldHalo", transform, sparkMesh, accentMat, 0.18f, 1.15f, loopTrail: false);
                var haloShape = burstHalo.shape;
                haloShape.shapeType = ParticleSystemShapeType.Circle;
                haloShape.radius = 0.25f;
                burstHalo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                burstHalo.Emit(32);

                GameObject flashObj = new GameObject("DetonationLight");
                flashObj.transform.SetParent(transform, false);
                Light flashLight = flashObj.AddComponent<Light>();
                flashLight.type = LightType.Point;
                flashLight.color = primaryColor;
                flashLight.intensity = 9.0f;
                flashLight.range = 24f;
                flashLight.shadows = LightShadows.None;

                const float flashFade = 0.48f;
                float fadeElapsed = 0f;
                while (fadeElapsed < flashFade)
                {
                    fadeElapsed += Time.deltaTime;
                    float k = 1f - Mathf.Clamp01(fadeElapsed / flashFade);
                    if (flashLight != null) flashLight.intensity = 9.0f * k * k;
                    yield return null;
                }
                if (flashLight != null) flashLight.intensity = 0f;

                yield return new WaitForSeconds(2.5f);
                Destroy(gameObject);
            }

            private static ParticleSystem CreateParticleEmitter(
                string emitterName,
                Transform parent,
                Mesh sparkMesh,
                Material sparkMat,
                float size,
                float lifetime,
                bool loopTrail)
            {
                GameObject psObj = new GameObject(emitterName);
                psObj.transform.SetParent(parent, false);
                ParticleSystem ps = psObj.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.playOnAwake = false;
                main.loop = loopTrail;
                main.duration = loopTrail ? 1.0f : lifetime;
                main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
                main.startSpeed = loopTrail
                    ? new ParticleSystem.MinMaxCurve(0.8f, 2.4f)
                    : new ParticleSystem.MinMaxCurve(6.5f, 15.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
                main.startRotation3D = true;
                main.gravityModifier = loopTrail ? 0.1f : 0.42f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = ps.emission;
                emission.enabled = loopTrail;
                if (loopTrail)
                {
                    emission.rateOverTime = 45f;
                }

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = loopTrail ? ParticleSystemShapeType.Cone : ParticleSystemShapeType.Sphere;
                shape.radius = loopTrail ? 0.08f : 0.35f;

                var sizeOverLife = ps.sizeOverLifetime;
                sizeOverLife.enabled = true;
                AnimationCurve shrinkCurve = new AnimationCurve(
                    new Keyframe(0f, 1f),
                    new Keyframe(0.75f, 0.7f),
                    new Keyframe(1f, 0f)
                );
                sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, shrinkCurve);

                if (psObj.TryGetComponent<ParticleSystemRenderer>(out var pr))
                {
                    if (sparkMesh != null)
                    {
                        pr.renderMode = ParticleSystemRenderMode.Mesh;
                        pr.mesh = sparkMesh;
                    }
                    if (sparkMat != null)
                    {
                        pr.sharedMaterial = sparkMat;
                    }
                }

                if (loopTrail)
                {
                    ps.Play();
                }

                return ps;
            }
        }
    }
}
