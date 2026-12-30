// Four kinds of ground mixed by vertex colour: leaf litter, dry grass, soil, mossy rock.
// What is missing to 1 is forest seen from far away.
Shader "Kaalvan/Ground"
{
    Properties
    {
        [NoScaleOffset] _Litter ("Leaf litter", 2D) = "white" {}
        [NoScaleOffset] _Grass ("Dry grass", 2D) = "white" {}
        [NoScaleOffset] _Soil ("Soil", 2D) = "white" {}
        [NoScaleOffset] _Rock ("Mossy rock", 2D) = "white" {}
        [NoScaleOffset] [Normal] _LitterBumps ("Leaf litter normals", 2D) = "bump" {}
        [NoScaleOffset] [Normal] _SoilBumps ("Soil normals", 2D) = "bump" {}
        [NoScaleOffset] [Normal] _RockBumps ("Rock normals", 2D) = "bump" {}
        _Size ("Picture size: litter, grass, soil, rock (m)", Vector) = (2.2, 2.0, 2.0, 3.0)
        _Canopy ("Far forest", Color) = (0.085, 0.115, 0.055, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+50" }

        HLSLINCLUDE
        #pragma target 3.5
        #include "Common.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _Size;
            half4 _Canopy;
        CBUFFER_END
        struct Input { float4 position : POSITION; half3 normal : NORMAL; half4 cover : COLOR; };
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ KAALVAN_GROUND_BUMPS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            SAMPLER(sampler_Litter);
            TEXTURE2D(_Litter); TEXTURE2D(_Grass); TEXTURE2D(_Soil); TEXTURE2D(_Rock);
            TEXTURE2D(_LitterBumps); TEXTURE2D(_SoilBumps); TEXTURE2D(_RockBumps);

            struct Between { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 cover : TEXCOORD2; };

            Between Vert(Input v)
            {
                Between o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.cover = v.cover;
                return o;
            }

            #define TAKE(map, uv) SAMPLE_TEXTURE2D(map, sampler_Litter, uv)

            half4 Frag(Between i) : SV_Target
            {
                half3 n = normalize(i.normal);
                float2 p = i.world.xz;
                // Steep ground would stretch a picture laid from above, so the height joins in.
                float2 q = abs(n.x) > abs(n.z) ? float2(i.world.z, i.world.y) : float2(i.world.x, i.world.y);
                float2 rockUv = (n.y > 0.72 ? p : q) / _Size.w;
                half4 w = i.cover;
                float far = distance(i.world, _WorldSpaceCameraPos);

                half3 litter = TAKE(_Litter, p / _Size.x).rgb, grass = TAKE(_Grass, p / _Size.y).rgb;
                half3 soil = TAKE(_Soil, p / _Size.z).rgb, rock = TAKE(_Rock, rockUv).rgb;
                // A second, larger copy hides the repeating pattern.
                half3 wide = TAKE(_Litter, p.yx / (_Size.x * 5.3)).rgb;
                half patch = saturate(dot(wide, 1.2));
                litter *= 0.72 + 0.5 * patch;
                grass *= 0.80 + 0.35 * patch;
                // Beyond the drawn blades the ground must carry their colour, or dry slopes look like sand.
                grass *= lerp(half3(0.60, 0.63, 0.40), half3(0.43, 0.48, 0.235), smoothstep(6, 40, far));

                // Height of each material, taken from its brightness, makes the borders ragged instead of blurred.
                half4 high = half4(dot(litter, 0.33), dot(grass, 0.33), dot(soil, 0.33), dot(rock, 0.33)) * 0.6 + 0.2;
                half4 mix = w * w * (high + w) + 1e-4;
                half total = saturate(dot(w, 1));
                mix /= dot(mix, 1);
                half3 near = litter * mix.x + grass * mix.y + soil * mix.z + rock * mix.w;

                half crowns = TAKE(_Rock, p / 31).g * 0.9 + TAKE(_Litter, p / 13).g * 0.9;
                half3 forest = _Canopy.rgb * (0.45 + crowns);
                half cloak = max(1 - total, (w.x + w.y * 0.45) * smoothstep(150, 235, far));
                half3 albedo = lerp(near, forest, cloak);

                #if KAALVAN_GROUND_BUMPS
                half fade = saturate(1.4 - far / 28);
                if (fade > 0)
                {
                    half2 b = UnpackNormal(TAKE(_LitterBumps, p / _Size.x)).xy * (mix.x + mix.y * 0.6)
                            + UnpackNormal(TAKE(_SoilBumps, p / _Size.z)).xy * mix.z
                            + UnpackNormal(TAKE(_RockBumps, rockUv)).xy * mix.w;
                    n = normalize(n + half3(b.x, 0, b.y) * fade);
                }
                #endif
                return half4(AddHaze(NatureLight(albedo, n, i.world, 0.1, 0.9), i.world), 1);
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
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.position.xyz), TransformObjectToWorldNormal(v.normal), _LightDirection)));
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
            float4 Vert(Input v) : SV_POSITION { return TransformObjectToHClip(v.position.xyz); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
