// Pale afternoon sky with thin, slow cloud. The horizon uses the haze colour, so land and sky meet softly.
Shader "Kaalvan/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.25, 0.42, 0.66, 1)
        _Middle ("Middle", Color) = (0.55, 0.68, 0.80, 1)
        [NoScaleOffset] _Noise ("Any noisy picture", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Middle;
            CBUFFER_END
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            struct Between { float4 position : SV_POSITION; float3 way : TEXCOORD0; };
            Between Vert(float4 position : POSITION)
            {
                Between o;
                o.position = TransformObjectToHClip(position.xyz);
                o.way = position.xyz;
                return o;
            }
            half4 Frag(Between i) : SV_Target
            {
                float3 d = normalize(i.way);
                half up = saturate(d.y);
                half3 c = lerp(_Middle.rgb, _Top.rgb, smoothstep(0.1, 0.8, up));
                float2 uv = d.xz / (d.y + 0.25) * 0.09 + _Time.x * 0.01;
                half cloud = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, uv, 4).g * 0.6 + SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, uv * 2.7, 3).g * 0.4;
                c = lerp(c, half3(0.92, 0.91, 0.88), smoothstep(0.24, 0.55, cloud) * 0.45 * smoothstep(0.05, 0.3, up));
                half s = saturate(dot(d, _MainLightPosition.xyz));
                c += _MainLightColor.rgb * (pow(s, 900) * 2 + pow(s, 24) * 0.12);
                return half4(lerp(HazeColour(d), c, smoothstep(0.0, 0.22, up)), 1);
            }
            ENDHLSL
        }
    }
}
