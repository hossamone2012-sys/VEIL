// VEIL - Drifting atmospheric fog for the URP 2D Renderer.
// Two counter-scrolling value-noise octaves modulate alpha so the fog
// breathes instead of sitting as a flat translucent plane. A vertical
// gradient keeps the horizon dense and the playfield clear.
Shader "VEIL/FogDrift"
{
    Properties
    {
        _MainTex ("Fog Texture", 2D) = "white" {}
        _FogColor ("Fog Color", Color) = (0.3, 0.4, 0.55, 0.18)
        _DriftSpeed ("Drift Speed", Range(0, 2)) = 0.15
        _DriftScale ("Drift Scale", Range(0.5, 20)) = 3
        _Density ("Density", Range(0, 1)) = 0.6
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.7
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

            #pragma vertex FogVertex
            #pragma fragment FogFragment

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
                half3 drift : TEXCOORD4;
            };

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _FogColor;
                half _DriftSpeed;
                half _DriftScale;
                half _Density;
                half _NoiseStrength;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            half FogNoise(half2 p)
            {
                half a = sin(p.x * 1.7h + sin(p.y * 1.3h)) * 0.5h + 0.5h;
                half b = sin(p.y * 2.3h - sin(p.x * 0.9h) * 1.4h) * 0.5h + 0.5h;
                return a * 0.6h + b * 0.4h;
            }

            Varyings FogVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings o = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                o.color = input.color * unity_SpriteColor;

                float2 worldXY = TransformObjectToWorld(input.positionOS).xy;
                o.drift.x = worldXY.x * _DriftScale * 0.1h;
                o.drift.y = worldXY.y * _DriftScale * 0.1h;
                o.drift.z = _Time.y * _DriftSpeed;
                #if defined(DEBUG_DISPLAY)
                o.positionWS = TransformObjectToWorld(input.positionOS);
                #endif
                return o;
            }

            half4 FogFragment(Varyings input) : SV_Target
            {
                half t = input.drift.z;

                half n1 = FogNoise(input.drift.xy + half2(t * 1.0h, t * 0.3h));
                half n2 = FogNoise(input.drift.xy * 2.1h + half2(-t * 1.6h, t * 0.7h));
                half cloud = n1 * 0.65h + n2 * 0.35h;

                half vertical = lerp(1.0h, 0.35h, saturate(input.uv.y));
                half density = _Density * vertical * lerp(1.0h - _NoiseStrength, 1.0h, cloud);

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half alpha = tex.a * input.color.a * _FogColor.a * saturate(density * 1.4h);
                return half4(_FogColor.rgb * tex.rgb, alpha);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/2D/Sprite-Unlit-Default"
}
