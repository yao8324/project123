Shader "CloudMemory/WorldMerge/HallInk"
{
    Properties { _Stain ("Stain", Float) = 1 _Flow ("Flow", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-20" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Offset -2,-3
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Stain, _Flow;
            float4 _SealPosition;
            CBUFFER_END
            struct V { float4 clip:SV_POSITION; float3 world:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            struct A { float4 pos:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A a) {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(a.pos.xyz);
                o.clip=TransformWorldToHClip(o.world);
                return o;
            }
            float hash(float2 p) {
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float fog(float2 p) {
                float2 a=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                    lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
            }
            half4 frag(V i):SV_Target {
                float3 w=i.world;
                float2 q=w.xz+w.y*float2(.71,-.49);
                float margin=smoothstep(.45,3.4,abs(w.x)+max(0,w.y)*.62);
                float reach=1-smoothstep(6,10,w.y);
                float n=fog(q*.53+1.7);
                float fleck=fog(q*9.1);
                float2 uv=q+float2(n,fog(q*1.6))*.43+fleck*.07;
                float m=fog(uv*2.4);
                float field=.63*n+.24*m+.13*fleck;
                float pool=field+margin*.31+_Stain*.43-1.02;
                float density=smoothstep(-.04,.14,pool)*reach*saturate(_Stain*3);
                float vein=abs(m-.48+.24*(n-.5));
                float a=max(.012,fwidth(vein));
                float fire=1-smoothstep(.005,.012+a,vein);
                float pulse=.58+.34*sin(2.4*uv.y+uv.x*1.6-_Flow*1.5+n*4);
                float glow=fire*.68+.24*exp(-vein*18);
                float nearSeal=1-smoothstep(2,6,distance(w.xz,_SealPosition.xy));
                glow*=1-.66*nearSeal*_SealPosition.w*(1-smoothstep(.1,.5,abs(w.y)));
                float3 color=float3(.019,.011,.025)+float3(.59,.031,.041)*pulse*glow;
                return half4(color,density*(.73+.23*glow));
            }
            ENDHLSL
        }
    }
}
