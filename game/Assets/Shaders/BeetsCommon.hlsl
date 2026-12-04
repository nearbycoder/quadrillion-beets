#ifndef BEETS_COMMON
#define BEETS_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_BeetNoise); SAMPLER(sampler_BeetNoise);
float4 _BeetWind;      // xy dir, z strength
float _BeetCave;       // 0 outside, 1 in the cave

float3 Srgb(float3 c) { return SRGBToLinear(c); }

float WindAt(float3 p)
{
    float g = SAMPLE_TEXTURE2D_LOD(_BeetNoise, sampler_BeetNoise, p.xz * 0.018 - _Time.y * 0.035, 0).r;
    return (g - 0.35) * 1.5 + sin(_Time.y * 2.1 + p.x * 0.9 + p.z * 0.7) * 0.18;
}

// Soft wrapped key light + sky/ground ambient + clustered point lights.
half3 BeetLight(float3 posWS, float4 posCS, half3 n, half3 alb, half ao, half trans, half spec, half3 V)
{
    float4 sc = TransformWorldToShadowCoord(posWS);
    Light L = GetMainLight(sc, posWS, half4(1, 1, 1, 1));
    half nl = dot(n, L.direction);
    half sh = L.shadowAttenuation;
    half k = smoothstep(-0.12h, 0.62h, nl) * sh;
    half3 amb = SampleSH(n);
    half3 c = alb * (amb * ao + L.color * k * lerp(0.75h, 1.0h, ao));
    // light glowing through leaves
    half back = saturate(dot(-V, L.direction)) * 0.6h + 0.4h;
    c += alb * L.color * trans * back * sh * saturate(0.35h - nl * 0.5h + 0.25h) * half3(1.1h, 1.1h, 0.5h);
    if (spec > 0.01h)
    {
        half3 h = normalize(L.direction + V);
        half s = pow(saturate(dot(n, h)), 8.0h + spec * 90.0h);
        c += L.color * s * spec * sh * 1.3h * lerp(half3(1, 1, 1), alb * 2, 0.5h);
        half f = pow(1 - saturate(dot(n, V)), 4);
        c += f * spec * amb * 0.8h * ao;
    }
#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = posWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(posCS);
    uint lc = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(lc)
        Light a = GetAdditionalLight(lightIndex, posWS, half4(1, 1, 1, 1));
        c += alb * a.color * min(a.distanceAttenuation, 0.17) * (saturate(dot(n, a.direction)) * 0.75h + 0.25h) * ao;
    LIGHT_LOOP_END
#endif
    return c;
}
// Painted sky for shiny things to reflect: cheaper than a probe and it matches the art.
half3 EnvSky(half3 r)
{
    half3 sky = lerp(half3(0.80h, 0.92h, 1.0h), half3(0.20h, 0.48h, 0.92h), saturate(r.y * 1.3h));
    half3 gnd = lerp(half3(0.34h, 0.33h, 0.20h), half3(0.14h, 0.12h, 0.09h), saturate(-r.y * 1.4h));
    half3 c = lerp(gnd, sky, smoothstep(-0.10h, 0.06h, r.y));
    half3 cave = lerp(half3(0.10h, 0.06h, 0.14h), half3(0.42h, 0.30h, 0.55h), smoothstep(-0.3h, 0.7h, r.y));
    return lerp(c, cave, _BeetCave);
}
half3 Shine(half3 c, half3 n, half3 V, half3 alb, half spec, half metal, half ao)
{
    half3 r = reflect(-V, n);
    half3 e = EnvSky(r);
    half f = pow(1 - saturate(dot(n, V)), 4);
    half3 m = c * 0.55h + e * alb * (1.15h + f) * ao;
    half3 d = c + e * (spec * spec * 0.16h + f * spec * 0.5h) * ao;
    return lerp(d, m, metal);
}
float3 _LightDirection;
float4 ShadowPos(float3 posWS, float3 n)
{
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(posWS, n, _LightDirection)));
}
#endif
