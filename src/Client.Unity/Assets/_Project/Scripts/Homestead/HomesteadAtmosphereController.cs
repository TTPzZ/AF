using System;
using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.Visuals;
using AF.Shared.Enums;
using UnityEngine;

namespace AF.Client.Homestead
{
    public class HomesteadAtmosphereController : MonoBehaviour
    {
        public static HomesteadAtmosphereController Instance { get; private set; }

        private ParticleSystem _firefliesPs;
        private ParticleSystem _dayPetalsPs;
        private ParticleSystem _pondRainRipplesPs;
        private Transform _stationFxRoot;
        private readonly List<GameObject> _stationFxObjects = new List<GameObject>();

        public ParticleSystem FirefliesParticleSystem => _firefliesPs;
        public ParticleSystem DayPetalsParticleSystem => _dayPetalsPs;
        public ParticleSystem PondRainRipplesParticleSystem => _pondRainRipplesPs;
        public int ActiveStationFxCount => _stationFxObjects.Count;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureAmbientParticles();
        }

        private void Start()
        {
            RefreshStationAtmosphereFx();
            UpdateAmbientEmission();
        }

        private void OnEnable()
        {
            if (GameSessionState.HasInstance)
            {
                GameSessionState.Instance.HomesteadUpdated += RefreshStationAtmosphereFx;
            }
        }

        private void OnDisable()
        {
            if (GameSessionState.HasInstance)
            {
                GameSessionState.Instance.HomesteadUpdated -= RefreshStationAtmosphereFx;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            UpdateAmbientEmission();
        }

        public void RefreshStationAtmosphereFx()
        {
            EnsureStationRoot();
            for (int i = 0; i < _stationFxObjects.Count; i++)
            {
                if (_stationFxObjects[i] != null)
                {
                    Destroy(_stationFxObjects[i]);
                }
            }
            _stationFxObjects.Clear();

            var portal = GameObject.Find("PortalToBossArena");
            if (portal != null)
            {
                AttachPortalVortexFx(portal.transform);
            }

            var cauldron = GameObject.Find("AlchemyCauldronStation");
            if (cauldron != null)
            {
                AttachAlchemyCauldronFx(cauldron.transform, new Vector3(0f, 0.98f, 0f));
            }

            var cottage = GameObject.Find("FarmCottageBed");
            if (cottage != null)
            {
                AttachCottageAtmosphereFx(cottage.transform);
            }

            var shopStand = GameObject.Find("FarmShopStand");
            if (shopStand != null)
            {
                AttachWarmPointLight(shopStand.transform, "Lantern_ShopStand", new Vector3(0f, 1.85f, 0.35f),
                    new Color(1.0f, 0.80f, 0.45f), 1.15f, 6.5f);
            }

            var grid = HomesteadGridManager.Instance;
            if (grid != null)
            {
                var markers = grid.GetComponentsInChildren<HomesteadStructureMarker>(true);
                for (int i = 0; i < markers.Length; i++)
                {
                    var m = markers[i];
                    if (m == null) continue;
                    switch (m.StructureType)
                    {
                        case HomesteadStructureType.CookingStation:
                            AttachCookingStationFx(m.transform);
                            break;
                        case HomesteadStructureType.Forge:
                            AttachForgeFx(m.transform);
                            break;
                        case HomesteadStructureType.AlchemyCauldron:
                            AttachAlchemyCauldronFx(m.transform, new Vector3(0f, 0.98f, 0f));
                            break;
                        case HomesteadStructureType.BedCottage:
                            AttachCottageAtmosphereFx(m.transform);
                            break;
                        case HomesteadStructureType.Fountain:
                            AttachFountainMistFx(m.transform);
                            break;
                    }
                }
            }

            if (HomesteadDayNightController.Instance != null)
            {
                HomesteadDayNightController.Instance.FindSceneLights();
            }
        }

        private void EnsureAmbientParticles()
        {
            if (_firefliesPs == null)
            {
                _firefliesPs = CreateFirefliesSystem();
            }
            if (_dayPetalsPs == null)
            {
                _dayPetalsPs = CreateDayPetalsSystem();
            }
            if (_pondRainRipplesPs == null)
            {
                _pondRainRipplesPs = CreatePondRainRipplesSystem();
            }
        }

        private void UpdateAmbientEmission()
        {
            var dn = HomesteadDayNightController.Instance;
            var weather = HomesteadWeatherController.Instance;
            bool isRainy = weather != null && weather.CurrentWeather == HomesteadWeather.Rainy;
            bool isEveningOrNight = dn != null && (dn.IsNight || dn.NormalizedTimeOfDay >= 0.74f);
            bool isDaytime = dn == null || (!dn.IsNight && dn.NormalizedTimeOfDay < 0.76f);

            SetEmission(_firefliesPs, isEveningOrNight && !isRainy);
            SetEmission(_dayPetalsPs, isDaytime && !isRainy);
            SetEmission(_pondRainRipplesPs, isRainy);
        }

        private static void SetEmission(ParticleSystem ps, bool enabled)
        {
            if (ps == null) return;
            var em = ps.emission;
            if (em.enabled != enabled)
            {
                em.enabled = enabled;
                if (enabled && !ps.isPlaying) ps.Play();
            }
        }

        private void EnsureStationRoot()
        {
            if (_stationFxRoot != null) return;
            var existing = transform.Find("StationAtmosphereFxRoot");
            if (existing != null)
            {
                _stationFxRoot = existing;
                return;
            }
            var go = new GameObject("StationAtmosphereFxRoot");
            go.transform.SetParent(transform, false);
            _stationFxRoot = go.transform;
        }

        private ParticleSystem CreateFirefliesSystem()
        {
            var go = new GameObject("NightFirefliesPS");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 1.6f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 4.0f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 5.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.86f, 1.0f, 0.36f, 0.92f),
                new Color(1.0f, 0.88f, 0.32f, 0.92f));

            var em = ps.emission;
            em.enabled = false;
            em.rateOverTime = 14f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(44f, 3.0f, 44f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.65f;
            noise.frequency = 0.45f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.92f, 1.0f, 0.42f), 0f), new GradientColorKey(new Color(1.0f, 0.86f, 0.32f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.30f), new GradientAlphaKey(0.95f, 0.72f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SoftGlowTexture, 2.2f);
            return ps;
        }

        private ParticleSystem CreateDayPetalsSystem()
        {
            var go = new GameObject("DaytimeLeavesPetalsPS");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 7.5f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 5.0f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5.5f, 8.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.60f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.42f, 0.82f, 0.40f, 0.78f),
                new Color(1.0f, 0.80f, 0.88f, 0.82f));

            var em = ps.emission;
            em.enabled = false;
            em.rateOverTime = 7f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(42f, 2.5f, 42f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.35f, 0.85f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.15f, -0.70f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.55f;
            noise.frequency = 0.35f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.2f), new GradientAlphaKey(0.75f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = AFVfxMaterialProvider.GetAlphaParticleMaterial(AFVfxMaterialProvider.DustPuffTexture);
            return ps;
        }

        private ParticleSystem CreatePondRainRipplesSystem()
        {
            var go = new GameObject("PondRainRipplesPS");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(-26.15f, 0.14f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 2.0f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.72f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            main.maxParticles = 32;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.85f, 0.96f, 1.0f, 0.85f);

            var em = ps.emission;
            em.enabled = false;
            em.rateOverTime = 16f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6.4f, 0.05f, 8.6f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.35f, 1f, 2.4f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.86f, 0.96f, 1.0f), 0f), new GradientColorKey(new Color(0.70f, 0.90f, 1.0f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            pr.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SoftRingTexture, 1.15f);
            return ps;
        }

        private void AttachPortalVortexFx(Transform target)
        {
            var holder = CreateHolder("PortalVortexFx", target.TransformPoint(new Vector3(0f, 1.45f, 0f)));
            var ps = holder.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 2.5f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            main.maxParticles = 32;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.72f, 0.42f, 1.0f, 0.90f),
                new Color(0.36f, 0.88f, 1.0f, 0.90f));

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 14f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.72f;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(0f);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(1.8f);
            vel.radial = new ParticleSystem.MinMaxCurve(-0.35f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.68f, 0.44f, 1.0f), 0f), new GradientColorKey(new Color(0.42f, 0.90f, 1.0f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.35f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.StarFlare4PtTexture, 1.9f);
            ps.Play();

            AddPointLight(holder, "PortalGlowLight", new Color(0.66f, 0.42f, 1.0f), 1.6f, 8.0f);
        }

        private void AttachAlchemyCauldronFx(Transform target, Vector3 localOffset)
        {
            var holder = CreateHolder("CauldronBubblesFx", target.TransformPoint(localOffset));
            var ps = holder.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 2.0f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.24f, 0.96f, 0.62f, 0.90f),
                new Color(0.48f, 1.0f, 0.82f, 0.90f));

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 9f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.28f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(new Color(0.26f, 0.96f, 0.66f), 0f), new GradientColorKey(new Color(0.60f, 1.0f, 0.86f), 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SoftGlowTexture, 1.85f);
            ps.Play();

            AddPointLight(holder, "CauldronGlowLight", new Color(0.28f, 0.94f, 0.66f), 1.25f, 6.0f);
        }

        private void AttachCottageAtmosphereFx(Transform target)
        {
            var holder = CreateHolder("CottageChimneySmokeFx", target.TransformPoint(new Vector3(0.52f, 2.38f, -0.52f)));
            ConfigureSmokeParticleSystem(holder, 4.5f, 0.28f);

            var lightHolder = CreateHolder("Lantern_CottageWindow", target.TransformPoint(new Vector3(0f, 1.15f, -0.45f)));
            AddPointLight(lightHolder, "Lantern_CottageWindowLight", new Color(1.0f, 0.78f, 0.42f), 1.4f, 7.0f);
        }

        private void AttachCookingStationFx(Transform target)
        {
            var holder = CreateHolder("CookingChimneySmokeFx", target.TransformPoint(new Vector3(0.45f, 1.95f, -0.25f)));
            ConfigureSmokeParticleSystem(holder, 5.5f, 0.24f);
            AddPointLight(holder, "CookingHearthLight", new Color(1.0f, 0.62f, 0.28f), 1.25f, 6.0f);
        }

        private void AttachForgeFx(Transform target)
        {
            var holder = CreateHolder("ForgeChimneySmokeFx", target.TransformPoint(new Vector3(-0.28f, 2.02f, -0.22f)));
            ConfigureSmokeParticleSystem(holder, 6.0f, 0.26f);

            var embersHolder = new GameObject("ForgeEmbersPS");
            embersHolder.transform.SetParent(holder.transform, false);
            embersHolder.transform.position = target.TransformPoint(new Vector3(-0.28f, 0.75f, 0.35f));

            var ps = embersHolder.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 2.0f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.90f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.56f, 0.16f, 0.95f),
                new Color(1.0f, 0.86f, 0.30f, 0.95f));

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 10f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.14f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Stretch;
            pr.velocityScale = 0.06f;
            pr.lengthScale = 1.6f;
            pr.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SparkStreakTexture, 2.1f);
            ps.Play();

            AddPointLight(embersHolder, "ForgeEmberLight", new Color(1.0f, 0.52f, 0.18f), 1.55f, 7.0f);
        }

        private void AttachFountainMistFx(Transform target)
        {
            var holder = CreateHolder("FountainMistFx", target.TransformPoint(new Vector3(0f, 1.38f, 0f)));
            var ps = holder.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 2.0f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.0f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.gravityModifier = 0.55f;
            main.maxParticles = 28;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.56f, 0.90f, 1.0f, 0.85f);

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = 14f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.12f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = AFVfxMaterialProvider.GetAdditiveParticleMaterial(AFVfxMaterialProvider.SoftGlowTexture, 1.35f);
            ps.Play();
        }

        private void AttachWarmPointLight(Transform target, string lightName, Vector3 localOffset, Color color, float intensity, float range)
        {
            var holder = CreateHolder(lightName, target.TransformPoint(localOffset));
            AddPointLight(holder, lightName, color, intensity, range);
        }

        private GameObject CreateHolder(string name, Vector3 worldPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_stationFxRoot, false);
            go.transform.position = worldPos;
            _stationFxObjects.Add(go);
            return go;
        }

        private static void ConfigureSmokeParticleSystem(GameObject host, float rate, float sizeScale)
        {
            var ps = host.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 4.0f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.78f);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeScale * 0.75f, sizeScale * 1.25f);
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = new Color(0.92f, 0.90f, 0.88f, 0.48f);

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.08f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
            vel.y = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
            vel.z = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.55f, 1f, 2.2f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.85f, 0.88f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.48f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(grad);

            var pr = ps.GetComponent<ParticleSystemRenderer>();
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.sharedMaterial = AFVfxMaterialProvider.GetAlphaParticleMaterial(AFVfxMaterialProvider.DustPuffTexture);
            ps.Play();
        }

        private static Light AddPointLight(GameObject host, string childName, Color color, float intensity, float range)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(host.transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }
    }
}
