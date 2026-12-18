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
            Color equatorAmbient;
            Color groundAmbient;
            Color fogColor;
            float sunIntensity;

            if (t >= 0.22f && t < 0.34f) // Cozy Dawn / Morning (05:17 -> 08:10)
            {
                float k = Mathf.InverseLerp(0.22f, 0.34f, t);
                sunColor = Color.Lerp(new Color(1.0f, 0.72f, 0.56f), new Color(1.0f, 0.94f, 0.84f), k);
                skyAmbient = Color.Lerp(new Color(0.56f, 0.48f, 0.68f), new Color(0.58f, 0.68f, 0.88f), k);
                equatorAmbient = Color.Lerp(new Color(0.54f, 0.42f, 0.52f), new Color(0.48f, 0.54f, 0.68f), k);
                groundAmbient = Color.Lerp(new Color(0.24f, 0.20f, 0.30f), new Color(0.28f, 0.28f, 0.36f), k);
                fogColor = Color.Lerp(new Color(0.84f, 0.68f, 0.66f), new Color(0.76f, 0.85f, 0.92f), k);
                sunIntensity = Mathf.Lerp(0.88f, 1.24f, k);
            }
            else if (t >= 0.34f && t < 0.66f) // Crisp Cozy Day (08:10 -> 15:50)
            {
                float k = Mathf.InverseLerp(0.34f, 0.66f, t);
                sunColor = Color.Lerp(new Color(1.0f, 0.94f, 0.84f), new Color(1.0f, 0.92f, 0.76f), k);
                skyAmbient = Color.Lerp(new Color(0.58f, 0.68f, 0.88f), new Color(0.62f, 0.72f, 0.88f), k);
                equatorAmbient = new Color(0.48f, 0.54f, 0.68f);
                groundAmbient = new Color(0.28f, 0.28f, 0.36f);
                fogColor = Color.Lerp(new Color(0.76f, 0.85f, 0.92f), new Color(0.78f, 0.84f, 0.88f), k);
                sunIntensity = Mathf.Lerp(1.24f, 1.32f, Mathf.Sin(k * Mathf.PI));
            }
            else if (t >= 0.66f && t < 0.82f) // Honey Golden Hour & Dusk (15:50 -> 19:40)
            {
                float k = Mathf.InverseLerp(0.66f, 0.82f, t);
                sunColor = Color.Lerp(new Color(1.0f, 0.90f, 0.72f), new Color(1.0f, 0.58f, 0.34f), k);
                skyAmbient = Color.Lerp(new Color(0.62f, 0.70f, 0.86f), new Color(0.44f, 0.38f, 0.56f), k);
                equatorAmbient = Color.Lerp(new Color(0.50f, 0.52f, 0.64f), new Color(0.56f, 0.40f, 0.44f), k);
                groundAmbient = Color.Lerp(new Color(0.28f, 0.28f, 0.36f), new Color(0.22f, 0.18f, 0.28f), k);
                fogColor = Color.Lerp(new Color(0.78f, 0.82f, 0.84f), new Color(0.54f, 0.42f, 0.48f), k);
                sunIntensity = Mathf.Lerp(1.22f, 0.72f, k);
            }
            else // Cozy Moonlit Night -> Pre-Dawn
            {
                sunColor = new Color(0.50f, 0.62f, 0.92f);
                skyAmbient = new Color(0.26f, 0.32f, 0.52f);
                equatorAmbient = new Color(0.22f, 0.26f, 0.42f);
                groundAmbient = new Color(0.14f, 0.16f, 0.26f);
                fogColor = new Color(0.15f, 0.19f, 0.32f);
                sunIntensity = 0.52f;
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
            RenderSettings.ambientEquatorColor = equatorAmbient;
            RenderSettings.ambientGroundColor = groundAmbient;
            RenderSettings.fogColor = fogColor;

            float baseLantern = IsNight ? 2.85f : (t >= 0.70f ? 2.25f : 1.15f);
            float timeSec = Time.time;
            for (int i = 0; i < _lanternLights.Count; i++)
            {
                var l = _lanternLights[i];
                if (l == null) continue;
                float flicker = 1f
                    + Mathf.Sin(timeSec * 7.3f + i * 2.1f) * 0.06f
                    + Mathf.Sin(timeSec * 13.1f + i * 3.7f) * 0.035f;
                l.intensity = baseLantern * flicker;
            }
        }
    }
}
