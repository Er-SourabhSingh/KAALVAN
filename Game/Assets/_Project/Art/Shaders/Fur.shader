// The tigress. _Layer 0 is the painted skin; the same shader with _Layer above 0 draws one thin layer of hair.
// UV2 and UV3 hold the hair direction (tangent space) and its length in metres.
Shader "Kaalvan/Fur"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Colour", 2D) = "white" {}
        [NoScaleOffset] [Normal] _NormalMap ("Normals", 2D) = "bump" {}
        [NoScaleOffset] _FurMap ("Hair: strands red, amount green", 2D) = "black" {}
        [Toggle(_HAIR)] _Hair ("Is a hair layer", Float) = 0
        _Layer ("Layer, 0 to 1", Range(0, 1)) = 0
        _Shine ("Shine", Range(0, 1)) = 0.12
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull [_Cull]

        HLSLINCLUDE
        #pragma target 3.5
        #pragma shader_feature_local _HAIR
        #include "Common.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
        TEXTURE2D(_FurMap); SAMPLER(sampler_FurMap);
        CBUFFER_START(UnityPerMaterial)
            float _Layer;
            half _Shine, _Hair, _Cull;
        CBUFFER_END
        struct Input
        {
            float4 position : POSITION; half3 normal : NORMAL; half4 tangent : TANGENT;
            float2 uv : TEXCOORD0; float2 hairAcross : TEXCOORD1; float2 hairUp : TEXCOORD2;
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
                #if _HAIR
                float3 side = cross(o.normal, o.tangent.xyz) * o.tangent.w;
                float3 hair = v.hairAcross.x * o.tangent.xyz + v.hairAcross.y * side + v.hairUp.x * o.normal;
                o.world += hair * (v.hairUp.y * pow(_Layer, 1.1));
                #endif
                o.position = TransformWorldToHClip(o.world);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Between i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                #if _HAIR
                half2 fur = SAMPLE_TEXTURE2D(_FurMap, sampler_FurMap, i.uv).rg;
                half cut = 0.26 + 0.55 * _Layer;
                clip(min(fur.r - cut, fur.g - 0.06));
                albedo *= 0.75 + 0.55 * _Layer;
                #endif
                half3 t = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.uv));
                half3 n = normalize(i.normal) * (front ? 1 : -1);
                half3 side = cross(n, i.tangent.xyz) * i.tangent.w;
                n = normalize(t.x * i.tangent.xyz + t.y * side + t.z * n);
                half3 colour = NatureLight(albedo, n, i.world, 0.25, 1);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 eye = normalize(GetWorldSpaceViewDir(i.world));
                half shine = pow(saturate(dot(n, normalize(sun.direction + eye))), 24) * _Shine;
                half rim = pow(1 - saturate(dot(n, eye)), 4) * 0.10;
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
            float4 Vert(Input v) : SV_POSITION
            {
                #if _HAIR
                return float4(2, 2, 2, 1); // the skin already throws the shadow
                #else
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.position.xyz), TransformObjectToWorldNormal(v.normal), _LightDirection)));
                #endif
            }
            half4 Frag() : SV_Target { return 0; }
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
            float4 Vert(Input v) : SV_POSITION
            {
                #if _HAIR
                return float4(2, 2, 2, 1);
                #else
                return TransformObjectToHClip(v.position.xyz);
                #endif
            }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
