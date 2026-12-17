// Lit shader for all plants. The root takes the color of the ground and fades up into the plant's own color.
// Plants that are drying out also sag and lose their color. PlantWilt.cs drives the per plant values, PlantManager the blend settings.
Shader "Darwins Ark/Plant Biome Blend"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _Smoothness("Smoothness", Range(0, 1)) = 0.5
        _Metallic("Metallic", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2

        [Header(Wilting)]
        _Desaturation("Desaturation", Range(0, 1)) = 0.7
        _Darkening("Darkening", Range(0, 1)) = 0.2
        _Droop("Outer Leaf Droop", Range(0, 0.9)) = 0.55
        _Slump("Slump", Range(0, 0.5)) = 0.15
        _Lean("Sideways Lean", Range(0, 1)) = 0.25

        // set per plant from code
        [HideInInspector] _Wilt("Wilt", Range(0, 1)) = 0
        [HideInInspector] _PlantBase("Plant Base", Vector) = (0, 0, 0, 0)
        [HideInInspector] _PlantHeight("Plant Height", Float) = 1
        [HideInInspector] _PlantRadius("Plant Radius", Float) = 0.5
        [HideInInspector] _GroundColor("Ground Color", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float4 _PlantBase;
            float4 _GroundColor; // rgb = ground color under the plant, a = 0 if there is none
            half _Smoothness;
            half _Metallic;
            half _Desaturation;
            half _Darkening;
            float _Droop;
            float _Slump;
            float _Lean;
            float _Wilt;
            float _PlantHeight;
            float _PlantRadius;
        CBUFFER_END

        // global, set by PlantManager so all plants share them
        float _RootBlendHeight;
        float _RootBlendStrength;

        // Done in world space, so it does not matter how each model is rotated or scaled.
        // Every pass has to use this, otherwise shadows and depth would not match the plant.
        float3 ApplyWilt(float3 positionWS)
        {
            float3 offset = positionWS - _PlantBase.xyz;
            float height = max(offset.y, 0.0);
            float heightFactor = saturate(height / max(_PlantHeight, 0.001));
            float reachFactor = saturate(length(offset.xz) / max(_PlantRadius, 0.001));

            // outer leaves drop the most and the whole plant sinks a little.
            // both are a fraction of the height, so nothing goes below the ground
            float drop = saturate(_Droop * reachFactor * reachFactor + _Slump * heightFactor);
            positionWS.y -= _Wilt * drop * height;

            // upright plants have little reach, so they bend over sideways instead.
            // the direction comes from the position so neighbours don't all lean the same way
            float angle = frac(sin(dot(_PlantBase.xz, float2(12.9898, 78.233))) * 43758.5453) * TWO_PI;
            float bend = _Wilt * _Lean * heightFactor * heightFactor;
            positionWS.xz += float2(cos(angle), sin(angle)) * bend * _PlantHeight;
            positionWS.y -= bend * 0.4 * height;

            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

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
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                float heightAboveBase : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionWS = ApplyWilt(TransformObjectToWorld(input.positionOS.xyz));
                // measured after wilting, so leaves that droop down to the ground get the ground color too
                output.heightAboveBase = output.positionWS.y - _PlantBase.y;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;

                // wash out the plant's own color and make it a bit duller, so every plant keeps its hue
                albedo = lerp(albedo, Luminance(albedo).xxx, _Wilt * _Desaturation);
                albedo *= 1.0 - _Wilt * _Darkening;

                // 1 at the root, 0 from _RootBlendHeight (a fraction of the plant's height) and up
                float blendTop = max(_PlantHeight * _RootBlendHeight, 0.0001);
                half rootBlend = (1.0 - smoothstep(0.0, blendTop, input.heightAboveBase)) * _RootBlendStrength * _GroundColor.a;
                albedo = lerp(albedo, _GroundColor.rgb, rootBlend);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                // the root is also lit like the ground, otherwise the same color would look different
                inputData.normalWS = normalize(lerp(normalize(input.normalWS), float3(0, 1, 0), rootBlend));
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(inputData.normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = _Metallic;
                surface.smoothness = lerp(_Smoothness * (1.0 - _Wilt), 0.5, rootBlend); // dry leaves are not shiny, 0.5 matches the ground
                surface.occlusion = 1;
                surface.alpha = 1;

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 positionWS = ApplyWilt(TransformObjectToWorld(input.positionOS.xyz));
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                return ApplyShadowClamping(positionCS);
            }

            half4 Frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(ApplyWilt(TransformObjectToWorld(input.positionOS.xyz)));
            }

            half Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        // used by screen space ambient occlusion
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformWorldToHClip(ApplyWilt(TransformObjectToWorld(input.positionOS.xyz)));
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
