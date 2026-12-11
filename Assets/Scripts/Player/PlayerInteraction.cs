using SeekingForJade.Economy;
using SeekingForJade.Environment;
using SeekingForJade.Jade;
using SeekingForJade.UI;
using SeekingForJade.Workstations;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SeekingForJade.Player
{
    public class PlayerInteraction : NetworkBehaviour
    {
        [Header("Interaction Settings")]
        [SerializeField] private float reachDistance = 3.2f;
        [SerializeField] private float throwForce = 9.5f;
        [SerializeField] private Transform holdPoint;
        [SerializeField] private Transform playerCamera;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pickupDropSound;

        [Header("State")]
        [SerializeField] private ProceduralRock carriedRock;
        [SerializeField] private string currentPrompt = "";

        private WindowGrindingStation activeGrinderHold;
        private CoreDrillingStation activeDrillHold;
        private BuffingWheelStation activeBuffHold;
        private PlayerVisuals playerVisuals;
        private PlayerToysController toysController;

        private CuttingSawStation[] cachedSaws;
        private WindowGrindingStation[] cachedGrinders;
        private CoreDrillingStation[] cachedDrills;
        private CarvingLatheStation[] cachedLathes;
        private BuffingWheelStation[] cachedBuffs;
        private PlayerMovement playerMovement;

        public bool IsWorkingAtStation => activeGrinderHold != null || activeDrillHold != null || activeBuffHold != null;

        [Header("Network State")]
        private readonly NetworkVariable<NetworkObjectReference> netCarriedRock = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        private readonly NetworkVariable<float> netCameraPitch = new(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

        public bool IsCarryingRock => IsSpawned ? netCarriedRock.Value.TryGet(out _) : carriedRock != null;

        private void Awake()
        {
            playerVisuals = GetComponent<PlayerVisuals>();
            TryGetComponent(out toysController);
            TryGetComponent(out playerMovement);
            if (playerCamera == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) playerCamera = cam.transform;
            }

            if (holdPoint == null && playerCamera != null)
            {
                GameObject hp = new GameObject("HoldPoint");
                hp.transform.SetParent(playerCamera);
                hp.transform.localPosition = new Vector3(0.35f, -0.3f, 0.85f);
                holdPoint = hp.transform;
            }

            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }
            if (audioSource != null)
            {
                audioSource.spatialBlend = 1.0f;
                audioSource.playOnAwake = false;
            }
        }

        public override void OnNetworkSpawn()
        {
            netCarriedRock.OnValueChanged += OnCarriedRockChanged;

            if (netCarriedRock.Value.TryGet(out _))
            {
                OnCarriedRockChanged(default, netCarriedRock.Value);
            }
        }

        public override void OnNetworkDespawn()
        {
            netCarriedRock.OnValueChanged -= OnCarriedRockChanged;
            ReleaseActiveHoldStations();
        }

        private void OnCarriedRockChanged(NetworkObjectReference oldRef, NetworkObjectReference newRef)
        {
            // Clean up previously held rock if switching/clearing
            if (oldRef.TryGet(out NetworkObject oldRockObj))
            {
                bool stillSame = newRef.TryGet(out NetworkObject checkNew) && checkNew == oldRockObj;
                if (!stillSame)
                {
                    if (oldRockObj.TryGetComponent<Collider>(out var oldCol))
                    {
                        oldCol.enabled = true;
                    }
                    if (oldRockObj.TryGetComponent<Unity.Netcode.Components.NetworkTransform>(out var oldNt))
                    {
                        oldNt.enabled = true;
                    }
                }
            }

            if (newRef.TryGet(out NetworkObject newRockObj))
            {
                carriedRock = newRockObj.GetComponent<ProceduralRock>();
                if (carriedRock != null)
                {
                    // Disable collider while carried so player movement is never blocked
                    if (carriedRock.TryGetComponent<Collider>(out var col))
                    {
                        col.enabled = false;
                    }
                    if (carriedRock.TryGetComponent<Rigidbody>(out var rb))
                    {
                        if (!rb.isKinematic)
                        {
                            rb.linearVelocity = Vector3.zero;
                            rb.angularVelocity = Vector3.zero;
                        }
                        rb.isKinematic = true;
                    }
                    if (carriedRock.TryGetComponent<Unity.Netcode.Components.NetworkTransform>(out var netTransform))
                    {
                        netTransform.enabled = false;
                    }
                }
            }
            else
            {
                carriedRock = null;
            }
        }

        private void Update()
        {
            if (IsSpawned && !IsOwner)
            {
                // Synchronize remote player's camera pitch so head/arms tilt
                if (playerCamera != null)
                {
                    playerCamera.localEulerAngles = new Vector3(netCameraPitch.Value, 0f, 0f);
                }
                return;
            }

            if (playerCamera != null && IsSpawned && IsOwner)
            {
                float pitch = playerCamera.localEulerAngles.x;
                if (pitch > 180f) pitch -= 360f;
                netCameraPitch.Value = pitch;
            }

            if (GameMenuController.IsGameplayBlocked || ShopCameraController.IsInShopFocus)
            {
                ReleaseActiveHoldStations();
                GameHUD.Instance?.SetPrompt("");
                return;
            }

            if (playerMovement != null && playerMovement.IsSeated)
            {
                ReleaseActiveHoldStations();
                GameHUD.EnsureExists().SetPrompt("[Space / E] Stand Up from Campfire Bench  ·  [Mouse] Free Look");
                return;
            }

            currentPrompt = "";

            if (playerCamera == null)
            {
                GameHUD.Instance?.SetPrompt("");
                return;
            }

            try
            {
                HandleLocalInteraction();
            }
            finally
            {
                GameHUD.EnsureExists().SetPrompt(currentPrompt);
            }
        }

        private void HandleLocalInteraction()
        {
            Ray ray = new Ray(playerCamera.position, playerCamera.forward);
            bool hitSomething = Physics.Raycast(ray, out RaycastHit hit, reachDistance);

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null) return;

            bool isCursorLocked = Cursor.lockState == CursorLockMode.Locked;
            bool interactPressed = keyboard.eKey.wasPressedThisFrame;
            bool buyPressed = keyboard.bKey.wasPressedThisFrame;
            bool dropPressed = keyboard.qKey.wasPressedThisFrame || (isCursorLocked && mouse != null && mouse.rightButton.wasPressedThisFrame);

            // Handle Carried Rock
            if (carriedRock != null)
            {
                if (hitSomething)
                {
                    // 1. Check Cutting Workstation
                    CuttingSawStation saw = hit.collider.GetComponentInParent<CuttingSawStation>();
                    if (saw != null)
                    {
                        if (saw.State == SawState.Idle)
                        {
                            if (carriedRock.IsSliced)
                            {
                                currentPrompt = "Already Sliced — place on Master Chen's scale to sell!";
                            }
                            else
                            {
                                currentPrompt = "[E] Clamp Rock into Saw";
                                if (interactPressed)
                                {
                                    ClampRockToSaw(saw);
                                    return;
                                }
                            }
                        }
                        else if (saw.State == SawState.Cutting)
                        {
                            currentPrompt = "Saw is currently cutting...";
                        }
                    }

                    // 2. Check Kai Chuang Window Grinder
                    if (string.IsNullOrEmpty(currentPrompt))
                    {
                        WindowGrindingStation grinder = hit.collider.GetComponentInParent<WindowGrindingStation>();
                        if (grinder != null)
                        {
                            if (!WorkshopUpgradeStation.HasWindowGrinder)
                            {
                                currentPrompt = "[LOCKED] Buy Window Grinder ($250) at Upgrade Bench";
                            }
                            else if (grinder.State == GrinderState.Idle)
                            {
                                if (carriedRock.IsSliced || carriedRock.HasWindow || carriedRock.Form != CraftedForm.RawBoulder)
                                {
                                    currentPrompt = "Window Grinder requires an uncut, unwindowed boulder";
                                }
                                else
                                {
                                    currentPrompt = "[E] Mount Boulder on Window Grinder (Kai Chuang)";
                                    if (interactPressed)
                                    {
                                        MountOnWindowGrinder(grinder);
                                        return;
                                    }
                                }
                            }
                            else
                            {
                                currentPrompt = "Window Grinder is occupied";
                            }
                        }
                    }

                    // 3. Check Core Drilling Press
                    if (string.IsNullOrEmpty(currentPrompt))
                    {
                        CoreDrillingStation drill = hit.collider.GetComponentInParent<CoreDrillingStation>();
                        if (drill != null)
                        {
                            if (!WorkshopUpgradeStation.HasCoreDrill)
                            {
                                currentPrompt = "[LOCKED] Buy Core Drilling Press ($900 · Cutter) at Upgrade Bench";
                            }
                            else if (drill.State == DrillState.Idle)
                            {
                                if (!carriedRock.IsSliced || carriedRock.Form != CraftedForm.CutSlab)
                                {
                                    currentPrompt = "Core Drill Press requires a saw-cut jade slab";
                                }
                                else if (carriedRock.HasCoreDrilled)
                                {
                                    currentPrompt = "This slab has already been core-drilled";
                                }
                                else
                                {
                                    currentPrompt = "[E] Clamp Slab on Core Drill Press";
                                    if (interactPressed)
                                    {
                                        MountOnCoreDrill(drill);
                                        return;
                                    }
                                }
                            }
                            else
                            {
                                currentPrompt = "Core Drill Press is occupied";
                            }
                        }
                    }

                    // 4. Check Carving Lathe
                    if (string.IsNullOrEmpty(currentPrompt))
                    {
                        CarvingLatheStation lathe = hit.collider.GetComponentInParent<CarvingLatheStation>();
                        if (lathe != null)
                        {
                            if (!WorkshopUpgradeStation.HasCarvingLathe)
                            {
                                currentPrompt = "[LOCKED] Buy Master Carving Lathe ($1,400 · Cutter) at Upgrade Bench";
                            }
                            else if (lathe.State == LatheState.Idle)
                            {
                                if (carriedRock.Form != CraftedForm.CutSlab && carriedRock.Form != CraftedForm.CylindricalCore)
                                {
                                    currentPrompt = "Carving Lathe requires a cut jade slab or drilled core";
                                }
                                else
                                {
                                    currentPrompt = "[E] Mount Jade on Carving Lathe";
                                    if (interactPressed)
                                    {
                                        MountOnCarvingLathe(lathe);
                                        return;
                                    }
                                }
                            }
                            else
                            {
                                currentPrompt = "Carving Lathe is occupied";
                            }
                        }
                    }

                    // 5. Check Diamond Buffing Wheel
                    if (string.IsNullOrEmpty(currentPrompt))
                    {
                        BuffingWheelStation buff = hit.collider.GetComponentInParent<BuffingWheelStation>();
                        if (buff != null)
                        {
                            if (!WorkshopUpgradeStation.HasBuffingWheel)
                            {
                                currentPrompt = "[LOCKED] Buy Diamond Buffing Wheel ($500) at Upgrade Bench";
                            }
                            else if (buff.State == BuffState.Idle)
                            {
                                if (!carriedRock.HasExposedJade)
                                {
                                    currentPrompt = "Expose jade first (Window Grinder or Saw) before polishing";
                                }
                                else if (carriedRock.PolishLevel >= 0.99f)
                                {
                                    currentPrompt = "This jade piece already has a Mirror Polish!";
                                }
                                else
                                {
                                    currentPrompt = "[E] Mount on Diamond Buffing Wheel (+35% Value)";
                                    if (interactPressed)
                                    {
                                        MountOnBuffingWheel(buff);
                                        return;
                                    }
                                }
                            }
                            else
                            {
                                currentPrompt = "Diamond Buffing Wheel is occupied";
                            }
                        }
                    }

                    // 6. Check Masterpiece Trophy Showcase Pedestals
                    if (string.IsNullOrEmpty(currentPrompt))
                    {
                        TrophyShowcaseStation trophyStand = hit.collider.GetComponentInParent<TrophyShowcaseStation>();
                        if (trophyStand != null)
                        {
                            int slotIdx = trophyStand.GetSlotIndexForCollider(hit.collider);
                            currentPrompt = trophyStand.GetPromptForSlot(slotIdx, carriedRock);
                            if (interactPressed && slotIdx >= 0 && !trophyStand.IsSlotOccupied(slotIdx) && carriedRock.HasExposedJade)
                            {
                                playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                                trophyStand.MountOrRetrieveLocal(slotIdx, this);
                                return;
                            }
                        }
                    }

                    // 6b. Check Multi-Boulder Bazaar Handcart
                    if (string.IsNullOrEmpty(currentPrompt))
                    {
                        BazaarHandcart handcart = hit.collider.GetComponentInParent<BazaarHandcart>();
                        if (handcart != null)
                        {
                            currentPrompt = handcart.GetPromptText(this, toysController);
                            if (interactPressed && CuriositiesShop.HasHandcart && !handcart.IsFull)
                            {
                                playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                                handcart.LoadRockLocal(this);
                                return;
                            }
                        }
                    }

                    // 6c. Check Dedicated Appraisal Side-Counter Scale (place held rock onto weighing pan)
                    if (string.IsNullOrEmpty(currentPrompt))
                    {
                        JadeTraderNPC appraisalTrader = hit.collider.GetComponentInParent<JadeTraderNPC>();
                        bool lookingAtAppraisalScale = appraisalTrader != null &&
                            (hit.collider.name.Contains("Scale") || hit.collider.name.Contains("Appraisal") || hit.collider.name.Contains("Plate"));
                        if (lookingAtAppraisalScale)
                        {
                            if (carriedRock.HasExposedJade)
                            {
                                currentPrompt = $"[E] Place {carriedRock.GetDisplayLabel()} on Appraisal Scale";
                                if (interactPressed)
                                {
                                    playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                                    appraisalTrader.PlaceCarriedRockOnScaleLocal(this);
                                    return;
                                }
                            }
                            else
                            {
                                currentPrompt = "Cut or grind a Kai Chuang window before selling on the Appraisal Scale";
                            }
                        }
                    }

                    // 6d. Check Escape Minecart (Final Objective in Old Mine Lao Keng)
                    if (string.IsNullOrEmpty(currentPrompt))
                    {
                        EscapeMinecartStation escapeCart = hit.collider.GetComponentInParent<EscapeMinecartStation>();
                        if (escapeCart != null)
                        {
                            currentPrompt = escapeCart.GetPromptText(carriedRock);
                            if (interactPressed)
                            {
                                escapeCart.TryTriggerEscape(this, carriedRock);
                                return;
                            }
                        }
                    }

                    // 7. Check Player-to-Player Rock Handoff / Swap
                    if (string.IsNullOrEmpty(currentPrompt))
                    {
                        PlayerInteraction otherPlayer = hit.collider.GetComponentInParent<PlayerInteraction>();
                        if (otherPlayer != null && otherPlayer != this && IsSpawned && otherPlayer.IsSpawned)
                        {
                            ulong otherNum = otherPlayer.OwnerClientId + 1;
                            currentPrompt = otherPlayer.IsCarryingRock
                                ? $"[E] Swap Rocks with Player #{otherNum}"
                                : $"[E] Hand Off Rock to Player #{otherNum}";

                            if (interactPressed)
                            {
                                playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                                RequestHandOffRockServerRpc(otherPlayer.NetworkObject);
                                return;
                            }
                        }
                    }
                }

                if (string.IsNullOrEmpty(currentPrompt))
                {
                    string valueText = carriedRock.HasExposedJade ? $" (${carriedRock.GetEstimatedValue():N0})" : "";
                    string throwAction = StoneBasketballCourt.IsInsideNonShatterCourt(transform.position)
                        ? "[L-Click] Shoot Hoop (No-Smash Court!)"
                        : "[L-Click] Throw & Smash";
                    currentPrompt = $"Holding: {carriedRock.WeightKg:F1}kg {carriedRock.GetDisplayLabel()}{valueText} | {throwAction} | [Q] Drop";
                }

                if (isCursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    ThrowRock();
                    return;
                }

                if (dropPressed)
                {
                    DropRock();
                    return;
                }
            }
            else
            {
                // Not carrying anything
                if (hitSomething)
                {
                    ProceduralRock hitRock = hit.collider.GetComponentInParent<ProceduralRock>();
                    CuttingSawStation saw = hit.collider.GetComponentInParent<CuttingSawStation>();
                    WindowGrindingStation grinder = hit.collider.GetComponentInParent<WindowGrindingStation>();
                    CoreDrillingStation drill = hit.collider.GetComponentInParent<CoreDrillingStation>();
                    CarvingLatheStation lathe = hit.collider.GetComponentInParent<CarvingLatheStation>();
                    BuffingWheelStation buff = hit.collider.GetComponentInParent<BuffingWheelStation>();

                    if (hitRock != null && hitRock.IsStationMounted &&
                        saw == null && grinder == null && drill == null && lathe == null && buff == null)
                    {
                        ResolveStationFromMountedRock(hitRock, out saw, out grinder, out drill, out lathe, out buff);
                    }

                    // Check Cutting Station
                    if (saw != null)
                    {
                        if (saw.State == SawState.RockLoaded)
                        {
                            currentPrompt = "[E] Start Cutting Saw";
                            if (interactPressed)
                            {
                                if (IsSpawned && saw.IsSpawned)
                                    saw.RequestStartCutServerRpc();
                                else
                                    saw.StartCut();
                                return;
                            }
                        }
                        else if (saw.State == SawState.CutComplete)
                        {
                            currentPrompt = "[E] Reset Saw Station";
                            if (interactPressed)
                            {
                                if (IsSpawned && saw.IsSpawned)
                                    saw.RequestResetStationServerRpc();
                                else
                                    saw.ResetStation();
                                return;
                            }
                        }
                        else if (saw.State == SawState.Cutting)
                        {
                            currentPrompt = "Cutting in progress...";
                        }
                    }

                    // Check Kai Chuang Window Grinder
                    if (grinder != null)
                    {
                        if (!WorkshopUpgradeStation.HasWindowGrinder)
                        {
                            currentPrompt = "[LOCKED] Buy Window Grinder ($250) at Upgrade Bench";
                        }
                        else if (grinder.State == GrinderState.Loaded || grinder.State == GrinderState.Grinding)
                        {
                            bool holdingE = keyboard.eKey.isPressed;
                            if (holdingE)
                            {
                                if (activeGrinderHold != grinder)
                                {
                                    activeGrinderHold = grinder;
                                    grinder.SetGrindingActiveLocal(true);
                                }
                            }
                            else if (activeGrinderHold == grinder)
                            {
                                activeGrinderHold = null;
                                grinder.SetGrindingActiveLocal(false);
                            }

                            string heatZone = grinder.Heat > 0.85f ? "<color=#F56B47>OVERHEAT!</color>" :
                                              (grinder.Heat >= WindowGrindingStation.EffectiveSweetMin && grinder.Heat <= WindowGrindingStation.EffectiveSweetMax ? "<color=#6EEB82>SWEET SPOT</color>" : "Warming");
                            GameHUD.EnsureExists().ShowMiniGame(
                                "KAI CHUANG · WINDOW GRINDING",
                                $"{Mathf.RoundToInt(grinder.Progress * 100f)}%  ({heatZone})",
                                grinder.Progress,
                                grinder.Heat,
                                WindowGrindingStation.EffectiveSweetMin,
                                WindowGrindingStation.EffectiveSweetMax,
                                "[Hold E] Grind Window   ·   [Q] Eject Boulder"
                            );
                            currentPrompt = "[Hold E] Grind Window (keep heat in green zone) | [Q] Eject";

                            if (dropPressed)
                            {
                                ReleaseActiveHoldStations();
                                if (IsSpawned && grinder.IsSpawned) grinder.RequestEjectRockServerRpc();
                                else grinder.EjectRockLocal();
                                return;
                            }
                        }
                        else if (grinder.State == GrinderState.Complete)
                        {
                            ReleaseActiveHoldStations();
                            GameHUD.Instance?.HideMiniGame();
                            currentPrompt = $"[E] Collect Windowed Boulder ({Mathf.RoundToInt(grinder.Quality * 100f)}% Window Quality)";
                            if (interactPressed)
                            {
                                if (IsSpawned && grinder.IsSpawned) grinder.RequestEjectRockServerRpc();
                                else grinder.EjectRockLocal();
                                return;
                            }
                        }
                    }
                    else
                    {
                        if (activeGrinderHold != null)
                        {
                            activeGrinderHold.SetGrindingActiveLocal(false);
                            activeGrinderHold = null;
                        }
                    }

                    // Check Core Drilling Press
                    if (drill != null)
                    {
                        if (!WorkshopUpgradeStation.HasCoreDrill)
                        {
                            currentPrompt = "[LOCKED] Buy Core Drilling Press ($900 · Cutter) at Upgrade Bench";
                        }
                        else if (drill.State == DrillState.Loaded || drill.State == DrillState.Drilling)
                        {
                            bool holdingE = keyboard.eKey.isPressed;
                            if (holdingE)
                            {
                                if (activeDrillHold != drill)
                                {
                                    activeDrillHold = drill;
                                    drill.SetDrillingActiveLocal(true);
                                }
                            }
                            else if (activeDrillHold == drill)
                            {
                                activeDrillHold = null;
                                drill.SetDrillingActiveLocal(false);
                            }

                            string pressZone = drill.Pressure > 0.85f ? "<color=#F56B47>EXCESS PRESSURE!</color>" :
                                               (drill.Pressure >= CoreDrillingStation.EffectiveSweetMin && drill.Pressure <= CoreDrillingStation.EffectiveSweetMax ? "<color=#6EEB82>STEADY BORE</color>" : "Low Pressure");
                            GameHUD.EnsureExists().ShowMiniGame(
                                "CORE DRILLING PRESS",
                                $"{Mathf.RoundToInt(drill.Progress * 100f)}%  ({pressZone})",
                                drill.Progress,
                                drill.Pressure,
                                CoreDrillingStation.EffectiveSweetMin,
                                CoreDrillingStation.EffectiveSweetMax,
                                "[Hold E] Drill Jade Core   ·   [Q] Eject Slab"
                            );
                            currentPrompt = "[Hold E] Drill Cylindrical Core | [Q] Eject";

                            if (dropPressed)
                            {
                                ReleaseActiveHoldStations();
                                if (IsSpawned && drill.IsSpawned) drill.RequestEjectOrResetServerRpc();
                                else drill.EjectOrResetLocal();
                                return;
                            }
                        }
                        else if (drill.State == DrillState.Complete)
                        {
                            ReleaseActiveHoldStations();
                            GameHUD.Instance?.HideMiniGame();
                            currentPrompt = "[E] Reset Core Drill Press (pick up core on right tray!)";
                            if (interactPressed)
                            {
                                if (IsSpawned && drill.IsSpawned) drill.RequestEjectOrResetServerRpc();
                                else drill.EjectOrResetLocal();
                                return;
                            }
                        }
                    }
                    else if (activeDrillHold != null)
                    {
                        activeDrillHold.SetDrillingActiveLocal(false);
                        activeDrillHold = null;
                    }

                    // Check Carving Lathe
                    if (lathe != null)
                    {
                        if (!WorkshopUpgradeStation.HasCarvingLathe)
                        {
                            currentPrompt = "[LOCKED] Buy Master Carving Lathe ($1,400 · Cutter) at Upgrade Bench";
                        }
                        else if (lathe.State == LatheState.Loaded || lathe.State == LatheState.Carving)
                        {
                            lathe.GetSweetZone(out float sweetMin, out float sweetMax);
                            float cursor = lathe.GetCurrentCursor01();
                            string recipeLabel = CarvingLatheStation.GetRecipeHudLabel(lathe.Recipe);
                            float prog = lathe.TotalPasses > 0 ? (float)lathe.PassesCompleted / lathe.TotalPasses : 0f;
                            int avgPct = Mathf.RoundToInt(lathe.AverageQuality * 100f);
                            string avgNote = lathe.PassesCompleted > 0
                                ? (lathe.AverageQuality < CarvingLatheStation.FailureQualityThreshold
                                    ? $"  ·  <color=#F56B47>Avg {avgPct}% (RISK FLAWED <40%)</color>"
                                    : $"  ·  <color=#6EEB82>Avg {avgPct}%</color>")
                                : "  ·  Keep Avg >=40%";
                            string hint = lathe.PassesCompleted == 0
                                ? "[E] or [Space] Strike Pass   ·   [R] Cycle Blueprint (6 Forms)   ·   [Q] Eject"
                                : "[E] or [Space] Strike Pass   ·   [Q] Eject";

                            GameHUD.EnsureExists().ShowMiniGame(
                                $"MASTER CARVING · {recipeLabel}",
                                $"Pass {lathe.PassesCompleted}/{lathe.TotalPasses}{avgNote}",
                                prog,
                                cursor,
                                sweetMin,
                                sweetMax,
                                hint
                            );
                            currentPrompt = lathe.PassesCompleted == 0
                                ? $"[E]/[Space] Strike Chisel | [R] Next Blueprint ({CarvingLatheStation.GetRecipeDisplayName(lathe.Recipe)}) | [Q] Eject"
                                : $"[E]/[Space] Strike Chisel (Pass {lathe.PassesCompleted + 1}/{lathe.TotalPasses}) | [Q] Eject";

                            if (keyboard.rKey.wasPressedThisFrame && lathe.PassesCompleted == 0)
                            {
                                lathe.ToggleRecipeLocal();
                                return;
                            }

                            if (interactPressed || keyboard.spaceKey.wasPressedThisFrame)
                            {
                                playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                                lathe.SubmitChiselPassLocal(cursor);
                                return;
                            }

                            if (dropPressed)
                            {
                                if (IsSpawned && lathe.IsSpawned) lathe.RequestCollectCarvedPieceServerRpc();
                                else lathe.CollectCarvedPieceLocal();
                                return;
                            }
                        }
                        else if (lathe.State == LatheState.Complete)
                        {
                            GameHUD.Instance?.HideMiniGame();
                            int pct = Mathf.RoundToInt(lathe.AverageQuality * 100f);
                            string carvedName = lathe.LastResultFlawed
                                ? "Flawed Abstract Carving (Chisel Slipped!)"
                                : CarvingLatheStation.GetRecipeDisplayName(lathe.Recipe);
                            currentPrompt = $"[E] Collect {carvedName} ({pct}% Craft Quality)";
                            if (interactPressed)
                            {
                                if (IsSpawned && lathe.IsSpawned) lathe.RequestCollectCarvedPieceServerRpc();
                                else lathe.CollectCarvedPieceLocal();
                                return;
                            }
                        }
                    }

                    // Check Diamond Buffing Wheel
                    if (buff != null)
                    {
                        if (!WorkshopUpgradeStation.HasBuffingWheel)
                        {
                            currentPrompt = "[LOCKED] Buy Diamond Buffing Wheel ($500) at Upgrade Bench";
                        }
                        else if (buff.State == BuffState.Loaded || buff.State == BuffState.Buffing)
                        {
                            bool holdingE = keyboard.eKey.isPressed;
                            if (holdingE)
                            {
                                if (activeBuffHold != buff)
                                {
                                    activeBuffHold = buff;
                                    buff.SetBuffingActiveLocal(true);
                                }
                            }
                            else if (activeBuffHold == buff)
                            {
                                activeBuffHold = null;
                                buff.SetBuffingActiveLocal(false);
                            }

                            GameHUD.EnsureExists().ShowMiniGame(
                                "DIAMOND BUFFING WHEEL",
                                $"Polish {Mathf.RoundToInt(buff.PolishProgress * 100f)}%",
                                buff.PolishProgress,
                                buff.PolishProgress,
                                0.85f,
                                1.0f,
                                "[Hold E] Polish to Mirror Finish (+35% Value)   ·   [Q] Collect"
                            );
                            currentPrompt = "[Hold E] Polish Jade | [Q] Collect";

                            if (dropPressed)
                            {
                                ReleaseActiveHoldStations();
                                if (IsSpawned && buff.IsSpawned) buff.RequestCollectPolishedPieceServerRpc();
                                else buff.CollectPolishedPieceLocal();
                                return;
                            }
                        }
                        else if (buff.State == BuffState.Complete)
                        {
                            ReleaseActiveHoldStations();
                            GameHUD.Instance?.HideMiniGame();
                            currentPrompt = "[E] Collect Mirror-Polished Jade (+35% Value)";
                            if (interactPressed)
                            {
                                if (IsSpawned && buff.IsSpawned) buff.RequestCollectPolishedPieceServerRpc();
                                else buff.CollectPolishedPieceLocal();
                                return;
                            }
                        }
                    }
                    else if (activeBuffHold != null)
                    {
                        activeBuffHold.SetBuffingActiveLocal(false);
                        activeBuffHold = null;
                    }

                    // Check Workshop Upgrade Bench
                    WorkshopUpgradeStation upgradeBench = hit.collider.GetComponentInParent<WorkshopUpgradeStation>();
                    if (upgradeBench != null)
                    {
                        PlayerProgression localProg = PlayerProgression.LocalInstance;
                        PlayerWallet localWallet = PlayerWallet.LocalInstance;
                        LapidaryRank playerRank = localProg != null ? localProg.Rank : LapidaryRank.Apprentice;
                        int playerCash = localWallet != null ? localWallet.Cash : 0;

                        string basePrompt = upgradeBench.GetInteractionPrompt(playerRank, playerCash);
                        currentPrompt = $"[E] Inspect Upgrade Bench  |  {basePrompt}";
                        if (keyboard.rKey.wasPressedThisFrame)
                        {
                            upgradeBench.CycleSelectionLocal();
                            return;
                        }
                        if (interactPressed)
                        {
                            if (TryGetComponent<ShopCameraController>(out var shopCam))
                            {
                                shopCam.EnterUpgradeBenchFocus(upgradeBench);
                            }
                            else
                            {
                                upgradeBench.RequestPurchaseSelectedLocal();
                            }
                            return;
                        }
                    }

                    // Check Bazaar Quest & Order Board
                    QuestManager questBoard = hit.collider.GetComponentInParent<QuestManager>();
                    if (questBoard != null)
                    {
                        currentPrompt = questBoard.GetBoardInteractionPrompt();
                        if (keyboard.rKey.wasPressedThisFrame)
                        {
                            questBoard.RequestRefreshOrderLocal();
                            return;
                        }
                        if (interactPressed)
                        {
                            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                            questBoard.ShowDetailedBoardDialogue();
                            return;
                        }
                    }

                    // Check VIP Auction Pavilion
                    VipAuctionHouse auctionHouse = hit.collider.GetComponentInParent<VipAuctionHouse>();
                    if (auctionHouse != null)
                    {
                        ulong localClientId = (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                            ? NetworkManager.Singleton.LocalClientId
                            : 0;
                        currentPrompt = auctionHouse.GetInteractionPrompt(localClientId);

                        if (auctionHouse.State == AuctionState.Idle && interactPressed)
                        {
                            auctionHouse.RequestStartAuctionLocal();
                            return;
                        }
                        if (auctionHouse.State == AuctionState.ActiveBidding)
                        {
                            if (interactPressed)
                            {
                                auctionHouse.RequestPlaceBidLocal(isJumpBid: false);
                                return;
                            }
                            if (buyPressed)
                            {
                                auctionHouse.RequestPlaceBidLocal(isJumpBid: true);
                                return;
                            }
                        }
                    }

                    // Check Masterpiece Trophy Showcase Pedestals
                    TrophyShowcaseStation trophyStand = hit.collider.GetComponentInParent<TrophyShowcaseStation>();
                    if (trophyStand != null)
                    {
                        int slotIdx = trophyStand.GetSlotIndexForCollider(hit.collider);
                        currentPrompt = trophyStand.GetPromptForSlot(slotIdx, null);
                        if (interactPressed && slotIdx >= 0 && trophyStand.IsSlotOccupied(slotIdx))
                        {
                            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                            trophyStand.MountOrRetrieveLocal(slotIdx, this);
                            return;
                        }
                    }

                    // Check Courtyard Time Bell
                    DayNightCycleManager timeBell = hit.collider.GetComponentInParent<DayNightCycleManager>();
                    if (timeBell != null)
                    {
                        currentPrompt = timeBell.GetBellPrompt();
                        if (interactPressed)
                        {
                            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                            timeBell.RingBellLocal();
                            return;
                        }
                    }

                    // Check Curiosities & Novelty Stall
                    CuriositiesShop curiosities = hit.collider.GetComponentInParent<CuriositiesShop>();
                    if (curiosities != null)
                    {
                        int playerCash = PlayerWallet.LocalInstance != null ? PlayerWallet.LocalInstance.Cash : 0;
                        string basePrompt = curiosities.GetInteractionPrompt(playerCash).Replace("[E] ", "");
                        currentPrompt = $"[E] Inspect Curiosities Stall  |  {basePrompt}";
                        if (keyboard.rKey.wasPressedThisFrame)
                        {
                            curiosities.CycleSelectionLocal();
                            return;
                        }
                        if (interactPressed)
                        {
                            if (TryGetComponent<ShopCameraController>(out var shopCam))
                            {
                                shopCam.EnterCuriositiesFocus(curiosities);
                            }
                            else
                            {
                                playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                                curiosities.RequestPurchaseOrUseLocal(toysController);
                            }
                            return;
                        }
                    }

                    // Check Multi-Boulder Bazaar Handcart (must precede generic rock pickup so bed boulders don't steal raycast)
                    BazaarHandcart emptyHandcart = hit.collider.GetComponentInParent<BazaarHandcart>();
                    if (emptyHandcart != null)
                    {
                        currentPrompt = emptyHandcart.GetPromptText(this, toysController);
                        if (!CuriositiesShop.HasHandcart)
                        {
                            return;
                        }
                        if (interactPressed)
                        {
                            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                            emptyHandcart.TogglePushLocal();
                            return;
                        }
                        if (keyboard.rKey.wasPressedThisFrame)
                        {
                            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                            emptyHandcart.UnloadRockLocal(this);
                            return;
                        }
                        if (buyPressed && toysController != null && toysController.IsShrunk)
                        {
                            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                            emptyHandcart.RequestToggleRideLocal();
                            return;
                        }
                        return;
                    }

                    // Check Locked Valley Zone Gate
                    ValleyZoneGate zoneGate = hit.collider.GetComponentInParent<ValleyZoneGate>();
                    if (zoneGate != null && !zoneGate.IsUnlocked)
                    {
                        currentPrompt = zoneGate.GetLockedPrompt();
                        return;
                    }

                    // Check Ephemeral Wandering Motherlode Outcrop
                    WanderingMotherlodeOutcrop motherlode = hit.collider.GetComponentInParent<WanderingMotherlodeOutcrop>();
                    if (motherlode != null && motherlode.IsActive)
                    {
                        currentPrompt = motherlode.GetPromptText();
                        if (interactPressed)
                        {
                            playerVisuals?.TriggerMiningAnimation();
                            motherlode.TryMineLocal();
                            return;
                        }
                    }

                    // Check Campfire Bench Seating
                    CourtyardBenchSeat benchSeat = hit.collider.GetComponentInParent<CourtyardBenchSeat>();
                    if (benchSeat != null)
                    {
                        currentPrompt = benchSeat.GetPromptForCollider(hit.collider, hit.point);
                        int seatIdx = benchSeat.GetSeatIndexForCollider(hit.collider, hit.point);
                        if (interactPressed && seatIdx >= 0)
                        {
                            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                            benchSeat.RequestSitLocal(seatIdx);
                            return;
                        }
                    }

                    // Check Stone Basketball Court Scoreboard Reset
                    StoneBasketballCourt hoopCourt = hit.collider.GetComponentInParent<StoneBasketballCourt>();
                    if (hoopCourt != null && hit.collider.name.Contains("Scoreboard"))
                    {
                        currentPrompt = hoopCourt.GetScoreboardPrompt();
                        if (interactPressed)
                        {
                            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                            hoopCourt.RequestResetScoreLocal();
                            return;
                        }
                    }

                    // Check Escape Minecart (Final Objective in Old Mine Lao Keng)
                    EscapeMinecartStation escapeCartEmpty = hit.collider.GetComponentInParent<EscapeMinecartStation>();
                    if (escapeCartEmpty != null)
                    {
                        currentPrompt = escapeCartEmpty.GetPromptText(null);
                        if (interactPressed)
                        {
                            escapeCartEmpty.TryTriggerEscape(this, null);
                            return;
                        }
                    }

                    // Check Mining Pile
                    MiningPile mine = hit.collider.GetComponentInParent<MiningPile>();
                    if (mine != null)
                    {
                        currentPrompt = mine.GetPromptText();
                        if (interactPressed && mine.IsReady)
                        {
                            if (IsSpawned && !IsServer)
                            {
                                if (mine.TryGetComponent<NetworkObject>(out var mineNetObj) && mineNetObj.IsSpawned)
                                {
                                    RequestMineRockServerRpc(mineNetObj);
                                }
                                else
                                {
                                    RequestMineRockPositionServerRpc(mine.transform.position);
                                }

                                SeekingForJade.Core.TutorialManager.Instance?.NotifyBoulderMined();
                                PlayerVisuals vis = GetComponent<PlayerVisuals>();
                                if (vis != null) vis.TriggerMiningAnimation();
                            }
                            else
                            {
                                if (mine.TryMineRock(out _))
                                {
                                    SeekingForJade.Core.TutorialManager.Instance?.NotifyBoulderMined();
                                    SeekingForJade.VFX.RockVFXManager.SpawnSmashImpactVFX(mine.transform.position + Vector3.up * 0.8f, Vector3.up);
                                    PlayerVisuals vis = GetComponent<PlayerVisuals>();
                                    if (vis != null) vis.TriggerMiningAnimation();
                                }
                            }
                            return;
                        }
                    }

                    // Check Trader NPC & Appraisal Scale
                    JadeTraderNPC trader = hit.collider.GetComponentInParent<JadeTraderNPC>();
                    if (trader != null)
                    {
                        bool lookingAtScale = hit.collider.name.Contains("Scale") || hit.collider.name.Contains("Appraisal") || hit.collider.name.Contains("Plate");

                        if (lookingAtScale)
                        {
                            currentPrompt = trader.GetAppraisalPrompt();
                            if (interactPressed)
                            {
                                if (IsSpawned && trader.IsSpawned)
                                {
                                    trader.RequestSellPlacedSlicesServerRpc();
                                }
                                else
                                {
                                    trader.TrySellPlacedSlices(out _, out _);
                                }
                                return;
                            }
                        }
                        else
                        {
                            // Looking at Master Chen or Trader Stall
                            currentPrompt = trader.GetGreetingPrompt();
                            if (interactPressed)
                            {
                                if (TryGetComponent<ShopCameraController>(out var shopCam))
                                {
                                    shopCam.EnterTraderFocus(trader, null);
                                    return;
                                }
                            }
                            if (keyboard.rKey.wasPressedThisFrame)
                            {
                                playerVisuals?.TriggerAction(PlayerActionAnim.Interact);
                                if (IsSpawned && trader.IsSpawned) trader.RequestGreetReactionServerRpc();
                                else trader.TriggerGreetReactionLocal();

                                GameHUD hud = GameHUD.EnsureExists();
                                if (hud.IsDialogueTyping)
                                {
                                    hud.CompleteDialogueInstant();
                                }
                                else
                                {
                                    string advice = trader.SpeakNextAdvice();
                                    hud.ShowDialogue("Master Chen · Jade Merchant", advice, 7.5f);
                                }
                                return;
                            }
                            if (buyPressed)
                            {
                                if (IsSpawned && trader.IsSpawned)
                                {
                                    trader.RequestBuyFirstAvailableServerRpc();
                                }
                                else if (trader.TryBuyFirstAvailable(out ProceduralRock boughtRock))
                                {
                                    PickUpRock(boughtRock);
                                }
                                return;
                            }
                        }
                    }

                    // Check Rock
                    ProceduralRock rock = hit.collider.GetComponentInParent<ProceduralRock>();
                    if (rock != null)
                    {
                        if (rock.IsMarketDisplay)
                        {
                            if (VipAuctionHouse.Instance != null && VipAuctionHouse.Instance.IsAuctionLotRock(rock))
                            {
                                ulong localClientId = (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                                    ? NetworkManager.Singleton.LocalClientId
                                    : 0;
                                currentPrompt = VipAuctionHouse.Instance.GetInteractionPrompt(localClientId);
                                if (interactPressed)
                                {
                                    VipAuctionHouse.Instance.RequestPlaceBidLocal(isJumpBid: false);
                                    return;
                                }
                                if (buyPressed)
                                {
                                    VipAuctionHouse.Instance.RequestPlaceBidLocal(isJumpBid: true);
                                    return;
                                }
                                return;
                            }

                            currentPrompt = $"[E] Browse Close-Up (360° / Haggle)  |  [B] Quick Buy {rock.Data?.rockName ?? "Boulder"} (${rock.MarketPrice})  |  [F] Torch";
                            if (interactPressed)
                            {
                                JadeTraderNPC traderNpc = Object.FindAnyObjectByType<JadeTraderNPC>();
                                if (traderNpc != null && TryGetComponent<ShopCameraController>(out var shopCam))
                                {
                                    shopCam.EnterTraderFocus(traderNpc, rock);
                                }
                                return;
                            }
                            if (buyPressed)
                            {
                                JadeTraderNPC traderNpc = Object.FindAnyObjectByType<JadeTraderNPC>();
                                if (traderNpc != null)
                                {
                                    if (IsSpawned && traderNpc.IsSpawned && rock.TryGetComponent<NetworkObject>(out var rockNetObj) && rockNetObj.IsSpawned)
                                    {
                                        traderNpc.RequestBuyDisplayRockServerRpc(rockNetObj);
                                    }
                                    else if (traderNpc.TryBuyDisplayRock(rock))
                                    {
                                        PickUpRock(rock);
                                    }
                                }
                                return;
                            }
                        }
                        else
                        {
                            if (rock.IsStationMounted)
                            {
                                return;
                            }

                            string valueText = rock.HasExposedJade ? $" (${rock.GetEstimatedValue():N0})" : "";
                            string methodText = rock.Method == CutMethod.RoughSmash ? " [Smashed -60%]" : (rock.Method == CutMethod.PrecisionSaw ? " [Clean Cut]" : "");
                            currentPrompt = $"[E] Pick Up {rock.WeightKg:F1}kg {rock.GetDisplayLabel()}{methodText}{valueText}";

                            if (interactPressed)
                            {
                                PickUpRock(rock);
                                return;
                            }
                        }
                    }
                }
                else
                {
                    ReleaseActiveHoldStations();
                }
            }
        }

        private void LateUpdate()
        {
            if (holdPoint == null) return;

            // 1. Local owner position update for zero lag
            if (carriedRock != null)
            {
                carriedRock.transform.position = holdPoint.position;
                carriedRock.transform.rotation = holdPoint.rotation;
            }

            // 2. Server updates rock position on network so position matches holdPoint
            if (IsSpawned && IsServer && netCarriedRock.Value.TryGet(out NetworkObject rockNetObj))
            {
                rockNetObj.transform.position = holdPoint.position;
                rockNetObj.transform.rotation = holdPoint.rotation;
            }
        }

        public bool ServerConsumeCarriedRock(out ProceduralRock consumedRock)
        {
            consumedRock = null;
            if (IsSpawned && !IsServer) return false;

            if (IsSpawned)
            {
                if (!netCarriedRock.Value.TryGet(out NetworkObject rockNetObj)) return false;
                if (!rockNetObj.TryGetComponent<ProceduralRock>(out consumedRock)) return false;

                netCarriedRock.Value = default;
                SetRockColliderClientRpc(rockNetObj, true);
                return true;
            }

            if (carriedRock == null) return false;
            consumedRock = carriedRock;
            carriedRock = null;
            return true;
        }

        public bool ServerGiveRockToPlayer(NetworkObject rockNetObj)
        {
            if (rockNetObj == null) return false;
            if (IsSpawned && !IsServer) return false;

            if (IsSpawned)
            {
                netCarriedRock.Value = rockNetObj;
            }

            if (rockNetObj.TryGetComponent<ProceduralRock>(out var rock))
            {
                carriedRock = rock;
                if (rock.TryGetComponent<Rigidbody>(out var rb))
                {
                    if (!rb.isKinematic)
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                    rb.isKinematic = true;
                }

                if (rock.TryGetComponent<RockImpactBreaker>(out var breaker))
                {
                    breaker.ResetBreaker();
                }
            }

            if (IsSpawned)
            {
                SetRockColliderClientRpc(rockNetObj, false);
                PlayInteractionAudioClientRpc();
            }
            else
            {
                PlayPickupDropSoundLocal();
            }

            return true;
        }

        public void PickUpPurchasedOffline(ProceduralRock rock)
        {
            if (!IsSpawned) PickUpRock(rock);
        }

        private void PickUpRock(ProceduralRock rock)
        {
            if (rock == null || rock.IsStationMounted) return;

            carriedRock = rock;
            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);

            // Disable collider immediately so it never blocks the player's CharacterController
            if (rock.TryGetComponent<Collider>(out var col))
            {
                col.enabled = false;
            }

            if (rock.TryGetComponent<Rigidbody>(out var rb))
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }

            if (rock.TryGetComponent<Unity.Netcode.Components.NetworkTransform>(out var netTransform))
            {
                netTransform.enabled = false;
            }

            if (IsSpawned)
            {
                if (rock.TryGetComponent<NetworkObject>(out var rockNetObj))
                {
                    if (IsServer && !rockNetObj.IsSpawned)
                    {
                        rockNetObj.Spawn();
                    }
                    if (rockNetObj.IsSpawned)
                    {
                        RequestPickUpServerRpc(rockNetObj);
                    }
                }
            }
            else
            {
                PlayPickupDropSoundLocal();
            }
        }

        private void ThrowRock()
        {
            if (carriedRock == null) return;

            ProceduralRock rock = carriedRock;
            carriedRock = null;
            playerVisuals?.TriggerAction(PlayerActionAnim.Throw);

            Vector3 throwVelocity = playerCamera != null ? playerCamera.forward * throwForce : transform.forward * throwForce;

            if (IsSpawned)
            {
                RequestThrowServerRpc(throwVelocity);
            }
            else
            {
                Vector3 throwDir = throwVelocity.sqrMagnitude > 0.01f ? throwVelocity.normalized : transform.forward;
                rock.transform.position += throwDir * 0.6f;

                if (rock.TryGetComponent<Collider>(out var col))
                {
                    col.enabled = true;
                }
                if (rock.TryGetComponent<Rigidbody>(out var rb))
                {
                    rb.isKinematic = false;
                    rb.linearVelocity = throwVelocity;
                    rb.angularVelocity = Random.insideUnitSphere * 6f;
                }

                if (rock.TryGetComponent<RockImpactBreaker>(out var breaker))
                {
                    breaker.ResetBreaker();
                    breaker.IsArmed = true;
                }

                PlayPickupDropSoundLocal();
            }
        }

        private void DropRock()
        {
            if (carriedRock == null) return;

            ProceduralRock rock = carriedRock;
            carriedRock = null;

            Vector3 dropVelocity = playerCamera != null ? playerCamera.forward * 1.5f : transform.forward * 1.5f;

            if (IsSpawned)
            {
                RequestDropServerRpc(dropVelocity);
            }
            else
            {
                if (rock.TryGetComponent<Collider>(out var col))
                {
                    col.enabled = true;
                }
                if (rock.TryGetComponent<Rigidbody>(out var rb))
                {
                    rb.isKinematic = false;
                    rb.linearVelocity = dropVelocity;
                }

                if (rock.TryGetComponent<RockImpactBreaker>(out var breaker))
                {
                    breaker.IsArmed = false;
                }

                PlayPickupDropSoundLocal();
            }
        }

        private void ClampRockToSaw(CuttingSawStation saw)
        {
            if (saw == null || carriedRock == null) return;
            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);

            if (IsSpawned && saw.IsSpawned)
            {
                RequestClampRockToSawServerRpc(saw.NetworkObject);
            }
            else
            {
                ProceduralRock rockToClamp = carriedRock;
                carriedRock = null;
                saw.TryLoadRock(rockToClamp);
            }
        }

        private void MountOnWindowGrinder(WindowGrindingStation grinder)
        {
            if (grinder == null || carriedRock == null) return;
            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);

            if (IsSpawned && grinder.IsSpawned)
            {
                RequestMountOnWindowGrinderServerRpc(grinder.NetworkObject);
            }
            else
            {
                ProceduralRock rockToMount = carriedRock;
                carriedRock = null;
                grinder.ServerLoadRock(rockToMount);
            }
        }

        private void MountOnCoreDrill(CoreDrillingStation drill)
        {
            if (drill == null || carriedRock == null) return;
            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);

            if (IsSpawned && drill.IsSpawned)
            {
                RequestMountOnCoreDrillServerRpc(drill.NetworkObject);
            }
            else
            {
                ProceduralRock rockToMount = carriedRock;
                carriedRock = null;
                drill.ServerLoadRock(rockToMount);
            }
        }

        private void MountOnCarvingLathe(CarvingLatheStation lathe)
        {
            if (lathe == null || carriedRock == null) return;
            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);

            if (IsSpawned && lathe.IsSpawned)
            {
                RequestMountOnCarvingLatheServerRpc(lathe.NetworkObject);
            }
            else
            {
                ProceduralRock rockToMount = carriedRock;
                carriedRock = null;
                lathe.ServerLoadRock(rockToMount);
            }
        }

        private void MountOnBuffingWheel(BuffingWheelStation buff)
        {
            if (buff == null || carriedRock == null) return;
            playerVisuals?.TriggerAction(PlayerActionAnim.Interact);

            if (IsSpawned && buff.IsSpawned)
            {
                RequestMountOnBuffingWheelServerRpc(buff.NetworkObject);
            }
            else
            {
                ProceduralRock rockToMount = carriedRock;
                carriedRock = null;
                buff.ServerLoadRock(rockToMount);
            }
        }

        private void ReleaseActiveHoldStations()
        {
            if (activeGrinderHold != null)
            {
                activeGrinderHold.SetGrindingActiveLocal(false);
                activeGrinderHold = null;
            }
            if (activeDrillHold != null)
            {
                activeDrillHold.SetDrillingActiveLocal(false);
                activeDrillHold = null;
            }
            if (activeBuffHold != null)
            {
                activeBuffHold.SetBuffingActiveLocal(false);
                activeBuffHold = null;
            }
        }

        private void EnsureWorkstationsCached()
        {
            if (cachedSaws == null) cachedSaws = Object.FindObjectsByType<CuttingSawStation>(FindObjectsInactive.Include);
            if (cachedGrinders == null) cachedGrinders = Object.FindObjectsByType<WindowGrindingStation>(FindObjectsInactive.Include);
            if (cachedDrills == null) cachedDrills = Object.FindObjectsByType<CoreDrillingStation>(FindObjectsInactive.Include);
            if (cachedLathes == null) cachedLathes = Object.FindObjectsByType<CarvingLatheStation>(FindObjectsInactive.Include);
            if (cachedBuffs == null) cachedBuffs = Object.FindObjectsByType<BuffingWheelStation>(FindObjectsInactive.Include);
        }

        private void ResolveStationFromMountedRock(
            ProceduralRock rock,
            out CuttingSawStation saw,
            out WindowGrindingStation grinder,
            out CoreDrillingStation drill,
            out CarvingLatheStation lathe,
            out BuffingWheelStation buff)
        {
            saw = null;
            grinder = null;
            drill = null;
            lathe = null;
            buff = null;
            if (rock == null) return;

            EnsureWorkstationsCached();

            for (int i = 0; i < cachedSaws.Length; i++)
            {
                if (cachedSaws[i] != null && cachedSaws[i].HoldsRock(rock)) { saw = cachedSaws[i]; return; }
            }
            for (int i = 0; i < cachedGrinders.Length; i++)
            {
                if (cachedGrinders[i] != null && cachedGrinders[i].HoldsRock(rock)) { grinder = cachedGrinders[i]; return; }
            }
            for (int i = 0; i < cachedDrills.Length; i++)
            {
                if (cachedDrills[i] != null && cachedDrills[i].HoldsRock(rock)) { drill = cachedDrills[i]; return; }
            }
            for (int i = 0; i < cachedLathes.Length; i++)
            {
                if (cachedLathes[i] != null && cachedLathes[i].HoldsRock(rock)) { lathe = cachedLathes[i]; return; }
            }
            for (int i = 0; i < cachedBuffs.Length; i++)
            {
                if (cachedBuffs[i] != null && cachedBuffs[i].HoldsRock(rock)) { buff = cachedBuffs[i]; return; }
            }
        }

        [ServerRpc]
        private void RequestPickUpServerRpc(NetworkObjectReference rockRef)
        {
            if (!rockRef.TryGet(out NetworkObject rockNetObj)) return;
            if (netCarriedRock.Value.TryGet(out _)) return;

            if (Vector3.Distance(transform.position, rockNetObj.transform.position) > reachDistance + 2.5f)
            {
                return;
            }

            if (rockNetObj.TryGetComponent<ProceduralRock>(out var rock) && (rock.IsMarketDisplay || rock.IsStationMounted))
            {
                return;
            }

            ServerGiveRockToPlayer(rockNetObj);
        }

        [ServerRpc]
        private void RequestThrowServerRpc(Vector3 throwVelocity)
        {
            if (netCarriedRock.Value.TryGet(out NetworkObject rockNetObj))
            {
                netCarriedRock.Value = default;

                SetRockColliderClientRpc(rockNetObj, true);
                PlayInteractionAudioClientRpc();

                if (rockNetObj.TryGetComponent<ProceduralRock>(out var rock))
                {
                    Vector3 throwDir = throwVelocity.sqrMagnitude > 0.01f ? throwVelocity.normalized : transform.forward;
                    rock.transform.position += throwDir * 0.6f;

                    if (rock.TryGetComponent<Rigidbody>(out var rb))
                    {
                        rb.isKinematic = false;
                        rb.linearVelocity = throwVelocity;
                        rb.angularVelocity = Random.insideUnitSphere * 6f;
                    }

                    if (rock.TryGetComponent<RockImpactBreaker>(out var breaker))
                    {
                        breaker.ResetBreaker();
                        breaker.IsArmed = true;
                    }
                }
            }
        }

        [ServerRpc]
        private void RequestDropServerRpc(Vector3 dropVelocity)
        {
            if (netCarriedRock.Value.TryGet(out NetworkObject rockNetObj))
            {
                netCarriedRock.Value = default;

                SetRockColliderClientRpc(rockNetObj, true);
                PlayInteractionAudioClientRpc();

                if (rockNetObj.TryGetComponent<ProceduralRock>(out var rock))
                {
                    if (rock.TryGetComponent<Rigidbody>(out var rb))
                    {
                        rb.isKinematic = false;
                        rb.linearVelocity = dropVelocity;
                    }

                    if (rock.TryGetComponent<RockImpactBreaker>(out var breaker))
                    {
                        breaker.IsArmed = false;
                    }
                }
            }
        }

        [ServerRpc]
        private void RequestClampRockToSawServerRpc(NetworkObjectReference sawRef)
        {
            if (!netCarriedRock.Value.TryGet(out NetworkObject rockNetObj)) return;
            if (!sawRef.TryGet(out NetworkObject sawNetObj)) return;
            if (!sawNetObj.TryGetComponent<CuttingSawStation>(out var saw)) return;
            if (!rockNetObj.TryGetComponent<ProceduralRock>(out var rock)) return;

            if (Vector3.Distance(transform.position, saw.transform.position) > reachDistance + 2.5f) return;
            if (saw.State != SawState.Idle || rock.IsSliced || rock.IsStationMounted) return;

            netCarriedRock.Value = default;
            SetRockColliderClientRpc(rockNetObj, true);
            saw.ServerLoadRock(rock);
        }

        [ServerRpc]
        private void RequestMountOnWindowGrinderServerRpc(NetworkObjectReference grinderRef)
        {
            if (!netCarriedRock.Value.TryGet(out NetworkObject rockNetObj)) return;
            if (!grinderRef.TryGet(out NetworkObject grinderNetObj)) return;
            if (!grinderNetObj.TryGetComponent<WindowGrindingStation>(out var grinder)) return;
            if (!rockNetObj.TryGetComponent<ProceduralRock>(out var rock)) return;

            if (Vector3.Distance(transform.position, grinder.transform.position) > reachDistance + 2.5f) return;
            if (!WorkshopUpgradeStation.HasWindowGrinder) return;
            if (grinder.State != GrinderState.Idle || rock.IsSliced || rock.HasWindow || rock.IsStationMounted || rock.Form != CraftedForm.RawBoulder) return;

            netCarriedRock.Value = default;
            SetRockColliderClientRpc(rockNetObj, true);
            grinder.ServerLoadRock(rock);
        }

        [ServerRpc]
        private void RequestMountOnCoreDrillServerRpc(NetworkObjectReference drillRef)
        {
            if (!netCarriedRock.Value.TryGet(out NetworkObject rockNetObj)) return;
            if (!drillRef.TryGet(out NetworkObject drillNetObj)) return;
            if (!drillNetObj.TryGetComponent<CoreDrillingStation>(out var drill)) return;
            if (!rockNetObj.TryGetComponent<ProceduralRock>(out var rock)) return;

            if (Vector3.Distance(transform.position, drill.transform.position) > reachDistance + 2.5f) return;
            if (!WorkshopUpgradeStation.HasCoreDrill) return;
            if (drill.State != DrillState.Idle || !rock.IsSliced || rock.HasCoreDrilled || rock.IsStationMounted || rock.Form != CraftedForm.CutSlab) return;

            netCarriedRock.Value = default;
            SetRockColliderClientRpc(rockNetObj, true);
            drill.ServerLoadRock(rock);
        }

        [ServerRpc]
        private void RequestMountOnCarvingLatheServerRpc(NetworkObjectReference latheRef)
        {
            if (!netCarriedRock.Value.TryGet(out NetworkObject rockNetObj)) return;
            if (!latheRef.TryGet(out NetworkObject latheNetObj)) return;
            if (!latheNetObj.TryGetComponent<CarvingLatheStation>(out var lathe)) return;
            if (!rockNetObj.TryGetComponent<ProceduralRock>(out var rock)) return;

            if (Vector3.Distance(transform.position, lathe.transform.position) > reachDistance + 2.5f) return;
            if (!WorkshopUpgradeStation.HasCarvingLathe) return;
            if (lathe.State != LatheState.Idle || rock.IsStationMounted || (rock.Form != CraftedForm.CutSlab && rock.Form != CraftedForm.CylindricalCore)) return;

            netCarriedRock.Value = default;
            SetRockColliderClientRpc(rockNetObj, true);
            lathe.ServerLoadRock(rock);
        }

        [ServerRpc]
        private void RequestMountOnBuffingWheelServerRpc(NetworkObjectReference buffRef)
        {
            if (!netCarriedRock.Value.TryGet(out NetworkObject rockNetObj)) return;
            if (!buffRef.TryGet(out NetworkObject buffNetObj)) return;
            if (!buffNetObj.TryGetComponent<BuffingWheelStation>(out var buff)) return;
            if (!rockNetObj.TryGetComponent<ProceduralRock>(out var rock)) return;

            if (Vector3.Distance(transform.position, buff.transform.position) > reachDistance + 2.5f) return;
            if (!WorkshopUpgradeStation.HasBuffingWheel) return;
            if (buff.State != BuffState.Idle || !rock.HasExposedJade || rock.IsStationMounted || rock.PolishLevel >= 0.99f) return;

            netCarriedRock.Value = default;
            SetRockColliderClientRpc(rockNetObj, true);
            buff.ServerLoadRock(rock);
        }

        [ServerRpc]
        private void RequestHandOffRockServerRpc(NetworkObjectReference targetPlayerRef)
        {
            if (!netCarriedRock.Value.TryGet(out NetworkObject senderRockObj)) return;
            if (!targetPlayerRef.TryGet(out NetworkObject targetNetObj)) return;
            if (!targetNetObj.TryGetComponent<PlayerInteraction>(out var targetPlayer)) return;
            if (targetPlayer == this) return;

            if (Vector3.Distance(transform.position, targetPlayer.transform.position) > reachDistance + 2.5f)
            {
                return;
            }

            PlayerWallet senderWallet = PlayerWallet.GetForClient(OwnerClientId);
            PlayerWallet targetWallet = PlayerWallet.GetForClient(targetPlayer.OwnerClientId);
            ulong senderNum = OwnerClientId + 1;
            ulong targetNum = targetPlayer.OwnerClientId + 1;

            if (targetPlayer.netCarriedRock.Value.TryGet(out NetworkObject targetRockObj))
            {
                // Swap rocks between both players
                netCarriedRock.Value = targetRockObj;
                targetPlayer.netCarriedRock.Value = senderRockObj;

                SetRockColliderClientRpc(targetRockObj, false);
                SetRockColliderClientRpc(senderRockObj, false);
                PlayInteractionAudioClientRpc();
                targetPlayer.PlayInteractionAudioClientRpc();

                senderWallet?.ServerNotifyToast($"Swapped rocks with Player #{targetNum}", true);
                targetWallet?.ServerNotifyToast($"Swapped rocks with Player #{senderNum}", true);
            }
            else
            {
                // Hand off rock to empty-handed player
                netCarriedRock.Value = default;
                targetPlayer.ServerGiveRockToPlayer(senderRockObj);
                PlayInteractionAudioClientRpc();

                senderWallet?.ServerNotifyToast($"Handed rock to Player #{targetNum}", true);
                targetWallet?.ServerNotifyToast($"Received rock from Player #{senderNum}", true);
            }
        }

        [ClientRpc]
        private void SetRockColliderClientRpc(NetworkObjectReference rockRef, bool colliderEnabled)
        {
            if (rockRef.TryGet(out NetworkObject rockNetObj))
            {
                if (rockNetObj.TryGetComponent<Collider>(out var col))
                {
                    col.enabled = colliderEnabled;
                }
                if (rockNetObj.TryGetComponent<Unity.Netcode.Components.NetworkTransform>(out var netTransform))
                {
                    netTransform.enabled = colliderEnabled;
                }
                if (rockNetObj.TryGetComponent<Rigidbody>(out var rb))
                {
                    if (!colliderEnabled && !rb.isKinematic)
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                    rb.isKinematic = !colliderEnabled;
                }
            }
        }

        [ClientRpc]
        private void PlayInteractionAudioClientRpc()
        {
            PlayPickupDropSoundLocal();
        }

        private void PlayPickupDropSoundLocal()
        {
            if (audioSource != null && pickupDropSound != null)
            {
                audioSource.PlayOneShot(pickupDropSound, 0.75f);
            }
        }

        [ServerRpc]
        private void RequestMineRockServerRpc(NetworkObjectReference mineRef)
        {
            if (mineRef.TryGet(out NetworkObject mineObj))
            {
                MiningPile mine = mineObj.GetComponent<MiningPile>();
                if (mine != null && mine.IsReady)
                {
                    if (mine.TryMineRock(out _))
                    {
                        SeekingForJade.VFX.RockVFXManager.SpawnSmashImpactVFX(mine.transform.position + Vector3.up * 0.8f, Vector3.up);
                    }
                }
            }
        }

        [ServerRpc]
        private void RequestMineRockPositionServerRpc(Vector3 position)
        {
            MiningPile[] piles = Object.FindObjectsByType<MiningPile>(FindObjectsInactive.Include);
            foreach (var mine in piles)
            {
                if (Vector3.Distance(mine.transform.position, position) < 2.5f && mine.IsReady)
                {
                    if (mine.TryMineRock(out _))
                    {
                        SeekingForJade.VFX.RockVFXManager.SpawnSmashImpactVFX(mine.transform.position + Vector3.up * 0.8f, Vector3.up);
                    }
                    break;
                }
            }
        }
    }
}
