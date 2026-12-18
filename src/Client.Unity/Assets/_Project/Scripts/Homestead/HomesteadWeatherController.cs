using System.Threading.Tasks;
using AF.Client.Core;
using AF.Client.Network;
using AF.Client.Visuals;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class HomesteadWeatherController : MonoBehaviour
    {
        public static HomesteadWeatherController Instance { get; private set; }

        private float _rainWaterTimer = 3.0f;
        private Transform _cachedPlayer;
        private ParticleSystem _rainPs;

        public ParticleSystem RainParticleSystem => _rainPs;

        public HomesteadWeather CurrentWeather
        {
            get
            {
                var hs = GameSessionState.Instance != null ? GameSessionState.Instance.MyHomestead : null;
                return hs != null ? hs.Weather : HomesteadWeather.Sunny;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureRainParticleSystem();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            bool isRainy = CurrentWeather == HomesteadWeather.Rainy;
            UpdateRainParticleState(isRainy);

            if (!isRainy) return;

            _rainWaterTimer -= Time.deltaTime;
            if (_rainWaterTimer <= 0f)
            {
                _rainWaterTimer = 5.0f;
                var session = GameSessionState.Instance;
                if (session != null && !session.IsAuthenticated && session.MyHomestead != null)
                {
                    session.WaterAllPlantedOfflineInRain(session.MyHomestead);
                }
            }
        }

        public async Task ToggleWeatherAsync()
        {
            var session = GameSessionState.Instance;
            HomesteadWeather next = CurrentWeather == HomesteadWeather.Sunny ? HomesteadWeather.Rainy : HomesteadWeather.Sunny;
            if (session.IsAuthenticated)
            {
                var client = new BackendRestClient(session.BackendBaseUrl);
                client.SetAuthToken(session.JwtToken);
                var res = await client.SetWeatherAsync(next);
                if (res.Success && res.Data != null)
                {
                    session.SetMyHomestead(res.Data);
                }
            }
            else
            {
                session.SetWeatherOffline(next);
            }

            string weatherName = LocalizationManager.Get(next == HomesteadWeather.Rainy ? "weather.Rainy" : "weather.Sunny");
            string msg = LocalizationManager.Format("status.WEATHER_CHANGED", weatherName);
            session.SetStatus(msg);
            session.PushToast(msg);
            if (next == HomesteadWeather.Rainy) AudioSettingsManager.PlayWaterSplash();
            else AudioSettingsManager.PlayMorningChime();
        }

        private void EnsureRainParticleSystem()
        {
            if (_rainPs != null) return;
            var go = new GameObject("HomesteadRainPS");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 11.5f, 0f);

            _rainPs = go.AddComponent<ParticleSystem>();
            _rainPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _rainPs.main;
            main.duration = 2.0f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.65f, 0.85f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            main.maxParticles = 320;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.68f, 0.86f, 1.0f, 0.65f);

            var em = _rainPs.emission;
            em.enabled = false;
            em.rateOverTime = 210f;

            var shape = _rainPs.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 0.5f, 26f);

            var vel = _rainPs.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1.4f, -1.0f);
            vel.y = new ParticleSystem.MinMaxCurve(-18.5f, -16.5f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.8f, -0.4f);

            var pr = _rainPs.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Stretch;
            pr.velocityScale = 0.042f;
            pr.lengthScale = 2.6f;
            pr.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SparkStreakTexture, 1.15f);
        }

        private void UpdateRainParticleState(bool isRainy)
        {
            if (_rainPs == null) return;

            if (_cachedPlayer == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _cachedPlayer = p.transform;
            }
            if (_cachedPlayer != null)
            {
                _rainPs.transform.position = _cachedPlayer.position + new Vector3(0f, 11.5f, 0f);
            }

            var em = _rainPs.emission;
            if (em.enabled != isRainy)
            {
                em.enabled = isRainy;
                if (isRainy && !_rainPs.isPlaying) _rainPs.Play();
            }
        }
    }
}
