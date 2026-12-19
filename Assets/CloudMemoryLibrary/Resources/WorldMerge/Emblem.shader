Shader "CloudMemory/WorldMerge/Emblem"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Range(0,3)) = 1
        _Pulse ("Pulse", Range(0,1)) = 0
        _Fade ("Fade", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Glow, _Pulse, _Fade;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 col:TEXCOORD0; float3 wpos:TEXCOORD1; float3 n:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.wpos = TransformObjectToWorld(a.pos.xyz); o.pos = TransformWorldToHClip(o.wpos);
                o.col = a.color.rgb; o.n = TransformObjectToWorldNormal(a.normal); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float rim = pow(1.0 - saturate(dot(normalize(i.n), V)), 2.2);
                float pulse = 1.0 + 0.16 * _Pulse * sin(_Time.y * 2.3);
                float3 col = i.col * _Tint.rgb * _Glow * pulse;
                col += float3(1.0, 0.82, 0.48) * rim * 0.9 * _Fade;
                col *= _Fade;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
