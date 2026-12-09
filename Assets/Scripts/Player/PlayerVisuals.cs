using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace SeekingForJade.Player
{
    public enum PlayerActionAnim : byte
    {
        None = 0,
        Mining = 1,
        Throw = 2,
        Interact = 3
    }

    public enum PlayerEmoteType : byte
    {
        None = 0,
        Wave = 1,
        Point = 2,
        Applaud = 3,
        Celebrate = 4
    }

    public class PlayerVisuals : NetworkBehaviour
    {
        [Header("Rig References")]
        [SerializeField] private GameObject firstPersonHands;
        [SerializeField] private GameObject thirdPersonAvatar;

        [Header("Third-Person Synced Flashlight")]
        [SerializeField] private GameObject thirdPersonTorchRoot;
        [SerializeField] private Light thirdPersonTorchLight;
        [SerializeField] private MeshRenderer thirdPersonTorchConeRenderer;

        [Header("Emote & Action Audio")]
        [SerializeField] private AudioSource emoteAudioSource;
        [SerializeField] private AudioClip clapSound;
        [SerializeField] private AudioClip cheerSound;

        // Owner-replicated locomotion & posture state
        private readonly NetworkVariable<float> netMoveX = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
        private readonly NetworkVariable<float> netMoveZ = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
        private readonly NetworkVariable<float> netSpeed = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
        private readonly NetworkVariable<bool> netIsGrounded = new(
            true,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
        private readonly NetworkVariable<bool> netIsSprinting = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
        private readonly NetworkVariable<bool> netIsCarrying = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
        private readonly NetworkVariable<bool> netIsWorking = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
        private readonly NetworkVariable<float> netLookPitch = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
        private readonly NetworkVariable<bool> netTorchOn = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
        private readonly NetworkVariable<byte> netTorchMode = new(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
        private readonly NetworkVariable<bool> netIsSeated = new(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

        // Animator parameter hashes
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsSprintingHash = Animator.StringToHash("IsSprinting");
        private static readonly int IsCarryingHash = Animator.StringToHash("IsCarrying");
        private static readonly int IsWorkingHash = Animator.StringToHash("IsWorking");
        private static readonly int MiningTriggerHash = Animator.StringToHash("Mining");
        private static readonly int ThrowTriggerHash = Animator.StringToHash("Throw");
        private static readonly int InteractTriggerHash = Animator.StringToHash("Interact");
        private static readonly int EmoteCelebrateTriggerHash = Animator.StringToHash("EmoteCelebrate");
        private static readonly int EmotePointTriggerHash = Animator.StringToHash("EmotePoint");

        private static readonly Color WarmTorchColor = new Color(1.0f, 0.87f, 0.58f, 1f);
        private static readonly Color CoolTorchColor = new Color(0.84f, 0.93f, 1.0f, 1f);
        private static readonly Color UvTorchColor = new Color(0.64f, 0.30f, 1.0f, 1f);

        private Animator avatarAnimator;
        private PlayerMovement playerMovement;
        private PlayerInteraction playerInteraction;
        private PlayerToysController toysController;

        // Cached humanoid bones for procedural LateUpdate pitch & emote overlays
        private Transform neckBone;
        private Transform headBone;
        private Transform hipsBone;
        private Transform rightUpperArmBone;
        private Transform rightLowerArmBone;
        private Transform leftUpperArmBone;
        private Transform leftLowerArmBone;
        private Transform leftUpperLegBone;
        private Transform rightUpperLegBone;
        private Transform leftLowerLegBone;
        private Transform rightLowerLegBone;
        private Transform rightHandBone;
        private Renderer[] cachedThirdPersonRenderers;
        private Vector3 hipsBaseLocalPos;
        private bool hipsBaseCached;

        // First-person viewmodel initial resting transforms
        private Vector3 fpBaseLocalPos;
        private Quaternion fpBaseLocalRot;
        private bool fpBaseCached;
        private float fpBobPhase;
        private float fpActionRecoilTimer;

        // Smoothed target parameters
        private float smoothedMoveX;
        private float smoothedMoveZ;
        private float smoothedSpeed;
        private float smoothedPitch;

        // Procedural emote overlay timer
        private PlayerEmoteType activeProceduralEmote = PlayerEmoteType.None;
        private float proceduralEmoteTimer;
        private float proceduralEmoteDuration;

        // Torch cached visuals
        private MaterialPropertyBlock torchConeBlock;
        private bool lastTorchVisible;
        private byte lastTorchMode = 255;

        // Local state cache (prevents redundant NetworkVariable dirtying)
        private bool localTorchOn;
        private byte localTorchMode;
        private bool localIsCarrying;
        private bool localIsWorking;
        private bool emoteWheelOpen;
        private bool forcePreviewThirdPerson;

        public GameObject FirstPersonHands
        {
            get => firstPersonHands;
            set => firstPersonHands = value;
        }

        public GameObject ThirdPersonAvatar
        {
            get => thirdPersonAvatar;
            set
            {
                thirdPersonAvatar = value;
                CacheAvatarReferences();
            }
        }

        public bool IsEmoteWheelOpen => emoteWheelOpen;

        public void RefreshAvatarVisibility()
        {
            if (IsSpawned) ApplyVisibility();
            else ApplyLocalOwnerVisibility();
        }

        private void Awake()
        {
            playerMovement = GetComponent<PlayerMovement>();
            playerInteraction = GetComponent<PlayerInteraction>();
            TryGetComponent(out toysController);
            if (emoteAudioSource == null)
            {
                emoteAudioSource = GetComponent<AudioSource>();
            }

            if (firstPersonHands != null)
            {
                fpBaseLocalPos = firstPersonHands.transform.localPosition;
                fpBaseLocalRot = firstPersonHands.transform.localRotation;
                fpBaseCached = true;
                firstPersonHands.SetActive(false);
            }

            torchConeBlock = new MaterialPropertyBlock();
            CacheAvatarReferences();
            ApplyThirdPersonTorchVisuals(false, 0, force: true);
        }

        private void CacheAvatarReferences()
        {
            if (thirdPersonAvatar == null) return;

            avatarAnimator = thirdPersonAvatar.GetComponentInChildren<Animator>(true);
            cachedThirdPersonRenderers = thirdPersonAvatar.GetComponentsInChildren<Renderer>(true);
            if (avatarAnimator != null && avatarAnimator.isHuman)
            {
                neckBone = avatarAnimator.GetBoneTransform(HumanBodyBones.Neck);
                headBone = avatarAnimator.GetBoneTransform(HumanBodyBones.Head);
                hipsBone = avatarAnimator.GetBoneTransform(HumanBodyBones.Hips);
                rightUpperArmBone = avatarAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                rightLowerArmBone = avatarAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                leftUpperArmBone = avatarAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                leftLowerArmBone = avatarAnimator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                leftUpperLegBone = avatarAnimator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                rightUpperLegBone = avatarAnimator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                leftLowerLegBone = avatarAnimator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                rightLowerLegBone = avatarAnimator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                rightHandBone = avatarAnimator.GetBoneTransform(HumanBodyBones.RightHand);
                if (hipsBone != null)
                {
                    hipsBaseLocalPos = hipsBone.localPosition;
                    hipsBaseCached = true;
                }
            }

            if (thirdPersonTorchRoot == null && rightHandBone != null)
            {
                Transform found = rightHandBone.Find("ThirdPersonTorch");
                if (found != null) thirdPersonTorchRoot = found.gameObject;
            }
            if (thirdPersonTorchRoot != null)
            {
                if (thirdPersonTorchLight == null)
                {
                    thirdPersonTorchLight = thirdPersonTorchRoot.GetComponentInChildren<Light>(true);
                }
                if (thirdPersonTorchConeRenderer == null)
                {
                    Transform coneTf = thirdPersonTorchRoot.transform.Find("TorchBeamCone");
                    if (coneTf != null)
                    {
                        coneTf.TryGetComponent(out thirdPersonTorchConeRenderer);
                    }
                }
            }
        }

        public override void OnNetworkSpawn()
        {
            ApplyVisibility();

            if (!IsOwner)
            {
                smoothedMoveX = netMoveX.Value;
                smoothedMoveZ = netMoveZ.Value;
                smoothedSpeed = netSpeed.Value;
                smoothedPitch = netLookPitch.Value;
                ApplyThirdPersonTorchVisuals(netTorchOn.Value, netTorchMode.Value, force: true);
            }
            else
            {
                ApplyThirdPersonTorchVisuals(false, 0, force: true);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (IsOwner && emoteWheelOpen)
            {
                emoteWheelOpen = false;
                GameHUD.Instance?.SetEmoteWheelVisible(false);
            }
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
        }

        private void Start()
        {
            if (!IsSpawned)
            {
                ApplyLocalOwnerVisibility();
            }
        }

        private void Update()
        {
            bool isLocal = !IsSpawned || IsOwner;
            float dt = Time.deltaTime;

            if (isLocal)
            {
                UpdateLocalOwnerInputsAndSync(dt);
            }

            UpdateAnimatorAndTorchVisuals(isLocal, dt);
        }

        private void LateUpdate()
        {
            if (proceduralEmoteTimer > 0f)
            {
                proceduralEmoteTimer = Mathf.Max(0f, proceduralEmoteTimer - Time.deltaTime);
                if (proceduralEmoteTimer <= 0f)
                {
                    activeProceduralEmote = PlayerEmoteType.None;
                }
            }

            if (thirdPersonAvatar == null || avatarAnimator == null || !avatarAnimator.isHuman) return;

            // 1. Head & neck look-pitch overlay (applied in world space relative to character right axis)
            float clampedPitch = Mathf.Clamp(smoothedPitch, -38f, 38f);
            if (Mathf.Abs(clampedPitch) > 0.5f)
            {
                Vector3 rightAxis = transform.right;
                if (neckBone != null)
                {
                    neckBone.rotation = Quaternion.AngleAxis(clampedPitch * 0.35f, rightAxis) * neckBone.rotation;
                }
                if (headBone != null)
                {
                    headBone.rotation = Quaternion.AngleAxis(clampedPitch * 0.65f, rightAxis) * headBone.rotation;
                }
            }

            // 2. Procedural Wave / Applaud arm overlays on top of locomotion
            if (proceduralEmoteTimer > 0f && proceduralEmoteDuration > 0.01f)
            {
                float elapsed = proceduralEmoteDuration - proceduralEmoteTimer;
                float fadeIn = Mathf.Clamp01(elapsed / 0.18f);
                float fadeOut = Mathf.Clamp01(proceduralEmoteTimer / 0.22f);
                float weight = Mathf.Min(fadeIn, fadeOut);

                if (activeProceduralEmote == PlayerEmoteType.Wave)
                {
                    ApplyProceduralWave(elapsed, weight);
                }
                else if (activeProceduralEmote == PlayerEmoteType.Applaud)
                {
                    ApplyProceduralApplaud(elapsed, weight);
                }
            }

            // 3. Procedural seated posture when sitting on Courtyard Campfire Benches
            bool isSeatedNow = (IsOwner || !IsSpawned)
                ? (playerMovement != null && playerMovement.IsSeated)
                : netIsSeated.Value;
            if (isSeatedNow)
            {
                Vector3 rightAxis = transform.right;
                if (hipsBone != null && hipsBaseCached)
                {
                    hipsBone.localPosition = hipsBaseLocalPos + new Vector3(0f, -0.32f, 0f);
                }
                if (leftUpperLegBone != null) leftUpperLegBone.rotation = Quaternion.AngleAxis(-82f, rightAxis) * leftUpperLegBone.rotation;
                if (rightUpperLegBone != null) rightUpperLegBone.rotation = Quaternion.AngleAxis(-82f, rightAxis) * rightUpperLegBone.rotation;
                if (leftLowerLegBone != null) leftLowerLegBone.rotation = Quaternion.AngleAxis(82f, rightAxis) * leftLowerLegBone.rotation;
                if (rightLowerLegBone != null) rightLowerLegBone.rotation = Quaternion.AngleAxis(82f, rightAxis) * rightLowerLegBone.rotation;
            }
            else if (hipsBone != null && hipsBaseCached && hipsBone.localPosition != hipsBaseLocalPos)
            {
                hipsBone.localPosition = hipsBaseLocalPos;
            }

            // 4. Orient visible third-person beam along the player's look direction
            if (lastTorchVisible)
            {
                Vector3 aimDir = (Quaternion.AngleAxis(smoothedPitch, transform.right) * transform.forward).normalized;
                Quaternion aimRot = Quaternion.LookRotation(aimDir, Vector3.up);
                if (thirdPersonTorchLight != null) thirdPersonTorchLight.transform.rotation = aimRot;
                if (thirdPersonTorchConeRenderer != null) thirdPersonTorchConeRenderer.transform.rotation = aimRot;
            }
        }

        private void ApplyProceduralWave(float elapsed, float weight)
        {
            if (rightUpperArmBone != null)
            {
                // Raise right arm outward (+X in character space) & forward into greeting wave angle
                rightUpperArmBone.rotation = Quaternion.AngleAxis(115f * weight, transform.forward)
                                           * Quaternion.AngleAxis(-24f * weight, transform.right)
                                           * rightUpperArmBone.rotation;
            }
            if (rightLowerArmBone != null)
            {
                float waveOsc = Mathf.Sin(elapsed * 9.5f) * 26f * weight;
                rightLowerArmBone.rotation = Quaternion.AngleAxis(30f * weight + waveOsc, transform.forward) * rightLowerArmBone.rotation;
            }
        }

        private void ApplyProceduralApplaud(float elapsed, float weight)
        {
            float clapCycle = Mathf.Sin(elapsed * 14f) * 0.5f + 0.5f;
            float clapAngle = Mathf.Lerp(26f, 4f, clapCycle) * weight;

            if (rightUpperArmBone != null)
            {
                rightUpperArmBone.rotation = Quaternion.AngleAxis(-52f * weight, transform.right) * rightUpperArmBone.rotation;
            }
            if (leftUpperArmBone != null)
            {
                leftUpperArmBone.rotation = Quaternion.AngleAxis(-52f * weight, transform.right) * leftUpperArmBone.rotation;
            }
            if (rightLowerArmBone != null)
            {
                rightLowerArmBone.rotation = Quaternion.AngleAxis(-clapAngle, transform.up) * rightLowerArmBone.rotation;
            }
            if (leftLowerArmBone != null)
            {
                leftLowerArmBone.rotation = Quaternion.AngleAxis(clapAngle, transform.up) * leftLowerArmBone.rotation;
            }
        }

        private void UpdateLocalOwnerInputsAndSync(float dt)
        {
            if (GameMenuController.IsGameplayBlocked)
            {
                if (emoteWheelOpen)
                {
                    emoteWheelOpen = false;
                    GameHUD.Instance?.SetEmoteWheelVisible(false);
                }
            }
            else
            {
                HandleEmoteInput();
            }

            float targetMoveX = playerMovement != null ? playerMovement.LocalMoveX : 0f;
            float targetMoveZ = playerMovement != null ? playerMovement.LocalMoveZ : 0f;
            float targetSpeed = playerMovement != null ? playerMovement.HorizontalSpeed : 0f;
            bool targetGrounded = playerMovement == null || playerMovement.IsGrounded;
            bool targetSprinting = playerMovement != null && playerMovement.IsSprinting;
            float targetPitch = playerMovement != null ? playerMovement.LookPitch : 0f;

            localIsCarrying = playerInteraction != null && playerInteraction.IsCarryingRock;
            localIsWorking = (playerInteraction != null && playerInteraction.IsWorkingAtStation) ||
                             (IsOwner && ShopCameraController.IsInShopFocus);

            bool targetSeated = playerMovement != null && playerMovement.IsSeated;
            if (IsSpawned && IsOwner)
            {
                if (Mathf.Abs(netMoveX.Value - targetMoveX) > 0.02f) netMoveX.Value = targetMoveX;
                if (Mathf.Abs(netMoveZ.Value - targetMoveZ) > 0.02f) netMoveZ.Value = targetMoveZ;
                if (Mathf.Abs(netSpeed.Value - targetSpeed) > 0.05f) netSpeed.Value = targetSpeed;
                if (netIsGrounded.Value != targetGrounded) netIsGrounded.Value = targetGrounded;
                if (netIsSprinting.Value != targetSprinting) netIsSprinting.Value = targetSprinting;
                if (netIsCarrying.Value != localIsCarrying) netIsCarrying.Value = localIsCarrying;
                if (netIsWorking.Value != localIsWorking) netIsWorking.Value = localIsWorking;
                if (Mathf.Abs(netLookPitch.Value - targetPitch) > 0.4f) netLookPitch.Value = targetPitch;
                if (netIsSeated.Value != targetSeated) netIsSeated.Value = targetSeated;
            }

            UpdateFirstPersonHandsMotion(targetSpeed, targetGrounded, dt);
        }

        private void HandleEmoteInput()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.gKey.wasPressedThisFrame)
            {
                emoteWheelOpen = !emoteWheelOpen;
                GameHUD.EnsureExists().SetEmoteWheelVisible(emoteWheelOpen);
                return;
            }

            if (!emoteWheelOpen) return;

            PlayerEmoteType chosen = PlayerEmoteType.None;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) chosen = PlayerEmoteType.Wave;
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) chosen = PlayerEmoteType.Point;
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) chosen = PlayerEmoteType.Applaud;
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) chosen = PlayerEmoteType.Celebrate;

            if (chosen != PlayerEmoteType.None)
            {
                emoteWheelOpen = false;
                GameHUD.Instance?.SetEmoteWheelVisible(false);
                TriggerEmote(chosen);
            }
        }

        private void UpdateFirstPersonHandsMotion(float speed, bool grounded, float dt)
        {
            if (firstPersonHands == null || !fpBaseCached || !firstPersonHands.activeSelf) return;

            if (fpActionRecoilTimer > 0f)
            {
                fpActionRecoilTimer = Mathf.Max(0f, fpActionRecoilTimer - dt);
            }

            float bobOffsetX = 0f;
            float bobOffsetY = 0f;
            if (grounded && speed > 0.2f)
            {
                float rate = speed > 6.5f ? 11.5f : 8.0f;
                float amp = speed > 6.5f ? 0.016f : 0.010f;
                fpBobPhase += dt * rate;
                bobOffsetX = Mathf.Cos(fpBobPhase * 0.5f) * amp;
                bobOffsetY = Mathf.Abs(Mathf.Sin(fpBobPhase)) * -amp * 1.2f;
            }
            else
            {
                fpBobPhase = 0f;
            }

            float carryForward = localIsCarrying ? 0.05f : 0f;
            float carryDown = localIsCarrying ? -0.04f : 0f;
            float actionKick = fpActionRecoilTimer > 0f ? Mathf.Sin((fpActionRecoilTimer / 0.25f) * Mathf.PI) * 0.06f : 0f;

            Vector3 targetPos = fpBaseLocalPos + new Vector3(bobOffsetX, bobOffsetY + carryDown, carryForward + actionKick);
            firstPersonHands.transform.localPosition = Vector3.Lerp(firstPersonHands.transform.localPosition, targetPos, dt * 14f);

            Quaternion targetRot = fpBaseLocalRot * Quaternion.Euler(localIsCarrying ? 6f : 0f, 0f, 0f);
            firstPersonHands.transform.localRotation = Quaternion.Slerp(firstPersonHands.transform.localRotation, targetRot, dt * 12f);
        }

        private void UpdateAnimatorAndTorchVisuals(bool isLocal, float dt)
        {
            float tgtMoveX = isLocal ? (playerMovement != null ? playerMovement.LocalMoveX : 0f) : netMoveX.Value;
            float tgtMoveZ = isLocal ? (playerMovement != null ? playerMovement.LocalMoveZ : 0f) : netMoveZ.Value;
            float tgtSpeed = isLocal ? (playerMovement != null ? playerMovement.HorizontalSpeed : 0f) : netSpeed.Value;
            bool tgtGrounded = isLocal ? (playerMovement == null || playerMovement.IsGrounded) : netIsGrounded.Value;
            bool tgtSprinting = isLocal ? (playerMovement != null && playerMovement.IsSprinting) : netIsSprinting.Value;
            bool tgtCarrying = isLocal ? localIsCarrying : netIsCarrying.Value;
            bool tgtWorking = isLocal ? localIsWorking : netIsWorking.Value;
            float tgtPitch = isLocal ? (playerMovement != null ? playerMovement.LookPitch : 0f) : netLookPitch.Value;

            float dampRate = dt * 12f;
            smoothedMoveX = Mathf.Lerp(smoothedMoveX, tgtMoveX, dampRate);
            smoothedMoveZ = Mathf.Lerp(smoothedMoveZ, tgtMoveZ, dampRate);
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, tgtSpeed, dampRate);
            smoothedPitch = Mathf.Lerp(smoothedPitch, tgtPitch, dampRate);

            if (avatarAnimator == null && thirdPersonAvatar != null)
            {
                CacheAvatarReferences();
            }

            if (avatarAnimator != null)
            {
                avatarAnimator.SetFloat(SpeedHash, smoothedSpeed);
                avatarAnimator.SetFloat(MoveXHash, smoothedMoveX);
                avatarAnimator.SetFloat(MoveZHash, smoothedMoveZ);
                avatarAnimator.SetBool(IsGroundedHash, tgtGrounded);
                avatarAnimator.SetBool(IsSprintingHash, tgtSprinting);
                avatarAnimator.SetBool(IsCarryingHash, tgtCarrying);
                avatarAnimator.SetBool(IsWorkingHash, tgtWorking);
            }

            bool showRemoteTorch = (!isLocal || forcePreviewThirdPerson) &&
                                   (IsSpawned ? netTorchOn.Value : localTorchOn);
            byte mode = IsSpawned ? netTorchMode.Value : localTorchMode;
            ApplyThirdPersonTorchVisuals(showRemoteTorch, mode, force: false);
        }

        private void ApplyThirdPersonTorchVisuals(bool visible, byte mode, bool force)
        {
            if (!force && visible == lastTorchVisible && mode == lastTorchMode) return;

            lastTorchVisible = visible;
            lastTorchMode = mode;

            Color c = mode == 2 ? UvTorchColor : (mode == 1 ? CoolTorchColor : WarmTorchColor);

            if (thirdPersonTorchRoot != null)
            {
                if (thirdPersonTorchLight != null)
                {
                    thirdPersonTorchLight.enabled = visible;
                    thirdPersonTorchLight.color = c;
                    thirdPersonTorchLight.intensity = 3.8f;
                    thirdPersonTorchLight.range = 5.2f;
                }

                if (thirdPersonTorchConeRenderer != null)
                {
                    thirdPersonTorchConeRenderer.enabled = visible;
                    if (visible && torchConeBlock != null)
                    {
                        thirdPersonTorchConeRenderer.GetPropertyBlock(torchConeBlock);
                        torchConeBlock.SetColor("_BaseColor", new Color(c.r, c.g, c.b, 0.14f));
                        thirdPersonTorchConeRenderer.SetPropertyBlock(torchConeBlock);
                    }
                }
            }
        }

        public void SetTorchStateLocal(bool isOn, int mode)
        {
            byte byteMode = (byte)Mathf.Clamp(mode, 0, 2);
            localTorchOn = isOn;
            localTorchMode = byteMode;

            if (IsSpawned && IsOwner)
            {
                if (netTorchOn.Value != isOn) netTorchOn.Value = isOn;
                if (netTorchMode.Value != byteMode) netTorchMode.Value = byteMode;
            }
        }

        public void TriggerMiningAnimation()
        {
            TriggerAction(PlayerActionAnim.Mining);
        }

        public void TriggerAction(PlayerActionAnim action)
        {
            if (action == PlayerActionAnim.None) return;

            if (!IsSpawned)
            {
                ApplyActionLocally(action);
                return;
            }

            if (IsOwner)
            {
                fpActionRecoilTimer = 0.25f;
                RequestPlayActionServerRpc(action);
            }
        }

        public void TriggerEmote(PlayerEmoteType emote)
        {
            if (emote == PlayerEmoteType.None) return;

            if (!IsSpawned)
            {
                ApplyEmoteLocally(emote, "You");
                return;
            }

            if (IsOwner)
            {
                RequestPlayEmoteServerRpc(emote);
            }
        }

        public void BeginMirrorCapture(out bool prevHandsActive)
        {
            prevHandsActive = firstPersonHands != null && firstPersonHands.activeSelf;
            if (firstPersonHands != null) firstPersonHands.SetActive(false);

            if (cachedThirdPersonRenderers != null)
            {
                for (int i = 0; i < cachedThirdPersonRenderers.Length; i++)
                {
                    if (cachedThirdPersonRenderers[i] != null)
                    {
                        cachedThirdPersonRenderers[i].shadowCastingMode = ShadowCastingMode.On;
                        cachedThirdPersonRenderers[i].enabled = true;
                    }
                }
            }
        }

        public void EndMirrorCapture(bool prevHandsActive)
        {
            if (firstPersonHands != null && (IsOwner || !IsSpawned))
            {
                firstPersonHands.SetActive(prevHandsActive);
            }

            if (cachedThirdPersonRenderers != null && !forcePreviewThirdPerson && (IsOwner || !IsSpawned))
            {
                for (int i = 0; i < cachedThirdPersonRenderers.Length; i++)
                {
                    if (cachedThirdPersonRenderers[i] != null)
                    {
                        cachedThirdPersonRenderers[i].shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                    }
                }
            }
        }

        public void SetThirdPersonPreviewVisible(bool visible)
        {
            forcePreviewThirdPerson = visible;
            if (thirdPersonAvatar == null) return;

            ShadowCastingMode mode = visible ? ShadowCastingMode.On : (IsOwner || !IsSpawned ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On);
            Renderer[] renderers = thirdPersonAvatar.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = mode;
                renderers[i].enabled = true;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestPlayActionServerRpc(PlayerActionAnim action)
        {
            PlayActionClientRpc(action);
        }

        [ClientRpc]
        private void PlayActionClientRpc(PlayerActionAnim action)
        {
            ApplyActionLocally(action);
        }

        private void ApplyActionLocally(PlayerActionAnim action)
        {
            if (IsOwner || !IsSpawned)
            {
                fpActionRecoilTimer = 0.25f;
            }

            if (avatarAnimator == null && thirdPersonAvatar != null)
            {
                CacheAvatarReferences();
            }
            if (avatarAnimator == null) return;

            switch (action)
            {
                case PlayerActionAnim.Mining:
                    avatarAnimator.SetTrigger(MiningTriggerHash);
                    break;
                case PlayerActionAnim.Throw:
                    avatarAnimator.SetTrigger(ThrowTriggerHash);
                    break;
                case PlayerActionAnim.Interact:
                    avatarAnimator.SetTrigger(InteractTriggerHash);
                    break;
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void RequestPlayEmoteServerRpc(PlayerEmoteType emote)
        {
            string label = OwnerClientId == NetworkManager.ServerClientId
                ? "Host"
                : $"Player #{OwnerClientId + 1}";
            PlayEmoteClientRpc(emote, label);
        }

        [ClientRpc]
        private void PlayEmoteClientRpc(PlayerEmoteType emote, string senderLabel)
        {
            ApplyEmoteLocally(emote, senderLabel);
        }

        private void ApplyEmoteLocally(PlayerEmoteType emote, string senderLabel)
        {
            if (avatarAnimator == null && thirdPersonAvatar != null)
            {
                CacheAvatarReferences();
            }

            string emoteWord;
            switch (emote)
            {
                case PlayerEmoteType.Wave:
                    activeProceduralEmote = PlayerEmoteType.Wave;
                    proceduralEmoteDuration = 1.9f;
                    proceduralEmoteTimer = 1.9f;
                    emoteWord = "waves!";
                    break;
                case PlayerEmoteType.Point:
                    avatarAnimator?.SetTrigger(EmotePointTriggerHash);
                    emoteWord = "points ahead!";
                    break;
                case PlayerEmoteType.Applaud:
                    activeProceduralEmote = PlayerEmoteType.Applaud;
                    proceduralEmoteDuration = 2.0f;
                    proceduralEmoteTimer = 2.0f;
                    if (emoteAudioSource != null && clapSound != null)
                    {
                        emoteAudioSource.pitch = toysController != null ? toysController.AudioPitchMultiplier : 1f;
                        emoteAudioSource.PlayOneShot(clapSound, 0.8f);
                        emoteAudioSource.pitch = 1f;
                    }
                    emoteWord = "applauds!";
                    break;
                case PlayerEmoteType.Celebrate:
                    avatarAnimator?.SetTrigger(EmoteCelebrateTriggerHash);
                    if (emoteAudioSource != null && cheerSound != null)
                    {
                        emoteAudioSource.pitch = toysController != null ? toysController.AudioPitchMultiplier : 1f;
                        emoteAudioSource.PlayOneShot(cheerSound, 0.85f);
                        emoteAudioSource.pitch = 1f;
                    }
                    emoteWord = "celebrates!";
                    break;
                default:
                    return;
            }

            if (IsOwner || !IsSpawned)
            {
                fpActionRecoilTimer = 0.25f;
            }

            if (GameHUD.Instance != null)
            {
                GameHUD.Instance.ShowToast($"{senderLabel} {emoteWord}", true, 2.2f);
            }
        }

        private void ApplyVisibility()
        {
            if (IsOwner)
            {
                ApplyLocalOwnerVisibility();
            }
            else
            {
                ApplyRemoteVisibility();
            }
        }

        private void ApplyLocalOwnerVisibility()
        {
            if (firstPersonHands != null)
            {
                firstPersonHands.SetActive(true);
                Renderer[] fpRenderers = firstPersonHands.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < fpRenderers.Length; i++)
                {
                    fpRenderers[i].shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            if (thirdPersonAvatar != null)
            {
                ShadowCastingMode mode = forcePreviewThirdPerson ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
                Renderer[] renderers = thirdPersonAvatar.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    renderers[i].shadowCastingMode = mode;
                }
            }
        }

        private void ApplyRemoteVisibility()
        {
            if (firstPersonHands != null)
            {
                firstPersonHands.SetActive(false);
            }

            if (thirdPersonAvatar != null)
            {
                Renderer[] renderers = thirdPersonAvatar.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    renderers[i].shadowCastingMode = ShadowCastingMode.On;
                    renderers[i].enabled = true;
                }
            }
        }
    }
}
