using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcaneArchive.Visuals
{
    // Additional fittings for the existing VeiledEye shield. Positions are
    // measured on its leather lining, in millimetres relative to the centre.
    internal sealed class VeiledEyeLiner : MonoBehaviour
    {
        Mesh fittings;

        internal static void Fit(Transform grip)
        {
            if (!grip || grip.GetComponentInChildren<VeiledEyeLiner>(true)) return;
            Material leather=null, gold=null;
            foreach (var part in grip.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (part.name=="VeiledEye | 12 Forearm strap") leather=part.sharedMaterial;
                if (part.name=="VeiledEye | 11 Rear metalwork") gold=part.sharedMaterial;
            }
            if (!leather || !gold) return;
            var go=new GameObject("VeiledEye | Liner binding",typeof(MeshFilter),typeof(MeshRenderer));
            go.layer=grip.gameObject.layer;
            go.transform.SetParent(grip,false);
            var detail=go.AddComponent<VeiledEyeLiner>();
            detail.fittings=new Builder().Build();
            go.GetComponent<MeshFilter>().sharedMesh=detail.fittings;
            var surface=go.GetComponent<MeshRenderer>();
            surface.shadowCastingMode=ShadowCastingMode.Off;
            surface.receiveShadows=false;
            surface.sharedMaterials=new[]{leather,gold};
        }

        void OnDestroy()
        {
            if (fittings) Destroy(fittings);
        }

        sealed class Builder
        {
            readonly List<Vector3> points=new(2800);
            readonly List<int> leather=new(3000), gold=new(6500);

            // A shallow compound curve fitted to the back of the original FBX.
            void Vertex(Vector2 at,float relief)
            {
                float x=at.x*.001f, y=at.y*.001f;
                float z=.106f-.482f*x*x-.235f*y*y+3.43f*x*x*y*y;
                points.Add(new Vector3(x-.083f,y,z-relief*.001f));
            }

            void Tri(List<int> surface,int a,int b,int c)
            {
                surface.Add(a);
                surface.Add(b);
                surface.Add(c);
            }

            // Sections form one continuous raised strip with bevelled edges.
            void Band(List<int> surface,float width,float h,params Vector2[] path)
            {
                for (int i=0;i<path.Length;i++)
                {
                    Vector2 along=path[Mathf.Min(i+1,path.Length-1)]-path[Mathf.Max(0,i-1)];
                    Vector2 side=new Vector2(-along.y,along.x).normalized*(width*.5f);
                    int n=points.Count;
                    Vertex(path[i]-side,h*.35f);
                    Vertex(path[i]-side*.62f,h);
                    Vertex(path[i]+side*.62f,h);
                    Vertex(path[i]+side,h*.35f);
                    if (i==0) continue;
                    for (int j=n;j<n+3;j++)
                    {
                        Tri(surface,j-4,j-3,j);
                        Tri(surface,j,j-3,j+1);
                    }
                }
            }

            void Stud(Vector2 p,float r)
            {
                const int sides=10;
                int hub=points.Count;
                Vertex(p,9);
                for (int i=0;i<sides;i++)
                {
                    float a=i*2*Mathf.PI/sides;
                    Vector2 radius=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                    Vertex(p+radius*.67f,8.4f);
                    Vertex(p+radius,3.7f);
                    int u=hub+1+2*i,v=hub+1+2*((i+1)%sides);
                    Tri(gold,hub,v,u);
                    Tri(gold,u,v,v+1);
                    Tri(gold,u,v+1,u+1);
                }
            }

            void BindSide(float side)
            {
                Vector2 At(float x,float y)=>new Vector2(side*x,y);
                var edge=new[]{At(0,245),At(34,226),At(80,211),At(121,204),At(163,203),
                    At(178,198),At(184,180),At(182,131),At(178,78),At(173,22),At(165,-32),
                    At(153,-82),At(135,-125),At(111,-160),At(81,-189),At(44,-219),At(0,-243)};
                Band(leather,12,5.4f,edge);
                for(int i=1;i<edge.Length;i++)
                {
                    if (i%2==0 && (side>0 || i<edge.Length-1)) Stud(edge[i],4.5f);
                    var a=edge[i-1]*.948f;
                    var b=edge[i]*.948f;
                    int count=Mathf.Max(1,Mathf.RoundToInt(Vector2.Distance(a,b)/11));
                    for(int k=0;k<count;k++)
                        Band(gold,1.35f,3.5f,Vector2.Lerp(a,b,(k+.12f)/count),Vector2.Lerp(a,b,(k+.74f)/count));
                }

                // Backing tabs take the load from both strap mounts to the rim.
                foreach (int sign in new[]{-1,1})
                {
                    Vector2 end=At(82,sign*80);
                    Band(leather,24,5.1f,At(128,sign*166),At(106,sign*136),At(89,sign*103),end);
                    Band(gold,2.3f,6.7f,At(121,sign*154),At(106,sign*136),At(94,sign*113));
                    Stud(At(127,sign*165),5.8f);
                    Stud(At(89,sign*103),4.7f);
                }

                // Echo the almond-shaped seal on the outer boss.
                Band(gold,2.3f,4,At(0,172),At(16,170),At(35,162),At(51,151),
                    At(35,142),At(16,134),At(0,132));
                Band(gold,2,4,At(0,170),At(9,152),At(0,134));
                Band(gold,1.8f,4,At(18,180),At(29,186),At(54,192),At(79,192));
                Band(gold,1.7f,4,At(14,123),At(29,111),At(37,94));
                Stud(At(51,151),3.2f);
            }

            internal Mesh Build()
            {
                BindSide(-1);
                BindSide(1);
                Stud(new Vector2(0,152),4);
                Stud(new Vector2(0,245),4.5f);
                Band(gold,2,4,new Vector2(0,231),new Vector2(0,184));
                Band(gold,2,4,new Vector2(0,123),new Vector2(0,101));
                var mesh=new Mesh{name="VeiledEye | Riveted leather and inlay"};
                mesh.SetVertices(points);
                mesh.subMeshCount=2;
                mesh.SetTriangles(leather,0);
                mesh.SetTriangles(gold,1);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
