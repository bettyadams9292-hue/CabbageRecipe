// The windows of site machines and cabins, and lamp covers: you see in, the sky's in them, there's dust where the wiper doesn't reach. Points as in Machine.shader.
Shader "HardGraft/MachineGlass"
{
    Properties { _Noise("Even noise", 2D) = "grey" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-15" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Noise); TEXTURECUBE(_HGSky); float4 _HGSkyPower; float _HGWet, _HGRain;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 kind : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float3 n : TEXCOORD1; float3 own : TEXCOORD2; nointerpolation half kind : TEXCOORD3; };
            Varyings Vert(Attributes i) { Varyings o; UNITY_SETUP_INSTANCE_ID(i); o.at = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.at); o.n = TransformObjectToWorldNormal(i.normalOS); o.own = i.positionOS.xyz; o.kind = i.kind.a * 255; return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 V = GetWorldSpaceNormalizeViewDir(i.at), n = SafeNormalize(i.n); half cover = step(0.5, i.kind), nv = saturate(dot(n, V)), f = 0.045 + 0.60 * pow(1 - nv, 5); half3 sky = SAMPLE_TEXTURECUBE_LOD(_HGSky, sampler_LinearClamp, reflect(-V, n), 0.6).rgb * _HGSkyPower.x;
                float2 q = float2(i.own.x + i.own.z, i.own.y); half a = SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, q * 0.9).r, b = SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, q * float2(3.1, 0.35)).g, film = (0.05 + 0.10 * a + 0.08 * smoothstep(.6, .85, b)) * (1 - 0.5 * _HGWet) * lerp(1, 0.4, cover);
                Light sun = GetMainLight(); half3 day = SampleSH(n) + sun.color * saturate(dot(n, sun.direction)) * 0.6; half tint = lerp(0.20, 0.03, cover), glint = pow(saturate(dot(reflect(-V, n), sun.direction)), 900) * 9; half3 rgb = sky * (f * 1.3) + day * film * half3(.52, .44, .34) + sun.color * glint * 0.4; half pre = GetPreExposureMultiplier(); return half4(ClampExposed(rgb * pre), saturate(f * 0.9 + film + tint));
            }
            ENDHLSL
        }
    }
}
