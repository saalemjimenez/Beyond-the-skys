Shader "BeyondTheSky/DynamicCloudSky"
{
    Properties
    {
        [Header(Sky Gradient)]
        _ZenithColor ("Zenith Color (Top)", Color) = (0.14, 0.38, 0.78, 1)
        _MidSkyColor ("Mid Sky Color", Color) = (0.34, 0.62, 0.92, 1)
        _HorizonColor ("Horizon Color", Color) = (0.72, 0.86, 0.98, 1)
        _GroundColor ("Ground Color", Color) = (0.22, 0.27, 0.24, 1)

        [Header(Sunset and Horizon Glow)]
        _SunsetGlowColor ("Sunset Glow Color", Color) = (1.0, 0.52, 0.22, 1)
        _SunsetGlowStrength ("Sunset Glow Strength", Range(0, 1.5)) = 0.25

        [Header(Sun and Moon)]
        _SunDir ("Sun Direction", Vector) = (0.3, 0.65, -0.68, 0)
        _SunColor ("Sun Color", Color) = (1.0, 0.95, 0.78, 1)
        _SunSize ("Sun Disc Size", Range(0.01, 0.15)) = 0.048
        _MoonDir ("Moon Direction", Vector) = (-0.3, -0.65, 0.68, 0)
        _MoonColor ("Moon Color", Color) = (0.78, 0.90, 1.0, 1)
        _MoonSize ("Moon Disc Size", Range(0.01, 0.12)) = 0.038
        _StarIntensity ("Star Intensity", Range(0, 1.5)) = 0.0

        [Header(Moving Voxel Clouds)]
        _CloudLitColor ("Cloud Lit Color (Top)", Color) = (1.0, 0.99, 0.96, 1)
        _CloudMidColor ("Cloud Mid Color", Color) = (0.86, 0.90, 0.95, 1)
        _CloudShadowColor ("Cloud Shadow Color (Base)", Color) = (0.58, 0.66, 0.78, 1)
        _CloudCoverage ("Cloud Coverage", Range(0.0, 1.0)) = 0.52
        _CloudSoftness ("Cloud Edge Softness", Range(0.02, 0.35)) = 0.10
        _CloudScale ("Cloud Scale", Range(0.3, 4.0)) = 1.25
        _CloudSpeed ("Cloud Wind Speed", Range(0.0, 5.0)) = 0.35
        _CloudWindOffset ("Cloud Wind Offset (XY Main, ZW Cirrus)", Vector) = (0, 0, 0, 0)
        _CloudPixelSteps ("Pixel Quantization (0 = Smooth)", Range(0, 512)) = 240
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            Name "DynamicCloudSkybox"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ZenithColor;
                float4 _MidSkyColor;
                float4 _HorizonColor;
                float4 _GroundColor;
                float4 _SunsetGlowColor;
                float  _SunsetGlowStrength;

                float4 _SunDir;
                float4 _SunColor;
                float  _SunSize;
                float4 _MoonDir;
                float4 _MoonColor;
                float  _MoonSize;
                float  _StarIntensity;

                float4 _CloudLitColor;
                float4 _CloudMidColor;
                float4 _CloudShadowColor;
                float  _CloudCoverage;
                float  _CloudSoftness;
                float  _CloudScale;
                float  _CloudSpeed;
                float4 _CloudWindOffset;
                float  _CloudPixelSteps;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDirWS  : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.viewDirWS = input.positionOS.xyz;
                return output;
            }

            // Hash & 2D Value Noise for procedural voxel/pixel-art clouds & stars
            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i + float2(0.0, 0.0));
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            // 4-octave FBM for fluffy cumulus shapes
            float CloudFBM(float2 uv)
            {
                float value = 0.0;
                float amp = 0.52;
                float2 shift = float2(37.2, 19.8);
                float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);

                for (int i = 0; i < 4; i++)
                {
                    value += amp * Noise2D(uv);
                    uv = mul(rot, uv) * 2.03 + shift;
                    amp *= 0.50;
                }
                return value;
            }

            // Starfield with subtle twinkling
            float ComputeStars(float3 dir, float timeSec)
            {
                if (_StarIntensity <= 0.001 || dir.y <= 0.02)
                    return 0.0;

                float3 gridPos = floor(dir * 190.0);
                float h = Hash31(gridPos);
                if (h < 0.9925)
                    return 0.0;

                float3 cellCenter = (gridPos + 0.5) / 190.0;
                cellCenter = normalize(cellCenter);
                float dist = length(dir - cellCenter) * 190.0;
                float starCore = smoothstep(0.42, 0.05, dist);

                float twinkle = 0.68 + 0.32 * sin(timeSec * (2.5 + frac(h * 73.1) * 4.0) + h * 120.0);
                float horizonMask = smoothstep(0.03, 0.25, dir.y);
                return starCore * twinkle * horizonMask * _StarIntensity;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 dir = normalize(input.viewDirWS);
                float3 sunDir = normalize(_SunDir.xyz);
                float3 moonDir = normalize(_MoonDir.xyz);

                // Pixel-art / Voxel quantization on sky direction
                float3 sampleDir = dir;
                if (_CloudPixelSteps > 16.0)
                {
                    sampleDir = normalize(floor(dir * _CloudPixelSteps + 0.5) / _CloudPixelSteps);
                }

                float y = dir.y;

                // 1. Base Sky Gradient (Ground -> Horizon -> MidSky -> Zenith)
                float3 skyCol;
                if (y >= 0.0)
                {
                    float tMid = saturate(pow(y, 0.48) * 1.65);
                    float tZen = saturate(pow(max(0.0, y - 0.20) / 0.80, 0.85));
                    skyCol = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, tMid);
                    skyCol = lerp(skyCol, _ZenithColor.rgb, tZen);
                }
                else
                {
                    float tGround = saturate(pow(-y, 0.55) * 2.2);
                    skyCol = lerp(_HorizonColor.rgb, _GroundColor.rgb, tGround);
                }

                // 2. Directional Sunset / Sunrise Warm Glow near Horizon & Sun Azimuth
                float horizonBand = exp(-abs(y) * 5.2);
                float sunForward = saturate(dot(normalize(float3(dir.x, 0.0, dir.z)), normalize(float3(sunDir.x, 0.0, sunDir.z))) * 0.5 + 0.5);
                float sunsetMask = horizonBand * pow(sunForward, 1.6) * _SunsetGlowStrength;
                skyCol = lerp(skyCol, _SunsetGlowColor.rgb, saturate(sunsetMask));

                // 3. Stars (visible at twilight / night in upper hemisphere)
                float starVal = ComputeStars(sampleDir, _Time.y);
                skyCol += float3(0.88, 0.94, 1.0) * starVal;

                // 4. Sun Disc & Atmospheric Corona
                if (y > -0.08)
                {
                    float sunCos = dot(sampleDir, sunDir);
                    float sunAngle = acos(saturate(sunCos));
                    float sunDisc = smoothstep(_SunSize, _SunSize * 0.72, sunAngle);
                    float sunInner = smoothstep(_SunSize * 0.65, 0.0, sunAngle);
                    float sunHalo = pow(saturate(sunCos), 18.0) * 0.38 + pow(saturate(sunCos), 120.0) * 0.45;
                    float sunHorizonFade = smoothstep(-0.06, 0.06, dir.y);

                    float3 sunContribution = _SunColor.rgb * (sunHalo + sunDisc * 1.35 + sunInner * 0.65) * sunHorizonFade;
                    skyCol += sunContribution;
                }

                // 5. Moon Disc, Crescent Shading & Lunar Halo
                if (y > -0.06)
                {
                    float moonCos = dot(sampleDir, moonDir);
                    float moonAngle = acos(saturate(moonCos));
                    float moonDisc = smoothstep(_MoonSize, _MoonSize * 0.78, moonAngle);
                    float moonHalo = pow(saturate(moonCos), 32.0) * 0.24;
                    float moonHorizonFade = smoothstep(-0.04, 0.06, dir.y);

                    // Subtle crater detail on the moon disc
                    float craterNoise = Noise2D(sampleDir.xy * 42.0 + sampleDir.z * 19.0);
                    float3 moonSurface = _MoonColor.rgb * lerp(0.84, 1.12, step(0.45, craterNoise));

                    skyCol = lerp(skyCol, moonSurface, saturate(moonDisc * moonHorizonFade));
                    skyCol += _MoonColor.rgb * moonHalo * moonHorizonFade;
                }

                // 6. Dynamic Moving Voxel Clouds (2 Layers: Main Cumulus + High Cirrus)
                if (y > 0.005 && _CloudCoverage > 0.01)
                {
                    // Curved dome projection so clouds have natural perspective toward the horizon
                    float domeHeight = y + 0.19;
                    float2 domeUV = sampleDir.xz / domeHeight;

                    // Quantize domeUV for crisp stylized voxel/pixel-art cloud steps
                    if (_CloudPixelSteps > 16.0)
                    {
                        float uvStep = _CloudPixelSteps * 0.35;
                        domeUV = floor(domeUV * uvStep + 0.5) / uvStep;
                    }

                    // Wind animation driven cleanly by _CloudWindOffset from DynamicDayNightCycle
                    float2 windMain   = _CloudWindOffset.xy;
                    float2 windCirrus = _CloudWindOffset.zw;

                    float2 uvMain = domeUV * (0.68 * _CloudScale) + windMain;
                    float2 uvHigh = domeUV * (1.35 * _CloudScale) + windCirrus + float2(14.3, 8.7);

                    // Main cumulus density + billowy shaping
                    float nMain = CloudFBM(uvMain);
                    float nDetail = Noise2D(uvMain * 3.2 - windMain * 0.6);
                    float rawCumulus = nMain * 0.82 + nDetail * 0.18;

                    float threshold = 1.0 - _CloudCoverage * 0.85;
                    float cumulusMask = smoothstep(threshold, threshold + _CloudSoftness, rawCumulus);

                    // Self-shadowing sample offset toward Sun direction
                    float2 sunStepUV = normalize(sunDir.xz + float2(0.001, 0.001)) * 0.085;
                    float nShadowSample = CloudFBM(uvMain + sunStepUV);
                    float shadowThickness = saturate((nShadowSample - rawCumulus) * 3.4 + (1.0 - saturate((rawCumulus - threshold) * 3.0)) * 0.35);

                    // Quantize cloud shading into 3 stylized bands (Lit top, Mid body, Shadow base)
                    float shadeBand = 1.0 - shadowThickness;
                    if (_CloudPixelSteps > 16.0)
                    {
                        shadeBand = floor(shadeBand * 3.5 + 0.5) / 3.5;
                    }

                    float3 cumulusColor = lerp(_CloudShadowColor.rgb, _CloudMidColor.rgb, smoothstep(0.15, 0.55, shadeBand));
                    cumulusColor = lerp(cumulusColor, _CloudLitColor.rgb, smoothstep(0.55, 0.90, shadeBand));

                    // Silver/Golden lining when clouds pass near the Sun
                    float sunProximity = pow(saturate(dot(dir, sunDir)), 8.0);
                    float edgeFactor = cumulusMask * (1.0 - cumulusMask * 0.78);
                    cumulusColor += _SunColor.rgb * (sunProximity * edgeFactor * 1.15);

                    // High-altitude wispy cirrus layer
                    float nCirrus = CloudFBM(uvHigh * float2(1.4, 0.65));
                    float cirrusThreshold = 1.0 - (_CloudCoverage * 0.58);
                    float cirrusMask = smoothstep(cirrusThreshold, cirrusThreshold + 0.18, nCirrus) * 0.42;
                    float3 cirrusColor = lerp(_CloudMidColor.rgb, _CloudLitColor.rgb, 0.75);

                    // Fade clouds smoothly near the horizon so they blend into atmospheric mist
                    float horizonFade = smoothstep(0.015, 0.20, y);

                    // Composite high cirrus first, then main cumulus in front
                    skyCol = lerp(skyCol, cirrusColor, saturate(cirrusMask * horizonFade));
                    skyCol = lerp(skyCol, cumulusColor, saturate(cumulusMask * horizonFade));
                }

                return half4(skyCol, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
