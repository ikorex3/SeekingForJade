using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace SeekingForJade.Core
{
    public readonly struct RelaySessionResult
    {
        public bool Success { get; }
        public string JoinCode { get; }
        public string ErrorMessage { get; }

        private RelaySessionResult(bool success, string joinCode, string errorMessage)
        {
            Success = success;
            JoinCode = joinCode;
            ErrorMessage = errorMessage;
        }

        public static RelaySessionResult Ok(string joinCode) => new RelaySessionResult(true, joinCode ?? string.Empty, string.Empty);
        public static RelaySessionResult Fail(string error) => new RelaySessionResult(false, string.Empty, error ?? "Unknown session error.");
    }

    /// <summary>
    /// Coordinates Unity Gaming Services initialization, anonymous authentication,
    /// and Unity Multiplayer Services sessions (Relay-backed Host/Client with Join Codes).
    /// Safe to run alongside ProximityVoiceManager (Vivox).
    /// </summary>
    public static class MultiplayerSessionManager
    {
        public const int DefaultMaxPlayers = 8;

        public static ISession ActiveSession { get; private set; }
        public static string ActiveJoinCode { get; private set; } = string.Empty;
        public static bool IsRelaySessionActive => ActiveSession != null;
        public static bool IsBusy { get; private set; }

        public static event Action<string> OnJoinCodeChanged;

        private static Task<bool> servicesReadyTask;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveSession = null;
            ActiveJoinCode = string.Empty;
            IsBusy = false;
            OnJoinCodeChanged = null;
            servicesReadyTask = null;
        }

        /// <summary>
        /// Ensures UnityServices is initialized and AuthenticationService is signed in.
        /// Serializes concurrent calls (e.g., Vivox pre-init + Relay host/join) to avoid race conditions.
        /// </summary>
        public static async Task<bool> EnsureServicesReadyAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Initialized &&
                AuthenticationService.Instance != null &&
                AuthenticationService.Instance.IsSignedIn)
            {
                return true;
            }

            if (servicesReadyTask != null)
            {
                return await servicesReadyTask;
            }

            servicesReadyTask = InitializeAndSignInInternalAsync();
            try
            {
                return await servicesReadyTask;
            }
            finally
            {
                servicesReadyTask = null;
            }
        }

        private static async Task<bool> InitializeAndSignInInternalAsync()
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
            }
            else
            {
                while (UnityServices.State == ServicesInitializationState.Initializing)
                {
                    await Task.Yield();
                }
            }

            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                return false;
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            return AuthenticationService.Instance.IsSignedIn;
        }

        /// <summary>
        /// Creates a Relay-backed Multiplayer Session (automatically configures UnityTransport and starts NGO Host).
        /// </summary>
        public static async Task<RelaySessionResult> CreateRelayHostSessionAsync(string sessionName, int maxPlayers = DefaultMaxPlayers)
        {
            if (IsBusy)
            {
                return RelaySessionResult.Fail("A multiplayer request is already in progress.");
            }

            IsBusy = true;
            try
            {
                await LeaveSessionInternalAsync();

                bool ready = await EnsureServicesReadyAsync();
                if (!ready)
                {
                    return RelaySessionResult.Fail("Could not sign in to Unity Services. Check your internet connection.");
                }

                string cleanName = string.IsNullOrWhiteSpace(sessionName) ? "Jade Workshop" : sessionName.Trim();
                SessionOptions options = new SessionOptions
                {
                    Name = cleanName,
                    MaxPlayers = Mathf.Clamp(maxPlayers, 2, 16),
                    IsPrivate = true
                }.WithRelayNetwork();

                IHostSession hostSession = await MultiplayerService.Instance.CreateSessionAsync(options);
                AttachSession(hostSession);

                string code = hostSession.Code ?? string.Empty;
                SetJoinCode(code);
                Debug.Log($"[MultiplayerSession] Relay Host session created. Join Code: {code}");
                return RelaySessionResult.Ok(code);
            }
            catch (SessionException ex)
            {
                Debug.LogWarning($"[MultiplayerSession] CreateSession failed ({ex.Error}): {ex.Message}");
                return RelaySessionResult.Fail($"Relay error ({ex.Error}): {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MultiplayerSession] CreateSession failed: {ex.Message}");
                return RelaySessionResult.Fail($"Failed to create online room: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Joins an existing Relay-backed Multiplayer Session by Join Code (automatically configures UnityTransport and starts NGO Client).
        /// </summary>
        public static async Task<RelaySessionResult> JoinRelaySessionByCodeAsync(string joinCode)
        {
            string cleanCode = string.IsNullOrWhiteSpace(joinCode) ? string.Empty : joinCode.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(cleanCode))
            {
                return RelaySessionResult.Fail("Please enter a Join Code.");
            }

            if (IsBusy)
            {
                return RelaySessionResult.Fail("A multiplayer request is already in progress.");
            }

            IsBusy = true;
            try
            {
                await LeaveSessionInternalAsync();

                bool ready = await EnsureServicesReadyAsync();
                if (!ready)
                {
                    return RelaySessionResult.Fail("Could not sign in to Unity Services. Check your internet connection.");
                }

                ISession clientSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(cleanCode);
                AttachSession(clientSession);

                string code = !string.IsNullOrEmpty(clientSession.Code) ? clientSession.Code : cleanCode;
                SetJoinCode(code);
                Debug.Log($"[MultiplayerSession] Joined Relay session with code: {code}");
                return RelaySessionResult.Ok(code);
            }
            catch (SessionException ex)
            {
                Debug.LogWarning($"[MultiplayerSession] JoinSessionByCode failed ({ex.Error}): {ex.Message}");
                return RelaySessionResult.Fail($"Could not join room ({ex.Error}): {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MultiplayerSession] JoinSessionByCode failed: {ex.Message}");
                return RelaySessionResult.Fail($"Failed to join room: {ex.Message}");
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// Leaves or deletes the currently active Multiplayer Session, if any.
        /// </summary>
        public static async Task LeaveSessionAsync()
        {
            await LeaveSessionInternalAsync();
        }

        /// <summary>
        /// Fire-and-forget cleanup wrapper for synchronous disconnect/quit callbacks.
        /// </summary>
        public static async void LeaveSessionSafe()
        {
            try
            {
                await LeaveSessionInternalAsync();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MultiplayerSession] LeaveSessionSafe ignored error: {ex.Message}");
            }
        }

        private static async Task LeaveSessionInternalAsync()
        {
            ISession session = ActiveSession;
            if (session == null)
            {
                if (!string.IsNullOrEmpty(ActiveJoinCode))
                {
                    SetJoinCode(string.Empty);
                }
                return;
            }

            DetachSession(session);
            ActiveSession = null;
            SetJoinCode(string.Empty);

            try
            {
                if (session is IHostSession hostSession)
                {
                    await hostSession.DeleteAsync();
                }
                else
                {
                    await session.LeaveAsync();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[MultiplayerSession] Session leave/delete warning: {ex.Message}");
            }
        }

        private static void AttachSession(ISession session)
        {
            if (session == null) return;
            ActiveSession = session;
            session.RemovedFromSession += HandleSessionEnded;
            session.Deleted += HandleSessionEnded;
        }

        private static void DetachSession(ISession session)
        {
            if (session == null) return;
            session.RemovedFromSession -= HandleSessionEnded;
            session.Deleted -= HandleSessionEnded;
        }

        private static void HandleSessionEnded()
        {
            if (ActiveSession != null)
            {
                DetachSession(ActiveSession);
                ActiveSession = null;
            }
            SetJoinCode(string.Empty);
        }

        private static void SetJoinCode(string code)
        {
            string normalized = code ?? string.Empty;
            if (ActiveJoinCode == normalized) return;
            ActiveJoinCode = normalized;
            OnJoinCodeChanged?.Invoke(ActiveJoinCode);
        }
    }
}
