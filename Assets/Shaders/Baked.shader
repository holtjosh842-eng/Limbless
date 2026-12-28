// The map. Light is worked out once when the map is built and stored in the corners of the shapes, so it costs almost nothing on Quest.
Shader "VR Game/Baked"
{
    Properties { _Detail ("Detail", 2D) = "grey" {} _Strength ("Detail strength", Range(0,1)) = 0.6 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Detail); SAMPLER(sampler_Detail);
            CBUFFER_START(UnityPerMaterial)
                float4 _Detail_ST;
                half _Strength;
            CBUFFER_END
            struct Input { float4 at : POSITION; float2 uv : TEXCOORD0; half4 colour : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Middle { float4 at : SV_POSITION; float2 uv : TEXCOORD0; half3 colour : COLOR; float3 world : TEXCOORD1; half fog : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Middle vert(Input i)
            {
                Middle o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(i.at.xyz);
                o.at = TransformWorldToHClip(o.world);
                o.uv = i.uv * _Detail_ST.xy;
                o.colour = i.colour.rgb;
                o.fog = ComputeFogFactor(o.at.z);
                return o;
            }
            half4 frag(Middle i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 c = i.colour * i.colour; // stored as a square root, for smoother darks
                c *= lerp(1.0h, SAMPLE_TEXTURE2D(_Detail, sampler_Detail, i.uv).r * 2.0h, _Strength);
                // Only moving things cast live shadows
                c *= lerp(0.5h, 1.0h, MainLightRealtimeShadow(TransformWorldToShadowCoord(i.world)));
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
