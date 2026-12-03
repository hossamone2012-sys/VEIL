// VEIL - Additive light shaft for amber light sources and veil openings.
// Vertical soft gradient with slow banding scroll. Rendered additive so it
// only ever brightens what is behind it and never blocks gameplay.
Shader "VEIL/LightShaft"
{
    Properties
    {
        _MainTex ("Shaft Texture", 2D) = "white" {}
        _ShaftColor ("Shaft Color", Color) = (1.0, 0.78, 0.42, 0.35)
        _BandSpeed ("Band Speed", Range(0, 2)) = 0.2
        _BandScale ("Band Scale", Range(1, 30)) = 8
        _TopFade ("Top Fade", Range(0, 1)) = 0.9
        _Intensity ("Intensity", Range(0, 3)) = 1
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend One One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex ShaftVertex
            #pragma fragment ShaftFragment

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
                half3 shaft : TEXCOORD4;
            };

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _ShaftColor;
                half _BandSpeed;
                half _BandScale;
                half _TopFade;
                half _Intensity;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            Varyings ShaftVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings o = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                o.color = input.color * unity_SpriteColor;

                float2 worldXY = TransformObjectToWorld(input.positionOS).xy;
                o.shaft.x = worldXY.x * _BandScale * 0.1h;
                o.shaft.y = worldXY.y;
                o.shaft.z = _Time.y * _BandSpeed;
                #if defined(DEBUG_DISPLAY)
                o.positionWS = TransformObjectToWorld(input.positionOS);
                #endif
                return o;
            }

            half4 ShaftFragment(Varyings input) : SV_Target
            {
                half t = input.shaft.z;

                half band = sin(input.shaft.x + t * 3.0h) * 0.5h + 0.5h;
                band = lerp(0.7h, 1.0h, band);

                half vertical = saturate(1.0h - input.uv.y * _TopFade);
                vertical = pow(vertical, 1.5h);

                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half glow = tex.a * vertical * band * _Intensity * input.color.a;
                return half4(_ShaftColor.rgb * glow, glow * _ShaftColor.a);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
