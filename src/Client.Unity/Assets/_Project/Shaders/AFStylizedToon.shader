Shader "AF/StylizedToon"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _ShadowColor ("Cool Shadow Tint", Color) = (0.36, 0.38, 0.58, 1)
        _RimColor ("Rim Color", Color) = (0.95, 0.98, 1.0, 1)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.2
        _RimStrength ("Rim Strength", Range(0.0, 1.5)) = 0.42
        _GradientBottom ("Vertical Gradient Bottom", Color) = (0.76, 0.74, 0.84, 1)
        _GradientHeight ("Vertical Gradient Height", Float) = 2.0
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _TileScale ("UV Tile Scale", Vector) = (1, 1, 0, 0)
        _UseVertexColor ("Use Vertex Color", Range(0.0, 1.0)) = 0.0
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
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float localY : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD5;
                #endif
                half4 color : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadowColor;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                half4 _GradientBottom;
                half _GradientHeight;
                half4 _EmissionColor;
                float4 _TileScale;
                half _UseVertexColor;
            CBUFFER_END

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
                output.localY = input.positionOS.y;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap) * _TileScale.xy + _TileScale.zw;
                output.color = input.color;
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
                half heightT = saturate(input.localY / max(0.05h, _GradientHeight));
                half3 gradTint = lerp(_GradientBottom.rgb, half3(1.0h, 1.0h, 1.0h), heightT);
                half3 vertCol = lerp(half3(1.0h, 1.0h, 1.0h), input.color.rgb, _UseVertexColor);
                half3 albedo = texCol.rgb * _BaseColor.rgb * gradTint * vertCol;

                half ndotl = dot(normalWS, mainLight.direction);
                half lightAtten = ndotl * mainLight.shadowAttenuation;
                half toonBand = smoothstep(-0.08h, 0.14h, lightAtten);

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
                        addLightCol += albedo * addLight.color * (addLight.distanceAttenuation * addNdotL * 0.85h);
                    }
                #endif

                half3 shAmbient = SampleSH(normalWS) * albedo * 0.42h;

                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDirWS)), _RimPower);
                half3 rimCol = _RimColor.rgb * (fresnel * _RimStrength);

                half3 finalCol = directCol + addLightCol + shAmbient + rimCol + _EmissionColor.rgb;
                finalCol = MixFog(finalCol, input.fogFactor);
                return half4(finalCol, _BaseColor.a * texCol.a);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }

    FallBack "Universal Render Pipeline/Lit"
}
