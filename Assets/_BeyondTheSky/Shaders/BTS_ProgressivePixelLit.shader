Shader "BeyondTheSky/ProgressivePixelLit"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo (Pixel/Base)", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _BumpMap("Normal Map", 2D) = "bump" {}
        _BumpScale("Normal Scale", Range(0.0, 2.0)) = 1.0
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.25
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0

        [Header(Progressive Pixelation System)]
        [IntRange] _PixelStage("Pixelation Stage (0=Real, 1=Lv2, 2=Lv5, 3=Lv8)", Range(0, 3)) = 0
        _PixelDensity("Base Pixel Grid Density", Range(16, 512)) = 64
        _WorldVoxelSize("3D Surface Voxel Size (m)", Range(0.0, 0.25)) = 0.0
        _NormalSteps("Normal Facet Steps (0=Smooth)", Range(0, 16)) = 0
        _LightSteps("Lighting Toon/Pixel Bands (0=Smooth)", Range(0, 8)) = 4

        [Header(System Glitch Corruption)]
        _GlitchIntensity("System Glitch Intensity", Range(0.0, 1.0)) = 0.0
        _GlitchColor("Corruption Color (Cyan/White)", Color) = (0.25, 0.88, 1.0, 1.0)

        [Header(Alpha Clipping)]
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Alpha Clipping", Float) = 0.0
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 tangentWS  : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
                float  fogFactor  : TEXCOORD5;
                float4 color      : COLOR;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _BumpScale;
                half _Smoothness;
                half _Metallic;
                int _PixelStage;
                float _PixelDensity;
                float _WorldVoxelSize;
                float _NormalSteps;
                float _LightSteps;
                half _GlitchIntensity;
                half4 _GlitchColor;
                half _Cutoff;
            CBUFFER_END

            float Hash11(float p)
            {
                p = frac(p * 0.1031);
                p *= p + 33.33;
                p *= p + p;
                return frac(p);
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                float3 posOS = input.positionOS.xyz;

                // Progressive vertex voxelization for Stage 2 and 3 (or custom _WorldVoxelSize)
                float voxelSnap = _WorldVoxelSize;
                if (_PixelStage == 2 && voxelSnap <= 0.001) voxelSnap = 0.018;
                if (_PixelStage >= 3 && voxelSnap <= 0.001) voxelSnap = 0.038;

                if (voxelSnap > 0.001)
                {
                    posOS = floor(posOS / voxelSnap + 0.5) * voxelSnap;
                }

                VertexPositionInputs vertexInput = GetVertexPositionInputs(posOS);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.tangentWS = float4(normalInput.tangentWS, input.tangentOS.w);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.positionOS = input.positionOS.xyz;
                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float3 normalWS = normalize(input.normalWS);

                // Determine effective pixelation parameters from _PixelStage
                float effectiveDensity = _PixelDensity;
                float effectiveNormalSteps = _NormalSteps;
                float effectiveLightSteps = _LightSteps;
                float colorLevels = 0.0;
                float glitchAmount = _GlitchIntensity;

                if (_PixelStage == 0)
                {
                    // Realistic stage (Level 1 protagonist) unless overridden by material
                    if (_WorldVoxelSize <= 0.001)
                    {
                        effectiveNormalSteps = 0;
                        effectiveLightSteps = 0;
                    }
                }
                else if (_PixelStage == 1)
                {
                    // Stage 1 (Level 2+): Subtle pixelation
                    effectiveDensity = 96.0;
                    effectiveNormalSteps = 8.0;
                    effectiveLightSteps = 5.0;
                    colorLevels = 24.0;
                }
                else if (_PixelStage == 2)
                {
                    // Stage 2 (Level 5+): Medium 3D pixelation
                    effectiveDensity = 48.0;
                    effectiveNormalSteps = 5.0;
                    effectiveLightSteps = 4.0;
                    colorLevels = 12.0;
                    glitchAmount = max(glitchAmount, 0.08);
                }
                else if (_PixelStage >= 3)
                {
                    // Stage 3 (Level 8+): Heavy pixelation + system anomaly shimmer
                    effectiveDensity = 28.0;
                    effectiveNormalSteps = 3.0;
                    effectiveLightSteps = 3.0;
                    colorLevels = 8.0;
                    glitchAmount = max(glitchAmount, 0.22);
                }

                // Quantize UVs for pixelated texture appearance
                if (_PixelStage > 0 || _WorldVoxelSize > 0.001)
                {
                    uv = (floor(uv * effectiveDensity) + 0.5) / effectiveDensity;
                }

                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                half4 albedo = texColor * _BaseColor;

                #if defined(_ALPHATEST_ON)
                    clip(albedo.a - _Cutoff);
                #endif

                // Sample & apply normal map
                half4 nSample = SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv);
                half3 normalTS = UnpackNormalScale(nSample, _BumpScale);
                float3 bitangentWS = input.tangentWS.w * cross(normalWS, input.tangentWS.xyz);
                float3x3 TBN = float3x3(input.tangentWS.xyz, bitangentWS, normalWS);
                normalWS = normalize(mul(normalTS, TBN));

                // Quantize 3D normals into blocky voxel facets when active
                if (effectiveNormalSteps > 0.5)
                {
                    normalWS = normalize(floor(normalWS * effectiveNormalSteps + 0.5) / effectiveNormalSteps);
                }

                // Quantize color palette if in progressive pixelation stages
                if (colorLevels > 1.0)
                {
                    albedo.rgb = floor(albedo.rgb * colorLevels + 0.5) / colorLevels;
                }

                // Main Light + Shadows
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                half NdotL = saturate(dot(normalWS, mainLight.direction));
                half shadowAtten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
                half litFactor = NdotL * shadowAtten;

                // Posterize lighting into crisp pixel/RPG bands if enabled
                if (effectiveLightSteps > 1.0)
                {
                    litFactor = floor(litFactor * effectiveLightSteps + 0.45) / effectiveLightSteps;
                }

                // Ambient / Spherical Harmonics
                half3 ambient = SampleSH(normalWS);

                // Specular highlight
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 halfDir = normalize(mainLight.direction + viewDirWS);
                half NdotH = saturate(dot(normalWS, halfDir));
                half specPower = exp2(10.0 * _Smoothness + 1.0);
                half spec = pow(NdotH, specPower) * _Smoothness * litFactor;
                if (effectiveLightSteps > 1.0)
                {
                    spec = step(0.35, spec) * 0.35;
                }

                half3 color = albedo.rgb * (ambient + mainLight.color * litFactor) + mainLight.color * spec;

                // Additional point/spot lights (e.g. village lanterns, checkpoints, corruption lights)
                #ifdef _ADDITIONAL_LIGHTS
                uint pixelLightCount = GetAdditionalLightsCount();
                for (uint lightIndex = 0u; lightIndex < pixelLightCount; ++lightIndex)
                {
                    Light addLight = GetAdditionalLight(lightIndex, input.positionWS);
                    half addNdotL = saturate(dot(normalWS, addLight.direction));
                    half addAtten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                    half addTerm = addNdotL * addAtten;
                    if (effectiveLightSteps > 1.0)
                    {
                        addTerm = floor(addTerm * effectiveLightSteps + 0.4) / effectiveLightSteps;
                    }
                    color += albedo.rgb * addLight.color * addTerm;
                }
                #endif

                // Diegetic System Glitch / Anomaly band effect
                if (glitchAmount > 0.001)
                {
                    float bandY = floor(input.positionOS.y * 18.0 + _Time.y * 4.0);
                    float noise = Hash11(bandY + floor(_Time.y * 8.0) * 13.7);
                    float trigger = step(1.0 - glitchAmount * 0.35, noise);
                    float gridMask = step(0.5, frac(input.positionOS.x * 24.0)) * step(0.5, frac(input.positionOS.z * 24.0));
                    color = lerp(color, _GlitchColor.rgb, trigger * gridMask * 0.85);
                }

                color = MixFog(color, input.fogFactor);
                return half4(color, albedo.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma shader_feature_local _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ShaderVariablesFunctions.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma shader_feature_local _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
