// Leaves, bark, grass and rocks. Vertex colour red says how much the wind moves a point.
Shader "Kaalvan/Nature"
{
    Properties
    {
        _BaseMap ("Colour", 2D) = "white" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        [Toggle(_BUMPS)] _Bumps ("Use normal map", Float) = 0
        [NoScaleOffset] _NormalMap ("Normal map", 2D) = "bump" {}
        [Toggle(_CLIP)] _Clip ("Cut out leaves", Float) = 0
        _Cutoff ("Cut at", Range(0, 1)) = 0.4
        _Wind ("Wind, metres", Float) = 0
        _Wrap ("Light creeps around", Range(0, 1)) = 0.2
        _Through ("Light through leaves", Range(0, 1)) = 0
        _Vary ("Colour variety", Range(0, 1)) = 0.2
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #pragma target 3.5
        #pragma multi_compile_instancing
        #pragma shader_feature_local _CLIP
        #include "Common.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Tint;
            half _Cutoff, _Wrap, _Through, _Vary, _Bumps, _Clip, _Cull;
            float _Wind;
        CBUFFER_END

        struct Input
        {
            float4 position : POSITION;
            half3 normal : NORMAL;
            half4 tangent : TANGENT;
            float2 uv : TEXCOORD0;
            half4 colour : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float3 Sway(float3 p, half amount)
        {
            float3 root = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
            float gust = 0.55 + 0.45 * sin(_Time.y * 0.45 + dot(root.xz, float2(0.05, 0.03)));
            float slow = sin(_Time.y * 1.5 + root.x * 0.7 + root.z);
            float quick = sin(_Time.y * 5.3 + p.x * 2.1 + p.z * 1.7 + p.y);
            return p + float3(slow + quick * 0.3, quick * 0.12, slow * 0.5 + quick * 0.2) * (_Wind * gust * amount);
        }

        half4 Picture(float2 uv)
        {
            half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
            #if _CLIP
            clip(c.a - _Cutoff);
            #endif
            return c;
        }

        float _LeavesOpen; // metres in front of the eye that are free of leaves; larger while he aims out of a tree
        void OpenNear(float3 world, float2 pixel)
        {
            #if _CLIP
            float grain = frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715))));
            clip((distance(world, _WorldSpaceCameraPos) - _LeavesOpen) * 2.5 + 1 - grain - 0.001);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _BUMPS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            struct Between
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 shade : TEXCOORD3; // rgb tint, a occlusion
                #if _BUMPS
                half4 tangent : TEXCOORD4;
                #endif
            };

            Between Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Between o;
                o.world = Sway(TransformObjectToWorld(v.position.xyz), v.colour.r);
                o.position = TransformWorldToHClip(o.world);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normal = TransformObjectToWorldNormal(v.normal);
                #if _BUMPS
                o.tangent = half4(TransformObjectToWorldDir(v.tangent.xyz), v.tangent.w * GetOddNegativeScale());
                #endif
                float3 root = float3(UNITY_MATRIX_M._m03, 0, UNITY_MATRIX_M._m23);
                float r = frac(sin(dot(root.xz, float2(12.9898, 78.233))) * 43758.5453);
                half3 vary = lerp(half3(0.78, 0.86, 0.80), half3(1.20, 1.12, 0.92), r);
                o.shade.rgb = _Tint.rgb * lerp(1, vary, _Vary);
                o.shade.a = lerp(0.55, 1, saturate(v.colour.g));
                return o;
            }

            half4 Frag(Between i, bool front : SV_IsFrontFace) : SV_Target
            {
                OpenNear(i.world, i.position.xy);
                half4 c = Picture(i.uv);
                half3 n = normalize(i.normal);
                #if _BUMPS
                half3 t = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv));
                half3 side = cross(n, i.tangent.xyz) * i.tangent.w;
                n = normalize(t.x * i.tangent.xyz + t.y * side + t.z * n);
                #endif
                half3 albedo = c.rgb * i.shade.rgb;
                half3 colour = NatureLight(albedo, n, i.world, _Wrap, i.shade.a);
                #if _CLIP
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 eye = normalize(GetWorldSpaceViewDir(i.world));
                half glow = pow(saturate(dot(-eye, sun.direction)), 3) * sun.shadowAttenuation;
                colour += albedo * half3(1.3, 1.35, 0.5) * sun.color * glow * _Through;
                #endif
                return half4(AddHaze(colour, i.world), 1);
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
            float3 _LightDirection;
            struct Between { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Between Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Between o;
                float3 p = Sway(TransformObjectToWorld(v.position.xyz), v.colour.r);
                o.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.normal), _LightDirection)));
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half4 Frag(Between i) : SV_Target { Picture(i.uv); return 0; }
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
            struct Between { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            Between Vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Between o;
                o.world = Sway(TransformObjectToWorld(v.position.xyz), v.colour.r);
                o.position = TransformWorldToHClip(o.world);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half4 Frag(Between i) : SV_Target { OpenNear(i.world, i.position.xy); Picture(i.uv); return i.position.z; }
            ENDHLSL
        }
    }
}
