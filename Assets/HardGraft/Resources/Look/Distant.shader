// The town a long way off (TownHorizon.cs): coloured blocks with a hint of windows, in the same light and haze as the
// real thing. Each building or tree folds away once you're near enough for the real one to be standing there.
Shader "HardGraft/Distant"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float3 anchor : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; };

            float _HGAutumn;
            // Which 64 m squares have their real houses (r) and trees (g) up (TownHorizon.Stands); w is 0 when nobody says.
            TEXTURE2D(_HGStands); float4 _HGStandsAt;
            bool Folded(float3 anchor)
            {
                if (distance(anchor.xy, _WorldSpaceCameraPos.xz) >= anchor.z) return false;
                if (_HGStandsAt.w < 1 || abs(anchor.z - 392) < 0.5) return true;   // 392: the woods and field trees, which are always there nearer than that (TownHorizon.NearGreen)
                int2 c = (int2)floor((anchor.xy - _HGStandsAt.xy) * _HGStandsAt.z); if (any(c < 0) || any(c >= (int)_HGStandsAt.w)) return true;
                float2 there = LOAD_TEXTURE2D_LOD(_HGStands, c, 0).rg; return (anchor.z > 300 ? there.r : there.g) > 0.5;
            }
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                o.positionCS = Folded(i.anchor) ? float4(2, 2, 2, 1) : TransformWorldToHClip(TransformObjectToWorld(i.positionOS.xyz));
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color; o.uv = i.uv;
                // Trees turn with the ones near by (Look/Living.shader), each in its own week.
                float own = frac(sin(dot(floor(i.anchor.xy * 2), float2(12.9898, 78.233))) * 43758.5453); half tree = i.color.a < 0.01 && i.color.g > i.color.r * 1.25 && i.anchor.z < 300 && i.anchor.z > 1 ? 1 : 0, turned = saturate((_HGAutumn * 1.65 - own * 0.95) / 0.7) * tree;
                o.color.rgb = lerp(o.color.rgb, dot(o.color.rgb, half3(0.3, 0.6, 0.1)) * lerp(half3(1.7, 1.12, 0.26), half3(1.8, 0.84, 0.22), frac(own * 7.3)), turned * 0.85);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = SafeNormalize(i.normalWS), c = i.color.rgb;
                // Windows: one every 2.6 m along, 2.7 m up, fading out before they'd shimmer.
                float2 at = i.uv / float2(2.6, 2.7), w = fwidth(at), f = abs(frac(at) - float2(0.5, 0.55));
                half pane = (f.x < 0.19 && f.y < 0.25) ? 1 : 0; pane = lerp(pane, 0.19, saturate(max(w.x, w.y) * 2.5 - 0.4));
                c = lerp(c, half3(0.035, 0.04, 0.05), pane * i.color.a);
                Light sun = GetMainLight();
                half3 lit = c * (sun.color * saturate(dot(n, sun.direction)) + SampleSH(n));
                return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(lit, i.positionCS)), 1);
            }
            ENDHLSL
        }
    }
}
