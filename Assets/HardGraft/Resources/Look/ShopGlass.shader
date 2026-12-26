// Shop windows: clear, with the sky and the dark shape of the street opposite in them, more the flatter you look along them, and some dirt. What's behind is drawn by itself.
Shader "HardGraft/ShopGlass"
{
    Properties { _Noise("Even noise", 2D) = "grey" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Noise); TEXTURECUBE(_HGSky); float4 _HGSkyPower; float _HGWet, _HGRain;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            Varyings Vert(Attributes i) { Varyings o; UNITY_SETUP_INSTANCE_ID(i); o.at = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.at); o.n = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv; return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 V = GetWorldSpaceNormalizeViewDir(i.at), n = normalize(i.n); if (dot(n, V) < 0) n = -n; half2 wave = SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, i.at.xz * 0.23 + i.at.y * 0.31).rg - 0.5; n = normalize(n + float3(wave.x, wave.y * 0.6, wave.y) * 0.012);
                float3 R = reflect(-V, n); half nv = saturate(dot(n, V)), f = 0.045 + 0.955 * pow(1 - nv, 5); half3 sky = SAMPLE_TEXTURECUBE_LOD(_HGSky, sampler_LinearClamp, R, 0).rgb * _HGSkyPower.x;
                // Roofs and walls over the road, up to a storey or two above you.
                half roofs = 0.30 + 0.07 * step(0.5, frac((i.at.x + i.at.z + R.x * 14) * 0.13)); half3 seen = lerp(SampleSH(half3(0, 0.4, 0)) * half3(0.20, 0.15, 0.13), sky, smoothstep(roofs - 0.02, roofs + 0.02, R.y));
                half dirt = SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, i.uv * 0.7).g, low = 1 - smoothstep(0.0, 0.35, i.uv.y + (dirt - 0.5) * 0.3), film = 0.012 + 0.05 * low * dirt; Light sun = GetMainLight(); half3 day = SampleSH(n) + sun.color * saturate(dot(n, sun.direction)) * 0.5;
                half pre = GetPreExposureMultiplier(); half3 rgb = seen * (f * 1.25) + day * film * half3(0.6, 0.58, 0.52); half a = saturate(f * 0.9 + film + 0.06);
                return half4(ClampExposed(rgb * pre), a);
            }
            ENDHLSL
        }
    }
}
