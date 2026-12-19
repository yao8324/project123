Shader "CloudMemory/WorldMerge/StageComposite"
{
    Properties
    {
        _MainTex ("Bright world", 2D) = "black" {}
        _DarkTex ("Dark world", 2D) = "black" {}
        _Mix ("Dark blend 0 bright - 1 dark", Range(0,1)) = 0
        _Mask ("Crack spread", Range(0,1.3)) = 0
        _Distort ("Distortion", Range(0,2)) = 0
        _Split ("Chromatic split", Range(0,1)) = 0
        _Tear ("Tear", Range(0,1)) = 0
        _Corrupt ("Corrupt tint on bright", Range(0,1)) = 0
        _Rim ("Crack rim glow", Range(0,1)) = 0
        _Vignette ("Vignette", Range(0,1)) = 0.35
        _Fade ("Fade to black", Range(0,1)) = 0
        _Brightness ("Brightness", Range(0,2)) = 1
        _RimColor ("Rim color", Color) = (0.86, 0.16, 0.34, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ChimeInk.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_DarkTex); SAMPLER(sampler_DarkTex);
            CBUFFER_START(UnityPerMaterial)
            float _Mix, _Mask, _Distort, _Split, _Tear, _Corrupt, _Rim, _Vignette, _Fade, _Brightness;
            float4 _RimColor;
            CBUFFER_END
            struct A { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };

            float hash21(float2 p) { float3 p3 = frac(float3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return frac((p3.x + p3.y) * p3.z); }
            float noise2(float2 p)
            {
                float2 a = floor(p), s = frac(p); s = s * s * (3 - 2 * s);
                return lerp(lerp(hash21(a), hash21(a + float2(1, 0)), s.x), lerp(hash21(a + float2(0, 1)), hash21(a + 1), s.x), s.y);
            }
            float fbm(float2 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 4; k++) { v += a * noise2(p); p = p * 2.03 + float2(17.3, 9.1); a *= 0.5; }
                return v;
            }

            V vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = TransformObjectToHClip(a.pos.xyz); o.uv = a.uv; o.color = a.color; return o;
            }

            float3 SampleBright(float2 uv)
            {
                return float3(
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(clamp(uv.x + _Split * 0.012, 0.001, 0.999), uv.y)).r,
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).g,
                    SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(clamp(uv.x - _Split * 0.012, 0.001, 0.999), uv.y)).b);
            }
            float3 SampleDark(float2 uv)
            {
                return float3(
                    SAMPLE_TEXTURE2D(_DarkTex, sampler_DarkTex, float2(clamp(uv.x + _Split * 0.016, 0.001, 0.999), uv.y)).r,
                    SAMPLE_TEXTURE2D(_DarkTex, sampler_DarkTex, uv).g,
                    SAMPLE_TEXTURE2D(_DarkTex, sampler_DarkTex, float2(clamp(uv.x - _Split * 0.016, 0.001, 0.999), uv.y)).b);
            }

            half4 frag(V i) : SV_Target
            {
                float2 uv = i.uv;
                float aspect = _ScreenParams.x / max(1.0, _ScreenParams.y);
                float t = _Time.y;
                float2 c = uv - 0.5; c.x *= aspect;
                float r = length(c);

                // Full-screen displacement: radial push + swirl + noise, aspect-corrected and edge clamped.
                float2 dir = c / max(r, 0.0001);
                float2 rot = float2(-c.y, c.x) / max(r, 0.0001);
                float swirl = sin(r * 7.5 - t * 1.1) * 0.55 + 0.35;
                float2 n1 = float2(fbm(uv * float2(5.0 * aspect, 5.0) + t * 0.9), fbm(uv * float2(5.0 * aspect, 5.0) + float2(9.7, 4.2) - t * 0.7)) - 0.5;
                float2 d = (dir * (0.55 + 0.45 * r * 2.0) + rot * swirl * 0.6 + n1 * 1.2) * _Distort * 0.09;

                // Horizontal tear bands.
                float rowsT = 28.0;
                float rowT = floor(uv.y * rowsT);
                float tick = floor(t * 24.0);
                float hit = step(0.86, hash21(float2(rowT, tick))) * _Tear;
                d.x += hit * (hash21(float2(rowT * 1.7, tick * 2.3)) - 0.5) * 0.09 * _Tear;

                float2 duv = clamp(uv + float2(d.x / max(1.0, aspect), d.y), 0.0015, 0.9985);

                float3 bright = SampleBright(duv);
                float3 dark = SampleDark(duv);

                // Corrupt tint on the bright world during the overlap.
                float lum = dot(bright, float3(0.299, 0.587, 0.114));
                float3 purpled = lerp(float3(lum, lum, lum) * float3(0.62, 0.5, 0.74), bright * float3(0.82, 0.62, 0.9), 0.45);
                bright = lerp(bright, purpled, _Corrupt * 0.75);

                // Spatial crack mask spreading from the centre (and echoing at the corners).
                float2 c2 = uv - 0.5;
                float rad = length(c2 * float2(1.0, 0.74)) / 0.56;
                float edgeEcho = min(length(c2 - float2(-0.46, 0.42)), length(c2 - float2(0.46, 0.42))) / 0.36;
                float field = rad * 0.78 + min(rad, edgeEcho) * 0.22 + (fbm(uv * float2(4.0 * aspect, 4.0) + 2.7) - 0.5) * 0.75;
                float spread = _Mask * 1.55 - 0.22;
                float maskDark = smoothstep(spread - 0.035, spread + 0.035, field) * saturate(_Mask * 16.0);
                float rim = (1 - smoothstep(0.0, 0.07, abs(field - spread))) * step(0.001, _Mask) * step(_Mask, 1.28);
                // Cracks only reach the corners at the highest spread.
                float cornerGate = smoothstep(0.55, 0.95, _Mask);
                maskDark *= saturate(1.0 - cornerGate * 0) ; // kept for clarity: corners are reached by the field itself.

                float mixV = saturate(max(_Mix, maskDark * (1.0 - _Mix)));
                float3 col = lerp(bright, dark, mixV);
                col += _RimColor.rgb * rim * _Rim * (0.65 + 0.35 * sin(t * 11.0));

                // Subtle brightness breathing during the twist so the image destabilises without strobing.
                col = ChimeInk(col,.42);
                col *= _Brightness;
                col *= 1 - _Vignette * saturate(r * r * 1.25);
                col *= 1 - _Fade;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
