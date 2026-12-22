// Light a car throws: halos round its lamps and the pool of the headlamps on the road. Additive, instanced.
Shader "HardGraft/VehicleGlow"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One ZWrite Off Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            UNITY_INSTANCING_BUFFER_START(PerGlow)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Glow)    // rgb; a = 1 a pool on the road, 0 a halo
            UNITY_INSTANCING_BUFFER_END(PerGlow)
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 g = UNITY_ACCESS_INSTANCED_PROP(PerGlow, _Glow);
                float2 p = i.uv * 2 - 1;
                half a;
                if (g.a > 0.5)
                {
                    // Two dipped beams spreading over the road ahead, cut off short on the right (UK beams dip left).
                    float f = i.uv.y, spread = lerp(0.22, 0.95, f);
                    a = exp(-pow(p.x / spread, 2) * 3) * smoothstep(0, 0.10, f) * pow(1 - f, 1.6) * (1 - 0.35 * smoothstep(0, 0.6, p.x) * f);
                }
                else { a = saturate(1 - length(p)); a *= a * a; }
                a *= saturate(1 - distance(i.positionWS, _WorldSpaceCameraPos) / 140);
                return half4(g.rgb * a, 0);
            }
            ENDHLSL
        }
    }
}
