using UnityEngine;

namespace ArcaneArchive.Visuals
{
    public sealed class CampaignFieldStation : MonoBehaviour
    {
        Material stone, beacon;
        Transform signal;

        public void Initialize(Material surface, bool archive)
        {
            var glow = Shader.Find("Universal Render Pipeline/Unlit");
            stone = surface ? new Material(surface) : new Material(glow) { color = new Color(.22f,.20f,.16f) };
            beacon = new Material(glow) { color = archive ? new Color(.92f,.72f,.31f) : new Color(.37f,.81f,.77f) };
            Part("Station base",PrimitiveType.Cylinder,new Vector3(0,.10f,0),new Vector3(.84f,.10f,.84f),stone);
            Part("Stone pedestal",PrimitiveType.Cube,new Vector3(0,.44f,0),new Vector3(.37f,.68f,.36f),stone);
            Part("Station plate",PrimitiveType.Cube,new Vector3(0,.80f,0),new Vector3(.62f,.10f,.52f),stone);
            signal=Part(archive?"Maintenance volume":"Relay beacon",PrimitiveType.Cube,new Vector3(0,1.12f,0),
                archive?new Vector3(.27f,.055f,.36f):Vector3.one*.17f,beacon);
        }

        Transform Part(string label,PrimitiveType type,Vector3 position,Vector3 size,Material material)
        {
            var part=GameObject.CreatePrimitive(type);
            part.name=label;
            var collider=part.GetComponent<Collider>();
            collider.enabled=false;
            Destroy(collider);
            part.transform.SetParent(transform,false);
            part.transform.localPosition=position;
            part.transform.localScale=size;
            part.GetComponent<Renderer>().sharedMaterial=material;
            return part.transform;
        }

        void Update()
        {
            float t=Time.unscaledTime;
            signal.localPosition=new Vector3(0,1.12f+Mathf.Sin(t*2.7f)*.055f,0);
            signal.localRotation=Quaternion.Euler(18,t*38,13);
        }

        void OnDestroy()
        {
            if(stone)Destroy(stone);
            if(beacon)Destroy(beacon);
        }
    }
}

