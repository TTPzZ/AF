Shader "AF/CozyMeadowGround"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _TileScale ("UV Tile Scale", Vector) = (14, 14, 0, 0)
        _MeadowLightColor ("Meadow Sunlit Tint", Color) = (0.46, 0.78, 0.34, 1)
        _MeadowDarkColor ("Meadow Mossy Tint", Color) = (0.28, 0.57, 0.25, 1)
        _MeadowAccentColor ("Meadow Clover/Buttercup Accent", Color) = (0.64, 0.84, 0.38, 1)
        _BankSandColor ("Pond Bank Sand Tint", Color) = (0.68, 0.62, 0.44, 1)
        _QuarryGravelColor ("Quarry Gravel Tint", Color) = (0.48, 0.46, 0.43, 1)
        _ShadowColor ("Cool Shadow Tint", Color) = (0.40, 0.48, 0.62, 1)
        _PondZone ("Pond Center & Bank Radii (X, Z, RX, RZ)", Vector) = (-25.8, 0.0, 6.4, 7.8)
        _QuarryZone ("Quarry Center & Radius (X, Z, R, 0)", Vector) = (27.5, 16.5, 8.5, 0.0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD4;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float4 _TileScale;
                half4 _MeadowLightColor;
                half4 _MeadowDarkColor;
                half4 _MeadowAccentColor;
                half4 _BankSandColor;
                half4 _QuarryGravelColor;
                half4 _ShadowColor;
                float4 _PondZone;
                float4 _QuarryZone;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise2D(float2 uv)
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

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                output.positionHCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap) * _TileScale.xy + _TileScale.zw;
                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                output.shadowCoord = GetShadowCoord(vertexInput);
                #endif
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float4 shadowCoord = float4(0, 0, 0, 0);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif

                Light mainLight = GetMainLight(shadowCoord);
                half3 normalWS = normalize(input.normalWS);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);

                // Two-octave world-space cozy meadow noise
                float n1 = ValueNoise2D(input.positionWS.xz * 0.11);
                float n2 = ValueNoise2D(input.positionWS.xz * 0.34 + float2(13.7, 7.3));
                half meadowMix = (half)saturate(n1 * 0.68 + n2 * 0.32);

                half3 grassCol = lerp(_MeadowDarkColor.rgb, _MeadowLightColor.rgb, meadowMix);
                half cloverMask = smoothstep(0.66h, 0.88h, (half)n2);
                grassCol = lerp(grassCol, _MeadowAccentColor.rgb, cloverMask * 0.42h);

                // Soft bank tint around Pond zone
                float2 pondDelta = (input.positionWS.xz - _PondZone.xy) / max(float2(0.5, 0.5), _PondZone.zw);
                float pondDist = length(pondDelta);
                half pondMask = (half)(1.0 - smoothstep(0.75, 1.32, pondDist));
                grassCol = lerp(grassCol, _BankSandColor.rgb, pondMask * 0.72h);

                // Gravelly clearing tint around Quarry zone
                float quarryDist = length(input.positionWS.xz - _QuarryZone.xy);
                half quarryMask = (half)(1.0 - smoothstep(_QuarryZone.z * 0.45, _QuarryZone.z * 1.15, quarryDist));
                grassCol = lerp(grassCol, _QuarryGravelColor.rgb, quarryMask * 0.78h);

                // Modulate with hand-painted grass detail texture
                half texDetail = lerp(0.84h, 1.16h, saturate(dot(texCol.rgb, half3(0.33h, 0.50h, 0.17h))));
                half3 albedo = grassCol * texDetail * _BaseColor.rgb;

                half ndotl = saturate(dot(normalWS, mainLight.direction));
                half lightAtten = ndotl * mainLight.shadowAttenuation;
                half toonBand = smoothstep(0.02h, 0.35h, lightAtten);

                half3 litCol = albedo * mainLight.color;
                half3 shadedCol = albedo * _ShadowColor.rgb;
                half3 directCol = lerp(shadedCol, litCol, toonBand);

                half3 addLightCol = half3(0.0h, 0.0h, 0.0h);
                #if defined(_ADDITIONAL_LIGHTS)
                    uint lightCount = GetAdditionalLightsCount();
                    for (uint i = 0u; i < lightCount; ++i)
                    {
                        Light addLight = GetAdditionalLight(i, input.positionWS);
                        half addNdotL = saturate(dot(normalWS, addLight.direction) * 0.5h + 0.5h);
                        addLightCol += albedo * addLight.color * (addLight.distanceAttenuation * addNdotL * 0.90h);
                    }
                #endif

                half3 shAmbient = SampleSH(normalWS) * albedo * 0.46h;
                half3 finalCol = directCol + addLightCol + shAmbient;
                finalCol = MixFog(finalCol, input.fogFactor);
                return half4(finalCol, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }

    FallBack "Universal Render Pipeline/Lit"
}
