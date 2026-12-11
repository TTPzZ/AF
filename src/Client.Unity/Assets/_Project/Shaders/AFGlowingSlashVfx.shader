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

                half edgeX = sin(saturate(input.uv.x) * 3.14159265h);
                half edgeY = sin(saturate(input.uv.y) * 3.14159265h);
                half feather = saturate(edgeX * pow(edgeY, 0.55h));

                half4 baseCol = _Color * input.color;
                half alpha = saturate(baseCol.a * feather * (0.45h + 0.75h * tex.a));
                half3 rgb = baseCol.rgb * lerp(half3(0.75h, 0.75h, 0.75h), tex.rgb * 1.4h, 0.65h) * _GlowIntensity;
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
