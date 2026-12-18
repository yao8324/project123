using System.Collections.Generic;
using UnityEngine;

namespace ArcaneArchive.Visuals
{
    // Bind in actor metres so the FBX import scale and axis conversion stay on the source mesh.
    internal sealed class StationPortrait
    {
        readonly Transform actor, neck;
        internal readonly Transform Spine;
        readonly Mesh skin, trim;
        readonly float phase;

        public StationPortrait(Transform model, bool foreman)
        {
            actor = model;
            phase = foreman ? 0 : 2.4f;
            var source = actor.GetComponentInChildren<MeshFilter>();
            if (!source || !source.sharedMesh || !source.sharedMesh.isReadable) return;
            var original = source.GetComponent<MeshRenderer>();
            if (!original) return;
            Spine = Joint("Thorax", actor, .86f);
            neck = Joint("Neck", Spine, foreman ? 1.443f : 1.47f);
            var bones = new[] {actor, Spine, neck};
            var renderer = Joint("Articulated coat", actor, 0).gameObject.AddComponent<SkinnedMeshRenderer>();
            skin = Object.Instantiate(source.sharedMesh);
            var matrix = actor.worldToLocalMatrix * source.transform.localToWorldMatrix;
            var v = skin.vertices;
            var n = skin.normals;
            var t = skin.tangents;
            var weights = new BoneWeight[v.Length];
            for (int i=0; i<v.Length; ++i)
            {
                v[i] = matrix.MultiplyPoint3x4(v[i]);
                if (i<n.Length) n[i] = matrix.MultiplyVector(n[i]).normalized;
                if (i<t.Length)
                {
                    var tangent = matrix.MultiplyVector(t[i]).normalized;
                    t[i] = new Vector4(tangent.x,tangent.y,tangent.z,t[i].w);
                }
                float h = v[i].y;
                bool upper = h > 1.28f;
                float mix = upper ? Mathf.InverseLerp(1.439f,1.48f,h) : Mathf.InverseLerp(.8f,1.08f,h);
                // Keep carried objects rigid as the torso turns.
                if (!upper && (Mathf.Abs(v[i].x)>.245f || v[i].z>.184f)) mix=1;
                weights[i] = new BoneWeight {boneIndex0=upper?1:0,boneIndex1=upper?2:1,weight0=1-mix,weight1=mix};
            }

            skin.vertices=v; skin.normals=n; skin.tangents=t;
            skin.bindposes=System.Array.ConvertAll(bones,b=>b.worldToLocalMatrix*actor.localToWorldMatrix);
            skin.boneWeights=weights;
            skin.RecalculateBounds();
            renderer.bones=bones;
            renderer.rootBone=actor;
            renderer.sharedMesh=skin;
            renderer.sharedMaterials=original.sharedMaterials;
            var bounds=skin.bounds;
            bounds.Expand(.24f);
            renderer.localBounds=bounds;
            original.enabled=false;
            trim=ShoulderMantle(original.sharedMaterials, foreman);
        }

        Transform Joint(string label, Transform parent, float y)
        {
            var joint = new GameObject(label).transform;
            joint.SetParent(parent,false);
            joint.position=actor.TransformPoint(Vector3.up*y);
            return joint;
        }

        Mesh ShoulderMantle(Material[] palette, bool foreman)
        {
            Material Find(string key) => System.Array.Find(palette,m=>m && m.name==key);
            var wool=Find(foreman?"Foreman coat seams":"Librarian faded burgundy seam");
            var brass=Find("Aged brass");
            if(!wool || !brass) return null;
            var points=new List<Vector3>();
            var cloth=new List<int>();
            var braid=new List<int>();
            const int sides=32;
            // Contoured layered shoulder pieces with a double bound hem.
            foreach (int side in new[]{-1,1})
            {
                int start=points.Count;
                void Ring(float y,float width,float depth,bool gold=false)
                {
                    int row=points.Count;
                    for(int i=0;i<sides;i++)
                    {
                        float a=i*Mathf.PI*2/sides;
                        float x=width*Mathf.Sin(a);
                        float drop=side*x*.24f+.009f*Mathf.Cos(2*a);
                        points.Add(new Vector3(side*.185f+x,y-drop,depth*Mathf.Cos(a)));
                        if(row==start) continue;
                        int p=row+i, q=row+(i+1)%sides;
                        (gold?braid:cloth).AddRange(new[]{p-sides,p,q,q,q-sides,p-sides});
                    }
                }
                Ring(1.46f,0,0);
                Ring(1.454f,.048f,.049f);
                Ring(1.434f,.079f,.084f);
                Ring(1.398f,.095f,.103f);
                Ring(1.394f,.096f,.104f,true);
                Ring(1.382f,.099f,.107f);
                Ring(1.374f,.1f,.108f,true);
                Ring(1.369f,.1f,.108f);
                Ring(1.365f,.088f,.094f);
                if(!foreman)
                {
                    Ring(1.326f,.109f,.119f);
                    Ring(1.322f,.11f,.12f,true);
                    Ring(1.315f,.11f,.12f);
                    Ring(1.317f,.083f,.084f);
                }
            }
            // Folded stand collar with a dipped centre front and a piped rim.
            int collar=points.Count;
            void Fold(float radius,float y,bool gold=false)
            {
                int row=points.Count;
                for(int i=0;i<sides;i++)
                {
                    float a=i*Mathf.PI*2/sides;
                    float front=Mathf.Max(0,Mathf.Cos(a));
                    points.Add(new Vector3(radius*Mathf.Sin(a), y-.036f*Mathf.Pow(front,5),radius*Mathf.Cos(a)));
                    if(row==collar) continue;
                    int p=row+i,q=row+(i+1)%sides;
                    (gold?braid:cloth).AddRange(new[]{p-sides,p,q,q,q-sides,p-sides});
                }
            }
            float rim=foreman?1.45f:1.468f;
            Fold(.052f,rim-.009f);
            Fold(.078f,rim);
            Fold(.08f,rim-.005f,true);
            Fold(.088f,rim-.04f);
            Fold(.12f,rim-.073f);
            var mesh=new Mesh{name="Bound mantle"};
            mesh.SetVertices(points);
            mesh.subMeshCount=2;
            mesh.SetTriangles(cloth,0);
            mesh.SetTriangles(braid,1);
            mesh.RecalculateNormals();
            var obj=Joint("Tailored shoulders",Spine,0).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterials=new[]{wool,brass};
            return mesh;
        }

        public void Pose(Transform viewer,float time,float dt)
        {
            if(!neck) return;
            float inhale=Mathf.Sin(time*1.83f+phase);
            float yaw=0,pitch=0;
            if(viewer)
            {
                Vector3 d=actor.InverseTransformDirection(viewer.position-neck.position);
                float attention=Mathf.Clamp01((6-d.magnitude)/2)*Mathf.Clamp01(d.normalized.z*3);
                yaw=Mathf.Clamp(Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,-30,30)*attention;
                pitch=Mathf.Clamp(-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg,-10,10)*attention;
            }
            Spine.localRotation=Quaternion.Slerp(Spine.localRotation,Quaternion.Euler(1.3f*inhale,.17f*yaw,0),1-Mathf.Exp(-3*dt));
            neck.localRotation=Quaternion.Slerp(neck.localRotation,Quaternion.Euler(pitch-inhale,.83f*yaw+2*Mathf.Sin(time*.74f+phase),1.5f*inhale),1-Mathf.Exp(-6*dt));
        }

        public void Release()
        {
            if(skin) Object.Destroy(skin);
            if(trim) Object.Destroy(trim);
        }
    }
}
