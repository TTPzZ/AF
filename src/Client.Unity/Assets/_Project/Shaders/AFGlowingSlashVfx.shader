Shader "AF/GlowingSlashVfx"
{
    Properties
    {
        _MainTex ("Energy Texture", 2D) = "white" {}
        [HDR] _Color ("Glow Color", Color) = (0.35, 0.90, 1.0, 1.0)
        _ScrollSpeed ("Scroll Speed", Vector) = (-2.2, 0.35, 0, 0)
        _GlowIntensity ("Glow Intensity", Float) = 2.4
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "GlowingVfx"
            Blend SrcAlpha One
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float4 _ScrollSpeed;
                half _GlowIntensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 scrollUv = input.uv + _Time.y * _ScrollSpeed.xy;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, scrollUv);

                half tailFade = smoothstep(0.0h, 0.14h, saturate(input.uv.x)) * smoothstep(1.0h, 0.84h, saturate(input.uv.x));
                half edgeY = sin(saturate(input.uv.y) * 3.14159265h);
                half feather = saturate(tailFade * pow(max(edgeY, 0.001h), 0.55h));

                half coreBand = smoothstep(0.68h, 0.96h, saturate(input.uv.y)) * tailFade;
                half4 baseCol = _Color * input.color;
                half energyMod = lerp(0.55h, 1.25h, tex.a);
                half alpha = saturate(baseCol.a * (feather * energyMod + coreBand * 0.45h));

                half3 mainRgb = baseCol.rgb * lerp(half3(0.75h, 0.75h, 0.75h), tex.rgb * 1.4h, 0.65h);
                half3 litRgb = lerp(mainRgb, half3(1.25h, 1.25h, 1.25h) * max(baseCol.a, 0.25h), coreBand * 0.68h);
                half3 rgb = litRgb * _GlowIntensity;
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
