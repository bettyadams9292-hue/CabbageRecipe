// A British sky: haze at the horizon the colour of the fog, drifting cloud that closes over (_Cover), a sun behind it.
Shader "HardGraft/Sky"
{
    Properties { _Exposure("Exposure", Range(0, 2)) = 1 }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half _Exposure, _Cover, _Gloom, _Heavy; half4 _Top, _Low, _Glow; float4 _SunAt; float _Drift;
            struct V { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct F { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            F vert(V i) { F o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o; }
            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            float Cloud(float2 p) { float s = 0, a = 0.5; for (int k = 0; k < 5; k++) { s += a * Noise(p); p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 7.3; a *= 0.5; } return s; }
            half4 frag(F i) : SV_Target
            {
                float3 d = normalize(i.d); float up = saturate(d.y), sun = saturate(dot(d, _SunAt.xyz));
                half3 c = lerp(_Low.rgb, _Top.rgb, pow(up, 0.55)); c += _Glow.rgb * (pow(sun, 8) * 0.18 + smoothstep(0.9994, 0.9998, sun) * 3) * (1 - _Gloom);
                float2 q = d.xz / (up + 0.16) * 1.35 + _Drift * float2(1, 0.35);
                float n = Cloud(q), edge = lerp(0.74, 0.18, _Cover), thick = smoothstep(edge, edge + lerp(0.22, 0.34, _Cover), n);
                // Lit from the sun's side, grey underneath where it's thick.
                float lit = saturate((n - Cloud(q + _SunAt.xz * 0.16)) * 2.4 + 0.62);
                half3 cl = lerp(half3(0.60, 0.64, 0.69), half3(1.0, 0.985, 0.96), lit) * lerp(1, lerp(0.80, 0.50, saturate(n * 1.5 - 0.35)) * lerp(1, 0.80, _Heavy), _Gloom); cl += _Glow.rgb * pow(sun, 6) * 0.15 * (1 - thick);
                c = lerp(c, cl, thick * smoothstep(0.0, 0.16, d.y) * 0.96);
                c = lerp(_Low.rgb, c, smoothstep(-0.02, 0.10, d.y));
                return half4(c * _Exposure, 1);
            }
            ENDHLSL
        }
    }
}
