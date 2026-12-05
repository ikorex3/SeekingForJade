using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using SeekingForJade.Core;
using SeekingForJade.UI;
using Unity.Collections;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace SeekingForJade.Audio
{
    /// <summary>
    /// Server-synchronized 3D positional Vivox voice chat for SeekingForJade.
    /// Defaults to Open Mic with [M] Mute/Unmute and supports optional [V] Push-to-Talk via Inspector or Settings.
    /// Tuned for the bazaar courtyard: 4m full conversational clarity fading cleanly out to 24m.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public class ProximityVoiceManager : NetworkBehaviour
    {
        public static ProximityVoiceManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Transmission Mode")]
        [Tooltip("Default transmission mode when no saved player preference overrides it (false = Open Mic + [M], true = Push-to-Talk [V]).")]
        [SerializeField] private bool defaultUsePushToTalk = false;

        [Header("3D Proximity Attenuation")]
        [SerializeField] private int conversationalDistance = 4;
        [SerializeField] private int audibleDistance = 24;
        [SerializeField] private int megaphoneConversationalDistance = 18;
        [SerializeField] private int megaphoneAudibleDistance = 85;
        [SerializeField] private float audioFadeIntensityByDistance = 1.0f;
        [SerializeField] private AudioFadeModel audioFadeModel = AudioFadeModel.InverseByDistance;
        [SerializeField] private float positionUpdateInterval = 0.1f;

        private readonly NetworkVariable<FixedString64Bytes> netVoiceChannelName = new(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

        public event Action OnVoiceStateChanged;

        public bool IsVoiceReady { get; private set; }
        public bool IsInChannel { get; private set; }
        public bool IsMegaphoneActive { get; private set; }
        public bool IsSpeaking => localParticipant != null && localParticipant.SpeechDetected && !IsMuted;
        public bool IsMuted => isUserMuted || (IsPushToTalkEnabled && !isPttHeld);
        public bool IsPushToTalkEnabled => GameSettingsManager.HasVoicePushToTalkOverride ? GameSettingsManager.VoicePushToTalk : defaultUsePushToTalk;
        public string StatusSummary { get; private set; } = "Initializing";
        public int ConversationalDistance => IsMegaphoneActive ? megaphoneConversationalDistance : conversationalDistance;
        public int AudibleDistance => IsMegaphoneActive ? megaphoneAudibleDistance : audibleDistance;

        private Task<bool> initTask;
        private bool eventsSubscribed = false;
        private bool isUserMuted = false;
        private bool isPttHeld = false;
        private bool isConnectingOrJoining = false;
        private bool isRefreshingRange = false;
        private string activeTargetChannel = "";
        private string joinedChannelName = "";

        private VivoxParticipant localParticipant;
        private Camera cachedLocalCamera;
        private Vector3 lastSentPos;
        private Vector3 lastSentForward;
        private float positionTimer = 0f;
        private bool forcePositionSend = true;

        private string lastHudLabel = "";
        private Color lastHudColor = Color.clear;
        private bool lastHudVisible = false;

        private static readonly Color ColorLive = new Color(0.320f, 0.850f, 0.560f, 1.00f);
        private static readonly Color ColorSpeaking = new Color(0.430f, 0.920f, 0.510f, 1.00f);
        private static readonly Color ColorMegaphone = new Color(0.920f, 0.760f, 0.280f, 1.00f);
        private static readonly Color ColorMuted = new Color(0.960f, 0.420f, 0.280f, 1.00f);
        private static readonly Color ColorIdle = new Color(0.760f, 0.780f, 0.730f, 1.00f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            GameSettingsManager.EnsureLoaded();
            GameSettingsManager.OnSettingsChanged += HandleSettingsChanged;
        }

        private async void Start()
        {
            try
            {
                await EnsureVivoxInitializedAsync();
            }
            catch (Exception ex)
            {
                StatusSummary = $"Voice init error: {ex.Message}";
                Debug.LogWarning($"[ProximityVoice] Pre-initialization failed: {ex.Message}");
                OnVoiceStateChanged?.Invoke();
            }
        }

        public override void OnNetworkSpawn()
        {
            netVoiceChannelName.OnValueChanged += OnVoiceChannelNameChanged;

            if (IsServer)
            {
                string rawSlot = SaveSlotManager.ActiveSave != null ? SaveSlotManager.ActiveSave.slotId : "bazaar";
                string channel = "sfj_" + SanitizeChannelToken(rawSlot);
                netVoiceChannelName.Value = new FixedString64Bytes(channel);
            }

            if (!netVoiceChannelName.Value.IsEmpty)
            {
                BeginJoinPositionalChannel(netVoiceChannelName.Value.ToString());
            }
        }

        public override void OnNetworkDespawn()
        {
            netVoiceChannelName.OnValueChanged -= OnVoiceChannelNameChanged;
            cachedLocalCamera = null;
            isPttHeld = false;
            isUserMuted = false;
            isConnectingOrJoining = false;
            activeTargetChannel = "";
            joinedChannelName = "";
            IsInChannel = false;

            UnbindLocalParticipant();
            UpdateHudVoiceIndicator(true);
            LeaveAllChannelsSafeAsync();
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            GameSettingsManager.OnSettingsChanged -= HandleSettingsChanged;
            UnbindLocalParticipant();
            UnsubscribeVivoxEvents();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!IsSpawned || !IsInChannel) return;

            bool blocked = GameMenuController.IsGameplayBlocked;
            Keyboard keyboard = Keyboard.current;

            if (!blocked && keyboard != null)
            {
                if (keyboard.mKey.wasPressedThisFrame)
                {
                    isUserMuted = !isUserMuted;
                    ApplyMicMuteState();
                    UpdateHudVoiceIndicator(false);
                    OnVoiceStateChanged?.Invoke();
                }

                if (IsPushToTalkEnabled)
                {
                    bool vPressed = keyboard.vKey.isPressed;
                    if (vPressed != isPttHeld)
                    {
                        isPttHeld = vPressed;
                        ApplyMicMuteState();
                        UpdateHudVoiceIndicator(false);
                        OnVoiceStateChanged?.Invoke();
                    }
                }
            }
            else if (blocked && isPttHeld)
            {
                isPttHeld = false;
                ApplyMicMuteState();
                UpdateHudVoiceIndicator(false);
            }

            // Throttled 3D positional audio updates
            positionTimer += Time.unscaledDeltaTime;
            if (positionTimer >= positionUpdateInterval)
            {
                positionTimer = 0f;
                Push3DPositionIfNeeded();
            }
        }

        private void OnVoiceChannelNameChanged(FixedString64Bytes previousValue, FixedString64Bytes newValue)
        {
            if (!newValue.IsEmpty)
            {
                BeginJoinPositionalChannel(newValue.ToString());
            }
        }

        public async Task<bool> EnsureVivoxInitializedAsync()
        {
            if (IsVoiceReady && VivoxService.Instance != null && VivoxService.Instance.InitializationState == VivoxInitializationState.Initialized)
            {
                return true;
            }

            if (initTask != null)
            {
                return await initTask;
            }

            initTask = InitializeVivoxSequenceAsync();
            bool ok = await initTask;
            if (!ok)
            {
                initTask = null;
            }
            return ok;
        }

        private async Task<bool> InitializeVivoxSequenceAsync()
        {
            try
            {
                StatusSummary = "Initializing UGS...";
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                {
                    await UnityServices.InitializeAsync();
                }

                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    StatusSummary = "Signing in...";
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                if (VivoxService.Instance == null)
                {
                    StatusSummary = "Vivox unavailable";
                    return false;
                }

                SubscribeVivoxEvents();

                if (VivoxService.Instance.InitializationState == VivoxInitializationState.Uninitialized)
                {
                    StatusSummary = "Initializing Vivox...";
                    await VivoxService.Instance.InitializeAsync();
                }
                else if (VivoxService.Instance.InitializationState == VivoxInitializationState.Initializing)
                {
                    while (VivoxService.Instance.InitializationState == VivoxInitializationState.Initializing)
                    {
                        await Task.Yield();
                    }
                }

                IsVoiceReady = VivoxService.Instance.InitializationState == VivoxInitializationState.Initialized;
                StatusSummary = IsVoiceReady ? "Ready" : $"Init {VivoxService.Instance.InitializationState}";

                if (IsVoiceReady)
                {
                    ApplyVoiceSettings();
                }

                OnVoiceStateChanged?.Invoke();
                return IsVoiceReady;
            }
            catch (Exception ex)
            {
                IsVoiceReady = false;
                StatusSummary = $"Offline ({ex.GetType().Name})";
                Debug.LogWarning($"[ProximityVoice] Vivox initialization error: {ex.Message}");
                OnVoiceStateChanged?.Invoke();
                return false;
            }
        }

        private void SubscribeVivoxEvents()
        {
            if (eventsSubscribed || VivoxService.Instance == null) return;

            VivoxService.Instance.LoggedIn += HandleVivoxLoggedIn;
            VivoxService.Instance.LoggedOut += HandleVivoxLoggedOut;
            VivoxService.Instance.ChannelJoined += HandleVivoxChannelJoined;
            VivoxService.Instance.ChannelLeft += HandleVivoxChannelLeft;
            VivoxService.Instance.ParticipantAddedToChannel += HandleParticipantAdded;
            VivoxService.Instance.ParticipantRemovedFromChannel += HandleParticipantRemoved;
            VivoxService.Instance.AvailableInputDevicesChanged += HandleInputDevicesChanged;
            eventsSubscribed = true;
        }

        private void UnsubscribeVivoxEvents()
        {
            if (!eventsSubscribed || VivoxService.Instance == null) return;

            VivoxService.Instance.LoggedIn -= HandleVivoxLoggedIn;
            VivoxService.Instance.LoggedOut -= HandleVivoxLoggedOut;
            VivoxService.Instance.ChannelJoined -= HandleVivoxChannelJoined;
            VivoxService.Instance.ChannelLeft -= HandleVivoxChannelLeft;
            VivoxService.Instance.ParticipantAddedToChannel -= HandleParticipantAdded;
            VivoxService.Instance.ParticipantRemovedFromChannel -= HandleParticipantRemoved;
            VivoxService.Instance.AvailableInputDevicesChanged -= HandleInputDevicesChanged;
            eventsSubscribed = false;
        }

        private async void BeginJoinPositionalChannel(string channelName)
        {
            if (string.IsNullOrEmpty(channelName) || isConnectingOrJoining || joinedChannelName == channelName)
            {
                return;
            }

            isConnectingOrJoining = true;
            activeTargetChannel = channelName;
            StatusSummary = "Connecting...";
            UpdateHudVoiceIndicator(false);

            try
            {
                bool ready = await EnsureVivoxInitializedAsync();
                if (!ready || !IsSpawned)
                {
                    isConnectingOrJoining = false;
                    UpdateHudVoiceIndicator(false);
                    return;
                }

#if UNITY_ANDROID
                if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
                {
                    Permission.RequestUserPermission(Permission.Microphone);
                }
#endif

                if (!VivoxService.Instance.IsLoggedIn)
                {
                    ulong clientNum = NetworkManager.Singleton != null ? NetworkManager.Singleton.LocalClientId + 1 : 1;
                    LoginOptions loginOpts = new LoginOptions
                    {
                        DisplayName = $"Artisan_{clientNum}",
                        EnableTTS = false
                    };
                    await VivoxService.Instance.LoginAsync(loginOpts);
                }

                if (!IsSpawned)
                {
                    isConnectingOrJoining = false;
                    return;
                }

                Channel3DProperties props = new Channel3DProperties(
                    AudibleDistance,
                    ConversationalDistance,
                    audioFadeIntensityByDistance,
                    audioFadeModel
                );

                await VivoxService.Instance.JoinPositionalChannelAsync(channelName, ChatCapability.AudioOnly, props);
                Debug.Log($"<color=#52D98F>[ProximityVoice]</color> Requested 3D channel '{channelName}' (conv={ConversationalDistance}m, max={AudibleDistance}m).");
            }
            catch (Exception ex)
            {
                isConnectingOrJoining = false;
                StatusSummary = $"Join failed: {ex.Message}";
                Debug.LogWarning($"[ProximityVoice] Failed to join 3D channel '{channelName}': {ex.Message}");
                UpdateHudVoiceIndicator(false);
                OnVoiceStateChanged?.Invoke();
            }
        }

        private async void LeaveAllChannelsSafeAsync()
        {
            try
            {
                if (VivoxService.Instance != null &&
                    VivoxService.Instance.InitializationState == VivoxInitializationState.Initialized &&
                    VivoxService.Instance.IsLoggedIn)
                {
                    await VivoxService.Instance.LeaveAllChannelsAsync();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ProximityVoice] LeaveAllChannelsAsync warning: {ex.Message}");
            }
        }

        private void HandleVivoxLoggedIn()
        {
            StatusSummary = "Logged In";
            ApplyVoiceSettings();
            OnVoiceStateChanged?.Invoke();
        }

        private void HandleVivoxLoggedOut()
        {
            IsInChannel = false;
            isConnectingOrJoining = false;
            joinedChannelName = "";
            StatusSummary = "Logged Out";
            UnbindLocalParticipant();
            UpdateHudVoiceIndicator(false);
            OnVoiceStateChanged?.Invoke();
        }

        private void HandleVivoxChannelJoined(string channelName)
        {
            isConnectingOrJoining = false;
            if (!IsSpawned) return;

            joinedChannelName = channelName;
            IsInChannel = true;
            forcePositionSend = true;
            StatusSummary = $"In {channelName}";

            ApplyVoiceSettings();
            ApplyMicMuteState();
            Push3DPositionIfNeeded();
            UpdateHudVoiceIndicator(false);
            OnVoiceStateChanged?.Invoke();

            Debug.Log($"<color=#52D98F>[ProximityVoice]</color> Joined 3D proximity channel '{channelName}'. Mode={(IsPushToTalkEnabled ? "PTT [V]" : "Open Mic [M]")}");
        }

        private void HandleVivoxChannelLeft(string channelName)
        {
            if (joinedChannelName == channelName)
            {
                IsInChannel = false;
                joinedChannelName = "";
                UnbindLocalParticipant();
                StatusSummary = "Disconnected";
                UpdateHudVoiceIndicator(false);
                OnVoiceStateChanged?.Invoke();
            }
        }

        private void HandleParticipantAdded(VivoxParticipant participant)
        {
            if (participant != null && participant.IsSelf)
            {
                UnbindLocalParticipant();
                localParticipant = participant;
                localParticipant.ParticipantSpeechDetected += HandleLocalSpeechChanged;
                localParticipant.ParticipantMuteStateChanged += HandleLocalSpeechChanged;
                UpdateHudVoiceIndicator(false);
                OnVoiceStateChanged?.Invoke();
            }
        }

        private void HandleParticipantRemoved(VivoxParticipant participant)
        {
            if (participant != null && participant == localParticipant)
            {
                UnbindLocalParticipant();
                UpdateHudVoiceIndicator(false);
                OnVoiceStateChanged?.Invoke();
            }
        }

        private void HandleInputDevicesChanged()
        {
            ApplyPreferredInputDeviceAsync();
            OnVoiceStateChanged?.Invoke();
        }

        private void HandleLocalSpeechChanged()
        {
            UpdateHudVoiceIndicator(false);
            OnVoiceStateChanged?.Invoke();
        }

        private void HandleSettingsChanged()
        {
            ApplyVoiceSettings();
            UpdateHudVoiceIndicator(false);
            OnVoiceStateChanged?.Invoke();
        }

        private void UnbindLocalParticipant()
        {
            if (localParticipant == null) return;
            localParticipant.ParticipantSpeechDetected -= HandleLocalSpeechChanged;
            localParticipant.ParticipantMuteStateChanged -= HandleLocalSpeechChanged;
            localParticipant = null;
        }

        public void ApplyVoiceSettings()
        {
            GameSettingsManager.EnsureLoaded();
            if (VivoxService.Instance == null || VivoxService.Instance.InitializationState != VivoxInitializationState.Initialized)
            {
                return;
            }

            int inputDb = GameSettingsManager.ToVivoxVolumeDb(GameSettingsManager.VoiceInputVolume);
            if (IsMegaphoneActive)
            {
                inputDb = Mathf.Clamp(inputDb + 6, -50, 25);
            }

            VivoxService.Instance.SetInputDeviceVolume(inputDb);
            VivoxService.Instance.SetOutputDeviceVolume(GameSettingsManager.ToVivoxVolumeDb(GameSettingsManager.VoiceOutputVolume));

            ApplyPreferredInputDeviceAsync();
            ApplyMicMuteState();
        }

        public void SetMegaphoneActive(bool active)
        {
            if (IsMegaphoneActive == active) return;

            IsMegaphoneActive = active;
            ApplyVoiceSettings();
            UpdateHudVoiceIndicator(false);
            OnVoiceStateChanged?.Invoke();

            if (IsSpawned && IsInChannel && !string.IsNullOrEmpty(joinedChannelName) && !isRefreshingRange && !isConnectingOrJoining)
            {
                RefreshPositionalChannelRangeAsync();
            }
        }

        private async void RefreshPositionalChannelRangeAsync()
        {
            if (VivoxService.Instance == null || !VivoxService.Instance.IsLoggedIn || string.IsNullOrEmpty(joinedChannelName))
            {
                return;
            }

            isRefreshingRange = true;
            string channel = joinedChannelName;
            try
            {
                await VivoxService.Instance.LeaveChannelAsync(channel);
                if (!IsSpawned) return;

                Channel3DProperties props = new Channel3DProperties(
                    AudibleDistance,
                    ConversationalDistance,
                    audioFadeIntensityByDistance,
                    audioFadeModel
                );
                await VivoxService.Instance.JoinPositionalChannelAsync(channel, ChatCapability.AudioOnly, props);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ProximityVoice] Megaphone range refresh warning: {ex.Message}");
            }
            finally
            {
                isRefreshingRange = false;
            }
        }

        public IReadOnlyList<VivoxInputDevice> GetAvailableInputDevices()
        {
            if (VivoxService.Instance == null || VivoxService.Instance.InitializationState != VivoxInitializationState.Initialized)
            {
                return Array.Empty<VivoxInputDevice>();
            }
            return VivoxService.Instance.AvailableInputDevices;
        }

        public async void SelectInputDeviceById(string deviceId)
        {
            GameSettingsManager.SetVoiceInputDeviceId(deviceId);
            await ApplyPreferredInputDeviceTaskAsync();
            OnVoiceStateChanged?.Invoke();
        }

        private async void ApplyPreferredInputDeviceAsync()
        {
            await ApplyPreferredInputDeviceTaskAsync();
        }

        private async Task ApplyPreferredInputDeviceTaskAsync()
        {
            try
            {
                if (VivoxService.Instance == null || VivoxService.Instance.InitializationState != VivoxInitializationState.Initialized)
                {
                    return;
                }

                string preferredId = GameSettingsManager.VoiceInputDeviceId;
                if (string.IsNullOrEmpty(preferredId)) return;

                var devices = VivoxService.Instance.AvailableInputDevices;
                for (int i = 0; i < devices.Count; i++)
                {
                    if (devices[i].DeviceID == preferredId)
                    {
                        if (VivoxService.Instance.ActiveInputDevice == null ||
                            VivoxService.Instance.ActiveInputDevice.DeviceID != preferredId)
                        {
                            await VivoxService.Instance.SetActiveInputDeviceAsync(devices[i]);
                        }
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ProximityVoice] Failed setting input device: {ex.Message}");
            }
        }

        private void ApplyMicMuteState()
        {
            if (VivoxService.Instance == null || VivoxService.Instance.InitializationState != VivoxInitializationState.Initialized)
            {
                return;
            }

            bool shouldMute = isUserMuted || (IsPushToTalkEnabled && !isPttHeld);
            if (shouldMute && !VivoxService.Instance.IsInputDeviceMuted)
            {
                VivoxService.Instance.MuteInputDevice();
            }
            else if (!shouldMute && VivoxService.Instance.IsInputDeviceMuted)
            {
                VivoxService.Instance.UnmuteInputDevice();
            }
        }

        private void Push3DPositionIfNeeded()
        {
            if (string.IsNullOrEmpty(joinedChannelName) || VivoxService.Instance == null || !IsInChannel) return;

            if (cachedLocalCamera == null)
            {
                NetworkManager nm = NetworkManager.Singleton;
                if (nm != null && nm.LocalClient != null && nm.LocalClient.PlayerObject != null)
                {
                    cachedLocalCamera = nm.LocalClient.PlayerObject.GetComponentInChildren<Camera>();
                }
            }

            if (cachedLocalCamera == null) return;

            Transform camTf = cachedLocalCamera.transform;
            Vector3 pos = camTf.position;
            Vector3 fwd = camTf.forward;
            Vector3 up = camTf.up;

            if (forcePositionSend ||
                (pos - lastSentPos).sqrMagnitude > 0.0025f ||
                Vector3.Angle(lastSentForward, fwd) > 2f)
            {
                forcePositionSend = false;
                lastSentPos = pos;
                lastSentForward = fwd;
                VivoxService.Instance.Set3DPosition(pos, pos, fwd, up, joinedChannelName, true);
            }
        }

        private void UpdateHudVoiceIndicator(bool forceHide)
        {
            GameHUD hud = GameHUD.Instance;
            if (hud == null) return;

            bool visible;
            string label;
            Color accent;

            if (forceHide || !IsSpawned)
            {
                visible = false;
                label = "";
                accent = ColorIdle;
            }
            else if (!IsInChannel)
            {
                visible = true;
                label = isConnectingOrJoining ? "VOICE CONNECTING..." : "VOICE OFFLINE";
                accent = ColorIdle;
            }
            else if (isUserMuted)
            {
                visible = true;
                label = "MIC MUTED  [M]";
                accent = ColorMuted;
            }
            else if (IsMegaphoneActive && !isUserMuted)
            {
                visible = true;
                label = $"MEGAPHONE {megaphoneAudibleDistance}m  [N]";
                accent = ColorMegaphone;
            }
            else if (IsPushToTalkEnabled)
            {
                visible = true;
                label = isPttHeld ? "TRANSMITTING  [V]" : "PTT READY  [Hold V]";
                accent = isPttHeld ? ColorSpeaking : ColorIdle;
            }
            else if (IsSpeaking)
            {
                visible = true;
                label = "SPEAKING  [M]";
                accent = ColorSpeaking;
            }
            else
            {
                visible = true;
                label = "MIC LIVE  [M]";
                accent = ColorLive;
            }

            if (visible != lastHudVisible || label != lastHudLabel || accent != lastHudColor)
            {
                lastHudVisible = visible;
                lastHudLabel = label;
                lastHudColor = accent;
                hud.SetVoiceStatus(label, accent, visible);
            }
        }

        private static string SanitizeChannelToken(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "bazaar";
            StringBuilder sb = new StringBuilder(32);
            for (int i = 0; i < raw.Length && sb.Length < 28; i++)
            {
                char c = raw[i];
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-')
                {
                    sb.Append(c);
                }
            }
            return sb.Length > 0 ? sb.ToString() : "bazaar";
        }
    }
}
