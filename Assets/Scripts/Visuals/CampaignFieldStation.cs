using UnityEngine;

namespace ArcaneArchive.Visuals
{
    public sealed class CampaignFieldStation : MonoBehaviour
    {
        Material stone, beacon;
        Mesh desk;
        Transform signal;
        Material bezel;
        bool ready;
        public void SetReady(bool available)
        {
            if(!signal || available==ready)return;
            ready=available;
            beacon.color=available?new Color(1,.77f,.31f):new Color(.37f,.81f,.77f);
        }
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
            if (!model.GetComponentInChildren<Collider>())
            {
                var actor = model.AddComponent<CapsuleCollider>();
                actor.center = Vector3.up * .975f;
                actor.height = 1.95f;
                actor.radius = .215f;
            }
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

        internal static void AddBody(Transform owner, float width, float height, float depth)
        {
            var box = owner.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(width, height, depth);
            box.center = Vector3.up * (height * .5f);
        }

        public void Initialize(Material surface, bool archive, bool well = false)
        {
            var glow = Shader.Find("Universal Render Pipeline/Unlit");
            stone = surface ? new Material(surface) : new Material(glow) { color = new Color(.22f,.20f,.16f) };
            beacon = new Material(glow) { color = archive ? new Color(.92f,.72f,.31f) : new Color(.37f,.81f,.77f) };
            if (well)
            {
                gameObject.name = "Well entrance";
                AddBody(transform, 1.12f, .37f, 1.12f);
                Part("Well depth",PrimitiveType.Cylinder,Vector3.up*.035f,new Vector3(1.12f,.02f,1.12f),stone);
                for (int i=0;i<16;i++)
                {
                    var turn=Quaternion.Euler(0,i*22.5f,0);
                    var pos=turn*Vector3.forward*.56f;
                    Part("Stone coping",PrimitiveType.Cube,pos+Vector3.up*.18f,new Vector3(.216f,.34f,.15f),stone).localRotation=turn;
                    Part("Seal inlay",PrimitiveType.Cube,pos+Vector3.up*.355f,new Vector3(.19f,.012f,.025f),beacon).localRotation=turn;
                }
                return;
            }
            if (archive)
            {
                foreach(int side in new[]{-1,1})
                    Part("Manual cover trim", PrimitiveType.Cube, new Vector3(side*.288f,.82f,0),new Vector3(.014f,.012f,.394f),beacon);
                desk = WritingDesk(true);
                AddBody(transform, 1.24f, .795f, .68f);
                var table = new GameObject("Registration desk", typeof(MeshFilter), typeof(MeshRenderer));
                table.transform.SetParent(transform,false);
                table.GetComponent<MeshFilter>().sharedMesh = desk;
                table.GetComponent<MeshRenderer>().sharedMaterial = stone = ReplaceSurface(stone);
                var source = new GameObject("Reading light",typeof(Light));
                source.transform.SetParent(transform,false);
                source.transform.localPosition = new Vector3(-.42f,1.22f,.1f);
                var bulb = source.GetComponent<Light>();
                bulb.color = new Color(1,.71f,.38f);
                bulb.intensity = 1.6f;
                bulb.range = 2.4f;
                return;
            }
            var foot = Part("Station base", PrimitiveType.Cylinder, Vector3.up * .10f, new Vector3(.84f,.10f,.84f), stone);
            // A continuous footprint prevents a second jump from the lip of the plate.
            // The upper allowance covers the player's jump plus automatic step-up.
            var barrier = new GameObject("Relay clearance").transform;
            barrier.SetParent(transform, false);
            barrier.localPosition = Vector3.up * .86f;
            barrier.localScale = new Vector3(foot.localScale.x, .86f, foot.localScale.z);
            var body = barrier.gameObject.AddComponent<MeshCollider>();
            body.sharedMesh = foot.GetComponent<MeshFilter>().sharedMesh;
            body.convex = true;
            Part("Stone pedestal",PrimitiveType.Cube,new Vector3(0,.44f,0),new Vector3(.37f,.68f,.36f),stone);
            foreach(float y in new[]{.226f,.72f})
                Part("Stepped collar",PrimitiveType.Cube,new Vector3(0,y,0),new Vector3(.45f,.056f,.42f),stone);
            Part("Recessed lip",PrimitiveType.Cube,new Vector3(0,.76f,0),new Vector3(.56f,.041f,.47f),stone);
            Part("Station plate",PrimitiveType.Cube,new Vector3(0,.80f,0),new Vector3(.62f,.10f,.52f),stone);
            signal=Part("Relay beacon",PrimitiveType.Cube,new Vector3(0,1.12f,0),Vector3.one*.17f,beacon);
            bezel=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.59f,.38f,.16f)};
            bezel.SetFloat("_Metallic",.52f);
            bezel.SetFloat("_Smoothness",.61f);
            // Brass ribs give the luminous cube a readable silhouette from every approach.
            for(int axis=0;axis<3;axis++)
            for(int i=-1;i<=1;i+=2)
            for(int j=-1;j<=1;j+=2)
            {
                Vector3 size=Vector3.one*.085f, offset=Vector3.zero;
                size[axis]=1.07f;
                offset[(axis+1)%3]=i*.49f;
                offset[(axis+2)%3]=j*.49f;
                var rib=Part("Relay trim",PrimitiveType.Cube,offset,size,bezel);
                rib.SetParent(signal,false);
            }
            Part("Socket",PrimitiveType.Cylinder,Vector3.up*.854f,new Vector3(.35f,.009f,.35f),bezel);
            Part("Inner light",PrimitiveType.Cylinder,Vector3.up*.864f,new Vector3(.28f,.002f,.28f),beacon);
            Part("Inlaid centre",PrimitiveType.Cylinder,Vector3.up*.868f,new Vector3(.246f,.003f,.246f),bezel);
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
            if(signal)
            {
                float phase=ArcaneArchive.Core.WorldMergeSettings.ReducedMotion?0:t;
                signal.localPosition=new Vector3(0,1.12f+Mathf.Sin(phase*2.7f)*.035f,0);
                signal.localRotation=Quaternion.Euler(25,phase*38,24);
            }
            if (characters.Count == 0) return;
            var viewer = Camera.main;
            foreach (var character in characters)
                character.Pose(viewer ? viewer.transform : null, t, Time.unscaledDeltaTime);
        }

        static Material ReplaceSurface(Material old)
        {
            Destroy(old);
            return new Material(Resources.Load<Shader>("WorldMerge/ArtifactDetail"));
        }

        internal static Mesh WritingDesk(bool manual)
        {
            var b=new WorldMergeMeshBuilder();
            var oak=new Color(.23f,.114f,.072f);
            var brass=new Color(.74f,.48f,.18f);
            var ink=new Color(.08f,.14f,.13f);
            var paper=new Color(.96f,.84f,.62f);
            void Bar(float x,float y,float z,float w,float h,float d,Color c,float angle=0) =>
                b.Beam(new Vector3(x,y,z),new Vector3(w,h,d),c,angle);
            b.Slab(.758f,1.24f,.056f,.68f,.044f,oak);
            b.Slab(.7905f,1.222f,.009f,.662f,.037f,oak);
            b.Slab(.720f,1.215f,.012f,.655f,.031f,ink);
            for(int j=0;j<17;j++)
            {
                float z=(j-8)*.037f;
                Bar(0,.7954f,z,1.19f,.0007f,.0018f,new Color(.155f,.072f,.042f));
            }
            b.Slab(.728f,1.228f,.006f,.67f,.039f,brass);
            Bar(0,.65f,0,1.13f,.13f,.58f,oak);
            b.Slab(.80f,.78f,.01f,.52f,.027f,ink);
            foreach(int s in new[]{-1,1})
            {
                foreach(int k in new[]{-1,1})
                {
                    Bar(s*.52f,.32f,k*.25f,.068f,.64f,.068f,oak);
                    Bar(s*.52f,.566f,k*.25f,.098f,.077f,.098f,oak);
                    Bar(s*.52f,.004f,k*.25f,.115f,.007f,.115f,new Color(.035f,.019f,.015f));
                    foreach(float y in new[]{.04f,.53f}) Bar(s*.52f,y,k*.25f,.078f,.045f,.078f,brass);
                }
                Bar(s*.26f,.65f,.295f,.43f,.099f,.016f,new Color(.37f,.19f,.1f));
                foreach(int end in new[]{-1,1})
                    Bar(s*.26f+end*.05f,.65f,.318f,.019f,.023f,.035f,brass);
                Bar(s*.26f,.65f,.338f,.119f,.015f,.016f,brass);
                if(!manual) continue;
                Bar(s*.139f,.835f,0,.28f,.059f,.385f,paper,4*s);
                Bar(s*.14f,.812f,0,.289f,.012f,.398f,oak,4*s);
                for(int i=0;i<9;i++) Bar(s*.14f,.866f,-.13f+i*.031f,i%4==0?.125f:.201f,.002f,.005f,oak,4*s);
            }
            if(manual)
            {
                Bar(.065f,.863f,.198f,.024f,.006f,.098f,new Color(.65f,.14f,.06f),4);
                Bar(-.48f,.82f,-.09f,.18f,.047f,.18f,brass);
                Bar(-.48f,1,-.09f,.023f,.35f,.023f,brass);
                Bar(-.48f,1.16f,-.09f,.18f,.123f,.16f,new Color(1,.85f,.48f));
                Bar(-.48f,1.22f,-.09f,.24f,.035f,.19f,ink);
            }
            return b.Build("Inlaid oak writing desk");
        }

        void OnDestroy()
        {
            if(desk) Destroy(desk);
            foreach (var character in characters) character.Release();
            if(stone)Destroy(stone);
            if(beacon)Destroy(beacon);
            if(bezel)Destroy(bezel);
        }
    }
}

