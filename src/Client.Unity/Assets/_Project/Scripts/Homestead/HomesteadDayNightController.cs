using System;
using System.Collections.Generic;
using AF.Client.Core;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class HomesteadDayNightController : MonoBehaviour
    {
        public static HomesteadDayNightController Instance { get; private set; }

        [SerializeField] private float fullDayDurationSeconds = 360f;
        [SerializeField] private float normalizedTimeOfDay = 0.29f; // ~07:00

        private Light _sunLight;
        private readonly List<Light> _lanternLights = new List<Light>();
        private float _lastLightScanTime = -10f;

        public float NormalizedTimeOfDay => normalizedTimeOfDay;

        public int CurrentHour => Mathf.FloorToInt(normalizedTimeOfDay * 24f) % 24;
        public int CurrentMinute => Mathf.FloorToInt((normalizedTimeOfDay * 24f * 60f)) % 60;
        public string FormattedClock => $"{CurrentHour:00}:{CurrentMinute:00}";

        public string DayPhaseKey
        {
            get
            {
                int hr = CurrentHour;
                if (hr >= 6 && hr < 12) return "ui.phase_morning";
                if (hr >= 12 && hr < 17) return "ui.phase_afternoon";
                if (hr >= 17 && hr < 20) return "ui.phase_evening";
                return "ui.phase_night";
            }
        }

        public bool IsNight => CurrentHour >= 19 || CurrentHour < 6;

        public event Action DayAdvanced;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            FindSceneLights();
            ApplyLighting();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (fullDayDurationSeconds > 1f)
            {
                normalizedTimeOfDay += Time.deltaTime / fullDayDurationSeconds;
                if (normalizedTimeOfDay >= 1.0f)
                {
                    normalizedTimeOfDay -= 1.0f;
                }
            }

            if (_sunLight == null || Time.unscaledTime - _lastLightScanTime > 4f)
            {
                FindSceneLights();
            }

            ApplyLighting();
        }

        public void SetTimeOfDay(float normalized01)
        {
            normalizedTimeOfDay = Mathf.Repeat(normalized01, 1f);
            FindSceneLights();
            ApplyLighting();
        }

        public void AdvanceToNextMorning()
        {
            normalizedTimeOfDay = 0.291667f; // 07:00
            FindSceneLights();
            ApplyLighting();
            DayAdvanced?.Invoke();
        }

        public void FindSceneLights()
        {
            _lastLightScanTime = Time.unscaledTime;
            _lanternLights.Clear();

            var allLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allLights.Length; i++)
            {
                var l = allLights[i];
                if (l == null) continue;
                if (l.type == LightType.Directional && _sunLight == null)
                {
                    _sunLight = l;
                }
                else if (l.type == LightType.Point && l.gameObject.name.Contains("Lantern"))
                {
                    _lanternLights.Add(l);
                }
            }
        }

        private void ApplyLighting()
        {
            float t = normalizedTimeOfDay;
            Color sunColor;
            Color skyAmbient;
            Color fogColor;
            float sunIntensity;

            if (t >= 0.25f && t < 0.55f) // Morning -> Midday (06:00 -> 13:12)
            {
                float k = Mathf.InverseLerp(0.25f, 0.55f, t);
                sunColor = Color.Lerp(new Color(1.0f, 0.86f, 0.68f), new Color(1.0f, 0.96f, 0.88f), k);
                skyAmbient = Color.Lerp(new Color(0.54f, 0.62f, 0.78f), new Color(0.60f, 0.72f, 0.86f), k);
                fogColor = Color.Lerp(new Color(0.75f, 0.78f, 0.84f), new Color(0.70f, 0.78f, 0.86f), k);
                sunIntensity = Mathf.Lerp(1.05f, 1.30f, k);
            }
            else if (t >= 0.55f && t < 0.78f) // Afternoon -> Golden Hour (13:12 -> 18:43)
            {
                float k = Mathf.InverseLerp(0.55f, 0.78f, t);
                sunColor = Color.Lerp(new Color(1.0f, 0.96f, 0.88f), new Color(1.0f, 0.64f, 0.36f), k);
                skyAmbient = Color.Lerp(new Color(0.60f, 0.72f, 0.86f), new Color(0.56f, 0.44f, 0.52f), k);
                fogColor = Color.Lerp(new Color(0.70f, 0.78f, 0.86f), new Color(0.66f, 0.50f, 0.44f), k);
                sunIntensity = Mathf.Lerp(1.30f, 0.92f, k);
            }
            else if (t >= 0.78f && t < 0.86f) // Dusk -> Night
            {
                float k = Mathf.InverseLerp(0.78f, 0.86f, t);
                sunColor = Color.Lerp(new Color(1.0f, 0.64f, 0.36f), new Color(0.45f, 0.56f, 0.88f), k);
                skyAmbient = Color.Lerp(new Color(0.56f, 0.44f, 0.52f), new Color(0.24f, 0.30f, 0.48f), k);
                fogColor = Color.Lerp(new Color(0.66f, 0.50f, 0.44f), new Color(0.14f, 0.18f, 0.30f), k);
                sunIntensity = Mathf.Lerp(0.92f, 0.48f, k);
            }
            else // Night -> Dawn
            {
                sunColor = new Color(0.45f, 0.56f, 0.88f);
                skyAmbient = new Color(0.24f, 0.30f, 0.48f);
                fogColor = new Color(0.14f, 0.18f, 0.30f);
                sunIntensity = 0.48f;
            }

            if (_sunLight != null)
            {
                _sunLight.color = sunColor;
                _sunLight.intensity = sunIntensity;
                float pitch = Mathf.Lerp(28f, 65f, Mathf.Sin(Mathf.Clamp01((t - 0.20f) / 0.65f) * Mathf.PI));
                float yaw = -45f + t * 90f;
                _sunLight.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }

            RenderSettings.ambientSkyColor = skyAmbient;
            RenderSettings.fogColor = fogColor;

            float lanternBoost = IsNight ? 2.8f : (t >= 0.72f ? 2.1f : 1.15f);
            for (int i = 0; i < _lanternLights.Count; i++)
            {
                if (_lanternLights[i] != null)
                {
                    _lanternLights[i].intensity = lanternBoost;
                }
            }
        }
    }
}
