Shader "CloudMemory/WorldMerge/HoloScreen"
{
    Properties
    {
        _Reveal ("Reveal 0-1", Range(0,1)) = 0
        _Glitch ("Glitch 0-1", Range(0,1)) = 0
        _Erode ("Red erosion 0-1", Range(0,1)) = 0
        _Aspect ("Screen aspect", Float) = 1.84
        _Tint ("Tint", Color) = (0.62, 0.92, 1, 1)
        _Crimson ("Crimson", Color) = (1, 0.12, 0.16, 1)
        _Fade ("Fade", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Reveal, _Glitch, _Erode, _Aspect, _Fade;
            float4 _Tint, _Crimson;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };

            float hash11(float p) { p = frac(p * 0.1031); p *= p + 33.33; p *= p + p; return frac(p); }
            float hash21(float2 p) { float3 p3 = frac(float3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.x + p3.y) * p3.z); }
            float noise2(float2 p)
            {
                float2 a = floor(p), s = frac(p); s = s * s * (3 - 2 * s);
                return lerp(lerp(hash21(a), hash21(a + float2(1, 0)), s.x), lerp(hash21(a + float2(0, 1)), hash21(a + 1), s.x), s.y);
            }
            float lineMask(float x, float center, float halfWidth, float blur) { return 1 - smoothstep(halfWidth, halfWidth + blur, abs(x - center)); }

            V vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = TransformObjectToHClip(a.pos.xyz); o.uv = a.uv; o.color = a.color; return o;
            }

            half4 frag(V i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y;
                float glitch = _Glitch;

                // Horizontal band displacement and missing rows during a glitch.
                float rows = 46.0;
                float row = floor(uv.y * rows);
                float tick = floor(t * 17.0);
                float bandHit = step(0.80, hash11(row * 12.7 + tick * 3.1)) * glitch;
                uv.x += bandHit * (hash11(row + tick * 5.3) - 0.5) * 0.35 * glitch;
                float missing = step(0.88, hash11(row * 3.3 + tick * 7.9)) * glitch;

                float2 p = uv - 0.5;
                p.x *= _Aspect;
                float2 q = abs(p);
                float hw = 0.5 * _Aspect - 0.006, hh = 0.5 - 0.006;

                // ------- unfold stages -------
                // 0.00-0.25: horizontal light line extends; 0.25-0.50: opens vertically;
                // 0.50-0.78: border appears; 0.78-1.00: corner brackets and scanlines complete.
                float openX = saturate(_Reveal / 0.25);
                float openY = saturate((_Reveal - 0.25) / 0.25);
                float openY2 = openY * openY * (3 - 2 * openY);
                float borderIn = saturate((_Reveal - 0.50) / 0.28);
                float detailIn = saturate((_Reveal - 0.78) / 0.22);

                float xSpan = lerp(0.0001, hw, openX);
                float ySpan = max(0.0001, hh * openY2);

                // Horizontal light line that seeds the screen.
                float seedLine = lineMask(p.y, 0.0, 0.0016 + 0.002 * (1 - openX), 0.0035) * step(q.x, xSpan + 0.02) * (1 - smoothstep(0.55, 0.85, openY2));
                float seedCore = exp(-abs(p.y) * 260.0) * step(q.x, xSpan + 0.05) * (1 - openY2);
                float seedGlow = exp(-abs(p.y) * 34.0) * step(q.x, xSpan + 0.08) * (1 - openY2) * 0.35;

                // Panel glass body.
                float inside = step(q.x, hw) * step(q.y, ySpan);
                float3 glass = lerp(float3(0.03, 0.09, 0.13), float3(0.10, 0.26, 0.33), uv.y);
                glass += float3(0.18, 0.42, 0.5) * (1 - smoothstep(0.0, 0.55, length(p * float2(0.8, 1.25)))) * 0.22;
                glass += float3(0.25, 0.5, 0.62) * 0.10 * sin((uv.y * 150.0) + t * 2.0);
                // Faint grid inside glass.
                float2 g = frac(uv * float2(22.0, 12.0));
                float grid = (lineMask(g.x, 0.5, 0.02, 0.03) + lineMask(g.y, 0.5, 0.02, 0.03)) * 0.05 * detailIn;
                glass += _Tint.rgb * grid;

                // Thin inner border and outer glow frame.
                float border = max(lineMask(q.x, hw, 0.004, 0.003) * step(q.y, hh + 0.002),
                                   lineMask(q.y, hh, 0.0045, 0.003) * step(q.x, hw + 0.002));
                float innerLine = max(lineMask(q.x, hw - 0.012, 0.0012, 0.002) * step(q.y, hh),
                                      lineMask(q.y, hh - 0.012, 0.0012, 0.002) * step(q.x, hw));
                float outerGlow = exp(-max(0.0, max(q.x - hw, q.y - hh)) * 55.0) * step(min(q.x - hw, q.y - hh), 0.03) * 0.30;
                // Corner brackets.
                float cornerX = smoothstep(hw - 0.14, hw - 0.135, q.x);
                float cornerY = smoothstep(hh - 0.10, hh - 0.095, q.y);
                float brackets = max(cornerX * step(q.y, hh) * step(hh - 0.006, q.y),
                                     cornerY * step(q.x, hw) * step(hw - 0.006, q.x)) * detailIn;
                // Outer decorative tick marks along the vertical edges.
                float ticks = step(0.86, frac(uv.y * 13.0)) * lineMask(q.x, hw - 0.028, 0.0012, 0.002) * step(q.y, hh - 0.02) * detailIn * 0.55;

                // Scan sweep line.
                float sweepY = frac(t * 0.22) * 0.9 - 0.45;
                float sweep = exp(-abs(p.y - sweepY) * 60.0) * 0.10 * openY2 * detailIn;

                float3 col = float3(0, 0, 0);
                float alpha = 0;

                // Glass layer.
                float glassA = inside * (0.42 + 0.16 * openY) * step(0.001, openY);
                col = lerp(col, glass + _Tint.rgb * sweep, glassA > 0 ? 1 : 0);
                alpha = max(alpha, glassA);

                // Frame, inner line, brackets, ticks, seed line.
                float frameAmt = max(border * borderIn, max(innerLine * borderIn * 0.55, max(brackets, ticks)));
                col = lerp(col, _Tint.rgb * 1.25, saturate(frameAmt));
                alpha = max(alpha, saturate(frameAmt));

                float seed = max(seedLine, seedCore);
                col = lerp(col, float3(0.85, 0.98, 1.0), saturate(seed));
                alpha = max(alpha, saturate(seed));

                // ------- Crimson erosion from edges -------
                float edgeDist = min(hw - q.x, hh - q.y);
                float erodeNoise = noise2(float2(uv.x * 9.0, uv.y * 5.0 + t * 0.6)) * 0.28 + noise2(uv * 23.0 - t) * 0.1;
                float erodeFront = (1.0 - _Erode * 1.35) + erodeNoise;
                float eroded = smoothstep(erodeFront - 0.04, erodeFront + 0.04, edgeDist) * step(0.001, _Erode);
                float3 crimson = _Crimson.rgb * (0.7 + 0.3 * noise2(uv * 40.0 + t * 4.0));
                col = lerp(col, crimson, eroded * 0.85);
                alpha = max(alpha, eroded * 0.9 * inside);

                // ------- Glitch overlays -------
                // Local character-block dropouts (dark squares) and bright displaced scanline fragments.
                float blockSeed = hash21(floor(uv * float2(46.0, 24.0)) + floor(t * 13.0));
                float dropBlock = step(0.94, blockSeed) * glitch;
                col = lerp(col, float3(0.01, 0.01, 0.015), dropBlock * 0.9);
                alpha = max(alpha, dropBlock * glassA);

                float3 redGlitch = _Crimson.rgb * 1.2;
                col = lerp(col, redGlitch, saturate(glitch * 0.22 * noise2(uv * 3.0 + t * 9.0)) * inside);
                col += _Tint.rgb * bandHit * 0.25;

                // erode the top/bottom edge while opening.
                alpha *= step(q.y, ySpan + 0.002) * step(q.x, xSpan + 0.002) + step(0.5, openY) * 0;
                alpha += seed * 0.0;
                alpha *= (1 - missing);
                // A crisp lit rim where the glass opens.
                float rimY = lineMask(q.y, ySpan, 0.004, 0.004) * step(q.x, hw) * (1 - openY2 * 0.4) * step(0.005, openY2);
                col += _Tint.rgb * rimY * 1.5;
                alpha = max(alpha, rimY);

                // glow halo around the panel (soft additive feel via alpha).
                alpha = max(alpha, outerGlow * openY2 * borderIn * 0.9);

                col *= (1 - _Fade);
                alpha *= (1 - _Fade);
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
