using System.Collections.Generic;
using UnityEngine;

namespace ArcaneArchive.UI
{
    // One grid per storey, made from the same boxes that the visitor actually collides with.
    // Flood only when a destination changes. Following a route is a lookup plus visibility tests.
    internal sealed class ArchiveNavigator
    {
        private const float Step=.25f;
        private readonly int width, depth;
        private readonly float left, front, upper;
        private readonly byte[][] tiles;
        private readonly int[][] links;
        private readonly int[] queue;
        private readonly Bounds ramp;
        private readonly Vector3 bottom, top;
        private readonly List<int> trace=new();
        public float Upper => upper;

        public ArchiveNavigator(Transform root, Transform stairs)
        {
            var boxes=root.GetComponentsInChildren<BoxCollider>();
            var bounds=stairs.GetComponent<BoxCollider>();
            ramp=bounds.bounds;
            var half=stairs.forward*bounds.size.z*.5f;
            upper=Mathf.Round((stairs.position+half).y*10f)/10f;
            bottom=new Vector3(ramp.center.x,0,(stairs.position-half).z-.42f);
            top=new Vector3(ramp.center.x,upper,(stairs.position+half).z+.54f);
            Bounds extent=ramp;
            foreach(var box in boxes) extent.Encapsulate(box.bounds);
            left=extent.min.x-Step;
            front=extent.min.z-Step;
            width=Mathf.CeilToInt(extent.size.x/Step)+3;
            depth=Mathf.CeilToInt(extent.size.z/Step)+3;
            int n=width*depth;
            tiles=new[]{new byte[n],new byte[n]};
            links=new[]{new int[n],new int[n]};
            queue=new int[n];
            for(int floor=0;floor<2;floor++)
            {
                float y=floor*upper;
                foreach(var box in boxes)
                    if(box!=bounds && Mathf.Abs(box.bounds.max.y-y)<.045f && box.bounds.size.x>2f)
                        Paint(floor,box.bounds,0,1);
                foreach(var box in boxes)
                {
                    var b=box.bounds;
                    if(box==bounds || b.max.y<y+.12f || b.min.y>y+1.8f) continue;
                    Paint(floor,b,.33f,0);
                }
                if(floor==0) Paint(floor,ramp,.02f,0);
            }
        }

        private void Paint(int f,Bounds b,float outside,byte value)
        {
            int l=Mathf.Max(0,Mathf.CeilToInt((b.min.x-left-outside)/Step));
            int r=Mathf.Min(width-1,Mathf.FloorToInt((b.max.x-left+outside)/Step));
            int a=Mathf.Max(0,Mathf.CeilToInt((b.min.z-front-outside)/Step));
            int z=Mathf.Min(depth-1,Mathf.FloorToInt((b.max.z-front+outside)/Step));
            for(int j=a;j<=z;j++) for(int i=l;i<=r;i++) tiles[f][i+j*width]=value;
        }

        private int Cell(Vector3 p)
        {
            int i=Mathf.RoundToInt((p.x-left)/Step),j=Mathf.RoundToInt((p.z-front)/Step);
            return i<0 || i>=width || j<0 || j>=depth ? -1 : i+j*width;
        }
        private Vector3 At(int i,int floor)=>new(left+i%width*Step,upper*floor,front+i/width*Step);
        public bool Walkable(Vector3 p,int f)
        {
            int i=Cell(p);
            return i>=0 && tiles[f][i]!=0;
        }
        public bool OnStair(Vector3 p) => Mathf.Abs(p.x-ramp.center.x)<ramp.extents.x &&
            p.z>=ramp.min.z && p.z<=ramp.max.z;

        private int Nearest(Vector3 p,int f,bool reachable)
        {
            int cell=Cell(p);
            if(cell>=0 && tiles[f][cell]!=0 && (!reachable || links[f][cell]>=0)) return cell;
            int best=-1;
            float distance=4f;
            for(int i=0;i<tiles[f].Length;i++)
            {
                if(tiles[f][i]==0 || (reachable && links[f][i]<0)) continue;
                float d=(At(i,f)-p).sqrMagnitude;
                if(d<distance){ distance=d;best=i; }
            }
            return best;
        }

        private void Flood(int target,int f)
        {
            int[] path=links[f];
            System.Array.Fill(path,-1);
            int count=0;
            queue[count++]=target;
            path[target]=target;
            for(int n=0;n<count;n++)
            {
                int cell=queue[n];
                void Visit(int next)
                {
                    if(next<0 || next>=path.Length || path[next]>=0 || tiles[f][next]==0) return;
                    path[next]=cell;
                    queue[count++]=next;
                }
                if(cell%width!=0) Visit(cell-1);
                if(cell%width<width-1) Visit(cell+1);
                Visit(cell-width);
                Visit(cell+width);
            }
        }

        private bool Clear(int a,int b,int f)
        {
            Vector3 p=At(a,f),q=At(b,f);
            int steps=Mathf.CeilToInt((p-q).magnitude/(Step*.45f));
            for(int i=1;i<steps;i++) if(!Walkable(Vector3.Lerp(p,q,(float)i/steps),f)) return false;
            return true;
        }

        private readonly int[] cached={-1,-1};
        private void Across(Vector3 start,Vector3 end,int f,List<Vector3> points)
        {
            int to=Nearest(end,f,false);
            if(to<0)return;
            if(cached[f]!=to){ Flood(to,f); cached[f]=to; }
            int index=Nearest(start,f,true);
            if(index<0)return;
            trace.Clear();
            while(index!=to){ trace.Add(index); index=links[f][index]; }
            trace.Add(to);
            for(int i=0;i<trace.Count-1;)
            {
                int last=trace.Count-1;
                while(last>i+1 && !Clear(trace[i],trace[last],f))last--;
                points.Add(At(trace[last],f));
                i=last;
            }
            if(trace.Count==1)points.Add(At(to,f));
        }

        public void Build(Vector3 from,Vector3 target,List<Vector3> path)
        {
            path.Clear();
            int f=from.y>upper*.5f?1:0;
            int dest=target.y>upper*.5f?1:0;
            bool on=OnStair(from);
            from.y=on ? Mathf.InverseLerp(ramp.min.z,ramp.max.z,from.z)*upper : f*upper;
            path.Add(from);
            if(on || f!=dest)
            {
                var entry=dest==1?bottom:top;
                var exit=dest==1?top:bottom;
                if(!on) Across(from,entry,f,path);
                var low=new Vector3(ramp.center.x,0,ramp.min.z);
                var high=new Vector3(ramp.center.x,upper,ramp.max.z);
                if(!on)path.Add(dest==1?low:high);
                path.Add(dest==1?high:low);
                path.Add(exit);
                from=exit;
            }
            Across(from,target,dest,path);
        }
    }
}
