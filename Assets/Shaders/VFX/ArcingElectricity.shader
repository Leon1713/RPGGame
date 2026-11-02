Shader "Custom/VFX/ArcingElectricity"
{
    Properties
    {
        [Header(Electricity Colors)]
        [HDR] _ArcColor ("Arc Outer Color", Color) = (0.1, 0.6, 1.0, 1.0)
        [HDR] _CoreColor ("Arc Hot Core Color", Color) = (0.9, 0.96, 1.0, 1.0)
        _GlowIntensity ("Glow Multiplier", Range(0.5, 6.0)) = 2.5

        [Header(Arc Dynamics)]
        _ArcScale ("Arc Frequency / Density", Float) = 3.5
        _JitterSpeed ("Jitter / Jump Rate", Float) = 22.0
        _ArcThickness ("Arc Width", Range(0.005, 0.25)) = 0.05
        _CoreThickness ("Core Hot Width", Range(0.001, 0.1)) = 0.015
        _Jaggedness ("Jagged Distortion", Range(0.0, 3.0)) = 1.6

        [Header(Electric Corona Aura)]
        _FresnelPower ("Corona Rim Power", Range(0.5, 6.0)) = 2.0
        _CoronaIntensity ("Corona Glow", Range(0.0, 2.0)) = 0.7

        [Header(Mesh Extrusion)]
        _Extrusion ("Outward Extrusion", Range(0.0, 0.3)) = 0.06
        _VertexJitter ("Displacement Jitter", Range(0.0, 0.08)) = 0.02
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Transparent" 
            "Queue" = "Transparent+200" 
            "RenderPipeline" = "UniversalPipeline" 
        }

        Pass
        {
            Name "ForwardAdditive"
            Tags { "LightMode" = "UniversalForward" }

            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ArcColor;
                float4 _CoreColor;
                float _GlowIntensity;
                float _ArcScale;
                float _JitterSpeed;
                float _ArcThickness;
                float _CoreThickness;
                float _Jaggedness;
                float _FresnelPower;
                float _CoronaIntensity;
                float _Extrusion;
                float _VertexJitter;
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
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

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

                // Rapid stepped jitter so the aura crackles and twitches physically
                float stepTime = floor(_Time.y * _JitterSpeed);
                float3 jitterSeed = hash33(float3(stepTime, stepTime * 1.7, stepTime * 0.3));
                float jitter = (jitterSeed.x - 0.5) * _VertexJitter;

                float3 displacedOS = input.positionOS.xyz + input.normalOS * (_Extrusion + jitter);

                output.positionOS = input.positionOS.xyz;
                output.positionWS = TransformObjectToWorld(displacedOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;

                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = normalize(_WorldSpaceCameraPos - input.positionWS);

                // Stepped time quantization creates high-voltage jumping arcs rather than smooth scrolling
                float stepTime = floor(_Time.y * _JitterSpeed);
                float3 randShift = hash33(float3(stepTime * 0.12, stepTime * 0.43, stepTime * 0.91)) * 12.0;

                // Primary electrical field in local space
                float3 p = input.positionOS * _ArcScale + randShift;

                // High-frequency sin/cos domain warping creates jagged, lightning-like angles
                float3 distortion = float3(
                    sin(p.y * 3.7 + _Time.y * 15.0),
                    cos(p.z * 4.1 + _Time.y * 18.0),
                    sin(p.x * 3.3 + _Time.y * 16.0)
                ) * _Jaggedness * 0.2;

                p += distortion;

                // Primary bolt distance
                float d1 = VoronoiCracks(p);
                float arc1 = 1.0 - saturate(d1 / max(_ArcThickness, 0.001));
                arc1 = pow(arc1, 3.0);

                float core1 = 1.0 - saturate(d1 / max(_CoreThickness, 0.001));
                core1 = pow(core1, 4.0);

                // Secondary branching fork
                float3 p2 = p * 1.8 + randShift.yzx;
                float d2 = VoronoiCracks(p2);
                float arc2 = 1.0 - saturate(d2 / max(_ArcThickness * 0.7, 0.001));
                arc2 = pow(arc2, 3.0) * 0.55;

                // Silhouette electric corona (shivering electric charge clinging to the character rim)
                float NdotV = saturate(dot(normalWS, viewDirWS));
                float fresnel = pow(1.0 - NdotV, _FresnelPower);
                float flicker = 0.75 + 0.25 * sin(_Time.y * 50.0 + input.positionOS.y * 20.0);
                float corona = fresnel * _CoronaIntensity * flicker;

                // Combine lightning bolts + hot core + outer glow
                float3 totalArc = _ArcColor.rgb * (arc1 + arc2) + _CoreColor.rgb * (core1 * 2.2);
                float3 totalCorona = _ArcColor.rgb * corona;

                float3 finalColor = (totalArc + totalCorona) * _GlowIntensity;

                return float4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
