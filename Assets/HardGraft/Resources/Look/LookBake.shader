// Bakes the two colour tricks the web game did in its fragment shader (render/human/HumanBuilder.ts) into textures,
// so the exported people can use the ordinary glTF material:
//   pass 0, dyed(): the garment texture gives only light and shade, luminance over its mean (clamped 0..1.8), stored
//            divided by 1.8; the material's colour (the dye, times 1.8) supplies the hue.
//   pass 1, irisColour(): saturated texels (the iris) take the wanted eye colour, keeping their light and shade.
// Values are linear in and out (the render target is sRGB, so the GPU encodes them and decodes them when sampled).
Shader "Hidden/HardGraft/LookBake"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Mean ("Mean luminance", Float) = 0.5
        _IrisCol ("Iris colour (linear)", Vector) = (0.04, 0.02, 0.01, 1)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float _Mean;
        float4 _IrisCol;

        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert(appdata_img v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord;
            return o;
        }
        float Lum(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }
        ENDCG

        Pass // 0: dye
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv);
                float k = clamp(Lum(t.rgb) / max(_Mean, 0.02), 0.0, 1.8) / 1.8;
                return float4(k, k, k, t.a);
            }
            ENDCG
        }

        Pass // 1: iris
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv);
                float3 c = t.rgb;
                float mx = max(c.r, max(c.g, c.b));
                float mn = min(c.r, min(c.g, c.b));
                float sat = mx > 0.001 ? (mx - mn) / mx : 0.0;
                float iris = smoothstep(0.35, 0.6, sat);
                float3 col = lerp(c, _IrisCol.rgb * clamp(Lum(c) * 4.0, 0.2, 1.6), iris);
                return float4(col, t.a);
            }
            ENDCG
        }
    }
}
