using System.Collections.Generic;
using UnityEngine;

namespace AF.Client.Visuals
{
    public static class AFVfxMaterialProvider
    {
        public const string GlowingSlashResourcePath = "AFVfx/Mat_AFVfx_GlowingSlash";
        public const string ParticleAdditiveResourcePath = "AFVfx/Mat_AFVfx_ParticleAdditive";
        public const string ParticleAlphaResourcePath = "AFVfx/Mat_AFVfx_ParticleAlpha";

        private static Material _refGlowingSlash;
        private static Material _refParticleAdditive;
        private static Material _refParticleAlpha;

        private static Texture2D _softGlowTex;
        private static Texture2D _sparkStreakTex;
        private static Texture2D _softRingTex;
        private static Texture2D _starFlare4PtTex;
        private static Texture2D _dustPuffTex;
        private static Texture2D _slashStreakTex;

        private static readonly Dictionary<int, Material> _additiveParticleCache = new Dictionary<int, Material>();
        private static readonly Dictionary<int, Material> _alphaParticleCache = new Dictionary<int, Material>();

        public static Texture2D SoftGlowTexture
        {
            get
            {
                if (_softGlowTex != null) return _softGlowTex;
                _softGlowTex = BuildRadialTexture("AFVfx_SoftGlow", (dx, dy, r) =>
                {
                    float core = Mathf.Clamp01(1f - r);
                    return Mathf.Pow(core, 1.85f) * (0.65f + 0.35f * Mathf.Clamp01(1f - r * 1.8f));
                });
                return _softGlowTex;
            }
        }

        public static Texture2D SparkStreakTexture
        {
            get
            {
                if (_sparkStreakTex != null) return _sparkStreakTex;
                _sparkStreakTex = BuildRadialTexture("AFVfx_SparkStreak", (dx, dy, r) =>
                {
                    float ax = Mathf.Abs(dx);
                    float ay = Mathf.Abs(dy);
                    float beamX = Mathf.Clamp01(1f - ax * 1.05f);
                    float beamY = Mathf.Clamp01(1f - ay * 3.1f);
                    float core = Mathf.Clamp01(1f - r * 1.3f);
                    return Mathf.Clamp01(beamX * beamY * beamY + core * core * 0.65f);
                });
                return _sparkStreakTex;
            }
        }

        public static Texture2D SoftRingTexture
        {
            get
            {
                if (_softRingTex != null) return _softRingTex;
                _softRingTex = BuildRadialTexture("AFVfx_SoftRing", (dx, dy, r) =>
                {
                    float dist = Mathf.Abs(r - 0.74f);
                    float ring = Mathf.Clamp01(1f - dist / 0.16f);
                    return ring * ring * Mathf.Clamp01(1f - (r - 0.92f) * 8f);
                });
                return _softRingTex;
            }
        }

        public static Texture2D StarFlare4PtTexture
        {
            get
            {
                if (_starFlare4PtTex != null) return _starFlare4PtTex;
                _starFlare4PtTex = BuildRadialTexture("AFVfx_StarFlare4Pt", (dx, dy, r) =>
                {
                    float ax = Mathf.Abs(dx);
                    float ay = Mathf.Abs(dy);
                    float hRay = Mathf.Clamp01(1f - ax) * Mathf.Pow(Mathf.Clamp01(1f - ay * 4.5f), 2.1f);
                    float vRay = Mathf.Clamp01(1f - ay) * Mathf.Pow(Mathf.Clamp01(1f - ax * 4.5f), 2.1f);
                    float centerGlow = Mathf.Pow(Mathf.Clamp01(1f - r * 1.6f), 2.0f);
                    return Mathf.Clamp01(hRay + vRay + centerGlow * 0.9f);
                });
                return _starFlare4PtTex;
            }
        }

        public static Texture2D DustPuffTexture
        {
            get
            {
                if (_dustPuffTex != null) return _dustPuffTex;
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
                {
                    name = "AFVfx_DustPuff",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                float half = (s - 1) * 0.5f;
                var pixels = new Color[s * s];
                for (int y = 0; y < s; y++)
                {
                    for (int x = 0; x < s; x++)
                    {
                        float dx = (x - half) / half;
                        float dy = (y - half) / half;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        float edge = Mathf.Clamp01(1f - r);
                        float n = Mathf.PerlinNoise(x * 0.14f + 3.2f, y * 0.14f + 7.9f);
                        float a = Mathf.Clamp01(Mathf.Pow(edge, 1.4f) * (0.45f + 0.65f * n));
                        pixels[y * s + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                _dustPuffTex = tex;
                return _dustPuffTex;
            }
        }

        public static Texture2D SlashStreakTexture
        {
            get
            {
                if (_slashStreakTex != null) return _slashStreakTex;
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false)
                {
                    name = "AFVfx_SlashStreak",
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Bilinear
                };
                var pixels = new Color[s * s];
                for (int y = 0; y < s; y++)
                {
                    float ny = (float)y / (s - 1);
                    float edgeV = Mathf.Sin(ny * Mathf.PI);
                    float tipBoost = Mathf.Lerp(0.30f, 1.0f, Mathf.Pow(ny, 0.72f));
                    for (int x = 0; x < s; x++)
                    {
                        float nx = (float)x / (s - 1);
                        float streak = Mathf.PerlinNoise(nx * 3.8f + 1.9f, ny * 9.5f + 4.3f);
                        float a = Mathf.Clamp01(edgeV * tipBoost * (0.42f + 0.58f * streak));
                        pixels[y * s + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                _slashStreakTex = tex;
                return _slashStreakTex;
            }
        }

        public static Material GetAdditiveParticleMaterial(Texture2D tex, float glowIntensity = 1.8f)
        {
            Texture2D targetTex = tex != null ? tex : SoftGlowTexture;
            int key = (targetTex.GetInstanceID() * 397) ^ Mathf.RoundToInt(glowIntensity * 100f);
            if (_additiveParticleCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Material template = LoadParticleAdditiveTemplate();
            Material mat = template != null
                ? new Material(template)
                : CreateFallbackMaterial("AF/CombatParticleAdditive");
            mat.name = $"Mat_RuntimeAdditive_{targetTex.name}";
            mat.SetTexture("_MainTex", targetTex);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_GlowIntensity")) mat.SetFloat("_GlowIntensity", glowIntensity);
            _additiveParticleCache[key] = mat;
            return mat;
        }

        public static Material GetAlphaParticleMaterial(Texture2D tex)
        {
            Texture2D targetTex = tex != null ? tex : DustPuffTexture;
            int key = targetTex.GetInstanceID();
            if (_alphaParticleCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Material template = LoadParticleAlphaTemplate();
            Material mat = template != null
                ? new Material(template)
                : CreateFallbackMaterial("AF/CombatParticleAlpha");
            mat.name = $"Mat_RuntimeAlpha_{targetTex.name}";
            mat.SetTexture("_MainTex", targetTex);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            _alphaParticleCache[key] = mat;
            return mat;
        }

        public static Material CreateGlowingSlashMaterial(Color color, float glowIntensity = 2.2f)
        {
            Material template = LoadGlowingSlashTemplate();
            Material mat = template != null
                ? new Material(template)
                : CreateFallbackMaterial("AF/GlowingSlashVfx");
            mat.SetTexture("_MainTex", SlashStreakTexture);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_ScrollSpeed")) mat.SetVector("_ScrollSpeed", new Vector4(-2.2f, 0.25f, 0f, 0f));
            if (mat.HasProperty("_GlowIntensity")) mat.SetFloat("_GlowIntensity", glowIntensity);
            mat.color = color;
            return mat;
        }

        public static Material CreateAdditiveTrailMaterial(Color color, float glowIntensity = 2.0f)
        {
            Material template = LoadParticleAdditiveTemplate();
            Material mat = template != null
                ? new Material(template)
                : CreateFallbackMaterial("AF/CombatParticleAdditive");
            mat.SetTexture("_MainTex", SparkStreakTexture);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_GlowIntensity")) mat.SetFloat("_GlowIntensity", glowIntensity);
            mat.color = color;
            return mat;
        }

        private static Material LoadGlowingSlashTemplate()
        {
            if (_refGlowingSlash == null) _refGlowingSlash = Resources.Load<Material>(GlowingSlashResourcePath);
            return _refGlowingSlash;
        }

        private static Material LoadParticleAdditiveTemplate()
        {
            if (_refParticleAdditive == null) _refParticleAdditive = Resources.Load<Material>(ParticleAdditiveResourcePath);
            return _refParticleAdditive;
        }

        private static Material LoadParticleAlphaTemplate()
        {
            if (_refParticleAlpha == null) _refParticleAlpha = Resources.Load<Material>(ParticleAlphaResourcePath);
            return _refParticleAlpha;
        }

        private static Material CreateFallbackMaterial(string primaryShaderName)
        {
            Shader shader = Shader.Find(primaryShaderName)
                ?? Shader.Find("AF/GlowingSlashVfx")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");
            return new Material(shader);
        }

        private static Texture2D BuildRadialTexture(string texName, System.Func<float, float, float, float> alphaFunc)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = texName,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(alphaFunc(dx, dy, r));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
