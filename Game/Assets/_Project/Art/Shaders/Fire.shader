// A small flame: yellow in the middle, red and thin at the edge. It adds light to what is behind it.
Shader "Kaalvan/Fire"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+1" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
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
                // A drop: round below, pointed above, and never still.
                float2 p = i.uv;
                p.x += sin(p.y * 4 + _Time.y * 9) * 0.12 * (p.y + 1);
                p.x *= 1.5 + saturate(p.y) * 2.2;
                half body = saturate(1 - dot(p, p)) * i.colour.a;
                half3 colour = lerp(half3(1.1, 0.16, 0.02), half3(2.6, 1.5, 0.45), smoothstep(0.15, 0.7, body));
                half strength = smoothstep(0, 0.45, body);
                return half4(colour * strength, strength * 0.35);
            }
            ENDHLSL
        }
    }
}
