Shader "CloudMemory/SoulVeil"
{
    Properties {
        _BaseMap ("Cloth", 2D) = "white" {}
        _BaseColor ("Dye", Color) = (1,1,1,1)
        _Burn ("Edge height", Float) = 0
    }
    SubShader {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Pass {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor, _BaseMap_ST;
                float _Burn;
            CBUFFER_END
            struct A { float3 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A a) {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p=TransformObjectToWorld(a.p);
                o.n=TransformObjectToWorldNormal(a.n);
                o.pos=TransformWorldToHClip(o.p);
                o.uv=TRANSFORM_TEX(a.uv,_BaseMap);
                return o;
            }
            half4 frag(V i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float ripple=.077*sin(12*i.p.x+9*i.p.z)+.034*sin(43*i.p.z-28*i.p.x+5*i.p.y);
                float edge=_Burn-i.p.y+ripple;
                clip(edge);
                float3 n=normalize(i.n);
                float rim=1-abs(dot(n,GetWorldSpaceNormalizeViewDir(i.p)));
                float3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
                float3 light=albedo*(.37+.43*saturate(dot(n,float3(.2,.8,-.55))));
                light+=float3(.27,.115,.49)*rim*rim + float3(1.9,.6,3.6)*(1-smoothstep(0,.085,edge));
                return half4(light,1);
            }
            ENDHLSL
        }
    }
}
