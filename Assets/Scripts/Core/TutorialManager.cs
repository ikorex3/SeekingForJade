using System;
using SeekingForJade.Economy;
using SeekingForJade.Environment;
using SeekingForJade.Player;
using SeekingForJade.UI;
using SeekingForJade.Workstations;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace SeekingForJade.Core
{
    public enum TutorialStep
    {
        None = 0,
        MineStarterBoulder = 1,
        InspectWithFlashlight = 2,
        SliceOnCuttingSaw = 3,
        PolishAtBuffingWheel = 4,
        SellOnAppraisalScale = 5,
        BrowseTraderStall = 6,
        VisitUpgradeBench = 7,
        VisitCuriositiesStall = 8,
        CheckQuestBoard = 9,
        Completed = 10
    }

    /// <summary>
    /// Client-local guided onboarding manager with a procedural 3D golden waypoint arrow,
    /// directional HUD guidance, and zero-GC step tracking.
    /// Works both in standalone Main Menu Tutorial Mode and optionally during New Game workshops.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        public const int TotalSteps = 9;
        private const string CompletedPrefKey = "SFJ_TutorialCompleted";

        public static TutorialManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public static bool HasCompletedBefore => PlayerPrefs.GetInt(CompletedPrefKey, 0) == 1;

        public bool IsActive => currentStep >= TutorialStep.MineStarterBoulder && currentStep <= TutorialStep.CheckQuestBoard;
        public bool IsStandaloneTutorialMode { get; private set; }
        public TutorialStep CurrentStep => currentStep;

        private TutorialStep currentStep = TutorialStep.None;

        // Step sub-flags
        private bool torchTurnedOnDuringStep;
        private bool torchCycledDuringStep;
        private bool visitedTraderFocus;
        private bool visitedUpgradeFocus;
        private bool visitedCuriositiesFocus;
        private bool visitedQuestBoard;

        // Target tracking & 3D waypoint arrow
        private Transform currentTarget;
        private Vector3 currentTargetOffset = new Vector3(0f, 2.6f, 0f);
        private GameObject arrowRoot;
        private Transform arrowMeshTransform;
        private Material arrowMaterial;

        // Throttled zero-GC checks
        private Camera cachedLocalCamera;
        private float statePollTimer;
        private float navUpdateTimer;
        private int lastNavDistMeters = -1;
        private int lastNavDirBucket = -1;
        private string cachedNavText = "";

        // Audio
        private AudioSource sfxSource;
        private AudioClip stepChimeClip;
        private AudioClip completeFanfareClip;

        public static TutorialManager EnsureExists()
        {
            if (Instance != null) return Instance;

            TutorialManager existing = FindAnyObjectByType<TutorialManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("TutorialManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<TutorialManager>();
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
            DontDestroyOnLoad(gameObject);
            SetupAudio();
            BuildWaypointArrow();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (arrowMaterial != null)
            {
                Destroy(arrowMaterial);
            }
        }

        public void StartTutorial(bool standaloneMode)
        {
            IsStandaloneTutorialMode = standaloneMode;
            ResetSubFlags();
            SetStep(TutorialStep.MineStarterBoulder);

            GameHUD hud = GameHUD.EnsureExists();
            hud.ShowDialogue(
                "Master Chen · Jade Merchant",
                standaloneMode
                    ? "Welcome to Jade Valley! Follow the golden guide step by step to learn foraging, cutting, polishing, and trading."
                    : "Welcome to your new workshop! Follow the golden guide to learn the ropes, or press [F1] anytime to skip.",
                6.5f
            );
        }

        public void SkipTutorial()
        {
            if (!IsActive) return;

            currentStep = TutorialStep.None;
            SetArrowVisible(false);
            GameHUD.Instance?.SetTutorialCard(false, "", "", "", "");

            if (IsStandaloneTutorialMode && GameMenuController.Instance != null)
            {
                GameMenuController.Instance.ShowTutorialCompleteScreen(wasSkipped: true);
            }
            else
            {
                GameHUD.Instance?.ShowToast("Tutorial skipped. You can replay it anytime from the Pause Menu.", true, 3.5f);
            }
        }

        public void StopAndReset()
        {
            currentStep = TutorialStep.None;
            IsStandaloneTutorialMode = false;
            ResetSubFlags();
            SetArrowVisible(false);
            GameHUD.Instance?.SetTutorialCard(false, "", "", "", "");
        }

        private void ResetSubFlags()
        {
            torchTurnedOnDuringStep = false;
            torchCycledDuringStep = false;
            visitedTraderFocus = false;
            visitedUpgradeFocus = false;
            visitedCuriositiesFocus = false;
            visitedQuestBoard = false;
            lastNavDistMeters = -1;
            lastNavDirBucket = -1;
            cachedNavText = "";
        }

        // =========================================================================
        // PUBLIC GAMEPLAY HOOKS
        // =========================================================================

        public void NotifyBoulderMined()
        {
            if (currentStep == TutorialStep.MineStarterBoulder)
            {
                AdvanceTo(TutorialStep.InspectWithFlashlight);
            }
        }

        public void NotifyFlashlightToggled(bool isOn)
        {
            if (currentStep != TutorialStep.InspectWithFlashlight) return;
            if (isOn)
            {
                torchTurnedOnDuringStep = true;
                CheckFlashlightStepCompletion();
            }
        }

        public void NotifyFlashlightSpectrumCycled()
        {
            if (currentStep != TutorialStep.InspectWithFlashlight) return;
            torchCycledDuringStep = true;
            CheckFlashlightStepCompletion();
        }

        private void CheckFlashlightStepCompletion()
        {
            if (torchTurnedOnDuringStep && torchCycledDuringStep)
            {
                AdvanceTo(TutorialStep.SliceOnCuttingSaw);
            }
            else
            {
                RefreshHudForCurrentStep();
            }
        }

        public void NotifyRockSliced()
        {
            if (currentStep == TutorialStep.SliceOnCuttingSaw)
            {
                if (WorkshopUpgradeStation.HasBuffingWheel)
                {
                    AdvanceTo(TutorialStep.PolishAtBuffingWheel);
                }
                else
                {
                    AdvanceTo(TutorialStep.SellOnAppraisalScale);
                }
            }
        }

        public void NotifyRockPolished()
        {
            if (currentStep == TutorialStep.PolishAtBuffingWheel)
            {
                AdvanceTo(TutorialStep.SellOnAppraisalScale);
            }
        }

        public void NotifyJadeSold()
        {
            if (currentStep == TutorialStep.SellOnAppraisalScale)
            {
                AdvanceTo(TutorialStep.BrowseTraderStall);
            }
        }

        public void NotifyTraderRockBought()
        {
            if (currentStep == TutorialStep.BrowseTraderStall)
            {
                AdvanceTo(TutorialStep.VisitUpgradeBench);
            }
        }

        // =========================================================================
        // UPDATE LOOP (ZERO-GC)
        // =========================================================================

        private void Update()
        {
            if (!IsActive) return;

            // Quick skip with [F1] while actively playing
            if (!GameMenuController.IsGameplayBlocked)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.f1Key.wasPressedThisFrame)
                {
                    SkipTutorial();
                    return;
                }
            }

            UpdateArrowTransform();

            statePollTimer += Time.unscaledDeltaTime;
            if (statePollTimer >= 0.18f)
            {
                statePollTimer = 0f;
                PollContextualStepProgress();
            }

            navUpdateTimer += Time.unscaledDeltaTime;
            if (navUpdateTimer >= 0.15f)
            {
                navUpdateTimer = 0f;
                UpdateDirectionalHint();
            }
        }

        private void PollContextualStepProgress()
        {
            // Re-acquire target if scene object spawned after step started
            if (currentTarget == null && currentStep != TutorialStep.InspectWithFlashlight)
            {
                ResolveTargetForStep(currentStep);
            }

            ShopCameraController shopCam = ShopCameraController.LocalInstance;
            ShopFocusMode shopMode = shopCam != null ? shopCam.Mode : ShopFocusMode.None;
            MenuState menuState = GameMenuController.Instance != null ? GameMenuController.Instance.CurrentState : MenuState.InGame;

            switch (currentStep)
            {
                case TutorialStep.BrowseTraderStall:
                    if (shopMode == ShopFocusMode.TraderStall)
                    {
                        visitedTraderFocus = true;
                    }
                    else if (visitedTraderFocus && shopMode == ShopFocusMode.None)
                    {
                        AdvanceTo(TutorialStep.VisitUpgradeBench);
                    }
                    break;

                case TutorialStep.VisitUpgradeBench:
                    if (shopMode == ShopFocusMode.UpgradeBench)
                    {
                        visitedUpgradeFocus = true;
                    }
                    else if (visitedUpgradeFocus && shopMode == ShopFocusMode.None)
                    {
                        AdvanceTo(TutorialStep.VisitCuriositiesStall);
                    }
                    break;

                case TutorialStep.VisitCuriositiesStall:
                    if (shopMode == ShopFocusMode.CuriositiesStall)
                    {
                        visitedCuriositiesFocus = true;
                    }
                    else if (visitedCuriositiesFocus && shopMode == ShopFocusMode.None)
                    {
                        AdvanceTo(TutorialStep.CheckQuestBoard);
                    }
                    break;

                case TutorialStep.CheckQuestBoard:
                    if (menuState == MenuState.QuestBoard || menuState == MenuState.QuestJournal)
                    {
                        visitedQuestBoard = true;
                    }
                    else if (visitedQuestBoard && menuState == MenuState.InGame)
                    {
                        CompleteTutorial();
                    }
                    break;
            }
        }

        private void AdvanceTo(TutorialStep nextStep)
        {
            PlayClip(stepChimeClip, 0.55f);
            SetStep(nextStep);
        }

        private void CompleteTutorial()
        {
            currentStep = TutorialStep.Completed;
            PlayerPrefs.SetInt(CompletedPrefKey, 1);
            PlayerPrefs.Save();

            SetArrowVisible(false);
            PlayClip(completeFanfareClip, 0.65f);

            GameHUD hud = GameHUD.EnsureExists();
            hud.SetTutorialCard(false, "", "", "", "");

            if (IsStandaloneTutorialMode && GameMenuController.Instance != null)
            {
                GameMenuController.Instance.ShowTutorialCompleteScreen();
            }
            else
            {
                hud.ShowToast("Tutorial Complete! You're ready to master Jade Valley.", true, 5.0f);
                hud.ShowDialogue(
                    "Master Chen · Jade Merchant",
                    "Splendid work, apprentice! You know the entire bazaar loop. Follow your Guild Promotion Exams [J] to unlock new valley biomes!",
                    8.0f
                );
            }
        }

        private void SetStep(TutorialStep step)
        {
            currentStep = step;
            lastNavDistMeters = -1;
            lastNavDirBucket = -1;
            cachedNavText = "";

            if (step == TutorialStep.InspectWithFlashlight)
            {
                torchTurnedOnDuringStep = false;
                torchCycledDuringStep = false;
            }
            else if (step == TutorialStep.BrowseTraderStall)
            {
                visitedTraderFocus = false;
            }
            else if (step == TutorialStep.VisitUpgradeBench)
            {
                visitedUpgradeFocus = false;
            }
            else if (step == TutorialStep.VisitCuriositiesStall)
            {
                visitedCuriositiesFocus = false;
            }
            else if (step == TutorialStep.CheckQuestBoard)
            {
                visitedQuestBoard = false;
            }

            ResolveTargetForStep(step);
            RefreshHudForCurrentStep();
            UpdateDirectionalHint();
        }

        private void ResolveTargetForStep(TutorialStep step)
        {
            currentTarget = null;
            currentTargetOffset = new Vector3(0f, 2.5f, 0f);

            switch (step)
            {
                case TutorialStep.MineStarterBoulder:
                {
                    MiningPile[] piles = FindObjectsByType<MiningPile>(FindObjectsSortMode.None);
                    MiningPile best = null;
                    float bestDist = float.MaxValue;
                    Vector3 refPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
                    for (int i = 0; i < piles.Length; i++)
                    {
                        MiningPile p = piles[i];
                        if (p == null || p.ZoneId != ValleyZoneId.StarterCourtyard) continue;
                        float d = (p.transform.position - refPos).sqrMagnitude;
                        if (d < bestDist)
                        {
                            bestDist = d;
                            best = p;
                        }
                    }
                    if (best != null)
                    {
                        currentTarget = best.transform;
                        currentTargetOffset = new Vector3(0f, 2.3f, 0f);
                    }
                    break;
                }

                case TutorialStep.InspectWithFlashlight:
                    currentTarget = null;
                    break;

                case TutorialStep.SliceOnCuttingSaw:
                {
                    CuttingSawStation saw = FindAnyObjectByType<CuttingSawStation>();
                    if (saw != null)
                    {
                        currentTarget = saw.transform;
                        currentTargetOffset = new Vector3(0f, 4.45f, 0f);
                    }
                    break;
                }

                case TutorialStep.PolishAtBuffingWheel:
                {
                    BuffingWheelStation buff = FindAnyObjectByType<BuffingWheelStation>();
                    if (buff != null)
                    {
                        currentTarget = buff.transform;
                        currentTargetOffset = new Vector3(0f, 2.4f, 0f);
                    }
                    break;
                }

                case TutorialStep.SellOnAppraisalScale:
                {
                    GameObject appraisalObj = GameObject.Find("AppraisalSideCounter");
                    if (appraisalObj != null)
                    {
                        currentTarget = appraisalObj.transform;
                        currentTargetOffset = new Vector3(0f, 2.3f, 0f);
                    }
                    else
                    {
                        JadeTraderNPC trader = FindAnyObjectByType<JadeTraderNPC>();
                        if (trader != null)
                        {
                            currentTarget = trader.transform;
                            currentTargetOffset = new Vector3(0f, 3.0f, 0f);
                        }
                    }
                    break;
                }

                case TutorialStep.BrowseTraderStall:
                {
                    JadeTraderNPC trader = FindAnyObjectByType<JadeTraderNPC>();
                    if (trader != null)
                    {
                        currentTarget = trader.transform;
                        currentTargetOffset = new Vector3(0f, 4.2f, 0f);
                    }
                    break;
                }

                case TutorialStep.VisitUpgradeBench:
                {
                    WorkshopUpgradeStation bench = WorkshopUpgradeStation.Instance != null
                        ? WorkshopUpgradeStation.Instance
                        : FindAnyObjectByType<WorkshopUpgradeStation>();
                    if (bench != null)
                    {
                        currentTarget = bench.transform;
                        currentTargetOffset = new Vector3(0f, 3.85f, 0f);
                    }
                    break;
                }

                case TutorialStep.VisitCuriositiesStall:
                {
                    CuriositiesShop shop = CuriositiesShop.Instance != null
                        ? CuriositiesShop.Instance
                        : FindAnyObjectByType<CuriositiesShop>();
                    if (shop != null)
                    {
                        currentTarget = shop.transform;
                        currentTargetOffset = new Vector3(0f, 4.35f, 0f);
                    }
                    break;
                }

                case TutorialStep.CheckQuestBoard:
                {
                    QuestManager qm = QuestManager.Instance != null
                        ? QuestManager.Instance
                        : FindAnyObjectByType<QuestManager>();
                    if (qm != null)
                    {
                        currentTarget = qm.transform;
                        currentTargetOffset = new Vector3(0f, 3.5f, 0f);
                    }
                    break;
                }
            }

            SetArrowVisible(currentTarget != null);
        }

        private void RefreshHudForCurrentStep()
        {
            if (!IsActive) return;

            int stepNum = (int)currentStep;
            string badge = $"GUIDE {stepNum}/{TotalSteps}";
            string title;
            string body;

            switch (currentStep)
            {
                case TutorialStep.MineStarterBoulder:
                    title = "FORAGE A FREE BOULDER";
                    body = "Follow the golden arrow to a Starter Quarry outcrop and press [E] to mine a free raw boulder.";
                    break;

                case TutorialStep.InspectWithFlashlight:
                    title = "INSPECT WITH GEM TORCH";
                    string fCheck = torchTurnedOnDuringStep ? "[Done]" : "[F]";
                    string tCheck = torchCycledDuringStep ? "[Done]" : "[T]";
                    body = $"Press {fCheck} to toggle your flashlight, then press {tCheck} to cycle spectrums (Warm / Cool / UV) and inspect the stone's glow.";
                    cachedNavText = "Hold or aim at your boulder · No walking needed";
                    break;

                case TutorialStep.SliceOnCuttingSaw:
                    title = "SLICE ON THE CUTTING SAW";
                    body = "Carry your boulder to the Cutting Saw. Press [E] to clamp it and [E] again to slice cleanly (100% value — throwing with [L-Click] loses 60%!).";
                    break;

                case TutorialStep.PolishAtBuffingWheel:
                    title = "POLISH YOUR EXPOSED JADE";
                    body = "Pick up a cut half and mount it on the Buffing Wheel [E]. Hold [E] to polish (+35% value). Nearby stations grind windows, drill cores & carve jewelry.";
                    break;

                case TutorialStep.SellOnAppraisalScale:
                    title = "APPRAISE & SELL ON THE SCALE";
                    body = "Carry your jade to the Appraisal Scale beside Master Chen. Press [E] to place it on the mat, then [E] empty-handed to sell.";
                    break;

                case TutorialStep.BrowseTraderStall:
                    title = "BROWSE MASTER CHEN'S STALL";
                    body = "Press [E] on any boulder on Master Chen's counter to inspect up close. Use [A]/[D] to browse, [F]/[T] torch, [H] haggle, [B] buy, or [Q] to continue.";
                    break;

                case TutorialStep.VisitUpgradeBench:
                    title = "WORKSHOP UPGRADES & CHARMS";
                    body = "Press [E] at the Upgrade Bench to browse tools & charms: UV 365nm Pro Torch, Laser Wire Saw (115% cut value), Hydraulic Clamps & appraisal charms. Press [Q] when done.";
                    break;

                case TutorialStep.VisitCuriositiesStall:
                    title = "CURIOSITIES & CO-OP GEAR";
                    body = "Press [E] at the Curiosities Stall to check fun gear: 5-Boulder Handcart, Size Elixirs [X], 85m Megaphone [N], Fireworks [K] & Artisan Costumes [U]. Press [Q] when done.";
                    break;

                case TutorialStep.CheckQuestBoard:
                    title = "GUILD EXAMS & CONTRACTS";
                    body = "Open the Guild Quest Board [E] (or press [J]). Finish Promotion Exams to raise your Rank & unlock 3 new valley biomes, and accept Contracts for bonus payouts!";
                    break;

                default:
                    return;
            }

            GameHUD.EnsureExists().SetTutorialCard(true, badge, title, body, cachedNavText);
        }

        private Camera ResolveLocalCamera()
        {
            if (cachedLocalCamera != null && cachedLocalCamera.isActiveAndEnabled)
            {
                return cachedLocalCamera;
            }

            if (ShopCameraController.LocalInstance != null)
            {
                Camera playerCam = ShopCameraController.LocalInstance.GetComponentInChildren<Camera>(false);
                if (playerCam != null && playerCam.isActiveAndEnabled)
                {
                    cachedLocalCamera = playerCam;
                    return cachedLocalCamera;
                }
            }

            if (Camera.main != null && Camera.main.isActiveAndEnabled)
            {
                cachedLocalCamera = Camera.main;
                return cachedLocalCamera;
            }

            Camera[] all = Camera.allCameras;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].isActiveAndEnabled && all[i].targetTexture == null)
                {
                    cachedLocalCamera = all[i];
                    return cachedLocalCamera;
                }
            }

            return null;
        }

        private void UpdateDirectionalHint()
        {
            if (!IsActive || currentTarget == null) return;

            Camera cam = ResolveLocalCamera();
            if (cam == null) return;

            Vector3 toTarget = currentTarget.position - cam.transform.position;
            Vector3 flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
            float dist = flatToTarget.magnitude;
            int distMeters = Mathf.RoundToInt(dist);

            int dirBucket;
            string dirLabel;
            if (dist < 2.8f)
            {
                dirBucket = 0;
                dirLabel = "● Right in front of you";
            }
            else
            {
                Vector3 camFwd = cam.transform.forward;
                camFwd.y = 0f;
                if (camFwd.sqrMagnitude < 0.0001f) camFwd = Vector3.forward;
                camFwd.Normalize();

                Vector3 dirNorm = flatToTarget / dist;
                float signedAngle = Vector3.SignedAngle(camFwd, dirNorm, Vector3.up);

                if (Mathf.Abs(signedAngle) <= 28f)
                {
                    dirBucket = 1;
                    dirLabel = "↑ Straight ahead";
                }
                else if (signedAngle > 28f && signedAngle <= 125f)
                {
                    dirBucket = 2;
                    dirLabel = "→ Turn right";
                }
                else if (signedAngle < -28f && signedAngle >= -125f)
                {
                    dirBucket = 3;
                    dirLabel = "← Turn left";
                }
                else
                {
                    dirBucket = 4;
                    dirLabel = "↓ Behind you";
                }
            }

            if (distMeters != lastNavDistMeters || dirBucket != lastNavDirBucket)
            {
                lastNavDistMeters = distMeters;
                lastNavDirBucket = dirBucket;
                cachedNavText = dirBucket == 0 ? dirLabel : $"{dirLabel} · {distMeters}m";
                GameHUD.Instance?.UpdateTutorialNav(cachedNavText);
            }
        }

        // =========================================================================
        // PROCEDURAL 3D GOLDEN WAYPOINT ARROW (URP)
        // =========================================================================

        private void BuildWaypointArrow()
        {
            arrowRoot = new GameObject("TutorialWaypointArrow");
            arrowRoot.transform.SetParent(transform, false);

            GameObject meshHolder = new GameObject("ArrowMesh");
            meshHolder.transform.SetParent(arrowRoot.transform, false);
            arrowMeshTransform = meshHolder.transform;

            MeshFilter mf = meshHolder.AddComponent<MeshFilter>();
            mf.sharedMesh = CreateLowPolyArrowMesh();

            MeshRenderer mr = meshHolder.AddComponent<MeshRenderer>();
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) urpLit = Shader.Find("Standard");

            arrowMaterial = new Material(urpLit);
            arrowMaterial.name = "M_TutorialWaypointArrow";
            arrowMaterial.color = new Color(0.80f, 0.64f, 0.22f, 1f);
            if (arrowMaterial.HasProperty("_BaseColor"))
            {
                arrowMaterial.SetColor("_BaseColor", new Color(0.80f, 0.64f, 0.22f, 1f));
            }
            if (arrowMaterial.HasProperty("_Smoothness"))
            {
                arrowMaterial.SetFloat("_Smoothness", 0.55f);
            }
            if (arrowMaterial.HasProperty("_EmissionColor"))
            {
                arrowMaterial.EnableKeyword("_EMISSION");
                arrowMaterial.SetColor("_EmissionColor", new Color(0.60f, 0.45f, 0.12f, 1f));
            }

            mr.sharedMaterial = arrowMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            arrowRoot.SetActive(false);
        }

        private void SetArrowVisible(bool visible)
        {
            if (arrowRoot != null && arrowRoot.activeSelf != visible)
            {
                arrowRoot.SetActive(visible);
            }
        }

        private void UpdateArrowTransform()
        {
            if (arrowRoot == null || !arrowRoot.activeSelf || currentTarget == null) return;

            // Hide world arrow while in close-up shop focus or blocking menu
            bool hideForFocus = ShopCameraController.IsInShopFocus || GameMenuController.IsGameplayBlocked;
            if (arrowMeshTransform != null && arrowMeshTransform.gameObject.activeSelf == hideForFocus)
            {
                arrowMeshTransform.gameObject.SetActive(!hideForFocus);
            }

            if (hideForFocus) return;

            float bob = Mathf.Sin(Time.time * 3.4f) * 0.22f;
            arrowRoot.transform.position = currentTarget.position + currentTargetOffset + new Vector3(0f, bob, 0f);
            arrowMeshTransform.Rotate(0f, 75f * Time.deltaTime, 0f, Space.Self);
        }

        /// <summary>
        /// Builds a crisp flat-shaded downward-pointing 3D arrow (octagonal shaft + inverted pyramid tip).
        /// </summary>
        private static Mesh CreateLowPolyArrowMesh()
        {
            Mesh mesh = new Mesh { name = "TutorialArrowMesh" };

            // 4-sided faceted downward arrow: tip at (0, -0.55, 0), head base at y=0.05, shaft top at y=0.65
            Vector3 tip = new Vector3(0f, -0.55f, 0f);
            float hr = 0.34f; // arrowhead half-width
            float sr = 0.14f; // shaft half-width
            float hy = 0.05f;
            float sy = 0.65f;

            Vector3[] headRing =
            {
                new Vector3(0f, hy, hr),
                new Vector3(hr, hy, 0f),
                new Vector3(0f, hy, -hr),
                new Vector3(-hr, hy, 0f)
            };

            Vector3[] shaftBot =
            {
                new Vector3(0f, hy, sr),
                new Vector3(sr, hy, 0f),
                new Vector3(0f, hy, -sr),
                new Vector3(-sr, hy, 0f)
            };

            Vector3[] shaftTop =
            {
                new Vector3(0f, sy, sr),
                new Vector3(sr, sy, 0f),
                new Vector3(0f, sy, -sr),
                new Vector3(-sr, sy, 0f)
            };

            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();

            void AddTri(Vector3 a, Vector3 b, Vector3 c)
            {
                int i = verts.Count;
                verts.Add(a);
                verts.Add(b);
                verts.Add(c);
                tris.Add(i);
                tris.Add(i + 1);
                tris.Add(i + 2);
            }

            void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                AddTri(a, b, c);
                AddTri(a, c, d);
            }

            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                // Downward pyramid cone faces
                AddTri(headRing[i], headRing[next], tip);
                // Top collar of arrowhead
                AddQuad(headRing[i], shaftBot[i], shaftBot[next], headRing[next]);
                // Shaft sides
                AddQuad(shaftBot[i], shaftTop[i], shaftTop[next], shaftBot[next]);
            }

            // Shaft top cap
            AddTri(shaftTop[0], shaftTop[1], shaftTop[2]);
            AddTri(shaftTop[0], shaftTop[2], shaftTop[3]);

            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // =========================================================================
        // SYNTHESIZED CHIME AUDIO
        // =========================================================================

        private void SetupAudio()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.spatialBlend = 0f;
            sfxSource.playOnAwake = false;

            stepChimeClip = CreateChimeClip(new[] { 587.33f, 880f }, 0.28f); // D5 -> A5
            completeFanfareClip = CreateChimeClip(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.55f); // C5-E5-G5-C6
        }

        private void PlayClip(AudioClip clip, float volume)
        {
            if (sfxSource == null || clip == null) return;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(GameSettingsManager.SfxVolume) * volume);
        }

        private static AudioClip CreateChimeClip(float[] freqs, float duration)
        {
            const int sampleRate = 22050;
            int totalSamples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[totalSamples];
            float noteDur = duration / freqs.Length;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                int noteIdx = Mathf.Min(freqs.Length - 1, Mathf.FloorToInt(t / noteDur));
                float localT = t - noteIdx * noteDur;
                float env = Mathf.Exp(-localT * 9f) * Mathf.Clamp01(localT / 0.008f);
                float f = freqs[noteIdx];
                data[i] = (Mathf.Sin(2f * Mathf.PI * f * t) * 0.65f + Mathf.Sin(4f * Mathf.PI * f * t) * 0.22f) * env * 0.45f;
            }

            AudioClip clip = AudioClip.Create("TutorialChime", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
