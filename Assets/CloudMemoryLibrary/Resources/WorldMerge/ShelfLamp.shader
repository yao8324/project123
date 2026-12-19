Shader "CloudMemory/WorldMerge/ShelfLamp"
{
    Properties
    {
        _Purify ("Purify 0 corrupt - 1 restored", Range(0, 1)) = 0
        _CorruptColor ("Corrupt glow", Color) = (1.0, 0.14, 0.2, 1)
        _WarmColor ("Warm glow", Color) = (1.0, 0.82, 0.5, 1)
        _Intensity ("Intensity", Range(0, 4)) = 1.4
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _CorruptColor, _WarmColor;
            float _Purify, _Intensity, _Seed;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 wpos:TEXCOORD0; float3 n:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.wpos = TransformObjectToWorld(a.pos.xyz);
                o.pos = TransformWorldToHClip(o.wpos);
                o.n = TransformObjectToWorldNormal(a.normal);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.n);
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float fres = pow(1.0 - saturate(dot(n, V)), 1.6);
                float pulse = 0.68 + 0.32 * sin(_Time.y * 3.2 + _Seed);
                float3 corrupt = _CorruptColor.rgb * (0.55 + 0.6 * pulse);
                float3 warm = _WarmColor.rgb * (0.95 + 0.12 * sin(_Time.y * 1.3 + _Seed));
                float3 col = lerp(corrupt, warm, _Purify) * _Intensity;
                col += lerp(float3(0, 0, 0), float3(1.0, 0.95, 0.84), _Purify) * 0.7;
                col += col * fres * 0.5;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
