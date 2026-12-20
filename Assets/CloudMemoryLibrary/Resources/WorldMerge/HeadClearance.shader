Shader "CloudMemory/WorldMerge/HeadClearance"
{
    Properties { _Opacity ("Opacity", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Overlay+95" }
        Pass
        {
            Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Opacity;
            CBUFFER_END
            struct Input { float4 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position : SV_POSITION; float2 offset : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Input v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.offset = v.position.xy * 2;
                o.position = float4(o.offset, .5, 1);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float edge = smoothstep(.35, .97, length(i.offset));
                float rim = edge * (1 - _Opacity);
                return half4(half3(.004,.008,.009) + half3(.26,.142,.046) * rim,
                    saturate(_Opacity * (1 + rim)));
            }
            ENDHLSL
        }
    }
}
