// Blood, flesh and bone. The corners of the mesh hold the colour (as a square root). Fresh blood is dark and wet and mirrors the
// lights above; it dries to a dull brown. Everything with the same shape is drawn in one go.
Shader "VR Game/Gore"
{
    Properties { _Strokes ("Fine lines", 2D) = "grey" {} _Dry ("Colour when dry", Color) = (0.36, 0.17, 0.11, 1) _Wet ("Wet", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Strokes); SAMPLER(sampler_Strokes);
            CBUFFER_START(UnityPerMaterial)
                float4 _Strokes_ST;
                half4 _Dry;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Each)
                UNITY_DEFINE_INSTANCED_PROP(float, _Wet)
            UNITY_INSTANCING_BUFFER_END(Each)
            struct Input { float4 at : POSITION; float3 normal : NORMAL; half4 colour : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Middle { float4 at : SV_POSITION; half3 colour : COLOR; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2; half2 kind : TEXCOORD3; half bumps : TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            Middle vert(Input i)
            {
                Middle o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(i.at.xyz);
                o.at = TransformWorldToHClip(o.world);
                float3x3 m = (float3x3)GetObjectToWorldMatrix(); // very flat shapes need their slopes worked out from the size
                float3 s = float3(dot(m._m00_m10_m20, m._m00_m10_m20), dot(m._m01_m11_m21, m._m01_m11_m21), dot(m._m02_m12_m22, m._m02_m12_m22));
                bool flat_ = s.y < s.x * 0.4; // stains
                float3 n = normalize(mul(m, flat_ ? i.normal / sqrt(s) : i.normal / s));
                o.normal = n;
                o.bumps = flat_ ? 0.05 : 0.3;
                o.uv = flat_ ? (abs(n.y) > 0.6 ? o.world.xz : float2(o.world.x + o.world.z, o.world.y)) * 2.1 : i.at.xy * 0.55 + i.at.z * float2(0.31, 0.23);
                o.colour = i.colour.rgb * i.colour.rgb;
                o.kind = half2(UNITY_ACCESS_INSTANCED_PROP(Each, _Wet), ComputeFogFactor(o.at.z));
                return o;
            }
            half4 frag(Middle i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half wet = i.kind.x;
                half a = SAMPLE_TEXTURE2D(_Strokes, sampler_Strokes, i.uv).r, b = SAMPLE_TEXTURE2D(_Strokes, sampler_Strokes, i.uv.yx * 0.37 + 0.2).r;
                half3 n = normalize(i.normal + half3(a - 0.5h, 0, b - 0.5h) * i.bumps), see = GetWorldSpaceNormalizeViewDir(i.world);
                half3 c = i.colour * (0.72h + 0.56h * b);
                c = lerp(c * 0.55h + _Dry.rgb * dot(c, half3(0.45h, 0.45h, 0.1h)) * (0.7h + 0.6h * a), c, saturate(wet * 1.3h));
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 sky = SampleSH(half3(0, 1, 0)), light = sun.color * saturate(dot(n, sun.direction)) * sun.shadowAttenuation + SampleSH(n);
                half3 r = reflect(-see, n);
                half rim = pow(1.0h - saturate(dot(n, see)), 4.0h);
                half3 shine = sun.color * (pow(saturate(dot(n, normalize(sun.direction + see))), 110.0h) * 0.9h * sun.shadowAttenuation);
                shine += sky * (pow(saturate(r.y), 26.0h) * 0.16h + rim * 0.4h); // lamps and ceiling, mirrored
                half3 shown = c * light + shine * wet * wet;
                return half4(MixFog(shown, i.kind.y), 1);
            }
            ENDHLSL
        }
    }
}
