// Cars, parked and moving, drawn in instanced batches (CarRenderer.cs). One material per model; each car's paint, lamps
// and number plate come with its instance. Mask texture (VehicleBake.cs): r = paint, g = the paint's own shading, b = gloss.
Shader "HardGraft/Vehicle"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        _MaskMap("Paint, shade, gloss", 2D) = "black" {}
        _Glyphs("Plate characters", 2D) = "black" {}
        _Head("Head lamp (x outward, y, z, radius)", Vector) = (0.6, 0.7, 2, 0.17)
        _Tail("Tail lamp", Vector) = (0.6, 0.8, -2, 0.16)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
        TEXTURE2D(_Glyphs); SAMPLER(sampler_Glyphs);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _Head, _Tail;
        CBUFFER_END
        UNITY_INSTANCING_BUFFER_START(PerCar)
            UNITY_DEFINE_INSTANCED_PROP(float4, _Paint)   // rgb, a = how far to repaint
            UNITY_DEFINE_INSTANCED_PROP(float4, _Lamps)   // head, tail/brake, indicator left, right
            UNITY_DEFINE_INSTANCED_PROP(float4, _Plate)   // seven characters, base 40: 2, 2, 3; w = dirt
        UNITY_INSTANCING_BUFFER_END(PerCar)
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float2 plate : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float3 positionOS : TEXCOORD3; float2 plate : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.positionOS = i.positionOS.xyz;
                o.uv = i.uv;
                o.plate = i.plate;
                return o;
            }

            // Character n (0 first) of a plate, packed base 40 as 2 + 2 + 3.
            float Character(float4 p, int n)
            {
                float v = n < 2 ? p.x : n < 4 ? p.y : p.z;
                int back = n < 2 ? 1 - n : n < 4 ? 3 - n : 6 - n;
                v = floor(v / (back == 0 ? 1.0 : back == 1 ? 40.0 : 1600.0) + 0.001);
                return v - 40.0 * floor(v / 40.0);
            }

            half3 PlateColour(float2 uv, bool rear, float4 packed)
            {
                half3 back = rear ? half3(0.92, 0.66, 0.02) : half3(0.86, 0.86, 0.84);
                // The standard layout on a 520 x 111 mm plate: 50 mm characters 79 mm tall, 11 mm apart, 33 mm after four.
                float mm = uv.x * 520.0 - 43.0, y = (uv.y * 111.0 - 16.0) / 79.0;
                if (mm > 233.0 && mm < 266.0) return back;
                if (mm > 233.0) mm -= 22.0;
                float n = floor(mm / 61.0), within = (mm - n * 61.0) / 50.0;
                if (n < 0 || n > 6 || within > 1 || y < 0 || y > 1) return back;
                float c = Character(packed, (int)n);
                float2 cell = float2(fmod(c, 8.0), floor(c / 8.0));
                float2 at = (cell + float2(0.1 + within * 0.8, 0.1 + y * 0.8)) / float2(8.0, 5.0);
                half ink = SAMPLE_TEXTURE2D_LOD(_Glyphs, sampler_Glyphs, at, 0).r;
                float w = max(fwidth(y) * 0.6, 0.04);
                return lerp(back, half3(0.02, 0.02, 0.02), smoothstep(0.5 - w, 0.5 + w, ink));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 paint = UNITY_ACCESS_INSTANCED_PROP(PerCar, _Paint), lamps = UNITY_ACCESS_INSTANCED_PROP(PerCar, _Lamps), plate = UNITY_ACCESS_INSTANCED_PROP(PerCar, _Plate);
                half3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv).rgb;
                SurfaceData s = (SurfaceData)0;
                s.albedo = lerp(tex, paint.rgb * mask.g * 1.2, mask.r * paint.a);
                s.smoothness = mask.b;
                s.metallic = mask.r * 0.15;
                s.occlusion = 1; s.alpha = 1;
                // Road dirt, up from the sills.
                half dirt = saturate(plate.w * (1.1 - i.positionOS.y * 1.3));
                s.albedo = lerp(s.albedo, half3(0.10, 0.085, 0.065), dirt * 0.7);
                s.smoothness *= 1 - dirt * 0.7;
                if (i.plate.x > 0.5)
                {
                    bool rear = i.plate.x > 2.5;
                    s.albedo = PlateColour(float2(i.plate.x - (rear ? 3 : 1), i.plate.y), rear, plate);
                    s.smoothness = 0.5; s.metallic = 0;
                }
                else
                {
                    // Lamps: whatever of the bodywork is inside a small sphere at the head or tail lamp.
                    bool front = i.positionOS.z > 0;
                    float4 at = front ? _Head : _Tail;
                    float3 d = float3(abs(i.positionOS.x) - at.x, i.positionOS.y - at.y, i.positionOS.z - at.z);
                    half lit = 1 - smoothstep(0.55, 1.0, length(d * float3(1, 1.25, 0.6)) / at.w);
                    half outer = saturate(d.x / at.w * 3 + 0.4);
                    half blink = (i.positionOS.x < 0 ? lamps.z : lamps.w) * outer;
                    half bright = saturate(dot(tex, half3(0.4, 0.4, 0.4)) + 0.25);
                    half3 glow = front ? half3(1.0, 0.94, 0.82) * lamps.x * bright : half3(1.0, 0.03, 0.02) * lamps.y;
                    s.emission = lit * (glow * (1 - saturate(blink)) + half3(1.0, 0.36, 0.02) * blink * 3);
                }

                InputData d2 = (InputData)0;
                d2.positionWS = i.positionWS;
                d2.positionCS = i.positionCS;
                d2.normalWS = SafeNormalize(i.normalWS);
                d2.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d2.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d2.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d2.bakedGI = SampleSH(d2.normalWS);
                d2.shadowMask = half4(1, 1, 1, 1);
                d2.preExposureMultiplier = GetPreExposureMultiplier();
                half4 c = UniversalFragmentPBR(d2, s);
                c.rgb = ClampExposed(d2.preExposureMultiplier * BlendDistanceFog(c.rgb, i.positionCS));
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 p = TransformObjectToWorld(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.positionOS.xyz); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(PackNormalWSToTexture(SafeNormalize(i.normalWS)), 0); }
            ENDHLSL
        }
    }
}
