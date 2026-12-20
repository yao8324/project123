using System.Collections.Generic;
using ArcaneArchive.Interaction;
using UnityEngine;
using UnityEngine.AI;

namespace ArcaneArchive.Core
{
    // Walking on the level hall floor. Baked routes may predate the lecterns and relays.
    // Sweep the player's footprint, including around a corner, before accepting any leg.
    internal sealed class HallRoute
    {
        const float Radius = .276f, Step = .34f;
        const int Budget = 220;
        readonly RaycastHit[] hits = new RaycastHit[16];
        readonly Collider[] contacts = new Collider[16];
        readonly NavMeshPath path = new();
        readonly List<Vector3> points = new(18);
        readonly List<Vector2Int> open = new(128);
        readonly Dictionary<Vector2Int, Tile> cells = new(384);
        Transform player;
        struct Tile
        {
            public Vector3 feet;
            public Vector2Int previous;
            public float cost, score;
            public bool closed;
        }

        bool Solid(Collider c) => c && !c.transform.IsChildOf(player);

        bool Floor(Vector3 near, out Vector3 point)
        {
            point = near;
            int n = Physics.RaycastNonAlloc(near + Vector3.up*.30f, Vector3.down, hits, .72f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float highest = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                var hit = hits[i];
                if (!Solid(hit.collider) || hit.normal.y < .72f || hit.point.y <= highest) continue;
                highest = hit.point.y;
                point = hit.point;
            }
            return !float.IsNegativeInfinity(highest);
        }

        bool CanStand(Vector3 at)
        {
            int count = Physics.OverlapCapsuleNonAlloc(at+Vector3.up*.37f, at+Vector3.up*1.43f, Radius,
                contacts, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (Solid(contacts[i])) return false;
            return count < contacts.Length;
        }

        internal bool Clear(Vector3 from, Vector3 to)
        {
            var delta = to - from;
            float length = delta.magnitude;
            if (length < .015f) return true;
            int count = Physics.CapsuleCastNonAlloc(from+Vector3.up*.37f, from+Vector3.up*1.43f,
                Radius, delta/length, hits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++) if (Solid(hits[i].collider)) return false;
            // Shortcutting across gaps or a different floor is forbidden.
            for (float d = .32f; d < length-.05f; d += .32f)
            {
                Vector3 sample = from + delta * (d/length);
                if (!Floor(sample, out var foot) || Mathf.Abs(sample.y-foot.y) > .18f) return false;
            }
            return true;
        }

        bool Baked(Vector3 start, Vector3 end)
        {
            if (!NavMesh.SamplePosition(start, out var a, .7f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(end, out var b, .7f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path) ||
                path.status != NavMeshPathStatus.PathComplete) return false;
            var previous = start;
            foreach (var corner in path.corners)
            {
                if (!Floor(corner,out var next) || !CanStand(next) || !Clear(previous,next)) return false;
                if ((previous-next).sqrMagnitude < .01f) continue;
                points.Add(next);
                previous = next;
            }
            if (!Clear(previous,end)) return false;
            points.Add(end);
            return true;
        }

        // Bounded A* is only needed if a static route is absent or obstructed.
        bool Detour(Vector3 start, Vector3 end)
        {
            open.Clear();
            cells.Clear();
            cells.Add(Vector2Int.zero,new Tile { feet=start });
            open.Add(Vector2Int.zero);
            for (int step = 0; step < Budget && open.Count != 0; step++)
            {
                int best = 0;
                float score = cells[open[0]].score;
                for (int i = 1; i < open.Count; i++)
                {
                    float other = cells[open[i]].score;
                    if (other < score) { best = i; score = other; }
                }
                var key = open[best];
                open[best] = open[^1];
                open.RemoveAt(open.Count - 1);
                var tile = cells[key];
                tile.closed = true;
                cells[key] = tile;
                if (key != Vector2Int.zero && Clear(tile.feet,end))
                {
                    points.Clear();
                    points.Add(end);
                    do
                    {
                        points.Add(cells[key].feet);
                        key = cells[key].previous;
                    } while (key != Vector2Int.zero);
                    points.Add(start);
                    points.Reverse();
                    for (int i = 0; i < points.Count-2; i++)
                    {
                        int far = points.Count-1;
                        while (far > i+1 && !Clear(points[i],points[far])) far--;
                        if (far > i+1) points.RemoveRange(i+1,far-i-1);
                    }
                    return true;
                }
                for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0) continue;
                    var id = key + new Vector2Int(x,z);
                    float cost = tile.cost + (x*z == 0 ? Step : Step*1.414214f);
                    bool exists = cells.TryGetValue(id,out var next);
                    if (exists && (next.closed || next.cost <= cost)) continue;
                    if (!exists && (!Floor(start + new Vector3(id.x*Step,0,id.y*Step),out next.feet) || !CanStand(next.feet)))
                    {
                        next.closed = true;
                        cells[id] = next;
                        continue;
                    }
                    if (!Clear(tile.feet,next.feet)) continue;
                    next.cost = cost;
                    next.score = cost + Vector3.Distance(next.feet,end);
                    next.previous = key;
                    cells[id] = next;
                    if (!exists) open.Add(id);
                }
            }
            return false;
        }

        internal List<Vector3> Build(Transform walker, Transform target, Vector3 focus, bool shelf)
        {
            points.Clear();
            player = walker;
            if (!walker || !target || !Floor(walker.position, out var start)) return points;
            Vector3 centre = target.position;
            centre.y = start.y;
            var outward = shelf ? target.forward : Vector3.ProjectOnPlane(start-centre, Vector3.up).normalized;
            if (outward.sqrMagnitude < .5f) outward = target.forward;
            // The approach belongs in the aisle, not in a lectern or inside the table.
            for (int i = 0; i < (shelf ? 7 : 12); i++)
            {
                float angle = ((i+1)/2) * (i%2 == 0 ? -1 : 1) * (shelf ? 15f : 30f);
                var axis = Quaternion.Euler(0,angle,0)*outward;
                Vector3 approach = centre + axis * (shelf ? 1.88f : 1.04f);
                if (!Floor(approach,out var end) || !CanStand(end) ||
                    !InteractionSight.IsClear(walker,end+Vector3.up*1.46f,focus,target)) continue;
                points.Add(start);
                if (Clear(start,end)) { points.Add(end); return points; }
                if (Baked(start,end) || Detour(start,end)) return points;
                points.Clear();
                break; // Never substitute a straight line through a wall.
            }
            return points;
        }
    }
}
