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

// The fire in the room of a house: place and strength. One light, so every phone can have it.
float4 _HearthLight;

half3 HearthShine(half3 normal, float3 positionWS)
{
    float3 way = _HearthLight.xyz - positionWS;
    float far = dot(way, way);
    half near = saturate(1 - far / 42.0);
    half facing = saturate(dot(normal, way) / sqrt(far + 0.01) * 0.75 + 0.25); // light also comes back from the clay walls
    return half3(1.0, 0.56, 0.25) * (_HearthLight.w * near * near * facing / (0.5 + far * 0.35));
}

// Light from the whole sky, given by the game: three colours are cheaper than Unity's own sum, and the same for single and repeated objects.
half4 _SkyAbove, _SkyAround, _SkyBelow;

half3 SkyLight(half3 n)
{
    return lerp(_SkyAround.rgb, n.y > 0 ? _SkyAbove.rgb : _SkyBelow.rgb, abs(n.y));
}

// Simple light for rough, natural things. "wrap" lets light creep around, as in leaves and fur.
half3 NatureLight(half3 albedo, half3 normal, float3 positionWS, half wrap, half occlusion)
{
    Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS), positionWS, half4(1, 1, 1, 1));
    half lit = saturate((dot(normal, sun.direction) + wrap) / (1 + wrap)) * sun.shadowAttenuation;
    return albedo * (sun.color * lit + SkyLight(normal) * occlusion + HearthShine(normal, positionWS));
}
#endif
