using System.Text;
using SeekingForJade.Audio;
using SeekingForJade.Economy;
using SeekingForJade.Environment;
using SeekingForJade.UI;
using SeekingForJade.VFX;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SeekingForJade.Player
{
    public enum ArtisanCostumeType : byte
    {
        None = 0,
        SilkCap = 1,
        MinerHelmet = 2,
        AppraiserLoupe = 3,
        TycoonRobe = 4
    }

    /// <summary>
    /// Synchronizes Milestone 9 co-op gold sinks per player: foot-anchored Size Elixirs (0.45x / 1.0x / 1.65x),
    /// Vivox Proximity Megaphone prop + voice boost, Jade Firework trigger, and Avatar Costumes.
    /// </summary>
    public class PlayerToysController : NetworkBehaviour
    {
        public const float ScaleTiny = 0.45f;
        public const float ScaleNormal = 1.0f;
        public const float ScaleGiant = 1.65f;

        public static PlayerToysController LocalInstance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            LocalInstance = null;
        }

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip elixirSound;
        [SerializeField] private AudioClip megaphoneClickSound;
        [SerializeField] private AudioClip footstepSound;

        private readonly NetworkVariable<float> netTargetScale = new(
            ScaleNormal,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

        private readonly NetworkVariable<byte> netEquippedCostume = new(
            (byte)ArtisanCostumeType.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

        private readonly NetworkVariable<bool> netMegaphoneActive = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

        private CharacterController controller;
        private Transform playerCamera;
        private PlayerVisuals playerVisuals;
        private GameObject thirdPersonAvatar;

        private Vector3 baseAvatarScale = Vector3.one;
        private Vector3 baseCameraLocalPos = new Vector3(0f, 0.6f, 0f);
        private float currentScale = ScaleNormal;
        private float localTargetScale = ScaleNormal;
        private ArtisanCostumeType localCostume = ArtisanCostumeType.None;
        private bool localMegaphoneActive = false;

        // Procedural attachment roots
        private bool attachmentsBuilt = false;
        private GameObject silkCapRoot;
        private GameObject minerHelmetRoot;
        private Light minerHeadlamp;
        private GameObject appraiserLoupeRoot;
        private GameObject tycoonHeadpieceRoot;
        private GameObject tycoonMantleRoot;
        private GameObject thirdPersonMegaphoneRoot;
        private GameObject firstPersonMegaphoneRoot;

        // Cached shared URP materials for runtime props
        private static Material matEmeraldCloth;
        private static Material matGoldTrim;
        private static Material matHardhatYellow;
        private static Material matDarkWood;
        private static Material matGlassCyan;
        private static Material matLanternGlow;
        private static Material matDarkIron;

        // Zero-GC HUD status cache
        private string lastHudToyText = "";
        private bool lastHudToyVisible = false;
        private readonly StringBuilder hudStatusSb = new StringBuilder(128);

        public float TargetScale => IsSpawned ? netTargetScale.Value : localTargetScale;
        public float CurrentScale => currentScale;
        public bool IsShrunk => currentScale <= 0.60f;
        public bool IsGiant => currentScale >= 1.35f;
        public ArtisanCostumeType EquippedCostume => IsSpawned ? (ArtisanCostumeType)netEquippedCostume.Value : localCostume;
        public bool IsMegaphoneActive => IsSpawned ? netMegaphoneActive.Value : localMegaphoneActive;
        public bool IsRidingHandcart => BazaarHandcart.Instance != null && BazaarHandcart.Instance.IsClientRiding(IsSpawned ? OwnerClientId : 0);

        public float MoveSpeedMultiplier => currentScale <= 0.60f ? 0.85f : (currentScale >= 1.35f ? 1.15f : 1.0f);
        public float JumpHeightMultiplier => currentScale <= 0.60f ? 0.72f : (currentScale >= 1.35f ? 1.35f : 1.0f);
        public float AudioPitchMultiplier => currentScale <= 0.60f ? 1.48f : (currentScale >= 1.35f ? 0.72f : 1.0f);

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            playerVisuals = GetComponent<PlayerVisuals>();

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            Camera cam = GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                playerCamera = cam.transform;
                baseCameraLocalPos = playerCamera.localPosition;
            }

            if (playerVisuals != null && playerVisuals.ThirdPersonAvatar != null)
            {
                thirdPersonAvatar = playerVisuals.ThirdPersonAvatar;
                baseAvatarScale = thirdPersonAvatar.transform.localScale;
                if (baseAvatarScale.sqrMagnitude < 0.01f) baseAvatarScale = Vector3.one;
            }
        }

        private void Start()
        {
            if (!IsSpawned)
            {
                LocalInstance = this;
                EnsureProceduralAttachments();
                ApplyCostumeVisuals(localCostume);
                ApplyMegaphoneVisuals(localMegaphoneActive);
                ApplyScaleImmediate(localTargetScale);
            }
        }

        public override void OnNetworkSpawn()
        {
            netTargetScale.OnValueChanged += HandleTargetScaleChanged;
            netEquippedCostume.OnValueChanged += HandleCostumeChanged;
            netMegaphoneActive.OnValueChanged += HandleMegaphoneChanged;

            EnsureProceduralAttachments();

            if (IsOwner)
            {
                LocalInstance = this;
                ApplyScaleImmediate(netTargetScale.Value);
            }
            else
            {
                localTargetScale = netTargetScale.Value;
                localCostume = (ArtisanCostumeType)netEquippedCostume.Value;
                localMegaphoneActive = netMegaphoneActive.Value;
                ApplyScaleImmediate(localTargetScale);
            }

            ApplyCostumeVisuals(EquippedCostume);
            ApplyMegaphoneVisuals(IsMegaphoneActive);
        }

        public override void OnNetworkDespawn()
        {
            netTargetScale.OnValueChanged -= HandleTargetScaleChanged;
            netEquippedCostume.OnValueChanged -= HandleCostumeChanged;
            netMegaphoneActive.OnValueChanged -= HandleMegaphoneChanged;

            if (IsOwner)
            {
                ProximityVoiceManager.Instance?.SetMegaphoneActive(false);
                GameHUD.Instance?.SetToysStatus("", false);
                if (LocalInstance == this) LocalInstance = null;
            }
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (LocalInstance == this)
            {
                LocalInstance = null;
            }
        }

        private void HandleTargetScaleChanged(float prev, float next)
        {
            localTargetScale = next;
        }

        private void HandleCostumeChanged(byte prev, byte next)
        {
            localCostume = (ArtisanCostumeType)next;
            ApplyCostumeVisuals(localCostume);
        }

        private void HandleMegaphoneChanged(bool prev, bool next)
        {
            localMegaphoneActive = next;
            ApplyMegaphoneVisuals(localMegaphoneActive);
        }

        private void Update()
        {
            bool isLocal = !IsSpawned || IsOwner;

            // Smooth foot-anchored scale update on both owner and remote proxies
            float desiredScale = TargetScale;
            if (Mathf.Abs(currentScale - desiredScale) > 0.002f)
            {
                currentScale = Mathf.Lerp(currentScale, desiredScale, Time.deltaTime * 7.5f);
                if (Mathf.Abs(currentScale - desiredScale) <= 0.003f)
                {
                    currentScale = desiredScale;
                }
                ApplyScaleGeometry(isLocal);
            }
            else if (isLocal && playerCamera != null && !ShopCameraController.IsInShopFocus)
            {
                // Keep camera eye height anchored cleanly after exiting ShopCameraController focus
                float desiredCamY = -1.0f + 1.60f * currentScale;
                if (Mathf.Abs(playerCamera.localPosition.y - desiredCamY) > 0.01f)
                {
                    Vector3 lp = playerCamera.localPosition;
                    playerCamera.localPosition = new Vector3(lp.x, desiredCamY, lp.z);
                }
            }

            if (!isLocal) return;

            if (firstPersonMegaphoneRoot != null)
            {
                bool shouldShowFpHorn = IsMegaphoneActive && !ShopCameraController.IsInShopFocus && !GameMenuController.IsGameplayBlocked;
                if (firstPersonMegaphoneRoot.activeSelf != shouldShowFpHorn)
                {
                    firstPersonMegaphoneRoot.SetActive(shouldShowFpHorn);
                }
            }

            if (!GameMenuController.IsGameplayBlocked &&
                !ShopCameraController.IsInShopFocus &&
                (playerVisuals == null || !playerVisuals.IsEmoteWheelOpen))
            {
                HandleToyHotkeys();
            }

            UpdateToysHudStatus();
        }

        private void HandleToyHotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.xKey.wasPressedThisFrame)
            {
                CycleSizeElixirLocal();
            }

            if (kb.nKey.wasPressedThisFrame)
            {
                ToggleMegaphoneHotkeyLocal();
            }

            if (kb.kKey.wasPressedThisFrame)
            {
                TryFireworkHotkeyLocal();
            }

            if (kb.uKey.wasPressedThisFrame)
            {
                CycleCostumeLocal();
            }
        }

        public void ActivateUnlockedCuriosityLocal(CuriosityItemType item)
        {
            switch (item)
            {
                case CuriosityItemType.ShrinkElixir:
                    SetTargetScaleLocal(Mathf.Abs(TargetScale - ScaleTiny) < 0.08f ? ScaleNormal : ScaleTiny, playSfx: true, showToast: true);
                    break;
                case CuriosityItemType.GiantElixir:
                    SetTargetScaleLocal(Mathf.Abs(TargetScale - ScaleGiant) < 0.08f ? ScaleNormal : ScaleGiant, playSfx: true, showToast: true);
                    break;
                case CuriosityItemType.BrassMegaphone:
                    SetMegaphoneLocal(!IsMegaphoneActive, playSfx: true, showToast: true);
                    break;
                case CuriosityItemType.CostumeSilkCap:
                    ToggleOrEquipCostumeLocal(ArtisanCostumeType.SilkCap);
                    break;
                case CuriosityItemType.CostumeMinerHelmet:
                    ToggleOrEquipCostumeLocal(ArtisanCostumeType.MinerHelmet);
                    break;
                case CuriosityItemType.CostumeAppraiserLoupe:
                    ToggleOrEquipCostumeLocal(ArtisanCostumeType.AppraiserLoupe);
                    break;
                case CuriosityItemType.CostumeTycoonRobe:
                    ToggleOrEquipCostumeLocal(ArtisanCostumeType.TycoonRobe);
                    break;
            }
        }

        private void ToggleOrEquipCostumeLocal(ArtisanCostumeType costume)
        {
            ArtisanCostumeType next = EquippedCostume == costume ? ArtisanCostumeType.None : costume;
            SetCostumeLocal(next, showToast: true);
        }

        private void CycleSizeElixirLocal()
        {
            bool hasShrink = CuriositiesShop.HasShrinkElixir;
            bool hasGiant = CuriositiesShop.HasGiantElixir;
            if (!hasShrink && !hasGiant)
            {
                GameHUD.EnsureExists().ShowToast("Buy Shrink or Giant Elixir at the Curiosities Stall first!", false, 2.8f);
                return;
            }

            float nextScale = ScaleNormal;
            if (Mathf.Abs(TargetScale - ScaleNormal) < 0.1f)
            {
                nextScale = hasShrink ? ScaleTiny : ScaleGiant;
            }
            else if (Mathf.Abs(TargetScale - ScaleTiny) < 0.1f)
            {
                nextScale = hasGiant ? ScaleGiant : ScaleNormal;
            }
            else
            {
                nextScale = ScaleNormal;
            }

            SetTargetScaleLocal(nextScale, playSfx: true, showToast: true);
        }

        private void ToggleMegaphoneHotkeyLocal()
        {
            if (!CuriositiesShop.HasMegaphone)
            {
                GameHUD.EnsureExists().ShowToast("Buy Brass Megaphone at the Curiosities Stall first!", false, 2.8f);
                return;
            }

            SetMegaphoneLocal(!IsMegaphoneActive, playSfx: true, showToast: true);
        }

        private void TryFireworkHotkeyLocal()
        {
            if (CuriositiesShop.FireworkCharges <= 0)
            {
                GameHUD.EnsureExists().ShowToast("No Jade Fireworks left — buy a pack at the Curiosities Stall!", false, 2.8f);
                return;
            }

            if (JadeFireworkLauncher.Instance != null)
            {
                Vector3 fwd = playerCamera != null ? playerCamera.forward : transform.forward;
                JadeFireworkLauncher.Instance.TryLaunchFireworkLocal(transform.position + Vector3.up * 0.4f, fwd);
            }
        }

        private void CycleCostumeLocal()
        {
            ArtisanCostumeType current = EquippedCostume;
            for (int step = 1; step <= 5; step++)
            {
                ArtisanCostumeType candidate = (ArtisanCostumeType)(((int)current + step) % 5);
                if (CuriositiesShop.IsCostumeUnlocked(candidate))
                {
                    if (candidate == current && current == ArtisanCostumeType.None)
                    {
                        GameHUD.EnsureExists().ShowToast("Buy Artisan Hats & Costumes at the Curiosities Stall!", false, 2.8f);
                        return;
                    }
                    SetCostumeLocal(candidate, showToast: true);
                    return;
                }
            }

            GameHUD.EnsureExists().ShowToast("Buy Artisan Hats & Costumes at the Curiosities Stall!", false, 2.8f);
        }

        public void SetTargetScaleLocal(float scale, bool playSfx = false, bool showToast = false)
        {
            if (IsSpawned && !IsOwner) return;

            float clamped = Mathf.Clamp(scale, 0.40f, 1.80f);
            localTargetScale = clamped;
            if (IsSpawned)
            {
                netTargetScale.Value = clamped;
            }

            if (playSfx && audioSource != null && elixirSound != null)
            {
                audioSource.pitch = clamped < 0.7f ? 1.35f : (clamped > 1.3f ? 0.74f : 1.0f);
                audioSource.PlayOneShot(elixirSound, 0.85f);
                audioSource.pitch = 1.0f;
            }

            if (showToast)
            {
                string label = clamped < 0.7f ? "Shrink Elixir: 0.45x Tiny Artisan!"
                    : (clamped > 1.3f ? "Giant Elixir: 1.65x Towering Tycoon!" : "Returned to normal height.");
                GameHUD.EnsureExists().ShowToast(label, true, 2.6f);
            }
        }

        public void SetCostumeLocal(ArtisanCostumeType costume, bool showToast = false)
        {
            if (IsSpawned && !IsOwner) return;

            localCostume = costume;
            if (IsSpawned)
            {
                netEquippedCostume.Value = (byte)costume;
            }
            ApplyCostumeVisuals(costume);

            if (showToast)
            {
                GameHUD.EnsureExists().ShowToast($"Costume: {GetCostumeDisplayName(costume)}", true, 2.5f);
            }
        }

        public void SetMegaphoneLocal(bool active, bool playSfx = false, bool showToast = false)
        {
            if (IsSpawned && !IsOwner) return;

            localMegaphoneActive = active;
            if (IsSpawned)
            {
                netMegaphoneActive.Value = active;
            }
            ApplyMegaphoneVisuals(active);
            ProximityVoiceManager.Instance?.SetMegaphoneActive(active);

            if (playSfx && audioSource != null && megaphoneClickSound != null)
            {
                audioSource.pitch = active ? 1.08f : 0.86f;
                audioSource.PlayOneShot(megaphoneClickSound, 0.85f);
                audioSource.pitch = 1.0f;
            }

            if (showToast)
            {
                string msg = active ? "Brass Megaphone ON — Vivox Voice range boosted to 85m!" : "Brass Megaphone stowed (24m normal voice).";
                GameHUD.EnsureExists().ShowToast(msg, active, 2.8f);
            }
        }

        public void PlayFootstepSound()
        {
            if (audioSource == null || footstepSound == null) return;

            float basePitch = AudioPitchMultiplier;
            audioSource.pitch = Mathf.Clamp(basePitch * Random.Range(0.93f, 1.07f), 0.55f, 1.75f);
            float vol = IsShrunk ? 0.24f : (IsGiant ? 0.52f : 0.36f);
            audioSource.PlayOneShot(footstepSound, vol);
            audioSource.pitch = 1.0f;
        }

        public void ApplyScaleImmediate(float scale)
        {
            currentScale = Mathf.Clamp(scale, 0.40f, 1.80f);
            localTargetScale = currentScale;
            ApplyScaleGeometry(!IsSpawned || IsOwner);
        }

        private void ApplyScaleGeometry(bool isLocal)
        {
            if (thirdPersonAvatar != null)
            {
                thirdPersonAvatar.transform.localScale = baseAvatarScale * currentScale;
            }

            if (controller != null)
            {
                float h = 2.0f * currentScale;
                controller.height = h;
                controller.radius = Mathf.Clamp(0.5f * currentScale, 0.22f, 0.58f);
                controller.center = new Vector3(0f, -1.0f + h * 0.5f, 0f);
                controller.stepOffset = Mathf.Clamp(0.45f * currentScale, 0.22f, 0.65f);
            }

            if (isLocal && playerCamera != null && !ShopCameraController.IsInShopFocus)
            {
                playerCamera.localPosition = new Vector3(
                    baseCameraLocalPos.x,
                    -1.0f + 1.60f * currentScale,
                    baseCameraLocalPos.z
                );
            }
        }

        private void ApplyCostumeVisuals(ArtisanCostumeType costume)
        {
            EnsureProceduralAttachments();
            if (silkCapRoot != null) silkCapRoot.SetActive(costume == ArtisanCostumeType.SilkCap);
            if (minerHelmetRoot != null) minerHelmetRoot.SetActive(costume == ArtisanCostumeType.MinerHelmet);
            if (minerHeadlamp != null) minerHeadlamp.enabled = (costume == ArtisanCostumeType.MinerHelmet);
            if (appraiserLoupeRoot != null) appraiserLoupeRoot.SetActive(costume == ArtisanCostumeType.AppraiserLoupe);
            if (tycoonHeadpieceRoot != null) tycoonHeadpieceRoot.SetActive(costume == ArtisanCostumeType.TycoonRobe);
            if (tycoonMantleRoot != null) tycoonMantleRoot.SetActive(costume == ArtisanCostumeType.TycoonRobe);

            playerVisuals?.RefreshAvatarVisibility();
        }

        private void ApplyMegaphoneVisuals(bool active)
        {
            EnsureProceduralAttachments();
            if (thirdPersonMegaphoneRoot != null)
            {
                thirdPersonMegaphoneRoot.SetActive(active);
            }
            if (firstPersonMegaphoneRoot != null)
            {
                bool isLocal = !IsSpawned || IsOwner;
                firstPersonMegaphoneRoot.SetActive(isLocal && active && !ShopCameraController.IsInShopFocus && !GameMenuController.IsGameplayBlocked);
            }
            playerVisuals?.RefreshAvatarVisibility();
        }

        private void EnsureProceduralAttachments()
        {
            if (attachmentsBuilt) return;
            attachmentsBuilt = true;

            EnsureSharedMaterials();

            Animator anim = thirdPersonAvatar != null ? thirdPersonAvatar.GetComponentInChildren<Animator>(true) : null;
            Transform headBone = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            Transform chestBone = anim != null && anim.isHuman
                ? (anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine))
                : null;
            Transform leftHandBone = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.LeftHand) : null;

            Transform headFallback = headBone != null ? headBone : (thirdPersonAvatar != null ? thirdPersonAvatar.transform : transform);
            Transform chestFallback = chestBone != null ? chestBone : (thirdPersonAvatar != null ? thirdPersonAvatar.transform : transform);
            Transform leftHandFallback = leftHandBone != null ? leftHandBone : (thirdPersonAvatar != null ? thirdPersonAvatar.transform : transform);

            // 1. Jade Merchant Silk Cap
            silkCapRoot = new GameObject("Costume_SilkCap");
            silkCapRoot.transform.SetParent(headFallback, false);
            silkCapRoot.transform.localPosition = headBone != null ? new Vector3(0f, 0.27f, 0.01f) : new Vector3(0f, 1.78f, 0.01f);
            CreatePart(PrimitiveType.Cylinder, "Crown", silkCapRoot.transform, Vector3.zero, Quaternion.identity, new Vector3(0.24f, 0.075f, 0.24f), matEmeraldCloth);
            CreatePart(PrimitiveType.Cylinder, "GoldBand", silkCapRoot.transform, new Vector3(0f, -0.055f, 0f), Quaternion.identity, new Vector3(0.26f, 0.025f, 0.26f), matGoldTrim);
            CreatePart(PrimitiveType.Sphere, "JadeButton", silkCapRoot.transform, new Vector3(0f, 0.095f, 0f), Quaternion.identity, new Vector3(0.06f, 0.045f, 0.06f), matGlassCyan);
            silkCapRoot.SetActive(false);

            // 2. Miner Headlamp Helmet (+ soft cave lamp!)
            minerHelmetRoot = new GameObject("Costume_MinerHelmet");
            minerHelmetRoot.transform.SetParent(headFallback, false);
            minerHelmetRoot.transform.localPosition = headBone != null ? new Vector3(0f, 0.26f, 0.01f) : new Vector3(0f, 1.77f, 0.01f);
            CreatePart(PrimitiveType.Sphere, "Shell", minerHelmetRoot.transform, Vector3.zero, Quaternion.identity, new Vector3(0.28f, 0.19f, 0.30f), matHardhatYellow);
            CreatePart(PrimitiveType.Cube, "FrontBrim", minerHelmetRoot.transform, new Vector3(0f, -0.03f, 0.15f), Quaternion.Euler(8f, 0f, 0f), new Vector3(0.22f, 0.025f, 0.12f), matHardhatYellow);
            CreatePart(PrimitiveType.Cylinder, "LampHousing", minerHelmetRoot.transform, new Vector3(0f, 0.04f, 0.145f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.068f, 0.035f, 0.068f), matDarkIron);
            CreatePart(PrimitiveType.Cylinder, "LampLens", minerHelmetRoot.transform, new Vector3(0f, 0.04f, 0.18f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.052f, 0.012f, 0.052f), matLanternGlow);
            GameObject lampLightObj = new GameObject("MinerHeadlampLight");
            lampLightObj.transform.SetParent(minerHelmetRoot.transform, false);
            lampLightObj.transform.localPosition = new Vector3(0f, 0.04f, 0.22f);
            minerHeadlamp = lampLightObj.AddComponent<Light>();
            minerHeadlamp.type = LightType.Point;
            minerHeadlamp.color = new Color(1.0f, 0.90f, 0.65f);
            minerHeadlamp.intensity = 2.2f;
            minerHeadlamp.range = 7.5f;
            minerHeadlamp.shadows = LightShadows.None;
            minerHeadlamp.enabled = false;
            minerHelmetRoot.SetActive(false);

            // 3. Master Appraiser Loupe Visor
            appraiserLoupeRoot = new GameObject("Costume_AppraiserLoupe");
            appraiserLoupeRoot.transform.SetParent(headFallback, false);
            appraiserLoupeRoot.transform.localPosition = headBone != null ? new Vector3(0f, 0.09f, 0f) : new Vector3(0f, 1.60f, 0f);
            CreatePart(PrimitiveType.Cylinder, "BrassBand", appraiserLoupeRoot.transform, Vector3.zero, Quaternion.identity, new Vector3(0.245f, 0.018f, 0.245f), matGoldTrim);
            CreatePart(PrimitiveType.Cube, "LoupeArm", appraiserLoupeRoot.transform, new Vector3(0.068f, -0.025f, 0.125f), Quaternion.Euler(14f, 0f, 0f), new Vector3(0.02f, 0.055f, 0.02f), matGoldTrim);
            CreatePart(PrimitiveType.Cylinder, "LoupeBezel", appraiserLoupeRoot.transform, new Vector3(0.058f, -0.052f, 0.145f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.062f, 0.022f, 0.062f), matGoldTrim);
            CreatePart(PrimitiveType.Cylinder, "LoupeLens", appraiserLoupeRoot.transform, new Vector3(0.058f, -0.052f, 0.158f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.044f, 0.012f, 0.044f), matGlassCyan);
            appraiserLoupeRoot.SetActive(false);

            // 4. Jade Tycoon Embroidered Robe & Ceremonial Crown
            tycoonHeadpieceRoot = new GameObject("Costume_TycoonCrown");
            tycoonHeadpieceRoot.transform.SetParent(headFallback, false);
            tycoonHeadpieceRoot.transform.localPosition = headBone != null ? new Vector3(0f, 0.28f, 0f) : new Vector3(0f, 1.79f, 0f);
            CreatePart(PrimitiveType.Cylinder, "CeremonialCrown", tycoonHeadpieceRoot.transform, Vector3.zero, Quaternion.identity, new Vector3(0.25f, 0.11f, 0.25f), matEmeraldCloth);
            CreatePart(PrimitiveType.Cylinder, "GoldBrim", tycoonHeadpieceRoot.transform, new Vector3(0f, -0.08f, 0f), Quaternion.identity, new Vector3(0.28f, 0.025f, 0.28f), matGoldTrim);
            CreatePart(PrimitiveType.Cube, "ImperialPlaque", tycoonHeadpieceRoot.transform, new Vector3(0f, 0.02f, 0.128f), Quaternion.identity, new Vector3(0.07f, 0.09f, 0.02f), matGoldTrim);
            tycoonHeadpieceRoot.SetActive(false);

            tycoonMantleRoot = new GameObject("Costume_TycoonMantle");
            tycoonMantleRoot.transform.SetParent(chestFallback, false);
            tycoonMantleRoot.transform.localPosition = chestBone != null ? new Vector3(0f, 0.18f, 0f) : new Vector3(0f, 1.38f, 0f);
            CreatePart(PrimitiveType.Cube, "CollarBase", tycoonMantleRoot.transform, Vector3.zero, Quaternion.identity, new Vector3(0.46f, 0.07f, 0.28f), matEmeraldCloth);
            CreatePart(PrimitiveType.Cube, "GoldShoulderL", tycoonMantleRoot.transform, new Vector3(-0.23f, 0.01f, 0f), Quaternion.Euler(0f, 0f, 12f), new Vector3(0.14f, 0.055f, 0.26f), matGoldTrim);
            CreatePart(PrimitiveType.Cube, "GoldShoulderR", tycoonMantleRoot.transform, new Vector3(0.23f, 0.01f, 0f), Quaternion.Euler(0f, 0f, -12f), new Vector3(0.14f, 0.055f, 0.26f), matGoldTrim);
            CreatePart(PrimitiveType.Cube, "FrontEmblem", tycoonMantleRoot.transform, new Vector3(0f, -0.04f, 0.145f), Quaternion.identity, new Vector3(0.11f, 0.14f, 0.02f), matGoldTrim);
            tycoonMantleRoot.SetActive(false);

            // 5. Third-Person Brass Megaphone on Left Hand
            thirdPersonMegaphoneRoot = new GameObject("ThirdPersonMegaphone");
            thirdPersonMegaphoneRoot.transform.SetParent(leftHandFallback, false);
            thirdPersonMegaphoneRoot.transform.localPosition = leftHandBone != null ? new Vector3(0f, 0.04f, 0.10f) : new Vector3(-0.32f, 1.38f, 0.25f);
            thirdPersonMegaphoneRoot.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
            BuildMegaphoneGeometry(thirdPersonMegaphoneRoot.transform, 1.0f);
            thirdPersonMegaphoneRoot.SetActive(false);

            // 6. First-Person Brass Megaphone indicator on lower-left camera view
            if (playerCamera != null)
            {
                firstPersonMegaphoneRoot = new GameObject("FirstPersonMegaphone");
                firstPersonMegaphoneRoot.transform.SetParent(playerCamera, false);
                firstPersonMegaphoneRoot.transform.localPosition = new Vector3(-0.33f, -0.25f, 0.44f);
                firstPersonMegaphoneRoot.transform.localRotation = Quaternion.Euler(8f, 18f, -12f);
                BuildMegaphoneGeometry(firstPersonMegaphoneRoot.transform, 0.50f);
                firstPersonMegaphoneRoot.SetActive(false);
            }
        }

        private static void BuildMegaphoneGeometry(Transform root, float scale)
        {
            CreatePart(PrimitiveType.Cube, "Grip", root, new Vector3(0f, -0.07f * scale, -0.02f * scale), Quaternion.Euler(12f, 0f, 0f), new Vector3(0.038f, 0.11f, 0.045f) * scale, matDarkWood);
            CreatePart(PrimitiveType.Cylinder, "BodyCone", root, new Vector3(0f, 0f, 0.04f * scale), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.09f, 0.08f, 0.09f) * scale, matGoldTrim);
            CreatePart(PrimitiveType.Cylinder, "BellFlare", root, new Vector3(0f, 0f, 0.13f * scale), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.155f, 0.04f, 0.155f) * scale, matGoldTrim);
            CreatePart(PrimitiveType.Cylinder, "BellInner", root, new Vector3(0f, 0f, 0.165f * scale), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.125f, 0.012f, 0.125f) * scale, matDarkIron);
        }

        private static GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            if (go.TryGetComponent<Collider>(out var col)) Destroy(col);
            if (go.TryGetComponent<MeshRenderer>(out var mr) && mat != null)
            {
                mr.sharedMaterial = mat;
            }
            return go;
        }

        private static void EnsureSharedMaterials()
        {
            if (matEmeraldCloth != null) return;

            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            matEmeraldCloth = MakeLitMat(lit, new Color(0.063f, 0.349f, 0.071f), 0.25f, 0f);
            matGoldTrim = MakeLitMat(lit, new Color(0.75f, 0.60f, 0.18f), 0.58f, 0.55f);
            matHardhatYellow = MakeLitMat(lit, new Color(0.78f, 0.62f, 0.14f), 0.45f, 0.05f);
            matDarkWood = MakeLitMat(lit, new Color(0.28f, 0.18f, 0.12f), 0.20f, 0f);
            matGlassCyan = MakeLitMat(lit, new Color(0.56f, 0.88f, 0.85f), 0.82f, 0.10f);
            matDarkIron = MakeLitMat(lit, new Color(0.20f, 0.21f, 0.23f), 0.48f, 0.65f);
            matLanternGlow = MakeLitMat(lit, new Color(0.82f, 0.68f, 0.28f), 0.40f, 0.10f);
            matLanternGlow.EnableKeyword("_EMISSION");
            matLanternGlow.SetColor("_EmissionColor", new Color(0.95f, 0.78f, 0.36f) * 1.4f);
        }

        private static Material MakeLitMat(Shader shader, Color color, float smoothness, float metallic)
        {
            Material m = new Material(shader);
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        private void UpdateToysHudStatus()
        {
            hudStatusSb.Clear();
            bool hasAny = false;

            if (CuriositiesShop.HasShrinkElixir || CuriositiesShop.HasGiantElixir)
            {
                string scaleTag = IsShrunk ? "0.45x Tiny" : (IsGiant ? "1.65x Giant" : "1.0x");
                hudStatusSb.Append("[X] Elixir: ").Append(scaleTag);
                hasAny = true;
            }
            if (CuriositiesShop.HasMegaphone)
            {
                if (hasAny) hudStatusSb.Append("  ·  ");
                hudStatusSb.Append(IsMegaphoneActive ? "[N] Horn: 85m ON" : "[N] Horn: Off");
                hasAny = true;
            }
            int fw = CuriositiesShop.FireworkCharges;
            if (fw > 0)
            {
                if (hasAny) hudStatusSb.Append("  ·  ");
                hudStatusSb.Append("[K] Fireworks: ").Append(fw);
                hasAny = true;
            }
            if (CuriositiesShop.HasShrinkElixir || CuriositiesShop.HasGiantElixir ||
                CuriositiesShop.IsCostumeUnlocked(ArtisanCostumeType.SilkCap) ||
                CuriositiesShop.IsCostumeUnlocked(ArtisanCostumeType.MinerHelmet) ||
                CuriositiesShop.IsCostumeUnlocked(ArtisanCostumeType.AppraiserLoupe) ||
                CuriositiesShop.IsCostumeUnlocked(ArtisanCostumeType.TycoonRobe))
            {
                if (hasAny) hudStatusSb.Append("  ·  ");
                hudStatusSb.Append("[U] Hat: ").Append(GetCostumeShortName(EquippedCostume));
                hasAny = true;
            }

            string text = hasAny ? hudStatusSb.ToString() : "";
            if (hasAny != lastHudToyVisible || text != lastHudToyText)
            {
                lastHudToyVisible = hasAny;
                lastHudToyText = text;
                GameHUD.Instance?.SetToysStatus(text, hasAny);
            }
        }

        public static string GetCostumeDisplayName(ArtisanCostumeType costume)
        {
            return costume switch
            {
                ArtisanCostumeType.SilkCap => "Jade Merchant Silk Cap",
                ArtisanCostumeType.MinerHelmet => "Miner Headlamp Helmet",
                ArtisanCostumeType.AppraiserLoupe => "Master Appraiser Loupe",
                ArtisanCostumeType.TycoonRobe => "Jade Tycoon Robe & Crown",
                _ => "Standard Workshop Attire"
            };
        }

        private static string GetCostumeShortName(ArtisanCostumeType costume)
        {
            return costume switch
            {
                ArtisanCostumeType.SilkCap => "Silk Cap",
                ArtisanCostumeType.MinerHelmet => "Miner Lamp",
                ArtisanCostumeType.AppraiserLoupe => "Loupe",
                ArtisanCostumeType.TycoonRobe => "Tycoon Robe",
                _ => "None"
            };
        }
    }
}
