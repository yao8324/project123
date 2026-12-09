using System.Collections.Generic;
using UnityEngine;

namespace ArcaneArchive.Visuals
{
    public sealed partial class SealRepairCinematic
    {
        static readonly Vector3[] Seam =
        {
            new(-.26f,.91f,.06f),new(-.05f,.70f,.06f),new(-.19f,.48f,.06f),
            new(.18f,.27f,.06f),new(.02f,.03f,.06f),new(.34f,-.20f,.06f),
            new(.19f,-.43f,.06f),new(-.08f,-.63f,.06f),new(.14f,-.91f,.06f)
        };
        readonly Transform[] halves=new Transform[2];
        readonly Mesh[] coreMeshes=new Mesh[2];
        readonly Transform[] debris=new Transform[22];
        Material vaultMaterial;
        Light fractureLamp;

        static Material Lit(Color color,float metallic)
        {
            var material=new Material(Shader.Find("Universal Render Pipeline/Lit")) {color=color};
            material.SetFloat("_Metallic",metallic);
            material.SetFloat("_Smoothness",.23f);
            return material;
        }

        void BuildVault()
        {
            vaultMaterial=new Material(stone){color=new Color(.235f,.212f,.19f)};
            Primitive("Vault floor",PrimitiveType.Cube,transform,new Vector3(0,-1.43f,1.9f),
                new Vector3(8,.15f,8),Quaternion.identity,vaultMaterial);
            Primitive("Vault rear wall",PrimitiveType.Cube,transform,new Vector3(0,.04f,-1.7f),
                new Vector3(8,3.2f,.24f),Quaternion.identity,vaultMaterial);

            for(int i=0;i<14;i++)
            {
                float angle=i*Mathf.PI/13;
                var radial=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                var place=new Vector3(radial.x*2.1f,radial.y*1.63f-.20f,-1.29f);
                Primitive("Vault arch voussoir",PrimitiveType.Cube,transform,place,new Vector3(.39f,.25f,.34f),
                    Quaternion.Euler(0,0,angle*Mathf.Rad2Deg-90),stone);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<7;i++)
                    Primitive("Vault pillar course",PrimitiveType.Cube,transform,new Vector3(side*2.13f,-1.24f+i*.25f,-1.14f),
                        new Vector3(.44f,.24f,.44f),Quaternion.identity,stone);
                Primitive("Lamp bracket",PrimitiveType.Cube,transform,new Vector3(side*1.84f,-.26f,.28f),
                    new Vector3(.24f,.06f,.27f),Quaternion.identity,brass);
                Primitive("Lamp",PrimitiveType.Cube,transform,new Vector3(side*1.84f,-.17f,.28f),
                    new Vector3(.105f,.10f,.13f),Quaternion.identity,fractureLight);
            }
            Point("Warm vault light",new Vector3(-1.85f,.13f,1.1f),new Color(1,.67f,.37f),28,16);
            Point("Cold vault light",new Vector3(1.38f,.78f,1.6f),new Color(.43f,.69f,1),32,17);
            fractureLamp=Point("Rift light",new Vector3(.0f,.08f,.70f),new Color(1,.30f,.09f),0,10);
        }

        Light Point(string label,Vector3 local,Color color,float intensity,float range)
        {
            var lamp=new GameObject(label,typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(transform,false);
            lamp.transform.localPosition=local;
            lamp.type=LightType.Point;
            lamp.color=color;
            lamp.intensity=intensity;
            lamp.range=range;
            return lamp;
        }

        void BuildCore()
        {
            const int rows=36;
            for(int half=0;half<2;half++)
            {
                var low=new Vector3[rows+1];
                var high=new Vector3[rows+1];
                for(int i=0;i<=rows;i++)
                {
                    float y=Mathf.Lerp(-.948f,.948f,i/(float)rows);
                    float side=Mathf.Sqrt(.95f*.95f-y*y);
                    float split=0;
                    for(int edge=0;edge<Seam.Length-1;edge++)
                        if(y<=Seam[edge].y && y>=Seam[edge+1].y)
                        {
                            float f=Mathf.InverseLerp(Seam[edge].y,Seam[edge+1].y,y);
                            split=Mathf.Lerp(Seam[edge].x,Seam[edge+1].x,f);
                            break;
                        }
                    split=Mathf.Clamp(split,-side*.95f,side*.95f);
                    low[i]=new Vector3(half==0?-side:split+.004f,y,-.075f);
                    high[i]=new Vector3(half==0?split-.004f:side,y,-.075f);
                }
                var piece=new GameObject("Fractured core "+half,typeof(MeshFilter),typeof(MeshRenderer));
                piece.transform.SetParent(transform,false);
                coreMeshes[half]=Extrude("Split seal core",low,high,.24f);
                piece.GetComponent<MeshFilter>().sharedMesh=coreMeshes[half];
                piece.GetComponent<MeshRenderer>().sharedMaterial=stone;
                halves[half]=piece.transform;
            }
        }

        void BuildDebris()
        {
            if(repair)return;
            for(int i=0;i<debris.Length;i++)
            {
                float scale=.026f+.014f*(i%4);
                debris[i]=Primitive("Falling seal shard",PrimitiveType.Cube,transform,Vector3.zero,
                    new Vector3(scale,scale*.70f,scale*1.45f),Quaternion.identity,stone);
                debris[i].gameObject.SetActive(false);
            }
        }

        void AnimateVault(float t,float opening)
        {
            halves[0].localPosition=new Vector3(-opening*.095f,opening*.022f,-opening*.045f);
            halves[1].localPosition=new Vector3(opening*.118f,-opening*.027f,opening*.075f);
            float hit=repair ? Mathf.Clamp01((t-.77f)*9)*Mathf.Clamp01((1-t)*12) :
                Mathf.Exp(-Mathf.Pow((t-.48f)*12f,2));
            fractureLamp.color=repair?new Color(.24f,.77f,1):new Color(1,.34f,.08f);
            fractureLamp.intensity=3+10*opening+32*hit;
            for(int i=0;i<debris.Length;i++)
            {
                if(!debris[i])continue;
                float flight=(t-.41f-i%5*.014f)*3.3f;
                bool visible=flight>0 && flight<1.85f;
                debris[i].gameObject.SetActive(visible);
                if(!visible)continue;
                float angle=i*2.39996f;
                var basePoint=Seam[i%Seam.Length];
                var move=new Vector3(Mathf.Cos(angle)*(flight*.29f),Mathf.Sin(angle)*flight*.31f-flight*flight*.52f,
                    flight*(.18f+i%4*.085f));
                debris[i].localPosition=new Vector3(basePoint.x+move.x,Mathf.Max(-1.31f,basePoint.y+move.y),basePoint.z+move.z);
                debris[i].localRotation=Quaternion.Euler(flight*160+i*17,flight*72+i*35,flight*113);
            }
        }

        public void SampleCamera(float time,Camera camera)
        {
            float t;
            Vector3 from,to,focus;
            if(time<.31f)
            {
                t=Mathf.SmoothStep(0,1,time/.31f);
                from=new Vector3(-2.32f,-.91f,2.94f);
                to=new Vector3(-1.47f,-.68f,2.50f);
                focus=new Vector3(0,.025f,0);
                camera.fieldOfView=52;
            }
            else if(time<.66f)
            {
                t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.66f,time));
                from=new Vector3(.95f,-.63f,1.50f);
                to=new Vector3(.49f,-.39f,1.46f);
                focus=new Vector3(0,-.28f,0);
                camera.fieldOfView=repair?49:57;
            }
            else
            {
                t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.66f,1,time));
                from=new Vector3(1.12f,-.84f,2.28f);
                to=new Vector3(1.89f,-.68f,2.92f);
                focus=new Vector3(0,-.13f,0);
                camera.fieldOfView=51;
            }
            float shake=repair?0:Mathf.Sin(time*169f)*Mathf.Exp(-Mathf.Pow((time-.50f)*10f,2));
            var position=transform.TransformPoint(Vector3.Lerp(from,to,t)+new Vector3(shake*.015f,shake*.013f,0));
            var direction=transform.TransformPoint(focus)-position;
            camera.transform.SetPositionAndRotation(position,Quaternion.LookRotation(direction)*Quaternion.Euler(0,0,shake*1.9f));
        }

        static Mesh Extrude(string name,Vector3[] low,Vector3[] high,float depth)
        {
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var triangles=new List<int>();
            Vector3 back=Vector3.back*depth;
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int k=vertices.Count;
                vertices.AddRange(new[]{a,b,c,d});
                var normal=Vector3.Cross(b-a,c-a);
                Vector2 Map(Vector3 v)
                {
                    if(Mathf.Abs(normal.z)>=Mathf.Max(Mathf.Abs(normal.x),Mathf.Abs(normal.y)))
                        return new Vector2(v.x,v.y);
                    return Mathf.Abs(normal.x)>Mathf.Abs(normal.y)?new Vector2(v.z,v.y):new Vector2(v.x,v.z);
                }
                uv.AddRange(new[]{Map(a),Map(b),Map(c),Map(d)});
                triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            for(int i=0;i<low.Length-1;i++)
            {
                Face(low[i],high[i],high[i+1],low[i+1]);
                Face(low[i+1]+back,high[i+1]+back,high[i]+back,low[i]+back);
                Face(low[i],low[i+1],low[i+1]+back,low[i]+back);
                Face(high[i+1],high[i],high[i]+back,high[i+1]+back);
            }
            Face(high[0],low[0],low[0]+back,high[0]+back);
            int end=low.Length-1;
            Face(low[end],high[end],high[end]+back,low[end]+back);
            var mesh=new Mesh {name=name};
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}

