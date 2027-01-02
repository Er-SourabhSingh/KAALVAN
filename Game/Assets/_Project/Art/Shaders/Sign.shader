// Signs on the ground (SPEC-30). Flat ones are laid over the ground and let it show through; solid ones are cut out.
Shader "Kaalvan/Sign"
{
    Properties
    {
        _BaseMap ("Atlas", 2D) = "white" {}
        [Toggle(_SOLID)] _Solid ("Solid", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _From ("Blend from", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _To ("Blend to", Float) = 10
        [Toggle] _Write ("Write depth", Float) = 0
        _Nearer ("Depth offset", Float) = -1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend [_From] [_To]
            ZWrite [_Write]
            Cull Off
            Offset [_Nearer], [_Nearer]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _SOLID
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Common.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Solid, _From, _To, _Write, _Nearer;
            CBUFFER_END
            struct Input { float4 position : POSITION; half3 normal : NORMAL; float2 uv : TEXCOORD0; half4 colour : COLOR; };
            struct Between { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2; half4 colour : COLOR; };
            Between Vert(Input v)
            {
                Between o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.colour = v.colour;
                return o;
            }
            half4 Frag(Between i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * i.colour;
                half3 n = normalize(i.normal);
                #if _SOLID
                clip(c.a - 0.45);
                c.a = 1;
                n = front ? n : -n;
                #endif
                return half4(AddHaze(NatureLight(c.rgb, n, i.world, 0.1, 0.9), i.world), c.a);
            }
            ENDHLSL
        }
    }
}
