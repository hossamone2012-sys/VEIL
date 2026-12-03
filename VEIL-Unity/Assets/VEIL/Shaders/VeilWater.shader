// VEIL - Animated water surface for the URP 2D Renderer.
// Two scrolling ripple octaves distort the sprite UV, a vertical
// gradient tints shallow water lighter than deep water, and a moving
// specular band suggests moonlight on the surface.
// Responds to URP 2D lights (Universal2D pass).
Shader "VEIL/WaterSurface"
{
    Properties
    {
        _MainTex ("Water Texture", 2D) = "white" {}
        _ShallowColor ("Shallow Tint", Color) = (0.45, 0.85, 0.85, 0.75)
        _DeepColor ("Deep Tint", Color) = (0.05, 0.18, 0.35, 0.95)
        _RippleStrength ("Ripple Strength", Range(0, 0.25)) = 0.06
        _RippleScale ("Ripple Scale", Range(1, 40)) = 12
        _RippleSpeed ("Ripple Speed", Range(0, 4)) = 1.2
        _SparkleStrength ("Sparkle Strength", Range(0, 1)) = 0.25
        _SparkleScale ("Sparkle Scale", Range(4, 60)) = 24
        _SparkleSpeed ("Sparkle Speed", Range(0, 4)) = 0.8
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _MaskTex ("Mask", 2D) = "white" {}
        [HideInInspector] _NormalMap ("Normal Map", 2D) = "bump" {}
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
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex WaterVertex
            #pragma fragment WaterFragment

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/CombinedShapeLightShared.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_LIT_OUTPUTS
                half4 color : COLOR;
                half3 wave  : TEXCOORD4;
            };

            // NOTE: Do not ifdef the properties here as SRP batcher can not handle different layouts.
            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half _RippleStrength;
                half _RippleScale;
                half _RippleSpeed;
                half _SparkleStrength;
                half _SparkleScale;
                half _SparkleSpeed;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            Varyings WaterVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings o = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                o.lightingUV = half2(ComputeScreenPos(o.positionCS / o.positionCS.w).xy);
                o.color = input.color * unity_SpriteColor;

                float2 worldXY = TransformObjectToWorld(input.positionOS).xy;
                o.wave.x = worldXY.x;
                o.wave.y = worldXY.y;
                o.wave.z = _Time.y;
                #if defined(DEBUG_DISPLAY)
                o.positionWS = TransformObjectToWorld(input.positionOS);
                o.normalWS = TransformObjectToWorldDir(input.normal);
                #endif
                return o;
            }

            half4 WaterFragment(Varyings input) : SV_Target
            {
                half phase = input.wave.z * _RippleSpeed;
                half2 ripple;
                ripple.x = sin(input.wave.x * _RippleScale * 0.11h + phase + input.wave.y * 0.7h)
                         + 0.5h * sin(input.wave.x * _RippleScale * 0.23h - phase * 1.7h);
                ripple.y = sin(input.wave.y * _RippleScale * 0.13h - phase * 1.3h);

                float2 uv = input.uv + ripple * _RippleStrength * 0.01h;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                half depth = saturate(1.0h - input.uv.y);
                half4 tint = lerp(_ShallowColor, _DeepColor, depth);

                half sparkleBand = sin(input.wave.x * _SparkleScale * 0.09h + input.wave.z * _SparkleSpeed)
                                 * sin(input.wave.y * _SparkleScale * 0.14h - input.wave.z * _SparkleSpeed * 0.6h);
                half sparkle = pow(saturate(sparkleBand), 8.0h) * _SparkleStrength;

                half3 rgb = tex.rgb * tint.rgb + sparkle.xxx;
                half alpha = tex.a * input.color.a * lerp(_ShallowColor.a, _DeepColor.a, depth);
                half4 color = half4(rgb, alpha) * input.color;

                SurfaceData2D surfaceData;
                InputData2D inputData;

                InitializeSurfaceData(color.rgb, color.a, surfaceData);
                InitializeInputData(input.uv, input.lightingUV, inputData);

                #if defined(DEBUG_DISPLAY)
                    SETUP_DEBUG_TEXTURE_DATA_2D_NO_TS(inputData, input.positionWS, input.positionCS, _MainTex);
                #endif

                return CombinedShapeLightShared(surfaceData, inputData);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" "Queue"="Transparent" "RenderType"="Transparent"}

            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex WaterVertexUnlit
            #pragma fragment WaterFragmentUnlit

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                half3 wave  : TEXCOORD4;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half _RippleStrength;
                half _RippleScale;
                half _RippleSpeed;
                half _SparkleStrength;
                half _SparkleScale;
                half _SparkleSpeed;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            Varyings WaterVertexUnlit(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings o = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                o.color = input.color * unity_SpriteColor;

                float2 worldXY = TransformObjectToWorld(input.positionOS).xy;
                o.wave.x = worldXY.x;
                o.wave.y = worldXY.y;
                o.wave.z = _Time.y;
                #if defined(DEBUG_DISPLAY)
                o.positionWS = TransformObjectToWorld(input.positionOS);
                o.normalWS = TransformObjectToWorldDir(input.normal);
                #endif
                return o;
            }

            half4 WaterFragmentUnlit(Varyings input) : SV_Target
            {
                half phase = input.wave.z * _RippleSpeed;
                half2 ripple;
                ripple.x = sin(input.wave.x * _RippleScale * 0.11h + phase + input.wave.y * 0.7h)
                         + 0.5h * sin(input.wave.x * _RippleScale * 0.23h - phase * 1.7h);
                ripple.y = sin(input.wave.y * _RippleScale * 0.13h - phase * 1.3h);

                float2 uv = input.uv + ripple * _RippleStrength * 0.01h;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                half depth = saturate(1.0h - input.uv.y);
                half4 tint = lerp(_ShallowColor, _DeepColor, depth);

                half sparkleBand = sin(input.wave.x * _SparkleScale * 0.09h + input.wave.z * _SparkleSpeed)
                                 * sin(input.wave.y * _SparkleScale * 0.14h - input.wave.z * _SparkleSpeed * 0.6h);
                half sparkle = pow(saturate(sparkleBand), 8.0h) * _SparkleStrength;

                half3 rgb = tex.rgb * tint.rgb + sparkle.xxx;
                half alpha = tex.a * input.color.a * lerp(_ShallowColor.a, _DeepColor.a, depth);
                return half4(rgb, alpha) * input.color;
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/2D/Sprite-Unlit-Default"
}
