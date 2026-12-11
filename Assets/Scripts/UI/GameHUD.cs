using System.Text;
using SeekingForJade.Jade;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SeekingForJade.UI
{
    /// <summary>
    /// Cozy, high-contrast uGUI + TextMeshPro HUD for SeekingForJade.
    /// Replaces legacy OnGUI overlays with zero per-frame allocations and responsive scaling.
    /// Anchored to the Master Chen emerald-and-gold bazaar palette.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public static GameHUD Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        // Cozy Jade Bazaar Color Palette
        private static readonly Color PanelBgColor = new Color(0.086f, 0.133f, 0.110f, 0.90f);      // #16221C @ 90%
        private static readonly Color PanelBgDeepColor = new Color(0.063f, 0.098f, 0.082f, 0.94f);  // #101915 @ 94%
        private static readonly Color GoldBorderColor = new Color(0.820f, 0.675f, 0.275f, 0.95f);   // #D1AC46
        private static readonly Color JadeAccentColor = new Color(0.320f, 0.850f, 0.560f, 1.00f);   // #52D98F
        private static readonly Color CreamTextColor = new Color(0.984f, 0.941f, 0.851f, 1.00f);    // #FBF0D9
        private static readonly Color MutedTextColor = new Color(0.760f, 0.780f, 0.730f, 1.00f);    // #C2C7BA
        private static readonly Color WarningRedColor = new Color(0.960f, 0.420f, 0.280f, 1.00f);   // #F56B47
        private static readonly Color PositiveGreenColor = new Color(0.430f, 0.920f, 0.510f, 1.00f);// #6EEB82

        [Header("Optional Pre-Built Assets")]
        [SerializeField] private Sprite roundedPanelSprite;

        private Canvas hudCanvas;
        private Canvas staticHudCanvas;

        // Crosshair
        private UnityEngine.UI.Image crosshairDot;
        private UnityEngine.UI.Image crosshairRing;

        // Interaction Prompt
        private GameObject promptRoot;
        private CanvasGroup promptGroup;
        private TextMeshProUGUI promptText;
        private string lastPromptRaw = "";

        // Master Chen Dialogue Box
        private GameObject dialogueRoot;
        private RectTransform dialogueRt;
        private CanvasGroup dialogueGroup;
        private TextMeshProUGUI dialogueSpeakerText;
        private TextMeshProUGUI dialogueBodyText;
        private string dialogueFullText = "";
        private float dialogueRevealChars = 0f;
        private float dialogueTimer = 0f;
        private const float TypewriterCharsPerSecond = 58f;

        // Torch Inspection Card
        private GameObject torchRoot;
        private CanvasGroup torchGroup;
        private UnityEngine.UI.Image torchModeBadgeBg;
        private TextMeshProUGUI torchModeBadgeText;
        private TextMeshProUGUI torchTitleText;
        private GameObject torchTapeWarningRoot;
        private GameObject torchDataRoot;
        private UnityEngine.UI.Image torchWaterFill;
        private TextMeshProUGUI torchWaterText;
        private UnityEngine.UI.Image torchHueSwatch;
        private TextMeshProUGUI torchHueText;
        private TextMeshProUGUI torchDetailLine1;
        private TextMeshProUGUI torchDetailLine2;
        private float torchHideTimer = 0f;

        // Wallet & Transaction Toast
        private bool isHudVisible = true;
        private GameObject sessionBadgeRoot;
        private TextMeshProUGUI sessionBadgeText;
        private GameObject voiceStatusRoot;
        private UnityEngine.UI.Image voiceStatusBorder;
        private TextMeshProUGUI voiceStatusText;
        private GameObject walletRoot;
        private TextMeshProUGUI walletAmountText;
        private GameObject rankBadgeRoot;
        private UnityEngine.UI.Image rankBadgeBorder;
        private TextMeshProUGUI rankTitleText;
        private TextMeshProUGUI rankProgressText;
        private UnityEngine.UI.Image rankProgressFill;
        private GameObject timeBadgeRoot;
        private UnityEngine.UI.Image timeBadgeBorder;
        private TextMeshProUGUI timeBadgeText;
        private GameObject quotaBadgeRoot;
        private UnityEngine.UI.Image quotaBadgeBorder;
        private TextMeshProUGUI quotaBadgeText;
        private GameObject toastRoot;
        private CanvasGroup toastGroup;
        private TextMeshProUGUI toastText;
        private float toastTimer = 0f;

        // Lapidary Mini-Game Gauge Panel
        private GameObject miniGameRoot;
        private CanvasGroup miniGameGroup;
        private TextMeshProUGUI miniGameTitleText;
        private TextMeshProUGUI miniGameStatusText;
        private UnityEngine.UI.Image miniGameProgressFill;
        private RectTransform miniGameSweetZoneRt;
        private RectTransform miniGameMarkerRt;
        private TextMeshProUGUI miniGameHintText;
        private float miniGameHideTimer = 0f;

        // VIP Auction Live Ticker Banner
        private GameObject auctionBannerRoot;
        private UnityEngine.UI.Image auctionBannerBorder;
        private TextMeshProUGUI auctionHeaderText;
        private TextMeshProUGUI auctionTimerText;
        private TextMeshProUGUI auctionDetailsText;

        // Live Valley World Event / Motherlode Banner
        private GameObject worldEventBannerRoot;
        private RectTransform worldEventBannerRt;
        private UnityEngine.UI.Image worldEventBannerBorder;
        private TextMeshProUGUI worldEventHeaderText;
        private TextMeshProUGUI worldEventTimerText;
        private TextMeshProUGUI worldEventDetailsText;

        // Guided Tutorial Card
        private GameObject tutorialCardRoot;
        private RectTransform tutorialCardRt;
        private TextMeshProUGUI tutorialBadgeText;
        private TextMeshProUGUI tutorialTitleText;
        private TextMeshProUGUI tutorialBodyText;
        private TextMeshProUGUI tutorialNavText;

        // Expressive Emote Wheel Bar ([G])
        private GameObject emoteWheelRoot;

        // Shop Focus Bar
        private GameObject shopFocusRoot;
        private TextMeshProUGUI shopFocusTitleText;
        private TextMeshProUGUI shopFocusSubText;
        private TextMeshProUGUI shopFocusHintText;

        // Compact Co-op Quest & Collector Order Tracker ([J])
        private GameObject questTrackerRoot;
        private TextMeshProUGUI questExamHeaderText;
        private TextMeshProUGUI questExamBodyText;
        private TextMeshProUGUI questOrderHeaderText;
        private TextMeshProUGUI questOrderBodyText;

        // Compact Bazaar Toys & Costumes Strip ([X] / [N] / [K] / [U])
        private GameObject toysStatusRoot;
        private TextMeshProUGUI toysStatusText;

        public bool IsDialogueTyping => dialogueRoot != null && dialogueRoot.activeSelf && dialogueRevealChars < dialogueFullText.Length;

        public static GameHUD EnsureExists()
        {
            if (Instance != null)
            {
                Instance.InitializeIfNeeded();
                return Instance;
            }

            GameHUD existing = Object.FindAnyObjectByType<GameHUD>();
            if (existing != null)
            {
                Instance = existing;
                existing.InitializeIfNeeded();
                return existing;
            }

            GameObject go = new GameObject("GameHUD");
            Instance = go.AddComponent<GameHUD>();
            Instance.InitializeIfNeeded();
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
            InitializeIfNeeded();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeIfNeeded()
        {
            if (hudCanvas != null && staticHudCanvas != null) return;

            if (roundedPanelSprite == null)
            {
                roundedPanelSprite = CreateRuntimeRoundedSprite();
            }

            BuildCanvasHierarchy();
            if (hudCanvas != null) hudCanvas.enabled = isHudVisible;
            if (staticHudCanvas != null) staticHudCanvas.enabled = isHudVisible;
        }

        public void SetHudVisible(bool visible)
        {
            isHudVisible = visible;
            InitializeIfNeeded();

            if (hudCanvas != null) hudCanvas.enabled = visible;
            if (staticHudCanvas != null) staticHudCanvas.enabled = visible;

            if (!visible)
            {
                SetPrompt("");
                HideMiniGame();
                SetTorchInspection(null, 0, false);
                dialogueTimer = 0f;
                toastTimer = 0f;
                if (dialogueRoot != null) dialogueRoot.SetActive(false);
                if (torchRoot != null) torchRoot.SetActive(false);
                if (toastRoot != null) toastRoot.SetActive(false);
                if (miniGameRoot != null) miniGameRoot.SetActive(false);
                if (auctionBannerRoot != null) auctionBannerRoot.SetActive(false);
                if (worldEventBannerRoot != null) worldEventBannerRoot.SetActive(false);
                if (emoteWheelRoot != null) emoteWheelRoot.SetActive(false);
                if (shopFocusRoot != null) shopFocusRoot.SetActive(false);
                if (toysStatusRoot != null) toysStatusRoot.SetActive(false);
            }
        }

        public void SetSessionBadge(string text)
        {
            InitializeIfNeeded();
            if (sessionBadgeRoot == null || sessionBadgeText == null) return;

            bool show = !string.IsNullOrEmpty(text);
            sessionBadgeRoot.SetActive(show);
            if (show)
            {
                sessionBadgeText.text = FormatKeyBadges(text);
            }
        }

        public void SetVoiceStatus(string label, Color accentColor, bool visible = true)
        {
            InitializeIfNeeded();
            if (voiceStatusRoot == null || voiceStatusText == null) return;

            bool show = visible && !string.IsNullOrEmpty(label);
            voiceStatusRoot.SetActive(show);
            if (show)
            {
                voiceStatusText.text = FormatKeyBadges(label);
                voiceStatusText.color = accentColor;
                if (voiceStatusBorder != null)
                {
                    voiceStatusBorder.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.78f);
                }
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame)
            {
                LogDiagnosticSnapshot("F9");
            }

            float dt = Time.deltaTime;

            // Smooth Dialogue Typewriter & Auto-Fade
            if (dialogueTimer > 0f)
            {
                dialogueTimer -= dt;
                if (dialogueRevealChars < dialogueFullText.Length)
                {
                    dialogueRevealChars = Mathf.Min(dialogueFullText.Length, dialogueRevealChars + dt * TypewriterCharsPerSecond);
                    dialogueBodyText.maxVisibleCharacters = dialogueRevealChars >= dialogueFullText.Length
                        ? int.MaxValue
                        : Mathf.FloorToInt(dialogueRevealChars);
                }
                else if (dialogueBodyText.maxVisibleCharacters != int.MaxValue)
                {
                    dialogueBodyText.maxVisibleCharacters = int.MaxValue;
                }

                float targetAlpha = dialogueTimer < 0.6f ? Mathf.Clamp01(dialogueTimer / 0.6f) : 1f;
                dialogueGroup.alpha = Mathf.MoveTowards(dialogueGroup.alpha, targetAlpha, dt * 6f);
            }
            else if (dialogueRoot != null && dialogueRoot.activeSelf)
            {
                dialogueGroup.alpha = Mathf.MoveTowards(dialogueGroup.alpha, 0f, dt * 5f);
                if (dialogueGroup.alpha <= 0.01f)
                {
                    dialogueRoot.SetActive(false);
                }
            }

            // Smooth Torch Panel Auto-Hide
            if (torchHideTimer > 0f)
            {
                torchHideTimer -= dt;
                torchGroup.alpha = Mathf.MoveTowards(torchGroup.alpha, 1f, dt * 8f);
            }
            else if (torchRoot != null && torchRoot.activeSelf)
            {
                torchGroup.alpha = Mathf.MoveTowards(torchGroup.alpha, 0f, dt * 7f);
                if (torchGroup.alpha <= 0.01f)
                {
                    torchRoot.SetActive(false);
                }
            }

            // Transaction Toast Fade
            if (toastTimer > 0f)
            {
                toastTimer -= dt;
                float targetAlpha = toastTimer < 0.5f ? Mathf.Clamp01(toastTimer / 0.5f) : 1f;
                toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, targetAlpha, dt * 8f);
            }
            else if (toastRoot != null && toastRoot.activeSelf)
            {
                toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, 0f, dt * 6f);
                if (toastGroup.alpha <= 0.01f)
                {
                    toastRoot.SetActive(false);
                }
            }

            // Lapidary Mini-Game Auto-Hide
            if (miniGameHideTimer > 0f)
            {
                miniGameHideTimer -= dt;
                miniGameGroup.alpha = Mathf.MoveTowards(miniGameGroup.alpha, 1f, dt * 10f);
            }
            else if (miniGameRoot != null && miniGameRoot.activeSelf)
            {
                miniGameGroup.alpha = Mathf.MoveTowards(miniGameGroup.alpha, 0f, dt * 8f);
                if (miniGameGroup.alpha <= 0.01f)
                {
                    miniGameRoot.SetActive(false);
                }
            }
        }

        public void SetPrompt(string rawPrompt)
        {
            if (promptRoot == null) return;

            bool hasPrompt = !string.IsNullOrEmpty(rawPrompt);
            if (crosshairRing != null)
            {
                crosshairRing.color = hasPrompt ? GoldBorderColor : new Color(0.08f, 0.12f, 0.10f, 0.75f);
                crosshairDot.color = hasPrompt ? JadeAccentColor : CreamTextColor;
            }

            if (!hasPrompt)
            {
                if (promptRoot.activeSelf)
                {
                    promptRoot.SetActive(false);
                    lastPromptRaw = "";
                }
                return;
            }

            if (!promptRoot.activeSelf)
            {
                promptRoot.SetActive(true);
                promptGroup.alpha = 1f;
            }

            if (rawPrompt != lastPromptRaw)
            {
                lastPromptRaw = rawPrompt;
                promptText.text = FormatKeyBadges(rawPrompt);
            }
        }

        public void ShowDialogue(string speaker, string message, float duration = 7.5f)
        {
            if (dialogueRoot == null) return;

            dialogueSpeakerText.text = speaker;
            dialogueFullText = message ?? "";
            dialogueBodyText.text = dialogueFullText;
            dialogueBodyText.ForceMeshUpdate();
            dialogueRevealChars = 0f;
            dialogueBodyText.maxVisibleCharacters = 0;
            dialogueTimer = duration;

            if (!dialogueRoot.activeSelf)
            {
                dialogueRoot.SetActive(true);
            }
        }

        public void CompleteDialogueInstant()
        {
            if (dialogueBodyText == null) return;
            dialogueRevealChars = dialogueFullText.Length;
            dialogueBodyText.maxVisibleCharacters = int.MaxValue;
        }

        public void LogDiagnosticSnapshot(string reason = "F9")
        {
            bool selfHealed = false;
            if (isHudVisible && staticHudCanvas != null && !staticHudCanvas.enabled)
            {
                staticHudCanvas.enabled = true;
                selfHealed = true;
            }
            if (isHudVisible && walletRoot != null && !walletRoot.activeSelf)
            {
                walletRoot.SetActive(true);
                selfHealed = true;
            }

            StringBuilder sb = new StringBuilder(512);
            sb.Append("[GameHUD-Diag] reason=").Append(reason);
            sb.Append(" selfHealed=").Append(selfHealed);
            sb.Append(" hudActive=").Append(gameObject.activeInHierarchy);
            sb.Append(" | dynCanvas=").Append(hudCanvas != null ? $"en={hudCanvas.enabled},scale={hudCanvas.scaleFactor:F2},rect={hudCanvas.pixelRect}" : "null");
            sb.Append(" | staticCanvas=").Append(staticHudCanvas != null ? $"en={staticHudCanvas.enabled},scale={staticHudCanvas.scaleFactor:F2},rect={staticHudCanvas.pixelRect}" : "null");

            RectTransform walletRt = walletRoot != null ? walletRoot.GetComponent<RectTransform>() : null;
            sb.Append(" | wallet=").Append(walletRoot != null ? $"act={walletRoot.activeInHierarchy},rect={(walletRt != null ? walletRt.rect.ToString() : "null")},txt='{(walletAmountText != null ? walletAmountText.text : "null")}'" : "null");
            sb.Append(" | prompt=").Append(promptRoot != null ? $"act={promptRoot.activeInHierarchy},a={(promptGroup != null ? promptGroup.alpha : -1f):F2},txt='{lastPromptRaw}'" : "null");
            sb.Append(" | dlg=").Append(dialogueRoot != null ? $"act={dialogueRoot.activeInHierarchy},a={(dialogueGroup != null ? dialogueGroup.alpha : -1f):F2},t={dialogueTimer:F2}" : "null");
            sb.Append(" | torch=").Append(torchRoot != null ? $"act={torchRoot.activeInHierarchy},a={(torchGroup != null ? torchGroup.alpha : -1f):F2},t={torchHideTimer:F2}" : "null");
            sb.Append(" | cursor=").Append(Cursor.lockState);

            NetworkManager nm = NetworkManager.Singleton;
            bool hasPlayer = nm != null && nm.LocalClient != null && nm.LocalClient.PlayerObject != null;
            sb.Append(" | ngo=").Append(nm != null ? $"listen={nm.IsListening},host={nm.IsHost},client={nm.IsClient},hasPlayer={hasPlayer}" : "null");

            Camera[] cams = Camera.allCameras;
            sb.Append(" | cams(").Append(cams.Length).Append(")=");
            for (int i = 0; i < cams.Length; i++)
            {
                if (i > 0) sb.Append(",");
                sb.Append(cams[i] != null ? cams[i].name : "null");
            }

            Debug.Log(sb.ToString());
        }

        public void SetTorchInspection(ProceduralRock rock, int mode, bool isTapeBlocked, bool hasHighPowerUv = false)
        {
            if (torchRoot == null) return;

            if (rock == null)
            {
                torchHideTimer = 0f;
                return;
            }

            torchHideTimer = 0.15f;
            if (!torchRoot.activeSelf)
            {
                torchRoot.SetActive(true);
            }

            // Spectrum Mode Badge
            switch (mode)
            {
                case 0:
                    torchModeBadgeText.text = hasHighPowerUv ? "WARM PRO" : "WARM 3000K";
                    torchModeBadgeBg.color = new Color(0.84f, 0.64f, 0.22f, 1f);
                    break;
                case 1:
                    torchModeBadgeText.text = hasHighPowerUv ? "COOL PRO" : "COOL 6500K";
                    torchModeBadgeBg.color = new Color(0.45f, 0.74f, 0.90f, 1f);
                    break;
                default:
                    torchModeBadgeText.text = hasHighPowerUv ? "UV 365NM PRO" : "UV 365NM";
                    torchModeBadgeBg.color = new Color(0.60f, 0.34f, 0.92f, 1f);
                    break;
            }

            string stoneName = rock.IsDeityRelic
                ? $"RELIC: {JadeRelicUtility.GetDisplayName(rock.RelicType)}"
                : (rock.Data != null ? rock.Data.rockName : "Raw Boulder");
            string originTag = BoulderOriginUtility.GetShortTag(rock.Origin);
            string priceSuffix = rock.IsMarketDisplay ? $"  <color=#F2CB63>${rock.MarketPrice:N0}</color>" : "";
            string traitLine = (!rock.IsDeityRelic && !isTapeBlocked && rock.Modifiers != JadeModifier.None)
                ? $"\n<size=13><color=#F2CB63>TRAITS: {JadeModifierUtility.GetShortTags(rock.Modifiers)}</color></size>"
                : "";
            torchTitleText.text = $"{stoneName} <color=#B8C4B8>({rock.WeightKg:F1} kg)</color>{priceSuffix}\n<size=13><color=#88D9AA>ORIGIN: {originTag}</color></size>{traitLine}";

            bool allowUvPenetration = isTapeBlocked && hasHighPowerUv && mode == 2;
            torchTapeWarningRoot.SetActive(isTapeBlocked && !allowUvPenetration);
            torchDataRoot.SetActive(!isTapeBlocked || allowUvPenetration);

            if (isTapeBlocked && !allowUvPenetration) return;

            JadeQuality q = rock.Quality;
            torchWaterFill.fillAmount = Mathf.Clamp01(q.translucency);
            torchWaterFill.color = Color.Lerp(new Color(0.55f, 0.58f, 0.54f), JadeAccentColor, q.translucency);

            string waterTier = q.translucency > 0.8f ? "Glass Species (Crystal Clear)" :
                               q.translucency > 0.45f ? "Ice Species (Bright Glow)" :
                               q.translucency > 0.2f ? "Fine Sand (Shallow)" : "Dry Stone (Opaque)";
            torchWaterText.text = hasHighPowerUv
                ? $"Water Level: <color=#FBF0D9>{waterTier}</color> ({Mathf.RoundToInt(q.translucency * 100f)}%)"
                : $"Water Level: <color=#FBF0D9>{waterTier}</color>";

            Color swatchCol = q.primaryColor;
            swatchCol.a = 1f;
            torchHueSwatch.color = swatchCol;

            string hueLabel = JadeRarityUtility.GetTorchHueLabel(q.rarity);
            torchHueText.text = $"Core Hue: <color=#{ColorUtility.ToHtmlStringRGB(swatchCol)}>{hueLabel}</color>";

            if (rock.IsDeityRelic)
            {
                torchDetailLine1.text = $"Trophy Aura: {JadeRelicUtility.GetAuraTitle(rock.RelicType)}  ·  Est ~${rock.GetEstimatedValue():N0}";
                torchDetailLine2.text = JadeRelicUtility.GetLoreNote(rock.RelicType);
                torchDetailLine2.color = GoldBorderColor;
            }
            else if (allowUvPenetration)
            {
                torchDetailLine1.text = $"UV Pro Deep Scan: Clarity {Mathf.RoundToInt(q.purity * 100f)}%  ·  Cut Est ~${rock.GetEstimatedValue() * 3:N0}";
                torchDetailLine2.text = rock.Modifiers != JadeModifier.None
                    ? $"Traits: {JadeModifierUtility.GetShortTags(rock.Modifiers)} · Fissures {Mathf.RoundToInt(q.crackSeverity * 100f)}%"
                    : $"Fissures {Mathf.RoundToInt(q.crackSeverity * 100f)}% (penetrating opaque tape)";
                torchDetailLine2.color = q.crackSeverity > 0.4f ? WarningRedColor : PositiveGreenColor;
            }
            else if (mode == 0)
            {
                torchDetailLine1.text = hasHighPowerUv
                    ? $"Depth: ~{Mathf.Lerp(0.3f, 3.6f, q.translucency):F1} cm optical penetration (+UV Pro)"
                    : $"Depth: ~{Mathf.Lerp(0.2f, 2.8f, q.translucency):F1} cm optical penetration";
                torchDetailLine2.text = rock.Modifiers != JadeModifier.None
                    ? JadeModifierUtility.GetLoreNote(rock.Modifiers)
                    : BoulderOriginUtility.GetSummaryHint(rock.Origin);
                torchDetailLine2.color = rock.Modifiers != JadeModifier.None ? GoldBorderColor : MutedTextColor;
            }
            else if (mode == 1)
            {
                string grain = q.purity > 0.7f ? "Fine Crystalline Sand (Tight Grain)" :
                               q.purity > 0.4f ? "Medium Grain (Light Cotton Flecks)" : "Coarse Grain (Rough Inclusions)";
                torchDetailLine1.text = $"Crust Grain: {grain}";
                bool highCrack = q.crackSeverity > 0.4f;
                torchDetailLine2.text = hasHighPowerUv
                    ? $"Fissure Risk: {Mathf.RoundToInt(q.crackSeverity * 100f)}%  ·  Purity {Mathf.RoundToInt(q.purity * 100f)}%"
                    : (highCrack ? "Risk: Noticeable surface fissures detected!" : "Fissures: Clean outer crust (low risk)");
                torchDetailLine2.color = highCrack ? WarningRedColor : PositiveGreenColor;
            }
            else
            {
                torchDetailLine1.text = hasHighPowerUv
                    ? $"UV 365nm Pro: Type-A Natural  ·  Purity {Mathf.RoundToInt(q.purity * 100f)}%  ·  Value ~${rock.GetEstimatedValue():N0}"
                    : "UV Reaction: Inert / Natural (Type-A Jadeite)";
                torchDetailLine2.text = hasHighPowerUv
                    ? $"Deep Fissure Index: {Mathf.RoundToInt(q.crackSeverity * 100f)}%  ·  Range 4.5m Active"
                    : "Scan: No polymer resin or dye injection detected.";
                torchDetailLine2.color = hasHighPowerUv && q.crackSeverity > 0.45f ? WarningRedColor : PositiveGreenColor;
            }
        }

        public void SetWallet(int cash, string transactionMsg = null)
        {
            if (walletAmountText != null)
            {
                walletAmountText.text = $"${cash:N0}";
            }

            if (!string.IsNullOrEmpty(transactionMsg))
            {
                ShowToast(transactionMsg, transactionMsg.StartsWith("+"));
            }
        }

        public void SetRankStatus(string rankLabel, string progressText, float progress01, Color badgeColor)
        {
            InitializeIfNeeded();
            if (rankBadgeRoot == null) return;

            rankBadgeRoot.SetActive(true);
            if (rankTitleText != null)
            {
                rankTitleText.text = rankLabel;
                rankTitleText.color = badgeColor;
            }
            if (rankBadgeBorder != null)
            {
                rankBadgeBorder.color = new Color(badgeColor.r, badgeColor.g, badgeColor.b, 0.78f);
            }
            if (rankProgressText != null)
            {
                rankProgressText.text = progressText;
            }
            if (rankProgressFill != null)
            {
                rankProgressFill.fillAmount = Mathf.Clamp01(progress01);
                rankProgressFill.color = badgeColor;
            }
        }

        public void SetTimeOfDay(string clockLabel, bool isNightMarket)
        {
            InitializeIfNeeded();
            if (timeBadgeRoot == null || timeBadgeText == null) return;

            timeBadgeRoot.SetActive(true);
            timeBadgeText.text = clockLabel ?? "";
            Color accent = isNightMarket ? new Color(0.68f, 0.56f, 0.98f, 1f) : GoldBorderColor;
            timeBadgeText.color = isNightMarket ? new Color(0.84f, 0.78f, 1.0f, 1f) : CreamTextColor;
            if (timeBadgeBorder != null)
            {
                timeBadgeBorder.color = new Color(accent.r, accent.g, accent.b, 0.78f);
            }
        }

        public void SetQuotaBadge(bool visible, string label, Color accentColor)
        {
            InitializeIfNeeded();
            if (quotaBadgeRoot == null || quotaBadgeText == null) return;

            quotaBadgeRoot.SetActive(visible);
            if (!visible) return;

            quotaBadgeText.text = label ?? "";
            quotaBadgeText.color = accentColor;
            if (quotaBadgeBorder != null)
            {
                quotaBadgeBorder.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.85f);
            }
        }

        public void ShowToast(string message, bool isPositive = true, float duration = 3.2f)
        {
            if (string.IsNullOrEmpty(message) || toastRoot == null || toastText == null) return;

            toastText.text = message;
            toastText.color = isPositive ? PositiveGreenColor : WarningRedColor;
            toastTimer = duration;
            if (!toastRoot.activeSelf)
            {
                toastRoot.SetActive(true);
            }
        }

        public void ShowMiniGame(string title, string status, float progress01, float gaugeValue01, float sweetMin01, float sweetMax01, string hint)
        {
            if (miniGameRoot == null) return;

            miniGameHideTimer = 0.15f;
            if (!miniGameRoot.activeSelf)
            {
                miniGameRoot.SetActive(true);
            }

            miniGameTitleText.text = title;
            miniGameStatusText.text = status;
            miniGameProgressFill.fillAmount = Mathf.Clamp01(progress01);

            float clampedMin = Mathf.Clamp01(sweetMin01);
            float clampedMax = Mathf.Clamp(sweetMax01, clampedMin, 1f);
            miniGameSweetZoneRt.anchorMin = new Vector2(clampedMin, 0f);
            miniGameSweetZoneRt.anchorMax = new Vector2(clampedMax, 1f);

            float g = Mathf.Clamp01(gaugeValue01);
            miniGameMarkerRt.anchorMin = new Vector2(g, 0f);
            miniGameMarkerRt.anchorMax = new Vector2(g, 1f);

            miniGameHintText.text = FormatKeyBadges(hint);
        }

        public void HideMiniGame()
        {
            miniGameHideTimer = 0f;
        }

        public void SetAuctionBanner(bool visible, string header, string details, string timerText, bool urgent)
        {
            InitializeIfNeeded();
            if (auctionBannerRoot == null) return;

            if (!visible)
            {
                auctionBannerRoot.SetActive(false);
                if (worldEventBannerRt != null) worldEventBannerRt.anchoredPosition = new Vector2(0f, -24f);
                UpdateTutorialCardPosition();
                return;
            }

            if (!auctionBannerRoot.activeSelf)
            {
                auctionBannerRoot.SetActive(true);
            }
            if (worldEventBannerRt != null) worldEventBannerRt.anchoredPosition = new Vector2(0f, -110f);
            UpdateTutorialCardPosition();

            if (auctionHeaderText != null) auctionHeaderText.text = header ?? "VIP JADE AUCTION";
            if (auctionDetailsText != null) auctionDetailsText.text = details ?? "";
            if (auctionTimerText != null)
            {
                auctionTimerText.text = timerText ?? "";
                auctionTimerText.color = urgent ? WarningRedColor : GoldBorderColor;
            }
            if (auctionBannerBorder != null)
            {
                auctionBannerBorder.color = urgent ? WarningRedColor : GoldBorderColor;
            }
        }

        public void SetWorldEventBanner(bool visible, string header, string details, string timerText, Color accentColor)
        {
            InitializeIfNeeded();
            if (worldEventBannerRoot == null) return;

            if (!visible)
            {
                worldEventBannerRoot.SetActive(false);
                UpdateTutorialCardPosition();
                return;
            }

            if (!worldEventBannerRoot.activeSelf)
            {
                worldEventBannerRoot.SetActive(true);
            }

            if (worldEventBannerRt != null)
            {
                bool auctionShowing = auctionBannerRoot != null && auctionBannerRoot.activeSelf;
                worldEventBannerRt.anchoredPosition = new Vector2(0f, auctionShowing ? -110f : -24f);
            }
            UpdateTutorialCardPosition();

            if (worldEventHeaderText != null)
            {
                worldEventHeaderText.text = header ?? "VALLEY EVENT";
                worldEventHeaderText.color = accentColor;
            }
            if (worldEventDetailsText != null) worldEventDetailsText.text = details ?? "";
            if (worldEventTimerText != null)
            {
                worldEventTimerText.text = timerText ?? "";
                worldEventTimerText.color = accentColor;
            }
            if (worldEventBannerBorder != null)
            {
                worldEventBannerBorder.color = accentColor;
            }
        }

        public void SetTutorialCard(bool visible, string stepBadge, string title, string body, string navHint)
        {
            InitializeIfNeeded();
            if (tutorialCardRoot == null) return;

            if (!visible)
            {
                tutorialCardRoot.SetActive(false);
                return;
            }

            if (!tutorialCardRoot.activeSelf)
            {
                tutorialCardRoot.SetActive(true);
            }

            if (tutorialBadgeText != null) tutorialBadgeText.text = stepBadge ?? "";
            if (tutorialTitleText != null) tutorialTitleText.text = title ?? "";
            if (tutorialBodyText != null) tutorialBodyText.text = FormatKeyBadges(body ?? "");
            if (tutorialNavText != null)
            {
                bool hasNav = !string.IsNullOrEmpty(navHint);
                tutorialNavText.gameObject.SetActive(hasNav);
                if (hasNav) tutorialNavText.text = navHint;
            }

            UpdateTutorialCardPosition();
        }

        public void UpdateTutorialNav(string navHint)
        {
            if (tutorialNavText == null || tutorialCardRoot == null || !tutorialCardRoot.activeSelf) return;
            bool hasNav = !string.IsNullOrEmpty(navHint);
            tutorialNavText.gameObject.SetActive(hasNav);
            if (hasNav) tutorialNavText.text = navHint;
        }

        private void UpdateTutorialCardPosition()
        {
            if (tutorialCardRt == null) return;
            bool auctionShowing = auctionBannerRoot != null && auctionBannerRoot.activeSelf;
            bool eventShowing = worldEventBannerRoot != null && worldEventBannerRoot.activeSelf;
            float yOffset = -22f;
            if (auctionShowing && eventShowing) yOffset = -192f;
            else if (auctionShowing || eventShowing) yOffset = -106f;
            tutorialCardRt.anchoredPosition = new Vector2(0f, yOffset);
        }

        public void SetEmoteWheelVisible(bool visible)
        {
            InitializeIfNeeded();
            if (emoteWheelRoot != null)
            {
                emoteWheelRoot.SetActive(visible);
            }
        }

        public void SetShopFocusBar(bool visible, string titleLine, string subLine, string controlsHint)
        {
            InitializeIfNeeded();
            if (shopFocusRoot == null) return;

            if (!visible)
            {
                shopFocusRoot.SetActive(false);
                if (dialogueRt != null) dialogueRt.anchoredPosition = new Vector2(0f, 36f);
                return;
            }

            if (!shopFocusRoot.activeSelf)
            {
                shopFocusRoot.SetActive(true);
            }
            if (dialogueRt != null) dialogueRt.anchoredPosition = new Vector2(0f, 146f);

            if (shopFocusTitleText != null) shopFocusTitleText.text = titleLine ?? "";
            if (shopFocusSubText != null) shopFocusSubText.text = subLine ?? "";
            if (shopFocusHintText != null) shopFocusHintText.text = FormatKeyBadges(controlsHint ?? "");
        }

        public void SetQuestTracker(bool visible, string examHeader, string examBody, string orderHeader, string orderBody)
        {
            InitializeIfNeeded();
            if (questTrackerRoot == null) return;

            if (!visible)
            {
                questTrackerRoot.SetActive(false);
                return;
            }

            if (!questTrackerRoot.activeSelf)
            {
                questTrackerRoot.SetActive(true);
            }

            if (questExamHeaderText != null) questExamHeaderText.text = examHeader ?? "";
            if (questExamBodyText != null) questExamBodyText.text = examBody ?? "";
            if (questOrderHeaderText != null) questOrderHeaderText.text = orderHeader ?? "";
            if (questOrderBodyText != null) questOrderBodyText.text = orderBody ?? "";
        }

        public void SetToysStatus(string statusLine, bool visible)
        {
            InitializeIfNeeded();
            if (toysStatusRoot == null || toysStatusText == null) return;

            bool show = visible && isHudVisible && !string.IsNullOrEmpty(statusLine);
            if (toysStatusRoot.activeSelf != show)
            {
                toysStatusRoot.SetActive(show);
            }
            if (show)
            {
                toysStatusText.text = FormatKeyBadges(statusLine);
            }
        }

        private static string FormatKeyBadges(string input)
        {
            return input
                .Replace("[E]", "<color=#F2CB63><b>[E]</b></color>")
                .Replace("[Hold E]", "<color=#F2CB63><b>[Hold E]</b></color>")
                .Replace("[B]", "<color=#F2CB63><b>[B]</b></color>")
                .Replace("[F]", "<color=#F2CB63><b>[F]</b></color>")
                .Replace("[T]", "<color=#F2CB63><b>[T]</b></color>")
                .Replace("[Q]", "<color=#F2CB63><b>[Q]</b></color>")
                .Replace("[R]", "<color=#F2CB63><b>[R]</b></color>")
                .Replace("[H]", "<color=#F2CB63><b>[H]</b></color>")
                .Replace("[J]", "<color=#F2CB63><b>[J]</b></color>")
                .Replace("[X]", "<color=#F2CB63><b>[X]</b></color>")
                .Replace("[N]", "<color=#F2CB63><b>[N]</b></color>")
                .Replace("[K]", "<color=#F2CB63><b>[K]</b></color>")
                .Replace("[U]", "<color=#F2CB63><b>[U]</b></color>")
                .Replace("[A]", "<color=#F2CB63><b>[A]</b></color>")
                .Replace("[D]", "<color=#F2CB63><b>[D]</b></color>")
                .Replace("[G]", "<color=#F2CB63><b>[G]</b></color>")
                .Replace("[M]", "<color=#F2CB63><b>[M]</b></color>")
                .Replace("[V]", "<color=#F2CB63><b>[V]</b></color>")
                .Replace("[Hold V]", "<color=#F2CB63><b>[Hold V]</b></color>")
                .Replace("[Esc]", "<color=#F2CB63><b>[Esc]</b></color>")
                .Replace("[Space]", "<color=#F2CB63><b>[Space]</b></color>")
                .Replace("[L-Click]", "<color=#F2CB63><b>[L-Click]</b></color>")
                .Replace("[R-Click]", "<color=#F2CB63><b>[R-Click]</b></color>")
                .Replace("[Done]", "<color=#6EEB82><b>[Done]</b></color>");
        }

        private void BuildCanvasHierarchy()
        {
            hudCanvas = CreateOverlayCanvas("GameHUDCanvas", 50, true);
            staticHudCanvas = CreateOverlayCanvas("GameHUDStaticCanvas", 51, false);

            BuildCrosshair(staticHudCanvas.transform);
            BuildSessionBadge(staticHudCanvas.transform);
            BuildVoiceStatusBadge(staticHudCanvas.transform);
            BuildInteractionPrompt(hudCanvas.transform);
            BuildDialoguePanel(hudCanvas.transform);
            BuildMiniGamePanel(hudCanvas.transform);
            BuildTorchInspectionPanel(hudCanvas.transform);
            BuildAuctionBannerPanel(hudCanvas.transform);
            BuildWorldEventBannerPanel(hudCanvas.transform);
            BuildTutorialCardPanel(hudCanvas.transform);
            BuildEmoteWheelPanel(hudCanvas.transform);
            BuildShopFocusPanel(hudCanvas.transform);
            BuildQuestTrackerPanel(hudCanvas.transform);
            BuildToysStatusPanel(hudCanvas.transform);
            BuildWalletPanel(staticHudCanvas.transform, hudCanvas.transform);
        }

        private Canvas CreateOverlayCanvas(string canvasName, int sortingOrder, bool withRaycaster)
        {
            GameObject canvasObj = new GameObject(canvasName);
            canvasObj.transform.SetParent(transform, false);

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            UnityEngine.UI.CanvasScaler scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (withRaycaster)
            {
                canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            return canvas;
        }

        private void BuildCrosshair(Transform parent)
        {
            GameObject ringObj = new GameObject("CrosshairRing");
            ringObj.transform.SetParent(parent, false);
            RectTransform ringRt = ringObj.AddComponent<RectTransform>();
            ringRt.anchorMin = new Vector2(0.5f, 0.5f);
            ringRt.anchorMax = new Vector2(0.5f, 0.5f);
            ringRt.pivot = new Vector2(0.5f, 0.5f);
            ringRt.sizeDelta = new Vector2(12f, 12f);

            crosshairRing = ringObj.AddComponent<UnityEngine.UI.Image>();
            crosshairRing.sprite = roundedPanelSprite;
            crosshairRing.type = UnityEngine.UI.Image.Type.Sliced;
            crosshairRing.color = new Color(0.08f, 0.12f, 0.10f, 0.75f);
            crosshairRing.raycastTarget = false;

            GameObject dotObj = new GameObject("CrosshairDot");
            dotObj.transform.SetParent(ringObj.transform, false);
            RectTransform dotRt = dotObj.AddComponent<RectTransform>();
            dotRt.anchorMin = new Vector2(0.5f, 0.5f);
            dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.pivot = new Vector2(0.5f, 0.5f);
            dotRt.sizeDelta = new Vector2(6f, 6f);

            crosshairDot = dotObj.AddComponent<UnityEngine.UI.Image>();
            crosshairDot.sprite = roundedPanelSprite;
            crosshairDot.type = UnityEngine.UI.Image.Type.Sliced;
            crosshairDot.color = CreamTextColor;
            crosshairDot.raycastTarget = false;
        }

        private void BuildInteractionPrompt(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "InteractionPrompt", out RectTransform borderRt, out RectTransform innerRt, PanelBgColor, GoldBorderColor, 2f);
            promptRoot = borderObj;
            promptGroup = borderObj.AddComponent<CanvasGroup>();
            promptGroup.blocksRaycasts = false;
            promptGroup.interactable = false;

            borderRt.anchorMin = new Vector2(0.5f, 0.5f);
            borderRt.anchorMax = new Vector2(0.5f, 0.5f);
            borderRt.pivot = new Vector2(0.5f, 1f);
            borderRt.anchoredPosition = new Vector2(0f, -44f);
            borderRt.sizeDelta = new Vector2(640f, 52f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.ContentSizeFitter borderFitter = borderObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            borderFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            borderFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(20, 20, 10, 10);
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandWidth = true;
            innerVlg.childForceExpandHeight = false;

            promptText = CreateTMPText(innerRt, "PromptText", "", 20f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Center);
            promptText.textWrappingMode = TextWrappingModes.Normal;
            promptText.lineSpacing = 8f;

            promptRoot.SetActive(false);
        }

        private void BuildDialoguePanel(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "DialoguePanel", out RectTransform borderRt, out RectTransform innerRt, PanelBgDeepColor, GoldBorderColor, 3f);
            dialogueRoot = borderObj;
            dialogueRt = borderRt;
            dialogueGroup = borderObj.AddComponent<CanvasGroup>();
            dialogueGroup.alpha = 0f;
            dialogueGroup.blocksRaycasts = false;
            dialogueGroup.interactable = false;

            borderRt.anchorMin = new Vector2(0.5f, 0f);
            borderRt.anchorMax = new Vector2(0.5f, 0f);
            borderRt.pivot = new Vector2(0.5f, 0f);
            borderRt.anchoredPosition = new Vector2(0f, 36f);
            borderRt.sizeDelta = new Vector2(860f, 150f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(3, 3, 3, 3);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.ContentSizeFitter borderFitter = borderObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            borderFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            borderFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(26, 26, 18, 16);
            innerVlg.spacing = 10f;
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandWidth = true;
            innerVlg.childForceExpandHeight = false;

            // Header row: Speaker + hint
            GameObject headerRow = new GameObject("HeaderRow");
            headerRow.transform.SetParent(innerRt, false);
            UnityEngine.UI.HorizontalLayoutGroup hlg = headerRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;

            dialogueSpeakerText = CreateTMPText(headerRow.transform, "SpeakerName", "Master Chen · Jade Merchant", 20f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            TextMeshProUGUI nextHint = CreateTMPText(headerRow.transform, "NextHint", "<color=#F2CB63><b>[E]</b></color> Next Tip", 16f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Right);
            nextHint.richText = true;

            // Thin gold divider line
            GameObject divider = new GameObject("Divider");
            divider.transform.SetParent(innerRt, false);
            UnityEngine.UI.Image divImg = divider.AddComponent<UnityEngine.UI.Image>();
            divImg.sprite = roundedPanelSprite;
            divImg.type = UnityEngine.UI.Image.Type.Sliced;
            divImg.color = new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.35f);
            divImg.raycastTarget = false;
            UnityEngine.UI.LayoutElement divLe = divider.AddComponent<UnityEngine.UI.LayoutElement>();
            divLe.minHeight = 2f;
            divLe.preferredHeight = 2f;

            dialogueBodyText = CreateTMPText(innerRt, "DialogueBody", "", 23f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            dialogueBodyText.textWrappingMode = TextWrappingModes.Normal;
            dialogueBodyText.lineSpacing = 12f;

            dialogueRoot.SetActive(false);
        }

        private void BuildTorchInspectionPanel(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "TorchInspectionPanel", out RectTransform borderRt, out RectTransform innerRt, PanelBgDeepColor, GoldBorderColor, 2f);
            torchRoot = borderObj;
            torchGroup = borderObj.AddComponent<CanvasGroup>();
            torchGroup.alpha = 0f;
            torchGroup.blocksRaycasts = false;
            torchGroup.interactable = false;

            borderRt.anchorMin = new Vector2(1f, 0.5f);
            borderRt.anchorMax = new Vector2(1f, 0.5f);
            borderRt.pivot = new Vector2(1f, 0.5f);
            borderRt.anchoredPosition = new Vector2(-32f, -40f);
            borderRt.sizeDelta = new Vector2(410f, 220f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.ContentSizeFitter borderFitter = borderObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            borderFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            borderFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(18, 18, 14, 14);
            innerVlg.spacing = 8f;
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandWidth = true;
            innerVlg.childForceExpandHeight = false;

            // Top row: Title label + Mode pill
            GameObject topRow = new GameObject("TopRow");
            topRow.transform.SetParent(innerRt, false);
            UnityEngine.UI.HorizontalLayoutGroup topHlg = topRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            topHlg.spacing = 10f;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;
            topHlg.childForceExpandWidth = false;
            topHlg.childForceExpandHeight = false;

            TextMeshProUGUI scanLabel = CreateTMPText(topRow.transform, "ScanHeader", "TORCH INSPECTION", 14f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            UnityEngine.UI.LayoutElement scanLe = scanLabel.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            scanLe.flexibleWidth = 1f;

            GameObject badgeObj = new GameObject("ModeBadge");
            badgeObj.transform.SetParent(topRow.transform, false);
            torchModeBadgeBg = badgeObj.AddComponent<UnityEngine.UI.Image>();
            torchModeBadgeBg.sprite = roundedPanelSprite;
            torchModeBadgeBg.type = UnityEngine.UI.Image.Type.Sliced;
            torchModeBadgeBg.color = GoldBorderColor;
            torchModeBadgeBg.raycastTarget = false;
            UnityEngine.UI.LayoutElement badgeLe = badgeObj.AddComponent<UnityEngine.UI.LayoutElement>();
            badgeLe.minWidth = 112f;
            badgeLe.preferredHeight = 24f;

            torchModeBadgeText = CreateTMPText(badgeObj.transform, "ModeText", "WARM 3000K", 13f, FontStyles.Bold, new Color(0.08f, 0.08f, 0.08f, 1f), TextAlignmentOptions.Center);
            RectTransform badgeTextRt = torchModeBadgeText.rectTransform;
            badgeTextRt.anchorMin = Vector2.zero;
            badgeTextRt.anchorMax = Vector2.one;
            badgeTextRt.offsetMin = Vector2.zero;
            badgeTextRt.offsetMax = Vector2.zero;

            torchTitleText = CreateTMPText(innerRt, "StoneTitle", "Raw Boulder", 19f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            torchTitleText.textWrappingMode = TextWrappingModes.Normal;

            // Tape Warning Block
            torchTapeWarningRoot = new GameObject("TapeWarning");
            torchTapeWarningRoot.transform.SetParent(innerRt, false);
            UnityEngine.UI.Image warnBg = torchTapeWarningRoot.AddComponent<UnityEngine.UI.Image>();
            warnBg.sprite = roundedPanelSprite;
            warnBg.type = UnityEngine.UI.Image.Type.Sliced;
            warnBg.color = new Color(0.32f, 0.11f, 0.08f, 0.92f);
            warnBg.raycastTarget = false;
            UnityEngine.UI.VerticalLayoutGroup warnVlg = torchTapeWarningRoot.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            warnVlg.padding = new RectOffset(12, 12, 10, 10);
            warnVlg.spacing = 4f;
            warnVlg.childControlWidth = true;
            warnVlg.childControlHeight = true;
            warnVlg.childForceExpandWidth = true;

            TextMeshProUGUI warnTitle = CreateTMPText(torchTapeWarningRoot.transform, "WarnTitle", "OPAQUE INDUSTRIAL TAPE", 16f, FontStyles.Bold, WarningRedColor, TextAlignmentOptions.Left);
            TextMeshProUGUI warnSub = CreateTMPText(torchTapeWarningRoot.transform, "WarnSub", "Light cannot penetrate the wrapped crust — 100% blind gamble!", 15f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            warnSub.textWrappingMode = TextWrappingModes.Normal;
            torchTapeWarningRoot.SetActive(false);

            // Inspectable Data Block
            torchDataRoot = new GameObject("InspectableData");
            torchDataRoot.transform.SetParent(innerRt, false);
            UnityEngine.UI.VerticalLayoutGroup dataVlg = torchDataRoot.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            dataVlg.spacing = 7f;
            dataVlg.childControlWidth = true;
            dataVlg.childControlHeight = true;
            dataVlg.childForceExpandWidth = true;

            torchWaterText = CreateTMPText(torchDataRoot.transform, "WaterLabel", "Water Level", 16f, FontStyles.Bold, MutedTextColor, TextAlignmentOptions.Left);

            // Water level bar
            GameObject barBgObj = new GameObject("WaterBarBg");
            barBgObj.transform.SetParent(torchDataRoot.transform, false);
            UnityEngine.UI.Image barBg = barBgObj.AddComponent<UnityEngine.UI.Image>();
            barBg.sprite = roundedPanelSprite;
            barBg.type = UnityEngine.UI.Image.Type.Sliced;
            barBg.color = new Color(0.03f, 0.05f, 0.04f, 0.95f);
            barBg.raycastTarget = false;
            UnityEngine.UI.LayoutElement barLe = barBgObj.AddComponent<UnityEngine.UI.LayoutElement>();
            barLe.minHeight = 12f;
            barLe.preferredHeight = 12f;

            GameObject barFillObj = new GameObject("WaterBarFill");
            barFillObj.transform.SetParent(barBgObj.transform, false);
            torchWaterFill = barFillObj.AddComponent<UnityEngine.UI.Image>();
            torchWaterFill.sprite = roundedPanelSprite;
            torchWaterFill.type = UnityEngine.UI.Image.Type.Filled;
            torchWaterFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            torchWaterFill.fillOrigin = 0;
            torchWaterFill.fillAmount = 0.5f;
            torchWaterFill.color = JadeAccentColor;
            torchWaterFill.raycastTarget = false;
            RectTransform fillRt = barFillObj.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);

            // Core Hue Row with Swatch
            GameObject hueRow = new GameObject("HueRow");
            hueRow.transform.SetParent(torchDataRoot.transform, false);
            UnityEngine.UI.HorizontalLayoutGroup hueHlg = hueRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hueHlg.spacing = 10f;
            hueHlg.childAlignment = TextAnchor.MiddleLeft;
            hueHlg.childControlWidth = true;
            hueHlg.childControlHeight = true;
            hueHlg.childForceExpandWidth = false;

            GameObject swatchObj = new GameObject("HueSwatch");
            swatchObj.transform.SetParent(hueRow.transform, false);
            torchHueSwatch = swatchObj.AddComponent<UnityEngine.UI.Image>();
            torchHueSwatch.sprite = roundedPanelSprite;
            torchHueSwatch.type = UnityEngine.UI.Image.Type.Sliced;
            torchHueSwatch.color = JadeAccentColor;
            torchHueSwatch.raycastTarget = false;
            UnityEngine.UI.LayoutElement swLe = swatchObj.AddComponent<UnityEngine.UI.LayoutElement>();
            swLe.minWidth = 20f;
            swLe.preferredWidth = 20f;
            swLe.minHeight = 20f;
            swLe.preferredHeight = 20f;

            torchHueText = CreateTMPText(hueRow.transform, "HueText", "Core Hue", 16f, FontStyles.Bold, MutedTextColor, TextAlignmentOptions.Left);
            UnityEngine.UI.LayoutElement hueTextLe = torchHueText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            hueTextLe.flexibleWidth = 1f;

            torchDetailLine1 = CreateTMPText(torchDataRoot.transform, "Detail1", "", 15f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            torchDetailLine1.textWrappingMode = TextWrappingModes.Normal;
            torchDetailLine2 = CreateTMPText(torchDataRoot.transform, "Detail2", "", 15f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Left);
            torchDetailLine2.textWrappingMode = TextWrappingModes.Normal;

            TextMeshProUGUI footer = CreateTMPText(innerRt, "TorchFooter", "<color=#F2CB63><b>[T]</b></color> Switch Spectrum   ·   <color=#F2CB63><b>[F]</b></color> Toggle Torch", 14f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Left);
            footer.richText = true;

            torchRoot.SetActive(false);
        }

        private void BuildSessionBadge(Transform staticParent)
        {
            sessionBadgeRoot = CreateCornerBadge(
                staticParent,
                "SessionBadge",
                "SessionBadgeText",
                new Vector2(24f, -22f),
                new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.72f),
                "Host  |  [Esc] Menu",
                15f,
                out _,
                out sessionBadgeText
            );
        }

        private void BuildVoiceStatusBadge(Transform staticParent)
        {
            voiceStatusRoot = CreateCornerBadge(
                staticParent,
                "VoiceStatusBadge",
                "VoiceStatusText",
                new Vector2(24f, -66f),
                new Color(JadeAccentColor.r, JadeAccentColor.g, JadeAccentColor.b, 0.72f),
                "MIC LIVE  [M]",
                14f,
                out voiceStatusBorder,
                out voiceStatusText
            );
        }

        private GameObject CreateCornerBadge(
            Transform parent,
            string rootName,
            string textName,
            Vector2 anchoredPos,
            Color borderColor,
            string defaultText,
            float fontSize,
            out UnityEngine.UI.Image borderImg,
            out TextMeshProUGUI textComponent)
        {
            GameObject borderObj = CreateFramedPanel(parent, rootName, out RectTransform borderRt, out RectTransform innerRt, PanelBgColor, borderColor, 1.5f);
            borderImg = borderObj.GetComponent<UnityEngine.UI.Image>();

            borderRt.anchorMin = new Vector2(0f, 1f);
            borderRt.anchorMax = new Vector2(0f, 1f);
            borderRt.pivot = new Vector2(0f, 1f);
            borderRt.anchoredPosition = anchoredPos;
            borderRt.sizeDelta = new Vector2(260f, 36f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.ContentSizeFitter fitter = borderObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.HorizontalLayoutGroup innerHlg = innerRt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            innerHlg.padding = new RectOffset(14, 14, 7, 7);
            innerHlg.childAlignment = TextAnchor.MiddleLeft;
            innerHlg.childControlWidth = true;
            innerHlg.childControlHeight = true;
            innerHlg.childForceExpandWidth = false;

            textComponent = CreateTMPText(innerRt, textName, defaultText, fontSize, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            textComponent.textWrappingMode = TextWrappingModes.NoWrap;
            borderObj.SetActive(false);
            return borderObj;
        }

        private void BuildWalletPanel(Transform staticParent, Transform dynamicParent)
        {
            GameObject borderObj = CreateFramedPanel(staticParent, "WalletPanel", out RectTransform borderRt, out RectTransform innerRt, PanelBgColor, GoldBorderColor, 2f);
            walletRoot = borderObj;
            borderRt.anchorMin = new Vector2(1f, 1f);
            borderRt.anchorMax = new Vector2(1f, 1f);
            borderRt.pivot = new Vector2(1f, 1f);
            borderRt.anchoredPosition = new Vector2(-28f, -24f);
            borderRt.sizeDelta = new Vector2(252f, 56f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.HorizontalLayoutGroup innerHlg = innerRt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            innerHlg.padding = new RectOffset(16, 16, 8, 8);
            innerHlg.spacing = 8f;
            innerHlg.childAlignment = TextAnchor.MiddleCenter;
            innerHlg.childControlWidth = true;
            innerHlg.childControlHeight = true;
            innerHlg.childForceExpandWidth = false;

            TextMeshProUGUI label = CreateTMPText(innerRt, "WalletLabel", "CASH", 15f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            UnityEngine.UI.LayoutElement lblLe = label.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            lblLe.preferredWidth = 52f;

            walletAmountText = CreateTMPText(innerRt, "WalletAmount", "$150", 24f, FontStyles.Bold, PositiveGreenColor, TextAlignmentOptions.Right);
            UnityEngine.UI.LayoutElement amtLe = walletAmountText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            amtLe.flexibleWidth = 1f;

            // Rank & Progression Badge right below WalletPanel
            GameObject rankBorder = CreateFramedPanel(staticParent, "RankBadgePanel", out RectTransform rankRt, out RectTransform rankInner, PanelBgColor, new Color(MutedTextColor.r, MutedTextColor.g, MutedTextColor.b, 0.78f), 1.5f);
            rankBadgeRoot = rankBorder;
            rankBadgeBorder = rankBorder.GetComponent<UnityEngine.UI.Image>();
            rankRt.anchorMin = new Vector2(1f, 1f);
            rankRt.anchorMax = new Vector2(1f, 1f);
            rankRt.pivot = new Vector2(1f, 1f);
            rankRt.anchoredPosition = new Vector2(-28f, -86f);
            rankRt.sizeDelta = new Vector2(252f, 52f);

            UnityEngine.UI.VerticalLayoutGroup rbVlg = rankBorder.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            rbVlg.padding = new RectOffset(2, 2, 2, 2);
            rbVlg.childControlWidth = true;
            rbVlg.childControlHeight = true;
            rbVlg.childForceExpandWidth = true;
            rbVlg.childForceExpandHeight = true;

            UnityEngine.UI.VerticalLayoutGroup riVlg = rankInner.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            riVlg.padding = new RectOffset(12, 12, 6, 7);
            riVlg.spacing = 4f;
            riVlg.childControlWidth = true;
            riVlg.childControlHeight = true;
            riVlg.childForceExpandWidth = true;
            riVlg.childForceExpandHeight = false;

            GameObject rankTopRow = new GameObject("RankTopRow");
            rankTopRow.transform.SetParent(rankInner, false);
            UnityEngine.UI.HorizontalLayoutGroup rtHlg = rankTopRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            rtHlg.spacing = 6f;
            rtHlg.childControlWidth = true;
            rtHlg.childControlHeight = true;
            rtHlg.childForceExpandWidth = true;

            rankTitleText = CreateTMPText(rankTopRow.transform, "RankTitle", "APPRENTICE", 13f, FontStyles.Bold, MutedTextColor, TextAlignmentOptions.Left);
            rankProgressText = CreateTMPText(rankTopRow.transform, "RankProgress", "$0 / $1,200", 12.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Right);

            GameObject rpBgObj = new GameObject("RankProgressBg");
            rpBgObj.transform.SetParent(rankInner, false);
            UnityEngine.UI.Image rpBg = rpBgObj.AddComponent<UnityEngine.UI.Image>();
            rpBg.sprite = roundedPanelSprite;
            rpBg.type = UnityEngine.UI.Image.Type.Sliced;
            rpBg.color = new Color(0.03f, 0.05f, 0.04f, 0.92f);
            rpBg.raycastTarget = false;
            UnityEngine.UI.LayoutElement rpLe = rpBgObj.AddComponent<UnityEngine.UI.LayoutElement>();
            rpLe.minHeight = 6f;
            rpLe.preferredHeight = 6f;

            GameObject rpFillObj = new GameObject("RankProgressFill");
            rpFillObj.transform.SetParent(rpBgObj.transform, false);
            rankProgressFill = rpFillObj.AddComponent<UnityEngine.UI.Image>();
            rankProgressFill.sprite = roundedPanelSprite;
            rankProgressFill.type = UnityEngine.UI.Image.Type.Filled;
            rankProgressFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            rankProgressFill.fillOrigin = 0;
            rankProgressFill.fillAmount = 0f;
            rankProgressFill.color = JadeAccentColor;
            rankProgressFill.raycastTarget = false;
            RectTransform rpfRt = rpFillObj.GetComponent<RectTransform>();
            rpfRt.anchorMin = Vector2.zero;
            rpfRt.anchorMax = Vector2.one;
            rpfRt.offsetMin = new Vector2(1f, 1f);
            rpfRt.offsetMax = new Vector2(-1f, -1f);

            // Compact Day/Night Bazaar Clock Badge beneath RankBadgePanel
            GameObject timeBorder = CreateFramedPanel(staticParent, "TimeBadgePanel", out RectTransform timeRt, out RectTransform timeInner, PanelBgColor, new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.72f), 1.5f);
            timeBadgeRoot = timeBorder;
            timeBadgeBorder = timeBorder.GetComponent<UnityEngine.UI.Image>();
            timeRt.anchorMin = new Vector2(1f, 1f);
            timeRt.anchorMax = new Vector2(1f, 1f);
            timeRt.pivot = new Vector2(1f, 1f);
            timeRt.anchoredPosition = new Vector2(-28f, -144f);
            timeRt.sizeDelta = new Vector2(252f, 34f);

            UnityEngine.UI.VerticalLayoutGroup tbWrapVlg = timeBorder.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            tbWrapVlg.padding = new RectOffset(2, 2, 2, 2);
            tbWrapVlg.childControlWidth = true;
            tbWrapVlg.childControlHeight = true;

            UnityEngine.UI.HorizontalLayoutGroup tbHlg = timeInner.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            tbHlg.padding = new RectOffset(12, 12, 4, 4);
            tbHlg.childAlignment = TextAnchor.MiddleCenter;
            tbHlg.childControlWidth = true;
            tbHlg.childControlHeight = true;

            timeBadgeText = CreateTMPText(timeInner, "TimeBadgeText", "DAYLIGHT  ·  08:40", 12.5f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Center);
            timeBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            timeBadgeRoot.SetActive(false);

            // Compact Hardcore 3-Day Rent Quota Badge beneath TimeBadgePanel
            GameObject quotaBorder = CreateFramedPanel(staticParent, "QuotaBadgePanel", out RectTransform quotaRt, out RectTransform quotaInner, PanelBgDeepColor, GoldBorderColor, 1.8f);
            quotaBadgeRoot = quotaBorder;
            quotaBadgeBorder = quotaBorder.GetComponent<UnityEngine.UI.Image>();
            quotaRt.anchorMin = new Vector2(1f, 1f);
            quotaRt.anchorMax = new Vector2(1f, 1f);
            quotaRt.pivot = new Vector2(1f, 1f);
            quotaRt.anchoredPosition = new Vector2(-28f, -184f);
            quotaRt.sizeDelta = new Vector2(280f, 34f);

            UnityEngine.UI.VerticalLayoutGroup qbWrapVlg = quotaBorder.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            qbWrapVlg.padding = new RectOffset(2, 2, 2, 2);
            qbWrapVlg.childControlWidth = true;
            qbWrapVlg.childControlHeight = true;

            UnityEngine.UI.HorizontalLayoutGroup qbHlg = quotaInner.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            qbHlg.padding = new RectOffset(10, 10, 4, 4);
            qbHlg.childAlignment = TextAnchor.MiddleCenter;
            qbHlg.childControlWidth = true;
            qbHlg.childControlHeight = true;

            quotaBadgeText = CreateTMPText(quotaInner, "QuotaBadgeText", "RENT #1: $450 · Day 1/3", 12.5f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Center);
            quotaBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            quotaBadgeRoot.SetActive(false);

            // Floating Transaction Toast below QuotaBadgePanel
            GameObject toastBorder = CreateFramedPanel(dynamicParent, "TransactionToast", out RectTransform toastRt, out RectTransform toastInner, PanelBgDeepColor, new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.55f), 1.5f);
            toastRoot = toastBorder;
            toastGroup = toastBorder.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            toastGroup.interactable = false;

            toastRt.anchorMin = new Vector2(1f, 1f);
            toastRt.anchorMax = new Vector2(1f, 1f);
            toastRt.pivot = new Vector2(1f, 1f);
            toastRt.anchoredPosition = new Vector2(-28f, -226f);
            toastRt.sizeDelta = new Vector2(360f, 38f);

            UnityEngine.UI.VerticalLayoutGroup tbVlg = toastBorder.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            tbVlg.padding = new RectOffset(2, 2, 2, 2);
            tbVlg.childControlWidth = true;
            tbVlg.childControlHeight = true;

            UnityEngine.UI.VerticalLayoutGroup tiVlg = toastInner.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            tiVlg.padding = new RectOffset(14, 14, 6, 6);
            tiVlg.childControlWidth = true;
            tiVlg.childControlHeight = true;

            toastText = CreateTMPText(toastInner, "ToastText", "", 17f, FontStyles.Bold, PositiveGreenColor, TextAlignmentOptions.Right);
            toastRoot.SetActive(false);
        }

        private void BuildMiniGamePanel(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "LapidaryMiniGamePanel", out RectTransform borderRt, out RectTransform innerRt, PanelBgDeepColor, GoldBorderColor, 2f);
            miniGameRoot = borderObj;
            miniGameGroup = borderObj.AddComponent<CanvasGroup>();
            miniGameGroup.alpha = 0f;
            miniGameGroup.blocksRaycasts = false;
            miniGameGroup.interactable = false;

            borderRt.anchorMin = new Vector2(0.5f, 0f);
            borderRt.anchorMax = new Vector2(0.5f, 0f);
            borderRt.pivot = new Vector2(0.5f, 0f);
            borderRt.anchoredPosition = new Vector2(0f, 200f);
            borderRt.sizeDelta = new Vector2(560f, 152f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.ContentSizeFitter borderFitter = borderObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            borderFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            borderFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(20, 20, 14, 14);
            innerVlg.spacing = 8f;
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandWidth = true;
            innerVlg.childForceExpandHeight = false;

            // Header row
            GameObject headerRow = new GameObject("HeaderRow");
            headerRow.transform.SetParent(innerRt, false);
            UnityEngine.UI.HorizontalLayoutGroup hlg = headerRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            miniGameTitleText = CreateTMPText(headerRow.transform, "Title", "LAPIDARY STATION", 17f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            miniGameStatusText = CreateTMPText(headerRow.transform, "Status", "Ready", 16f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Right);

            // Progress bar
            GameObject progBgObj = new GameObject("ProgressBarBg");
            progBgObj.transform.SetParent(innerRt, false);
            UnityEngine.UI.Image progBg = progBgObj.AddComponent<UnityEngine.UI.Image>();
            progBg.sprite = roundedPanelSprite;
            progBg.type = UnityEngine.UI.Image.Type.Sliced;
            progBg.color = new Color(0.03f, 0.05f, 0.04f, 0.95f);
            progBg.raycastTarget = false;
            UnityEngine.UI.LayoutElement progLe = progBgObj.AddComponent<UnityEngine.UI.LayoutElement>();
            progLe.minHeight = 12f;
            progLe.preferredHeight = 12f;

            GameObject progFillObj = new GameObject("ProgressBarFill");
            progFillObj.transform.SetParent(progBgObj.transform, false);
            miniGameProgressFill = progFillObj.AddComponent<UnityEngine.UI.Image>();
            miniGameProgressFill.sprite = roundedPanelSprite;
            miniGameProgressFill.type = UnityEngine.UI.Image.Type.Filled;
            miniGameProgressFill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            miniGameProgressFill.fillOrigin = 0;
            miniGameProgressFill.fillAmount = 0f;
            miniGameProgressFill.color = JadeAccentColor;
            miniGameProgressFill.raycastTarget = false;
            RectTransform pfRt = progFillObj.GetComponent<RectTransform>();
            pfRt.anchorMin = Vector2.zero;
            pfRt.anchorMax = Vector2.one;
            pfRt.offsetMin = new Vector2(2f, 2f);
            pfRt.offsetMax = new Vector2(-2f, -2f);

            // Sweet-spot precision gauge bar
            GameObject gaugeBgObj = new GameObject("PrecisionGaugeBg");
            gaugeBgObj.transform.SetParent(innerRt, false);
            UnityEngine.UI.Image gaugeBg = gaugeBgObj.AddComponent<UnityEngine.UI.Image>();
            gaugeBg.sprite = roundedPanelSprite;
            gaugeBg.type = UnityEngine.UI.Image.Type.Sliced;
            gaugeBg.color = new Color(0.04f, 0.06f, 0.05f, 0.96f);
            gaugeBg.raycastTarget = false;
            UnityEngine.UI.LayoutElement gaugeLe = gaugeBgObj.AddComponent<UnityEngine.UI.LayoutElement>();
            gaugeLe.minHeight = 20f;
            gaugeLe.preferredHeight = 20f;

            GameObject sweetObj = new GameObject("SweetZone");
            sweetObj.transform.SetParent(gaugeBgObj.transform, false);
            UnityEngine.UI.Image sweetImg = sweetObj.AddComponent<UnityEngine.UI.Image>();
            sweetImg.sprite = roundedPanelSprite;
            sweetImg.type = UnityEngine.UI.Image.Type.Sliced;
            sweetImg.color = new Color(0.32f, 0.85f, 0.56f, 0.45f);
            sweetImg.raycastTarget = false;
            miniGameSweetZoneRt = sweetObj.GetComponent<RectTransform>();
            miniGameSweetZoneRt.anchorMin = new Vector2(0.3f, 0f);
            miniGameSweetZoneRt.anchorMax = new Vector2(0.75f, 1f);
            miniGameSweetZoneRt.offsetMin = new Vector2(0f, 2f);
            miniGameSweetZoneRt.offsetMax = new Vector2(0f, -2f);

            GameObject markerObj = new GameObject("GaugeMarker");
            markerObj.transform.SetParent(gaugeBgObj.transform, false);
            UnityEngine.UI.Image markerImg = markerObj.AddComponent<UnityEngine.UI.Image>();
            markerImg.sprite = roundedPanelSprite;
            markerImg.type = UnityEngine.UI.Image.Type.Sliced;
            markerImg.color = CreamTextColor;
            markerImg.raycastTarget = false;
            miniGameMarkerRt = markerObj.GetComponent<RectTransform>();
            miniGameMarkerRt.anchorMin = new Vector2(0f, 0f);
            miniGameMarkerRt.anchorMax = new Vector2(0f, 1f);
            miniGameMarkerRt.sizeDelta = new Vector2(6f, 4f);

            miniGameHintText = CreateTMPText(innerRt, "Hint", "", 15f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Center);
            miniGameHintText.richText = true;

            miniGameRoot.SetActive(false);
        }

        private void BuildAuctionBannerPanel(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "VipAuctionBanner", out RectTransform borderRt, out RectTransform innerRt, PanelBgDeepColor, GoldBorderColor, 2f);
            auctionBannerRoot = borderObj;
            auctionBannerBorder = borderObj.GetComponent<UnityEngine.UI.Image>();

            borderRt.anchorMin = new Vector2(0.5f, 1f);
            borderRt.anchorMax = new Vector2(0.5f, 1f);
            borderRt.pivot = new Vector2(0.5f, 1f);
            borderRt.anchoredPosition = new Vector2(0f, -24f);
            borderRt.sizeDelta = new Vector2(560f, 76f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(18, 18, 10, 10);
            innerVlg.spacing = 4f;
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandWidth = true;
            innerVlg.childForceExpandHeight = false;

            GameObject topRow = new GameObject("TopRow");
            topRow.transform.SetParent(innerRt, false);
            UnityEngine.UI.HorizontalLayoutGroup hlg = topRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            auctionHeaderText = CreateTMPText(topRow.transform, "AuctionHeader", "VIP JADE AUCTION", 14.5f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Left);
            auctionTimerText = CreateTMPText(topRow.transform, "AuctionTimer", "25s", 16f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Right);

            auctionDetailsText = CreateTMPText(innerRt, "AuctionDetails", "", 15.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            auctionDetailsText.richText = true;
            auctionDetailsText.textWrappingMode = TextWrappingModes.NoWrap;

            auctionBannerRoot.SetActive(false);
        }

        private void BuildWorldEventBannerPanel(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "WorldEventBanner", out RectTransform borderRt, out RectTransform innerRt, PanelBgDeepColor, JadeAccentColor, 2f);
            worldEventBannerRoot = borderObj;
            worldEventBannerRt = borderRt;
            worldEventBannerBorder = borderObj.GetComponent<UnityEngine.UI.Image>();

            borderRt.anchorMin = new Vector2(0.5f, 1f);
            borderRt.anchorMax = new Vector2(0.5f, 1f);
            borderRt.pivot = new Vector2(0.5f, 1f);
            borderRt.anchoredPosition = new Vector2(0f, -24f);
            borderRt.sizeDelta = new Vector2(580f, 68f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(16, 16, 8, 8);
            innerVlg.spacing = 3f;
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandWidth = true;
            innerVlg.childForceExpandHeight = false;

            GameObject topRow = new GameObject("EventTopRow");
            topRow.transform.SetParent(innerRt, false);
            UnityEngine.UI.HorizontalLayoutGroup hlg = topRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            worldEventHeaderText = CreateTMPText(topRow.transform, "EventHeader", "VALLEY EVENT", 14f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Left);
            worldEventTimerText = CreateTMPText(topRow.transform, "EventTimer", "90s", 15f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Right);

            worldEventDetailsText = CreateTMPText(innerRt, "EventDetails", "", 13.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            worldEventDetailsText.richText = true;
            worldEventDetailsText.textWrappingMode = TextWrappingModes.NoWrap;

            worldEventBannerRoot.SetActive(false);
        }

        private void BuildTutorialCardPanel(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "TutorialCardPanel", out RectTransform borderRt, out RectTransform innerRt, PanelBgDeepColor, GoldBorderColor, 2.5f);
            tutorialCardRoot = borderObj;
            tutorialCardRt = borderRt;

            borderRt.anchorMin = new Vector2(0.5f, 1f);
            borderRt.anchorMax = new Vector2(0.5f, 1f);
            borderRt.pivot = new Vector2(0.5f, 1f);
            borderRt.anchoredPosition = new Vector2(0f, -22f);
            borderRt.sizeDelta = new Vector2(560f, 120f);

            UnityEngine.UI.ContentSizeFitter fitter = borderObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(16, 16, 10, 10);
            innerVlg.spacing = 5f;
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandWidth = true;
            innerVlg.childForceExpandHeight = false;

            GameObject headerRow = new GameObject("TutorialHeaderRow");
            headerRow.transform.SetParent(innerRt, false);
            UnityEngine.UI.HorizontalLayoutGroup hlg = headerRow.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            tutorialBadgeText = CreateTMPText(headerRow.transform, "TutorialBadge", "GUIDE 1/9", 13f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Left);
            tutorialBadgeText.textWrappingMode = TextWrappingModes.NoWrap;

            tutorialTitleText = CreateTMPText(headerRow.transform, "TutorialTitle", "FORAGE A FREE BOULDER", 15f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            tutorialTitleText.textWrappingMode = TextWrappingModes.NoWrap;
            tutorialTitleText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

            TextMeshProUGUI skipHint = CreateTMPText(headerRow.transform, "SkipHint", "[F1] Skip", 12f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Right);
            skipHint.textWrappingMode = TextWrappingModes.NoWrap;

            tutorialBodyText = CreateTMPText(innerRt, "TutorialBody", "", 14f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            tutorialBodyText.richText = true;
            tutorialBodyText.textWrappingMode = TextWrappingModes.Normal;

            tutorialNavText = CreateTMPText(innerRt, "TutorialNav", "", 13.5f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Left);
            tutorialNavText.textWrappingMode = TextWrappingModes.NoWrap;

            tutorialCardRoot.SetActive(false);
        }

        private void BuildEmoteWheelPanel(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "EmoteWheelPanel", out RectTransform borderRt, out RectTransform innerRt, PanelBgDeepColor, GoldBorderColor, 2f);
            emoteWheelRoot = borderObj;

            borderRt.anchorMin = new Vector2(0.5f, 0f);
            borderRt.anchorMax = new Vector2(0.5f, 0f);
            borderRt.pivot = new Vector2(0.5f, 0f);
            borderRt.anchoredPosition = new Vector2(0f, 26f);
            borderRt.sizeDelta = new Vector2(720f, 54f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.ContentSizeFitter fitter = borderObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(24, 24, 10, 10);
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;

            TextMeshProUGUI emoteText = CreateTMPText(
                innerRt,
                "EmoteOptions",
                "<color=#88D9AA><b>EMOTES</b></color>   <color=#F2CB63><b>[1]</b></color> Wave   ·   <color=#F2CB63><b>[2]</b></color> Point   ·   <color=#F2CB63><b>[3]</b></color> Applaud   ·   <color=#F2CB63><b>[4]</b></color> Celebrate   ·   <color=#F2CB63><b>[G]</b></color> Close",
                16.5f,
                FontStyles.Bold,
                CreamTextColor,
                TextAlignmentOptions.Center
            );
            emoteText.richText = true;
            emoteText.textWrappingMode = TextWrappingModes.NoWrap;

            emoteWheelRoot.SetActive(false);
        }

        private void BuildShopFocusPanel(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "ShopFocusPanel", out RectTransform borderRt, out RectTransform innerRt, PanelBgDeepColor, GoldBorderColor, 2f);
            shopFocusRoot = borderObj;

            borderRt.anchorMin = new Vector2(0.5f, 0f);
            borderRt.anchorMax = new Vector2(0.5f, 0f);
            borderRt.pivot = new Vector2(0.5f, 0f);
            borderRt.anchoredPosition = new Vector2(0f, 26f);
            borderRt.sizeDelta = new Vector2(820f, 92f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.ContentSizeFitter fitter = borderObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(22, 22, 10, 10);
            innerVlg.spacing = 4f;
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;

            shopFocusTitleText = CreateTMPText(innerRt, "ShopFocusTitle", "BOULDER INSPECTION", 18f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Center);
            shopFocusTitleText.textWrappingMode = TextWrappingModes.NoWrap;

            shopFocusSubText = CreateTMPText(innerRt, "ShopFocusSub", "", 15.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Center);
            shopFocusSubText.richText = true;
            shopFocusSubText.textWrappingMode = TextWrappingModes.NoWrap;

            shopFocusHintText = CreateTMPText(innerRt, "ShopFocusHint", "", 14.5f, FontStyles.Bold, MutedTextColor, TextAlignmentOptions.Center);
            shopFocusHintText.richText = true;
            shopFocusHintText.textWrappingMode = TextWrappingModes.NoWrap;

            shopFocusRoot.SetActive(false);
        }

        private void BuildQuestTrackerPanel(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "QuestTrackerPanel", out RectTransform borderRt, out RectTransform innerRt, PanelBgColor, new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.72f), 1.5f);
            questTrackerRoot = borderObj;

            borderRt.anchorMin = new Vector2(0f, 1f);
            borderRt.anchorMax = new Vector2(0f, 1f);
            borderRt.pivot = new Vector2(0f, 1f);
            borderRt.anchoredPosition = new Vector2(24f, -108f);
            borderRt.sizeDelta = new Vector2(340f, 120f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.ContentSizeFitter fitter = borderObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(14, 14, 10, 10);
            innerVlg.spacing = 4f;
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandWidth = true;
            innerVlg.childForceExpandHeight = false;

            questExamHeaderText = CreateTMPText(innerRt, "ExamHeader", "PROMOTION EXAM", 13.5f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            questExamBodyText = CreateTMPText(innerRt, "ExamBody", "", 13f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            questExamBodyText.richText = true;
            questExamBodyText.lineSpacing = 3f;
            questExamBodyText.textWrappingMode = TextWrappingModes.Normal;

            GameObject sepObj = new GameObject("QuestDivider");
            sepObj.transform.SetParent(innerRt, false);
            UnityEngine.UI.Image sepImg = sepObj.AddComponent<UnityEngine.UI.Image>();
            sepImg.sprite = roundedPanelSprite;
            sepImg.color = new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.35f);
            sepImg.raycastTarget = false;
            UnityEngine.UI.LayoutElement sepLe = sepObj.AddComponent<UnityEngine.UI.LayoutElement>();
            sepLe.minHeight = 2f;
            sepLe.preferredHeight = 2f;

            questOrderHeaderText = CreateTMPText(innerRt, "OrderHeader", "CO-OP ORDER", 13f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Left);
            questOrderBodyText = CreateTMPText(innerRt, "OrderBody", "", 12.8f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Left);
            questOrderBodyText.richText = true;
            questOrderBodyText.textWrappingMode = TextWrappingModes.Normal;

            TextMeshProUGUI toggleHint = CreateTMPText(innerRt, "QuestHint", "[J] Quest Journal", 11.5f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Right);
            toggleHint.text = FormatKeyBadges("[J] Quest Journal");
            toggleHint.richText = true;

            questTrackerRoot.SetActive(false);
        }

        private void BuildToysStatusPanel(Transform parent)
        {
            GameObject borderObj = CreateFramedPanel(parent, "ToysStatusPanel", out RectTransform borderRt, out RectTransform innerRt, PanelBgColor, new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.72f), 1.5f);
            toysStatusRoot = borderObj;

            borderRt.anchorMin = new Vector2(0f, 0f);
            borderRt.anchorMax = new Vector2(0f, 0f);
            borderRt.pivot = new Vector2(0f, 0f);
            borderRt.anchoredPosition = new Vector2(24f, 24f);
            borderRt.sizeDelta = new Vector2(360f, 36f);

            UnityEngine.UI.VerticalLayoutGroup borderVlg = borderObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            borderVlg.padding = new RectOffset(2, 2, 2, 2);
            borderVlg.childControlWidth = true;
            borderVlg.childControlHeight = true;
            borderVlg.childForceExpandWidth = true;
            borderVlg.childForceExpandHeight = true;

            UnityEngine.UI.ContentSizeFitter fitter = borderObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.VerticalLayoutGroup innerVlg = innerRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            innerVlg.padding = new RectOffset(14, 14, 7, 7);
            innerVlg.childControlWidth = true;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandWidth = false;
            innerVlg.childForceExpandHeight = false;

            toysStatusText = CreateTMPText(innerRt, "ToysStatusText", "", 13.5f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            toysStatusText.richText = true;
            toysStatusText.textWrappingMode = TextWrappingModes.NoWrap;

            toysStatusRoot.SetActive(false);
        }

        private GameObject CreateFramedPanel(Transform parent, string name, out RectTransform outerRt, out RectTransform innerRt, Color bgColor, Color borderColor, float borderPx)
        {
            GameObject outer = new GameObject(name);
            outer.transform.SetParent(parent, false);
            outerRt = outer.AddComponent<RectTransform>();

            UnityEngine.UI.Image borderImg = outer.AddComponent<UnityEngine.UI.Image>();
            borderImg.sprite = roundedPanelSprite;
            borderImg.type = UnityEngine.UI.Image.Type.Sliced;
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;

            GameObject inner = new GameObject("Inner");
            inner.transform.SetParent(outer.transform, false);
            innerRt = inner.AddComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(borderPx, borderPx);
            innerRt.offsetMax = new Vector2(-borderPx, -borderPx);

            UnityEngine.UI.Image bgImg = inner.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = roundedPanelSprite;
            bgImg.type = UnityEngine.UI.Image.Type.Sliced;
            bgImg.color = bgColor;
            bgImg.raycastTarget = false;

            return outer;
        }

        private static TextMeshProUGUI CreateTMPText(Transform parent, string name, string initialText, float fontSize, FontStyles style, Color color, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = initialText;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.richText = true;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Sprite CreateRuntimeRoundedSprite()
        {
            const int size = 32;
            const int radius = 8;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Abs(x - (size - 1) * 0.5f) - ((size - 1) * 0.5f - radius);
                    float cy = Mathf.Abs(y - (size - 1) * 0.5f) - ((size - 1) * 0.5f - radius);
                    float dist = Mathf.Sqrt(Mathf.Max(cx, 0f) * Mathf.Max(cx, 0f) + Mathf.Max(cy, 0f) * Mathf.Max(cy, 0f)) - radius + 1f;
                    byte a = (byte)(Mathf.Clamp01(0.5f - dist) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }
}
