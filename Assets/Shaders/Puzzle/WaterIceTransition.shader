Shader "Custom/Puzzle/WaterIceTransition"
{
    Properties
    {
        [Header(Freeze Transition)]
        _FreezeProgress ("Freeze Progress (0 = Water, 1 = Ice)", Range(0.0, 1.0)) = 0.0
        _FreezeNoiseScale ("Freeze Creep Jaggedness", Float) = 4.0
        _FreezeDirection ("Freeze Direction Vector", Vector) = (0, 0, 1, 0)
        _DirectionInfluence ("Directional Spread vs Radial", Range(0.0, 1.0)) = 0.5

        [Header(Freezing Boundary Line)]
        [HDR] _FrostFrontColor ("Freezing Front Glow", Color) = (1.5, 2.4, 3.5, 1.0)
        _FrostFrontWidth ("Front Glow Width", Range(0.005, 0.15)) = 0.05

        [Header(Water Settings (Progress 0))]
        _WaterShallowColor ("Water Shallow Tint", Color) = (0.12, 0.62, 0.8, 0.6)
        _WaterDeepColor ("Water Deep Tint", Color) = (0.02, 0.22, 0.48, 0.85)
        _WaveSpeed ("Water Wave Speed", Float) = 1.8
        _WaveScale ("Water Wave Scale", Float) = 3.5
        _WaveHeight ("Water Wave Height", Range(0.0, 0.08)) = 0.025

        [Header(Ice Settings (Progress 1))]
        _IceColor ("Ice Base Tint", Color) = (0.22, 0.7, 0.92, 0.95)
        _FrostColor ("Frost / Crack Color", Color) = (0.9, 0.97, 1.0, 1.0)
        _CrackScale ("Ice Crystal Scale", Float) = 5.0
        _CrackSharpness ("Crack Sharpness", Range(1.0, 25.0)) = 12.0
        _CrackIntensity ("Crack Brightness", Range(0.0, 3.0)) = 1.3

        [Header(Lighting)]
        _Smoothness ("Surface Glint Smoothness", Range(0.0, 1.0)) = 0.85
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Transparent" 
            "Queue" = "Transparent+10" 
            "RenderPipeline" = "UniversalPipeline" 
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FrostFrontColor;
                float4 _WaterShallowColor;
                float4 _WaterDeepColor;
                float4 _IceColor;
                float4 _FrostColor;
                float4 _FreezeDirection;
                float _FreezeProgress;
                float _FreezeNoiseScale;
                float _DirectionInfluence;
                float _FrostFrontWidth;
                float _WaveSpeed;
                float _WaveScale;
                float _WaveHeight;
                float _CrackScale;
                float _CrackSharpness;
                float _CrackIntensity;
                float _Smoothness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 positionOS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float freezeMask : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float hash3D(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx).x;
            }

            float ValueNoise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * (3.0 - 2.0 * f);

                return lerp(
                    lerp(lerp(hash3D(i + float3(0,0,0)), hash3D(i + float3(1,0,0)), u.x),
                         lerp(hash3D(i + float3(0,1,0)), hash3D(i + float3(1,1,0)), u.x), u.y),
                    lerp(lerp(hash3D(i + float3(0,0,1)), hash3D(i + float3(1,0,1)), u.x),
                         lerp(hash3D(i + float3(0,1,1)), hash3D(i + float3(1,1,1)), u.x), u.y), u.z);
            }

            float3 hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float VoronoiCracks(float3 p)
            {
                float3 b = floor(p);
                float3 f = frac(p);
                float d1 = 8.0;
                float d2 = 8.0;

                [unroll]
                for (int z = -1; z <= 1; z++)
                {
                    [unroll]
                    for (int y = -1; y <= 1; y++)
                    {
                        [unroll]
                        for (int x = -1; x <= 1; x++)
                        {
                            float3 c = float3(x, y, z);
                            float3 r = c + hash33(b + c) - f;
                            float d = dot(r, r);
                            if (d < d1)
                            {
                                d2 = d1;
                                d1 = d;
                            }
                            else if (d < d2)
                            {
                                d2 = d;
                            }
                        }
                    }
                }
                return max(0.0, sqrt(d2) - sqrt(d1));
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionOS = input.positionOS.xyz;
                output.uv = input.uv;

                // Calculate where the freeze is locally
                float noise = ValueNoise3D(input.positionOS.xyz * _FreezeNoiseScale);
                float dir = dot(input.positionOS.xyz, normalize(_FreezeDirection.xyz)) * 0.35;
                float freezeField = lerp(noise, noise * 0.4 + dir + 0.35, _DirectionInfluence);

                // 0.0 = completely liquid water, 1.0 = completely solid ice
                float freezeMask = saturate((_FreezeProgress * 1.35) - (freezeField * 0.35));
                output.freezeMask = freezeMask;

                // Water wave ripples (damps down to 0 as water freezes into flat, solid walkable ice)
                float waveFactor = 1.0 - freezeMask;
                float wave = (sin(input.positionOS.x * _WaveScale + _Time.y * _WaveSpeed) +
                              cos(input.positionOS.z * _WaveScale + _Time.y * _WaveSpeed * 1.25)) * _WaveHeight * waveFactor;

                float3 displacedOS = input.positionOS.xyz + float3(0, wave, 0);

                output.positionWS = TransformObjectToWorld(displacedOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);

                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(_WorldSpaceCameraPos - input.positionWS);
                float NdotV = saturate(dot(normalWS, viewDirWS));
                float fresnel = pow(1.0 - NdotV, 3.0);

                // Lighting
                Light mainLight = GetMainLight();
                float NdotL = saturate(dot(normalWS, mainLight.direction));
                float3 halfVec = normalize(mainLight.direction + viewDirWS);
                float NdotH = saturate(dot(normalWS, halfVec));
                float specular = pow(NdotH, _Smoothness * 128.0 + 1.0) * _Smoothness;

                // --- 1. Water State ---
                // Subtle moving ripple normals
                float ripple = sin(input.positionWS.x * _WaveScale * 2.0 + _Time.y * _WaveSpeed * 2.0) *
                               cos(input.positionWS.z * _WaveScale * 2.0 + _Time.y * _WaveSpeed * 2.2);
                float3 waterNormal = normalize(normalWS + float3(ripple * 0.15, 0, ripple * 0.15) * (1.0 - input.freezeMask));
                float waterNdotV = saturate(dot(waterNormal, viewDirWS));
                float3 waterRGB = lerp(_WaterDeepColor.rgb, _WaterShallowColor.rgb, waterNdotV);
                waterRGB += mainLight.color * specular * 1.2;
                float waterAlpha = lerp(_WaterDeepColor.a, _WaterShallowColor.a, waterNdotV);

                // --- 2. Ice State ---
                float crackDistance = VoronoiCracks(input.positionWS * _CrackScale);
                float crack = 1.0 - saturate(crackDistance * _CrackSharpness);
                crack = pow(crack, 2.0) * _CrackIntensity;

                float3 iceRGB = _IceColor.rgb + _FrostColor.rgb * (fresnel * 1.2 + crack);
                iceRGB += mainLight.color * specular * 1.5;
                float iceAlpha = saturate(_IceColor.a + fresnel * 0.3 + crack * 0.3);

                // --- 3. Transition & Freezing Front ---
                // Blend base colors between water and ice
                float isIce = smoothstep(0.45, 0.55, input.freezeMask);
                float3 surfaceRGB = lerp(waterRGB, iceRGB, isIce);
                float surfaceAlpha = lerp(waterAlpha, iceAlpha, isIce);

                // Glowing crystallization front at the boundary
                float frontDist = abs(input.freezeMask - 0.5);
                float frontLine = 1.0 - saturate(frontDist / max(_FrostFrontWidth, 0.001));
                frontLine = pow(frontLine, 2.0);

                // Sparkle on the freezing front
                float sparkle = 0.8 + 0.2 * sin(_Time.y * 30.0 + input.positionWS.x * 25.0);
                float3 frontEmission = _FrostFrontColor.rgb * frontLine * sparkle * 2.2;

                return float4(surfaceRGB + frontEmission, surfaceAlpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
