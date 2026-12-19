Shader "CloudMemory/WorldMerge/CorruptedShelf"
{
    Properties
    {
        _Purify ("Purify 0 corrupt - 1 restored", Range(0, 1)) = 0
        _VeinColor ("Vein glow", Color) = (0.86, 0.1, 0.24, 1)
        _DarkTint ("Corrupt tint", Color) = (0.24, 0.2, 0.34, 1)
        _Glow ("Vein emission", Range(0, 3)) = 1.15
        _Highlight ("Highlight", Range(0, 1)) = 0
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
            float4 _VeinColor, _DarkTint;
            float _Purify, _Glow, _Highlight, _Seed;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 normal:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 wpos:TEXCOORD0; float3 n:TEXCOORD1; float4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };

            float hash31(float3 p) { p = frac(p * 0.1031); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
            float noise3(float3 p)
            {
                float3 a = floor(p), s = frac(p); s = s * s * (3 - 2 * s);
                float n000 = hash31(a), n100 = hash31(a + float3(1, 0, 0));
                float n010 = hash31(a + float3(0, 1, 0)), n110 = hash31(a + float3(1, 1, 0));
                float n001 = hash31(a + float3(0, 0, 1)), n101 = hash31(a + float3(1, 0, 1));
                float n011 = hash31(a + float3(0, 1, 1)), n111 = hash31(a + float3(1, 1, 1));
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
                o.color = a.color;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.n);
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
                float shade = 0.62 + 0.38 * saturate(dot(n, normalize(float3(0.25, 0.8, -0.5))));
                float3 trueCol = pow(saturate(i.color.rgb), 2.2);
                float grain = noise3(i.wpos * float3(37.0, 6.0, 37.0)) * 0.16 + noise3(i.wpos * 110.0) * 0.07;
                float3 restored = trueCol * shade * (0.94 + grain);
                float lum = dot(trueCol, float3(0.3, 0.59, 0.11));
                float3 rotten = lerp(trueCol * float3(0.72, 0.66, 0.78), float3(lum, lum * 0.92, lum * 1.08) * 0.6, 0.42) * shade;
                float3 col = lerp(rotten, restored, _Purify);

                // Corruption veins: thin black tendrils with a crimson pulse that dissolve as the shelf is purified.
                float alive = saturate(1.0 - _Purify * 1.18);
                if (alive > 0.001)
                {
                    float3 p = i.wpos * 4.1 + float3(_Seed, _Seed * 0.61, _Seed * 1.37);
                    float f = fbm3(p);
                    float f2 = fbm3(p * 2.15 + float3(7.1, 3.3, 5.7));
                    float l1 = 1.0 - saturate(abs(f - 0.47) * 30.0);
                    float l2 = 1.0 - saturate(abs(f2 - 0.5) * 46.0);
                    float region = smoothstep(0.36, 0.72, f2);
                    float vein = (smoothstep(0.3, 0.9, l1) * 0.9 + smoothstep(0.45, 0.95, l2) * 0.5) * (0.25 + 0.75 * region);
                    // The black veins recede from the bottom upward first.
                    float front = _Purify * 1.45 + (f - 0.45) * 0.6;
                    vein *= saturate((0.62 - front) * 4.0) * alive;
                    float pulse = 0.72 + 0.28 * sin(_Time.y * 2.1 + _Seed + i.wpos.y * 1.6);
                    col = lerp(col, float3(0.015, 0.01, 0.02), saturate(vein) * 0.88);
                    col += _VeinColor.rgb * vein * _Glow * pulse * 0.3;
                }

                // Focus highlight ring toward the viewer when the player looks at this shelf.
                float fres = pow(1.0 - saturate(dot(n, V)), 2.2);
                col += float3(0.55, 0.85, 1.0) * fres * _Highlight * 0.45;
                col += float3(1.0, 0.85, 0.55) * _Highlight * 0.06;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
