using System;
using SeekingForJade.Economy;
using SeekingForJade.Environment;
using SeekingForJade.Jade;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SeekingForJade.UI
{
    /// <summary>
    /// Lightweight right-side Admin / Presentation Demo Panel toggled with [F8].
    /// Designed for quick feature showcases (Fly Mode, Unlock Biomes/Stations, Spawn Jade Rarities, Cash, Time/Quota).
    /// </summary>
    public class AdminDemoPanel : MonoBehaviour
    {
        public static AdminDemoPanel Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.panelRoot != null && Instance.panelRoot.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private static readonly Color BgColor = new Color(0.06f, 0.10f, 0.08f, 0.94f);
        private static readonly Color GoldColor = new Color(0.82f, 0.675f, 0.275f, 0.95f);
        private static readonly Color JadeColor = new Color(0.32f, 0.85f, 0.56f, 1.0f);
        private static readonly Color CreamColor = new Color(0.98f, 0.94f, 0.85f, 1.0f);
        private static readonly Color MutedColor = new Color(0.75f, 0.78f, 0.73f, 1.0f);
        private static readonly Color BtnNormal = new Color(0.13f, 0.22f, 0.17f, 0.96f);
        private static readonly Color BtnActive = new Color(0.16f, 0.42f, 0.28f, 0.98f);
        private static readonly Color BtnDanger = new Color(0.38f, 0.14f, 0.12f, 0.96f);

        private GameObject panelRoot;
        private TextMeshProUGUI flyBtnLabel;
        private Image flyBtnBg;

        public static AdminDemoPanel EnsureExists()
        {
            if (Instance != null) return Instance;

            AdminDemoPanel existing = FindAnyObjectByType<AdminDemoPanel>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            GameObject go = new GameObject("AdminDemoPanel");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AdminDemoPanel>();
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
            BuildUI();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f8Key.wasPressedThisFrame)
            {
                if (GameMenuController.Instance != null && GameMenuController.Instance.CurrentState == MenuState.InGame)
                {
                    SetOpen(!IsOpen);
                }
            }
            else if (IsOpen && kb.escapeKey.wasPressedThisFrame)
            {
                SetOpen(false);
            }
        }

        public void SetOpen(bool open)
        {
            if (panelRoot == null) return;
            panelRoot.SetActive(open);

            if (open)
            {
                RefreshFlyButton();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (GameMenuController.Instance != null && GameMenuController.Instance.CurrentState == MenuState.InGame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void RefreshFlyButton()
        {
            bool flying = PlayerMovement.LocalInstance != null && PlayerMovement.LocalInstance.IsFlyMode;
            if (flyBtnLabel != null)
            {
                flyBtnLabel.text = flying ? "Fly Mode: ON  (Space/Ctrl/Shift)" : "Fly Mode: OFF";
            }
            if (flyBtnBg != null)
            {
                flyBtnBg.color = flying ? BtnActive : BtnNormal;
            }
        }

        // =========================================================================
        // ADMIN ACTIONS
        // =========================================================================

        private void ToggleFlyMode()
        {
            PlayerMovement pm = PlayerMovement.LocalInstance != null
                ? PlayerMovement.LocalInstance
                : FindAnyObjectByType<PlayerMovement>();
            if (pm == null) return;

            pm.SetFlyMode(!pm.IsFlyMode);
            RefreshFlyButton();
            GameHUD.EnsureExists().ShowToast(pm.IsFlyMode ? "Admin: Fly Mode ENABLED (WASD + Space/Ctrl + Shift)" : "Admin: Fly Mode OFF", true, 2.5f);
        }

        private void GrantCash(int amount)
        {
            PlayerWallet w = PlayerWallet.LocalInstance != null ? PlayerWallet.LocalInstance : FindAnyObjectByType<PlayerWallet>();
            if (w == null) return;
            w.ServerAddMoney(amount, "Admin Grant");
        }

        private void UnlockAllBiomes()
        {
            ValleyZoneManager vz = ValleyZoneManager.Instance != null ? ValleyZoneManager.Instance : FindAnyObjectByType<ValleyZoneManager>();
            if (vz == null) return;
            vz.ServerRestoreState(true, true, true);
            GameHUD.EnsureExists().ShowToast("Admin: All 4 Valley Biomes Unlocked!", true, 3.0f);
        }

        private void UnlockAllUpgradesAndStations()
        {
            WorkshopUpgradeStation ws = WorkshopUpgradeStation.Instance != null ? WorkshopUpgradeStation.Instance : FindAnyObjectByType<WorkshopUpgradeStation>();
            if (ws == null) return;
            ws.ServerRestoreUpgrades(true, true, true, 0xFFF);
            GameHUD.EnsureExists().ShowToast("Admin: All Craft Stations, Tools & Charms Unlocked!", true, 3.0f);
        }

        private void SetMaxRank()
        {
            PlayerProgression prog = PlayerProgression.LocalInstance != null ? PlayerProgression.LocalInstance : FindAnyObjectByType<PlayerProgression>();
            if (prog == null) return;
            prog.ServerRestoreProgression(Mathf.Max(15000, prog.LifetimeEarnings), Mathf.Max(25, prog.TotalSalesCount), Mathf.Max(10, prog.TotalCraftedCount));
            GameHUD.EnsureExists().ShowToast("Admin: Rank set to Jade Tycoon!", true, 3.0f);
        }

        private void SpawnRockInFront(JadeRarity rarity, bool asRelic = false)
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && !NetworkManager.Singleton.IsServer)
            {
                GameHUD.EnsureExists().ShowToast("Admin spawn requires Host/Server!", false, 2.5f);
                return;
            }

            Transform playerT = PlayerMovement.LocalInstance != null ? PlayerMovement.LocalInstance.transform : null;
            Vector3 spawnPos = playerT != null
                ? playerT.position + playerT.forward * 1.8f + Vector3.up * 1.2f
                : new Vector3(0f, 1.5f, 0f);

            RockData data = ProceduralRockGenerator.GetRockDataByName("HpakantRiverBoulder");
            if (data == null)
            {
                MiningPile pile = FindAnyObjectByType<MiningPile>();
                if (pile != null)
                {
                    data = ProceduralRockGenerator.GetRockDataByName("WhiteSaltBoulder");
                }
            }

            int seed = UnityEngine.Random.Range(100000, 999999);
            GameObject rockObj = ProceduralRockGenerator.CreateRockGameObject(data, seed, spawnPos);
            if (rockObj != null && rockObj.TryGetComponent<ProceduralRock>(out var rock))
            {
                if (asRelic)
                {
                    JadeDeityRelic relic = JadeRelicUtility.AllRelics[UnityEngine.Random.Range(0, JadeRelicUtility.AllRelics.Length)];
                    rock.ServerConfigureAsDeityRelic(relic);
                    GameHUD.EnsureExists().ShowToast($"Admin Spawned: {JadeRelicUtility.GetDisplayName(relic)}!", true, 2.5f);
                }
                else
                {
                    rock.ServerForceRarityForAdmin(rarity, 4.2f);
                    GameHUD.EnsureExists().ShowToast($"Admin Spawned: {JadeRarityUtility.GetDisplayName(rarity)} Boulder!", true, 2.5f);
                }
            }
        }

        private void ToggleDayNight()
        {
            DayNightCycleManager.Instance?.AdminToggleDayNight();
        }

        private void AdvanceDay()
        {
            DayNightCycleManager.Instance?.AdminAdvanceDay();
            GameHUD.EnsureExists().ShowToast($"Admin: Advanced to Day {DayNightCycleManager.Instance?.CurrentDayNumber}", true, 2.5f);
        }

        private void TeleportToEscapeMinecart()
        {
            UnlockAllBiomes();
            PlayerMovement pm = PlayerMovement.LocalInstance != null
                ? PlayerMovement.LocalInstance
                : FindAnyObjectByType<PlayerMovement>();
            if (pm == null) return;

            bool hadController = pm.TryGetComponent<CharacterController>(out var cc) && cc.enabled;
            if (hadController) cc.enabled = false;
            pm.transform.position = EscapeMinecartStation.StationWorldPosition + new Vector3(-2.6f, 0.25f, 0f);
            if (hadController) cc.enabled = true;
            SetOpen(false);
            GameHUD.EnsureExists().ShowToast("Admin: Teleported to Old Mine Escape Cart!", true, 3.0f);
        }

        private void DemoQuotaFail()
        {
            SetOpen(false);
            DayNightCycleManager.Instance?.AdminTriggerQuotaFailDemo();
        }

        // =========================================================================
        // UI CONSTRUCTION
        // =========================================================================

        private void BuildUI()
        {
            GameObject canvasObj = new GameObject("AdminDemoCanvas");
            canvasObj.transform.SetParent(transform, false);

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            panelRoot = new GameObject("AdminPanelRoot");
            panelRoot.transform.SetParent(canvasObj.transform, false);

            RectTransform rt = panelRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-20f, 0f);
            rt.sizeDelta = new Vector2(310f, 760f);

            Image borderImg = panelRoot.AddComponent<Image>();
            borderImg.color = GoldColor;

            VerticalLayoutGroup wrapVlg = panelRoot.AddComponent<VerticalLayoutGroup>();
            wrapVlg.padding = new RectOffset(2, 2, 2, 2);
            wrapVlg.childControlWidth = true;
            wrapVlg.childControlHeight = true;

            ContentSizeFitter fitter = panelRoot.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject innerObj = new GameObject("Inner");
            innerObj.transform.SetParent(panelRoot.transform, false);
            Image innerBg = innerObj.AddComponent<Image>();
            innerBg.color = BgColor;

            VerticalLayoutGroup vlg = innerObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 12, 12);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Transform parent = innerObj.transform;

            AddLabel(parent, "ADMIN DEMO PANEL  [F8]", 16f, FontStyles.Bold, GoldColor);
            AddLabel(parent, "Press [F8] or [Esc] to close", 11.5f, FontStyles.Normal, MutedColor);

            AddSection(parent, "MOVEMENT");
            CreateBtn(parent, "Fly Mode: OFF", BtnNormal, out flyBtnLabel, out flyBtnBg, ToggleFlyMode);

            AddSection(parent, "MONEY & PROGRESSION");
            CreateRowButtons(parent, "+$1,000", () => GrantCash(1000), "+$100,000", () => GrantCash(100000));
            CreateBtn(parent, "Unlock All 4 Biomes", BtnNormal, out _, out _, UnlockAllBiomes);
            CreateBtn(parent, "Unlock All Stations & Upgrades", BtnNormal, out _, out _, UnlockAllUpgradesAndStations);
            CreateBtn(parent, "Max Rank (Jade Tycoon)", BtnNormal, out _, out _, SetMaxRank);

            AddSection(parent, "SPAWN BOULDER IN FRONT");
            CreateRowButtons(parent, "Bean Green", () => SpawnRockInFront(JadeRarity.BeanGreen), "Apple Green", () => SpawnRockInFront(JadeRarity.AppleGreen));
            CreateRowButtons(parent, "Lavender", () => SpawnRockInFront(JadeRarity.Lavender), "Imperial Glass", () => SpawnRockInFront(JadeRarity.ImperialGlass));
            CreateRowButtons(parent, "Celestial", () => SpawnRockInFront(JadeRarity.CelestialEmerald), "Deity Relic", () => SpawnRockInFront(JadeRarity.CelestialEmerald, true));

            AddSection(parent, "TIME & QUOTA");
            CreateRowButtons(parent, "Day / Night", ToggleDayNight, "+1 Day", AdvanceDay);
            CreateBtn(parent, "Teleport to Escape Minecart", BtnActive, out _, out _, TeleportToEscapeMinecart);
            CreateBtn(parent, "Trigger Quota Fail (Demo)", BtnDanger, out _, out _, DemoQuotaFail);

            panelRoot.SetActive(false);
        }

        private static void AddSection(Transform parent, string title)
        {
            GameObject go = new GameObject($"Sec_{title}");
            go.transform.SetParent(parent, false);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 20f;
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = title;
            tmp.fontSize = 11.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = JadeColor;
            tmp.alignment = TextAlignmentOptions.BottomLeft;
        }

        private static void AddLabel(Transform parent, string text, float size, FontStyles style, Color color)
        {
            GameObject go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Left;
        }

        private static void CreateRowButtons(Transform parent, string labelA, Action onA, string labelB, Action onB)
        {
            GameObject row = new GameObject("BtnRow");
            row.transform.SetParent(parent, false);
            LayoutElement rowLe = row.AddComponent<LayoutElement>();
            rowLe.preferredHeight = 32f;

            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            CreateBtn(row.transform, labelA, BtnNormal, out _, out _, onA, 32f);
            CreateBtn(row.transform, labelB, BtnNormal, out _, out _, onB, 32f);
        }

        private static void CreateBtn(Transform parent, string text, Color bgColor, out TextMeshProUGUI labelOut, out Image bgOut, Action onClick, float height = 32f)
        {
            GameObject go = new GameObject($"Btn_{text}");
            go.transform.SetParent(parent, false);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.flexibleWidth = 1f;

            Image bg = go.AddComponent<Image>();
            bg.color = bgColor;
            bgOut = bg;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(() => onClick?.Invoke());

            GameObject txtObj = new GameObject("Text");
            txtObj.transform.SetParent(go.transform, false);
            RectTransform trt = txtObj.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(6f, 2f);
            trt.offsetMax = new Vector2(-6f, -2f);

            TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 12.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = CreamColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            labelOut = tmp;
        }
    }
}
