// A soft round cloud without a picture; the particle's colour gives strength and tint.
Shader "Kaalvan/Smoke"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 position : POSITION; half4 colour : COLOR; float2 uv : TEXCOORD0; };
            struct Between { float4 position : SV_POSITION; half4 colour : COLOR; float2 uv : TEXCOORD0; };
            Between Vert(Input v)
            {
                Between o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.colour = v.colour;
                o.uv = v.uv * 2 - 1;
                return o;
            }
            half4 Frag(Between i) : SV_Target
            {
                half soft = saturate(1 - dot(i.uv, i.uv));
                return half4(i.colour.rgb, i.colour.a * soft * soft);
            }
            ENDHLSL
        }
    }
}
