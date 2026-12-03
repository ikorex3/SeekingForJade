using System;
using System.Collections.Generic;
using UnityEngine;

namespace SeekingForJade.Core
{
    /// <summary>
    /// Persistent audio, display, graphics, and input settings backed by PlayerPrefs.
    /// Applies changes immediately at runtime and resets cleanly across Domain Reload-disabled sessions.
    /// </summary>
    public static class GameSettingsManager
    {
        private const string PrefMasterVol = "SFJ_MasterVolume";
        private const string PrefAmbientVol = "SFJ_AmbientVolume";
        private const string PrefSfxVol = "SFJ_SfxVolume";
        private const string PrefMouseSens = "SFJ_MouseSensitivity";
        private const string PrefInvertY = "SFJ_InvertY";
        private const string PrefFov = "SFJ_FieldOfView";
        private const string PrefResWidth = "SFJ_ResWidth";
        private const string PrefResHeight = "SFJ_ResHeight";
        private const string PrefFullscreenMode = "SFJ_FullscreenMode";
        private const string PrefVSync = "SFJ_VSync";
        private const string PrefQuality = "SFJ_QualityLevel";
        private const string PrefVoicePtt = "SFJ_VoicePushToTalk";
        private const string PrefVoiceInputVol = "SFJ_VoiceInputVolume";
        private const string PrefVoiceOutputVol = "SFJ_VoiceOutputVolume";
        private const string PrefVoiceInputDeviceId = "SFJ_VoiceInputDeviceId";

        private static bool isLoaded = false;
        private static ResolutionOption[] cachedResolutions;

        public readonly struct ResolutionOption
        {
            public readonly int Width;
            public readonly int Height;

            public ResolutionOption(int width, int height)
            {
                Width = width;
                Height = height;
            }

            public string Label => $"{Width} x {Height}";
        }

        public static float MasterVolume { get; private set; } = 0.85f;
        public static float AmbientVolume { get; private set; } = 0.80f;
        public static float SfxVolume { get; private set; } = 0.90f;
        public static float MouseSensitivity { get; private set; } = 0.10f;
        public static bool InvertY { get; private set; } = false;
        public static float FieldOfView { get; private set; } = 60f;
        public static int ResolutionWidth { get; private set; } = 1920;
        public static int ResolutionHeight { get; private set; } = 1080;
        public static int FullScreenModeIndex { get; private set; } = 0; // 0=Borderless, 1=Fullscreen, 2=Windowed
        public static bool VSyncEnabled { get; private set; } = true;
        public static int QualityLevel { get; private set; } = 0;
        public static bool VoicePushToTalk { get; private set; } = false;
        public static float VoiceInputVolume { get; private set; } = 0.50f;
        public static float VoiceOutputVolume { get; private set; } = 0.50f;
        public static string VoiceInputDeviceId { get; private set; } = "";
        public static bool HasVoicePushToTalkOverride => PlayerPrefs.HasKey(PrefVoicePtt);

        public static event Action OnSettingsChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            isLoaded = false;
            cachedResolutions = null;
            OnSettingsChanged = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeAfterSceneLoad()
        {
            EnsureLoaded();
            ApplyNonDisplaySettings();
#if !UNITY_EDITOR
            ApplyDisplaySettings();
#endif
        }

        public static void EnsureLoaded()
        {
            if (isLoaded) return;
            isLoaded = true;

            int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
            int defaultQuality = QualitySettings.GetQualityLevel();

            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVol, 0.85f));
            AmbientVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefAmbientVol, 0.80f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVol, 0.90f));
            MouseSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(PrefMouseSens, 0.10f), 0.03f, 0.35f);
            InvertY = PlayerPrefs.GetInt(PrefInvertY, 0) != 0;
            FieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(PrefFov, 60f), 55f, 95f);

            int fallbackW = Screen.currentResolution.width > 0 ? Screen.currentResolution.width : 1920;
            int fallbackH = Screen.currentResolution.height > 0 ? Screen.currentResolution.height : 1080;
            ResolutionWidth = Mathf.Max(1024, PlayerPrefs.GetInt(PrefResWidth, fallbackW));
            ResolutionHeight = Mathf.Max(600, PlayerPrefs.GetInt(PrefResHeight, fallbackH));
            FullScreenModeIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefFullscreenMode, 0), 0, 2);
            VSyncEnabled = PlayerPrefs.GetInt(PrefVSync, 1) != 0;
            QualityLevel = Mathf.Clamp(PlayerPrefs.GetInt(PrefQuality, defaultQuality), 0, maxQuality);
            VoicePushToTalk = PlayerPrefs.GetInt(PrefVoicePtt, 0) != 0;
            VoiceInputVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVoiceInputVol, 0.50f));
            VoiceOutputVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVoiceOutputVol, 0.50f));
            VoiceInputDeviceId = PlayerPrefs.GetString(PrefVoiceInputDeviceId, "");
        }

        public static ResolutionOption[] GetAvailableResolutions()
        {
            if (cachedResolutions != null && cachedResolutions.Length > 0)
            {
                return cachedResolutions;
            }

            List<ResolutionOption> list = new List<ResolutionOption>();
            HashSet<long> seen = new HashSet<long>();
            Resolution[] systemRes = Screen.resolutions;

            if (systemRes != null)
            {
                for (int i = systemRes.Length - 1; i >= 0; i--)
                {
                    int w = systemRes[i].width;
                    int h = systemRes[i].height;
                    if (w < 1024 || h < 600) continue;

                    long key = ((long)w << 16) | (uint)h;
                    if (seen.Add(key))
                    {
                        list.Add(new ResolutionOption(w, h));
                    }
                }
            }

            if (list.Count == 0)
            {
                list.Add(new ResolutionOption(2560, 1440));
                list.Add(new ResolutionOption(1920, 1080));
                list.Add(new ResolutionOption(1600, 900));
                list.Add(new ResolutionOption(1280, 720));
            }

            cachedResolutions = list.ToArray();
            return cachedResolutions;
        }

        public static int FindResolutionIndex(int width, int height)
        {
            ResolutionOption[] options = GetAvailableResolutions();
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i].Width == width && options[i].Height == height)
                {
                    return i;
                }
            }
            return 0;
        }

        public static string GetFullScreenModeLabel(int modeIndex)
        {
            switch (Mathf.Clamp(modeIndex, 0, 2))
            {
                case 0: return "Fullscreen Window";
                case 1: return "Fullscreen";
                default: return "Windowed";
            }
        }

        public static void SetMasterVolume(float value)
        {
            EnsureLoaded();
            MasterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMasterVol, MasterVolume);
            PlayerPrefs.Save();
            AudioListener.volume = MasterVolume;
            OnSettingsChanged?.Invoke();
        }

        public static void SetAmbientVolume(float value)
        {
            EnsureLoaded();
            AmbientVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefAmbientVol, AmbientVolume);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetSfxVolume(float value)
        {
            EnsureLoaded();
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetMouseSensitivity(float value)
        {
            EnsureLoaded();
            MouseSensitivity = Mathf.Clamp(value, 0.03f, 0.35f);
            PlayerPrefs.SetFloat(PrefMouseSens, MouseSensitivity);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetInvertY(bool invert)
        {
            EnsureLoaded();
            InvertY = invert;
            PlayerPrefs.SetInt(PrefInvertY, InvertY ? 1 : 0);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetFieldOfView(float fov)
        {
            EnsureLoaded();
            FieldOfView = Mathf.Clamp(fov, 55f, 95f);
            PlayerPrefs.SetFloat(PrefFov, FieldOfView);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetVSync(bool enabled)
        {
            EnsureLoaded();
            VSyncEnabled = enabled;
            PlayerPrefs.SetInt(PrefVSync, VSyncEnabled ? 1 : 0);
            PlayerPrefs.Save();
            QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;
            OnSettingsChanged?.Invoke();
        }

        public static void SetQualityLevel(int level)
        {
            EnsureLoaded();
            int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
            QualityLevel = Mathf.Clamp(level, 0, maxQuality);
            PlayerPrefs.SetInt(PrefQuality, QualityLevel);
            PlayerPrefs.Save();
            QualitySettings.SetQualityLevel(QualityLevel, true);
            QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;
            OnSettingsChanged?.Invoke();
        }

        public static void SetDisplaySettings(int width, int height, int fullScreenModeIndex)
        {
            EnsureLoaded();
            ResolutionWidth = Mathf.Max(1024, width);
            ResolutionHeight = Mathf.Max(600, height);
            FullScreenModeIndex = Mathf.Clamp(fullScreenModeIndex, 0, 2);

            PlayerPrefs.SetInt(PrefResWidth, ResolutionWidth);
            PlayerPrefs.SetInt(PrefResHeight, ResolutionHeight);
            PlayerPrefs.SetInt(PrefFullscreenMode, FullScreenModeIndex);
            PlayerPrefs.Save();

            ApplyDisplaySettings();
            OnSettingsChanged?.Invoke();
        }

        public static void SetVoicePushToTalk(bool pushToTalk)
        {
            EnsureLoaded();
            VoicePushToTalk = pushToTalk;
            PlayerPrefs.SetInt(PrefVoicePtt, VoicePushToTalk ? 1 : 0);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetVoiceInputVolume(float normalizedVolume)
        {
            EnsureLoaded();
            VoiceInputVolume = Mathf.Clamp01(normalizedVolume);
            PlayerPrefs.SetFloat(PrefVoiceInputVol, VoiceInputVolume);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetVoiceOutputVolume(float normalizedVolume)
        {
            EnsureLoaded();
            VoiceOutputVolume = Mathf.Clamp01(normalizedVolume);
            PlayerPrefs.SetFloat(PrefVoiceOutputVol, VoiceOutputVolume);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetVoiceInputDeviceId(string deviceId)
        {
            EnsureLoaded();
            VoiceInputDeviceId = deviceId ?? "";
            PlayerPrefs.SetString(PrefVoiceInputDeviceId, VoiceInputDeviceId);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static int ToVivoxVolumeDb(float normalized01)
        {
            return Mathf.RoundToInt(Mathf.Lerp(-50f, 50f, Mathf.Clamp01(normalized01)));
        }

        public static void ApplyDisplaySettings()
        {
            EnsureLoaded();
            FullScreenMode mode = FullScreenModeIndex switch
            {
                1 => FullScreenMode.ExclusiveFullScreen,
                2 => FullScreenMode.Windowed,
                _ => FullScreenMode.FullScreenWindow
            };
            Screen.SetResolution(ResolutionWidth, ResolutionHeight, mode);
        }

        public static void ResetToDefaults()
        {
            EnsureLoaded();
            MasterVolume = 0.85f;
            AmbientVolume = 0.80f;
            SfxVolume = 0.90f;
            MouseSensitivity = 0.10f;
            InvertY = false;
            FieldOfView = 60f;
            VSyncEnabled = true;

            ResolutionOption[] options = GetAvailableResolutions();
            int idx1080 = FindResolutionIndex(1920, 1080);
            ResolutionOption res = options[Mathf.Clamp(idx1080, 0, options.Length - 1)];
            ResolutionWidth = res.Width;
            ResolutionHeight = res.Height;
            FullScreenModeIndex = 0;

            int maxQuality = Mathf.Max(0, QualitySettings.names.Length - 1);
            QualityLevel = maxQuality;
            VoicePushToTalk = false;
            VoiceInputVolume = 0.50f;
            VoiceOutputVolume = 0.50f;
            VoiceInputDeviceId = "";

            PlayerPrefs.SetFloat(PrefMasterVol, MasterVolume);
            PlayerPrefs.SetFloat(PrefAmbientVol, AmbientVolume);
            PlayerPrefs.SetFloat(PrefSfxVol, SfxVolume);
            PlayerPrefs.SetFloat(PrefMouseSens, MouseSensitivity);
            PlayerPrefs.SetInt(PrefInvertY, 0);
            PlayerPrefs.SetFloat(PrefFov, FieldOfView);
            PlayerPrefs.SetInt(PrefVSync, 1);
            PlayerPrefs.SetInt(PrefResWidth, ResolutionWidth);
            PlayerPrefs.SetInt(PrefResHeight, ResolutionHeight);
            PlayerPrefs.SetInt(PrefFullscreenMode, FullScreenModeIndex);
            PlayerPrefs.SetInt(PrefQuality, QualityLevel);
            PlayerPrefs.SetInt(PrefVoicePtt, 0);
            PlayerPrefs.SetFloat(PrefVoiceInputVol, VoiceInputVolume);
            PlayerPrefs.SetFloat(PrefVoiceOutputVol, VoiceOutputVolume);
            PlayerPrefs.SetString(PrefVoiceInputDeviceId, "");
            PlayerPrefs.Save();

            ApplyNonDisplaySettings();
            ApplyDisplaySettings();
            OnSettingsChanged?.Invoke();
        }

        private static void ApplyNonDisplaySettings()
        {
            AudioListener.volume = MasterVolume;
            if (QualitySettings.names.Length > 0)
            {
                QualitySettings.SetQualityLevel(Mathf.Clamp(QualityLevel, 0, QualitySettings.names.Length - 1), true);
            }
            QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;
        }
    }
}
