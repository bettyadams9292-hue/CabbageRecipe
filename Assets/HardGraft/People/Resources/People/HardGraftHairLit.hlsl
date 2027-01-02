#ifndef HARDGRAFT_HAIR_LIT
#define HARDGRAFT_HAIR_LIT
#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
struct Lock { half3 colour, n, t, v; half rough, open, depth; };
// Light comes off a strand in two lines, not a spot: one off the outside, the colour of the light and nearer the tip, one from
// inside it, the colour of the hair and nearer the root. Both are broken up strand by strand.
half Line(half3 t, half3 h, half tight) { half d = dot(t, h); return pow(sqrt(saturate(1 - d * d)), tight) * smoothstep(-1, 0, d); }
half3 Lit(Lock k, Light l)
{
    half3 to = l.direction, h = SafeNormalize(to + k.v); half round = dot(k.n, to), face = saturate((round + 0.35) / 1.35), fibre = sqrt(saturate(1 - pow(dot(k.t, to), 2)));
    half jag = (k.rough - 0.5) * 0.30;
    half one = Line(normalize(k.t + k.n * (-0.10 + jag)), h, 120), two = Line(normalize(k.t + k.n * (0.16 + jag)), h, 26);
    half3 o = k.colour * face * lerp(0.55, 1, fibre) * 0.9;
    o += (one * 0.06 + two * k.colour * 1.5) * _Sheen * saturate(round * 1.3 + 0.35) * lerp(0.35, 1, k.open);
    o += k.colour * pow(saturate(dot(-to, k.v)), 4) * _Glow * (1 - k.depth * 0.3);           // the sun coming through the edge of it
    return o * l.color * l.distanceAttenuation * l.shadowAttenuation;
}
half3 HairLit(HairOut i)
{
    half4 s = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half r = i.lock.r, which = i.lock.g, depth = i.lock.b;
    half3 c = lerp(_RootColor.rgb, _BaseColor.rgb, smoothstep(0.0, 0.12, r)); c = lerp(c, _Tip_Color.rgb, smoothstep(0.45, 1, r) * 0.9);
    half own = frac(which * 7.31) - 0.5, warm = frac(which * 3.77) - 0.5;
    c *= 1 + _Mixed * ((s.r - 0.5) * 1.5 + own * 0.45); c *= 1 + _Mixed * warm * half3(0.16, 0, -0.16);
    half open = saturate(s.g * 0.55 + depth * 0.55); half shade = lerp(0.30, 1, open) * lerp(0.55, 1, smoothstep(0, 0.10, r));
    half wet = _HGWet * 0.8; c *= lerp(1, 0.55, wet);

    Lock k; k.v = GetWorldSpaceNormalizeViewDir(i.positionWS); half3 n = normalize(i.normalWS), t = normalize(i.along);
    // Which way across the card the picture runs, whichever way round it was put on.
    float3 dx = ddx(i.positionWS), dy = ddy(i.positionWS); float2 ux = ddx(i.uv), uy = ddy(i.uv); float det = ux.x * uy.y - ux.y * uy.x; half3 side = abs(det) > 1e-14 ? SafeNormalize((dx * uy.y - dy * ux.y) * (det < 0 ? -1 : 1)) : cross(n, t);
    k.n = normalize(n + side * (s.b - 0.5) * 0.9); k.t = normalize(t - k.n * dot(k.n, t) * 0.5); k.colour = saturate(c) * lerp(0.6, 1, shade); k.rough = lerp(s.r, 0.5, 0.2); k.open = shade; k.depth = depth;

    half ao = 1, aoAll = 1;
    #if defined(_SCREEN_SPACE_OCCLUSION)
    AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS)); ao = lerp(1, f.indirectAmbientOcclusion, 0.6); aoAll = lerp(1, f.directAmbientOcclusion, 0.5);
    #endif
    half3 sky = SampleSH(k.n); half3 o = k.colour * sky * shade * ao;
    o += (half3(0.025, 0.025, 0.025) + k.colour * 0.35) * SampleSH(reflect(-k.v, k.n)) * shade * ao * _Sheen * (0.35 + wet) * lerp(0.5, 1.4, k.rough);
    // Where the light's asked about is brought a little out of the hair, or every card shades the one it lies on.
    float3 at = i.positionWS + k.n * 0.006; Light sun = GetMainLight(TransformWorldToShadowCoord(at), at, half4(1, 1, 1, 1)); sun.shadowAttenuation = lerp(0.12, 1, sun.shadowAttenuation);
    half3 lit = Lit(k, sun) * lerp(0.45, 1, shade);
    #if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0; inputData.positionWS = i.positionWS; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
    #if USE_CLUSTER_LIGHT_LOOP
    for (uint lightIndex = 0u; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); ++lightIndex) { CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK lit += Lit(k, GetAdditionalLight(lightIndex, at, half4(1, 1, 1, 1))) * lerp(0.45, 1, shade); }
    #endif
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        lit += Lit(k, GetAdditionalLight(lightIndex, at, half4(1, 1, 1, 1))) * lerp(0.45, 1, shade);
    LIGHT_LOOP_END
    #endif
    o += lit * aoAll;
    return ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(o, i.positionCS));
}
#endif
