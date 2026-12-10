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

        private float _rainVfxTimer;
        private float _rainWaterTimer = 3.0f;
        private Transform _cachedPlayer;
        private Material _rainDropMaterial;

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
        }

        private void OnDestroy()
        {
            if (_rainDropMaterial != null) Destroy(_rainDropMaterial);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (CurrentWeather != HomesteadWeather.Rainy) return;

            if (!Application.isBatchMode && Application.isPlaying)
            {
                _rainVfxTimer -= Time.deltaTime;
                if (_rainVfxTimer <= 0f)
                {
                    _rainVfxTimer = 0.08f;
                    SpawnRainStreaks();
                }
            }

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

        private void SpawnRainStreaks()
        {
            if (_cachedPlayer == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _cachedPlayer = p.transform;
            }
            Vector3 center = _cachedPlayer != null ? _cachedPlayer.position : Vector3.zero;
            if (_rainDropMaterial == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) sh = Shader.Find("Standard");
                _rainDropMaterial = new Material(sh);
                Color col = new Color(0.55f, 0.80f, 1.0f, 0.85f);
                if (_rainDropMaterial.HasProperty("_BaseColor")) _rainDropMaterial.SetColor("_BaseColor", col);
                _rainDropMaterial.color = col;
            }

            Mesh chip = LowPolyMeshFactory.CreateRockChipMesh();
            for (int i = 0; i < 3; i++)
            {
                var drop = new GameObject("RainStreak");
                drop.transform.position = center + new Vector3(Random.Range(-11f, 11f), 9.5f, Random.Range(-11f, 11f));
                drop.transform.localScale = new Vector3(0.22f, 2.8f, 0.22f);
                var mf = drop.AddComponent<MeshFilter>();
                mf.sharedMesh = chip;
                var mr = drop.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _rainDropMaterial;
                var chipComp = drop.AddComponent<LowPolyFractureChip>();
                chipComp.Launch(new Vector3(-1.2f, -15.5f, -0.5f), Vector3.zero, 0.72f);
            }
        }
    }
}
