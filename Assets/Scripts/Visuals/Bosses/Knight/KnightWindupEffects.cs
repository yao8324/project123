using System.Collections.Generic;
using System.Linq;
using ArcaneArchive.Core;
using UnityEngine;
namespace ArcaneArchive.Visuals
{
    // Presentation only. All phase, time, damage and targeting decisions belong to the encounter.
    public sealed class KnightWindupEffects : MonoBehaviour
    {
        GameObject root;
        readonly List<LineRenderer> lines=new List<LineRenderer>();
        readonly List<float> widths=new List<float>();
        readonly int[] spearRuneStart=new int[4];
        sealed class Tint { public Renderer renderer;public int slot;public Color color;public MaterialPropertyBlock original,working; }
        sealed class Echo { public GameObject root;public float born;public LineRenderer[] lines; }
        readonly List<Tint> tints=new List<Tint>();
        readonly List<Echo> echoes=new List<Echo>();
        KnightMove move;BossEncounter.State state;
        float lastClock=-1;int echoCount;bool tinted;
        KnightRefinedEffects palette;BossEncounter owner;
        public string ActiveSignature=>root?root.name:"";
        public int EchoCount=>echoes.Count;
        public int WindupLineCount=>root?lines.Count:0;
        public void Present(BossEncounter encounter,KnightRefinedEffects effects)
        {
            owner=encounter;palette=effects;
            if(!owner.KnightExtended){Clear();return;}
            float clock=owner.BattleTime;
            bool changed=state!=owner.CurrentState||move!=owner.KnightCurrentMove||clock<lastClock;
            if(changed)
            {
                // The second and third spears finish charging after the attack state starts.
                bool continueSpears=move==KnightMove.SealBolts && owner.KnightCurrentMove==move &&
                    state==BossEncounter.State.Telegraph && owner.CurrentState==BossEncounter.State.Attack;
                if(!continueSpears)ClearWindup();
                state=owner.CurrentState;move=owner.KnightCurrentMove;
                if(state==BossEncounter.State.Telegraph){echoCount=0;Build();}
            }
            if(state==BossEncounter.State.Telegraph && !root)Build();
            if(root)
            {
                float p=state==BossEncounter.State.Attack?1:Mathf.Clamp01(owner.AttackElapsed/Mathf.Max(.01f,owner.KnightCurrentSpec.warning));
                if(move==KnightMove.SealBolts)
                {
                    for(int i=0;i<3;i++)
                    {
                        bool visible=owner.KnightSpearVisible(i);
                        for(int j=spearRuneStart[i];j<spearRuneStart[i+1];j++)lines[j].enabled=visible;
                    }
                }
                float pulse=.85f+.15f*Mathf.Sin(clock*7);
                for(int i=0;i<lines.Count;i++)if(lines[i]){lines[i].widthMultiplier=widths[i]*(.55f+.65f*p);lines[i].startColor=lines[i].endColor=new Color(1,1,1,(.45f+.55f*p)*pulse);}
                if(move==KnightMove.LeapCleave || move==KnightMove.Heavenfall)TintArmor(p);
            }
            if(state==BossEncounter.State.Attack&&move==KnightMove.SealThrust)
            {
                while(echoCount<2 && owner.AttackElapsed>=.1f+.16f*echoCount){SpawnEcho();echoCount++;}
            }
            for(int i=echoes.Count-1;i>=0;i--)
            {
                var echo=echoes[i];float age=(clock-echo.born)/.3f;
                if(!echo.root||age>=1){if(echo.root){echo.root.SetActive(false);Destroy(echo.root);}echoes.RemoveAt(i);}
                else foreach(var line in echo.lines)if(line)line.startColor=line.endColor=new Color(1,1,1,.35f*(1-age));
            }
            lastClock=clock;
        }
        void Add(string label,Vector3[] pts,float width=.035f,bool loop=false,bool soft=false)
        {
            var line=KnightVisuals.Line(label,root.transform,soft?palette.softGold:palette.gold,pts,width,loop);line.useWorldSpace=false;lines.Add(line);widths.Add(line.widthMultiplier);
        }
        void Ring(string label,Vector3 center,float radius,bool vertical=false,float start=0,float span=360)
        {
            var pts=new Vector3[49];for(int i=0;i<pts.Length;i++){float a=(start+span*i/48)*Mathf.Deg2Rad;pts[i]=center+(vertical?new Vector3(Mathf.Cos(a),Mathf.Sin(a),0):new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)))*radius;}Add(label,pts,.032f);
        }
        void Rune(Vector3 center,float radius,bool vertical)
        {
            Ring("Summoning seal outer ring",center,radius,vertical);Ring("Summoning seal inner ring",center,radius*.72f,vertical);
            for(int i=0;i<6;i++)
            {float a=i*Mathf.PI/3;Vector3 v=vertical?new Vector3(Mathf.Cos(a),Mathf.Sin(a),0):new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Add("Seal inscription",new[]{center+v*radius*.78f,center+v*radius*1.1f},.025f);}
        }
        void Build()
        {
            root=new GameObject("KnightWindup_"+move);root.transform.SetParent(owner.Arena.boss,false);
            switch(move)
            {
                case KnightMove.OathCombo:
                    Ring("Twin edge anticipation",new Vector3(.35f,1.35f,.4f),.85f,true,-60,140);
                    Ring("Return edge anticipation",new Vector3(-.2f,1.55f,.25f),.72f,true,100,140);break;
                case KnightMove.SealThrust:
                    for(int i=0;i<3;i++)Rune(new Vector3(0,1.35f,.8f+i*.65f),.18f+i*.06f,true);
                    Add("Committed lance charge",new[]{new Vector3(0,1.35f,.6f),new Vector3(0,1.35f,2.5f)},.055f);break;
                case KnightMove.SealBolts:
                    for(int i=0;i<3;i++)
                    {
                        spearRuneStart[i]=lines.Count;
                        Rune(new Vector3((i-1)*.85f,i==1?2.8f:2.25f,.1f),.32f,true);
                    }
                    spearRuneStart[3]=lines.Count;
                    break;
                case KnightMove.OrbitSweep:
                    Ring("Waist orbit seal",new Vector3(0,1.0f,0),1.15f,false,20,260);
                    Ring("Opposed orbit seal",new Vector3(0,1.28f,0),.95f,false,190,140);break;
                case KnightMove.Heavenfall:
                    for(int i=0;i<3;i++){float a=i*Mathf.PI*2/3;Rune(new Vector3(Mathf.Cos(a)*.85f,3.1f,Mathf.Sin(a)*.85f),.45f,false);}
                    Add("Oath lightning channel",new[]{new Vector3(0,1.2f,0),new Vector3(.1f,2.3f,0),new Vector3(0,3.1f,0)},.05f);break;
                case KnightMove.LeapCleave:
                    for(int k=0;k<3;k++){var pts=new Vector3[49];for(int i=0;i<49;i++){float t=i/48f,a=t*Mathf.PI*2+k*Mathf.PI*2/3;pts[i]=new Vector3(Mathf.Cos(a)*.55f,.12f+t*2.5f,Mathf.Sin(a)*.55f);}Add("Golden body ascending filament",pts,.045f);}
                    Rune(new Vector3(0,.12f,0),.85f,false);break;
                case KnightMove.BlinkChase:
                    for(int i=0;i<6;i++)Ring("Fractured refraction halo",new Vector3(0,1.3f,-.35f),1.15f,true,i*60+8,42);break;
                case KnightMove.BlinkBarrage:
                    for(int i=0;i<5;i++)Rune(new Vector3((i-2)*.65f,2.35f-Mathf.Abs(i-2)*.15f,-.3f),.24f,true);break;
            }
        }
        void TintArmor(float amount)
        {
            if(tints.Count==0)foreach(var skin in owner.Arena.boss.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials=skin.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {var mat=materials[i];if(!mat||!mat.HasProperty("_BaseColor")||(!mat.name.Contains("Ivory")&&!mat.name.Contains("Gold")))continue;var block=new MaterialPropertyBlock();skin.GetPropertyBlock(block,i);tints.Add(new Tint{renderer=skin,slot=i,color=mat.GetColor("_BaseColor"),original=block,working=new MaterialPropertyBlock()});}
            }
            foreach(var tint in tints)if(tint.renderer)
            {var block=tint.working;tint.renderer.GetPropertyBlock(block,tint.slot);block.SetColor("_BaseColor",Color.Lerp(tint.color,new Color(1.4f,1.08f,.43f,1),amount*.7f));tint.renderer.SetPropertyBlock(block,tint.slot);}
            tinted=true;
        }
        void SpawnEcho()
        {
            var ghost=new GameObject("KnightDashEcho");ghost.transform.SetParent(owner.Arena.effectRoot,false);
            var bones=owner.Arena.boss.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            string[][] paths={new[]{"Head","Spine","Pelvis"},new[]{"Hand.R","Forearm.R","UpperArm.R","Spine","UpperArm.L","Forearm.L","Hand.L"},new[]{"Foot.R","Shin.R","Thigh.R","Pelvis","Thigh.L","Shin.L","Foot.L"}};
            foreach(var path in paths){var pts=path.Where(bones.ContainsKey).Select(n=>bones[n].position).ToArray();if(pts.Length>1)KnightVisuals.Line("Faint armor motion silhouette",ghost.transform,palette.softGold,pts,.065f);}
            echoes.Add(new Echo{root=ghost,born=owner.BattleTime,lines=ghost.GetComponentsInChildren<LineRenderer>()});
        }
        void ClearWindup()
        {
            if(root){root.SetActive(false);Destroy(root);}root=null;lines.Clear();widths.Clear();
            if(tinted)foreach(var tint in tints)if(tint.renderer)tint.renderer.SetPropertyBlock(tint.original,tint.slot);
            tinted=false;tints.Clear();
        }
        public void Clear()
        {ClearWindup();foreach(var echo in echoes)if(echo.root){echo.root.SetActive(false);Destroy(echo.root);}echoes.Clear();echoCount=0;lastClock=-1;}
        void OnDisable(){Clear();}
        void OnDestroy(){Clear();}
    }
}
