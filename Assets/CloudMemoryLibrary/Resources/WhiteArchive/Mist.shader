Shader "CloudMemory/Archive mist"
{
 Properties { _Open ("Reveal",Range(0,1))=0 _Motion("Motion",Float)=1 }
 SubShader {
   Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
   Pass {
     Blend SrcAlpha OneMinusSrcAlpha
     Cull Off ZWrite Off
     HLSLPROGRAM
     #pragma vertex vert
     #pragma multi_compile_instancing
     #pragma fragment frag
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
     float _Open,_Motion;
     struct App {float3 pos:POSITION;float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
     struct Vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
     Vary vert(App v){ Vary o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=TransformObjectToHClip(v.pos);o.uv=v.uv;return o; }
     float hash21(float2 p) {
         float3 q=frac(float3(p.xyx)*float3(.1021,.1137,.0973));
         q+=dot(q,q.yzx+33.33);
         return frac((q.x+q.y)*q.z);
     }
     float haze(float2 p)
     {
         float2 a=floor(p),s=frac(p);
         s=s*s*(3-2*s);
         return lerp(lerp(hash21(a),hash21(a+float2(1,0)),s.x),
                     lerp(hash21(a+float2(0,1)),hash21(a+1),s.x),s.y);
     }
     half4 frag(Vary v):SV_Target
     {
         float t=_Time.y*.12*_Motion;
         float2 uv=v.uv;
         float2 p=uv*float2(8,5);
         p.y+=.26*sin(p.x*1.7+t);
         float f=.6*haze(p+float2(t,-t*.35))+.27*haze(2.42*p-t)+.13*haze(5*p+float2(-t,t*.72));
         float x=abs(uv.x-.5)*2;
         float front=x + (f-.5)*.52 - _Open*1.72 +.29;
         float reveal=smoothstep(-.17,.18,front);
         float rim=1-smoothstep(.0,.23,abs(front-.02));
         float3 c=lerp(float3(.15,.31,.57),float3(.94,.909,.818),smoothstep(.07,.93,f+uv.y*.1));
         c+=float3(.87,.61,.23)*rim;
         float2 dust=uv*float2(79,49)-float2(.2,sin(t*.5)*3)*t;
         float seeds=hash21(floor(dust));
         float speck=step(.89,seeds)*(1-smoothstep(.012,.11,length(frac(dust)-.5)));
         c+=speck*float3(.86,.80,1);
         float fade=1-smoothstep(.60,1,uv.y+.18*f-.11);
         return half4(c,fade*reveal*(.82+.15*f)*(1-smoothstep(.93,1,x)));
     }
     ENDHLSL
   }
 }
}
