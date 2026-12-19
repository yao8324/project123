using System.Collections.Generic;
using UnityEngine;

namespace ArcaneArchive.Visuals
{
    internal sealed partial class BossDefeatCinematic
    {
        Transform destination, shieldMount;
        Vector3 shieldCenter;
        readonly Dictionary<string,Transform> rig = new();
        readonly List<(Transform bone, Vector3 pos, Quaternion rot)> saved = new();
        readonly List<(AudioSource source,float gain)> ambience = new();
        AudioSource accent;
        LineRenderer[] seams, chain;
        const int Links=10;
        bool landed;
        Transform Bone(string id) => rig.TryGetValue(id,out var bone) ? bone : null;

        void PrepareFinale(Material material)
        {
            var paladin=boss.GetComponent<SanctuaryR3CombatVisuals>();
            var root=paladin && paladin.actor ? paladin.actor.transform : boss;
            foreach(var t in root.GetComponentsInChildren<Transform>()) rig[t.name]=t;
            if(paladin)
            {
                foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if(skin.name!="S02_IvoryKiteShield" || !skin.sharedMesh.isReadable)continue;
                    var mesh=skin.sharedMesh;
                    int index=mesh.boneWeights[0].boneIndex0;
                    shieldMount=skin.bones[index];
                    shieldCenter=mesh.bindposes[index].MultiplyPoint3x4(mesh.bounds.center);
                    break;
                }
            }
            foreach(var source in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if(source.loop && source.isPlaying && !source.GetComponent<LibraryScore>()) ambience.Add((source,source.volume));
            accent=gameObject.AddComponent<AudioSource>();
            accent.spatialBlend=0;
            Cue("sfx_crack_low",.54f);
            if(!material || subject==Subject.Warden)return;
            if(subject==Subject.Soulbinder)
            {
                chain=new LineRenderer[2*Links];
                for(int i=0;i<chain.Length;i++)
                {
                    var link=chain[i]=new GameObject("Broken link").AddComponent<LineRenderer>();
                    link.transform.SetParent(transform,false);
                    link.sharedMaterial=material;
                    link.loop=true;
                    link.useWorldSpace=true;
                    link.startWidth=link.endWidth=.016f;
                    link.positionCount=10;
                    link.enabled=false;
                }
            }
            seams=new LineRenderer[6];
            for(int i=0;i<seams.Length;i++)
            {
                var go=new GameObject("Fracture");
                go.transform.SetParent(transform,false);
                var line=seams[i]=go.AddComponent<LineRenderer>();
                line.positionCount=6;
                line.sharedMaterial=material;
                line.useWorldSpace=true;
                line.endWidth=0;
                line.enabled=false;
            }
        }

        void Cue(string id,float gain)
        {
            var clip=Resources.Load<AudioClip>("WorldMerge/Audio/"+id);
            if(clip)accent.PlayOneShot(clip,gain);
        }

        void Store(Transform bone)
        {
            if(bone)saved.Add((bone,bone.localPosition,bone.localRotation));
        }

        void RestoreBones()
        {
            foreach(var b in saved)
                if(b.bone)b.bone.SetLocalPositionAndRotation(b.pos,b.rot);
            saved.Clear();
        }

        void RestoreFinale()
        {
            RestoreBones();
            foreach(var a in ambience)if(a.source)a.source.volume=a.gain;
            ambience.Clear();
        }

        void BreakChain(float t,Vector3 center,Vector3 across)
        {
            for(int i=0;i<chain.Length;i++)
            {
                var link=chain[i];
                int n=i%Links;
                float time=(t-.25f-n*.012f)*Duration;
                link.enabled=t>.035f && time<.69f;
                if(!link.enabled)continue;
                Vector3 outwards=across*(i<Links?-1:1);
                float age=Mathf.Max(0,time);
                float s=(n+.5f)/Links;
                var pos=center+outwards*(s*1.07f+age*(.55f+s*.38f))
                    +Vector3.up*(.36f*s-.19f*Mathf.Sin(s*Mathf.PI)+age*(.64f+.32f*Mathf.Cos(n)-4.9f*age));
                var along=Quaternion.AngleAxis(age*(n%2==0?310:-270),approach)*
                    (outwards+Vector3.up*(.34f-.55f*Mathf.Cos(s*Mathf.PI))).normalized;
                var cross=Quaternion.AngleAxis(n%2==0?20:-53,along)*Vector3.Cross(along,approach);
                float size=Ease(t,.035f,.13f)*(1-Ease(age,.46f,.69f));
                for(int j=0;j<10;j++)
                {
                    float a=j*Mathf.PI*.2f;
                    link.SetPosition(j,pos+size*(along*(.074f*Mathf.Cos(a))+cross*(.041f*Mathf.Sin(a))));
                }
            }
        }

        void SampleFinale(float t)
        {
            foreach(var a in ambience)
                if(a.source)a.source.volume=a.gain*Mathf.Lerp(.22f,1,Ease(t,.76f,1));
            if(!landed && t>(subject==Subject.Knight?.635f:subject==Subject.Warden?.52f:.40f))
            {
                landed=true;
                Cue(subject==Subject.Soulbinder?"sfx_reform_pad":"copper_knock",.62f);
            }
            if(subject==Subject.Knight)Kneel(t);
            if(subject==Subject.Warden)ReleaseStaff(t);
            if(seams==null)return;
            bool soul=subject==Subject.Soulbinder;
            var hand=Bone("Hand.L");
            var center=soul ? bossPosition+Vector3.up*1.94f+approach*.46f :
                shieldMount ? shieldMount.TransformPoint(shieldCenter)+approach*.16f :
                hand ? hand.position+boss.forward*.37f : bossPosition+Vector3.up*1.5f;
            var side=Vector3.Cross(Vector3.up,approach);
            if(chain!=null && t<.62f)BreakChain(t,center,side);
            for(int i=0;i<seams.Length;i++)
            {
                var line=seams[i];
                float a=i*1.0472f+.23f;
                var direction=side*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a);
                float spread=Ease(t,.035f+.02f*i,.3f)*(soul?.60f:.43f);
                float flight=soul?Ease(t,.36f+i*.025f,.9f+i*.015f):0;
                line.enabled=t>.04f && t<(soul?.98f:.62f);
                line.startWidth=.032f*(1-Ease(t,soul?.84f:.36f,soul?.98f:.62f));
                for(int j=0;j<6;j++)
                {
                    var point=center+direction*(spread*j/5f)+side*(Mathf.Sin(j*12.1f+i*j)*spread*.14f);
                    if(soul && destination)
                    {
                        float u=Mathf.Clamp01(flight-j*.027f*Ease(t,.38f,.5f));
                        point=Vector3.Lerp(point,destination.position+Vector3.up*.7f,u)
                            +Vector3.up*(Mathf.Sin(u*Mathf.PI)*1.85f)+side*(Mathf.Sin(u*6+i)*u*(1-u)*3);
                    }
                    line.SetPosition(j,point);
                }
            }
        }

        void ReleaseStaff(float t)
        {
            for(int i=1;i<=4;i++) Tilt("finger"+i+".02.R",-23*Ease(t,.14f,.25f),boss.right);
            DropArm(".R",1,Ease(t,.26f,.68f));
            DropArm(".L",-1,Ease(t,.37f,.81f));
            var staff=Bone("staff");
            if(!staff)return;
            Store(staff);
            float fall=Ease(t,.19f,.52f);
            var side=Vector3.Cross(Vector3.up,approach);
            var target=bossPosition+side*1.19f+approach*.83f+Vector3.up*(.16f+.12f*Mathf.Sin(Ease(t,.52f,.64f)*Mathf.PI));
            staff.position=Vector3.Lerp(staff.position,target,fall);
            // The clip turns the wrist on the way down. Aim the staff's authored Y axis
            // along the floor independently of that rotation.
            var axis=(side*.87f-approach*.49f).normalized;
            staff.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(staff.up,axis),fall)*staff.rotation;
            Tilt("head",24*Ease(t,.35f,.87f),boss.right);
        }

        // Let gravity guide both arms independently of the animated bow.
        void DropArm(string suffix,float side,float weight)
        {
            if(weight<=0)return;
            var arm=Bone("upper_arm"+suffix);
            var elbow=Bone("forearm"+suffix);
            var wrist=Bone("hand"+suffix);
            if(!arm||!elbow||!wrist)return;
            Store(arm);Store(elbow);Store(wrist);
            var outward=boss.right*side;
            float length=Vector3.Distance(arm.position,elbow.position)+Vector3.Distance(elbow.position,wrist.position);
            var hanging=arm.position+length*(Vector3.down*.89f+outward*.17f+boss.forward*.19f);
            var a=arm.localRotation;var e=elbow.localRotation;
            SanctuaryR3CombatVisuals.SolveArm(arm,elbow,wrist,hanging,outward*.55f-boss.forward);
            arm.localRotation=Quaternion.Slerp(a,arm.localRotation,weight);
            elbow.localRotation=Quaternion.Slerp(e,elbow.localRotation,weight);
            wrist.rotation=Quaternion.AngleAxis(13*weight,boss.right)*wrist.rotation;
        }

        void Tilt(string id,float degrees,Vector3 axis)
        {
            var bone=Bone(id);
            if(!bone)return;
            Store(bone);
            bone.rotation=Quaternion.AngleAxis(degrees,axis)*bone.rotation;
        }

        void Kneel(float t)
        {
            var pelvis=Bone("Pelvis");
            if(!pelvis)return;
            float bend=Ease(t,.26f,.66f);
            var forward=boss.forward;
            var right=boss.right;
            Store(pelvis);
            var trailing=Bone("Thigh.R");
            var shin=Bone("Shin.R");
            float dropHip=trailing && shin ? Mathf.Clamp(trailing.position.y-bossPosition.y
                -Vector3.Distance(trailing.position,shin.position)-.115f,.48f,1.15f) : .65f;
            float descent=bend*dropHip+.024f*Mathf.Sin(Mathf.PI*Ease(t,.64f,.76f));
            pelvis.position+=forward*(.105f*bend)-Vector3.up*descent;
            foreach(string suffix in Legs)
            {
                var hip=Bone("Thigh"+suffix);
                var knee=Bone("Shin"+suffix);
                var foot=Bone("Foot"+suffix);
                if(!hip||!knee||!foot)continue;
                Store(hip);Store(knee);Store(foot);
                bool front=suffix==".L";
                float step=front ? Ease(t,.145f,.37f) : Ease(t,.27f,.61f);
                float lift=front ? .118f*Mathf.Sin(step*Mathf.PI) : .17f*step;
                var ankle=foot.position+Vector3.up*(descent+lift)
                    +forward*((front?.54f:-.71f)*step-.105f*bend);
                var orientation=Quaternion.AngleAxis(front?0:51*step,right)*foot.rotation;
                SanctuaryR3CombatVisuals.SolveArm(hip,knee,foot,ankle,forward,.999f);
                foot.rotation=orientation;
            }
            Tilt("Spine",14*bend,right);
            Tilt("Head",29*Ease(t,.51f,.83f),right);
            Tilt("WingRoot.L",26*bend,Vector3.up);
            Tilt("WingRoot.R",-26*bend,Vector3.up);
            var shieldArm=Bone("UpperArm.L");
            var shieldHand=Bone("Hand.L");
            if(shieldArm && shieldHand)
            {
                float give=Ease(t,.16f,.58f);
                Store(shieldArm);
                var axisToHand=shieldHand.position-shieldArm.position;
                var away=-right*.47f+Vector3.down*.56f+forward*.26f;
                var turn=Quaternion.FromToRotation(axisToHand,away);
                shieldArm.rotation=Quaternion.Slerp(Quaternion.identity,turn,.69f*give)*shieldArm.rotation;
                Tilt("Forearm.L",-22*give,Vector3.up);
            }
            var tip=Bone("R3_BladeTip");
            var hand=Bone("Hand.R");
            if(!hand||!tip)return;
            Store(hand);
            var axis=tip.position-hand.position;
            float drop=Mathf.Clamp(hand.position.y-bossPosition.y,.1f,axis.magnitude);
            float reach=Mathf.Sqrt(Mathf.Max(0,axis.sqrMagnitude-drop*drop));
            var aim=(forward*.83f+right*.33f).normalized*reach-Vector3.up*drop;
            hand.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(axis,aim),Ease(t,.11f,.49f))*hand.rotation;
        }
        static readonly string[] Legs={".L",".R"};
    }
}
