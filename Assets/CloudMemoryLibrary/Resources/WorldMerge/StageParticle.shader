Shader "CloudMemory/WorldMerge/StageParticle"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Softness ("Softness", Range(0.1, 4)) = 1.2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Softness;
            CBUFFER_END
            struct A { float4 pos:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = TransformObjectToHClip(a.pos.xyz); o.color = a.color; o.uv = a.uv; return o;
            }
            half4 frag(V i) : SV_Target
            {
                float2 p = i.uv - 0.5;
                float d = length(p) * 2.0;
                float disc = pow(saturate(1.0 - d), _Softness * 2.0);
                half4 c = i.color * _Tint;
                return half4(c.rgb * disc, saturate(c.a * disc));
            }
            ENDHLSL
        }
    }
}
