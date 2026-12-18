using UnityEngine;

namespace ArcaneArchive.Visuals
{
    public sealed class CampaignFieldStation : MonoBehaviour
    {
        Material stone, beacon;
        Transform signal;
        readonly System.Collections.Generic.List<StationPortrait> characters = new System.Collections.Generic.List<StationPortrait>();

        public void PlaceCharacter(string label, GameObject prefab, Vector3 approach, float lateral, bool lantern)
        {
            if (!prefab) return;
            var forward = approach.sqrMagnitude > .01f ? approach.normalized : Vector3.forward;
            var right = Vector3.Cross(Vector3.up, forward);
            var point = transform.position + right * lateral - forward * .37f;
            if (Physics.Raycast(point + Vector3.up * .55f, Vector3.down, out var floor, 1.1f,
                ~0, QueryTriggerInteraction.Ignore))
                point.y = floor.point.y + .012f;
            var model = Instantiate(prefab, point, Quaternion.LookRotation(forward), transform);
            model.name = label;
            var portrait = new StationPortrait(model.transform, lantern);
            characters.Add(portrait);
            if (!lantern) return;
            var lamp = new GameObject("Foreman lantern light", typeof(Light));
            lamp.transform.SetParent(model.transform, false);
            lamp.transform.localPosition = new Vector3(.32f, .94f, .26f);
            if (portrait.Spine) lamp.transform.SetParent(portrait.Spine, true);
            var light = lamp.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .64f, .32f);
            light.intensity = 1.12f;
            light.range = 2.1f;
            light.shadows = LightShadows.None;
        }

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
            if (characters.Count == 0) return;
            var viewer = Camera.main;
            foreach (var character in characters)
                character.Pose(viewer ? viewer.transform : null, t, Time.unscaledDeltaTime);
        }

        void OnDestroy()
        {
            foreach (var character in characters) character.Release();
            if(stone)Destroy(stone);
            if(beacon)Destroy(beacon);
        }
    }
}

