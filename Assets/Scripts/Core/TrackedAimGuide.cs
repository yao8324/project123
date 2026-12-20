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
        int readingFrame = -1;
        internal static void Reading(Camera camera)
        {
            if (camera) For(camera).readingFrame = Time.frameCount;
        }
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
        HallRoute hall;
        Transform marked;
        List<Vector3> legs;
        float nextWalk;
        Vector3 lastStart;

        internal static void Station(Camera camera, Transform player, Transform station, Vector3 focus, bool reachable)
        {
            if (!camera || !station) return;
            var guide = For(camera);
            var ray = guide.ray;
            if (reachable)
            {
                if (AimedAtStation(ray,focus))
                    Target(camera,ray.GetPoint(Vector3.Dot(focus-ray.origin,ray.direction)),true);
                return;
            }
            if (Vector3.ProjectOnPlane(focus-player.position,Vector3.up).sqrMagnitude < 1.44f) return;
            guide.DrawWalk(player,station,focus);
        }

        void DrawWalk(Transform player, Transform station, Vector3 focus)
        {
            if (marked != station || Time.unscaledTime >= nextWalk || (player.position-lastStart).sqrMagnitude > .64f)
            {
                marked = station;
                lastStart = player.position;
                hall ??= new HallRoute();
                legs = hall.Build(player,station,focus,false);
                nextWalk = Time.unscaledTime + (legs.Count > 1 ? .22f : .55f);
            }
            if (legs == null || legs.Count < 2) return;
            routeFrame = Time.frameCount;
            int count = legs.Count;
            route.positionCount = count + 3;
            var lift = Vector3.up * .067f;
            var start = player.position;
            start.y = legs[0].y;
            if ((start-legs[0]).sqrMagnitude > .01f && !hall.Clear(start,legs[1])) start = legs[0];
            route.SetPosition(0,Vector3.MoveTowards(start,legs[1],.38f)+lift);
            for (int i = 1; i < count; i++) route.SetPosition(i,legs[i]+lift);
            // Rise in the aisle first. The last span then clears the table or well rim.
            var last = legs[count-1]+lift;
            var top = focus + Vector3.up*.105f;
            var outside = Vector3.ProjectOnPlane(last-focus,Vector3.up).normalized;
            route.SetPosition(count,last+Vector3.up*(top.y-last.y)*.66f);
            route.SetPosition(count+1,top+outside*.79f);
            route.SetPosition(count+2,top+outside*.15f);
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
            bool paper = readingFrame == Time.frameCount && !hot;
            beam.widthMultiplier = paper ? .0012f : hot ? .0042f : .0027f;
            beam.SetPosition(0,start);
            beam.SetPosition(1,stop);
            tip.widthMultiplier = paper ? .006f : hot ? .019f : .011f;
            tip.SetPosition(0,stop-head.right*.0006f);
            tip.SetPosition(1,stop+head.right*.0006f);
        }
        void OnDestroy(){if(rayInk)Destroy(rayInk);if(trailInk)Destroy(trailInk);}
    }
}
