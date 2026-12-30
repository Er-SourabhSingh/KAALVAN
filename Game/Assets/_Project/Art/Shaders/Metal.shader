// Worn steel and oiled wood: one colour, a faint grain, a sharp light from the sun and a dull mirror of the sky.
Shader "Kaalvan/Metal"
{
    Properties
    {
        [NoScaleOffset] _BaseMap ("Grain", 2D) = "gray" {}
        _Colour ("Colour", Color) = (0.1, 0.1, 0.1, 1)
        _Shine ("Shine", Range(0, 1)) = 0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #pragma target 3.5
        #include "Common.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _Colour;
            half _Shine;
        CBUFFER_END
        struct Input { float4 position : POSITION; half3 normal : NORMAL; float2 uv : TEXCOORD0; };
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            struct Between { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };
            Between Vert(Input v)
            {
                Between o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Between i) : SV_Target
            {
                half3 n = normalize(i.normal), eye = normalize(GetWorldSpaceViewDir(i.world));
                half grain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).g;
                half3 albedo = _Colour.rgb * (0.7 + grain * 0.6);
                half3 colour = NatureLight(albedo, n, i.world, 0.1, 1);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 middle = normalize(eye + sun.direction);
                colour += sun.color * sun.shadowAttenuation * pow(saturate(dot(n, middle)), 20 + 110 * _Shine) * _Shine * 0.5;
                half edge = pow(1 - saturate(dot(n, eye)), 4);
                colour += SampleSH(reflect(-eye, n)) * (0.05 + 0.5 * edge) * _Shine;
                return half4(AddHaze(colour, i.world), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float3 _LightDirection;
            float4 Vert(Input v) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.position.xyz), TransformObjectToWorldNormal(v.normal), _LightDirection))); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Input v) : SV_POSITION { return TransformObjectToHClip(v.position.xyz); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
