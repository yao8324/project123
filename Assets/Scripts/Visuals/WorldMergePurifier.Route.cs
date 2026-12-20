using UnityEngine;
using ArcaneArchive.Core;

namespace ArcaneArchive.Visuals
{
    public sealed partial class WorldMergePurifier
    {
        ArchiveShelfGuide directionMark;
        HallRoute walkingPath;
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
            var body = shelfVisuals[index].body;
            if (!directionMark)
            {
                var marker = new GameObject("Drifting cinders");
                marker.transform.SetParent(worldRoot.transform,false);
                directionMark = marker.AddComponent<ArchiveShelfGuide>();
                directionMark.Initialize();
                walkingPath = new HallRoute();
            }
            if (index != lastShelf || Time.unscaledTime >= nextRoute)
            {
                lastShelf = index;
                nextRoute = Time.unscaledTime + .27f;
                var legs = walkingPath.Build(player.transform,body.transform,
                    body.transform.position+Vector3.up*1.15f,true);
                if (shelfPath == null || shelfPath.Length != legs.Count) shelfPath = new Vector3[legs.Count];
                legs.CopyTo(shelfPath);
            }
            bool show = shelfPath != null && shelfPath.Length > 1 &&
                (player.transform.position-shelfPath[^1]).sqrMagnitude > .81f;
            directionMark.gameObject.SetActive(show);
            if(show) directionMark.Present(shelfPath);
        }
    }
}
