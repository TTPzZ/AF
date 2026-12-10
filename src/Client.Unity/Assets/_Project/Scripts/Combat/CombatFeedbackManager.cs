using System.Collections.Generic;
using AF.Client.Core;
using AF.Client.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AF.Client.Combat
{
    public class CombatFeedbackManager : MonoBehaviour
    {
        private class FloatingTextEntry
        {
            public TextMeshProUGUI Label;
            public RectTransform Rect;
            public Vector3 WorldPos;
            public float Age;
            public float Duration;
            public Color BaseColor;
        }

        private class TransientVfxEntry
        {
            public GameObject Go;
            public Renderer Renderer;
            public float Age;
            public float Duration;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public Color BaseColor;
        }

        private static CombatFeedbackManager _instance;
        public static CombatFeedbackManager Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
                    var go = new GameObject("AFCombatFeedbackManager");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<CombatFeedbackManager>();
                }
                return _instance;
            }
        }

        private float _hitstopTimer;
        private RectTransform _floatingLayer;
        private readonly List<FloatingTextEntry> _texts = new List<FloatingTextEntry>(24);
        private readonly List<TransientVfxEntry> _vfxList = new List<TransientVfxEntry>(24);

        public static bool IsHitstopActive => _instance != null && _instance._hitstopTimer > 0f;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public static void TriggerHitstop(float duration)
        {
            if (!Application.isPlaying || Application.isBatchMode || duration <= 0f) return;
            var mgr = Instance;
            if (mgr != null)
            {
                mgr._hitstopTimer = Mathf.Max(mgr._hitstopTimer, Mathf.Min(duration, 0.12f));
            }
        }

        public static void ShakeCamera(float intensity, float duration)
        {
            if (!Application.isPlaying || Camera.main == null) return;
            var camFollow = Camera.main.GetComponent<TopDownCameraFollow>();
            if (camFollow != null)
            {
                camFollow.AddShake(intensity, duration);
            }
        }

        public static void SpawnFloatingText(Vector3 worldPos, string text, Color color, float fontSize = 22f, float duration = 0.78f)
        {
            if (!Application.isPlaying || string.IsNullOrWhiteSpace(text)) return;
            var mgr = Instance;
            if (mgr == null) return;
            mgr.CreateFloatingTextInternal(worldPos, text, color, fontSize, duration);
        }

        public static void SpawnSlashArc(Vector3 origin, Vector3 forward, float radius, Color color, bool heavy = false)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "VFX_SlashArc";
            DestroyImmediateSafeCollider(go);
            Vector3 flatFwd = new Vector3(forward.x, 0f, forward.z);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            flatFwd.Normalize();

            go.transform.position = origin + flatFwd * (radius * 0.55f) + Vector3.up * 0.9f;
            go.transform.rotation = Quaternion.LookRotation(flatFwd, Vector3.up);

            float width = heavy ? radius * 1.45f : radius * 1.15f;
            float thickness = heavy ? 0.24f : 0.14f;
            mgr.RegisterVfx(go, color, new Vector3(width * 0.4f, thickness, 0.45f), new Vector3(width, thickness * 0.5f, radius * 0.55f), heavy ? 0.22f : 0.15f);
        }

        public static void SpawnImpactBurst(Vector3 pos, Color color, float maxScale = 1.4f, float duration = 0.25f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "VFX_Burst";
            DestroyImmediateSafeCollider(go);
            go.transform.position = pos;
            mgr.RegisterVfx(go, color, Vector3.one * 0.25f, Vector3.one * maxScale, duration);
        }

        public static void SpawnShockwaveRing(Vector3 pos, Color color, float radius, float duration = 0.34f)
        {
            if (!Application.isPlaying) return;
            var mgr = Instance;
            if (mgr == null) return;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "VFX_Shockwave";
            DestroyImmediateSafeCollider(go);
            go.transform.position = new Vector3(pos.x, 0.08f, pos.z);
            float diameter = radius * 2f;
            mgr.RegisterVfx(go, color, new Vector3(0.8f, 0.04f, 0.8f), new Vector3(diameter, 0.02f, diameter), duration);
        }

        private void RegisterVfx(GameObject go, Color color, Vector3 startScale, Vector3 endScale, float duration)
        {
            go.transform.localScale = startScale;
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                var mat = r.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                mat.color = color;
            }

            _vfxList.Add(new TransientVfxEntry
            {
                Go = go,
                Renderer = r,
                Age = 0f,
                Duration = Mathf.Max(0.05f, duration),
                StartScale = startScale,
                EndScale = endScale,
                BaseColor = color
            });
        }

        private void CreateFloatingTextInternal(Vector3 worldPos, string text, Color color, float fontSize, float duration)
        {
            EnsureFloatingLayer();
            if (_floatingLayer == null) return;

            var go = new GameObject("FloatingCombatText");
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(_floatingLayer, false);
            rt.sizeDelta = new Vector2(280f, 44f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            var font = AFUiTheme.GetBoldFont();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            _texts.Add(new FloatingTextEntry
            {
                Label = tmp,
                Rect = rt,
                WorldPos = worldPos + Vector3.up * 1.4f,
                Age = 0f,
                Duration = Mathf.Max(0.2f, duration),
                BaseColor = color
            });
        }

        private void EnsureFloatingLayer()
        {
            if (_floatingLayer != null) return;

            var uiRoot = GameObject.Find("AFUIRoot");
            if (uiRoot == null)
            {
                uiRoot = AFUiTheme.BuildUIRoot();
            }

            if (uiRoot == null) return;

            var existing = uiRoot.transform.Find("FloatingCombatTextLayer") as RectTransform;
            if (existing != null)
            {
                _floatingLayer = existing;
                return;
            }

            var layer = AFUiTheme.CreateRect(uiRoot.transform as RectTransform, "FloatingCombatTextLayer");
            AFUiTheme.Stretch(layer);
            layer.SetAsFirstSibling();
            _floatingLayer = layer;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_hitstopTimer > 0f)
            {
                _hitstopTimer = Mathf.Max(0f, _hitstopTimer - dt);
            }

            for (int i = _vfxList.Count - 1; i >= 0; i--)
            {
                var v = _vfxList[i];
                if (v.Go == null)
                {
                    _vfxList.RemoveAt(i);
                    continue;
                }

                v.Age += dt;
                float t = Mathf.Clamp01(v.Age / v.Duration);
                v.Go.transform.localScale = Vector3.Lerp(v.StartScale, v.EndScale, t);
                if (v.Renderer != null)
                {
                    Color c = v.BaseColor;
                    c.a = Mathf.Lerp(v.BaseColor.a, 0f, t);
                    var mat = v.Renderer.material;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                    mat.color = c;
                }

                if (v.Age >= v.Duration)
                {
                    Destroy(v.Go);
                    _vfxList.RemoveAt(i);
                }
            }

            var cam = Camera.main;
            for (int i = _texts.Count - 1; i >= 0; i--)
            {
                var entry = _texts[i];
                if (entry.Label == null || entry.Rect == null)
                {
                    _texts.RemoveAt(i);
                    continue;
                }

                entry.Age += dt;
                if (entry.Age >= entry.Duration)
                {
                    Destroy(entry.Label.gameObject);
                    _texts.RemoveAt(i);
                    continue;
                }

                float t = Mathf.Clamp01(entry.Age / entry.Duration);
                Vector3 pos = entry.WorldPos + Vector3.up * (t * 1.4f);
                if (cam != null)
                {
                    Vector3 screenPos = cam.WorldToScreenPoint(pos);
                    if (screenPos.z > 0f)
                    {
                        entry.Rect.position = screenPos;
                    }
                }
                Color c = entry.BaseColor;
                c.a = Mathf.Clamp01(1f - Mathf.Pow(t, 1.8f));
                entry.Label.color = c;
            }
        }

        private static void DestroyImmediateSafeCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
    }
}
