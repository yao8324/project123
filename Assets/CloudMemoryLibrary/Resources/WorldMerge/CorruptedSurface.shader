Shader "CloudMemory/WorldMerge/CorruptedSurface"
{
    Properties
    {
        _BaseColor ("Base", Color) = (0.13, 0.10, 0.17, 1)
        _BaseColor2 ("Base shadow", Color) = (0.055, 0.04, 0.08, 1)
        _VeinColor ("Vein glow", Color) = (0.72, 0.10, 0.26, 1)
        _Corruption ("Corruption", Range(0,1)) = 0.85
        _Emission ("Emission", Range(0,3)) = 0.9
        _GoldVein ("Gold vein mix", Range(0,1)) = 0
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
            float4 _BaseColor, _BaseColor2, _VeinColor;
            float _Corruption, _Emission, _GoldVein;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 wpos:TEXCOORD0; float3 n:TEXCOORD1; float3 col:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            float hash31(float3 p) { p = frac(p * 0.1031); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
            float noise3(float3 p)
            {
                float3 a = floor(p), s = frac(p); s = s * s * (3 - 2 * s);
                float n000 = hash31(a);
                float n100 = hash31(a + float3(1, 0, 0));
                float n010 = hash31(a + float3(0, 1, 0));
                float n110 = hash31(a + float3(1, 1, 0));
                float n001 = hash31(a + float3(0, 0, 1));
                float n101 = hash31(a + float3(1, 0, 1));
                float n011 = hash31(a + float3(0, 1, 1));
                float n111 = hash31(a + float3(1, 1, 1));
                float x00 = lerp(n000, n100, s.x), x10 = lerp(n010, n110, s.x);
                float x01 = lerp(n001, n101, s.x), x11 = lerp(n011, n111, s.x);
                return lerp(lerp(x00, x10, s.y), lerp(x01, x11, s.y), s.z);
            }
            float fbm3(float3 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 3; k++) { v += a * noise3(p); p = p * 2.07 + float3(11.3, 5.7, 8.1); a *= 0.5; }
                return v;
            }

            V vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.wpos = TransformObjectToWorld(a.pos.xyz);
                o.pos = TransformWorldToHClip(o.wpos);
                o.n = TransformObjectToWorldNormal(a.normal);
                o.col = a.color.rgb;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.n);
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float up = saturate(n.y * 0.5 + 0.5);
                float3 base = lerp(_BaseColor2.rgb, _BaseColor.rgb, up * 0.85 + 0.15 * saturate(i.col.r));
                // Dusty ash light from above, dark purple bounce from below.
                float top = saturate(n.y * 0.6 + 0.4);
                base *= 0.55 + 0.75 * top;
                base += float3(0.10, 0.07, 0.16) * pow(1.0 - saturate(dot(n, V)), 2.0) * 0.45;

                // Glowing corruption veins crawling over the surfaces (thin ridge lines, not blobs).
                float3 p = i.wpos * 0.5;
                float f = fbm3(p);
                float f2 = fbm3(p * 2.35 + float3(7.1, 3.3, 5.7));
                float line1 = 1.0 - saturate(abs(f - 0.48) * 15.0);
                float line2 = 1.0 - saturate(abs(f2 - 0.5) * 22.0);
                float region = smoothstep(0.32, 0.68, f2);
                float veins = (smoothstep(0.30, 0.9, line1) * 0.85 + smoothstep(0.45, 0.95, line2) * 0.45) * (0.30 + 0.70 * region);
                veins *= _Corruption;
                float pulse = 0.72 + 0.28 * sin(_Time.y * 1.4 + i.wpos.z * 0.6 + i.wpos.y * 0.4);
                float3 veinCol = lerp(_VeinColor.rgb, float3(1.0, 0.68, 0.26), _GoldVein);
                float3 emission = veinCol * veins * _Emission * pulse;
                // Ash-grey soot gradient near the floor.
                float soot = saturate(1.0 - i.wpos.y * 0.22);
                base = lerp(base, float3(0.075, 0.062, 0.085), soot * 0.45);

                float3 col = base + emission;
                // Slightly brighter rim toward the light for readability.
                col += float3(0.09, 0.075, 0.12) * pow(1.0 - saturate(dot(n, V)), 3.0);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
