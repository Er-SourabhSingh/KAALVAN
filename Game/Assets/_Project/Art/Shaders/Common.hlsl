#ifndef KAALVAN_COMMON
#define KAALVAN_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Haze colour changes towards the sun, so the far side of the gorge glows a little.
half3 HazeColour(float3 toPoint)
{
    half towardsSun = saturate(dot(normalize(toPoint), _MainLightPosition.xyz));
    return lerp(unity_FogColor.rgb, unity_FogColor.rgb * half3(1.25, 1.10, 0.86), towardsSun * towardsSun * towardsSun);
}

half3 AddHaze(half3 colour, float3 positionWS)
{
    float3 way = positionWS - _WorldSpaceCameraPos;
    float amount = 1 - exp2(-length(way) * unity_FogParams.y);
    return lerp(colour, HazeColour(way), amount);
}

// Simple light for rough, natural things. "wrap" lets light creep around, as in leaves and fur.
half3 NatureLight(half3 albedo, half3 normal, float3 positionWS, half wrap, half occlusion)
{
    Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS), positionWS, half4(1, 1, 1, 1));
    half lit = saturate((dot(normal, sun.direction) + wrap) / (1 + wrap)) * sun.shadowAttenuation;
    return albedo * (sun.color * lit + SampleSH(normal) * occlusion);
}
#endif
