// Text that is hidden by things in front of it. Unity's own text shader draws through walls.
Shader "VR Game/Solid Text"
{
    Properties { _MainTex ("Font", 2D) = "white" {} _Color ("Colour", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
            CBUFFER_END
            struct Input { float4 at : POSITION; float2 uv : TEXCOORD0; half4 colour : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Middle { float4 at : SV_POSITION; float2 uv : TEXCOORD0; half4 colour : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Middle vert(Input i)
            {
                Middle o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.at = TransformObjectToHClip(i.at.xyz);
                o.uv = i.uv;
                o.colour = i.colour * _Color;
                return o;
            }
            half4 frag(Middle i) : SV_Target
            {
                return half4(i.colour.rgb, i.colour.a * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a);
            }
            ENDHLSL
        }
    }
}
