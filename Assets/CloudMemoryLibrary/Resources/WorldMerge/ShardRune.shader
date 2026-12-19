Shader "CloudMemory/WorldMerge/ShardRune"
{
    Properties
    {
        _Color ("Rune color", Color) = (0.7, 0.92, 1, 1)
        _Alpha ("Alpha", Range(0, 1)) = 0.9
        _Highlight ("Highlight", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Alpha, _Highlight;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = TransformObjectToHClip(a.pos.xyz); o.uv = a.uv; return o;
            }

            half4 frag(V i) : SV_Target
            {
                float2 p = i.uv - 0.5;
                float r = length(p) * 2.0;
                float ang = atan2(p.y, p.x);
                float t = _Time.y;
                float a = 0;
                // Outer rune ring with rotating dashes.
                float ring = 1.0 - smoothstep(0.0, 0.035, abs(r - 0.74));
                float dash = step(0.35, frac((ang + t * 0.35) * 3.8197));
                a += ring * dash * 0.85;
                // Inner broken ring.
                float ring2 = 1.0 - smoothstep(0.0, 0.025, abs(r - 0.52));
                a += ring2 * step(0.0, sin(ang * 6.0 - t * 0.9)) * 0.55;
                // Radial ticks between rings.
                float seg = frac(ang * 1.90986 + t * 0.12);
                float tick = (1.0 - smoothstep(0.0, 0.06, abs(seg - 0.5))) * step(0.56, r) * step(r, 0.71);
                a += tick * 0.7;
                // Soft central glow.
                a += exp(-r * r * 9.0) * 0.38;
                a *= _Alpha * (0.75 + 0.25 * sin(t * 2.6)) * (1.0 + _Highlight * 0.8);
                float3 col = _Color.rgb * (1.0 + _Highlight * 0.5);
                return half4(col, saturate(a));
            }
            ENDHLSL
        }
    }
}
