#ifndef HARDGRAFT_HAIR
#define HARDGRAFT_HAIR
// Hair drawn from hg_strands.png: R how light that strand is, G how deep it lies, B which way it's rounded, A hair or none.
// On every point of a card: red root to tip, green which lock, blue how deep in the head of hair, alpha how loose.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST, _BaseColor, _RootColor, _Tip_Color;
    float _Edge, _Sheen, _Glow, _Mixed;
CBUFFER_END
float _HGWet;

struct HairIn { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct HairOut { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float3 along : TEXCOORD3; float4 lock : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
HairOut HairVert(HairIn i)
{
    HairOut o = (HairOut)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.along = TransformObjectToWorldDir(i.tangentOS.xyz); o.uv = i.uv; o.lock = i.color; return o;
}
// From far off the strands run together and thin out in the small pictures: thickened back to what they cover.
float HairThere(float2 uv, float r)
{
    // No two strands start or stop together: a card cut off square is what makes hair look like tape.
    float4 s = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv); float own = frac(s.r * 5.3 + s.b * 2.1), a = s.a * smoothstep(0, 0.03, r - own * 0.06) * (1 - smoothstep(0.92, 1.0, r + own * 0.36)); float2 d = fwidth(uv) * 2048; float away = saturate(log2(max(max(d.x, d.y), 1)) * 0.25);
    return saturate(a * (1 + away * 0.9));
}
#endif
