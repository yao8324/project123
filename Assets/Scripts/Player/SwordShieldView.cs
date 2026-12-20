using ArcaneArchive.Core;
using ArcaneArchive.UI;
using ArcaneArchive.Visuals;
using UnityEngine;

namespace ArcaneArchive.Player
{
    // Left sword / right shield. Pose keys are timed to the gameplay contact frame.
    public sealed class SwordShieldView : MonoBehaviour
    {
        public Transform swordPivot, shieldPivot, bladeBase, bladeTip;
        public PlayerMelee melee;
        public Camera presentationCamera, viewCamera;
        FirstPersonController movement;
        PlayerCombat combat;
        RecoveryMenu menu;
        BookCampaign campaign;
        IPlayerCombatEncounter encounter => combat ? combat.Encounter : null;
        Renderer[] renderers;
        Transform rightGripHand;
        BladeRibbon ribbon;
        float bobClock,guardWeight,recoil,wallRetraction,guardAge,guardPulse;
        float strideWeight,breath,landing;
        uint lastLand;
        Vector3 swordPosition,shieldPosition,shieldAngles;
        Quaternion swordRotation;
        const int PoseCount=7;
        readonly Vector3[] positions=new Vector3[PoseCount];
        readonly Quaternion[] rotations=new Quaternion[PoseCount];
        readonly float[] keyTimes=new float[PoseCount];
        Vector3 entryShield,entryShieldAngles;
        Quaternion lastLook;
        Vector2 lookLag;
        sealed class Arm
        {
            public Transform root,elbow;
            public Vector3 wrist,bindDirection;
            public float side,bindLength;
        }
        Arm[] arms;
        static readonly Vector3 SwordRest=new Vector3(-.32f,-.34f,.50f),ShieldRest=new Vector3(.37f,-.35f,.44f);
        // The imported blade runs along grip +Y; its cutting edges are +/-X, NOT its broad +Z face.
        // Aim the edge forward, then tilt the long axis inward. Rotate the grip and fingers together.
        static readonly Quaternion SwordRestRotation=BladeRotation(new Vector3(.18f,.95f,.26f),new Vector3(.12f,-.28f,.96f));
        static readonly Vector3 ShieldRestAngles=new Vector3(10,-16,10);
        static readonly Vector3 ShieldGuard=new Vector3(.24f,-.25f,.40f),ShieldGuardAngles=new Vector3(12,-8,8);
        void Start()
        {
            if(!melee)melee=GetComponentInParent<PlayerMelee>();
            movement=melee.GetComponent<FirstPersonController>();combat=melee.GetComponent<PlayerCombat>();
            menu=melee.GetComponent<RecoveryMenu>();
            campaign=melee.GetComponent<BookCampaign>();
            var go=new GameObject("Left sword blade light");go.transform.SetParent(transform,false);go.layer=gameObject.layer;
            ribbon=go.AddComponent<BladeRibbon>();ribbon.Initialize(melee.loadout.goldEffect);
            VeiledEyeLiner.Fit(shieldPivot);
            renderers=GetComponentsInChildren<Renderer>(true);
            if(shieldPivot)rightGripHand=shieldPivot.Find("Right shield gripping hand");
            // Four finger centres average 16 mm below the palm origin. The sword's
            // leather is lower than the cross-guard, the shield handle is centred.
            var swordHand = swordPivot ? swordPivot.Find("Left sword gripping hand") : null;
            if (swordHand) swordHand.localPosition = new Vector3(0,.008f,0);
            if (rightGripHand) rightGripHand.localPosition = new Vector3(0,.016f,0);
            BindArms();ResetPose();lastLook=viewCamera.transform.rotation;
        }
        void BindArms()
        {
            var found=new System.Collections.Generic.List<Arm>();
            foreach(var skin in GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // The overlay camera must use the current wrist/elbow matrices, not the base camera's cache.
                skin.forceMatrixRecalculationPerRender=true;
                Transform elbow=skin.transform.Find("Elbow");if(!elbow)continue;
                float side=skin.name.Contains("Left")?-1:1;
                Vector3 wrist=new Vector3(side*.051f,-.091f,-.042f);
                found.Add(new Arm{root=skin.transform,elbow=elbow,wrist=wrist,bindDirection=(wrist-elbow.localPosition).normalized,bindLength=(wrist-elbow.localPosition).magnitude,side=side});
            }
            arms=found.ToArray();
        }
        public void ResetPose()
        {
            swordPosition=SwordRest;shieldPosition=ShieldRest;swordRotation=SwordRestRotation;shieldAngles=ShieldRestAngles;
            guardWeight=recoil=wallRetraction=guardPulse=0;lookLag=Vector2.zero;
            strideWeight=landing=bobClock=breath=0;
            lastLand=movement ? movement.LandSequence : 0;
            if(viewCamera)lastLook=viewCamera.transform.rotation;
            if(ribbon)ribbon.ResetTrail();ApplyPose();
        }
        public void BeginSwing()
        {
            if(ribbon){ribbon.ResetTrail();ribbon.Configure(melee.Action);}
            positions[0]=swordPosition;rotations[0]=swordRotation;
            entryShield=shieldPosition;entryShieldAngles=shieldAngles;
            BuildKeys(melee.Action,melee.Combo);
        }
        public void EndTrail(){if(ribbon)ribbon.ResetTrail();}
        public void Interrupt(){guardPulse=0;recoil=.65f;EndTrail();}
        public void BladeContact()
        {
            recoil=.3f;
            guardPulse=0;
        }

        public void Impact(bool parry)
        {
            recoil=parry?.55f:.38f;
            guardAge=0;
            guardPulse=WorldMergeSettings.ReducedMotion?0:parry?1:.57f;
            if(parry && melee && melee.loadout)MeleeEffects.Burst(transform,shieldPivot.position+viewCamera.transform.forward*.14f,-viewCamera.transform.forward,melee.loadout.goldEffect,encounter,true);
        }
        float leftTracking, rightTracking;
        void Grip(Transform pivot, Transform anchor, Vector3 position, Quaternion rotation, bool sword)
        {
            if (!pivot) return;
            if (TrackedView.Active && anchor)
            {
                pivot.SetPositionAndRotation(anchor.position,anchor.rotation);
                return;
            }
            if (!TrackedView.Active)
            {
                leftTracking = rightTracking = 0;
                pivot.SetLocalPositionAndRotation(position,rotation);
                return;
            }

            bool tracked = TrackedView.TryHand(sword, out var hand);
            ref float weight = ref (sword ? ref leftTracking : ref rightTracking);
            weight = Mathf.MoveTowards(weight, tracked ? 1 : 0, Time.unscaledDeltaTime * 9f);
            if (!tracked)
            {
                float blend = weight <= 0 ? 1 : 1 - Mathf.Exp(-24 * Time.unscaledDeltaTime);
                pivot.SetLocalPositionAndRotation(Vector3.Lerp(pivot.localPosition, position, blend),
                    Quaternion.Slerp(pivot.localRotation, rotation, blend));
                return;
            }
            // Preserve the gameplay contact timing with a small wrist articulation. The
            // hilt and the strap stay at the tracked palms even through a committed attack.
            Quaternion bind = sword ? SwordRestRotation : Quaternion.Euler(ShieldRestAngles);
            float arc = sword ? (melee && melee.Busy ? 34 : 0) : guardWeight * 12;
            Quaternion aim = hand.rotation * Quaternion.RotateTowards(bind, rotation, arc);
            Vector3 world = pivot.parent.TransformPoint(position);
            Quaternion worldRotation = pivot.parent.rotation * rotation;
            pivot.SetPositionAndRotation(Vector3.Lerp(world, hand.position, weight),
                Quaternion.Slerp(worldRotation, aim, weight));
        }

        void ApplyPose()
        {
            Grip(swordPivot,TrackedView.SwordGrip,swordPosition,swordRotation,true);
            Grip(shieldPivot,TrackedView.ShieldGrip,shieldPosition,Quaternion.Euler(shieldAngles),false);
            if (arms==null || !viewCamera || (TrackedView.Active && TrackedView.HideCombatHands)) return;
            Transform eye=viewCamera.transform;
            float bottom=Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * .5f);
            foreach(var arm in arms)
            {
                // Solve the elbow from the actual wrist instead of scaling the
                // entire cuff to span the distance to a fixed point.
                Vector3 wrist=eye.InverseTransformPoint(arm.root.TransformPoint(arm.wrist));
                float length=arm.bindLength*arm.root.lossyScale.x;
                Vector3 resting=new Vector3(arm.side*.35f,-.44f,.10f);
                Vector3 reach=resting-wrist;
                float span=Mathf.Clamp(reach.magnitude,length*.96f,length*1.04f);
                Vector3 elbow=wrist+reach.normalized*span;
                if (!TrackedView.Active)
                    elbow.y=Mathf.Min(elbow.y,-Mathf.Max(0,elbow.z+.065f)*bottom-.092f);
                Quaternion rotation=eye.rotation*Quaternion.FromToRotation(arm.bindDirection,wrist-elbow);
                arm.elbow.SetPositionAndRotation(eye.TransformPoint(elbow),rotation);
                arm.elbow.localScale=Vector3.one*Mathf.Clamp(Vector3.Distance(wrist,elbow)/length,.96f,1.09f);
            }
        }

        Vector3 HandMotion(float dt, out Vector3 shield)
        {
            shield=Vector3.zero;
            Quaternion now=viewCamera.transform.rotation;
            Quaternion delta=Quaternion.Inverse(lastLook)*now;
            lastLook=now;
            if (TrackedView.Active || WorldMergeSettings.ReducedMotion)
            {
                lastLand=movement.LandSequence;
                lookLag=Vector2.zero;
                strideWeight=landing=0;
                return Vector3.zero;
            }
            float speed=Mathf.Min(movement.PlanarSpeed,6f);
            bool stepping=movement.IsGrounded && !(movement.Dash && movement.Dash.MotionWeight>.01f);
            strideWeight=Mathf.Lerp(strideWeight,stepping ? Mathf.Clamp01(speed/4f) : 0,1-Mathf.Exp(-11*dt));
            if (stepping) bobClock=Mathf.Repeat(bobClock+dt*speed*2.18f,2*Mathf.PI);
            breath=Mathf.Repeat(breath+dt*1.48f,2*Mathf.PI);
            // Express angular lag in degrees per 60 Hz frame at any render rate.
            Vector3 angles=delta.eulerAngles;
            Vector2 rate=new Vector2(Mathf.DeltaAngle(0,angles.y),Mathf.DeltaAngle(0,angles.x));
            rate/=Mathf.Max(.25f,dt*60);
            lookLag=Vector2.Lerp(lookLag,Vector2.ClampMagnitude(rate,4),1-Mathf.Exp(-12*dt));
            if (lastLand!=movement.LandSequence)
            {
                lastLand=movement.LandSequence;
                landing=1;
            }
            float t=1-landing;
            float sink=.032f*Mathf.Sin(t*2*Mathf.PI)*landing*landing;
            landing=Mathf.MoveTowards(landing,0,dt/.36f);
            float lift=Mathf.Sin(breath)*.0024f-sink;
            Vector3 lag=new Vector3(-lookLag.x*.0025f,lift+lookLag.y*.002f,sink*.36f);
            float wave=Mathf.Sin(bobClock);
            float roll=Mathf.Cos(bobClock*2);
            float weight=melee.Busy ? .16f : 1;
            shield=(lag*.72f+new Vector3(-wave*.006f,roll*.004f,-wave*.01f)*strideWeight)
                *weight*(1-.75f*guardWeight);
            return (lag+new Vector3(wave*.009f,roll*.006f,wave*.013f)*strideWeight)*weight;
        }
        void LateUpdate()
        {
            if(!movement || !melee.loadout)return;
            bool visible=(!menu || (!menu.IsOpen && !menu.SoulChoiceVisible)) && (encounter?.IsFinished!=true);
            if(TrackedView.Active && campaign && campaign.FieldActive)visible=false;
            bool archive=menu && menu.ArchiveGuidanceActive;
            bool bookHand=archive && menu.IsCarryingArchiveBook && rightGripHand;
            foreach(var renderer in renderers)if(renderer)
                renderer.enabled=visible && (!archive || (bookHand && renderer.transform.IsChildOf(rightGripHand)))
                    && !(TrackedView.Active && TrackedView.HideCombatHands && renderer is SkinnedMeshRenderer);
            if(archive)
            {
                if(bookHand && shieldPivot)
                {
                    float bob=movement.IsMoving && !TrackedView.Active && !WorldMergeSettings.ReducedMotion ? Mathf.Sin(Time.time*8)*.007f : 0;
                    shieldPosition=new Vector3(.28f,-.28f+bob,.51f);
                    shieldAngles=new Vector3(-5,-10,12);
                    ApplyPose();
                }
                if(ribbon)ribbon.ResetTrail();
                lastLook=viewCamera.transform.rotation;
                return;
            }
            if(!visible || movement.SimulationPaused){lastLook=viewCamera.transform.rotation;return;}
            float dt=Mathf.Min(movement.PlayerDeltaTime,.05f);recoil=Mathf.Max(0,recoil-dt*5);
            if(presentationCamera && viewCamera && !TrackedView.Active){presentationCamera.fieldOfView=viewCamera.fieldOfView;presentationCamera.aspect=viewCamera.aspect;}
            bool guarding=(combat && combat.Guarding) || melee.PracticeGuarding;
            guardWeight=Mathf.Lerp(guardWeight,guarding ? 1 : 0,1-Mathf.Exp(-(guarding ? 24 : 15)*dt));
            Vector3 sway=HandMotion(dt,out var shieldSway);
            Vector3 p=SwordRest,s=ShieldRest,sr=ShieldRestAngles;
            Quaternion r=SwordRestRotation;
            if(melee.Busy)
            {
                SampleKeys(melee.ActionAge,out p,out r);
                SupportPose(melee.ActionAge,ref s,ref sr);
            }
            else if(movement.IsSprinting)
            {p+=new Vector3(-.05f,-.12f,-.03f);r=Quaternion.Euler(22,-8,-14)*r;s+=new Vector3(.02f,-.08f,-.04f);sr.z+=12;}
            float dash=movement.Dash ? movement.Dash.MotionWeight : 0;
            p+=new Vector3(-.03f,-.07f,-.055f)*dash;s+=new Vector3(.02f,-.045f,-.025f)*dash;
            r=Quaternion.Euler(9*dash,0,-5*dash)*r;
            s=Vector3.Lerp(s,ShieldGuard,guardWeight);sr=Vector3.Lerp(sr,ShieldGuardAngles,guardWeight);
            p+=new Vector3(-.035f,-.02f,-.06f)*guardWeight;r=Quaternion.Slerp(r,Quaternion.Euler(-12,0,10)*r,guardWeight);
            // Keep the idle blade away from walls without retracting the committed strike.
            float obstruction=0;
            if(!melee.Busy && Physics.Raycast(viewCamera.transform.position,viewCamera.transform.forward,out var wall,.7f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !wall.transform.IsChildOf(melee.transform))
                obstruction=(1-wall.distance/.7f)*.09f;
            wallRetraction=Mathf.Lerp(wallRetraction,obstruction,1-Mathf.Exp(-14*dt));
            p.z-=wallRetraction;s.z-=wallRetraction;s.z-=recoil*.055f;p.z-=recoil*.018f;
            if(guardPulse>0)
            {
                guardAge+=dt;
                float u=Mathf.Clamp01(guardAge/.31f);
                float impact=guardPulse*Mathf.Sin(u*2*Mathf.PI)*(1-u);
                sr+=new Vector3(-12,19,14)*impact;
                s+=new Vector3(.034f,.022f,-.043f)*impact;
                if(!melee.Busy)r=Quaternion.Euler(4*impact,-6*impact,0)*r;
                if(u>=1)guardPulse=0;
            }
            float blend=melee.Busy?1:1-Mathf.Exp(-19*dt);
            swordPosition=Vector3.Lerp(swordPosition,p+sway,blend);shieldPosition=Vector3.Lerp(shieldPosition,s+shieldSway,blend);
            swordRotation=Quaternion.Slerp(swordRotation,r,blend);shieldAngles=Vector3.Lerp(shieldAngles,sr,blend);ApplyPose();
            bool trail=melee.Busy && melee.Action!=2 && melee.ActionAge>melee.ImpactTime*.70f && melee.ActionAge<melee.ImpactTime+.12f;
            if(bladeBase && bladeTip)ribbon.Tick(melee.InHitStop?0:dt,trail,bladeBase.position,bladeTip.position);
        }
        void BuildKeys(int action,int combo)
        {
            // Hand-traced from the user's 06:26.9 and 09:42 sword passes, mirrored for the left hand:
            // side chamber -> loaded wrist -> fast cross-body cut -> follow-through -> low recovery.
            // Contact remains on the existing damage frame. Entry is the previous swing's actual pose.
            float impact=melee.ImpactTime,tail=melee.Duration-impact;
            keyTimes[0]=0;keyTimes[1]=impact*.43f;keyTimes[2]=impact*.74f;keyTimes[3]=impact;
            keyTimes[4]=impact+Mathf.Min(.085f,tail*.28f);keyTimes[5]=impact+tail*.48f;keyTimes[6]=melee.Duration;
            positions[6]=SwordRest;rotations[6]=SwordRestRotation;
            if(action==2)
            {
                for(int i=1;i<6;i++){positions[i]=SwordRest+new Vector3(-.06f,-.035f,-.08f)*Mathf.Sin(i*Mathf.PI/6);rotations[i]=SwordRestRotation;}
            }
            else if(action==3)
            {
                Key(1,new Vector3(-.38f,-.34f,.27f),new Vector3(.2f,.04f,1),Vector3.right);
                Key(2,new Vector3(-.25f,-.24f,.41f),new Vector3(.1f,.02f,1),Vector3.right);
                Key(3,new Vector3(-.035f,-.14f,.91f),Vector3.forward,Vector3.right);
                Key(4,new Vector3(-.02f,-.13f,.96f),Vector3.forward,Vector3.right);
                Key(5,new Vector3(-.23f,-.27f,.53f),new Vector3(.1f,.30f,.9f),Vector3.right);
            }
            else if(action==1)
            {
                Key(1,new Vector3(-.32f,.04f,.31f),new Vector3(-.3f,.8f,-.55f),Vector3.forward);
                Key(2,new Vector3(-.20f,.09f,.40f),new Vector3(-.12f,.94f,.3f),Vector3.forward);
                Key(3,new Vector3(-.04f,-.16f,.77f),new Vector3(.1f,-.08f,1),Vector3.down);
                Key(4,new Vector3(.10f,-.44f,.66f),new Vector3(.2f,-.90f,.35f),Vector3.back);
                Key(5,new Vector3(.06f,-.47f,.45f),new Vector3(.4f,-.8f,.1f),Vector3.back);
            }
            else if(action==0 && combo==1)
            {
                Key(1,new Vector3(.27f,-.36f,.40f),new Vector3(.85f,-.46f,-.12f),Vector3.forward);
                Key(2,new Vector3(.25f,-.29f,.50f),new Vector3(.92f,-.2f,.25f),Vector3.forward);
                Key(3,new Vector3(-.06f,-.16f,.76f),new Vector3(-.10f,.12f,.99f),Vector3.left);
                Key(4,new Vector3(-.43f,-.14f,.55f),new Vector3(-.92f,.24f,.13f),Vector3.back);
                Key(5,new Vector3(-.43f,-.26f,.34f),new Vector3(-.78f,.48f,-.25f),Vector3.back);
            }
            else
            {
                bool diagonal=action==0 && combo==2;
                Key(1,new Vector3(-.46f,diagonal?-.04f:-.23f,.29f),new Vector3(-.8f,.52f,-.23f),Vector3.forward);
                Key(2,new Vector3(-.40f,diagonal?.01f:-.15f,.43f),new Vector3(-.87f,.35f,.20f),Vector3.forward);
                Key(3,new Vector3(-.06f,-.18f,.73f),new Vector3(.12f,diagonal?-.12f:.04f,.99f),new Vector3(1,diagonal?-.65f:-.22f,0));
                Key(4,new Vector3(.28f,-.32f,.59f),new Vector3(.91f,-.36f,.14f),Vector3.back);
                Key(5,new Vector3(.24f,-.39f,.40f),new Vector3(.77f,-.55f,-.18f),Vector3.back);
                if(action==4)
                {
                    positions[1]+=new Vector3(-.04f,-.04f,-.04f);
                    positions[4]+=new Vector3(.09f,.04f,0);
                    Key(5,new Vector3(.35f,-.28f,.34f),new Vector3(.65f,-.3f,-.70f),Vector3.back);
                }
            }
        }
        static Quaternion BladeRotation(Vector3 blade,Vector3 edge)
        {
            blade.Normalize();edge=Vector3.ProjectOnPlane(edge,blade).normalized;
            return Quaternion.LookRotation(Vector3.Cross(edge,blade),blade);
        }
        void Key(int i,Vector3 grip,Vector3 blade,Vector3 edge)
        {
            positions[i]=grip;
            Quaternion pose=BladeRotation(blade,edge),otherEdge=pose*Quaternion.AngleAxis(180,Vector3.up);
            // Both sides of this sword are sharpened. Use the closer cutting edge rather than rolling
            // the wrist by 180 degrees to change slash direction.
            rotations[i]=Quaternion.Angle(rotations[i-1],pose)<=Quaternion.Angle(rotations[i-1],otherEdge)?pose:otherEdge;
        }
        void SupportPose(float time,ref Vector3 p,ref Vector3 r)
        {
            float drive=Mathf.SmoothStep(0,1,Mathf.Clamp01(time/melee.ImpactTime));
            float release=Mathf.SmoothStep(0,1,Mathf.Clamp01((time-melee.ImpactTime)/(melee.Duration-melee.ImpactTime)));
            float weight=drive*(1-release);
            p=Vector3.Lerp(entryShield,ShieldRest,Mathf.Clamp01(time/.16f));
            r=Vector3.Lerp(entryShieldAngles,ShieldRestAngles,Mathf.Clamp01(time/.16f));
            if(melee.Action==2)
            {p=Vector3.Lerp(p,new Vector3(.07f,-.13f,.94f),weight);r=Vector3.Lerp(r,new Vector3(-4,-3,-4),weight);}
            else
            {p+=new Vector3(.035f,-.025f,-.085f)*weight;r+=new Vector3(6,-8,12)*weight;}
        }
        void SampleKeys(float time,out Vector3 p,out Quaternion r)
        {
            int i=0;while(i<PoseCount-2 && time>keyTimes[i+1])i++;
            float span=keyTimes[i+1]-keyTimes[i],t=Mathf.Clamp01((time-keyTimes[i])/span);
            p=Hermite(positions[i],positions[i+1],Tangent(positions,i)*span,Tangent(positions,i+1)*span,t);
            // Spherical interpolation avoids Euler flips when the blade passes across the body.
            r=Quaternion.Slerp(rotations[i],rotations[i+1],i==2 || i==3?t:Mathf.SmoothStep(0,1,t));
        }
        Vector3 Tangent(Vector3[] keys,int i)
        {
            if(i==0 || i==PoseCount-1)return Vector3.zero;
            float weight=i==3?1f:.35f;
            return (keys[i+1]-keys[i-1])/(keyTimes[i+1]-keyTimes[i-1])*weight;
        }
        static Vector3 Hermite(Vector3 a,Vector3 b,Vector3 ta,Vector3 tb,float t)
        {float t2=t*t,t3=t2*t;return (2*t3-3*t2+1)*a+(t3-2*t2+t)*ta+(-2*t3+3*t2)*b+(t3-t2)*tb;}
    }
}
