using UnityEngine;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private Transform iris, visor, westArm, eastArm;
        private Quaternion headRest, westRest, eastRest;
        private Vector3 guidePoint, guideAim;
        private float waveTime, guideScale;
        private bool moveGuide, relocating;
        private bool beginDeparture;
        private float departure;

        private void InstallDocent()
        {
            var model=Resources.Load<GameObject>(ArchiveResources+"Iris");
            if(!model)return;
            iris=Instantiate(model).transform;
            iris.name="Iris";
            visor=iris.Find("Head");
            westArm=iris.Find("WestArm");
            eastArm=iris.Find("EastArm");
            facePanel=visor.GetComponent<MeshRenderer>();
            facePose=new MaterialPropertyBlock();
            headRest=visor.localRotation;
            westRest=westArm.localRotation;
            eastRest=eastArm.localRotation;
            foreach(var part in iris.GetComponentsInChildren<MeshRenderer>()) part.sharedMaterial=roomPaper;
            iris.gameObject.SetActive(false);
        }

        private void ChooseGuideSpot()
        {
            if(!iris || trail.Count<2)return;
            // Stay on the same polyline as the player. Step aside at the destination.
            Vector3 feet=trail[0], tangent=player.transform.forward;
            // Only a new lookup starts the lead-in. Closing a menu or revealing the HUD
            // should resume the same route without bringing Iris back to the camera.
            if (beginDeparture)
            {
                beginDeparture = false;
                departure = waveTime = Time.unscaledTime;
                ClearWake();
            }
            float lead = destination == Stop.Shelf && !reducedMotion
                ? Mathf.SmoothStep(1.58f, 3.35f, (Time.unscaledTime - departure) / .94f)
                : 2.85f;
            float ahead = Mathf.Min(lead, goalDistance);
            for(int i=1;i<trail.Count;i++)
            {
                var edge=trail[i]-trail[i-1];
                if(edge.sqrMagnitude<.001f)continue;
                tangent=edge.normalized;
                if(ahead<=edge.magnitude){feet=trail[i-1]+tangent*ahead;break;}
                ahead-=edge.magnitude;
                feet=trail[i];
            }
            bool stairway=nav.OnStair(feet);
            int f=feet.y>nav.Upper*.5f?1:0;
            Vector3 aside=Vector3.Cross(Vector3.up,tangent).normalized;
            float offset=stairway ? .50f : .69f;
            var a=feet+aside*offset;
            var b=feet-aside*offset;
            if(goalDistance<2.65f)
            {
                var forward=Vector3.ProjectOnPlane(focal-approach,Vector3.up).normalized;
                var right=Vector3.Cross(Vector3.up,forward);
                a=approach+forward*.47f+right*1.06f;
                b=approach+forward*.47f-right*1.06f;
            }
            bool Fits(Vector3 p)=>stairway ? nav.OnStair(p) : nav.Walkable(p,f);
            // Prefer a visible shoulder of the path when a bookcase blocks one side.
            bool Visible(Vector3 p)
            {
                Vector3 ray = p + Vector3.up * 1.19f - view.transform.position;
                return !Physics.SphereCast(view.transform.position, .21f, ray.normalized, out var hit,
                    ray.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || hit.transform.IsChildOf(player.transform);
            }
            if (Fits(a) && Visible(a)) feet = a;
            else if (Fits(b) && Visible(b)) feet = b;
            else if (goalDistance < 2.65f) feet = Fits(a) ? a : Fits(b) ? b : feet;
            guidePoint=followingPlayer ? player.transform.position - player.transform.forward*1.35f + player.transform.right*.65f + Vector3.up*1.12f : feet+Vector3.up*1.19f;
            guideAim=goalDistance<3 ? focal : feet+tangent*2+Vector3.up*1.2f;
        }

        MeshRenderer facePanel;
        MaterialPropertyBlock facePose;
        float lastBlink;
        static readonly int Lids = Shader.PropertyToID("_Lids");

        void AnimateEyes()
        {
            if (!facePanel || !iris.gameObject.activeInHierarchy) return;
            float t = Mathf.Repeat(Time.unscaledTime, 11.7f);
            float Blink(float start) => Ease(Mathf.InverseLerp(start,start+.073f,t))
                * (1-Ease(Mathf.InverseLerp(start+.088f,start+.206f,t)));
            float blink = reducedMotion ? 0 : Blink(2.91f)+Blink(6.38f)+Blink(6.73f)+Blink(10.86f);
            if (Mathf.Approximately(blink,lastBlink)) return;
            lastBlink = blink;
            facePose.SetFloat(Lids, blink);
            facePanel.SetPropertyBlock(facePose);
        }

        // Aim the imported rigid mitt from its shoulder pivot. The measured palm
        // centre is offset from the wrist along both the forearm and the thumb.
        static Quaternion SupportJournal(int side, Transform shoulder, Quaternion rest, Vector3 target)
        {
            var palm = new Vector3(.064f*side,-.324f,-.053f);
            return Quaternion.FromToRotation(palm,target-shoulder.localPosition) * rest;
        }

        private Transform guideBook, guideLeaf;
        private float glance, gesture;
        private void BrowseShelf(Transform target, Vector3 spot)
        {
            if (!guideBook && daylight)
            {
                guideBook=Detail(iris,"IRIS field journal",17,false,b=>DrawBook(b,false));
                guideBook.localScale=Vector3.one*.147f;
                guideLeaf=Detail(guideBook,"Journal leaf",17,false,b=>
                    b.Beam(new Vector3(.38f,0,0),new Vector3(.76f,.014f,1.09f),new Color(1,.89f,.68f)));
                guideLeaf.localPosition=new Vector3(0,.17f,0);
            }
            iris.gameObject.SetActive(true);
            float time=Time.unscaledTime;
            float turn=Ease(Mathf.InverseLerp(2.1f,2.89f,time%5.6f));
            float flick=Mathf.Sin(turn*Mathf.PI);
            float glanceUp=Ease(Mathf.InverseLerp(.5f,.94f,Mathf.Sin(time*1.12f)));
            iris.position=spot+Vector3.up*Mathf.Sin(time*1.7f)*.021f;
            iris.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(iris.position-target.position,Vector3.up));
            iris.localScale=Vector3.one*.74f;
            visor.localRotation=Quaternion.Euler(-26+24*glanceUp-4*flick,8*Mathf.Sin(time*1.5f),3*flick)*headRest;
            if (!guideBook) return;
            guideBook.gameObject.SetActive(true);
            guideBook.localPosition = new Vector3(0, -.132f+.007f*flick, -.276f);
            guideBook.localRotation = Quaternion.Euler(-13,0,2*flick);
            Vector3 Support(int side) => guideBook.localPosition
                + guideBook.localRotation * new Vector3(side*.121f, .012f, -.025f);
            westArm.localRotation = SupportJournal(-1,westArm,westRest,Support(-1));
            // Hold the lower corner, lift at the outer edge and let go before
            // the sheet reaches the left hand.
            float reach = Mathf.Sin(Mathf.PI*Ease(Mathf.InverseLerp(0,.78f,turn)));
            var contact = Support(1)+new Vector3(.018f,.093f,-.032f)*reach;
            eastArm.localRotation = SupportJournal(1,eastArm,eastRest,contact);
            guideLeaf.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(43,137,turn));
            guideLeaf.gameObject.SetActive(turn>0 && turn<1);
        }

        private void AnimateDocent(bool visible)
        {
            if(!iris) return;
            if(guideBook && guideBook.gameObject.activeSelf && (visible || modal || seated || seatMoving || handlingBook || !guided || cleanShot || reducedMotion))
                guideBook.gameObject.SetActive(false);
            visible=visible && guided && destination!=Stop.None && trail.Count>=2;
            if(!visible)
            {
                if(!cleanShot && guided && !modal && !handlingBook && !seatMoving && !seated &&
                    destination==Stop.None && bookObjects.Count>0 && !reducedMotion)
                {
                    var target=bookObjects[Mathf.Clamp(lastRead,0,bookObjects.Count-1)].transform;
                    var spot=target.position-target.forward*.68f+Vector3.up*.23f
                        +Vector3.right*(target.position.x<0?.49f:-.49f);
                    float distance=Vector3.Distance(view.transform.position,spot);
                    if(distance>1.25f && distance<6 && !Physics.CheckSphere(spot,.14f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    {
                        BrowseShelf(target,spot);
                        return;
                    }
                }
                iris.gameObject.SetActive(false);return;
            }
            var now=Time.unscaledTime;
            var dt = Mathf.Min(Time.unscaledDeltaTime, .08f);
            if(!iris.gameObject.activeSelf)
            {
                iris.position=guidePoint;
                iris.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(guidePoint-view.transform.position,Vector3.up).normalized
                    +Vector3.forward*.001f);
                iris.gameObject.SetActive(true);
                guideScale=0;
                relocating=false;
                waveTime=now;
            }
            Vector3 delta=guidePoint-iris.position;
            float gap=delta.magnitude;
            if(gap>4.5f || (gap>.28f && Physics.SphereCast(iris.position,.11f,delta.normalized,out var wall,
                gap,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !wall.transform.IsChildOf(player.transform)))
                relocating=true;
            guideScale=Mathf.MoveTowards(guideScale,relocating ? 0 : .89f,dt*5.1f);
            if(relocating && guideScale<.02f){iris.position=guidePoint;relocating=false;}
            if(!relocating && Vector3.Distance(player.transform.position,iris.position)<5)
            {
                moveGuide=gap>.14f;
                var hover=reducedMotion ? 0f : Mathf.Sin(now*2.7f)*.026f;
                iris.position=Vector3.MoveTowards(iris.position,guidePoint+Vector3.up*hover,dt*Mathf.Min(3.8f,gap*6+.08f));
            }
            Vector3 toPlayer=view.transform.position-iris.position;
            float nearFade=Mathf.Clamp01((toPlayer.magnitude-.46f)*2.8f);
            iris.localScale=Vector3.one*guideScale*nearFade;
            var look=Vector3.ProjectOnPlane(moveGuide && goalDistance>3 ? guideAim-iris.position : toPlayer,Vector3.up);
            if(look.sqrMagnitude>.0001f)
                iris.rotation=Quaternion.Slerp(iris.rotation,Quaternion.LookRotation(-look),1-Mathf.Exp(-dt*6.4f));
            float beat=reducedMotion ? 0:Mathf.Sin(now*2.7f);
            float pitch=Mathf.Clamp(toPlayer.y*8,-12,12);
            float turnToPlayer=Mathf.Clamp(Vector3.SignedAngle(-iris.forward,Vector3.ProjectOnPlane(toPlayer,Vector3.up),Vector3.up),-36,36);
            float lookBack=moveGuide && !reducedMotion ? Ease(Mathf.InverseLerp(.47f,.93f,Mathf.Sin((now-departure)*1.86f))) : 0;
            glance=Mathf.Lerp(glance,turnToPlayer*lookBack,1-Mathf.Exp(-dt*7));
            visor.localRotation=Quaternion.Euler(pitch+beat*2-5*gesture,glance+beat*4,beat*2)*headRest;
            float side=Vector3.Dot(iris.right,guideAim-iris.position);
            float greeting = now-waveTime;
            float wave = reducedMotion ? 0 : (110+Mathf.Sin(greeting*9)*17)
                * Ease(greeting/.28f) * (1-Ease(Mathf.InverseLerp(1.19f,1.67f,greeting)));
            bool point=goalDistance<3.6f && !moveGuide;
            gesture=Mathf.MoveTowards(gesture,point?1:0,dt*3.8f);
            float lift=68+Mathf.Clamp((guideAim.y-iris.position.y)*22,-22,20);
            float left=4+(side<0 ? lift*Ease(gesture) : 0);
            float right=4+(side>=0 ? lift*Ease(gesture) : 0);
            float follow=1-Mathf.Exp(-dt*9);
            westArm.localRotation=Quaternion.Slerp(westArm.localRotation,Quaternion.Euler(12+beat*4,0,-left)*westRest,follow);
            eastArm.localRotation=Quaternion.Slerp(eastArm.localRotation,Quaternion.Euler(16-beat*4,0,Mathf.Max(right,wave))*eastRest,follow);
        }
    }
}
