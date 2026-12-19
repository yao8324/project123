Shader "CloudMemory/WorldMerge/AnchorGlass"
{
    Properties { _Shell ("Glass", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Shell;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 view:TEXCOORD1; float3 local:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            struct A { float3 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=TransformObjectToHClip(a.p);
                o.normal=TransformObjectToWorldNormal(a.n);
                o.view=GetWorldSpaceViewDir(TransformObjectToWorld(a.p));
                o.local=a.p*2;
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normal), v=normalize(i.view);
                float rim=pow(1-saturate(dot(v,n)),2.2);
                float glint=pow(saturate(dot(reflect(-v,n),normalize(float3(-.55,.8,-.4)))),28);
                float3 p=i.local;
                float t=_Time.y*.55;
                float wave=sin(10*p.y+3*sin(3*p.x+t)+2*cos(4*p.z-t)+t);
                float ribbon=pow(saturate(.5+.5*wave),4);
                float3 glow=lerp(float3(.068,.012,.16),float3(.41,.10,.65),ribbon*.64+.35*(1-rim));
                if(_Shell<.5) return half4(glow,1);
                return half4(float3(.36,.22,.62)+glint*.46+rim*.2,.12+.64*rim+.5*glint);
            }
            ENDHLSL
        }
    }
}
