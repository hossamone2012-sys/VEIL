// VEIL - Memory shimmer for echoes, resonance effects and Memory Sea props.
// A slow sin-wobble distorts the sprite as if it is being replayed by the
// Veil, while a pulsing luminance heartbeat and soft edge glow mark the
// object as unstable memory rather than solid matter.
Shader "VEIL/MemoryShimmer"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _EchoColor ("Echo Tint", Color) = (0.25, 0.9, 0.85, 1)
        _WobbleStrength ("Wobble Strength", Range(0, 0.2)) = 0.03
        _WobbleScale ("Wobble Scale", Range(1, 40)) = 9
        _WobbleSpeed ("Wobble Speed", Range(0, 6)) = 1.6
        _PulseSpeed ("Pulse Speed", Range(0, 6)) = 1.0
        _PulseStrength ("Pulse Strength", Range(0, 1)) = 0.35
        _EdgeGlow ("Edge Glow", Range(0, 1)) = 0.4
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex ShimmerVertex
            #pragma fragment ShimmerFragment

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                half3 wob   : TEXCOORD4;
            };

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _EchoColor;
                half _WobbleStrength;
                half _WobbleScale;
                half _WobbleSpeed;
                half _PulseSpeed;
                half _PulseStrength;
                half _EdgeGlow;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            Varyings ShimmerVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings o = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                o.color = input.color * unity_SpriteColor;

                float2 worldXY = TransformObjectToWorld(input.positionOS).xy;
                o.wob.x = worldXY.x * _WobbleScale * 0.1h;
                o.wob.y = worldXY.y * _WobbleScale * 0.1h;
                o.wob.z = _Time.y;
                #if defined(DEBUG_DISPLAY)
                o.positionWS = TransformObjectToWorld(input.positionOS);
                #endif
                return o;
            }

            half4 ShimmerFragment(Varyings input) : SV_Target
            {
                half t = input.wob.z;

                float2 uv = input.uv;
                uv.x += sin(input.wob.y * 1.9h + t * _WobbleSpeed) * _WobbleStrength;
                uv.y += cos(input.wob.x * 1.4h - t * _WobbleSpeed * 0.8h) * _WobbleStrength * 0.6h;

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                half pulse = 0.5h + 0.5h * sin(t * _PulseSpeed * 6.28318h);
                half boost = lerp(1.0h, 1.0h + _PulseStrength * 2.0h, pulse);

                half2 centered = abs(uv - 0.5h) * 2.0h;
                half edge = saturate(max(centered.x, centered.y));

                half3 rgb = lerp(tex.rgb, _EchoColor.rgb, 0.4h) * boost
                          + _EchoColor.rgb * pow(edge, 3.0h) * _EdgeGlow;
                half alpha = tex.a * input.color.a;
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/2D/Sprite-Unlit-Default"
}
