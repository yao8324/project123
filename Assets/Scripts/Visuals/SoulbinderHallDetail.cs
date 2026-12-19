using UnityEngine;

namespace ArcaneArchive.Visuals
{
    // Geometry only. The existing lock transforms own hit detection and lifetime.
    public sealed class SoulbinderHallDetail : MonoBehaviour
    {
        Mesh joinery, mount;
        Material finish, glass, core;

        static void Attach(Transform parent, Mesh mesh, Material material)
        {
            var child=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
            child.transform.SetParent(parent,false);
            child.GetComponent<MeshFilter>().sharedMesh=mesh;
            child.GetComponent<MeshRenderer>().sharedMaterial=material;
        }

        public void Install(Transform[] locks)
        {
            var surface=Resources.Load<Shader>("WorldMerge/ArtifactDetail");
            var crystal=Resources.Load<Shader>("WorldMerge/AnchorGlass");
            if(!surface || !crystal || joinery)return;
            finish=new Material(surface);
            glass=new Material(crystal){renderQueue=3001};
            glass.SetFloat("_Shell",1);
            core=new Material(crystal){renderQueue=2999};
            var stone=new Color(.058f,.052f,.067f);
            var bronze=new Color(.20f,.102f,.042f);
            var gold=new Color(.49f,.253f,.075f);
            var b=new WorldMergeMeshBuilder();
            foreach(int s in new[]{-1,1})
            {
                // Hall.fbx is mirrored on Z by the encounter scene.
                b.Beam(new Vector3(s*10.32f,.17f,0),new Vector3(.23f,.34f,27.8f),stone);
                b.Beam(new Vector3(s*10.31f,.35f,0),new Vector3(.26f,.038f,27.8f),bronze);
                b.Beam(new Vector3(s*9.21f,4.46f,0),new Vector3(.15f,.105f,22f),bronze);
                for(int j=-3;j<=3;j++)
                {
                    float z=j*3.6f;
                    b.Beam(new Vector3(s*9.21f,4.54f,z),new Vector3(.18f,.15f,.18f),stone);
                    b.Beam(new Vector3(s*9.21f,5.05f,z),new Vector3(.075f,1.1f,.075f),bronze);
                    foreach(float y in new[]{4.62f,5.57f})
                        b.Beam(new Vector3(s*9.21f,y,z),new Vector3(.105f,.055f,.105f),gold);
                    b.Beam(new Vector3(s*10.23f,.27f,z),new Vector3(.38f,.54f,.56f),stone);
                    b.Beam(new Vector3(s*10.23f,.55f,z),new Vector3(.4f,.06f,.58f),bronze);
                }
                b.Beam(new Vector3(s*2.08f,2.2f,-14.32f),new Vector3(.24f,4.4f,.26f),stone);
                b.Beam(new Vector3(s*1.98f,2.2f,-14.17f),new Vector3(.045f,4.4f,.06f),bronze);
            }
            joinery=b.Build("Gallery shoes and door reveals");
            Attach(transform,joinery,finish);
            b=new WorldMergeMeshBuilder();
            b.Beam(new Vector3(0,-.51f,.75f),new Vector3(.21f,.11f,1.6f),bronze);
            b.Beam(new Vector3(0,-.46f,0),new Vector3(.62f,.07f,.62f),stone);
            b.Beam(new Vector3(0,-.42f,0),new Vector3(.55f,.035f,.55f),gold);
            foreach(int s in new[]{-1,1})
            {
                b.Beam(new Vector3(s*.34f,-.346f,0),new Vector3(.077f,.33f,.11f),bronze,-s*27);
                b.Beam(new Vector3(s*.418f,-.20f,0),new Vector3(.10f,.057f,.135f),gold,-s*27);
            }
            mount=b.Build("Anchor cradle");
            foreach(var anchor in locks)
            {
                if(!anchor || !anchor.TryGetComponent<MeshFilter>(out var mf))continue;
                anchor.GetComponent<Renderer>().sharedMaterial=glass;
                var inside=new GameObject("Flowing amethyst",typeof(MeshFilter),typeof(MeshRenderer));
                inside.transform.SetParent(anchor,false);
                inside.transform.localScale=Vector3.one*.86f;
                inside.GetComponent<MeshFilter>().sharedMesh=mf.sharedMesh;
                inside.GetComponent<MeshRenderer>().sharedMaterial=core;
                Attach(anchor,mount,finish);
            }
        }

        void OnDestroy()
        {
            foreach(var item in new Object[]{joinery,mount,finish,glass,core})if(item)Destroy(item);
        }
    }
}
