Shader "CloudMemory/WorldMerge/MemoryShard"
{
    Properties
    {
        _Color ("Shard color", Color) = (0.72, 0.9, 1, 1)
        _RimColor ("Rim color", Color) = (0.86, 0.96, 1, 1)
        _Glow ("Glow", Range(0, 3)) = 1.1
        _Pulse ("Pulse", Range(0, 1)) = 0.35
        _Highlight ("Highlight", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _RimColor;
            float _Glow, _Pulse, _Highlight;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 wpos:TEXCOORD0; float3 n:TEXCOORD1; float3 lpos:TEXCOORD2; float4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.wpos = TransformObjectToWorld(a.pos.xyz);
                o.pos = TransformWorldToHClip(o.wpos);
                o.n = TransformObjectToWorldNormal(a.normal);
                o.lpos = a.pos.xyz;
                o.color = a.color;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.n);
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float fres = pow(1.0 - saturate(dot(n, V)), 2.4);
                float pulse = 0.82 + 0.18 * sin(_Time.y * 2.4 + _Pulse * 6.2832);
                // Faceted inner light: each crystal face catches the key/fill lights differently, tinted toward the rim.
                float3 tint = pow(saturate(_Color.rgb), float3(1.5, 1.5, 1.5));
                float key = saturate(dot(n, normalize(float3(0.45, 0.75, -0.55))));
                float fill = saturate(dot(n, normalize(float3(-0.65, -0.15, -0.45))));
                float3 col = tint * (0.2 + 0.62 * key + 0.26 * fill) * (0.62 + 0.55 * saturate(i.color.r * 0.6 + i.color.g * 0.5));
                col += tint * fres * _Glow * pulse * 0.55;
                col += _RimColor.rgb * pow(fres, 1.8) * _Highlight * 1.6;
                // Engraved rune bands glowing inside the crystal.
                float band = abs(sin(i.lpos.y * 42.0 + sin(i.lpos.x * 18.0 + i.lpos.z * 17.0) * 1.3));
                float lines = smoothstep(0.90, 0.985, band) * (0.55 + 0.45 * sin(i.lpos.y * 15.0 + _Time.y * 3.0));
                col += tint * saturate(lines) * 0.65 * _Glow * pulse;
                col += _Highlight * float3(1.0, 0.9, 0.62) * 0.25;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
