// An eye: the iris set back behind a clear front that bends what you see of it, shaded by the lids, wet, and lit from across.
// Takes what UMA's own eye takes (UMA3EyeInput.hlsl, MIT), so every eye colour and pattern goes on working.
Shader "HardGraft/Eye"
{
    Properties
    {
        [MainTexture] _BaseMap("White of the eye", 2D) = "white" {}
        [NoScaleOffset] _BaseMap1("Iris", 2D) = "black" {}
        [Normal][NoScaleOffset] _BumpMap("Surface", 2D) = "bump" {}
        _BumpScale("Surface strength", Range(0,2)) = 1
        _OverlayCount("Overlay Count", Float) = 1
        _Tint0_0("White", Color) = (1,1,1,1)
        _Add0_0("White, added", Color) = (0,0,0,0)
        [MainColor] _Tint1_0("Iris", Color) = (1,1,1,1)
        _Add1_0("Iris, added", Color) = (0,0,0,0)
        _UV_Offset1("Where the iris lies", Vector) = (0,0,1,1)
        _IrisInnerColor("Round the pupil", Color) = (1,1,1,0)
        _IrisRingColor("Ring", Color) = (1,1,1,0)
        _IrisLimbalColor("Edge", Color) = (0.02,0.015,0.01,0.75)
        _IrisPattern("Pattern", Float) = 2
        _IrisSeed("Seed", Range(0,10)) = 0
        _IrisFibreInfluence("Follow the fibres", Range(0,1)) = 0.35
        _IrisBlendPosition("Inner reach", Range(0,1)) = 0.42
        _IrisBlendSoftness("Inner softness", Range(0,1)) = 0.4
        _IrisStreaks("Streaks", Range(0,3)) = 0.9
        _IrisRingPosition("Ring position", Range(0,1)) = 0.25
        _IrisRingWidth("Ring width", Range(0,0.5)) = 0.1
        _IrisRingIrregularity("Ring irregularity", Range(0,1)) = 0.6
        _IrisLimbalWidth("Edge width", Range(0,0.6)) = 0.16
        _IrisLimbalSoftness("Edge softness", Range(0,1)) = 0.8
        _IrisRadii("Pupil radius, iris radius, middle", Vector) = (0.0469,0.1672,0.5,0.5)
        _SpecColor("Specular", Color) = (0.2,0.2,0.2,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.88
        _EyeDebug("View", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #define _NORMALMAP 1
            #include "Assets/UMA/SRP/Shaders/Eyes/UMA3EyeInput.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale()); o.uv = i.uv; return o;
            }
            struct Ball { half3 white, iris, flat, front, v; half in_, lids, wet; float2 from; float3x3 turn; };
            // D * G * F for a wet front: water, so 2% of it straight on.
            half Shine(half3 n, half3 v, half3 l, half rough, half f0) { half3 h = SafeNormalize(l + v); half a = rough * rough, a2 = a * a, d = saturate(dot(n, h)); half q = d * d * (a2 - 1) + 1, lh = saturate(dot(l, h)); return a2 / max(q * q * max(0.1, lh * lh) * (rough * 4 + 2), 1e-5) * (f0 + (1 - f0) * pow(1 - lh, 5)) * saturate(dot(n, l)); }
            half3 Lit(Ball b, Light l)
            {
                half3 all = l.color * l.distanceAttenuation, light = all * l.shadowAttenuation; half round = dot(b.flat, l.direction);
                // The white lets light on into it, and reddens where it runs out.
                half3 white = b.white * saturate((round + half3(0.35, 0.22, 0.18)) / half3(1.35, 1.22, 1.18));
                // The front gathers light from one side and throws it on the far side of the iris.
                half3 lt = mul((half3x3)b.turn, l.direction); half across = saturate(0.5 - dot(b.from, lt.xy) * 0.9); half3 iris = b.iris * saturate(round * 0.85 + 0.15) * (0.55 + 1.5 * across * across);
                half3 o = lerp(white, iris, b.in_) * b.lids;
                half spec = lerp(Shine(b.flat, b.v, l.direction, 0.24, 0.028) * 0.6, Shine(b.front, b.v, l.direction, 0.20, 0.028), saturate(b.in_ * 1.5));
                // The brow keeps the sun off an eye, but never the whole bright side of the street: there is always a light in it.
                return o * light + min(spec, 24) * smoothstep(0.12, 0.6, b.lids) * all * lerp(0.35, 1, l.shadowAttenuation);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                // Which way the picture runs is read off the eye itself: the tangents UMA hands on can come out mirrored.
                half3 N = normalize(i.normalWS), V = GetWorldSpaceNormalizeViewDir(i.positionWS); float3 dx = ddx(i.positionWS), dy = ddy(i.positionWS); float2 ux = ddx(i.uv), uy = ddy(i.uv); float det = ux.x * uy.y - ux.y * uy.x, side = det < 0 ? -1 : 1;
                float3 along = (dx * uy.y - dy * ux.y) * side, high = (dy * ux.x - dx * uy.x) * side; half3 T = SafeNormalize(along - N * dot(N, along)), B = SafeNormalize(high - N * dot(N, high));
                Ball b; b.v = V; b.turn = float3x3(T, B, N); half3 v = mul((half3x3)b.turn, V);
                float2 size = _IrisRadii.y * max(_UV_Offset1.zw, 0.0001), mid = _UV_Offset1.xy + _IrisRadii.zw * _UV_Offset1.zw, p = (i.uv - mid) / size; float r = length(p);
                // Bent at the front and then across to an iris set a third of its own width back.
                float deep = 0.42 * saturate(1 - r * r * 0.85); float2 bent = -v.xy / max(v.z, 0.45) * 0.72 * deep; EyeSurface s = SampleEye(i.uv + bent * size), plain = SampleEye(i.uv);
                half in_ = 1 - smoothstep(0.90, 1.06, r); b.in_ = in_; b.from = p;
                half3 white = lerp(plain.albedo, s.albedo, 0) * half3(0.72, 0.69, 0.665); float2 q = p;
                half corner = smoothstep(1.3, 2.3, abs(q.x)); white *= lerp(1, half3(0.86, 0.60, 0.55), corner * (q.x > 0 ? 1 : 0.7));                     // red at the corners, more by the nose
                white *= lerp(half3(0.62, 0.60, 0.60), 1, smoothstep(0.98, 1.22, r));                                                             // a soft edge to the iris
                half3 iris = s.albedo * lerp(1, 0.30, smoothstep(0.78, 1.0, r)) * 1.25; b.white = white; b.iris = iris;
                // Shaded by the lids: most from the top one, which also casts its lashes.
                b.lids = lerp(1, 0.26, smoothstep(0.05, 0.98, q.y)) * lerp(1, 0.62, smoothstep(0.62, 1.10, -q.y)) * lerp(1, 0.5, smoothstep(1.5, 2.6, abs(q.x)));
                b.flat = normalize(mul(half3(s.normalTS.xy * 0.35, 1), (half3x3)b.turn)); half bulge = 1 - smoothstep(0.95, 1.25, r); b.front = normalize(mul(half3(p * 0.62 * bulge + plain.normalTS.xy * 0.05, 1), (half3x3)b.turn)); b.wet = 1;

                half ao = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                ao = lerp(1, GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS)).indirectAmbientOcclusion, 0.5);
                #endif
                half3 o = lerp(white, iris, in_) * SampleSH(b.flat) * b.lids * ao;
                half3 m = reflect(-V, b.front); half f = 0.028 + 0.972 * pow(1 - saturate(dot(b.front, V)), 5) * 0.5;
                o += GlossyEnvironmentReflection(m, i.positionWS, lerp(0.28, 0.06, bulge), 1, GetNormalizedScreenSpaceUV(i.positionCS)) * f * smoothstep(0.2, 0.75, b.lids) * ao;
                o += Lit(b, GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1, 1, 1, 1)));
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0; inputData.positionWS = i.positionWS; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                #if USE_CLUSTER_LIGHT_LOOP
                for (uint lightIndex = 0u; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); ++lightIndex) { CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK o += Lit(b, GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1))); }
                #endif
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    o += Lit(b, GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1)));
                LIGHT_LOOP_END
                #endif
                return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(o, i.positionCS)), 1);
            }
            ENDHLSL
        }
        UsePass "UMA/URP/Eye Iris/SHADOWCASTER"
        UsePass "UMA/URP/Eye Iris/DEPTHONLY"
        UsePass "UMA/URP/Eye Iris/DEPTHNORMALS"
    }
}
