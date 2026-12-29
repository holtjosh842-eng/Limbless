// Every character. The corners of the mesh hold the colour (as a square root), and how much of the player's own colour goes there (alpha).
// The first texture number is how furry it is, the second how much it glows. Bare parts, like eyes, are shiny.
Shader "VR Game/Fur"
{
    Properties { _BaseColor ("Player's colour", Color) = (1,1,1,1) _Strokes ("Fur strokes", 2D) = "grey" {} _Size ("Strokes per metre", Float) = 5 _Rim ("Bright outline", Range(0,1)) = 0 _Blood ("Soaked in blood", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _Strokes_ST;
            float _Size;
            half _Rim;
            half _Blood;
            float4 _Cut0, _Cut1, _Cut2, _Cut3; // where the wounds are, and how far the blood has spread
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            TEXTURE2D(_Strokes); SAMPLER(sampler_Strokes);
            struct Input { float4 at : POSITION; float3 normal : NORMAL; float2 kind : TEXCOORD0; float4 rest : TEXCOORD1; half4 colour : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Middle { float4 at : SV_POSITION; half3 colour : COLOR; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float3 flat : TEXCOORD2; half3 side : TEXCOORD3; half4 kind : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            Middle vert(Input i)
            {
                Middle o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(i.at.xyz);
                o.at = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(i.normal);
                float4x4 m = GetObjectToWorldMatrix(); // so stretched arms don't get stretched fur
                o.flat = i.at.xyz * float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22)) * _Size;
                o.side = abs(i.normal);
                // Bending arms carry where each point was when straight
                if (i.rest.w > 0.5) { o.flat = i.rest.xyz * _Size; o.side = abs(normalize(float3(i.rest.x, 0, i.rest.z))); }
                o.colour = i.colour.rgb * i.colour.rgb * lerp(half3(1, 1, 1), _BaseColor.rgb, i.colour.a);
                float near = 0;
                if (_Cut0.w + _Cut1.w + _Cut2.w + _Cut3.w > 0)
                {
                    near = saturate(1.15 - distance(o.world, _Cut0.xyz) / max(_Cut0.w, 1e-3));
                    near = max(near, saturate(1.15 - distance(o.world, _Cut1.xyz) / max(_Cut1.w, 1e-3)));
                    near = max(near, saturate(1.15 - distance(o.world, _Cut2.xyz) / max(_Cut2.w, 1e-3)));
                    near = max(near, saturate(1.15 - distance(o.world, _Cut3.xyz) / max(_Cut3.w, 1e-3)));
                }
                o.kind = half4(i.kind, ComputeFogFactor(o.at.z), near);
                return o;
            }
            half4 frag(Middle i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 w = i.side * i.side; w *= w; w /= w.x + w.y + w.z + 1e-4h;
                half fur = SAMPLE_TEXTURE2D(_Strokes, sampler_Strokes, i.flat.zy).r * w.x + SAMPLE_TEXTURE2D(_Strokes, sampler_Strokes, i.flat.xz).r * w.y + SAMPLE_TEXTURE2D(_Strokes, sampler_Strokes, i.flat.xy).r * w.z;
                half patch = sin(i.flat.x * 3.3 + sin(i.flat.y * 2.4) * 1.8) * sin(i.flat.y * 3.0 + sin(i.flat.z * 2.9) * 1.6) * 0.5h + 0.5h; // wet patches that spread
                half soaked = smoothstep(0.0h, 0.42h, _Blood * 1.1h + i.kind.w * 1.5h - patch * (1.0h - 0.4h * i.kind.w) + (fur - 0.5h) * 1.3h) * step(0.004h, _Blood + i.kind.w) * (1.0h - i.kind.y);
                i.colour = lerp(i.colour, lerp(half3(0.022h, 0.0008h, 0.001h), half3(0.17h, 0.006h, 0.005h), fur), soaked);
                i.kind.x *= 1.0h - soaked * 0.22h;
                half3 c = i.colour * lerp(1.0h, 0.35h + fur * 1.3h, i.kind.x);
                half3 n = normalize(i.normal), see = GetWorldSpaceNormalizeViewDir(i.world);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half lit = saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                half3 light = sun.color * lit + SampleSH(n);
                half3 shown = c * light;
                shown += (1.0h - i.kind.x) * (pow(saturate(dot(n, normalize(sun.direction + see))), 60.0h) * 0.6h + pow(1.0h - saturate(dot(n, see)), 4.0h) * 0.12h) * (1.0h - i.kind.y);
                shown += i.kind.x * pow(1.0h - saturate(dot(n, see)), 3.0h) * 0.35h * i.colour * light; // soft light in the edge of the fur
                half edge = 1.0h - saturate(dot(n, see)); // a thin bright line round players, so they stand out from the walls
                shown += smoothstep(0.8h, 0.97h, edge) * saturate(0.6h + n.y * 0.5h) * _Rim * light;
                shown = lerp(shown, i.colour * 2.6h, i.kind.y);
                return half4(MixFog(shown, i.kind.z), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            float3 _LightDirection;
            struct Input { float4 at : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(Input i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.at.xyz), TransformObjectToWorldNormal(i.normal), _LightDirection)));
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Input { float4 at : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Middle { float4 at : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            Middle vert(Input i)
            {
                Middle o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = TransformObjectToHClip(i.at.xyz);
                return o;
            }
            half4 frag(Middle i) : SV_Target { return i.at.z; }
            ENDHLSL
        }
    }
}
