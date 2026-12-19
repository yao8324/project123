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

        private void AnimateDocent(bool visible)
        {
            if(!iris) return;
            visible=visible && guided && destination!=Stop.None && trail.Count>=2;
            if(!visible)
            {
                if(!cleanShot && guided && !modal && !handlingBook && !seatMoving && !seated &&
                    destination==Stop.None && bookObjects.Count>0 && !reducedMotion)
                {
                    var target=bookObjects[Mathf.Clamp(lastRead,0,bookObjects.Count-1)].transform;
                    var spot=target.position+(-target.forward)*.68f+Vector3.up*.23f;
                    float distance=Vector3.Distance(view.transform.position,spot);
                    if(distance>1.25f && distance<6 && !Physics.CheckSphere(spot,.14f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    {
                        iris.gameObject.SetActive(true);
                        iris.position=spot+Vector3.up*Mathf.Sin(Time.unscaledTime*1.7f)*.026f;
                        iris.rotation=Quaternion.LookRotation(target.position-iris.position);
                        iris.localScale=Vector3.one*.74f;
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
            visor.localRotation=Quaternion.Euler(pitch+beat*2,beat*5,beat*2)*headRest;
            float side=Vector3.Dot(iris.right,guideAim-iris.position);
            float wave=!reducedMotion && now-waveTime<1.55f ? 110+Mathf.Sin((now-waveTime)*9)*17 : 0;
            bool point=goalDistance<3.6f && !moveGuide;
            float left=point && side<0 ? 72 : 4;
            float right=point && side>=0 ? 72 : 4;
            westArm.localRotation=Quaternion.Slerp(westArm.localRotation,Quaternion.Euler(12+beat*4,0,-left)*westRest,dt*8);
            eastArm.localRotation=Quaternion.Slerp(eastArm.localRotation,Quaternion.Euler(16-beat*4,0,Mathf.Max(right,wave))*eastRest,dt*8);
        }
    }
}
