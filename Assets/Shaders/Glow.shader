// Light you can see through: the daylight in the shaft, floating dust, and puffs from hands.
Shader "VR Game/Glow"
{
    Properties { _Color ("Colour", Color) = (1,1,1,1) _SoftEdges ("Fade when seen from the side", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _SoftEdges;
            CBUFFER_END
            struct Input { float4 at : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; half4 colour : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Middle { float4 at : SV_POSITION; float2 uv : TEXCOORD0; half4 colour : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Middle vert(Input i)
            {
                Middle o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = TransformObjectToHClip(i.at.xyz);
                o.uv = i.uv * 2 - 1;
                o.colour = i.colour * _Color;
                float3 world = TransformObjectToWorld(i.at.xyz);
                half facing = abs(dot(normalize(TransformObjectToWorldNormal(i.normal).xz + 1e-4), normalize((GetCameraPositionWS() - world).xz + 1e-4)));
                o.colour.a *= lerp(1.0h, facing * facing, _SoftEdges);
                return o;
            }
            half4 frag(Middle i) : SV_Target
            {
                half soft = saturate(1 - dot(i.uv, i.uv));
                return half4(i.colour.rgb, i.colour.a * soft * soft);
            }
            ENDHLSL
        }
    }
}
