using System.Collections.Generic;
using UnityEngine;
using ArcaneArchive.Core;

namespace ArcaneArchive.Visuals
{
    public sealed partial class SealRepairCinematic
    {
        readonly Mesh[] inlays = new Mesh[10];
        readonly LineRenderer[] streaks = new LineRenderer[12];
        Material gilt;

        static Vector3 Dial(float r,float a,float z)
        {
            a*=Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);
        }

        // Group all engraving on each moving slab into one mesh.
        void BuildDial()
        {
            gilt=Lit(new Color(.94f,.59f,.22f),.48f);
            var vertices=new List<Vector3>();
            var indices=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int k=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
                indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                indices.Add(k);indices.Add(k+2);indices.Add(k+3);
            }
            void ArcStrip(float r,float w,float start,float end,float z)
            {
                int n=Mathf.Max(1,Mathf.CeilToInt((end-start)/3));
                for(int j=0;j<n;j++)
                {
                    float a=Mathf.Lerp(start,end,j/(float)n),b=Mathf.Lerp(start,end,(j+1f)/n);
                    Quad(Dial(r-w,a,z),Dial(r,a,z),Dial(r,b,z),Dial(r-w,b,z));
                }
            }
            void Attach(int index,Transform parent)
            {
                var holder=new GameObject("Clock inlay",typeof(MeshFilter),typeof(MeshRenderer));
                holder.transform.SetParent(parent,false);
                var mesh=inlays[index]=new Mesh{name="Chased brass"};
                mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
                holder.GetComponent<MeshFilter>().sharedMesh=mesh;
                holder.GetComponent<MeshRenderer>().sharedMaterial=gilt;
                vertices.Clear();indices.Clear();
            }
            for(int i=0;i<8;i++)
            {
                float start=i*45+3;
                ArcStrip(1,.018f,start,start+39,.008f);
                ArcStrip(.966f,.006f,start,start+39,.008f);
                ArcStrip(.666f,.015f,start,start+39,.008f);
                for(int j=0;j<9;j++)
                {
                    float a=start+1.5f+j*4.5f;
                    ArcStrip(.97f,j%4==0?.049f:.023f,a-.42f,a+.42f,.009f);
                }
                for(int j=0;j<2;j++)
                {
                    float a=start+j*39;
                    Quad(Dial(.706f,a,.013f),Dial(.816f,a-1.25f,.013f),
                         Dial(.924f,a,.013f),Dial(.816f,a+1.25f,.013f));
                }
                Attach(i,segments[i]);
            }
            // Split dial markings on the same fault line as the stone core.
            const float front=-.065f;
            for(int side=0;side<2;side++)
            {
                for(int j=0;j<240;j++)
                {
                    float a=j*1.5f;
                    bool Own(float radius)
                    {
                        var p=Dial(radius,a,front);
                        float split=0;
                        for(int e=1;e<Seam.Length;e++)
                        {
                            if(p.y<Seam[e].y)continue;
                            var from=Seam[e-1];var to=Seam[e];
                            split=Mathf.Lerp(from.x,to.x,Mathf.InverseLerp(from.y,to.y,p.y));break;
                        }
                        return side==0?p.x<split:p.x>=split;
                    }
                    if(Own(.584f))ArcStrip(.59f,.012f,a,a+1.5f,front);
                    if(Own(.463f))ArcStrip(.47f,.007f,a,a+1.5f,front);
                    if(Own(.289f))ArcStrip(.292f,.009f,a,a+1.5f,front);
                    if(j%4==0 && Own(.53f))
                        ArcStrip(.565f,j%20==0?.08f:.033f,a-.72f,a+.72f,front);
                    if(j%10==0 && Own(.36f))
                        Quad(Dial(.292f,a,front),Dial(.337f,a-3,front),Dial(j%30==0?.454f:.40f,a,front),Dial(.337f,a+3,front));
                    if(Own(.177f))ArcStrip(.182f,.012f,a,a+1.5f,front);
                }
                Attach(8+side,halves[side]);
            }
            for(int i=0;i<streaks.Length;i++)
            {
                var line=streaks[i]=Trace(transform,.007f);
                line.sharedMaterial=repair?litGlyph:fractureLight;
                line.positionCount=2;
                line.endWidth=.001f;
            }
        }

        void Pulse(float time)
        {
            for(int i=0;i<streaks.Length;i++)
            {
                float u=(time-(repair?.63f:.42f)-i%4*.02f)*4.8f;
                var trace=streaks[i];
                trace.enabled=!WorldMergeSettings.ReducedMotion && u>0 && u<1;
                if(!trace.enabled)continue;
                float a=i*137.51f;
                float r=Mathf.Lerp(.12f,1.33f,repair?1-u:u);
                trace.SetPosition(0,Dial(r,a,.21f));
                trace.SetPosition(1,Dial(r+(repair?1:-1)*.18f*Mathf.Sin(u*Mathf.PI),a,.21f));
            }
        }
    }
}
