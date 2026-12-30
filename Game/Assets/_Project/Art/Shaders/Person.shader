// People and their clothes. The alpha of the picture is shine, or the cut-out of hair when _CLIP is on.
Shader "Kaalvan/Person"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Colour", 2D) = "white" {}
        [NoScaleOffset] [Normal] _NormalMap ("Normals", 2D) = "bump" {}
        _Bright ("Brightness", Range(0.5, 2)) = 1.3
        [Toggle(_CLIP)] _Clip ("Is hair", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull [_Cull]

        HLSLINCLUDE
        #pragma target 3.5
        #pragma shader_feature_local _CLIP
        #include "Common.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
        CBUFFER_START(UnityPerMaterial)
            half _Clip, _Cull, _Bright;
        CBUFFER_END
        struct Input
        {
            float4 position : POSITION; half3 normal : NORMAL; half4 tangent : TANGENT;
            float2 uv : TEXCOORD0;
        };
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            struct Between
            {
                float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2; half4 tangent : TEXCOORD3;
            };

            Between Vert(Input v)
            {
                Between o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.tangent = half4(TransformObjectToWorldDir(v.tangent.xyz), v.tangent.w * GetOddNegativeScale());
                o.position = TransformWorldToHClip(o.world);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Between i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 picture = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = picture.rgb * _Bright;
                #if _CLIP
                clip(picture.a - 0.4);
                half gloss = 0.25;
                #else
                half gloss = picture.a;
                #endif
                half3 t = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv));
                half3 n = normalize(i.normal) * (front ? 1 : -1);
                half3 side = cross(n, i.tangent.xyz) * i.tangent.w;
                n = normalize(t.x * i.tangent.xyz + t.y * side + t.z * n);
                half3 colour = NatureLight(albedo, n, i.world, 0.12, 1);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 eye = normalize(GetWorldSpaceViewDir(i.world));
                half shine = pow(saturate(dot(n, normalize(sun.direction + eye))), exp2(2 + 6 * gloss)) * gloss * gloss * 1.4;
                half rim = pow(1 - saturate(dot(n, eye)), 4) * 0.06;
                colour += (shine * sun.shadowAttenuation + rim * saturate(sun.direction.y)) * sun.color * (0.3 + albedo);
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
                Between o;
                o.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.position.xyz), TransformObjectToWorldNormal(v.normal), _LightDirection)));
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Between i) : SV_Target
            {
                #if _CLIP
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.4);
                #endif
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
            struct Between { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Between Vert(Input v)
            {
                Between o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Between i) : SV_Target
            {
                #if _CLIP
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.4);
                #endif
                return i.position.z;
            }
            ENDHLSL
        }
    }
}
