// A clear mountain stream: the bed shows through, the surface carries the sky, falls are white.
Shader "Kaalvan/Water"
{
    Properties
    {
        [NoScaleOffset] [Normal] _Ripples ("Ripples", 2D) = "bump" {}
        [NoScaleOffset] _Foam ("Any noisy picture", 2D) = "gray" {}
        _Deep ("Depth colour", Color) = (0.055, 0.075, 0.055, 1)
        _Speed ("Flow", Float) = 0.55
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Common.hlsl"
            TEXTURE2D(_Ripples); SAMPLER(sampler_Ripples);
            TEXTURE2D(_Foam); SAMPLER(sampler_Foam);
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                float _Speed;
            CBUFFER_END
            struct Input { float4 position : POSITION; half3 normal : NORMAL; float2 uv : TEXCOORD0; half4 foam : COLOR; };
            struct Between { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2; half2 foam : TEXCOORD3; };
            Between Vert(Input v)
            {
                Between o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.foam = half2(v.foam.r, abs(v.uv.x) / 1.2);
                return o;
            }
            half4 Frag(Between i) : SV_Target
            {
                float run = _Time.y * _Speed * (1 + i.foam.x * 2);
                float2 a = i.uv * float2(0.9, 0.55) - float2(0.03, run * 0.5), b = i.uv * float2(1.9, 1.2) - float2(-0.06, run * 0.95);
                half2 wave = UnpackNormal(SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, a)).xy + UnpackNormal(SAMPLE_TEXTURE2D(_Ripples, sampler_Ripples, b)).xy;
                half3 n = normalize(normalize(i.normal) + half3(wave.x, 0, wave.y) * (0.42 + i.foam.x * 0.5));
                half3 eye = normalize(GetWorldSpaceViewDir(i.world));
                half mirror = 0.07 + 0.93 * pow(1 - saturate(dot(n, eye)), 3);
                half3 bounce = reflect(-eye, n);
                // Trees and slopes close the view near the horizon; only the upper part mirrors the sky.
                half3 sky = lerp(half3(0.10, 0.13, 0.08), half3(0.62, 0.74, 0.84), smoothstep(0.02, 0.45, bounce.y));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half glint = pow(saturate(dot(bounce, sun.direction)), 180) * sun.shadowAttenuation;
                half noise = SAMPLE_TEXTURE2D(_Foam, sampler_Foam, i.uv * float2(0.8, 0.42) - float2(0, run * 0.42)).g + SAMPLE_TEXTURE2D(_Foam, sampler_Foam, i.uv * float2(2.1, 1.1) - float2(0.1, run)).g;
                half streak = saturate(noise * 1.5 - 0.25);
                half white = saturate(i.foam.x * 1.25 - (1 - streak) * 0.85) * 0.92;
                half3 light = sun.color * sun.shadowAttenuation * 0.45 + SkyLight(half3(0, 1, 0));
                half3 colour = lerp(_Deep.rgb * light, sky, mirror) + sun.color * glint * 1.5;
                colour = lerp(colour, half3(0.72, 0.77, 0.78) * light * (0.35 + 0.5 * streak), white);
                half alpha = max(lerp(0.58, 0.96, mirror), white) * (1 - smoothstep(0.86, 1, i.foam.y));
                return half4(AddHaze(colour, i.world), saturate(alpha + glint));
            }
            ENDHLSL
        }
    }
}
