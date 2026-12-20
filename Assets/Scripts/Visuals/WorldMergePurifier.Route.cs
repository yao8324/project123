using UnityEngine;
using UnityEngine.AI;

namespace ArcaneArchive.Visuals
{
    public sealed partial class WorldMergePurifier
    {
        ArchiveShelfGuide directionMark;
        NavMeshPath walkingPath;
        float nextRoute;
        int lastShelf=-1;
        Vector3[] shelfPath;

        void ShowShelfRoute(int index)
        {
            if (index<0 || shelfVisuals==null || index>=shelfVisuals.Length || shelfVisuals[index]==null)
            {
                if(directionMark)directionMark.gameObject.SetActive(false);
                lastShelf=-1;
                return;
            }
            Vector3 start=player.transform.position;
            var body=shelfVisuals[index].body;
            // Stop the trail in the aisle, clear of the cabinet and the player's capsule.
            Vector3 end=body.transform.TransformPoint(0f,0f,body.center.z+body.size.z*.5f+.55f);
            end.y=start.y;
            if(!directionMark)
            {
                var marker=new GameObject("Drifting cinders");
                marker.transform.SetParent(worldRoot.transform,false);
                directionMark=marker.AddComponent<ArchiveShelfGuide>();
                directionMark.Initialize();
                walkingPath=new NavMeshPath();
            }
            if(index!=lastShelf || Time.unscaledTime>=nextRoute)
            {
                lastShelf=index;
                nextRoute=Time.unscaledTime+.24f;
                shelfPath=null;
                if(NavMesh.SamplePosition(start,out var a,1.5f,NavMesh.AllAreas) &&
                   NavMesh.SamplePosition(end,out var b,2f,NavMesh.AllAreas) &&
                   NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,walkingPath) &&
                   walkingPath.status==NavMeshPathStatus.PathComplete)
                {
                    shelfPath=walkingPath.corners;
                }
                else if(!Physics.Linecast(start+Vector3.up,end+Vector3.up,out var hit,~0,QueryTriggerInteraction.Ignore)
                         || (hit.point-end).sqrMagnitude<=2.25f)
                    shelfPath=new[]{start,end};
            }
            bool show=shelfPath!=null && shelfPath.Length>1 && (end-start).sqrMagnitude>2.25f;
            directionMark.gameObject.SetActive(show);
            if(show) directionMark.Present(shelfPath);
        }
    }
}
