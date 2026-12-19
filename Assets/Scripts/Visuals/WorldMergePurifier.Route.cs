using UnityEngine;
using UnityEngine.AI;

namespace ArcaneArchive.Visuals
{
    public sealed partial class WorldMergePurifier
    {
        LineRenderer directionMark;
        NavMeshPath walkingPath;
        float nextRoute;
        int lastShelf=-1;
        Vector3 nextCorner;

        void ShowShelfRoute(int index)
        {
            if (index<0 || shelfVisuals==null || index>=shelfVisuals.Length || shelfVisuals[index]==null)
            {
                if(directionMark)directionMark.enabled=false;
                lastShelf=-1;
                return;
            }
            var eye=view.transform;
            Vector3 start=player.transform.position;
            Vector3 end=shelfVisuals[index].root.transform.position;
            end.y=start.y;
            if(!directionMark)
            {
                var marker=new GameObject("Inlaid direction");
                marker.transform.SetParent(worldRoot.transform,false);
                directionMark=marker.AddComponent<LineRenderer>();
                directionMark.sharedMaterial=Own(new Material(Shader.Find("Universal Render Pipeline/Unlit")){color=new Color(.97f,.69f,.23f)});
                directionMark.positionCount=3;
                directionMark.startWidth=directionMark.endWidth=.024f;
                directionMark.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                walkingPath=new NavMeshPath();
            }
            if(index!=lastShelf || Time.unscaledTime>=nextRoute)
            {
                lastShelf=index;
                nextRoute=Time.unscaledTime+.24f;
                nextCorner=end;
                if(NavMesh.SamplePosition(start,out var a,1.5f,NavMesh.AllAreas) &&
                   NavMesh.SamplePosition(end,out var b,2f,NavMesh.AllAreas) &&
                   NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,walkingPath) &&
                   walkingPath.status==NavMeshPathStatus.PathComplete)
                {
                    var points=walkingPath.corners;
                    for(int i=1;i<points.Length;i++)
                        if((points[i]-start).sqrMagnitude>.22f){nextCorner=points[i];break;}
                }
                else if(Physics.Linecast(start+Vector3.up,end+Vector3.up,out var hit,~0,QueryTriggerInteraction.Ignore)
                    && (hit.point-end).sqrMagnitude>2.25f) nextCorner=start;
            }
            Vector3 delta=Vector3.ProjectOnPlane(nextCorner-start,Vector3.up);
            directionMark.enabled=delta.sqrMagnitude>.015f && (end-start).sqrMagnitude>2.25f;
            if(!directionMark.enabled)return;
            Vector3 forward=Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized;
            Vector3 side=Vector3.Cross(Vector3.up,forward);
            Vector3 travel=delta.normalized;
            // Project only the next turn onto a small compass chevron below the sightline.
            Vector3 pos=eye.position+eye.forward*.85f-eye.up*.19f;
            Vector3 axis=eye.right*Vector3.Dot(side,travel)+eye.up*Vector3.Dot(forward,travel);
            Vector3 cross=Vector3.Cross(axis,eye.forward);
            directionMark.startWidth=directionMark.endWidth=.0045f;
            directionMark.SetPosition(0,pos-axis*.006f+cross*.013f);
            directionMark.SetPosition(1,pos+axis*.007f);
            directionMark.SetPosition(2,pos-axis*.006f-cross*.013f);
        }
    }
}
