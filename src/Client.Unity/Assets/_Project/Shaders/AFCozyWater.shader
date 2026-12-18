Shader "AF/CozyWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise Color", Color) = (0.30, 0.80, 0.82, 0.78)
        _DeepColor ("Deep Teal-Blue Color", Color) = (0.10, 0.40, 0.66, 0.92)
        _FoamColor ("Shoreline Foam Color", Color) = (0.94, 0.99, 1.0, 0.92)
        _WaveSpeed ("Wave Speed", Float) = 0.85
        _WaveScale ("Wave Scale", Float) = 1.65
        _FoamWidth ("Shore Foam Width", Range(0.02, 0.35)) = 0.14
        _SparkleStrength ("Sun Sparkle Strength", Range(0.0, 2.0)) = 0.75
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaveSpeed;
                float _WaveScale;
                half _FoamWidth;
                half _SparkleStrength;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 posOS = input.positionOS.xyz;
                float3 worldPre = TransformObjectToWorld(posOS);
                float waveBob = sin(worldPre.x * 1.4 + _Time.y * _WaveSpeed * 1.6) *
                                cos(worldPre.z * 1.3 - _Time.y * _WaveSpeed * 1.2) * 0.014;
                posOS.y += waveBob;

                VertexPositionInputs vertexInput = GetVertexPositionInputs(posOS);
                output.positionHCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                Light mainLight = GetMainLight();

                float2 centered = (input.uv - 0.5) * 2.0;
                float radial = saturate(length(centered));

                float t = _Time.y * _WaveSpeed;
                float2 wpos = input.positionWS.xz * _WaveScale;
                float nA = Noise2D(wpos + float2(t * 0.45, t * 0.30));
                float nB = Noise2D(wpos * 1.9 - float2(t * 0.35, -t * 0.42));
                float ripple = nA * 0.55 + nB * 0.45;

                // Depth gradient from center to bank
                half depthFactor = saturate(1.0h - pow((half)radial, 1.35h) + ((half)ripple - 0.5h) * 0.14h);
                half4 baseWater = lerp(_ShallowColor, _DeepColor, depthFactor);

                // Soft ambient + sun light modulation (keeps night cozy deep blue, day vibrant turquoise)
                half3 dayTint = saturate(mainLight.color * 0.72h + SampleSH(half3(0.0h, 1.0h, 0.0h)) * 0.45h + half3(0.18h, 0.22h, 0.28h));
                half3 waterCol = baseWater.rgb * dayTint;

                // Animated shoreline foam ring
                float foamWave = (ripple - 0.5) * 0.09 + sin(_Time.y * _WaveSpeed * 2.2 + radial * 10.0) * 0.018;
                half shoreEdge = saturate(1.0h - (half)_FoamWidth + (half)foamWave);
                half foamMask = smoothstep(shoreEdge, shoreEdge + 0.075h, (half)radial) * (1.0h - smoothstep(0.96h, 1.03h, (half)radial));

                // Subtle caustics / ripple highlights
                half rippleLine = smoothstep(0.66h, 0.84h, (half)ripple);
                half sparkle = pow(saturate((half)(nA * nB) * 1.38h), 5.0h) * _SparkleStrength;
                waterCol += half3(0.14h, 0.26h, 0.24h) * rippleLine * 0.35h * mainLight.color;
                waterCol += mainLight.color * sparkle * (1.0h - foamMask * 0.5h);

                waterCol = lerp(waterCol, _FoamColor.rgb * dayTint, foamMask * _FoamColor.a);
                half outAlpha = saturate(baseWater.a + foamMask * 0.22h);

                waterCol = MixFog(waterCol, input.fogFactor);
                return half4(waterCol, outAlpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}
