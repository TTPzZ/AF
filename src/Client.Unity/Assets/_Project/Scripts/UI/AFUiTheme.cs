using System;
using System.Collections.Generic;
using AF.Client.Visuals;
using AF.Shared.Enums;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AF.Client.UI
{
    public static class AFUiTheme
    {
        public static readonly Color PanelBackground = new Color(0.06f, 0.09f, 0.14f, 0.62f);
        public static readonly Color HeaderBackground = new Color(0.08f, 0.12f, 0.19f, 0.56f);
        public static readonly Color CardBackground = new Color(0.11f, 0.16f, 0.24f, 0.58f);
        public static readonly Color SubCardBackground = new Color(0.08f, 0.12f, 0.19f, 0.50f);
        public static readonly Color BorderGold = new Color(0.95f, 0.78f, 0.36f, 0.85f);
        public static readonly Color BorderSubtle = new Color(0.58f, 0.72f, 0.90f, 0.40f);

        public static readonly Color TextPrimary = new Color(0.96f, 0.95f, 0.91f, 1f);
        public static readonly Color TextSecondary = new Color(0.76f, 0.82f, 0.90f, 1f);
        public static readonly Color TextGold = new Color(0.97f, 0.82f, 0.42f, 1f);
        public static readonly Color TextSuccess = new Color(0.45f, 0.92f, 0.60f, 1f);
        public static readonly Color TextDanger = new Color(0.98f, 0.45f, 0.45f, 1f);
        public static readonly Color TextWarning = new Color(0.98f, 0.74f, 0.32f, 1f);

        public static readonly Color ButtonDefault = new Color(0.18f, 0.25f, 0.36f, 0.68f);
        public static readonly Color ButtonActive = new Color(0.76f, 0.54f, 0.20f, 0.86f);
        public static readonly Color ButtonSuccess = new Color(0.16f, 0.56f, 0.36f, 0.82f);
        public static readonly Color ButtonDanger = new Color(0.70f, 0.20f, 0.24f, 0.82f);
        public static readonly Color ButtonMuted = new Color(0.13f, 0.17f, 0.24f, 0.62f);

        public static readonly Color HpFill = new Color(0.86f, 0.24f, 0.28f, 0.95f);
        public static readonly Color StaminaFill = new Color(0.26f, 0.78f, 0.48f, 0.95f);
        public static readonly Color BossHpFill = new Color(0.76f, 0.18f, 0.40f, 0.95f);
        public static readonly Color XpFill = new Color(0.35f, 0.68f, 0.96f, 0.95f);
        public static readonly Color BarTrack = new Color(0.05f, 0.08f, 0.13f, 0.68f);

        private static Sprite _solidWhiteSprite;
        private static Sprite _glassRectSprite;
        private static Sprite _glassPillSprite;
        private static Material _backdropGlassMaterial;
        private static Material _cardGlassMaterial;
        private static Material _pillGlassMaterial;
        private static TMP_FontAsset _cachedRegularFont;
        private static TMP_FontAsset _cachedBoldFont;

        public static Sprite SolidWhiteSprite
        {
            get
            {
                if (_solidWhiteSprite == null)
                {
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    tex.name = "AF_SolidWhite";
                    tex.hideFlags = HideFlags.HideAndDontSave;
                    var pixels = new[] { Color.white, Color.white, Color.white, Color.white };
                    tex.SetPixels(pixels);
                    tex.Apply();
                    _solidWhiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f), 100f);
                    _solidWhiteSprite.name = "AF_SolidWhiteSprite";
                    _solidWhiteSprite.hideFlags = HideFlags.HideAndDontSave;
                }
                return _solidWhiteSprite;
            }
        }

        public static Sprite GlassRectSprite
        {
            get
            {
                if (_glassRectSprite == null)
                {
                    _glassRectSprite = BuildGlassSurfaceSprite("AF_GlassRectSprite", 64, 13.5f, 8f, 16f);
                }
                return _glassRectSprite;
            }
        }

        public static Sprite GlassPillSprite
        {
            get
            {
                if (_glassPillSprite == null)
                {
                    _glassPillSprite = BuildGlassSurfaceSprite("AF_GlassPillSprite", 64, 27.5f, 8f, 29f);
                }
                return _glassPillSprite;
            }
        }

        public static Material BackdropGlassMaterial => GetOrCreateGlassMaterial(ref _backdropGlassMaterial, "AFUI/Mat_LiquidGlassBackdrop", useBackdrop: true, rim: 0.60f, gloss: 0.16f);
        public static Material CardGlassMaterial => GetOrCreateGlassMaterial(ref _cardGlassMaterial, "AFUI/Mat_LiquidGlassCard", useBackdrop: false, rim: 0.42f, gloss: 0.14f);
        public static Material PillGlassMaterial => GetOrCreateGlassMaterial(ref _pillGlassMaterial, "AFUI/Mat_LiquidGlassPill", useBackdrop: false, rim: 0.55f, gloss: 0.20f);

        private static Material GetOrCreateGlassMaterial(ref Material cached, string resourcePath, bool useBackdrop, float rim, float gloss)
        {
            if (cached != null) return cached;
            cached = Resources.Load<Material>(resourcePath);
            if (cached != null) return cached;

            var shader = Shader.Find("AF/LiquidGlassUI");
            if (shader == null) return null;

            cached = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            cached.SetFloat("_UseBackdrop", useBackdrop ? 1f : 0f);
            cached.SetFloat("_RefractStrength", 0.018f);
            cached.SetFloat("_ChromaticSplit", 0.0022f);
            cached.SetFloat("_RimIntensity", rim);
            cached.SetFloat("_GlossStrength", gloss);
            return cached;
        }

        private static Sprite BuildGlassSurfaceSprite(string spriteName, int size, float cornerRadius, float bevelThickness, float sliceBorder)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = spriteName + "_Tex";
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.hideFlags = HideFlags.HideAndDontSave;

            var pixels = new Color32[size * size];
            float center = size * 0.5f;
            float half = center - 1.5f;
            float inner = Mathf.Max(1f, half - cornerRadius);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) - center;
                    float py = (y + 0.5f) - center;
                    float ax = Mathf.Abs(px);
                    float ay = Mathf.Abs(py);
                    float qx = ax - inner;
                    float qy = ay - inner;

                    float outX = Mathf.Max(qx, 0f);
                    float outY = Mathf.Max(qy, 0f);
                    float distOutside = Mathf.Sqrt(outX * outX + outY * outY);
                    float distInside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    float sdf = distOutside + distInside - cornerRadius;

                    float alpha = Mathf.Clamp01(0.5f - sdf / 1.25f);
                    float bevel = Mathf.Clamp01(-sdf / Mathf.Max(1f, bevelThickness));

                    float nx = 0f;
                    float ny = 1f;
                    if (qx > 0f && qy > 0f && distOutside > 0.0001f)
                    {
                        nx = (outX / distOutside) * (px >= 0f ? 1f : -1f);
                        ny = (outY / distOutside) * (py >= 0f ? 1f : -1f);
                    }
                    else if (qx >= qy)
                    {
                        nx = px >= 0f ? 1f : -1f;
                        ny = 0f;
                    }
                    else
                    {
                        nx = 0f;
                        ny = py >= 0f ? 1f : -1f;
                    }

                    byte r = (byte)Mathf.RoundToInt(bevel * 255f);
                    byte g = (byte)Mathf.RoundToInt((nx * 0.5f + 0.5f) * 255f);
                    byte b = (byte)Mathf.RoundToInt((ny * 0.5f + 0.5f) * 255f);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(r, g, b, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            var border = new Vector4(sliceBorder, sliceBorder, sliceBorder, sliceBorder);
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = spriteName;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        public static TMP_FontAsset GetRegularFont()
        {
            if (_cachedRegularFont != null) return _cachedRegularFont;

#if UNITY_EDITOR
            _cachedRegularFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/BeVietnamPro-Regular SDF.asset");
#endif
            if (_cachedRegularFont == null)
            {
                _cachedRegularFont = TMP_Settings.defaultFontAsset;
            }
            if (_cachedRegularFont == null)
            {
                _cachedRegularFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }
            return _cachedRegularFont;
        }

        public static TMP_FontAsset GetBoldFont()
        {
            if (_cachedBoldFont != null) return _cachedBoldFont;

#if UNITY_EDITOR
            _cachedBoldFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Fonts/BeVietnamPro-Bold SDF.asset");
#endif
            if (_cachedBoldFont == null && TMP_Settings.fallbackFontAssets != null)
            {
                for (int i = 0; i < TMP_Settings.fallbackFontAssets.Count; i++)
                {
                    var f = TMP_Settings.fallbackFontAssets[i];
                    if (f != null && f.name.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _cachedBoldFont = f;
                        break;
                    }
                }
            }

            if (_cachedBoldFont == null)
            {
                _cachedBoldFont = GetRegularFont();
            }

            return _cachedBoldFont;
        }

        public static Color GetQualityColor(QualityTier tier)
        {
            switch (tier)
            {
                case QualityTier.Masterwork: return new Color(1.0f, 0.65f, 0.20f, 1f);
                case QualityTier.Superior: return new Color(0.72f, 0.45f, 0.96f, 1f);
                case QualityTier.Fine: return new Color(0.35f, 0.78f, 0.98f, 1f);
                default: return TextSecondary;
            }
        }

        public static void EnsureEventSystem()
        {
            var es = EventSystem.current ?? UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem");
                es = esGo.AddComponent<EventSystem>();
                esGo.AddComponent<InputSystemUIInputModule>();
                return;
            }

            if (es.GetComponent<BaseInputModule>() == null)
            {
                es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        public static GameObject BuildUIRoot(Transform parentOrNull = null)
        {
            EnsureEventSystem();

            var existingRoot = GameObject.Find("AFUIRoot");
            if (existingRoot != null && existingRoot.GetComponent<Canvas>() != null)
            {
                EnsureControllersBuilt(existingRoot);
                return existingRoot;
            }

            var root = new GameObject("AFUIRoot");
            if (parentOrNull != null)
            {
                root.transform.SetParent(parentOrNull, false);
            }

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();

            root.AddComponent<GameplayHudController>();
            root.AddComponent<RpgMenuController>();
            root.AddComponent<HomesteadBuildBarUI>();
            root.AddComponent<FishingMinigameUI>();
            root.AddComponent<FarmSeedQuickbarUI>();
            root.AddComponent<FarmHubModalUI>();
            root.AddComponent<FishingHubModalUI>();
            root.AddComponent<ForgeMinigameUI>();
            root.AddComponent<ForgeHubModalUI>();

            EnsureControllersBuilt(root);
            return root;
        }

        private static void EnsureControllersBuilt(GameObject root)
        {
            var hud = root.GetComponent<GameplayHudController>();
            if (hud == null) hud = root.AddComponent<GameplayHudController>();
            hud.EnsureBuilt();

            var rpg = root.GetComponent<RpgMenuController>();
            if (rpg == null) rpg = root.AddComponent<RpgMenuController>();
            rpg.EnsureBuilt();

            var buildBar = root.GetComponent<HomesteadBuildBarUI>();
            if (buildBar == null) buildBar = root.AddComponent<HomesteadBuildBarUI>();
            buildBar.EnsureBuilt();

            var fishing = root.GetComponent<FishingMinigameUI>();
            if (fishing == null) fishing = root.AddComponent<FishingMinigameUI>();
            fishing.EnsureBuilt();

            var seedBar = root.GetComponent<FarmSeedQuickbarUI>();
            if (seedBar == null) seedBar = root.AddComponent<FarmSeedQuickbarUI>();
            seedBar.EnsureBuilt();

            var farmHub = root.GetComponent<FarmHubModalUI>();
            if (farmHub == null) farmHub = root.AddComponent<FarmHubModalUI>();
            farmHub.EnsureBuilt();

            var fishHub = root.GetComponent<FishingHubModalUI>();
            if (fishHub == null) fishHub = root.AddComponent<FishingHubModalUI>();
            fishHub.EnsureBuilt();

            var forgeMini = root.GetComponent<ForgeMinigameUI>();
            if (forgeMini == null) forgeMini = root.AddComponent<ForgeMinigameUI>();
            forgeMini.EnsureBuilt();

            var forgeHub = root.GetComponent<ForgeHubModalUI>();
            if (forgeHub == null) forgeHub = root.AddComponent<ForgeHubModalUI>();
            forgeHub.EnsureBuilt();
        }

        public static RectTransform CreateRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            return rt;
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color bgColor, bool addBorder = true, Color? borderColor = null)
        {
            var rt = CreateRect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();

            bool isDarkScrim = !addBorder
                               && bgColor.r < 0.03f
                               && bgColor.g < 0.03f
                               && bgColor.b < 0.03f
                               && (name.EndsWith("Modal", StringComparison.Ordinal) || name.EndsWith("Overlay", StringComparison.Ordinal));
            if (isDarkScrim)
            {
                img.sprite = SolidWhiteSprite;
                img.type = Image.Type.Simple;
                img.color = new Color(bgColor.r, bgColor.g, bgColor.b, Mathf.Min(bgColor.a, 0.34f));
                return rt;
            }

            bool isPrimaryWindow = name == "Window" || name == "HomesteadBuildBar";
            bool isPill = name == "InteractPromptPill"
                          || name == "VisitorBanner"
                          || name == "KeyBadge"
                          || name == "ChargeBadge"
                          || name == "SlidingTabPill";

            img.sprite = isPill ? GlassPillSprite : GlassRectSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;
            img.material = isPrimaryWindow
                ? BackdropGlassMaterial
                : (isPill ? PillGlassMaterial : CardGlassMaterial);

            if (isPrimaryWindow && rt.gameObject.GetComponent<AFLiquidGlassSurface>() == null)
            {
                rt.gameObject.AddComponent<AFLiquidGlassSurface>();
            }
            if ((name == "Window" || name == "HomesteadBuildBar") && rt.gameObject.GetComponent<AFGlassModalAnimator>() == null)
            {
                rt.gameObject.AddComponent<AFGlassModalAnimator>();
            }

            return rt;
        }

        public static AFSlidingTabIndicator CreateSlidingTabIndicator(
            RectTransform barContainer,
            RectTransform pillHostParent = null,
            string pillName = "SlidingTabPill",
            Color? pillColor = null)
        {
            Transform host = pillHostParent != null ? pillHostParent : barContainer;
            var pill = CreatePanel(host, pillName, pillColor ?? new Color(0.86f, 0.62f, 0.22f, 0.88f), addBorder: true, borderColor: BorderGold);
            pill.anchorMin = new Vector2(0.5f, 0.5f);
            pill.anchorMax = new Vector2(0.5f, 0.5f);
            pill.pivot = new Vector2(0.5f, 0.5f);
            pill.sizeDelta = new Vector2(120f, 34f);

            var le = pill.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            var img = pill.GetComponent<Image>();
            if (img != null) img.raycastTarget = false;

            var indicator = barContainer.gameObject.GetComponent<AFSlidingTabIndicator>();
            if (indicator == null) indicator = barContainer.gameObject.AddComponent<AFSlidingTabIndicator>();
            indicator.Initialize(pill);
            return indicator;
        }

        public static TextMeshProUGUI CreateText(
            Transform parent,
            string name,
            string text,
            float fontSize = 16f,
            bool bold = false,
            Color? color = null,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var rt = CreateRect(parent, name);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var font = bold ? GetBoldFont() : GetRegularFont();
            if (font != null)
            {
                tmp.font = font;
            }
            tmp.text = text ?? string.Empty;
            tmp.fontSize = fontSize;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.color = color ?? TextPrimary;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static (Button Button, TextMeshProUGUI Label, Image Background) CreateButton(
            Transform parent,
            string name,
            string label,
            Color bgColor,
            UnityAction onClick = null,
            float width = -1f,
            float height = 36f,
            float fontSize = 15f)
        {
            var rt = CreatePanel(parent, name, bgColor, addBorder: true, borderColor: BorderSubtle);
            var img = rt.GetComponent<Image>();
            bool isPillBtn = height > 0f && height <= 40f;
            if (img != null)
            {
                img.sprite = isPillBtn ? GlassPillSprite : GlassRectSprite;
                img.type = Image.Type.Sliced;
                img.material = isPillBtn ? PillGlassMaterial : CardGlassMaterial;
            }
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.20f, 1.25f, 1f);
            colors.pressedColor = new Color(0.84f, 0.86f, 0.90f, 1f);
            colors.disabledColor = new Color(0.55f, 0.58f, 0.65f, 0.55f);
            btn.colors = colors;

            if (rt.gameObject.GetComponent<AFGlassInteractiveButton>() == null)
            {
                rt.gameObject.AddComponent<AFGlassInteractiveButton>();
            }

            var le = rt.gameObject.AddComponent<LayoutElement>();
            if (width > 0f) le.preferredWidth = width;
            if (height > 0f) le.preferredHeight = height;
            le.minHeight = height > 0f ? height : 30f;

            var txt = CreateText(rt, "Label", label, fontSize, bold: true, color: TextPrimary, align: TextAlignmentOptions.Center);
            Stretch(txt.rectTransform, 6f, 6f, 2f, 2f);

            if (onClick != null)
            {
                btn.onClick.AddListener(onClick);
            }

            return (btn, txt, img);
        }

        public static TMP_InputField CreateInputField(
            Transform parent,
            string name,
            string placeholder,
            string initialValue = "",
            bool isPassword = false,
            float height = 36f,
            float width = -1f)
        {
            var rt = CreatePanel(parent, name, SubCardBackground, addBorder: true, borderColor: BorderSubtle);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            if (width > 0f) le.preferredWidth = width;

            var input = rt.gameObject.AddComponent<TMP_InputField>();

            var viewport = CreateRect(rt, "Text Area");
            Stretch(viewport, 10f, 10f, 4f, 4f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var placeholderTxt = CreateText(viewport, "Placeholder", placeholder, 15f, false, new Color(0.55f, 0.60f, 0.68f, 0.75f), TextAlignmentOptions.MidlineLeft);
            Stretch(placeholderTxt.rectTransform);

            var valueTxt = CreateText(viewport, "Text", initialValue, 15f, false, TextPrimary, TextAlignmentOptions.MidlineLeft);
            Stretch(valueTxt.rectTransform);
            valueTxt.textWrappingMode = TextWrappingModes.NoWrap;

            input.textViewport = viewport;
            input.textComponent = valueTxt;
            input.placeholder = placeholderTxt;
            if (GetRegularFont() != null)
            {
                input.fontAsset = GetRegularFont();
            }
            input.pointSize = 15f;
            input.contentType = isPassword ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            input.text = initialValue ?? string.Empty;

            return input;
        }

        public static (Toggle Toggle, TextMeshProUGUI Label) CreateToggle(
            Transform parent,
            string name,
            string label,
            bool initialValue,
            UnityAction<bool> onChanged = null,
            float height = 32f)
        {
            var rt = CreateRect(parent, name);
            var hlg = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var box = CreatePanel(rt, "Box", SubCardBackground, true, BorderGold);
            box.sizeDelta = new Vector2(22f, 22f);

            var check = CreatePanel(box, "Checkmark", BorderGold, false);
            Stretch(check, 4f, 4f, 4f, 4f);

            var toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.isOn = initialValue;

            var txt = CreateText(rt, "Label", label, 15f, false, TextPrimary, TextAlignmentOptions.MidlineLeft);
            var txtLe = txt.gameObject.AddComponent<LayoutElement>();
            txtLe.flexibleWidth = 1f;
            txtLe.preferredHeight = height;

            if (onChanged != null)
            {
                toggle.onValueChanged.AddListener(onChanged);
            }

            return (toggle, txt);
        }

        public static TMP_Dropdown CreateDropdown(
            Transform parent,
            string name,
            List<string> options,
            int initialIndex = 0,
            UnityAction<int> onChanged = null,
            float height = 36f)
        {
            var rt = CreatePanel(parent, name, SubCardBackground, true, BorderSubtle);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var dropdown = rt.gameObject.AddComponent<TMP_Dropdown>();

            var captionTxt = CreateText(rt, "Label", string.Empty, 15f, false, TextPrimary, TextAlignmentOptions.MidlineLeft);
            Stretch(captionTxt.rectTransform, 10f, 30f, 2f, 2f);
            dropdown.captionText = captionTxt;

            var arrowTxt = CreateText(rt, "Arrow", "v", 14f, true, TextGold, TextAlignmentOptions.Center);
            arrowTxt.rectTransform.anchorMin = new Vector2(1f, 0f);
            arrowTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            arrowTxt.rectTransform.pivot = new Vector2(1f, 0.5f);
            arrowTxt.rectTransform.sizeDelta = new Vector2(26f, 0f);

            // Template
            var template = CreatePanel(rt, "Template", CardBackground, true, BorderGold);
            template.anchorMin = new Vector2(0f, 0f);
            template.anchorMax = new Vector2(1f, 0f);
            template.pivot = new Vector2(0.5f, 1f);
            template.sizeDelta = new Vector2(0f, 180f);

            var scroll = template.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;

            var viewport = CreateRect(template, "Viewport");
            Stretch(viewport, 2f, 2f, 2f, 2f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = CreateRect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 34f);

            var itemRt = CreateRect(content, "Item");
            itemRt.anchorMin = new Vector2(0f, 0.5f);
            itemRt.anchorMax = new Vector2(1f, 0.5f);
            itemRt.sizeDelta = new Vector2(0f, 32f);
            var itemToggle = itemRt.gameObject.AddComponent<Toggle>();

            var itemBg = CreatePanel(itemRt, "Item Background", ButtonDefault, false);
            Stretch(itemBg);
            var itemCheck = CreatePanel(itemRt, "Item Checkmark", new Color(0.85f, 0.66f, 0.27f, 0.35f), false);
            Stretch(itemCheck);
            var itemLabel = CreateText(itemRt, "Item Label", "Option", 14f, false, TextPrimary, TextAlignmentOptions.MidlineLeft);
            Stretch(itemLabel.rectTransform, 10f, 10f, 2f, 2f);

            itemToggle.targetGraphic = itemBg.GetComponent<Image>();
            itemToggle.graphic = itemCheck.GetComponent<Image>();

            scroll.viewport = viewport;
            scroll.content = content;

            dropdown.template = template;
            dropdown.itemText = itemLabel;
            template.gameObject.SetActive(false);

            dropdown.ClearOptions();
            if (options != null && options.Count > 0)
            {
                dropdown.AddOptions(options);
                dropdown.value = Mathf.Clamp(initialIndex, 0, options.Count - 1);
                dropdown.RefreshShownValue();
            }

            if (onChanged != null)
            {
                dropdown.onValueChanged.AddListener(onChanged);
            }

            return dropdown;
        }

        public static Slider CreateSlider(
            Transform parent,
            string name,
            float min,
            float max,
            float initialValue,
            UnityAction<float> onChanged = null,
            float height = 28f)
        {
            var rt = CreateRect(parent, name);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;

            var bg = CreatePanel(rt, "Background", BarTrack, true, BorderSubtle);
            bg.anchorMin = new Vector2(0f, 0.3f);
            bg.anchorMax = new Vector2(1f, 0.7f);
            bg.offsetMin = Vector2.zero;
            bg.offsetMax = Vector2.zero;

            var fillArea = CreateRect(rt, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.3f);
            fillArea.anchorMax = new Vector2(1f, 0.7f);
            fillArea.offsetMin = new Vector2(4f, 0f);
            fillArea.offsetMax = new Vector2(-4f, 0f);

            var fill = CreatePanel(fillArea, "Fill", BorderGold, false);
            Stretch(fill);

            var handleArea = CreateRect(rt, "Handle Slide Area");
            Stretch(handleArea, 10f, 10f, 0f, 0f);

            var handle = CreatePanel(handleArea, "Handle", TextPrimary, true, BorderGold);
            handle.sizeDelta = new Vector2(20f, 0f);

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.value = Mathf.Clamp(initialValue, min, max);

            if (onChanged != null)
            {
                slider.onValueChanged.AddListener(onChanged);
            }

            return slider;
        }

        public static (ScrollRect Scroll, RectTransform Content) CreateScrollView(Transform parent, string name)
        {
            var rt = CreatePanel(parent, name, new Color(0.05f, 0.06f, 0.09f, 0.60f), true, BorderSubtle);
            var scroll = rt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 42f;

            var viewport = CreateRect(rt, "Viewport");
            Stretch(viewport, 6f, 18f, 6f, 6f);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = CreateRect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;

            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sbRt = CreatePanel(rt, "ScrollbarVertical", BarTrack, true, BorderSubtle);
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.offsetMin = new Vector2(-14f, 6f);
            sbRt.offsetMax = new Vector2(-4f, -6f);

            var slidingArea = CreateRect(sbRt, "Sliding Area");
            Stretch(slidingArea, 2f, 2f, 2f, 2f);

            var handle = CreatePanel(slidingArea, "Handle", BorderGold, false);
            Stretch(handle);

            var scrollbar = sbRt.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handle.GetComponent<Image>();

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scroll.verticalScrollbarSpacing = 2f;
            return (scroll, content);
        }

        public static (Image Fill, TextMeshProUGUI Label) CreateProgressBar(
            Transform parent,
            string name,
            Color fillColor,
            float height = 20f,
            float fontSize = 13f)
        {
            var track = CreatePanel(parent, name, BarTrack, true, BorderSubtle);
            var le = track.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var fillRt = CreateRect(track, "Fill");
            Stretch(fillRt, 2f, 2f, 2f, 2f);
            var fillImg = fillRt.gameObject.AddComponent<Image>();
            fillImg.sprite = SolidWhiteSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            fillImg.color = fillColor;
            fillImg.raycastTarget = false;

            var label = CreateText(track, "Label", string.Empty, fontSize, bold: true, color: TextPrimary, align: TextAlignmentOptions.Center);
            Stretch(label.rectTransform, 6f, 6f, 0f, 0f);

            return (fillImg, label);
        }

        public static void Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(child);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(child);
                }
            }
        }
    }
}
