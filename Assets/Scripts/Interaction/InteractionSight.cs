using UnityEngine;

namespace ArcaneArchive.Interaction
{
    internal static class InteractionSight
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[12];

        internal static bool IsClear(Transform observer, Vector3 origin, Vector3 destination, Transform owner = null)
        {
            if (!Physics.Linecast(origin, destination, out var first, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                return true;
            if (owner && first.collider.transform.IsChildOf(owner)) return true;
            if (!first.collider.transform.IsChildOf(observer)) return false;

            Vector3 delta = destination - origin;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, Hits, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == Hits.Length)
            {
                var all = Physics.RaycastAll(origin, delta.normalized, delta.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                return NoObstruction(all, all.Length, observer, owner);
            }
            return NoObstruction(Hits, count, observer, owner);
        }

        private static bool NoObstruction(RaycastHit[] hits, int count, Transform observer, Transform owner)
        {
            for (int i = 0; i < count; i++)
            {
                Transform hit = hits[i].collider.transform;
                if (!hit.IsChildOf(observer) && (!owner || !hit.IsChildOf(owner))) return false;
            }
            return true;
        }
    }
}
