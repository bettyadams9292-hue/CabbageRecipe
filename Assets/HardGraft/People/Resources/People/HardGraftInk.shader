// Lays a drawing onto skin: the body is drawn flat, where its skin lies on the texture, and each point looks up the
// drawing by where it is on the body. So a tattoo keeps its shape round an arm, whatever the texture does there.
Shader "Hidden/HardGraft/Ink"
{
    Properties { _MainTex ("Drawing", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _Tint, _O, _U, _N, _Size; float _Soft; // _O.w: 1 round a limb, 0 flat on; _Size: across, along, radius, strength
            struct v2f { float4 pos : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; };
            v2f vert(appdata_base v)
            {
                v2f o; float2 uv = v.texcoord.xy * 2 - 1;
                #if UNITY_UV_STARTS_AT_TOP
                uv.y = -uv.y;
                #endif
                o.pos = float4(uv, 0.5, 1); o.p = v.vertex.xyz; o.n = v.normal; return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 U = normalize(_U.xyz), N = normalize(_N.xyz - U * dot(_N.xyz, U)), R = cross(N, U), d = i.p - _O.xyz;
                float along = dot(d, U), x = dot(d, R), z = dot(d, N), face = 1, across;
                if (_O.w > 0.5) across = atan2(x, z) * _Size.z; else { across = x; face = smoothstep(0.1, 0.35, dot(normalize(i.n), N)); }
                float2 at = float2(across / _Size.x, along / _Size.y) + 0.5;
                if (_O.w > 0.5) clip(0.1 - length(float2(x, z)));
                clip(min(min(at.x, at.y), min(1 - at.x, 1 - at.y)) + 0.0005);
                float4 c = tex2Dlod(_MainTex, float4(at, 0, _Soft)); c.rgb = _Tint.rgb; c.a *= face * _Size.w; return c;
            }
            ENDHLSL
        }
    }
}
