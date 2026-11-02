Shader "Custom/Puzzle/BurnDissolve"
{
    Properties
    {
        [Header(Base Appearance)]
        _BaseMap ("Base Texture (Optional)", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.42, 0.28, 0.16, 1.0)
        _Smoothness ("Smoothness", Range(0.0, 1.0)) = 0.2
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 0 // Two-sided default for burning meshes

        [Header(Dissolve Progress)]
        _DissolveAmount ("Dissolve Progress", Range(0.0, 1.05)) = 0.0
        _NoiseScale ("Burn Pattern Scale", Float) = 4.0
        _DissolveTex ("Custom Noise Texture (Optional)", 2D) = "white" {}

        [Header(Burning Ember Edge)]
        [HDR] _BurnColor ("Fiery Flame Edge", Color) = (3.5, 0.85, 0.05, 1.0)
        _BurnWidth ("Flame Width", Range(0.005, 0.2)) = 0.05
        _CharColor ("Charred Ash Color", Color) = (0.05, 0.03, 0.03, 1.0)
        _AshWidth ("Charred Ash Width", Range(0.005, 0.3)) = 0.1

        [Header(Directional Burn Influence)]
        _BurnDirection ("Burn Direction (XYZ)", Vector) = (0, 1, 0, 0)
        _DirectionInfluence ("Directional Spread vs Random", Range(0.0, 1.0)) = 0.4
    }

    SubShader
    {
        Tags 
        { 
            "RenderType" = "Opaque" 
            "Queue" = "Geometry" 
            "RenderPipeline" = "UniversalPipeline" 
        }

        Cull [_Cull]

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DissolveTex);
            SAMPLER(sampler_DissolveTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _DissolveTex_ST;
                float4 _BaseColor;
                float4 _BurnColor;
                float4 _CharColor;
                float4 _BurnDirection;
                float _DissolveAmount;
                float _NoiseScale;
                float _BurnWidth;
                float _AshWidth;
                float _DirectionInfluence;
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

            float FractalNoise3D(float3 p)
            {
                float n = ValueNoise3D(p) * 0.52;
                n += ValueNoise3D(p * 2.03) * 0.26;
                n += ValueNoise3D(p * 4.07) * 0.14;
                n += ValueNoise3D(p * 8.12) * 0.08;
                return n;
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionOS = input.positionOS.xyz;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);

                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Sample base texture or procedural fallback
                float4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;

                // 3D procedural noise burn field (seamless across meshes)
                float noise = FractalNoise3D(input.positionOS * _NoiseScale);

                // Optional directional gradient (e.g. burn upward or outward)
                float dirGrad = dot(input.positionOS, normalize(_BurnDirection.xyz)) * 0.3;
                float dissolveField = lerp(noise, noise * 0.5 + dirGrad + 0.35, _DirectionInfluence);

                // Test dissolve cutoff
                float cutoff = _DissolveAmount * 1.15;
                float diff = dissolveField - cutoff;

                // Discard pixels that have completely burned away
                clip(diff);

                // Lighting
                float3 normalWS = normalize(input.normalWS);
                Light mainLight = GetMainLight();
                float NdotL = saturate(dot(normalWS, mainLight.direction));
                float3 litColor = texCol.rgb * (mainLight.color * (NdotL * 0.8 + 0.2));

                // Charred ash zone
                float charThreshold = _BurnWidth + _AshWidth;
                if (diff < charThreshold)
                {
                    float ashFactor = 1.0 - saturate((diff - _BurnWidth) / max(_AshWidth, 0.001));
                    litColor = lerp(litColor, _CharColor.rgb, ashFactor * 0.95);
                }

                // Blazing fire edge glow
                float3 emission = float3(0, 0, 0);
                if (diff < _BurnWidth)
                {
                    float burnFactor = 1.0 - saturate(diff / max(_BurnWidth, 0.001));
                    // Flame flicker
                    float flicker = 0.85 + 0.15 * sin(_Time.y * 35.0 + input.positionOS.y * 15.0);
                    emission = _BurnColor.rgb * pow(burnFactor, 1.4) * flicker * 2.5;
                }

                return float4(litColor + emission, 1.0);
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

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _DissolveTex_ST;
                float4 _BaseColor;
                float4 _BurnColor;
                float4 _CharColor;
                float4 _BurnDirection;
                float _DissolveAmount;
                float _NoiseScale;
                float _BurnWidth;
                float _AshWidth;
                float _DirectionInfluence;
                float _Smoothness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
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

            float FractalNoise3D(float3 p)
            {
                float n = ValueNoise3D(p) * 0.52;
                n += ValueNoise3D(p * 2.03) * 0.26;
                n += ValueNoise3D(p * 4.07) * 0.14;
                n += ValueNoise3D(p * 8.12) * 0.08;
                return n;
            }

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionOS = input.positionOS.xyz;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);

                return output;
            }

            float4 ShadowFrag(Varyings input) : SV_Target
            {
                float noise = FractalNoise3D(input.positionOS * _NoiseScale);
                float dirGrad = dot(input.positionOS, normalize(_BurnDirection.xyz)) * 0.3;
                float dissolveField = lerp(noise, noise * 0.5 + dirGrad + 0.35, _DirectionInfluence);
                float cutoff = _DissolveAmount * 1.15;
                clip(dissolveField - cutoff);

                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
