Shader "AF/LiquidGlassUI"
{
    Properties
    {
        [PerRendererData] _MainTex ("Glass Surface Map", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _UseBackdrop ("Use Live Blurred Backdrop", Float) = 0
        _RefractStrength ("Liquid Refraction", Range(0, 0.05)) = 0.018
        _ChromaticSplit ("Chromatic Split", Range(0, 0.01)) = 0.0022
        _RimIntensity ("Specular Rim Intensity", Range(0, 1.5)) = 0.55
        _RimColor ("Rim Color", Color) = (0.86, 0.94, 1.0, 1.0)
        _GlossStrength ("Top Gloss Sheen", Range(0, 0.6)) = 0.16

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "LiquidGlassUI"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            sampler2D _AFLiquidGlassTex;
            float _AFLiquidGlassEnabled;
            float _UseBackdrop;
            float _RefractStrength;
            float _ChromaticSplit;
            float _RimIntensity;
            fixed4 _RimColor;
            float _GlossStrength;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // Surface map channels:
                // R: inward bevel factor (0 at outer silhouette edge -> 1 in interior)
                // G, B: encoded 2D outward bevel normal (n = gb * 2 - 1)
                // A: anti-aliased rounded corner silhouette
                fixed4 surf = tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd;
                float maskAlpha = surf.a;

                float2 normal2D = surf.gb * 2.0 - 1.0;
                float edgeBand = saturate(1.0 - surf.r);
                float rimMask = pow(edgeBand, 2.35);

                // Directional Liquid Glass specular rim (brighter top-left, soft counter-bounce bottom-right)
                float topLeftSpec = saturate(dot(normal2D, float2(-0.62, 0.78)));
                float bottomRightSpec = saturate(dot(normal2D, float2(0.62, -0.78)));
                float rimLight = rimMask * (0.38 + 0.62 * topLeftSpec + 0.30 * bottomRightSpec) * _RimIntensity;

                // Soft frosted sheen across upper panel surface
                float topSheen = smoothstep(0.48, 1.0, IN.texcoord.y) * _GlossStrength * (1.0 - edgeBand * 0.4);

                fixed4 tint = IN.color;
                half3 outRgb = tint.rgb;
                half outAlpha = maskAlpha * tint.a;

                if (_UseBackdrop > 0.5 && _AFLiquidGlassEnabled > 0.5)
                {
                    float2 screenUV = IN.vertex.xy / max(float2(1.0, 1.0), _ScreenParams.xy);
                    float2 refractUv = screenUV + normal2D * (edgeBand * _RefractStrength);
                    float2 splitVec = normal2D * (edgeBand * _ChromaticSplit);

                    half r = tex2D(_AFLiquidGlassTex, saturate(refractUv + splitVec)).r;
                    half g = tex2D(_AFLiquidGlassTex, saturate(refractUv)).g;
                    half b = tex2D(_AFLiquidGlassTex, saturate(refractUv - splitVec)).b;
                    half3 blurredBg = half3(r, g, b);

                    // Preserve glass tint depth while keeping frosted background legible
                    half tintWeight = saturate(tint.a * 0.78);
                    outRgb = lerp(blurredBg, tint.rgb, tintWeight);
                    // Ensure CanvasGroup fade to alpha=0 hides window cleanly
                    outAlpha = maskAlpha * saturate(tint.a * 1.45);
                }

                outRgb += _RimColor.rgb * rimLight;
                outRgb += half3(0.88, 0.94, 1.0) * topSheen;
                outAlpha = saturate(outAlpha + rimLight * 0.42 * maskAlpha * saturate(tint.a * 4.0));

                fixed4 col = fixed4(outRgb, outAlpha);

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif

                return col;
            }
            ENDCG
        }
    }
}
