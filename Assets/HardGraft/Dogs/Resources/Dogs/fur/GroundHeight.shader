// The height of the ground from straight above, for DogGround: how high each bit of it's drawn, against _Base, and nothing for what faces sideways.
Shader "HardGraft/GroundHeight"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Base;
            struct V { float4 pos : SV_POSITION; float y : TEXCOORD0; float up : TEXCOORD1; };
            V vert(appdata_base v)
            {
                V o; o.pos = UnityObjectToClipPos(v.vertex); o.y = mul(unity_ObjectToWorld, v.vertex).y - _Base; o.up = UnityObjectToWorldNormal(v.normal).y; return o;
            }
            float frag(V i) : SV_Target { clip(i.up - 0.6); return i.y; }
            ENDHLSL
        }
    }
}
