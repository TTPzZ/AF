using System;
using System.IO;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;

namespace AF.Client.Core
{
    [Serializable]
    public class AfClientConfigFile
    {
        public string backendBaseUrl = string.Empty;
        public string defaultHostAddress = string.Empty;
    }

    public static class ClientRuntimeConfig
    {
        public const string DefaultBackendUrl = "http://localhost:18080";
        public const string DefaultHostAddress = "127.0.0.1";
        private const string PrefBackendUrl = "af_backend_url";
        private const string PrefHostAddress = "af_host_address";
        private const string PrefGroundIndicator = "af_show_ground_indicator";
        private const string PrefCameraSensitivity = "AF_CameraSensitivity";
        private const string PrefLiquidGlassBlur = "af_liquid_glass_blur";
        public const float DefaultCameraSensitivity = 1.0f;
        public const string ConfigFileName = "af-config.json";

        public static event Action<bool> GroundIndicatorSettingChanged;
        public static event Action<float> CameraSensitivityChanged;
        public static event Action<bool> LiquidGlassBlurSettingChanged;

        public static string LoadBackendUrl()
        {
            var env = Environment.GetEnvironmentVariable("AF_LIVE_BACKEND_URL");
            if (!string.IsNullOrWhiteSpace(env))
            {
                return NormalizeUrl(env);
            }

            var cfg = TryReadConfigFile();
            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.backendBaseUrl))
            {
                return NormalizeUrl(cfg.backendBaseUrl);
            }

            try
            {
                string saved = PlayerPrefs.GetString(PrefBackendUrl, string.Empty);
                if (!string.IsNullOrWhiteSpace(saved))
                {
                    return NormalizeUrl(saved);
                }
            }
            catch
            {
                // PlayerPrefs cannot be read from MonoBehaviour field initializers or non-main threads.
            }

            return DefaultBackendUrl;
        }

        public static void SaveBackendUrl(string url)
        {
            string normalized = NormalizeUrl(url);
            if (string.IsNullOrEmpty(normalized)) return;
            PlayerPrefs.SetString(PrefBackendUrl, normalized);
            PlayerPrefs.Save();
        }

        public static string LoadHostAddress()
        {
            var cfg = TryReadConfigFile();
            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.defaultHostAddress))
            {
                return cfg.defaultHostAddress.Trim();
            }

            try
            {
                string saved = PlayerPrefs.GetString(PrefHostAddress, string.Empty);
                if (!string.IsNullOrWhiteSpace(saved))
                {
                    return saved.Trim();
                }
            }
            catch
            {
                // PlayerPrefs cannot be read outside Unity lifecycle/main thread.
            }

            return DefaultHostAddress;
        }

        public static void SaveHostAddress(string hostIp)
        {
            string trimmed = string.IsNullOrWhiteSpace(hostIp) ? DefaultHostAddress : hostIp.Trim();
            PlayerPrefs.SetString(PrefHostAddress, trimmed);
            PlayerPrefs.Save();
        }

        public static bool LoadShowGroundIndicator()
        {
            try
            {
                return PlayerPrefs.GetInt(PrefGroundIndicator, 1) != 0;
            }
            catch
            {
                return true;
            }
        }

        public static void SaveShowGroundIndicator(bool show)
        {
            try
            {
                PlayerPrefs.SetInt(PrefGroundIndicator, show ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch
            {
                // Ignore if unavailable outside Unity lifecycle
            }
            GroundIndicatorSettingChanged?.Invoke(show);
        }

        public static float LoadCameraSensitivity()
        {
            try
            {
                float saved = PlayerPrefs.GetFloat(PrefCameraSensitivity, DefaultCameraSensitivity);
                return Mathf.Clamp(saved, 0.25f, 3.0f);
            }
            catch
            {
                return DefaultCameraSensitivity;
            }
        }

        public static void SaveCameraSensitivity(float value)
        {
            float clamped = Mathf.Clamp(value, 0.25f, 3.0f);
            try
            {
                PlayerPrefs.SetFloat(PrefCameraSensitivity, clamped);
                PlayerPrefs.Save();
            }
            catch
            {
                // Ignore if unavailable outside Unity lifecycle
            }
            CameraSensitivityChanged?.Invoke(clamped);
        }

        public static bool LoadLiquidGlassBlur()
        {
            try
            {
                return PlayerPrefs.GetInt(PrefLiquidGlassBlur, 1) != 0;
            }
            catch
            {
                return true;
            }
        }

        public static void SaveLiquidGlassBlur(bool enabled)
        {
            try
            {
                PlayerPrefs.SetInt(PrefLiquidGlassBlur, enabled ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch
            {
                // Ignore if unavailable outside Unity lifecycle
            }
            LiquidGlassBlurSettingChanged?.Invoke(enabled);
        }

        public static string NormalizeUrl(string url)
        {
            return string.IsNullOrWhiteSpace(url) ? string.Empty : url.Trim().TrimEnd('/');
        }

        public static string DetectLocalLanIpv4()
        {
            try
            {
                string fallback = null;
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up) continue;
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    string desc = ni.Description ?? string.Empty;
                    if (desc.IndexOf("vEthernet", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                    var ipProps = ni.GetIPProperties();
                    foreach (var ua in ipProps.UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        string ip = ua.Address.ToString();
                        if (ip.StartsWith("127.", StringComparison.Ordinal) || ip.StartsWith("169.254.", StringComparison.Ordinal))
                        {
                            continue;
                        }
                        if (ip.StartsWith("192.168.", StringComparison.Ordinal) || ip.StartsWith("10.", StringComparison.Ordinal))
                        {
                            return ip;
                        }
                        if (fallback == null) fallback = ip;
                    }
                }
                if (!string.IsNullOrEmpty(fallback)) return fallback;
            }
            catch
            {
                // Ignore interface enumeration issues and fall back cleanly
            }
            return DefaultHostAddress;
        }

        private static AfClientConfigFile TryReadConfigFile()
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Application.dataPath);
                if (!string.IsNullOrEmpty(exeDir))
                {
                    string besideExe = Path.Combine(exeDir, ConfigFileName);
                    if (File.Exists(besideExe))
                    {
                        return JsonUtility.FromJson<AfClientConfigFile>(File.ReadAllText(besideExe));
                    }
                }

                string persistent = Path.Combine(Application.persistentDataPath, ConfigFileName);
                if (File.Exists(persistent))
                {
                    return JsonUtility.FromJson<AfClientConfigFile>(File.ReadAllText(persistent));
                }
            }
            catch
            {
                // Ignore invalid config JSON
            }
            return null;
        }
    }
}
