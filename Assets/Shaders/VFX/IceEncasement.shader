Shader "Custom/VFX/IceEncasement"
{
    Properties
    {
        [Header(Color and Transparency)]
        _IceColor ("Ice Tint", Color) = (0.2, 0.65, 0.9, 0.65)
        _CoreColor ("Inner Deep Ice", Color) = (0.05, 0.25, 0.55, 0.9)
        _FrostColor ("Frost / Edge Color", Color) = (0.85, 0.96, 1.0, 1.0)
        _BaseAlpha ("Base Alpha", Range(0.0, 1.0)) = 0.55

        [Header(Fresnel Rim)]
        _FresnelPower ("Fresnel Sharpness", Range(0.5, 8.0)) = 2.5
        _FrostIntensity ("Frost Glow Intensity", Range(0.0, 4.0)) = 1.8

        [Header(Internal Cracks)]
        _CrackScale ("Crack Scale", Float) = 4.0
        _CrackSharpness ("Crack Sharpness", Range(1.0, 30.0)) = 15.0
        _CrackIntensity ("Crack Brightness", Range(0.0, 3.0)) = 1.4

        [Header(Specular and Shell)]
        _Smoothness ("Specular Glint", Range(0.0, 1.0)) = 0.85
        _Extrusion ("Shell Bulge (Extrusion)", Range(0.0, 0.25)) = 0.04
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Transparent" 
            "Queue" = "Transparent+50" 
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
                float4 _IceColor;
                float4 _CoreColor;
                float4 _FrostColor;
                float _BaseAlpha;
                float _FresnelPower;
                float _FrostIntensity;
                float _CrackScale;
                float _CrackSharpness;
                float _CrackIntensity;
                float _Smoothness;
                float _Extrusion;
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
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Fast hash for 3D Voronoi cell generation
            float3 hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            // Distance to crystalline crack planes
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

                // Slight outward extrusion so the ice shell wraps cleanly over character models
                float3 displacedOS = input.positionOS.xyz + input.normalOS * _Extrusion;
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

                // Fresnel edge glow (frosty crystal boundary)
                float NdotV = saturate(dot(normalWS, viewDirWS));
                float fresnel = pow(1.0 - NdotV, _FresnelPower);

                // Procedural 3D crystalline fracture planes
                float crackDistance = VoronoiCracks(input.positionWS * _CrackScale);
                float crack = 1.0 - saturate(crackDistance * _CrackSharpness);
                crack = pow(crack, 2.0) * _CrackIntensity;

                // Lighting
                Light mainLight = GetMainLight();
                float NdotL = saturate(dot(normalWS, mainLight.direction));
                float3 halfVec = normalize(mainLight.direction + viewDirWS);
                float NdotH = saturate(dot(normalWS, halfVec));
                float specular = pow(NdotH, _Smoothness * 128.0 + 1.0) * _Smoothness;

                // Color blend: core depth -> ice surface -> frost rim & cracks
                float3 baseCol = lerp(_CoreColor.rgb, _IceColor.rgb, NdotV);
                float3 frostCol = _FrostColor.rgb * (fresnel * _FrostIntensity + crack);
                float3 finalRGB = baseCol + frostCol + (mainLight.color * specular * 1.5);

                float finalAlpha = saturate(_BaseAlpha + fresnel * 0.45 + crack * 0.4);

                return float4(finalRGB, finalAlpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
