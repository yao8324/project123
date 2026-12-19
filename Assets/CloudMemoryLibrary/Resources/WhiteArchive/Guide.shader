Shader "CloudMemory/Guide stardust"
{
    Properties
    {
        _FinalPage ("Farewell",Float) = 0
        _Runway ("Threshold length", Float) = 0
        _Reveal ("Reveal", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Runway, _Reveal, _FinalPage;
            CBUFFER_END
            struct App { float3 pos:POSITION; float4 uv:TEXCOORD0;  UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Vary { float4 pos:SV_POSITION; float4 uv:TEXCOORD0; float3 world:TEXCOORD1;  UNITY_VERTEX_OUTPUT_STEREO };
            Vary vert(App v)
            {
                Vary o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(v.pos);
                o.pos = TransformWorldToHClip(o.world);
                o.uv = v.uv;
                return o;
            }

            static const float3 pine = float3(.009,.063,.043);
            static const float3 champagne = float3(1,.69,.285);

            half4 frag(Vary v):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(v);
                if (_Runway > 0)
                {
                    float depth = 1-v.uv.y;
                    float band = abs(abs(v.uv.x-.5)-.37);
                    float light = _Reveal*1.55-depth;
                    float pulse = saturate(1-abs(light-.12)*4);
                    float tick = abs(frac(depth*_Runway*1.4)-.5);
                    float core = 1-smoothstep(.002,.005,band);
                    float trim = 1-smoothstep(.005,.009,band);
                    float wash = 1-smoothstep(.0,.045,band);
                    float reach = 1-smoothstep(3.3,5.8,distance(v.world,_WorldSpaceCameraPos));
                    float fade = reach*smoothstep(0,.14,light)*(1-smoothstep(.90,1,depth));
                    float3 ink = lerp(pine,champagne,core*(.73+.27*pulse));
                    return half4(ink,fade*(trim*.76*(1-smoothstep(.28,.36,tick))+wash*.16*pulse));
                }

                float2 p = v.uv.xy;
                float r = length(p);
                if (v.uv.z > 1.5)
                {
                    // A compass ring with a gold nib pointing down the outgoing segment.
                    float2 q = float2(abs(p.x),p.y);
                    float ring = abs(r-.77);
                    float nib = max(abs(q.y-.45+q.x*1.16)*.66,q.x-.45);
                    float tail = abs(q.x+abs(q.y+.24)*.62-.146);
                    float dist = min(min(nib,tail),ring+.035);
                    float aa = clamp(fwidth(dist),.008,.064);
                    float rim = 1-smoothstep(.076,.076+aa,dist);
                    float gold = 1-smoothstep(.054,.054+aa,dist);
                    float disc = 1-smoothstep(.71,.86,r);
                    return half4(lerp(pine,lerp(float3(.012,.19,.18),champagne,_FinalPage),gold),v.uv.w*max(.4*disc,.96*rim));
                }

                float d = r;
                if (v.uv.z > .5)
                {
                    float2 f = sqrt(abs(p));
                    d = min(r*1.36,(f.x+f.y)*.32);
                }
                float core = 1-smoothstep(.095,.23,d);
                float gilt = 1-smoothstep(.18,.315,d);
                float halo = pow(saturate(1-r),3);
                float3 col = lerp(pine,float3(.005,.11,.12),gilt);
                col = lerp(col,float3(.024,.32,.29),core);
                col=lerp(col,lerp(float3(.42,.126,.008),float3(1.65,1.08,.25),core),_FinalPage);
                return half4(col, v.uv.w*saturate(gilt+.6*halo));
            }
            ENDHLSL
        }
    }
}
