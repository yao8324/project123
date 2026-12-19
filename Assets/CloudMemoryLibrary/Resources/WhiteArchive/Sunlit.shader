Shader "CloudMemory/Sunlit Archive"
{
 Properties {
  _Daylight("Cloud panorama",2D)="white"{}
  _Sun("Depth, occlusion and penumbra",2D)="black"{}
  _Chosen("Selection",Float)=0
  _Drift("Cloud drift",Float)=0
  _Reading("Reading",Float)=0
  _Morning("Seconds past 06:01",Float)=-1
  _Atlas("Artwork",2D)="white"{}
  _Part("Finish",Float)=0
  _Origin("Section origin",Float)=0
  _Wing("Gallery",Float)=0
 }
 SubShader{
  Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
  Pass{
   Cull Back
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma multi_compile_instancing
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_Daylight); SAMPLER(sampler_Daylight);
   TEXTURE2D(_Atlas); SAMPLER(sampler_Atlas);
   TEXTURE2D(_Sun); SAMPLER(sampler_Sun);
   CBUFFER_START(UnityPerMaterial)
    float _Part,_Origin,_Wing,_Chosen,_Morning,_Drift,_Reading;
   CBUFFER_END
   struct A {float3 pos:POSITION;float3 n:NORMAL;float4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float3 col:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
   V vert(A a){
    V o;
    UNITY_SETUP_INSTANCE_ID(a);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.p=TransformObjectToWorld(a.pos);o.pos=TransformWorldToHClip(o.p);
    o.n=TransformObjectToWorldNormal(a.n);o.col=a.col.rgb;return o;
   }
   float rand2(float2 p){float3 v=frac(p.xyx*float3(.1031,.1030,.0973));v+=dot(v,v.yzx+33.33);return frac((v.x+v.y)*v.z);}
   float noise2(float2 p){
    float2 a=floor(p),s=frac(p);s=s*s*(3-2*s);
    return lerp(lerp(rand2(a),rand2(a+float2(1,0)),s.x),lerp(rand2(a+float2(0,1)),rand2(a+1),s.x),s.y);
   }
   float lineAt(float x,float r,float blur){return 1-smoothstep(r,r+blur,abs(x));}
   float grid(float2 p,float r,float blur){float2 d=abs(frac(p+.5)-.5);return lineAt(min(d.x,d.y),r,blur);}
   float grain(float2 p){
    float s=noise2(p*float2(2,5));p.y+=.032*s+.008*sin(4*p.x);
    float v=noise2(p*float2(2,95));
    return .89+.12*s+.17*(v-.5)*saturate(1-40*fwidth(p.y))+.042*sin(p.y*152+s*4)*saturate(1-27*fwidth(p.y));
   }
   float3 sky(float3 dir){
    float2 uv=float2(atan2(dir.x,dir.z)*.15915494+.27,(asin(clamp(dir.y,-1,1))+.47+.69*(1-abs(dir.y)))/2.05);
    uv.x=frac(uv.x+_Time.y*.0011*_Drift);
    float3 s=SAMPLE_TEXTURE2D_LOD(_Daylight,sampler_Daylight,uv,0).rgb;
    float haze=1-smoothstep(.0,.18,abs(dir.y));
    return lerp(s,float3(.78,.88,.99),haze*.75)+float3(.45,.31,.14)*pow(saturate(dot(dir,normalize(float3(-.52,1,-.39)))),14);
   }
   float depthTest(float2 uv,float y){
    return smoothstep(-.04,.04,y+.065-SAMPLE_TEXTURE2D_LOD(_Sun,sampler_Sun,uv,0).r*8);
   }
   float3 linen(float seed){
    if(seed<.16)return float3(.043,.27,.31);
    if(seed<.26)return float3(.16,.34,.46);
    if(seed<.38)return float3(.58,.23,.105);
    if(seed<.49)return float3(.74,.50,.19);
    if(seed<.61)return float3(.25,.40,.31);
    if(seed<.70)return float3(.39,.20,.15);
    return lerp(float3(.57,.39,.28),float3(.94,.84,.66),(seed-.7)*3.3);
   }
   // The old hands are printed on the atlas. Reconstruct their narrow sectors
   // from a clean quarter-turn of the symmetric compass rose, retaining the rim.
   float3 morningDial(float2 q, float3 face){
    float2 center=float2(.75,.375), pos=(q-center)*4;
    float radius=length(pos), aa=max(.001, fwidth(radius)*.65);
    float2 side=float2(abs(pos.x),abs(pos.y));
    float across=abs(dot(side,float2(-.5,.8660254)));
    float along=dot(side,float2(.8660254,.5));
    float3 clean=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,center+float2(-pos.y,pos.x)*.25).rgb;
    if(across<.082 && radius<.653 && (pos.y>0 || radius<.19))face=clean;
    if(pos.x>0 && pos.y>0 && radius>=.653 && along<.845 && across<.036){
      face=float3(1,.876,.54);
      // Restore the two stems and serifs of II under the printed minute hand.
      float2 delta=abs(pos-float2(.656,.376));
      float dist=min(max(abs(delta.x-.018)-.006,delta.y-.036),max(delta.x-.034,abs(delta.y-.036)-.003));
      face=lerp(face,float3(.01,.045,.055),1-smoothstep(-aa,aa,dist));
    }
    float3 gold=float3(1,.70,.285),ink=float3(.009,.033,.047);
    for(int h=0;h<3;h++){
     float angle=h==0?3.15032:h==1?.10472:_Morning*.104719755;
     float2 axis=float2(sin(angle),cos(angle));
     float x=abs(dot(pos,float2(axis.y,-axis.x))),y=dot(pos,axis);
     float width=h==0?.032:h==1?.021:.005;
     float endAt=h==0?.46:h==1?.715:.884;
     float edge=max(x-width,max(y-endAt,-y-.109));
     face=lerp(face,ink,1-smoothstep(-aa,aa,edge-.005));
     face=lerp(face,h==2?float3(.98,.19,.038):gold,1-smoothstep(-aa,aa,edge+(h==2?0:.004)));
    }
    face=lerp(face,gold,1-smoothstep(.062-aa,.062+aa,radius));
    return lerp(face,ink,1-smoothstep(.036-aa,.036+aa,radius));
   }
   half4 frag(V i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 p=i.p;p.z-=_Origin;
    float3 n=normalize(i.n),d=normalize(i.p-_WorldSpaceCameraPos),v=i.col;
    float lum=dot(v,float3(.26,.63,.11));
    float2 side=abs(n.x)>.65?p.zy:p.xy;
    float2 uv=abs(n.y)>.65?p.xz:side;
    float3 sunDir=normalize(float3(-.52,1,-.39));
    int k=(int)_Part;
    bool wing=_Wing>.5;
    if(k==20||k==21){
     float2 q=v.xy;
     float3 paint=SAMPLE_TEXTURE2D(_Atlas,sampler_Atlas,q).rgb;
     if(k==21){
      clip(.248-length(q-float2(.75,.375)));
      if(_Morning>=0)paint=morningDial(q,paint);
     }
     float foil=smoothstep(.38,.75,paint.r);
     float glint=pow(saturate(dot(-d,normalize(float3(.27,.13,-1)))),20);
     float fibre=rand2(floor(q*4096))-.5;
     paint*=.92+.11*glint+.062*fibre;
     paint+=float3(.35,.24,.08)*foil*glint;
     if (_Chosen > 1.5 && k == 20) {
         // Each cover occupies one 512 x 768 tile along the top of the atlas.
         float2 tile=float2(frac(q.x*4), (1-q.y)*2048/768);
         float2 edge=min(tile,1-tile)*float2(1,1.5);
         float rim=abs(min(edge.x,edge.y)-.038);
         float nearBook=1-smoothstep(1.6,4.2,length(i.p-_WorldSpaceCameraPos));
         float pulse=_Chosen>2.5 ? 1 : .92+.08*sin(_Time.y*2.9);
         float light=(.74*(1-smoothstep(.005,.017,rim))+.21*(1-smoothstep(.01,.07,rim))+.23*foil);
         paint+=float3(1,.68,.25)*light*nearBook*pulse;
     } else if (_Chosen>.5) paint+=float3(.008,.11,.085);
     return half4(paint,1);
    }
    if(k==22){
     float lambert=saturate(dot(n,sunDir));
     if(v.r>1.4){
      float roundness=pow(saturate(dot(n,-d)),.7);
      return half4(lerp(float3(1,.51,.132),float3(1.7,1.33,.794),roundness),1);
     }
     return half4(v*(.52+.7*lambert),1);
    }
    if((k==13||k==14)&&!wing&&p.z< -2.33&&p.z> -2.4&&p.x< -2.29&&p.y>2.4)discard;
    if(k==13&&!wing&&p.z<1.06&&p.z>.8&&p.x>2.61&&p.y>2.34)discard;
    if(k==13 && p.z<1.1 && p.z>.95 && p.x>2.57 && p.x<4.62 && p.y>3.1)discard;
    if(k==14 && p.z<1.1 && p.z>.95 && p.x>2.57 && p.x<4.62 && p.y>3.1)discard;
    bool floorSlab=k==1&&p.y<.015&&n.y>.8;
    bool plaster=k==1||k==9||k==4;
    float3 brass=float3(.77,.43,.145);
    if(k==15 && (p.y>3.3||abs(p.x)>6)) discard;
    if(k==13 && p.z>8.4 && abs(p.x)<1.4 && p.y>4)discard;
    if(k==1){
     bool roof=p.y>=7.06&&abs(p.x)<6.55;
     bool window=abs(p.x)>(wing?6.20:6.72)&&p.y>.65&&p.y<7.32;
     bool back=!wing&&p.z>8.91&&abs(p.x)<1.335&&p.y>3.68&&p.y<7.38;
     if(roof||window||back){
      float2 q=roof?p.xz/float2(1.65,1.95):window?float2(p.z/1.45,(p.y-.65)/2.18):float2((p.x+.43)/.86,(p.y-3.68)/1.82);
      float3 glass=sky(d)*.96+float3(.015,.013,.008);
      float bar=roof?0:grid(q,.016,.004);
      glass=lerp(glass,float3(.41,.32,.27),roof?0:grid(q-.006,.02,.005));
      return half4(lerp(glass,float3(1,.87,.68),bar),1);
     }
    }
    float2 off=float2(8,wing?7:11);
    float2 projection=p.xz+p.y*float2(.52,.39);
    float2 st=(projection+off)/22;
    float2 roof=projection-float2(.52,.39)*7.54;
    float penumbra=.011+.002*max(0,7.54-p.y);
    float frame=grid(roof/float2(1.65,1.95),.013,penumbra);
    float2 t=float2(.00066,0);
    float light=(depthTest(st-t,p.y)+depthTest(st+t,p.y)+depthTest(st-t.yx,p.y)+depthTest(st+t.yx,p.y))*.25;
    if(floorSlab)light=1-SAMPLE_TEXTURE2D_LOD(_Sun,sampler_Sun,st,0).b;
    light*=1-.81*frame;
    float cosine=saturate(dot(n,sunDir));
    float ao=lerp(.46,1.0,saturate(sqrt(lum)*1.13));
    float3 ambient=lerp(float3(.54,.55,.62),float3(.54,.49,.46),_Reading)*(.87+.16*n.y+.05*n.x);
    float2 pane=p.xz+p.y*float2(.52,.39);
    float shade=smoothstep(.19,.85,noise2(pane*.23+_Time.y*_Drift*.027));
    float3 direct=float3(.84,.655,.46)*light*(.17+.94*cosine)*(.80+.20*shade)*(1-.15*_Reading);
    ambient*=float3(.90,.955,1.04);
    float3 col=float3(.94,.872,.806);
    float3 emit=0;
    float spec=pow(saturate(dot(normalize(sunDir-d),n)),28);
    if(floorSlab){
     float2 tile=p.xz*.8;
     float seam=grid(tile,.0011,.0025);
     float occlusion=SAMPLE_TEXTURE2D_LOD(_Sun,sampler_Sun,(p.xz+off)/22,0).g;
     float2 mirror=p.xz+d.xz*7.5/max(.08,-d.y);
     float sheen=(1-grid(mirror/float2(1.65,1.95),.018,.055))*saturate(1-abs(mirror.x)*.13)*saturate(1-abs(mirror.y)*.072);
     col=float3(.74,.68,.655)*(.94+.04*rand2(floor(tile))+.024*noise2(p.xz*9));
     col=col*(ambient+direct*.72)+float3(.26,.28,.32)*sheen+spec*.64*light;
     col*=1-.24*seam;
     col*=1-.83*occlusion;
     if(!wing){
      float2 l=p.xz-float2(3.24,-3.05);
      float rr=length(l/float2(1.62,1.38));
      float3 wool=lerp(float3(.22,.35,.36),float3(.067,.19,.21),.4+.48*noise2(l*7));
      float border=lineAt(rr-.935,.007,.003)+lineAt(rr-.96,.003,.003)+lineAt(rr-.83,.003,.003);
      float theta=atan2(l.x,l.y);
      float pattern=cos(theta*48)*.012;
      border+=lineAt(rr-.68-.055*cos(theta*20),.003,.006)+lineAt(rr-.62-.055*cos(theta*20),.003,.006);
      border+=lineAt(rr-.53,.005,.004)+lineAt(rr-.23-.155*cos(theta*12),.004,.006);
      border+=lineAt(rr-.45,.005,.005);
      wool*=.88+.15*noise2(l*135);
      border+=lineAt(rr-.88+pattern,.004,.005);
      wool=lerp(wool,float3(.93,.70,.39),saturate(border)*.85);
      col=lerp(col,wool*(ambient+direct)*(1-.88*occlusion),1-smoothstep(.994,1,rr));
      float2 pot=p.xz-float2(4.33,-3.91);
      col*=1-.68*exp(-dot(pot,pot)*12);
      col*=1-.26*exp(-dot(l,l)*2.3);
     }
     return half4(col,1);
    }
    if(k==2){
     float seed=rand2(floor(float2(side.x*7.84+1.64,p.y*2.476-.005)));
     col=linen(seed);
     float r=frac(p.y*2.476-.005);
     float bands=lineAt(r-.2,.018,.012)+lineAt(r-.28,.008,.012)+lineAt(r-.68,.014,.01);
     col=lerp(col,brass,bands*.8*saturate(1-fwidth(r)*8));
     ao=max(ao,.67);
    }else if(k==3||k==6||k==10||k==11){
     col=lerp(float3(.51,.263,.128),float3(.86,.644,.414),saturate(lum*1.7))*grain(uv);
     if(k==10){
      float w=abs(p.x-.82);
      float3 oak=float3(.755,.498,.268)*grain(uv);
      float3 runner=lerp(float3(.015,.094,.11),float3(.035,.195,.196),noise2(uv*55)*.48+.28);
      float edge=lineAt(w-.72,.011,.005)+lineAt(w-.691,.003,.004)+lineAt(w-.564,.004,.004);
      float weave=abs(frac((p.z+p.y)*4)-.5)*.13;
      edge+=lineAt(abs(w-.627)-weave,.004,.006);
      runner=lerp(runner,brass,saturate(edge));
      col=lerp(runner,oak,smoothstep(.766,.77,w));
     }
     if(k==11)col=float3(.99,.91,.78)*grain(uv);
     if(k==6&&p.y<.87)col=float3(.415,.207,.099)*grain(uv.yx);
    }else if(k==5){
     col=float3(.028,.038,.047);
     if(n.y>.65)col=brass*.72;
     ao=1;
    }else if(k==7){
     if(lum>.6)return half4(1.65,1.27,.65,1);
     col=brass*.55;ao=1;
    }else if(k==8){
     col=float3(.665,.079,.024)*(.83+.17*n.y);
     ao=.67+.33*saturate(v.r*2);
     emit=float3(.23,.095,.024)*pow(1-saturate(dot(n,-d)),3);
    }else if(k==12){
     if(lum<.08||v.b>v.r+.08)return half4(v,1);
     col=float3(.81,.55,.29)*grain(uv);
    }else if(k==13){return half4(float3(.040,.052,.056),1);}
    else if(k==14){return half4(v,1);}
    else if(k==15){return half4(1,.864,.591,1);}
    else if(k==16){col=v;ao=1;}
    else if(k==17){
     float shine=saturate(dot(n,sunDir))*.20+spec*.18;
     return half4(v*(.85+shine+.12*n.y)+float3(.036,.019,.009)*shine,1);
    }
    else if(k==18){col=brass;ao=1;}
    else if(k==19){col=float3(.43,.20,.086)*grain(uv);ao=1;}
    else if(plaster){
     col*=.99+.016*noise2(uv*55);
     if(abs(n.y)<.2&&abs(p.x)>2.1){
      float joint=lineAt(frac(side.x*1.82)-.5,.002,.006);
      col*=1-.13*joint;
     }
     if(k==4&&p.y<.89)col=float3(.57,.34,.19)*grain(uv.yx);
    }
    if(k==4 && p.y>.93 && p.y<1.7) col=lerp(col,float3(.585,.38,.212)*grain(uv.yx),.72);
    if(k==8){
     // Slub, edge piping and three shallow tufts in the chair's own frame.
     // Filter stitch-level details out at a distance to avoid stereo shimmer.
     float2 xz=p.xz-float2(3.34,-3);
     float x=abs(dot(xz,float2(-.4713,.882))), z=dot(xz,float2(.882,.4713));
     float velvet=noise2(uv*86);
     float aa=max(.0006,fwidth(p.y));
     float seam=x>.4?.813:.587;
     float piping=abs(p.y-seam);
     float trim=(1-smoothstep(.003,.005+aa,piping))*(1-smoothstep(.006,.026,aa));
     float around=x+z;
     float dash=smoothstep(.22,.32,abs(frac(around*49)-.5))*(1-saturate(fwidth(around)*58));
     float thread=1-smoothstep(.001,.002+aa,abs(p.y-seam+.012));
     col*=.86+.14*velvet;
     col*=1-.32*trim-.18*thread;
     col+=float3(.068,.032,.009)*thread*dash;
     float distanceToButton=length(float2(min(x,abs(x-.202)),p.y-1.084));
     float front=(1-smoothstep(.27,.32,z))*(1-smoothstep(.31,.35,x));
     float tuft=1-smoothstep(.013,.059,distanceToButton);
     float button=1-smoothstep(.011,.014+aa,distanceToButton);
     col*=1-front*(tuft*.42+button*.31);
     col+=front*(1-smoothstep(.001,.003+aa,abs(distanceToButton-.014)))*float3(.25,.068,.012);
     emit+=float3(.103,.052,.015)*saturate(1-abs(dot(-d,n)))*velvet;
     if(p.y<.39)col=float3(.17,.08,.025);
    }
    if(k==3||k==6||k==19||k==4){
     col*=.925+.142*noise2(uv*float2(3,39));
    }
    if(k==2){
     float2 cell=frac(float2(side.x*7.84+1.64,p.y*2.476-.005));
     float spine=abs(cell.x-.5);
     float fade=saturate(1-4*fwidth(cell.x));
     col*=1-.37*smoothstep(.35,.5,spine)*fade;
     float title=step(spine,.29)*step(.37,cell.y)*step(cell.y,.58);
     col=lerp(col,brass,fade*title*.8*step(.41,frac(cell.y*23)));
    }
    float3 shaded=col*(ambient+direct)*ao+emit+spec*light*.16;
    if((k==6||k==4)&&n.z<-.8){
     float a=wing?abs(p.x)-3.70:p.z>6?p.x-3.61:p.x+4.14;
     float b=p.y-(p.z>6?4.51:1.31);
     if(abs(a)<1.65 && abs(b)<.39){
      shaded*=.92-.25*pow(abs(b)/.39,3);
     }
    }
    if(k==6||k==4){
     float loc=p.z>6?p.y-3.2:p.y;
     float dx=abs(p.x)-(wing?3.70:p.z>6?3.61:4.14);
     float fx=wing?abs(frac(dx/.442+.5)-.5)*.442:abs(frac(dx/.85+.5)-.5)*.85;
     float shadow=(1-smoothstep(.14,.294,fx))*smoothstep(.76,1.04,loc)*(1-smoothstep(1.42,1.69,loc));
     if(!wing&&abs(dx)<1.14&&n.z<-.85)shaded*=1-.41*shadow;
    }
    if(k==6||k==4)shaded+=float3(.16,.095,.04)*exp(-abs(p.y-1.69)*5);
    if(!wing)shaded+=float3(.36,.17,.042)*exp(-length(p-float3(3.67,2.09,-2.68))*1.7);
    if(k==1&&!wing&&p.z< -2.29&&p.z> -2.4&&p.y>2.14&&p.x< -2.25){
     float2 arc=abs(p.xy-float2(-4.09,3.89))-float2(1.24,1.23);
     shaded*=1-.55*exp(-length(max(0,arc))*13);
    }
    if(k==16||k==18)shaded+=float3(.22,.14,.06)*pow(saturate(1-abs(dot(n,d))),3);
    shaded=lerp(shaded,float3(.935,.853,.774),saturate((distance(i.p,_WorldSpaceCameraPos)-4)*.011));
    if(plaster)shaded-=.33*max(0,shaded-.71);
    return half4(shaded,1);
   }
   ENDHLSL
  }
 }
}
