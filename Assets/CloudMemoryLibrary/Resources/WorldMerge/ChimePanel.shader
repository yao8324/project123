Shader "CloudMemory/WorldMerge/ChimePanel"
{
    Properties { [PerRendererData] _MainTex ("Artwork", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ChimeInk.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct Vertex { float4 p:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Pixel { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            Pixel vert(Vertex v)
            {
                Pixel o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p=TransformObjectToHClip(v.p.xyz);
                o.uv=v.uv; o.color=v.color; return o;
            }
            half4 frag(Pixel i):SV_Target
            {
                float2 dx=ddx(i.uv)*1.25,dy=ddy(i.uv)*1.25;
                half4 baseColor=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                float3 a=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+dx).rgb;
                float3 b=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv-dx).rgb;
                float3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+dy).rgb;
                float3 d=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv-dy).rgb;
                float3 tone=ChimeInk((baseColor.rgb*4+a+b+c+d)*.125,.89);
                // Three printing inks: blue-black, warm paper and a selective ochre plate.
                float luma=dot(tone,float3(.299,.587,.114));
                float value=sqrt(max(0,luma));
                float3 ink=float3(.018,.024,.036);
                float3 stock=float3(.895,.804,.641);
                float3 wash=lerp(ink,stock,smoothstep(.13,.9,value));
                float accent=smoothstep(.10,.37,tone.r-tone.b)*smoothstep(.34,.65,value);
                tone=lerp(wash,tone,.16);
                tone=lerp(tone,float3(.78,.425,.13)*(.5+value*.5),accent*.77);
                float edge=dot(abs(a-b)+abs(c-d),float3(.299,.587,.114));
                return half4(tone*(1-.52*smoothstep(.12,.52,edge)),baseColor.a)*i.color;
            }
            ENDHLSL
        }
    }
}
