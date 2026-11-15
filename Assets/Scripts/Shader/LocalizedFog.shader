
Shader "Custom/LocalizedFog"
{
    Properties
    {
        _FogColor ("Fog Color", Color) = (0.7, 0.8, 0.9, 1)
        _ViewColor ("View Color", Color) = (0.9, 0.95, 1, 1)

        _Density ("Density", Range(0, 5)) = 0.5
        _ViewColorPower ("View Color Power", Range(0.1, 8)) = 2
        _ViewColorDirection ("View Color Direction", Vector) = (0, 1, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "LocalizedFog"

            Cull Front
            ZWrite Off
            ZTest Always
            Blend One Zero

            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FogColor;
                float4 _ViewColor;
                float4 _ViewColorDirection;
                float _Density;
                float _ViewColorPower;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs pos =
                    GetVertexPositionInputs(input.positionOS.xyz);

                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;

                return output;
            }

            float2 RayBoxIntersection(
                float3 rayOrigin,
                float3 rayDirection,
                out float tEnter,
                out float tExit)
            {
                float3 t0 = (-0.5 - rayOrigin) / rayDirection;
                float3 t1 = ( 0.5 - rayOrigin) / rayDirection;

                float3 tMin = min(t0, t1);
                float3 tMax = max(t0, t1);

                tEnter = max(max(tMin.x, tMin.y), tMin.z);
                tExit  = min(min(tMax.x, tMax.y), tMax.z);

                return float2(tEnter, tExit);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);

                // Camera ray
                float3 cameraPos = GetCameraPositionWS();

                float3 rayDir = normalize(
                    input.positionWS - cameraPos
                );

                // Transform ray into cube local space.
                float3 localOrigin =
                    TransformWorldToObject(cameraPos);

                float3 localDirection =
                    TransformWorldToObjectDir(rayDir);

                // Intersect ray with unit cube.
                float tEnter;
                float tExit;

                RayBoxIntersection(
                    localOrigin,
                    localDirection,
                    tEnter,
                    tExit
                );

                tEnter = max(tEnter, 0.0);

                // Scene depth
                float rawDepth = SampleSceneDepth(uv);

                float sceneDistance = tExit;

                if (abs(rawDepth - UNITY_RAW_FAR_CLIP_VALUE) > 0.00001)
                {
                    float3 sceneWS = ComputeWorldSpacePosition(
                        uv,
                        rawDepth,
                        UNITY_MATRIX_I_VP
                    );

                    sceneDistance = dot(
                        sceneWS - cameraPos,
                        rayDir
                    );
                }

                // Clip fog at scene geometry.
                float tEnd = min(tExit, sceneDistance);

                float fogDistance = max(
                    0.0,
                    tEnd - tEnter
                );

                // Beer-Lambert fog absorption.
                float fogAmount = 1.0 - exp(
                    -_Density * fogDistance
                );

                // View-dependent fog color.
                float viewFactor = saturate(
                    0.5 + 0.5 * dot(
                        rayDir,
                        normalize(_ViewColorDirection.xyz)
                    )
                );

                viewFactor = pow(
                    viewFactor,
                    _ViewColorPower
                );

                float3 fogColor = lerp(
                    _FogColor.rgb,
                    _ViewColor.rgb,
                    viewFactor
                );

                // Original scene color.
                float3 sceneColor = SampleSceneColor(uv);

                // Composite.
                float3 finalColor = lerp(
                    sceneColor,
                    fogColor,
                    fogAmount
                );

                return half4(finalColor, 1);
            }

            ENDHLSL
        }
    }
}
