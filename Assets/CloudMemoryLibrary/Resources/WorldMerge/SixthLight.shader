Shader "CloudMemory/WorldMerge/SixthLight"
{
    Properties
    {
        [PerRendererData] _MainTex("UI",2D)="white"{}
        _Beat ("Chimes",Float)=0
        _Age ("Time",Float)=0
        _Pulse ("Resonance",Float)=0
        _Light ("Dawn",Float)=0
        _Minute ("Minute",Float)=59
        _Aspect ("Aspect",Float)=1.78
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma multi_compile_instancing
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Beat,_Age,_Pulse,_Light,_Minute,_Aspect;
            CBUFFER_END
            struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=TransformObjectToHClip(a.p.xyz);
                o.uv=a.uv;
                return o;
            }
            float seed(float2 p) {
                float3 q=frac(p.xyx*.1031);
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float ink(float x,float width) {
                return 1-smoothstep(width,width+max(.0006,fwidth(x)),abs(x));
            }
            float hand(float2 p,float angle,float len,float width) {
                float2 axis=float2(sin(angle),cos(angle));
                float h=dot(axis,p);
                return ink(dot(float2(axis.y,-axis.x),p),width*(1.12-.9*saturate(h/len)))*
                    step(-.021,h)*step(h,len);
            }
            half4 frag(V i):SV_Target
            {
                float2 p=(i.uv-.5)*float2(_Aspect,1);
                float2 q=p-float2(0,.053);
                float d=length(q);
                float x=abs(p.x);
                float fifth=step(4.5,_Beat)*(1-step(5.5,_Beat));
                float3 gold=float3(1,.755,.42);
                float3 pale=float3(1,.945,.78);
                float3 sky=lerp(float3(.05,.093,.16),float3(.48,.64,.73),_Light);
                float3 sun=lerp(float3(.34,.405,.49),float3(1,.91,.7),_Light);
                float3 c=lerp(sky,sun,exp(-2.7*length(float2(x*.83,p.y+.15))));
                // A nave opening onto the horizon. Shadows recede with each arch.
                for(int j=0;j<4;j++){
                    float w=.35+.09*j+.018*j*j;
                    float arch=length(float2(x+w*.4,max(0,p.y+.045)))-w*1.4;
                    float side=smoothstep(-.001,.001,arch);
                    float bevel=exp(-abs(arch)*62);
                    c=lerp(c,lerp(sky*.34,sun*.78,_Light*(.90-j*.18)),side*.84);
                    c+=(.11+.16*_Light)*bevel*gold;
                }
                float theta=atan2(q.x,q.y+.000001);
                float rays=pow(saturate(.5+.31*cos(theta*19+_Age*.11)+.19*sin(theta*33)),3);
                float halo=exp(-abs(d-.253)*12);
                c+=gold*halo*(.26+_Light*.59+_Pulse*.29)*(.70+rays);
                // Mirrored stone floor and the two lamps at either side of the door.
                float low=max(0,-.255-p.y);
                if(low>0){
                    float refraction=.012*sin(600*low+sin(p.x*40));
                    c=sky*.23+sun*(.34+_Light*.35)*exp(-x*3-low*8+refraction);
                    c+=gold*exp(-abs(x-.38+refraction)*55-low*14)*.43;
                }
                float2 lamp=float2(x-.38,p.y+.145);
                float lit=max(_Light,step(0,p.x));
                c+=gold*lit*(exp(-length(lamp)*23)+.83*exp(-length(lamp)*135));
                c=lerp(c,gold*(.25+lit),step(abs(lamp.x),.006)*step(abs(lamp.y),.021));
                c=lerp(c,sky*.2,step(abs(lamp.x),.004)*step(-.25,p.y)*step(p.y,-.166));
                // Twelve hours, six longer strokes and the moving hands share one face.
                float3 face=lerp(float3(.038,.065,.11),float3(.16,.25,.32),_Light);
                c=lerp(c,face+sky*pow(d*3.98,3)*.29,1-smoothstep(.25,.251,d));
                c+=gold*(ink(d-.251,.0013)+.33*ink(d-.243,.0004));
                float a=theta/6.2831853;
                float ticks=abs(frac(a*60+.5)-.5);
                float onHour=step(abs(frac(a*12+.5)-.5),.03);
                float id=floor(frac(a+.5/6)*6);
                float mark=step(abs(frac(a*6+.5)-.5),.025);
                float active=step(id+.5,_Beat)*mark;
                float lines=ink(ticks,.02+.025*onHour+.03*mark)*step(.226-.012*onHour-.014*mark,d)*step(d,.233);
                c=lerp(c,lerp(gold*(.43+.3*onHour),pale,active),lines);
                c+=gold*active*exp(-abs(d-.216)*60)*(.22+_Pulse*.25)*smoothstep(0,.18,d);
                float minute=_Minute*6.2831853/60;
                float hour=(300+_Minute)*6.2831853/720;
                float pointers=max(hand(q,minute,.193,.0035),hand(q,hour,.133,.006));
                c=lerp(c,pale,max(pointers,1-smoothstep(.008,.009,d)));
                c+=gold*exp(-d*37)*.51;
                float2 pix=(p+float2(.008,-.028)*_Age)*21;
                float rnd=seed(floor(pix));
                float dust=exp(-length(frac(pix)-.16-.68*float2(rnd,frac(rnd*17)))*33);
                c+=gold*dust*step(.81,rnd)*(.28+_Light)*smoothstep(.25,.28,d);
                c=lerp(c,c*float3(.92,.54,.52),fifth*.72);
                c*=1-.65*smoothstep(.28,.52,abs(p.y));
                c*=1-.68*smoothstep(.28,.48,-p.y);
                c+=.009*(seed(i.pos.xy)-.5);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
