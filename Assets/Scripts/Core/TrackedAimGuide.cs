using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcaneArchive.Core
{
    // A single ray follows the same sample used for selection. A panel hit takes
    // priority over a scene collider, including on the two halves of an open book.
    [DefaultExecutionOrder(10000)]
    internal sealed class TrackedAimGuide : MonoBehaviour
    {
        static readonly Color Idle=new Color32(86,211,226,255);
        static readonly Color Focus=new Color32(255,196,82,255);
        static readonly Color Click=new Color32(248,251,216,255);
        Camera eye;
        LineRenderer beam,tip,route;
        Material rayInk,trailInk;
        int sampleFrame=-1,hitFrame=-1,routeFrame=-1;
        Ray ray;
        Vector3 end;
        bool hot,held;
        readonly RaycastHit[] hits=new RaycastHit[16];

        static TrackedAimGuide For(Camera camera)
        {
            if(!camera.TryGetComponent(out TrackedAimGuide guide))
                guide=camera.gameObject.AddComponent<TrackedAimGuide>();
            return guide;
        }
        internal static void Aim(Camera camera,Ray pointer,bool pressed)
        {
            var guide=For(camera);
            guide.sampleFrame=Time.frameCount;
            guide.ray=pointer;
            guide.held=pressed;
        }
        internal static void Target(Camera camera,Vector3 point,bool active)
        {
            if(!TrackedView.Active || !camera)return;
            var guide=For(camera);
            if(guide.hitFrame==Time.frameCount && guide.hot && !active)return;
            guide.hitFrame=Time.frameCount;
            guide.end=point;
            guide.hot=active;
        }
        internal static bool AimedAtStation(Ray ray,Vector3 focus)
        {
            float along=Vector3.Dot(focus-ray.origin,ray.direction);
            return along>0 && (ray.GetPoint(along)-focus).sqrMagnitude<.40f*.40f;
        }
        internal static void Station(Camera camera,Vector3 feet,Vector3 focus,bool reachable)
        {
            if(!camera)return;
            var guide=For(camera);
            var ray=guide.ray;
            float along=Vector3.Dot(focus-ray.origin,ray.direction);
            if(reachable && AimedAtStation(ray,focus))
                Target(camera,ray.GetPoint(along),true);
            if(reachable)return;
            Vector3 flat=Vector3.ProjectOnPlane(focus-feet,Vector3.up);
            if(flat.magnitude<1.2f)return;
            guide.routeFrame=Time.frameCount;
            guide.route.positionCount=5;
            var floor=feet+Vector3.up*.06f;
            guide.route.SetPosition(0,floor+flat.normalized*.55f);
            // Lift the end toward the marker so it is still visible when looking straight ahead.
            var basePoint=floor+flat-flat.normalized*.54f;
            guide.route.SetPosition(1,basePoint);
            guide.route.SetPosition(2,basePoint+Vector3.up*.09f);
            guide.route.SetPosition(3,Vector3.Lerp(basePoint,focus,.68f)+Vector3.up*.10f);
            guide.route.SetPosition(4,Vector3.MoveTowards(focus,basePoint,.18f));
        }
        internal static void Route(Camera camera,List<Vector3> path,Func<Vector3,Vector3> project)
        {
            if(!camera || path.Count<2)return;
            var guide=For(camera);
            guide.routeFrame=Time.frameCount;
            guide.route.positionCount=path.Count;
            for(int i=0;i<path.Count;i++)guide.route.SetPosition(i,project(path[i]));
        }

        void Awake()
        {
            eye=GetComponent<Camera>();
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            rayInk=new Material(shader){color=Idle};
            trailInk=new Material(shader){color=Focus};
            beam=Line("Controller ray",rayInk,.003f);
            tip=Line("Aim point",rayInk,.014f);
            route=Line("Guide path",trailInk,.018f);
        }
        LineRenderer Line(string label,Material ink,float width)
        {
            var line=new GameObject(label,typeof(LineRenderer)).GetComponent<LineRenderer>();
            line.transform.SetParent(transform,false);
            line.enabled=false;
            line.sharedMaterial=ink;
            line.useWorldSpace=true;
            line.shadowCastingMode=ShadowCastingMode.Off;
            line.receiveShadows=false;
            line.positionCount=2;
            line.numCapVertices=6;
            line.numCornerVertices=4;
            line.widthMultiplier=width;
            return line;
        }

        void LateUpdate()
        {
            bool live=TrackedView.Active && eye && eye.isActiveAndEnabled;
            route.enabled=live && routeFrame==Time.frameCount;
            beam.enabled=tip.enabled=live && sampleFrame==Time.frameCount;
            if(!beam.enabled)return;
            if(hitFrame!=Time.frameCount)
            {
                hot=false;
                float distance=3.1f;
                int count=Physics.RaycastNonAlloc(ray,hits,distance,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)
                {
                    if(hits[i].collider is CharacterController || hits[i].transform.IsChildOf(eye.transform))continue;
                    distance=Mathf.Min(distance,hits[i].distance);
                }
                end=ray.GetPoint(distance);
            }
            var head=eye.transform;
            var start=ray.origin;
            // A centre-eye ray is invisible along the line of sight. Only offset its rendered tail.
            if((start-head.position).sqrMagnitude<.0121f)
                start=head.TransformPoint(new Vector3(.14f,-.135f,.24f));
            var stop=Vector3.MoveTowards(end,head.position,.009f);
            rayInk.color=held?Click:hot?Focus:Idle;
            beam.widthMultiplier=hot?.0042f:.0027f;
            beam.SetPosition(0,start);
            beam.SetPosition(1,stop);
            tip.widthMultiplier=hot?.019f:.011f;
            tip.SetPosition(0,stop-head.right*.0006f);
            tip.SetPosition(1,stop+head.right*.0006f);
        }
        void OnDestroy(){if(rayInk)Destroy(rayInk);if(trailInk)Destroy(trailInk);}
    }
}
