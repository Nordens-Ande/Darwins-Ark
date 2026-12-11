Shader "Custom/ProceduralCloud"
{
    Properties
    {
        [HideInInspector] _MainTex ("Texture", 2D) = "white" {}

        _CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
        _ShadowColor ("Shadow Color", Color) = (0.80, 0.86, 0.95, 1)
        _ShadowStrength ("Shadow Strength", Range(0,1)) = 0.5

        _WarmColor ("Warm Tint", Color) = (1.00, 0.89, 0.86, 1)
        _CoolColor ("Cool Tint", Color) = (0.88, 0.89, 1.00, 1)
        _TintStrength ("Tint Strength", Range(0,1)) = 0.7
        _TintScale ("Tint Scale", Float) = 0.008

        _NoiseScale ("Noise Scale", Float) = 3
        _Opacity ("Opacity", Range(0,3)) = 1
        _MorphSpeed ("Morph Speed", Float) = 0.05

        _CloudWidth ("Cloud Width", Float) = 1.2
        _CloudHeight ("Cloud Height", Float) = 0.85

        _Seed ("Seed", Float) = 0

        _EdgeSoftness ("Edge Softness", Range(0.01, 0.4)) = 0.10
        _ShapeVariation ("Shape Variation", Range(0,0.5)) = 0.18
        _DetailVariation ("Detail Variation", Range(0,0.3)) = 0.08
        _BorderFade ("Border Fade", Range(0.01, 0.5)) = 0.12

        // Set by Unity UI when the cloud is inside a Mask
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "IgnoreProjector" = "True"
            "PreviewType" = "Plane"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Cull Off
        ColorMask [_ColorMask]

        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 positionUI : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _CloudColor;
                half4 _ShadowColor;
                float _ShadowStrength;

                half4 _WarmColor;
                half4 _CoolColor;
                float _TintStrength;
                float _TintScale;

                float _NoiseScale;
                float _Opacity;
                float _MorphSpeed;

                float _CloudWidth;
                float _CloudHeight;

                float _Seed;

                float _EdgeSoftness;
                float _ShapeVariation;
                float _DetailVariation;
                float _BorderFade;
            CBUFFER_END

            // Set per renderer by RectMask2D
            float4 _ClipRect;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.color = IN.color;
                OUT.uv = IN.uv;
                OUT.positionUI = IN.positionOS.xy;
                return OUT;
            }

            // Stays stable for large inputs, so high seeds don't turn blocky
            float hash21(float2 p)
            {
                float3 p3 = frac(p.xyx * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);

                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));

                float2 u = f * f * (3.0 - 2.0 * f);

                return lerp(
                    lerp(a, b, u.x),
                    lerp(c, d, u.x),
                    u.y
                );
            }

            float fbm(float2 p)
            {
                // Rotate between octaves to hide the noise grid
                const float2x2 octaveRotation = float2x2(1.6, 1.2, -1.2, 1.6);

                float value = 0.0;
                float amplitude = 0.5;

                for (int i = 0; i < 4; i++)
                {
                    value += noise(p) * amplitude;

                    p = mul(octaveRotation, p);
                    amplitude *= 0.5;
                }

                return value;
            }

            // Noise is sampled on a circle so the outline wraps without a seam.
            // A circle of radius r covers 2*PI*r noise units.
            float RandomShapeRadius(float2 direction, float seed, float time)
            {
                float largeShape =
                    fbm(
                        direction * 0.48 +
                        float2(seed, time + seed * 0.17)
                    );

                float smallShape =
                    fbm(
                        direction * 1.11 +
                        float2(seed * 1.7, time * 0.7 + seed + 5.0)
                    );

                return 0.52
                    + largeShape * _ShapeVariation
                    + smallShape * _DetailVariation;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // -1..1 across the quad
                float2 quad = IN.uv * 2.0 - 1.0;

                float2 centered = quad / float2(_CloudWidth, _CloudHeight);

                float time = _Time.y * _MorphSpeed;

                float distanceFromCenter = length(centered);

                float2 direction =
                    centered / max(distanceFromCenter, 0.0001);

                float targetRadius =
                    RandomShapeRadius(direction, _Seed, time);

                float detail =
                    fbm(
                        centered * _NoiseScale +
                        float2(_Seed, time)
                    );

                targetRadius += (detail - 0.5) * _DetailVariation;

                float alpha =
                    1.0 -
                    smoothstep(
                        targetRadius - _EdgeSoftness,
                        targetRadius + _EdgeSoftness,
                        distanceFromCenter
                    );

                // Fade out before the quad border so nothing is cut off flat
                alpha *= 1.0 - smoothstep(1.0 - _BorderFade, 1.0, length(quad));

                // Shade the underside, broken up by the detail noise
                float shade =
                    1.0 -
                    smoothstep(
                        -0.6,
                        0.4,
                        centered.y / targetRadius + (detail - 0.5)
                    );

                // Tint patches follow the canvas position, not the single quad,
                // so they flow across overlapping clouds without visible circles
                float2 tintPosition = IN.positionUI * _TintScale;

                float warm =
                    smoothstep(0.4, 0.8, noise(tintPosition + time * 0.1));

                float cool =
                    smoothstep(0.4, 0.8, noise(tintPosition * 1.3 + 37.0 - time * 0.08));

                half3 color = _CloudColor.rgb;

                color *= lerp(half3(1, 1, 1), _WarmColor.rgb, warm * _TintStrength);
                color *= lerp(half3(1, 1, 1), _CoolColor.rgb, cool * _TintStrength);

                color =
                    lerp(
                        color,
                        color * _ShadowColor.rgb,
                        shade * _ShadowStrength
                    );

                // Opacity can go above 1 to thicken the soft edge
                alpha = saturate(alpha * _Opacity) * _CloudColor.a;

                // Image color and CanvasGroup fading
                half4 result = half4(color, alpha) * IN.color;

                #ifdef UNITY_UI_CLIP_RECT
                float2 inside =
                    step(_ClipRect.xy, IN.positionUI) *
                    step(IN.positionUI, _ClipRect.zw);

                result.a *= inside.x * inside.y;
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(result.a - 0.001);
                #endif

                return result;
            }
            ENDHLSL
        }
    }
}
