Shader "CloudMemory/Guide ribbon"
{
 Properties { _Motion ("Motion",Float)=1 _Runway ("Threshold length",Float)=0 _Reveal ("Reveal",Float)=0 }
 SubShader {
   Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
   Pass {
     Blend SrcAlpha OneMinusSrcAlpha
     Cull Off ZWrite Off
     HLSLPROGRAM
     #pragma vertex vert
     #pragma fragment frag
     #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
     float _Motion, _Runway, _Reveal;
     struct App {float3 pos:POSITION;float2 uv:TEXCOORD0;};
     struct Vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
     Vary vert(App v){ Vary o;o.pos=TransformObjectToHClip(v.pos);o.uv=v.uv;return o;}
     half4 frag(Vary v):SV_Target
     {
         float d=abs(v.uv.y*2-1);
         if (_Runway>0)
         {
             float depth=1-v.uv.y;
             float offset=abs(v.uv.x-.5);
             float band=abs(offset-.37);
             float light=_Reveal*1.55-depth;
             float pulse=saturate(1-abs(light-.12)*4);
             float bar=1-smoothstep(.003,.011,band);
             float bloom=1-smoothstep(.003,.086,band);
             float clipEnd=1-smoothstep(.91,1,depth);
             float ticks=1-smoothstep(.27,.38,abs(frac(depth*_Runway*2)-.5));
             float3 color=lerp(float3(.13,.06,.56),float3(.52,.32,1),pulse);
             return half4(color,(bar*ticks*.55+bloom*(.11+.34*pulse))*smoothstep(0,.14,light)*clipEnd);
         }
         float t=_Time.y*_Motion;
         float x=v.uv.x-.98*t;
         float pulse=frac(x+.5);
         float ink=1-smoothstep(.32,.42,d);
         float arrow=1-smoothstep(.041,.063,abs(frac(x*1.19+.49+.21*d)-.5));
         arrow*=1-smoothstep(.74,.82,d);
         float dotLight=pow(saturate(1-abs(pulse-.5)*5),3);
         float3 c=lerp(float3(.024,.009,.084),float3(.092,.014,.53),1-smoothstep(.18,.32,d));
         c+=float3(.48,.22,.68)*dotLight*(1-smoothstep(.02,.16,d));
         c=lerp(c,float3(.55,.29,1),arrow);
         float edge=1-smoothstep(.96,1,d);
         return half4(c,saturate(max(ink,arrow)+.28*(1-d))*edge);
     }
     ENDHLSL
   }
 }
}
