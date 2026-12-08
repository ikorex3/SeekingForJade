using System;
using System.Collections.Generic;
using SeekingForJade.Audio;
using SeekingForJade.Core;
using SeekingForJade.Economy;
using SeekingForJade.Environment;
using SeekingForJade.Jade;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace SeekingForJade.UI
{
    public enum MenuState
    {
        MainMenu,
        NewGame,
        LoadGame,
        JoinMultiplayer,
        Settings,
        ControlsGuide,
        Compendium,
        PauseMenu,
        InGame
    }

    /// <summary>
    /// Unified cozy emerald-and-gold uGUI + TextMeshPro menu controller for SeekingForJade.
    /// Provides Main Menu, New/Load Game slots, Join Multiplayer, Settings, Controls Guide, and [Esc] Pause Menu.
    /// </summary>
    public class GameMenuController : MonoBehaviour
    {
        public static GameMenuController Instance { get; private set; }
        public static bool IsGameplayBlocked => Instance != null && Instance.CurrentState != MenuState.InGame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        // Cozy Jade Bazaar Color Palette (aligned with GameHUD)
        private static readonly Color PanelBgColor = new Color(0.086f, 0.133f, 0.110f, 0.94f);      // #16221C
        private static readonly Color PanelBgDeepColor = new Color(0.055f, 0.086f, 0.071f, 0.96f);  // #0E1612
        private static readonly Color CardInsetColor = new Color(0.110f, 0.168f, 0.137f, 0.90f);    // #1C2B23
        private static readonly Color GoldBorderColor = new Color(0.820f, 0.675f, 0.275f, 0.95f);   // #D1AC46
        private static readonly Color JadeAccentColor = new Color(0.320f, 0.850f, 0.560f, 1.00f);   // #52D98F
        private static readonly Color CreamTextColor = new Color(0.984f, 0.941f, 0.851f, 1.00f);    // #FBF0D9
        private static readonly Color MutedTextColor = new Color(0.760f, 0.780f, 0.730f, 1.00f);    // #C2C7BA
        private static readonly Color WarningRedColor = new Color(0.960f, 0.420f, 0.280f, 1.00f);   // #F56B47
        private static readonly Color PositiveGreenColor = new Color(0.430f, 0.920f, 0.510f, 1.00f);// #6EEB82

        private static readonly Color PrimaryBtnNormal = new Color(0.145f, 0.345f, 0.235f, 0.96f);
        private static readonly Color SecondaryBtnNormal = new Color(0.118f, 0.176f, 0.145f, 0.95f);
        private static readonly Color DangerBtnNormal = new Color(0.340f, 0.125f, 0.110f, 0.95f);

        [Header("Optional Pre-Built Assets")]
        [SerializeField] private Sprite roundedPanelSprite;

        public MenuState CurrentState { get; private set; } = MenuState.MainMenu;

        private Canvas menuCanvas;
        private UnityEngine.UI.Image backdropScrim;
        private AudioSource uiAudioSource;
        private AudioClip uiClickClip;

        // Top-level panels
        private GameObject mainMenuPanel;
        private GameObject newGamePanel;
        private GameObject loadGamePanel;
        private GameObject joinPanel;
        private GameObject settingsPanel;
        private GameObject controlsPanel;
        private GameObject compendiumPanel;
        private GameObject pausePanel;

        // Main Menu dynamic elements
        private GameObject continueButtonObj;
        private TextMeshProUGUI continueButtonLabel;
        private TextMeshProUGUI loadButtonLabel;
        private TextMeshProUGUI mainStatusText;

        // New Game controls
        private TMP_InputField newSaveNameInput;
        private TMP_InputField newHostPortInput;
        private UnityEngine.UI.Image[] modeButtonImages;
        private int selectedStartingModeIndex = 0;
        private TextMeshProUGUI newGameErrorText;

        // Load Game controls
        private TextMeshProUGUI loadHeaderCountText;
        private Transform loadListContent;
        private GameObject loadEmptyStateObj;
        private string pendingDeleteSlotId = null;

        // Join Multiplayer controls
        private TMP_InputField joinIpInput;
        private TMP_InputField joinPortInput;
        private TextMeshProUGUI joinStatusText;
        private GameObject joinConnectBtnObj;
        private GameObject joinCancelBtnObj;

        // Settings controls
        private MenuState settingsReturnState = MenuState.MainMenu;
        private MenuState controlsReturnState = MenuState.MainMenu;
        private MenuState compendiumReturnState = MenuState.PauseMenu;

        // Compendium labels
        private TextMeshProUGUI compendiumOriginsText;
        private TextMeshProUGUI compendiumRaritiesText;
        private TextMeshProUGUI compendiumFormsText;
        private TextMeshProUGUI compendiumModifiersText;
        private TextMeshProUGUI compendiumRelicsText;
        private TextMeshProUGUI compendiumRecordsText;
        private UnityEngine.UI.Slider masterVolSlider;
        private TextMeshProUGUI masterVolValText;
        private UnityEngine.UI.Slider ambientVolSlider;
        private TextMeshProUGUI ambientVolValText;
        private UnityEngine.UI.Slider sfxVolSlider;
        private TextMeshProUGUI sfxVolValText;
        private UnityEngine.UI.Slider sensSlider;
        private TextMeshProUGUI sensValText;
        private UnityEngine.UI.Slider fovSlider;
        private TextMeshProUGUI fovValText;
        private UnityEngine.UI.Image invertYBtnBg;
        private TextMeshProUGUI invertYBtnText;
        private TextMeshProUGUI resValueText;
        private TextMeshProUGUI displayModeValueText;
        private TextMeshProUGUI qualityValueText;
        private UnityEngine.UI.Image vsyncBtnBg;
        private TextMeshProUGUI vsyncBtnText;
        private int pendingResIndex = 0;
        private int pendingDisplayModeIndex = 0;
        private int pendingQualityIndex = 0;
        private TextMeshProUGUI voiceStatusHintText;
        private TextMeshProUGUI micDeviceValueText;
        private UnityEngine.UI.Image voiceModeBtnBg;
        private TextMeshProUGUI voiceModeBtnText;
        private UnityEngine.UI.Slider voiceInputVolSlider;
        private TextMeshProUGUI voiceInputVolValText;
        private UnityEngine.UI.Slider voiceOutputVolSlider;
        private TextMeshProUGUI voiceOutputVolValText;
        private int pendingMicDeviceIndex = 0;
        private bool voiceEventSubscribed = false;
        private bool isPopulatingSettingsUi = false;

        // Pause Menu dynamic controls
        private TextMeshProUGUI pauseSessionInfoText;
        private GameObject pauseSaveButtonObj;
        private TextMeshProUGUI pauseStatusText;

        // Session lifecycle tracking
        private bool isStartingHost = false;
        private bool isConnectingClient = false;
        private float connectTimer = 0f;
        private float sessionPlayTimeAccumulator = 0f;
        private float autoSaveTimer = 0f;
        private int lastObservedPlayerCount = -1;
        private bool lastWasHost = false;
        private bool suppressSessionBadgeDirty = false;
        private readonly List<GameObject> spawnedSaveRows = new List<GameObject>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            GameSettingsManager.EnsureLoaded();
            EnsureEventSystemExists();

            if (roundedPanelSprite == null)
            {
                roundedPanelSprite = CreateRuntimeRoundedSprite();
            }

            SetupUiAudio();
            BuildMenuHierarchy();
        }

        private void Start()
        {
            GameHUD.EnsureExists().SetHudVisible(false);
            SetMenuState(MenuState.MainMenu);
        }

        private void OnDestroy()
        {
            if (voiceEventSubscribed && ProximityVoiceManager.Instance != null)
            {
                ProximityVoiceManager.Instance.OnVoiceStateChanged -= HandleVoiceStateUpdated;
                voiceEventSubscribed = false;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            HandleNetworkTransitions();
            HandleAutoSaveAndBadge();
            HandleEscapeInput();
            HandleCompendiumHotkey();
        }

        public void SetMenuState(MenuState newState)
        {
            CurrentState = newState;

            if (mainMenuPanel != null) mainMenuPanel.SetActive(newState == MenuState.MainMenu);
            if (newGamePanel != null) newGamePanel.SetActive(newState == MenuState.NewGame);
            if (loadGamePanel != null) loadGamePanel.SetActive(newState == MenuState.LoadGame);
            if (joinPanel != null) joinPanel.SetActive(newState == MenuState.JoinMultiplayer);
            if (settingsPanel != null) settingsPanel.SetActive(newState == MenuState.Settings);
            if (controlsPanel != null) controlsPanel.SetActive(newState == MenuState.ControlsGuide);
            if (compendiumPanel != null) compendiumPanel.SetActive(newState == MenuState.Compendium);
            if (pausePanel != null) pausePanel.SetActive(newState == MenuState.PauseMenu);

            bool inGame = newState == MenuState.InGame;
            if (backdropScrim != null)
            {
                backdropScrim.gameObject.SetActive(!inGame);
                backdropScrim.color = newState == MenuState.MainMenu
                    ? new Color(0.03f, 0.05f, 0.04f, 0.24f)
                    : new Color(0.03f, 0.05f, 0.04f, 0.66f);
            }

            GameHUD hud = GameHUD.EnsureExists();
            hud.SetHudVisible(inGame);

            if (inGame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                if (EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (newState == MenuState.MainMenu) RefreshMainMenuSummary();
            else if (newState == MenuState.NewGame) PrepareNewGamePanel();
            else if (newState == MenuState.LoadGame) RefreshLoadGameList();
            else if (newState == MenuState.JoinMultiplayer) RefreshJoinPanel();
            else if (newState == MenuState.Settings)
            {
                if (!voiceEventSubscribed && ProximityVoiceManager.Instance != null)
                {
                    ProximityVoiceManager.Instance.OnVoiceStateChanged += HandleVoiceStateUpdated;
                    voiceEventSubscribed = true;
                }
                PopulateSettingsControls();
            }
            else if (newState == MenuState.PauseMenu) RefreshPauseMenu();
            else if (newState == MenuState.Compendium) RefreshCompendiumPanel();
        }

        public void ResumeGame()
        {
            PlayClick();
            NetworkManager nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening)
            {
                SetMenuState(MenuState.InGame);
            }
        }

        public void ReturnToMainMenu()
        {
            PlayClick();
            NetworkManager nm = NetworkManager.Singleton;
            if (nm != null && nm.IsHost && SaveSlotManager.HasActiveSave)
            {
                SaveSlotManager.SaveCurrentWorldState(sessionPlayTimeAccumulator);
                sessionPlayTimeAccumulator = 0f;
            }

            isStartingHost = false;
            isConnectingClient = false;
            connectTimer = 0f;

            if (nm != null && nm.IsListening)
            {
                nm.Shutdown();
            }

            SaveSlotManager.ClearActiveSession();
            LobbyCameraController.SetLocalPlayerPresent(false);
            LobbyCameraController.RefreshActiveState();

            GameHUD hud = GameHUD.EnsureExists();
            hud.SetSessionBadge("");
            hud.SetVoiceStatus("", Color.white, false);
            hud.SetHudVisible(false);

            SetMenuState(MenuState.MainMenu);
        }

        public void QuitGame()
        {
            PlayClick();
            NetworkManager nm = NetworkManager.Singleton;
            if (nm != null && nm.IsHost && SaveSlotManager.HasActiveSave)
            {
                SaveSlotManager.SaveCurrentWorldState(sessionPlayTimeAccumulator);
                sessionPlayTimeAccumulator = 0f;
            }

            if (nm != null && nm.IsListening)
            {
                nm.Shutdown();
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void StartNewGameHost(string saveName, int modeIndex, ushort port = 7777)
        {
            int startingCash = modeIndex == 1 ? 350 : (modeIndex == 2 ? 75 : 150);
            string modeLabel = modeIndex == 1 ? "Artisan" : (modeIndex == 2 ? "Hardcore" : "Standard");

            SaveSlotManager.CreateNewSave(saveName, startingCash, modeLabel);
            StartHostSession(port);
        }

        public void LoadAndStartHost(string slotId, ushort port = 7777)
        {
            if (!SaveSlotManager.SelectExistingSave(slotId))
            {
                SetMainStatus("Could not read that save file.", true);
                return;
            }

            StartHostSession(port);
        }

        private void StartHostSession(ushort port)
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null)
            {
                SetMainStatus("NetworkManager not found in scene.", true);
                return;
            }

            if (nm.IsListening)
            {
                nm.Shutdown();
            }

            if (nm.TryGetComponent<UnityTransport>(out var transport))
            {
                transport.SetConnectionData("127.0.0.1", port, "0.0.0.0");
            }

            sessionPlayTimeAccumulator = 0f;
            autoSaveTimer = 0f;
            lastObservedPlayerCount = -1;
            isConnectingClient = false;

            if (!nm.StartHost())
            {
                SetMainStatus($"Failed to start Host on port {port}.", true);
                return;
            }

            isStartingHost = true;
            SetMainStatus($"Starting Host on port {port}...", false);
        }

        private void StartClientJoin(string ip, ushort port)
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null)
            {
                SetJoinStatus("NetworkManager not found in scene.", true);
                return;
            }

            if (nm.IsListening)
            {
                nm.Shutdown();
            }

            string cleanIp = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
            if (nm.TryGetComponent<UnityTransport>(out var transport))
            {
                transport.SetConnectionData(cleanIp, port);
            }

            SaveSlotManager.ClearActiveSession();
            isStartingHost = false;

            if (!nm.StartClient())
            {
                SetJoinStatus($"Could not initiate connection to {cleanIp}:{port}.", true);
                return;
            }

            isConnectingClient = true;
            connectTimer = 0f;
            RefreshJoinPanel();
            SetJoinStatus($"Connecting to {cleanIp}:{port}...", false);
        }

        private void CancelClientJoin()
        {
            PlayClick();
            NetworkManager nm = NetworkManager.Singleton;
            if (nm != null && nm.IsListening)
            {
                nm.Shutdown();
            }
            isConnectingClient = false;
            connectTimer = 0f;
            RefreshJoinPanel();
            SetJoinStatus("Connection cancelled.", false);
        }

        private void HandleNetworkTransitions()
        {
            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null) return;

            if (isStartingHost)
            {
                if (!nm.IsListening)
                {
                    isStartingHost = false;
                    SetMainStatus("Host stopped unexpectedly.", true);
                    return;
                }

                if (nm.LocalClient != null && nm.LocalClient.PlayerObject != null)
                {
                    isStartingHost = false;
                    SaveSlotManager.ApplyLoadedSaveToServerWorld();
                    LobbyCameraController.SetLocalPlayerPresent(true);
                    LobbyCameraController.RefreshActiveState();

                    lastWasHost = true;
                    lastObservedPlayerCount = nm.ConnectedClientsIds.Count;
                    UpdateSessionBadge(true, lastObservedPlayerCount);
                    SetMenuState(MenuState.InGame);
                }
                return;
            }

            if (isConnectingClient)
            {
                connectTimer += Time.unscaledDeltaTime;
                if (!nm.IsListening && !nm.IsClient)
                {
                    isConnectingClient = false;
                    RefreshJoinPanel();
                    SetJoinStatus("Disconnected or host refused connection.", true);
                    return;
                }

                if (nm.LocalClient != null && nm.LocalClient.PlayerObject != null)
                {
                    isConnectingClient = false;
                    LobbyCameraController.SetLocalPlayerPresent(true);
                    LobbyCameraController.RefreshActiveState();

                    lastWasHost = false;
                    lastObservedPlayerCount = 1;
                    UpdateSessionBadge(false, 1);
                    SetMenuState(MenuState.InGame);
                    return;
                }

                if (connectTimer >= 10f)
                {
                    nm.Shutdown();
                    isConnectingClient = false;
                    RefreshJoinPanel();
                    SetJoinStatus("Connection timed out after 10 seconds.", true);
                }
                return;
            }

            if ((CurrentState == MenuState.InGame || CurrentState == MenuState.PauseMenu ||
                 (CurrentState == MenuState.Settings && settingsReturnState == MenuState.PauseMenu) ||
                 (CurrentState == MenuState.ControlsGuide && controlsReturnState == MenuState.PauseMenu))
                && !nm.IsListening)
            {
                // Lost network session while in-game
                SaveSlotManager.ClearActiveSession();
                LobbyCameraController.SetLocalPlayerPresent(false);
                LobbyCameraController.RefreshActiveState();
                GameHUD hud = GameHUD.EnsureExists();
                hud.SetSessionBadge("");
                hud.SetVoiceStatus("", Color.white, false);
                SetMenuState(MenuState.MainMenu);
                SetMainStatus("Disconnected from session.", true);
            }
        }

        private void HandleAutoSaveAndBadge()
        {
            if (CurrentState != MenuState.InGame && CurrentState != MenuState.PauseMenu) return;

            NetworkManager nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening) return;

            if (nm.IsHost)
            {
                sessionPlayTimeAccumulator += Time.unscaledDeltaTime;
                autoSaveTimer += Time.unscaledDeltaTime;

                if (autoSaveTimer >= 60f && SaveSlotManager.HasActiveSave)
                {
                    autoSaveTimer = 0f;
                    SaveSlotManager.SaveCurrentWorldState(sessionPlayTimeAccumulator);
                    sessionPlayTimeAccumulator = 0f;
                }

                int count = nm.ConnectedClientsIds.Count;
                if (count != lastObservedPlayerCount || !lastWasHost)
                {
                    lastWasHost = true;
                    lastObservedPlayerCount = count;
                    UpdateSessionBadge(true, count);
                }
            }
        }

        private void HandleEscapeInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

            switch (CurrentState)
            {
                case MenuState.InGame:
                    if (SeekingForJade.Player.ShopCameraController.IsInShopFocus)
                    {
                        SeekingForJade.Player.ShopCameraController.LocalInstance.ExitShopFocus();
                        return;
                    }
                    SetMenuState(MenuState.PauseMenu);
                    break;
                case MenuState.PauseMenu:
                    ResumeGame();
                    break;
                case MenuState.Settings:
                    PlayClick();
                    SetMenuState(settingsReturnState);
                    break;
                case MenuState.ControlsGuide:
                    PlayClick();
                    SetMenuState(controlsReturnState);
                    break;
                case MenuState.Compendium:
                    PlayClick();
                    SetMenuState(compendiumReturnState);
                    break;
                case MenuState.NewGame:
                case MenuState.LoadGame:
                    PlayClick();
                    SetMenuState(MenuState.MainMenu);
                    break;
                case MenuState.JoinMultiplayer:
                    if (isConnectingClient) CancelClientJoin();
                    else { PlayClick(); SetMenuState(MenuState.MainMenu); }
                    break;
            }
        }

        private void HandleCompendiumHotkey()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.cKey.wasPressedThisFrame) return;

            if (CurrentState == MenuState.InGame)
            {
                if (SeekingForJade.Player.ShopCameraController.IsInShopFocus) return;
                PlayClick();
                compendiumReturnState = MenuState.InGame;
                SetMenuState(MenuState.Compendium);
            }
            else if (CurrentState == MenuState.Compendium)
            {
                PlayClick();
                SetMenuState(compendiumReturnState);
            }
        }

        private void UpdateSessionBadge(bool isHost, int playerCount)
        {
            if (suppressSessionBadgeDirty) return;

            GameHUD hud = GameHUD.EnsureExists();
            if (isHost)
            {
                string saveTitle = SaveSlotManager.ActiveSave != null ? SaveSlotManager.ActiveSave.saveName : "Host";
                string pLabel = playerCount == 1 ? "1 Player" : $"{playerCount} Players";
                hud.SetSessionBadge($"Host · {saveTitle} · {pLabel}  |  [Esc] Menu");
            }
            else
            {
                hud.SetSessionBadge("Client Connected  |  [Esc] Menu");
            }
        }

        private void EnsureEventSystemExists()
        {
            EventSystem es = EventSystem.current;
            if (es == null)
            {
                es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            }

            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<EventSystem>();
            }

            StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
            if (legacy != null)
            {
                legacy.enabled = false;
            }

            if (es.GetComponent<InputSystemUIInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void SetupUiAudio()
        {
            uiAudioSource = GetComponent<AudioSource>();
            if (uiAudioSource == null)
            {
                uiAudioSource = gameObject.AddComponent<AudioSource>();
            }
            uiAudioSource.spatialBlend = 0f;
            uiAudioSource.playOnAwake = false;
            uiClickClip = CreateUiClickClip();
        }

        private void PlayClick()
        {
            if (uiAudioSource != null && uiClickClip != null)
            {
                uiAudioSource.PlayOneShot(uiClickClip, Mathf.Clamp01(GameSettingsManager.SfxVolume) * 0.45f);
            }
        }

        // =========================================================================
        // UI HIERARCHY CONSTRUCTION
        // =========================================================================

        private void BuildMenuHierarchy()
        {
            GameObject canvasObj = new GameObject("GameMenuCanvas");
            canvasObj.transform.SetParent(transform, false);

            menuCanvas = canvasObj.AddComponent<Canvas>();
            menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            menuCanvas.sortingOrder = 100;

            UnityEngine.UI.CanvasScaler scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // Backdrop Scrim
            GameObject scrimObj = new GameObject("BackdropScrim");
            scrimObj.transform.SetParent(canvasObj.transform, false);
            RectTransform scrimRt = scrimObj.AddComponent<RectTransform>();
            scrimRt.anchorMin = Vector2.zero;
            scrimRt.anchorMax = Vector2.one;
            scrimRt.offsetMin = Vector2.zero;
            scrimRt.offsetMax = Vector2.zero;
            backdropScrim = scrimObj.AddComponent<UnityEngine.UI.Image>();
            backdropScrim.color = new Color(0.03f, 0.05f, 0.04f, 0.30f);
            backdropScrim.raycastTarget = true;

            BuildMainMenuPanel(canvasObj.transform);
            BuildNewGamePanel(canvasObj.transform);
            BuildLoadGamePanel(canvasObj.transform);
            BuildJoinPanel(canvasObj.transform);
            BuildSettingsPanel(canvasObj.transform);
            BuildControlsPanel(canvasObj.transform);
            BuildCompendiumPanel(canvasObj.transform);
            BuildPausePanel(canvasObj.transform);
        }

        private void BuildMainMenuPanel(Transform parent)
        {
            mainMenuPanel = CreateFramedCard(parent, "MainMenuPanel", out RectTransform rt, out RectTransform inner, 460f, 640f, PanelBgDeepColor, GoldBorderColor, 2.5f);
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(72f, 0f);

            UnityEngine.UI.ContentSizeFitter fitter = mainMenuPanel.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            UnityEngine.UI.VerticalLayoutGroup vlg = ConfigureInnerVlg(inner, new RectOffset(28, 28, 28, 24), 11f);

            TextMeshProUGUI title = CreateTMPText(inner, "TitleText", "SEEKING FOR JADE", 34f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            title.textWrappingMode = TextWrappingModes.NoWrap;

            TextMeshProUGUI subtitle = CreateTMPText(inner, "SubtitleText", "Hpakant Jade Bazaar · Co-op Lapidary Sim", 16f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Left);
            CreateDivider(inner, 2f);

            continueButtonObj = CreateButton(inner, "ContinueButton", "Continue Workshop", PrimaryBtnNormal, GoldBorderColor, 48f, out continueButtonLabel, () =>
            {
                PlayClick();
                var recent = SaveSlotManager.GetMostRecentSave();
                if (recent != null)
                {
                    LoadAndStartHost(recent.slotId);
                }
            });

            CreateButton(inner, "NewGameButton", "New Game", PrimaryBtnNormal, GoldBorderColor, 48f, out _, () =>
            {
                PlayClick();
                SetMenuState(MenuState.NewGame);
            });

            CreateButton(inner, "LoadGameButton", "Load Game", SecondaryBtnNormal, GoldBorderColor, 46f, out loadButtonLabel, () =>
            {
                PlayClick();
                SetMenuState(MenuState.LoadGame);
            });

            CreateButton(inner, "JoinButton", "Join Multiplayer", SecondaryBtnNormal, GoldBorderColor, 46f, out _, () =>
            {
                PlayClick();
                SetMenuState(MenuState.JoinMultiplayer);
            });

            CreateButton(inner, "SettingsButton", "Settings", SecondaryBtnNormal, GoldBorderColor, 46f, out _, () =>
            {
                PlayClick();
                settingsReturnState = MenuState.MainMenu;
                SetMenuState(MenuState.Settings);
            });

            CreateButton(inner, "ControlsButton", "Controls & Guide", SecondaryBtnNormal, GoldBorderColor, 46f, out _, () =>
            {
                PlayClick();
                controlsReturnState = MenuState.MainMenu;
                SetMenuState(MenuState.ControlsGuide);
            });

            CreateButton(inner, "QuitButton", "Quit Game", DangerBtnNormal, new Color(0.82f, 0.36f, 0.28f, 0.9f), 44f, out _, QuitGame);

            mainStatusText = CreateTMPText(inner, "MainStatusText", "", 14f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Left);
            mainStatusText.textWrappingMode = TextWrappingModes.Normal;
            mainStatusText.gameObject.SetActive(false);
        }

        private void BuildNewGamePanel(Transform parent)
        {
            newGamePanel = CreateFramedCard(parent, "NewGamePanel", out RectTransform rt, out RectTransform inner, 580f, 440f, PanelBgDeepColor, GoldBorderColor, 2.5f);
            CenterRect(rt);
            AddPreferredVerticalFitter(newGamePanel);

            ConfigureInnerVlg(inner, new RectOffset(28, 28, 26, 24), 14f);

            CreateTMPText(inner, "Header", "CREATE NEW WORKSHOP", 24f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            CreateDivider(inner, 2f);

            CreateTMPText(inner, "NameLabel", "Workshop / Save Name", 15f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            newSaveNameInput = CreateInputField(inner, "SaveNameInput", "Enter workshop name...", TMP_InputField.ContentType.Standard, 44f);

            CreateTMPText(inner, "ModeLabel", "Starting Mode", 15f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            GameObject modeRow = CreateHorizontalRow(inner, "ModeRow", 10f, 44f);
            modeButtonImages = new UnityEngine.UI.Image[3];
            string[] modeLabels = { "Standard ($150)", "Artisan ($350)", "Hardcore ($75)" };
            for (int i = 0; i < 3; i++)
            {
                int capturedIdx = i;
                GameObject btnObj = CreateButton(modeRow.transform, $"ModeBtn_{i}", modeLabels[i], SecondaryBtnNormal, GoldBorderColor, 44f, out _, () =>
                {
                    PlayClick();
                    SelectStartingMode(capturedIdx);
                });
                UnityEngine.UI.LayoutElement le = btnObj.GetComponent<UnityEngine.UI.LayoutElement>();
                le.flexibleWidth = 1f;
                modeButtonImages[i] = btnObj.GetComponent<UnityEngine.UI.Button>().targetGraphic as UnityEngine.UI.Image;
            }

            CreateTMPText(inner, "PortLabel", "Host Port (NGO UDP)", 15f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            newHostPortInput = CreateInputField(inner, "HostPortInput", "7777", TMP_InputField.ContentType.IntegerNumber, 42f);

            newGameErrorText = CreateTMPText(inner, "ErrorText", "", 14f, FontStyles.Normal, WarningRedColor, TextAlignmentOptions.Left);
            newGameErrorText.gameObject.SetActive(false);

            GameObject footer = CreateHorizontalRow(inner, "FooterRow", 14f, 48f);
            GameObject startBtn = CreateButton(footer.transform, "StartHostBtn", "Start New Game (Host)", PrimaryBtnNormal, GoldBorderColor, 48f, out _, () =>
            {
                PlayClick();
                ushort port = ParsePort(newHostPortInput != null ? newHostPortInput.text : "7777", 7777);
                string saveName = newSaveNameInput != null ? newSaveNameInput.text : "Jade Workshop";
                StartNewGameHost(saveName, selectedStartingModeIndex, port);
            });
            startBtn.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1.6f;

            GameObject backBtn = CreateButton(footer.transform, "BackBtn", "Back", SecondaryBtnNormal, GoldBorderColor, 48f, out _, () =>
            {
                PlayClick();
                SetMenuState(MenuState.MainMenu);
            });
            backBtn.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 0.8f;
        }

        private void BuildLoadGamePanel(Transform parent)
        {
            loadGamePanel = CreateFramedCard(parent, "LoadGamePanel", out RectTransform rt, out RectTransform inner, 780f, 590f, PanelBgDeepColor, GoldBorderColor, 2.5f);
            CenterRect(rt);
            AddPreferredVerticalFitter(loadGamePanel);

            ConfigureInnerVlg(inner, new RectOffset(28, 28, 26, 24), 14f);

            GameObject headerRow = CreateHorizontalRow(inner, "HeaderRow", 10f, 34f);
            TextMeshProUGUI hdrTitle = CreateTMPText(headerRow.transform, "Header", "LOAD SAVED WORKSHOP", 24f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            hdrTitle.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            loadHeaderCountText = CreateTMPText(headerRow.transform, "CountLabel", "0 Saves", 16f, FontStyles.Bold, MutedTextColor, TextAlignmentOptions.Right);

            CreateDivider(inner, 2f);

            // ScrollView following canonical uGUI ScrollRect setup
            GameObject scrollObj = new GameObject("SavesScrollView");
            scrollObj.transform.SetParent(inner, false);
            UnityEngine.UI.LayoutElement scrollLe = scrollObj.AddComponent<UnityEngine.UI.LayoutElement>();
            scrollLe.preferredHeight = 360f;
            scrollLe.flexibleWidth = 1f;

            UnityEngine.UI.Image scrollBg = scrollObj.AddComponent<UnityEngine.UI.Image>();
            scrollBg.sprite = roundedPanelSprite;
            scrollBg.type = UnityEngine.UI.Image.Type.Sliced;
            scrollBg.color = CardInsetColor;

            UnityEngine.UI.ScrollRect scrollRect = scrollObj.AddComponent<UnityEngine.UI.ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 28f;

            GameObject viewportObj = new GameObject("Viewport");
            viewportObj.transform.SetParent(scrollObj.transform, false);
            RectTransform viewportRt = viewportObj.AddComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = new Vector2(4f, 4f);
            viewportRt.offsetMax = new Vector2(-4f, -4f);
            viewportObj.AddComponent<UnityEngine.UI.RectMask2D>();
            scrollRect.viewport = viewportRt;

            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(viewportRt, false);
            RectTransform contentRt = contentObj.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = Vector2.zero;

            UnityEngine.UI.VerticalLayoutGroup contentVlg = contentObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            contentVlg.padding = new RectOffset(8, 8, 8, 8);
            contentVlg.spacing = 10f;
            contentVlg.childControlWidth = true;
            contentVlg.childControlHeight = true;
            contentVlg.childForceExpandWidth = true;
            contentVlg.childForceExpandHeight = false;

            UnityEngine.UI.ContentSizeFitter contentFitter = contentObj.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            contentFitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            contentFitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = contentRt;
            loadListContent = contentRt;

            loadEmptyStateObj = new GameObject("EmptyState");
            loadEmptyStateObj.transform.SetParent(contentRt, false);
            UnityEngine.UI.VerticalLayoutGroup emptyVlg = loadEmptyStateObj.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            emptyVlg.padding = new RectOffset(20, 20, 48, 48);
            emptyVlg.childControlWidth = true;
            emptyVlg.childControlHeight = true;
            TextMeshProUGUI emptyTxt = CreateTMPText(loadEmptyStateObj.transform, "EmptyMsg", "No saved workshops yet.\nStart a New Game to create your first Jade Bazaar workshop!", 18f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Center);
            emptyTxt.textWrappingMode = TextWrappingModes.Normal;

            CreateButton(inner, "BackBtn", "Back to Main Menu", SecondaryBtnNormal, GoldBorderColor, 46f, out _, () =>
            {
                PlayClick();
                SetMenuState(MenuState.MainMenu);
            });
        }

        private void BuildJoinPanel(Transform parent)
        {
            joinPanel = CreateFramedCard(parent, "JoinPanel", out RectTransform rt, out RectTransform inner, 540f, 380f, PanelBgDeepColor, GoldBorderColor, 2.5f);
            CenterRect(rt);
            AddPreferredVerticalFitter(joinPanel);

            ConfigureInnerVlg(inner, new RectOffset(28, 28, 26, 24), 14f);

            CreateTMPText(inner, "Header", "JOIN MULTIPLAYER BAZAAR", 24f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            CreateDivider(inner, 2f);

            CreateTMPText(inner, "IpLabel", "Host IP Address", 15f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            joinIpInput = CreateInputField(inner, "JoinIpInput", "127.0.0.1", TMP_InputField.ContentType.Standard, 44f);
            joinIpInput.text = "127.0.0.1";

            CreateTMPText(inner, "PortLabel", "Port", 15f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            joinPortInput = CreateInputField(inner, "JoinPortInput", "7777", TMP_InputField.ContentType.IntegerNumber, 42f);
            joinPortInput.text = "7777";

            joinStatusText = CreateTMPText(inner, "JoinStatusText", "", 15f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Left);
            joinStatusText.textWrappingMode = TextWrappingModes.Normal;
            joinStatusText.gameObject.SetActive(false);

            GameObject footer = CreateHorizontalRow(inner, "FooterRow", 14f, 48f);
            joinConnectBtnObj = CreateButton(footer.transform, "ConnectBtn", "Connect", PrimaryBtnNormal, GoldBorderColor, 48f, out _, () =>
            {
                PlayClick();
                string ip = joinIpInput != null ? joinIpInput.text : "127.0.0.1";
                ushort port = ParsePort(joinPortInput != null ? joinPortInput.text : "7777", 7777);
                StartClientJoin(ip, port);
            });
            joinConnectBtnObj.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1.5f;

            joinCancelBtnObj = CreateButton(footer.transform, "CancelBtn", "Cancel Connection", DangerBtnNormal, WarningRedColor, 48f, out _, CancelClientJoin);
            joinCancelBtnObj.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1.5f;
            joinCancelBtnObj.SetActive(false);

            GameObject backBtn = CreateButton(footer.transform, "BackBtn", "Back", SecondaryBtnNormal, GoldBorderColor, 48f, out _, () =>
            {
                if (isConnectingClient) CancelClientJoin();
                else
                {
                    PlayClick();
                    SetMenuState(MenuState.MainMenu);
                }
            });
            backBtn.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 0.8f;
        }

        private void BuildSettingsPanel(Transform parent)
        {
            settingsPanel = CreateFramedCard(parent, "SettingsPanel", out RectTransform rt, out RectTransform inner, 940f, 700f, PanelBgDeepColor, GoldBorderColor, 2.5f);
            CenterRect(rt);
            AddPreferredVerticalFitter(settingsPanel);

            ConfigureInnerVlg(inner, new RectOffset(26, 26, 20, 20), 12f);

            CreateTMPText(inner, "Header", "SETTINGS", 26f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            CreateDivider(inner, 2f);

            // Two-column container
            GameObject columns = CreateHorizontalRow(inner, "SettingsColumns", 22f, 0f);
            columns.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = -1f;
            columns.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>().childForceExpandHeight = false;

            // Left column: Audio & Controls
            GameObject leftCard = CreateInsetColumn(columns.transform, "LeftColumn", out RectTransform leftInner);
            leftCard.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

            CreateTMPText(leftInner, "AudioHdr", "AUDIO & CONTROLS", 16f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            masterVolSlider = CreateSliderRow(leftInner, "Master Volume", 0f, 1f, out masterVolValText, val =>
            {
                if (isPopulatingSettingsUi) return;
                GameSettingsManager.SetMasterVolume(val);
                masterVolValText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            });

            ambientVolSlider = CreateSliderRow(leftInner, "Ambient Breeze", 0f, 1f, out ambientVolValText, val =>
            {
                if (isPopulatingSettingsUi) return;
                GameSettingsManager.SetAmbientVolume(val);
                ambientVolValText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            });

            sfxVolSlider = CreateSliderRow(leftInner, "UI & SFX Volume", 0f, 1f, out sfxVolValText, val =>
            {
                if (isPopulatingSettingsUi) return;
                GameSettingsManager.SetSfxVolume(val);
                sfxVolValText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            });

            sensSlider = CreateSliderRow(leftInner, "Mouse Sensitivity", 0.03f, 0.35f, out sensValText, val =>
            {
                if (isPopulatingSettingsUi) return;
                GameSettingsManager.SetMouseSensitivity(val);
                sensValText.text = val.ToString("F2");
            });

            CreateToggleRow(leftInner, "Invert Look Y-Axis", out invertYBtnBg, out invertYBtnText, () =>
            {
                PlayClick();
                GameSettingsManager.SetInvertY(!GameSettingsManager.InvertY);
                UpdateSettingsToggleVisuals();
            });

            // Right column: Display & Graphics
            GameObject rightCard = CreateInsetColumn(columns.transform, "RightColumn", out RectTransform rightInner);
            rightCard.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

            CreateTMPText(rightInner, "DisplayHdr", "DISPLAY & GRAPHICS", 16f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            CreateStepperRow(rightInner, "Display Resolution", out resValueText, () => StepResolution(-1), () => StepResolution(1));
            CreateStepperRow(rightInner, "Window Mode", out displayModeValueText, () => StepDisplayMode(-1), () => StepDisplayMode(1));
            CreateStepperRow(rightInner, "Graphics Quality", out qualityValueText, () => StepQuality(-1), () => StepQuality(1));

            CreateToggleRow(rightInner, "VSync (Frame Sync)", out vsyncBtnBg, out vsyncBtnText, () =>
            {
                PlayClick();
                GameSettingsManager.SetVSync(!GameSettingsManager.VSyncEnabled);
                UpdateSettingsToggleVisuals();
            });

            fovSlider = CreateSliderRow(rightInner, "Camera FOV", 55f, 95f, out fovValText, val =>
            {
                if (isPopulatingSettingsUi) return;
                float rounded = Mathf.Round(val);
                GameSettingsManager.SetFieldOfView(rounded);
                fovValText.text = $"{rounded:F0}°";
            });

            // Full-width Voice Chat (Vivox) section
            GameObject voiceCard = CreateInsetColumn(inner, "VoiceSection", out RectTransform voiceInner);
            UnityEngine.UI.VerticalLayoutGroup voiceVlg = voiceInner.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
            voiceVlg.padding = new RectOffset(18, 18, 12, 12);
            voiceVlg.spacing = 8f;

            GameObject voiceHdrRow = CreateHorizontalRow(voiceInner, "VoiceHdrRow", 10f, 22f);
            TextMeshProUGUI voiceHdr = CreateTMPText(voiceHdrRow.transform, "VoiceHdr", "VOICE CHAT (VIVOX 3D PROXIMITY)", 15f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Left);
            voiceHdr.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            voiceStatusHintText = CreateTMPText(voiceHdrRow.transform, "VoiceStatusHint", "4m Clear · 24m Fade", 13.5f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Right);

            GameObject voiceCols = CreateHorizontalRow(voiceInner, "VoiceCols", 22f, 0f);
            voiceCols.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = -1f;
            voiceCols.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>().childForceExpandHeight = false;

            GameObject voiceLeft = new GameObject("VoiceLeft");
            voiceLeft.transform.SetParent(voiceCols.transform, false);
            voiceLeft.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            UnityEngine.UI.VerticalLayoutGroup vlVlg = voiceLeft.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlVlg.spacing = 10f;
            vlVlg.childControlWidth = true;
            vlVlg.childControlHeight = true;
            vlVlg.childForceExpandWidth = true;

            CreateStepperRow(voiceLeft.transform, "Microphone Device", out micDeviceValueText, () => StepMicDevice(-1), () => StepMicDevice(1));
            CreateToggleRow(voiceLeft.transform, "Voice Mode", out voiceModeBtnBg, out voiceModeBtnText, () =>
            {
                PlayClick();
                bool currentPtt = ProximityVoiceManager.Instance != null ? ProximityVoiceManager.Instance.IsPushToTalkEnabled : GameSettingsManager.VoicePushToTalk;
                GameSettingsManager.SetVoicePushToTalk(!currentPtt);
                UpdateSettingsToggleVisuals();
            });
            voiceModeBtnBg.transform.parent.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 148f;

            GameObject voiceRight = new GameObject("VoiceRight");
            voiceRight.transform.SetParent(voiceCols.transform, false);
            voiceRight.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            UnityEngine.UI.VerticalLayoutGroup vrVlg = voiceRight.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vrVlg.spacing = 10f;
            vrVlg.childControlWidth = true;
            vrVlg.childControlHeight = true;
            vrVlg.childForceExpandWidth = true;

            voiceInputVolSlider = CreateSliderRow(voiceRight.transform, "Mic Input Gain", 0f, 1f, out voiceInputVolValText, val =>
            {
                if (isPopulatingSettingsUi) return;
                GameSettingsManager.SetVoiceInputVolume(val);
                voiceInputVolValText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            });

            voiceOutputVolSlider = CreateSliderRow(voiceRight.transform, "Voice Chat Volume", 0f, 1f, out voiceOutputVolValText, val =>
            {
                if (isPopulatingSettingsUi) return;
                GameSettingsManager.SetVoiceOutputVolume(val);
                voiceOutputVolValText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            });

            // Footer buttons
            GameObject footer = CreateHorizontalRow(inner, "FooterRow", 14f, 44f);
            GameObject applyBtn = CreateButton(footer.transform, "ApplyDisplayBtn", "Apply Display", PrimaryBtnNormal, GoldBorderColor, 46f, out _, () =>
            {
                PlayClick();
                var options = GameSettingsManager.GetAvailableResolutions();
                var res = options[Mathf.Clamp(pendingResIndex, 0, options.Length - 1)];
                GameSettingsManager.SetDisplaySettings(res.Width, res.Height, pendingDisplayModeIndex);
                GameSettingsManager.SetQualityLevel(pendingQualityIndex);
            });
            applyBtn.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1.2f;

            GameObject resetBtn = CreateButton(footer.transform, "ResetBtn", "Reset Defaults", SecondaryBtnNormal, GoldBorderColor, 46f, out _, () =>
            {
                PlayClick();
                GameSettingsManager.ResetToDefaults();
                PopulateSettingsControls();
            });
            resetBtn.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

            GameObject backBtn = CreateButton(footer.transform, "BackBtn", "Back", SecondaryBtnNormal, GoldBorderColor, 46f, out _, () =>
            {
                PlayClick();
                SetMenuState(settingsReturnState);
            });
            backBtn.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 0.8f;
        }

        private void BuildControlsPanel(Transform parent)
        {
            controlsPanel = CreateFramedCard(parent, "ControlsPanel", out RectTransform rt, out RectTransform inner, 880f, 540f, PanelBgDeepColor, GoldBorderColor, 2.5f);
            CenterRect(rt);
            AddPreferredVerticalFitter(controlsPanel);

            ConfigureInnerVlg(inner, new RectOffset(28, 28, 24, 24), 16f);

            CreateTMPText(inner, "Header", "CONTROLS & JADE BAZAAR GUIDE", 25f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            CreateDivider(inner, 2f);

            GameObject columns = CreateHorizontalRow(inner, "GuideColumns", 22f, 0f);
            columns.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = -1f;

            GameObject leftCol = CreateInsetColumn(columns.transform, "KeybindsCol", out RectTransform leftInner);
            leftCol.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            CreateTMPText(leftInner, "KeyHdr", "CONTROLS", 16f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            TextMeshProUGUI keysBody = CreateTMPText(leftInner, "KeysBody",
                "<color=#F2CB63><b>[WASD]</b></color>  Move   ·   <color=#F2CB63><b>[Shift]</b></color>  Sprint\n" +
                "<color=#F2CB63><b>[Space]</b></color>  Jump\n" +
                "<color=#F2CB63><b>[E]</b></color>  Pick Up / Browse Shop / Use Station\n" +
                "<color=#F2CB63><b>[Q] / [R-Click]</b></color>  Drop Carried Stone\n" +
                "<color=#F2CB63><b>[L-Click]</b></color>  Throw & Crude Smash\n" +
                "<color=#F2CB63><b>[F]</b></color>  Toggle Inspection Torch\n" +
                "<color=#F2CB63><b>[T]</b></color>  Switch Torch Spectrum (3000K / 6500K / UV)\n" +
                "<color=#F2CB63><b>[B]</b></color>  Buy Display Boulder / Jump Bid\n" +
                "<color=#F2CB63><b>[H]</b></color>  Haggle Price (in Shop Close-Up)\n" +
                "<color=#F2CB63><b>[R]</b></color>  Talk to Chen / Switch Recipe / Refresh Order\n" +
                "<color=#F2CB63><b>[G] / [1–4]</b></color>  Emotes   ·   <color=#F2CB63><b>[J]</b></color>  Quest Tracker\n" +
                "<color=#F2CB63><b>[X] / [N]</b></color>  Size Elixir / Megaphone (85m)   ·   <color=#F2CB63><b>[K]</b></color>  Firework\n" +
                "<color=#F2CB63><b>[U]</b></color>  Cycle Costume   ·   <color=#F2CB63><b>Handcart</b></color>  [E] Push/Load · [R] Unload · [B] Tiny Ride\n" +
                "<color=#F2CB63><b>[C]</b></color>  Collector's Jade Compendium\n" +
                "<color=#F2CB63><b>[M]</b></color>  Mute / Unmute Mic   ·   <color=#F2CB63><b>[V]</b></color>  Push-to-Talk\n" +
                "<color=#F2CB63><b>[Esc]</b></color>  Pause Menu   ·   <color=#F2CB63><b>[F9]</b></color>  HUD Diagnostics",
                15.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            keysBody.lineSpacing = 12f;
            keysBody.textWrappingMode = TextWrappingModes.Normal;

            GameObject rightCol = CreateInsetColumn(columns.transform, "LoopCol", out RectTransform rightInner);
            rightCol.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            CreateTMPText(rightInner, "LoopHdr", "LAPIDARY VALUE LOOP", 16f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Left);
            TextMeshProUGUI loopBody = CreateTMPText(rightInner, "LoopBody",
                "1. <color=#F2CB63><b>Inspect & Source</b></color>: Forage free quarry stones or inspect Master Chen's table with your torch <color=#F2CB63><b>[F]/[T]</b></color>.\n" +
                "2. <color=#F2CB63><b>Open a Window (Kai Chuang)</b></color>: Hold <color=#F2CB63><b>[E]</b></color> on the Window Grinder to strip tape & reveal hidden jade.\n" +
                "3. <color=#F2CB63><b>Precision Saw</b></color>: Avoid crude smashing (-60% cracks) by slicing slabs cleanly on the drop saw.\n" +
                "4. <color=#F2CB63><b>Craft Jewelry</b></color>: Drill cylindrical cores, then carve <color=#52D98F><b>Pendants (3x–5.5x)</b></color> or <color=#52D98F><b>Bangles (6x–10x)</b></color>.\n" +
                "5. <color=#F2CB63><b>Mirror Polish & Sell</b></color>: Buff on the Diamond Wheel (+35%) and weigh on Master Chen's brass scale!",
                15.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            loopBody.lineSpacing = 11f;
            loopBody.textWrappingMode = TextWrappingModes.Normal;

            CreateButton(inner, "BackBtn", "Back", SecondaryBtnNormal, GoldBorderColor, 46f, out _, () =>
            {
                PlayClick();
                SetMenuState(controlsReturnState);
            });
        }

        private void BuildPausePanel(Transform parent)
        {
            pausePanel = CreateFramedCard(parent, "PausePanel", out RectTransform rt, out RectTransform inner, 440f, 520f, PanelBgDeepColor, GoldBorderColor, 2.5f);
            CenterRect(rt);
            AddPreferredVerticalFitter(pausePanel);

            ConfigureInnerVlg(inner, new RectOffset(28, 28, 26, 24), 11f);

            CreateTMPText(inner, "Header", "GAME PAUSED", 28f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Center);
            pauseSessionInfoText = CreateTMPText(inner, "SessionInfo", "Host Session", 15f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Center);
            pauseSessionInfoText.textWrappingMode = TextWrappingModes.Normal;
            CreateDivider(inner, 2f);

            CreateButton(inner, "ResumeBtn", "Resume Game", PrimaryBtnNormal, GoldBorderColor, 48f, out _, ResumeGame);

            pauseSaveButtonObj = CreateButton(inner, "SaveGameBtn", "Save Game", SecondaryBtnNormal, JadeAccentColor, 46f, out _, () =>
            {
                PlayClick();
                if (SaveSlotManager.SaveCurrentWorldState(sessionPlayTimeAccumulator))
                {
                    sessionPlayTimeAccumulator = 0f;
                    SetPauseStatus($"Saved workshop ({DateTime.Now:HH:mm:ss})!", PositiveGreenColor);
                    GameHUD.EnsureExists().ShowToast("Workshop Saved", true, 2.5f);
                }
                else
                {
                    SetPauseStatus("Save unavailable in Client mode.", WarningRedColor);
                }
            });

            CreateButton(inner, "SettingsBtn", "Settings", SecondaryBtnNormal, GoldBorderColor, 46f, out _, () =>
            {
                PlayClick();
                settingsReturnState = MenuState.PauseMenu;
                SetMenuState(MenuState.Settings);
            });

            CreateButton(inner, "ControlsBtn", "Controls & Guide", SecondaryBtnNormal, GoldBorderColor, 46f, out _, () =>
            {
                PlayClick();
                controlsReturnState = MenuState.PauseMenu;
                SetMenuState(MenuState.ControlsGuide);
            });

            CreateButton(inner, "CompendiumBtn", "Jade Compendium  [C]", SecondaryBtnNormal, JadeAccentColor, 46f, out _, () =>
            {
                PlayClick();
                compendiumReturnState = MenuState.PauseMenu;
                SetMenuState(MenuState.Compendium);
            });

            CreateButton(inner, "MainMenuBtn", "Return to Main Menu", SecondaryBtnNormal, GoldBorderColor, 46f, out _, ReturnToMainMenu);
            CreateButton(inner, "QuitBtn", "Quit Game", DangerBtnNormal, new Color(0.82f, 0.36f, 0.28f, 0.9f), 44f, out _, QuitGame);

            pauseStatusText = CreateTMPText(inner, "PauseStatusText", "", 14f, FontStyles.Bold, PositiveGreenColor, TextAlignmentOptions.Center);
            pauseStatusText.gameObject.SetActive(false);
        }

        // =========================================================================
        // DYNAMIC PANEL REFRESHERS
        // =========================================================================

        private void RefreshMainMenuSummary()
        {
            var saves = SaveSlotManager.ListAllSaves();
            var recent = saves.Count > 0 ? saves[0] : null;

            if (continueButtonObj != null)
            {
                continueButtonObj.SetActive(recent != null);
                if (recent != null && continueButtonLabel != null)
                {
                    continueButtonLabel.text = $"Continue: {recent.saveName} (${recent.hostCash:N0})";
                }
            }

            if (loadButtonLabel != null)
            {
                loadButtonLabel.text = saves.Count > 0 ? $"Load Game ({saves.Count})" : "Load Game";
            }
        }

        private void PrepareNewGamePanel()
        {
            var saves = SaveSlotManager.ListAllSaves();
            if (newSaveNameInput != null)
            {
                newSaveNameInput.text = $"Jade Workshop #{saves.Count + 1}";
            }
            if (newHostPortInput != null && string.IsNullOrWhiteSpace(newHostPortInput.text))
            {
                newHostPortInput.text = "7777";
            }
            if (newGameErrorText != null)
            {
                newGameErrorText.gameObject.SetActive(false);
            }
            SelectStartingMode(selectedStartingModeIndex);
        }

        private void SelectStartingMode(int index)
        {
            selectedStartingModeIndex = Mathf.Clamp(index, 0, 2);
            if (modeButtonImages == null) return;

            for (int i = 0; i < modeButtonImages.Length; i++)
            {
                if (modeButtonImages[i] != null)
                {
                    modeButtonImages[i].color = i == selectedStartingModeIndex ? PrimaryBtnNormal : SecondaryBtnNormal;
                }
            }
        }

        private void RefreshLoadGameList()
        {
            pendingDeleteSlotId = null;

            for (int i = 0; i < spawnedSaveRows.Count; i++)
            {
                if (spawnedSaveRows[i] != null) Destroy(spawnedSaveRows[i]);
            }
            spawnedSaveRows.Clear();

            var saves = SaveSlotManager.ListAllSaves();
            if (loadHeaderCountText != null)
            {
                loadHeaderCountText.text = saves.Count == 1 ? "1 Save" : $"{saves.Count} Saves";
            }

            if (loadEmptyStateObj != null)
            {
                loadEmptyStateObj.SetActive(saves.Count == 0);
            }

            if (loadListContent == null) return;

            for (int i = 0; i < saves.Count; i++)
            {
                var save = saves[i];
                GameObject row = CreateFramedCard(loadListContent, $"SaveRow_{save.slotId}", out _, out RectTransform rowInner, 0f, 72f, PanelBgColor, new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.55f), 1.5f);
                row.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 76f;
                spawnedSaveRows.Add(row);

                UnityEngine.UI.HorizontalLayoutGroup hlg = rowInner.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(16, 16, 10, 10);
                hlg.spacing = 12f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                GameObject infoCol = new GameObject("InfoCol");
                infoCol.transform.SetParent(rowInner, false);
                infoCol.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
                UnityEngine.UI.VerticalLayoutGroup infoVlg = infoCol.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
                infoVlg.spacing = 3f;
                infoVlg.childControlWidth = true;
                infoVlg.childControlHeight = true;

                CreateTMPText(infoCol.transform, "SaveTitle", save.saveName, 19f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
                string stoneLbl = save.savedRockCount == 1 ? "1 Stone" : $"{save.savedRockCount} Stones";
                string meta = $"<color=#6EEB82>${save.hostCash:N0}</color>  ·  {stoneLbl}  ·  {save.startingMode}  ·  {SaveSlotManager.FormatPlayTime(save.playTimeSeconds)}  ·  {SaveSlotManager.FormatDateLabel(save.lastPlayedUtc)}";
                CreateTMPText(infoCol.transform, "SaveMeta", meta, 14f, FontStyles.Normal, MutedTextColor, TextAlignmentOptions.Left);

                string capturedId = save.slotId;
                GameObject loadBtn = CreateButton(rowInner, "LoadBtn", "Load", PrimaryBtnNormal, GoldBorderColor, 42f, out _, () =>
                {
                    PlayClick();
                    LoadAndStartHost(capturedId);
                });
                loadBtn.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 96f;

                TextMeshProUGUI delLabel = null;
                UnityEngine.UI.Image delBg = null;
                GameObject delBtn = CreateButton(rowInner, "DeleteBtn", "Delete", DangerBtnNormal, new Color(0.82f, 0.36f, 0.28f, 0.9f), 42f, out delLabel, () =>
                {
                    PlayClick();
                    if (pendingDeleteSlotId == capturedId)
                    {
                        SaveSlotManager.DeleteSave(capturedId);
                        RefreshLoadGameList();
                    }
                    else
                    {
                        pendingDeleteSlotId = capturedId;
                        if (delLabel != null) delLabel.text = "Confirm?";
                        if (delBg != null) delBg.color = WarningRedColor;
                    }
                });
                delBg = delBtn.GetComponent<UnityEngine.UI.Button>().targetGraphic as UnityEngine.UI.Image;
                delBtn.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 104f;
            }
        }

        private void RefreshJoinPanel()
        {
            if (joinConnectBtnObj != null) joinConnectBtnObj.SetActive(!isConnectingClient);
            if (joinCancelBtnObj != null) joinCancelBtnObj.SetActive(isConnectingClient);
        }

        private void PopulateSettingsControls()
        {
            GameSettingsManager.EnsureLoaded();
            isPopulatingSettingsUi = true;

            if (masterVolSlider != null) masterVolSlider.value = GameSettingsManager.MasterVolume;
            if (masterVolValText != null) masterVolValText.text = $"{Mathf.RoundToInt(GameSettingsManager.MasterVolume * 100f)}%";

            if (ambientVolSlider != null) ambientVolSlider.value = GameSettingsManager.AmbientVolume;
            if (ambientVolValText != null) ambientVolValText.text = $"{Mathf.RoundToInt(GameSettingsManager.AmbientVolume * 100f)}%";

            if (sfxVolSlider != null) sfxVolSlider.value = GameSettingsManager.SfxVolume;
            if (sfxVolValText != null) sfxVolValText.text = $"{Mathf.RoundToInt(GameSettingsManager.SfxVolume * 100f)}%";

            if (sensSlider != null) sensSlider.value = GameSettingsManager.MouseSensitivity;
            if (sensValText != null) sensValText.text = GameSettingsManager.MouseSensitivity.ToString("F2");

            if (fovSlider != null) fovSlider.value = GameSettingsManager.FieldOfView;
            if (fovValText != null) fovValText.text = $"{GameSettingsManager.FieldOfView:F0}°";

            if (voiceInputVolSlider != null) voiceInputVolSlider.value = GameSettingsManager.VoiceInputVolume;
            if (voiceInputVolValText != null) voiceInputVolValText.text = $"{Mathf.RoundToInt(GameSettingsManager.VoiceInputVolume * 100f)}%";

            if (voiceOutputVolSlider != null) voiceOutputVolSlider.value = GameSettingsManager.VoiceOutputVolume;
            if (voiceOutputVolValText != null) voiceOutputVolValText.text = $"{Mathf.RoundToInt(GameSettingsManager.VoiceOutputVolume * 100f)}%";

            pendingResIndex = GameSettingsManager.FindResolutionIndex(GameSettingsManager.ResolutionWidth, GameSettingsManager.ResolutionHeight);
            pendingDisplayModeIndex = GameSettingsManager.FullScreenModeIndex;
            pendingQualityIndex = Mathf.Clamp(GameSettingsManager.QualityLevel, 0, Mathf.Max(0, QualitySettings.names.Length - 1));

            UpdateSettingsStepperTexts();
            UpdateSettingsToggleVisuals();
            RefreshVoiceDeviceUI();

            isPopulatingSettingsUi = false;
        }

        private void StepMicDevice(int delta)
        {
            PlayClick();
            if (ProximityVoiceManager.Instance == null)
            {
                RefreshVoiceDeviceUI();
                return;
            }

            var devices = ProximityVoiceManager.Instance.GetAvailableInputDevices();
            if (devices == null || devices.Count == 0)
            {
                RefreshVoiceDeviceUI();
                return;
            }

            pendingMicDeviceIndex = (pendingMicDeviceIndex + delta + devices.Count) % devices.Count;
            ProximityVoiceManager.Instance.SelectInputDeviceById(devices[pendingMicDeviceIndex].DeviceID);
            RefreshVoiceDeviceUI();
        }

        private void HandleVoiceStateUpdated()
        {
            if (CurrentState == MenuState.Settings)
            {
                RefreshVoiceDeviceUI();
                UpdateSettingsToggleVisuals();
            }
        }

        private void RefreshVoiceDeviceUI()
        {
            var voiceMgr = ProximityVoiceManager.Instance;
            if (voiceStatusHintText != null)
            {
                voiceStatusHintText.text = voiceMgr != null
                    ? $"{voiceMgr.StatusSummary}  ·  {voiceMgr.ConversationalDistance}m / {voiceMgr.AudibleDistance}m 3D"
                    : "4m Clear · 24m Fade";
            }

            if (micDeviceValueText == null) return;

            var devices = voiceMgr != null ? voiceMgr.GetAvailableInputDevices() : null;
            if (devices == null || devices.Count == 0)
            {
                pendingMicDeviceIndex = 0;
                micDeviceValueText.text = "System Default";
                return;
            }

            string targetId = GameSettingsManager.VoiceInputDeviceId;
            if (string.IsNullOrEmpty(targetId) &&
                Unity.Services.Vivox.VivoxService.Instance != null &&
                Unity.Services.Vivox.VivoxService.Instance.ActiveInputDevice != null)
            {
                targetId = Unity.Services.Vivox.VivoxService.Instance.ActiveInputDevice.DeviceID;
            }

            int foundIdx = 0;
            for (int i = 0; i < devices.Count; i++)
            {
                if (devices[i].DeviceID == targetId)
                {
                    foundIdx = i;
                    break;
                }
            }

            pendingMicDeviceIndex = Mathf.Clamp(foundIdx, 0, devices.Count - 1);
            string devName = devices[pendingMicDeviceIndex].DeviceName ?? "Microphone";
            if (devName.Length > 24)
            {
                devName = devName.Substring(0, 21) + "...";
            }
            micDeviceValueText.text = devName;
        }

        private void StepResolution(int delta)
        {
            PlayClick();
            var options = GameSettingsManager.GetAvailableResolutions();
            if (options.Length == 0) return;
            pendingResIndex = (pendingResIndex + delta + options.Length) % options.Length;
            UpdateSettingsStepperTexts();
        }

        private void StepDisplayMode(int delta)
        {
            PlayClick();
            pendingDisplayModeIndex = (pendingDisplayModeIndex + delta + 3) % 3;
            UpdateSettingsStepperTexts();
        }

        private void StepQuality(int delta)
        {
            PlayClick();
            int len = Mathf.Max(1, QualitySettings.names.Length);
            pendingQualityIndex = (pendingQualityIndex + delta + len) % len;
            UpdateSettingsStepperTexts();
        }

        private void UpdateSettingsStepperTexts()
        {
            var options = GameSettingsManager.GetAvailableResolutions();
            if (resValueText != null && options.Length > 0)
            {
                resValueText.text = options[Mathf.Clamp(pendingResIndex, 0, options.Length - 1)].Label;
            }
            if (displayModeValueText != null)
            {
                displayModeValueText.text = GameSettingsManager.GetFullScreenModeLabel(pendingDisplayModeIndex);
            }
            if (qualityValueText != null)
            {
                string[] names = QualitySettings.names;
                qualityValueText.text = (names != null && names.Length > 0)
                    ? names[Mathf.Clamp(pendingQualityIndex, 0, names.Length - 1)]
                    : "Default";
            }
        }

        private void UpdateSettingsToggleVisuals()
        {
            if (invertYBtnBg != null && invertYBtnText != null)
            {
                bool on = GameSettingsManager.InvertY;
                invertYBtnBg.color = on ? PrimaryBtnNormal : SecondaryBtnNormal;
                invertYBtnText.text = on ? "ON" : "OFF";
                invertYBtnText.color = on ? PositiveGreenColor : MutedTextColor;
            }
            if (vsyncBtnBg != null && vsyncBtnText != null)
            {
                bool on = GameSettingsManager.VSyncEnabled;
                vsyncBtnBg.color = on ? PrimaryBtnNormal : SecondaryBtnNormal;
                vsyncBtnText.text = on ? "ON" : "OFF";
                vsyncBtnText.color = on ? PositiveGreenColor : MutedTextColor;
            }
            if (voiceModeBtnBg != null && voiceModeBtnText != null)
            {
                bool isPtt = ProximityVoiceManager.Instance != null
                    ? ProximityVoiceManager.Instance.IsPushToTalkEnabled
                    : GameSettingsManager.VoicePushToTalk;
                voiceModeBtnBg.color = isPtt ? SecondaryBtnNormal : PrimaryBtnNormal;
                voiceModeBtnText.text = isPtt ? "PTT [V]" : "OPEN MIC [M]";
                voiceModeBtnText.color = isPtt ? GoldBorderColor : PositiveGreenColor;
            }
        }

        private void BuildCompendiumPanel(Transform parent)
        {
            compendiumPanel = CreateFramedCard(parent, "CompendiumPanel", out RectTransform rt, out RectTransform inner, 1120f, 640f, PanelBgDeepColor, GoldBorderColor, 2.5f);
            CenterRect(rt);
            AddPreferredVerticalFitter(compendiumPanel);

            ConfigureInnerVlg(inner, new RectOffset(28, 28, 22, 22), 12f);

            CreateTMPText(inner, "Header", "COLLECTOR'S JADE COMPENDIUM & RELIC CODEX", 23f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            CreateDivider(inner, 2f);

            GameObject columns = CreateHorizontalRow(inner, "CompendiumColumns", 16f, 0f);
            columns.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = -1f;

            GameObject leftCol = CreateInsetColumn(columns.transform, "DiscoveryCol", out RectTransform leftInner);
            leftCol.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            CreateTMPText(leftInner, "OrigHdr", "GEOLOGICAL ORIGINS", 14f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Left);
            compendiumOriginsText = CreateTMPText(leftInner, "OriginsList", "", 13.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            compendiumOriginsText.lineSpacing = 6f;
            compendiumOriginsText.textWrappingMode = TextWrappingModes.Normal;

            CreateTMPText(leftInner, "RarityHdr", "\nJADE RARITY TIERS", 14f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            compendiumRaritiesText = CreateTMPText(leftInner, "RaritiesList", "", 13.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            compendiumRaritiesText.lineSpacing = 6f;
            compendiumRaritiesText.textWrappingMode = TextWrappingModes.Normal;

            GameObject midCol = CreateInsetColumn(columns.transform, "CraftTraitsCol", out RectTransform midInner);
            midCol.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1.05f;
            CreateTMPText(midInner, "FormHdr", "LAPIDARY FORMS CRAFTED", 14f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Left);
            compendiumFormsText = CreateTMPText(midInner, "FormsList", "", 13.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            compendiumFormsText.lineSpacing = 6f;
            compendiumFormsText.textWrappingMode = TextWrappingModes.Normal;

            CreateTMPText(midInner, "ModHdr", "\nRARE JADE MODIFIERS", 14f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            compendiumModifiersText = CreateTMPText(midInner, "ModsList", "", 13.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            compendiumModifiersText.lineSpacing = 6f;
            compendiumModifiersText.textWrappingMode = TextWrappingModes.Normal;

            GameObject rightCol = CreateInsetColumn(columns.transform, "RelicRecordsCol", out RectTransform rightInner);
            rightCol.GetComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            CreateTMPText(rightInner, "RelicHdr", "RELICS OF THE JADE DEITY", 14f, FontStyles.Bold, GoldBorderColor, TextAlignmentOptions.Left);
            compendiumRelicsText = CreateTMPText(rightInner, "RelicsList", "", 13.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            compendiumRelicsText.lineSpacing = 6f;
            compendiumRelicsText.textWrappingMode = TextWrappingModes.Normal;

            CreateTMPText(rightInner, "RecHdr", "\nWORKSHOP PRESTIGE & AURAS", 14f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Left);
            compendiumRecordsText = CreateTMPText(rightInner, "RecordsBody", "", 13.5f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            compendiumRecordsText.lineSpacing = 6f;
            compendiumRecordsText.textWrappingMode = TextWrappingModes.Normal;

            CreateDivider(inner, 2f);
            CreateButton(inner, "CloseCompendiumBtn", "Close  [C]", PrimaryBtnNormal, GoldBorderColor, 44f, out _, () =>
            {
                PlayClick();
                SetMenuState(compendiumReturnState);
            });
        }

        private void RefreshCompendiumPanel()
        {
            JadeCompendiumManager cm = JadeCompendiumManager.Instance;

            BoulderOrigin[] origins = BoulderOriginUtility.AllOrigins;
            System.Text.StringBuilder sbOrig = new System.Text.StringBuilder();
            for (int i = 0; i < origins.Length; i++)
            {
                bool found = cm != null && cm.IsOriginDiscovered(origins[i]);
                string mark = found ? "<color=#6EEB82>[x]</color>" : "<color=#7A8278>[ ]</color>";
                string label = found ? BoulderOriginUtility.GetDisplayName(origins[i]) : "Undiscovered Origin";
                if (i > 0) sbOrig.Append('\n');
                sbOrig.Append(mark).Append(' ').Append(label);
            }
            if (compendiumOriginsText != null) compendiumOriginsText.text = sbOrig.ToString();

            JadeRarity[] rarities = JadeRarityUtility.AllRaritiesOrdered;
            System.Text.StringBuilder sbRar = new System.Text.StringBuilder();
            for (int i = 0; i < rarities.Length; i++)
            {
                bool found = cm != null && cm.IsRarityDiscovered(rarities[i]);
                string mark = found ? "<color=#6EEB82>[x]</color>" : "<color=#7A8278>[ ]</color>";
                string label = found ? JadeRarityUtility.GetCompendiumLabel(rarities[i]) : "??? (Unappraised Tier)";
                if (i > 0) sbRar.Append('\n');
                sbRar.Append(mark).Append(' ').Append(label);
            }
            if (compendiumRaritiesText != null) compendiumRaritiesText.text = sbRar.ToString();

            CraftedForm[] forms = CraftedFormUtility.AllCompendiumForms;
            System.Text.StringBuilder sbForm = new System.Text.StringBuilder();
            for (int i = 0; i < forms.Length; i++)
            {
                bool found = cm != null && cm.IsFormDiscovered(forms[i]);
                string mark = found ? "<color=#6EEB82>[x]</color>" : "<color=#7A8278>[ ]</color>";
                if (i > 0) sbForm.Append('\n');
                sbForm.Append(mark).Append(' ').Append(CraftedFormUtility.GetCompendiumLabel(forms[i]));
            }
            if (compendiumFormsText != null) compendiumFormsText.text = sbForm.ToString();

            JadeModifier[] mods = JadeModifierUtility.AllModifiers;
            System.Text.StringBuilder sbMods = new System.Text.StringBuilder();
            for (int i = 0; i < mods.Length; i++)
            {
                bool found = cm != null && cm.IsModifierDiscovered(mods[i]);
                string mark = found ? "<color=#F2CB63>[x]</color>" : "<color=#7A8278>[ ]</color>";
                string label = found ? JadeModifierUtility.GetShortEffectLabel(mods[i]) : "??? (Unlogged Trait)";
                if (i > 0) sbMods.Append('\n');
                sbMods.Append(mark).Append(' ').Append(label);
            }
            if (compendiumModifiersText != null) compendiumModifiersText.text = sbMods.ToString();

            JadeDeityRelic[] relics = JadeRelicUtility.AllRelics;
            System.Text.StringBuilder sbRelics = new System.Text.StringBuilder();
            for (int i = 0; i < relics.Length; i++)
            {
                JadeDeityRelic relic = relics[i];
                bool found = cm != null && cm.IsRelicDiscovered(relic);
                string mark = found ? "<color=#F2CB63>[x]</color>" : "<color=#7A8278>[ ]</color>";
                string title = found ? JadeRelicUtility.GetDisplayName(relic) : "??? Mythic Relic";
                string aura = JadeRelicUtility.GetAuraTitle(relic);
                if (i > 0) sbRelics.Append('\n');
                sbRelics.Append(mark).Append(' ').Append(title)
                        .Append("\n    <color=#88D9AA>").Append(aura).Append("</color>");
            }
            if (compendiumRelicsText != null) compendiumRelicsText.text = sbRelics.ToString();

            if (compendiumRecordsText != null)
            {
                int bestSale = cm != null ? cm.HighestSingleSale : 0;
                int mountedTotal = cm != null ? cm.TotalTrophiesMounted : 0;
                int prestigePct = TrophyShowcaseStation.GetActivePrestigeBonusPercent();
                int zonesUnlocked = ValleyZoneManager.Instance != null ? ValleyZoneManager.Instance.GetUnlockedExpansionCount() : 0;
                string activeAuras = TrophyShowcaseStation.GetActiveRelicAuraSummary();
                string activeCharms = WorkshopUpgradeStation.GetActiveCharmSummary();
                compendiumRecordsText.text =
                    $"Highest Single Sale: <color=#F2CB63><b>${bestSale:N0}</b></color>\n" +
                    $"Trophy Prestige: <color=#6EEB82><b>+{prestigePct}%</b></color>\n" +
                    $"Total Trophies Showcased: <b>{mountedTotal}</b>\n" +
                    $"Valley Zones Unlocked: <color=#88D9AA><b>{zonesUnlocked}/3</b></color>\n" +
                    $"Active Relic Auras:\n<color=#F2CB63>{activeAuras}</color>\n" +
                    $"Active Charms:\n<color=#88D9AA>{activeCharms}</color>";
            }
        }

        private void RefreshPauseMenu()
        {
            NetworkManager nm = NetworkManager.Singleton;
            bool isHost = nm != null && nm.IsHost;

            if (pauseSaveButtonObj != null)
            {
                pauseSaveButtonObj.SetActive(isHost && SaveSlotManager.HasActiveSave);
            }

            if (pauseSessionInfoText != null)
            {
                if (isHost)
                {
                    int pCount = nm.ConnectedClientsIds.Count;
                    string saveTitle = SaveSlotManager.ActiveSave != null ? SaveSlotManager.ActiveSave.saveName : "Host Session";
                    pauseSessionInfoText.text = $"Host · {saveTitle} · {pCount} {(pCount == 1 ? "Player" : "Players")}";
                }
                else
                {
                    pauseSessionInfoText.text = "Connected as Client";
                }
            }

            if (pauseStatusText != null)
            {
                pauseStatusText.gameObject.SetActive(false);
            }
        }

        private void SetMainStatus(string msg, bool isError)
        {
            if (mainStatusText == null) return;
            mainStatusText.gameObject.SetActive(!string.IsNullOrEmpty(msg));
            mainStatusText.text = msg;
            mainStatusText.color = isError ? WarningRedColor : JadeAccentColor;
        }

        private void SetJoinStatus(string msg, bool isError)
        {
            if (joinStatusText == null) return;
            joinStatusText.gameObject.SetActive(!string.IsNullOrEmpty(msg));
            joinStatusText.text = msg;
            joinStatusText.color = isError ? WarningRedColor : JadeAccentColor;
        }

        private void SetPauseStatus(string msg, Color color)
        {
            if (pauseStatusText == null) return;
            pauseStatusText.gameObject.SetActive(!string.IsNullOrEmpty(msg));
            pauseStatusText.text = msg;
            pauseStatusText.color = color;
        }

        // =========================================================================
        // UI PRIMITIVE FACTORIES
        // =========================================================================

        private GameObject CreateFramedCard(Transform parent, string name, out RectTransform outerRt, out RectTransform innerRt, float width, float height, Color bgColor, Color borderColor, float borderPx)
        {
            GameObject outer = new GameObject(name);
            outer.transform.SetParent(parent, false);
            outerRt = outer.AddComponent<RectTransform>();
            outerRt.sizeDelta = new Vector2(width, height);

            UnityEngine.UI.Image borderImg = outer.AddComponent<UnityEngine.UI.Image>();
            borderImg.sprite = roundedPanelSprite;
            borderImg.type = UnityEngine.UI.Image.Type.Sliced;
            borderImg.color = borderColor;
            borderImg.raycastTarget = true;

            UnityEngine.UI.VerticalLayoutGroup outerVlg = outer.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            outerVlg.padding = new RectOffset(Mathf.RoundToInt(borderPx), Mathf.RoundToInt(borderPx), Mathf.RoundToInt(borderPx), Mathf.RoundToInt(borderPx));
            outerVlg.childControlWidth = true;
            outerVlg.childControlHeight = true;
            outerVlg.childForceExpandWidth = true;
            outerVlg.childForceExpandHeight = true;

            GameObject inner = new GameObject("Inner");
            inner.transform.SetParent(outer.transform, false);
            innerRt = inner.AddComponent<RectTransform>();

            UnityEngine.UI.Image bgImg = inner.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = roundedPanelSprite;
            bgImg.type = UnityEngine.UI.Image.Type.Sliced;
            bgImg.color = bgColor;
            bgImg.raycastTarget = true;

            return outer;
        }

        private GameObject CreateInsetColumn(Transform parent, string name, out RectTransform innerRt)
        {
            GameObject card = CreateFramedCard(parent, name, out _, out innerRt, 0f, 0f, CardInsetColor, new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.35f), 1.5f);
            card.AddComponent<UnityEngine.UI.LayoutElement>();
            ConfigureInnerVlg(innerRt, new RectOffset(18, 18, 16, 16), 12f);
            return card;
        }

        private static void CenterRect(RectTransform rt)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }

        private static void AddPreferredVerticalFitter(GameObject go)
        {
            UnityEngine.UI.ContentSizeFitter fitter = go.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.horizontalFit = UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
        }

        private static UnityEngine.UI.VerticalLayoutGroup ConfigureInnerVlg(RectTransform inner, RectOffset padding, float spacing)
        {
            UnityEngine.UI.VerticalLayoutGroup vlg = inner.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.padding = padding;
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return vlg;
        }

        private static GameObject CreateHorizontalRow(Transform parent, string name, float spacing, float preferredHeight)
        {
            GameObject row = new GameObject(name);
            row.transform.SetParent(parent, false);
            UnityEngine.UI.LayoutElement le = row.AddComponent<UnityEngine.UI.LayoutElement>();
            if (preferredHeight > 0f)
            {
                le.minHeight = preferredHeight;
                le.preferredHeight = preferredHeight;
            }

            UnityEngine.UI.HorizontalLayoutGroup hlg = row.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            return row;
        }

        private void CreateDivider(Transform parent, float heightPx)
        {
            GameObject div = new GameObject("Divider");
            div.transform.SetParent(parent, false);
            UnityEngine.UI.Image img = div.AddComponent<UnityEngine.UI.Image>();
            img.sprite = roundedPanelSprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.40f);
            img.raycastTarget = false;
            UnityEngine.UI.LayoutElement le = div.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = heightPx;
            le.preferredHeight = heightPx;
        }

        private GameObject CreateButton(Transform parent, string name, string label, Color bgColor, Color borderColor, float height, out TextMeshProUGUI labelText, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = CreateFramedCard(parent, name, out _, out RectTransform innerRt, 0f, height, bgColor, borderColor, 1.5f);
            UnityEngine.UI.LayoutElement le = btnObj.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            UnityEngine.UI.Image targetGraphic = innerRt.GetComponent<UnityEngine.UI.Image>();
            UnityEngine.UI.Button btn = btnObj.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = targetGraphic;

            UnityEngine.UI.ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.78f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.08f;
            btn.colors = colors;

            if (onClick != null)
            {
                btn.onClick.AddListener(onClick);
            }

            UnityEngine.UI.HorizontalLayoutGroup hlg = innerRt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 6, 6);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            labelText = CreateTMPText(innerRt, "Label", label, 17f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Center);
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            return btnObj;
        }

        private TMP_InputField CreateInputField(Transform parent, string name, string placeholder, TMP_InputField.ContentType contentType, float height)
        {
            GameObject obj = CreateFramedCard(parent, name, out _, out RectTransform innerRt, 0f, height, PanelBgColor, new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.7f), 1.5f);
            UnityEngine.UI.LayoutElement le = obj.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            GameObject textArea = new GameObject("Text Area");
            textArea.transform.SetParent(innerRt, false);
            RectTransform textAreaRt = textArea.AddComponent<RectTransform>();
            textAreaRt.anchorMin = Vector2.zero;
            textAreaRt.anchorMax = Vector2.one;
            textAreaRt.offsetMin = new Vector2(12f, 6f);
            textAreaRt.offsetMax = new Vector2(-12f, -6f);
            textArea.AddComponent<UnityEngine.UI.RectMask2D>();

            TextMeshProUGUI phTmp = CreateTMPText(textAreaRt, "Placeholder", placeholder, 17f, FontStyles.Italic, new Color(0.62f, 0.65f, 0.60f, 0.8f), TextAlignmentOptions.Left);
            StretchFull(phTmp.rectTransform);

            TextMeshProUGUI textTmp = CreateTMPText(textAreaRt, "Text", "", 17f, FontStyles.Normal, CreamTextColor, TextAlignmentOptions.Left);
            textTmp.richText = false;
            StretchFull(textTmp.rectTransform);

            TMP_InputField input = obj.AddComponent<TMP_InputField>();
            input.targetGraphic = innerRt.GetComponent<UnityEngine.UI.Image>();
            input.textViewport = textAreaRt;
            input.textComponent = textTmp;
            input.placeholder = phTmp;
            input.contentType = contentType;
            input.caretColor = GoldBorderColor;
            input.customCaretColor = true;
            input.selectionColor = new Color(JadeAccentColor.r, JadeAccentColor.g, JadeAccentColor.b, 0.35f);
            return input;
        }

        private UnityEngine.UI.Slider CreateSliderRow(Transform parent, string label, float min, float max, out TextMeshProUGUI valueText, UnityEngine.Events.UnityAction<float> onChanged)
        {
            GameObject block = new GameObject(label + "_Row");
            block.transform.SetParent(parent, false);
            UnityEngine.UI.VerticalLayoutGroup vlg = block.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;

            GameObject topRow = CreateHorizontalRow(block.transform, "TopRow", 8f, 22f);
            TextMeshProUGUI lbl = CreateTMPText(topRow.transform, "Label", label, 15f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            lbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            valueText = CreateTMPText(topRow.transform, "Value", "100%", 15f, FontStyles.Bold, JadeAccentColor, TextAlignmentOptions.Right);

            GameObject sliderObj = new GameObject("Slider");
            sliderObj.transform.SetParent(block.transform, false);
            sliderObj.AddComponent<RectTransform>();
            UnityEngine.UI.LayoutElement sLe = sliderObj.AddComponent<UnityEngine.UI.LayoutElement>();
            sLe.minHeight = 24f;
            sLe.preferredHeight = 24f;

            // Background track
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(sliderObj.transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.3f);
            bgRt.anchorMax = new Vector2(1f, 0.7f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            UnityEngine.UI.Image bgImg = bgObj.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = roundedPanelSprite;
            bgImg.type = UnityEngine.UI.Image.Type.Sliced;
            bgImg.color = PanelBgDeepColor;

            // Fill area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderObj.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.3f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.7f);
            fillAreaRt.offsetMin = new Vector2(2f, 0f);
            fillAreaRt.offsetMax = new Vector2(-2f, 0f);

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(fillAreaRt, false);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.sizeDelta = Vector2.zero;
            UnityEngine.UI.Image fillImg = fillObj.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = roundedPanelSprite;
            fillImg.type = UnityEngine.UI.Image.Type.Sliced;
            fillImg.color = JadeAccentColor;

            // Handle slide area
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderObj.transform, false);
            RectTransform handleAreaRt = handleArea.AddComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(8f, 0f);
            handleAreaRt.offsetMax = new Vector2(-8f, 0f);

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(handleAreaRt, false);
            RectTransform handleRt = handleObj.AddComponent<RectTransform>();
            handleRt.sizeDelta = new Vector2(18f, 22f);
            UnityEngine.UI.Image handleImg = handleObj.AddComponent<UnityEngine.UI.Image>();
            handleImg.sprite = roundedPanelSprite;
            handleImg.type = UnityEngine.UI.Image.Type.Sliced;
            handleImg.color = GoldBorderColor;

            UnityEngine.UI.Slider slider = sliderObj.AddComponent<UnityEngine.UI.Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.fillRect = fillRt;
            slider.handleRect = handleRt;
            slider.targetGraphic = handleImg;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);

            return slider;
        }

        private void CreateStepperRow(Transform parent, string label, out TextMeshProUGUI valueText, UnityEngine.Events.UnityAction onPrev, UnityEngine.Events.UnityAction onNext)
        {
            GameObject block = new GameObject(label + "_Stepper");
            block.transform.SetParent(parent, false);
            UnityEngine.UI.VerticalLayoutGroup vlg = block.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;

            CreateTMPText(block.transform, "Label", label, 15f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            GameObject row = CreateHorizontalRow(block.transform, "ControlsRow", 8f, 36f);

            GameObject prevBtn = CreateButton(row.transform, "PrevBtn", "<", SecondaryBtnNormal, GoldBorderColor, 36f, out _, onPrev);
            var prevLe = prevBtn.GetComponent<UnityEngine.UI.LayoutElement>();
            prevLe.minWidth = 42f;
            prevLe.preferredWidth = 42f;
            prevLe.flexibleWidth = 0f;

            GameObject valFrame = CreateFramedCard(row.transform, "ValueBox", out _, out RectTransform valInner, 0f, 36f, PanelBgDeepColor, new Color(GoldBorderColor.r, GoldBorderColor.g, GoldBorderColor.b, 0.5f), 1.5f);
            UnityEngine.UI.LayoutElement valLe = valFrame.AddComponent<UnityEngine.UI.LayoutElement>();
            valLe.minWidth = 180f;
            valLe.preferredHeight = 36f;
            valLe.flexibleWidth = 1f;
            UnityEngine.UI.HorizontalLayoutGroup valHlg = valInner.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            valHlg.childAlignment = TextAnchor.MiddleCenter;
            valHlg.childControlWidth = true;
            valHlg.childControlHeight = true;
            valueText = CreateTMPText(valInner, "ValueText", "-", 15f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Center);

            GameObject nextBtn = CreateButton(row.transform, "NextBtn", ">", SecondaryBtnNormal, GoldBorderColor, 36f, out _, onNext);
            var nextLe = nextBtn.GetComponent<UnityEngine.UI.LayoutElement>();
            nextLe.minWidth = 42f;
            nextLe.preferredWidth = 42f;
            nextLe.flexibleWidth = 0f;
        }

        private void CreateToggleRow(Transform parent, string label, out UnityEngine.UI.Image btnBg, out TextMeshProUGUI btnText, UnityEngine.Events.UnityAction onToggle)
        {
            GameObject row = CreateHorizontalRow(parent, label + "_Toggle", 12f, 38f);
            TextMeshProUGUI lbl = CreateTMPText(row.transform, "Label", label, 15f, FontStyles.Bold, CreamTextColor, TextAlignmentOptions.Left);
            lbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

            GameObject btnObj = CreateButton(row.transform, "ToggleBtn", "OFF", SecondaryBtnNormal, GoldBorderColor, 36f, out btnText, onToggle);
            btnObj.GetComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 92f;
            btnBg = btnObj.GetComponent<UnityEngine.UI.Button>().targetGraphic as UnityEngine.UI.Image;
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

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static ushort ParsePort(string raw, ushort fallback)
        {
            return ushort.TryParse(raw, out ushort port) && port > 0 ? port : fallback;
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

        private static AudioClip CreateUiClickClip()
        {
            const int sampleRate = 22050;
            const int sampleCount = 1100; // ~50ms crisp wooden click
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Exp(-t * 95f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * 640f * t) * env * 0.5f;
            }
            AudioClip clip = AudioClip.Create("UI_WoodClick", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
