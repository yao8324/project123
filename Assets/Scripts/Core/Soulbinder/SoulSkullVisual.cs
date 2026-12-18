using UnityEngine;
using UnityEngine.Rendering;

namespace ArcaneArchive.Soulbinder
{
    // One palette per encounter. All children are visual only, with no colliders.
    public sealed class SoulSkullVisual
    {
        readonly GameObject model = Resources.Load<GameObject>("SoulSkull");
        readonly Material bone, socket, flame, edge, wake;

        public SoulSkullVisual()
        {
            var unlit=Shader.Find("Universal Render Pipeline/Unlit");
            var lit=Shader.Find("Universal Render Pipeline/Lit");
            bone=new Material(lit){color=new Color(.54f,.19f,.96f)};
            bone.EnableKeyword("_EMISSION");
            bone.SetColor("_EmissionColor",new Color(.14f,.008f,.48f));
            socket=new Material(unlit){color=new Color(.027f,.004f,.09f)};
            flame=new Material(unlit){color=new Color(2.8f,1.2f,3.6f)};
            edge=new Material(unlit){color=new Color(.81f,.55f,1.25f)};
            wake=new Material(unlit){color=new Color(.58f,.12f,1.2f)};
        }

        public GameObject Create(Vector3 origin, Vector3 direction)
        {
            var root=new GameObject("Soul skull");
            root.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(direction));
            var skull=Object.Instantiate(model,root.transform,false);
            var renderer=skull.GetComponentInChildren<MeshRenderer>();
            var parts=renderer.sharedMaterials;
            for(int i=0;i<parts.Length;i++)
            {
                string key=parts[i].name;
                parts[i]=key.Contains("Hollow")?socket:key.Contains("Fire")?flame:key.Contains("Ivory")?edge:bone;
            }
            renderer.sharedMaterials=parts;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            var tails=new GameObject("Spirals").transform;
            tails.SetParent(root.transform,false);
            for(int j=0;j<3;j++)
            {
                var line=new GameObject("Wisp").AddComponent<LineRenderer>();
                line.transform.SetParent(tails,false);
                line.useWorldSpace=false;
                line.sharedMaterial=j==0?edge:wake;
                line.shadowCastingMode=ShadowCastingMode.Off;
                line.startWidth=.028f;line.endWidth=.001f;
                line.positionCount=20;
                for(int i=0;i<20;i++)
                {
                    float t=i/19f, a=j*2*Mathf.PI/3+t*4, r=.13f+.08f*Mathf.Sin(t*Mathf.PI)-.12f*t;
                    line.SetPosition(i,new Vector3(r*Mathf.Cos(a),r*Mathf.Sin(a),-.01f-t*(.86f+j*.12f)));
                }
            }
            var trail=root.AddComponent<TrailRenderer>();
            trail.sharedMaterial=wake;
            trail.shadowCastingMode=ShadowCastingMode.Off;
            trail.time=.14f;trail.startWidth=.104f;trail.endWidth=0;
            return root;
        }

        public void Release()
        {
            foreach(var material in new[]{bone,socket,flame,edge,wake})
                if(Application.isPlaying) Object.Destroy(material); else Object.DestroyImmediate(material);
        }
    }
}
