#ifndef HG_MIRROR
#define HG_MIRROR
// What's across the street, seen in a wet surface: a ray sent off it through the depth of this picture, and its colour looked up in the last one (Render/WetMirror.cs).
// Include after Lighting.hlsl.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
TEXTURE2D(_HGLast); SAMPLER(sampler_HGLast); float4x4 _HGLastFrom; float _HGLastOn;

float HGDeep(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
/// The colour that way, and how sure of it (a). rough: 0 a mirror, 1 dull. steps: how carefully to look.
half4 HGMirror(float3 at, float3 dir, half rough, float4 positionCS, int steps)
{
    float3 ahead = -UNITY_MATRIX_V[2].xyz; float facing = dot(dir, ahead); if (facing < 0.02) return 0;
    float jump = frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715)))), was = 0.05, grow = pow(70.0 / 0.35, 1.0 / steps), t = 0.35 * lerp(1, grow, jump); float2 uv = 0; bool hit = false;
    for (int k = 0; k < steps; k++)
    {
        float3 p = at + dir * t; float4 c = TransformWorldToHClip(p); uv = ComputeNormalizedDeviceCoordinates(p, UNITY_MATRIX_VP); if (any(uv != saturate(uv))) break;
        float gap = c.w - HGDeep(uv); if (gap > 0.02 && gap < 0.35 + (t - was) * facing * 1.6) { hit = true; break; } was = t; t *= grow;
    }
    if (!hit) return 0;
    float lo = was, hi = t; for (int q = 0; q < 5; q++) { float m = (lo + hi) * 0.5; float3 p = at + dir * m; float2 u = ComputeNormalizedDeviceCoordinates(p, UNITY_MATRIX_VP); if (TransformWorldToHClip(p).w > HGDeep(u)) { hi = m; uv = u; } else lo = m; }
    float3 there = at + dir * hi; if (abs(TransformWorldToHClip(there).w - HGDeep(uv)) > 0.6 + hi * 0.02) return 0;
    float4 l = mul(_HGLastFrom, float4(there, 1)); float2 v = l.xy / l.w * 0.5 + 0.5; float2 edge = min(v, 1 - v); half sure = saturate(edge.x * 12) * saturate(edge.y * 10) * saturate(facing * 8) * (1 - smoothstep(45, 70, hi)); if (l.w <= 0 || sure <= 0) return 0;
    return half4(SAMPLE_TEXTURE2D_LOD(_HGLast, sampler_HGLast, v, rough * 6.5 * saturate(0.35 + hi / 14)).rgb, sure);
}
/// Added to a lit surface: the street in place of the sky where the ray meets it. exposure: what the finished colour is multiplied by.
half3 HGStreetIn(SurfaceData s, InputData d, float4 positionCS, half much, half exposure)
{
    half rough = 1 - s.smoothness; float3 r = reflect(-d.viewDirectionWS, d.normalWS); r.y = max(r.y, 0.02); r = normalize(r); half4 m = HGMirror(d.positionWS + d.normalWS * 0.02, r, rough, positionCS, much > 0.5 ? 26 : 16); if (m.a <= 0 || AnyIsNaN(m.rgb)) return 0;
    BRDFData b; half alpha = 1; InitializeBRDFData(s.albedo, s.metallic, s.specular, s.smoothness, alpha, b); half f = Pow4(1 - saturate(dot(d.normalWS, d.viewDirectionWS)));
    half3 sky = GlossyEnvironmentReflection(r, b.perceptualRoughness, s.occlusion), street = min(m.rgb / max(exposure, 1e-4), 5) * 1.5 * s.occlusion;   /* a film of water shows lights better than the sums say */ return (street - sky) * EnvironmentBRDFSpecular(b, f) * m.a * saturate(much * 1.4);
}
#endif
