using UnityEngine;

namespace ArcaneArchive.Visuals
{
    // One physical clock assembly for the title, the breach and the walkable entrance.
    public sealed class ChimeGate : MonoBehaviour
    {
        Material metal;
        Mesh dial, bright, dim, damageMesh, repairedMesh;
        MeshFilter sidework;
        Transform hour, minute;
        MeshFilter inside;
        string reading;

        public static ChimeGate Mount(Transform parent, string time, int layer)
        {
            var root = new GameObject("Meridian | gate clock") { layer = layer };
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0, 2.48f, .18f);
            var gate = root.AddComponent<ChimeGate>();
            gate.Assemble();
            gate.SetTime(time);
            return gate;
        }

        MeshFilter Part(string label, Mesh geometry, Vector3 place)
        {
            var child = new GameObject(label) { layer = gameObject.layer };
            child.transform.SetParent(transform, false);
            child.transform.localPosition = place;
            var filter = child.AddComponent<MeshFilter>();
            filter.sharedMesh = geometry;
            child.AddComponent<MeshRenderer>().sharedMaterial = metal;
            return filter;
        }

        Mesh longHand, shortHand;
        void Assemble()
        {
            metal = new Material(Resources.Load<Shader>("WorldMerge/ArtifactDetail"));
            var b = new WorldMergeMeshBuilder();
            Color gold = new Color(.94f,.71f,.36f), bronze = new Color(.55f,.31f,.14f);
            b.Ring(Vector3.zero,.61f,1.22f,0,360,new Color(.055f,.053f,.07f),96);
            b.Ring(new Vector3(0,0,.012f),1.22f,.115f,0,360,bronze,96);
            foreach (float radius in new[]{1.26f,1.18f,.99f,.92f})
                b.Ring(new Vector3(0,0,.022f),radius,.014f,0,360,gold,96);
            for (int i=0;i<60;i++)
            {
                var p = Quaternion.Euler(0,0,i*6) * new Vector3(0,1.08f,.03f);
                b.Beam(p,i%5==0 ? new Vector3(.045f,.16f,.02f) : new Vector3(.013f,.065f,.01f),gold,i*6);
            }
            b.Ring(new Vector3(0,0,.115f),.05f,.095f,0,360,gold,32);
            foreach (int sign in new[]{-1,1})
            {
                b.Beam(new Vector3(sign*2.6f,-.6f,0),new Vector3(.23f,1.16f,.24f),bronze);
                b.Beam(new Vector3(sign*2.6f,-.13f,.25f),new Vector3(.08f,.08f,.58f),gold);
                b.Beam(new Vector3(sign*2.6f,-.3f,.49f),new Vector3(.03f,.34f,.03f),gold);
            }
            damageMesh=Sidework(false);
            repairedMesh=Sidework(true);
            sidework=Part("Clerestory and broken joinery",damageMesh,Vector3.zero);
            dial = b.Build("Engraved gate dial");
            Part("Dial",dial,Vector3.zero);
            Mesh Hand(float length,float width)
            {
                var h = new WorldMergeMeshBuilder();
                h.Beam(new Vector3(0,length*.43f,0),new Vector3(width,length,.02f),gold);
                return h.Build("Brass pointer");
            }
            hour=Part("Hour",shortHand=Hand(.65f,.072f),Vector3.forward*.065f).transform;
            minute=Part("Minute",longHand=Hand(.95f,.038f),Vector3.forward*.093f).transform;
            bright=MemoryArtifactGeometry.CopperLantern(true);
            dim=MemoryArtifactGeometry.CopperLantern(false);
            Part("Outer lamp",bright,new Vector3(2.6f,-1.20f,.49f)).transform.localScale=Vector3.one*1.32f;
            inside=Part("Inner lamp",dim,new Vector3(-2.6f,-1.20f,.49f));
            inside.transform.localScale=Vector3.one*1.32f;
        }

        static Mesh Sidework(bool restored)
        {
            var b=new WorldMergeMeshBuilder();
            Color plaster=restored?new Color(.85f,.79f,.66f):new Color(.32f,.285f,.26f);
            Color trim=restored?new Color(.79f,.56f,.28f):new Color(.35f,.23f,.15f);
            Color glass=restored?new Color(.98f,.9f,.70f):new Color(.08f,.108f,.155f);
            foreach(int s in new[]{-1,1})
            {
                float x=s*4.05f;
                b.Beam(new Vector3(x,1.07f,.04f),new Vector3(1.42f,2.19f,.13f),plaster);
                b.Beam(new Vector3(x,1.07f,.12f),new Vector3(1.24f,2.03f,.07f),glass);
                for(int k=-1;k<=1;k++)
                    b.Beam(new Vector3(x+k*.36f,1.07f,.18f),new Vector3(.036f,2.04f,.055f),trim);
                for(int k=0;k<4;k++)
                    b.Beam(new Vector3(x,.13f+.61f*k,.18f),new Vector3(1.26f,.034f,.05f),trim);
                b.Beam(new Vector3(x,-.07f,.12f),new Vector3(1.56f,.12f,.29f),plaster);
                if(restored) continue;
                for(int i=0;i<5;i++)
                {
                    float a=x-.49f+i*.21f;
                    b.Panel(new Vector3(a,.16f,.162f),new Vector3(a+.08f,.23f+(i%3)*.15f,.162f),
                        new Vector3(a+.16f,.29f,.162f),new Vector3(a+.17f,.16f,.162f),new Color(.28f,.33f,.34f));
                }
                b.Beam(new Vector3(x,-2.26f,.62f),new Vector3(1.26f,.12f,.33f),trim,12*s);
                b.Beam(new Vector3(x+s*.49f,-1.68f,.55f),new Vector3(.13f,1.5f,.18f),trim,20*s);
                for(int i=0;i<12;i++)
                {
                    float a=x+.58f*Mathf.Sin(i*4.4f);
                    float z=.51f+i*.067f;
                    b.Panel(new Vector3(a,-2.462f,z),new Vector3(a+.075f,-2.461f,z+.13f),
                        new Vector3(a+.08f,-2.45f,z+.035f),new Vector3(a+.12f,-2.464f,z-.03f),new Color(.49f,.54f,.52f));
                }
            }
            return b.Build(restored?"Restored clerestory":"Splintered sills");
        }

        public void SetTime(string value)
        {
            if (reading == value || string.IsNullOrEmpty(value)) return;
            var parts=value.Split(':');
            if(parts.Length!=2 || !int.TryParse(parts[0],out int h) || !int.TryParse(parts[1],out int m)) return;
            reading=value;
            hour.localRotation=Quaternion.Euler(0,0,h*30+m*.5f);
            minute.localRotation=Quaternion.Euler(0,0,m*6);
            inside.sharedMesh=h>=6 ? bright : dim;
            sidework.sharedMesh=h>=6 ? repairedMesh : damageMesh;
        }

        void OnDestroy()
        {
            Destroy(metal); Destroy(dial); Destroy(bright); Destroy(dim);
            Destroy(damageMesh); Destroy(repairedMesh); Destroy(shortHand); Destroy(longHand);
        }
    }
}
