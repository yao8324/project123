using System.Collections.Generic;
using ArcaneArchive.Core;
using TMPro;
using UnityEngine;

namespace ArcaneArchive.Visuals
{
    // Procedural world props for the purification example: corrupted side shelves, floating memory shards,
    // hall ash, gold dust bursts and the IRIS static loop. Everything is built at runtime on default layer.
    public sealed partial class WorldMergePurifier
    {
        private const int AshCount = 200;
        private const int GoldCount = 96;
        private const float CabinetTop = 2.18f;

        private sealed class ShelfVisual
        {
            public int index;
            public GameObject root;
            public BoxCollider body;
            public Material material;
            public Material orbMaterial;
            public MeshRenderer[] booksBroken;
            public MeshRenderer[] booksRestored;
            public Light lamp;
            public Transform restoredObject, readingDesk, insert;
            public float seed;
            public float progress;
            public bool animating;
            public float animFrom, animStart, animDuration;
            public float highlight;
        }

        private sealed class ShardVisual
        {
            public int index;
            public GameObject root;
            public Transform core;
            public Transform outline;
            public Transform halo;
            public Material coreMaterial;
            public Material outlineMaterial;
            public Material haloMaterial;
            public Light glow;
            public Vector3 basePos;
            public float phase;
            public Color color;
        }

        private struct AshSeed
        {
            public Vector3 basePos;
            public float fall, sway, phase, size, twinkle;
        }

        private struct GoldSeed
        {
            public Vector3 pos, velocity;
            public float age, life, size;
            public bool active;
        }

        private GameObject worldRoot;
        private ShelfVisual[] shelfVisuals;
        private ShardVisual[] shardVisuals;
        private readonly List<Object> owned = new List<Object>();
        private Material particleMaterial;
        private ParticleSystem ashSystem, goldSystem;
        private ParticleSystem.Particle[] ashBuffer, goldBuffer;
        private AshSeed[] ashSeeds;
        private GoldSeed[] goldSeeds;
        private AudioSource irisNoise, purifyAudio;
        private AudioClip purifyClip;
        private float worldTime;
        private readonly List<(Light light, float intensity, Color color)> hallLights = new();
        private ChimeGate gate;

        private bool hallLightsModified;


        private T Own<T>(T asset) where T : Object
        {
            if (asset) owned.Add(asset);
            return asset;
        }

        private void DisposeOwned()
        {
            foreach (var asset in owned) if (asset) Destroy(asset);
            owned.Clear();
        }

        private void BuildWorld()
        {
            worldRoot = new GameObject("WM Purify World");
            worldRoot.layer = 0;
            // Scene-root parent so shelves, shards and particles stay put while the player walks around.
            worldRoot.transform.SetParent(null, false);
            worldRoot.transform.localPosition = Vector3.zero;
            worldRoot.transform.localRotation = Quaternion.identity;
            worldRoot.transform.localScale = Vector3.one;

            var particleShader = Resources.Load<Shader>("WorldMerge/StageParticle");
            particleMaterial = Own(new Material(particleShader));
            particleMaterial.SetFloat("_Softness", 1.05f);

            shardVisuals = new ShardVisual[config.shards.Length];
            for (int i = 0; i < config.shards.Length; i++) shardVisuals[i] = BuildShard(i);

            shelfVisuals = new ShelfVisual[config.shelves.Length];
            for (int s = 0; s < config.shelves.Length; s++) shelfVisuals[s] = BuildShelf(s);

            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.transform.root.name.StartsWith("Milan Library", System.StringComparison.Ordinal))
                    hallLights.Add((light, light.intensity, light.color));
            gate = ChimeGate.Mount(worldRoot.transform, "05:50", 0);
            BuildParticles();
            BindErosion();
            BuildAudio();
            builtWorld = true;
        }

        private void ApplyHallAtmosphere()
        {
            if (!Active) { RestoreHallLights(); return; }
            float repair = WorldMergeProgress.IsNodeSatisfied("repair3") ? .85f : WorldMergeProgress.IsNodeSatisfied("repair2") ? .6f : WorldMergeProgress.IsNodeSatisfied("repair1") ? .3f : 0f;
            foreach (var snapshot in hallLights)
            {
                if (!snapshot.light) continue;
                snapshot.light.intensity = snapshot.intensity * Mathf.Lerp(.48f, 1f, repair);
                snapshot.light.color = Color.Lerp(Color.Lerp(snapshot.color, new Color(.74f,.47f,.42f), .4f), snapshot.color, repair);
            }
            hallLightsModified = true;
            string clock = StorySlots.Clock(StorySlots.Running);
            if (gate) gate.SetTime(clock);
            if (hudClock && hudClock.text != clock) hudClock.text = clock;

        }

        private void RestoreHallLights()
        {
            SetErosionVisible(false);
            if (!hallLightsModified) return;
            foreach (var snapshot in hallLights)
                if (snapshot.light) { snapshot.light.intensity = snapshot.intensity; snapshot.light.color = snapshot.color; }
            hallLightsModified = false;
        }

        // ---------------- shards ----------------

        private ShardVisual BuildShard(int index)
        {
            var def = config.shards[index];
            Color color = WorldMergePurifyConfig.ParseColor(def.color, new Color(0.72f, 0.9f, 1f, 1f));
            var root = new GameObject("Memory Shard - " + def.id);
            root.layer = 0;
            root.transform.SetParent(worldRoot.transform, false);
            Vector3 basePos = new Vector3(def.x, def.y, def.z);
            root.transform.position = basePos;

            var coreMat = Own(new Material(Resources.Load<Shader>("WorldMerge/MemoryShard")));
            coreMat.SetColor("_Color", color);
            coreMat.SetColor("_RimColor", Color.Lerp(color, Color.white, 0.7f));
            coreMat.SetFloat("_Glow", 1.15f);
            coreMat.SetFloat("_Pulse", index * 0.37f);
            var outlineMat = Own(new Material(Resources.Load<Shader>("WorldMerge/ShardOutline")));
            outlineMat.SetColor("_Color", Color.Lerp(color, Color.white, 0.45f));
            outlineMat.SetFloat("_Pulse", index * 0.41f);
            var haloMat = Own(new Material(Resources.Load<Shader>("WorldMerge/ShardRune")));
            haloMat.SetColor("_Color", Color.Lerp(color, Color.white, 0.35f));
            haloMat.SetFloat("_Alpha", 0.85f);

            Mesh crystal = Own(MemoryArtifactGeometry.Body(index));
            var core = MakeRendererChild(root.transform, "Memory artifact", crystal, coreMat, Vector3.one * .42f);
            var outline = MakeRendererChild(root.transform, "Contour", crystal, outlineMat, Vector3.one * .45f);
            var detailMaterial = Own(new Material(Resources.Load<Shader>("WorldMerge/ArtifactDetail")));
            MakeRendererChild(core, "Reverse memory detail", Own(MemoryArtifactGeometry.Reverse(index)), detailMaterial, Vector3.one);
            var rest = new WorldMergeMeshBuilder();
            var wood = new Color(.20f,.095f,.048f);
            var rim = new Color(.62f,.4f,.16f);
            rest.Beam(new Vector3(0,.05f,0),new Vector3(.44f,.10f,.38f),wood);
            rest.Beam(new Vector3(0,.425f,0),new Vector3(.18f,.65f,.17f),wood);
            foreach (float y in new[]{.115f,.66f,.72f})
                rest.Beam(new Vector3(0,y,0),new Vector3(.215f,.028f,.21f),rim);
            rest.Beam(new Vector3(0,.756f,0),new Vector3(.46f,.062f,.36f),wood);
            rest.Beam(new Vector3(0,.792f,0),new Vector3(.415f,.012f,.306f),rim);
            var pedestal=MakeRendererChild(worldRoot.transform,"Memory lectern",Own(rest.Build("Memory lectern")),detailMaterial,Vector3.one);
            pedestal.position=new Vector3(def.x,0,def.z);
            CampaignFieldStation.AddBody(pedestal, .46f, .798f, .38f);
            var haloBuilder = new WorldMergeMeshBuilder();
            haloBuilder.Quad(Vector3.zero, 0.76f, 0.76f, Color.white);
            Mesh haloMesh = Own(haloBuilder.Build("Shard Rune Halo " + index));
            var halo = MakeRendererChild(root.transform, "Rune Halo", haloMesh, haloMat, Vector3.one);
            halo.localPosition = new Vector3(0f, 0f, 0.0f);

            var lightGo = new GameObject("Shard Glow");
            lightGo.layer = 0;
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = Vector3.zero;
            var glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 2.8f;
            glow.intensity = 0.95f;
            glow.color = color;
            glow.shadows = LightShadows.None;

            return new ShardVisual
            {
                index = index,
                root = root,
                core = core,
                outline = outline,
                halo = halo,
                coreMaterial = coreMat,
                outlineMaterial = outlineMat,
                haloMaterial = haloMat,
                glow = glow,
                basePos = basePos,
                phase = index * 1.93f + 0.4f,
                color = color
            };
        }

        private static Transform MakeRendererChild(Transform parent, string name, Mesh mesh, Material material, Vector3 scale)
        {
            var go = new GameObject(name);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        // ---------------- shelves ----------------

        private static readonly Color[] BookPalette =
        {
            new Color(0.62f, 0.2f, 0.22f), new Color(0.16f, 0.45f, 0.46f), new Color(0.18f, 0.28f, 0.52f),
            new Color(0.72f, 0.56f, 0.26f), new Color(0.82f, 0.76f, 0.62f), new Color(0.24f, 0.42f, 0.28f),
            new Color(0.42f, 0.24f, 0.46f), new Color(0.66f, 0.36f, 0.2f), new Color(0.35f, 0.56f, 0.7f),
            new Color(0.74f, 0.45f, 0.5f)
        };

        private ShelfVisual BuildShelf(int index)
        {
            var def = config.shelves[index];
            var root = new GameObject("Corrupted Shelf - " + def.id);
            root.layer = 0;
            root.transform.SetParent(worldRoot.transform, false);
            root.transform.position = new Vector3(def.x, 0f, def.z);
            root.transform.rotation = Quaternion.Euler(0f, def.yaw, 0f);

            var shelfMat = Own(new Material(Resources.Load<Shader>("WorldMerge/CorruptedShelf")));
            float seed = 1.7f + index * 3.9f;
            shelfMat.SetFloat("_Seed", seed);
            shelfMat.SetColor("_VeinColor", new Color(0.86f, 0.1f, 0.24f, 1f));
            shelfMat.SetColor("_DarkTint", new Color(0.24f, 0.2f, 0.34f, 1f));
            shelfMat.SetFloat("_Glow", 1.15f);
            shelfMat.SetFloat("_Purify", 0f);

            var cabinetBuilder = new WorldMergeMeshBuilder();
            AddCabinetGeometry(cabinetBuilder);
            Mesh cabinetMesh = Own(cabinetBuilder.Build("Shelf Cabinet " + index));
            MakeRendererChild(root.transform, "Cabinet", cabinetMesh, shelfMat, Vector3.one);
            // Both sets of books share the same solid cabinet. Exclude the lamp above the cornice.
            Bounds footprint = cabinetMesh.bounds;
            var body = root.AddComponent<BoxCollider>();
            body.center = new Vector3(footprint.center.x, CabinetTop * .5f, footprint.center.z);
            body.size = new Vector3(footprint.size.x, CabinetTop, footprint.size.z);

            MeshRenderer[] Rows(bool repaired)
            {
                var rows = new MeshRenderer[3];
                for (int row=0;row<3;row++)
                {
                    var builder = new WorldMergeMeshBuilder();
                    AddBooks(builder,index,repaired,row);
                    string label=(repaired?"Bound books ":"Damaged books ")+row;
                    rows[row]=MakeRendererChild(root.transform,label,Own(builder.Build(label)),shelfMat,Vector3.one).GetComponent<MeshRenderer>();
                }
                return rows;
            }
            var broken=Rows(false);
            var restored=Rows(true);

            var orbMat = Own(new Material(Resources.Load<Shader>("WorldMerge/ShelfLamp")));
            orbMat.SetFloat("_Seed", index * 1.3f + 0.2f);
            orbMat.SetColor("_CorruptColor", new Color(1f, 0.14f, 0.2f, 1f));
            orbMat.SetColor("_WarmColor", new Color(1f, 0.82f, 0.5f, 1f));
            orbMat.SetFloat("_Purify", 0f);
            orbMat.SetFloat("_Intensity", 1.5f);
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var orbCollider = orb.GetComponent<Collider>();
            if (orbCollider) Destroy(orbCollider);
            orb.name = "Recessed lamp";
            orb.layer = 0;
            orb.transform.SetParent(root.transform, false);
            orb.transform.localPosition = new Vector3(0.5f, 2.52f, 0.02f);
            orb.transform.localScale = new Vector3(.14f,.045f,.09f);
            var orbRenderer = orb.GetComponent<MeshRenderer>();
            orbRenderer.sharedMaterial = orbMat;
            orbRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            orbRenderer.receiveShadows = false;

            var ornament = new WorldMergeMeshBuilder();
            Color bronze = new Color(.65f, .42f, .22f);
            foreach (float side in new[] { -.12f, .12f })
            {
                ornament.Beam(new Vector3(.5f + side, 2.52f, .02f), new Vector3(.025f,.25f,.025f), bronze);
                ornament.Beam(new Vector3(.5f, 2.52f, .02f + side), new Vector3(.025f,.25f,.025f), bronze);
            }
            ornament.Beam(new Vector3(.5f,2.67f,.02f), new Vector3(.28f,.045f,.28f), bronze);
            ornament.Beam(new Vector3(.5f,2.4f,.02f), new Vector3(.28f,.04f,.28f), bronze);
            var propMaterial = Own(new Material(Resources.Load<Shader>("WorldMerge/ArtifactDetail")));
            MakeRendererChild(root.transform, "Copper lantern frame", Own(ornament.Build("Copper lantern frame")), propMaterial, Vector3.one);
            var memory = MakeRendererChild(root.transform,"Restored childhood object",Own(MemoryArtifactGeometry.Body(index)),propMaterial,Vector3.one*.38f);
            Transform insert=MakeRendererChild(memory,"Returning detail",Own(MemoryArtifactGeometry.Reverse(index)),propMaterial,Vector3.one);
            if(index==1)
            {
                var page=new WorldMergeMeshBuilder();
                page.Beam(new Vector3(.18f,0,.14f),new Vector3(.36f,.55f,.02f),new Color(.93f,.83f,.64f));
                for(int line=0;line<5;line++)
                    page.Beam(new Vector3(.18f,.09f-.04f*line,.154f),new Vector3(.31f,.008f,.006f),new Color(.34f,.21f,.15f));
                insert=MakeRendererChild(memory,"Missing score leaf",Own(page.Build("Score")),propMaterial,Vector3.one);
            }
            else if(index!=2) insert=null;
            memory.localPosition = new Vector3(-.43f, 1.63f, .30f);
            memory.gameObject.SetActive(false);

            Transform table = null;
            if(index == 0)
            {
                table = MakeRendererChild(root.transform,"Window desk",Own(CampaignFieldStation.WritingDesk(false)),propMaterial,Vector3.one*.81f);
                CampaignFieldStation.AddBody(table, 1.24f, .795f, .68f);
                var marks = new WorldMergeMeshBuilder();
                for(int i=0;i<5;i++)
                    marks.Beam(new Vector3(-.93f+i*.017f,.008f,.53f+i*.009f),new Vector3(.39f-i*.048f,.003f,.005f),new Color(.66f,.42f,.24f));
                MakeRendererChild(root.transform,"Desk scuffs",Own(marks.Build("Drag marks")),propMaterial,Vector3.one);
            }
            var lightGo = new GameObject("Shelf Lamp Light");
            lightGo.layer = 0;
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0.42f, 2.1f, 0.24f);
            var lamp = lightGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 4.8f;
            lamp.intensity = 1.7f;
            lamp.color = new Color(1f, 0.16f, 0.22f, 1f);
            lamp.shadows = LightShadows.None;

            return new ShelfVisual
            {
                index = index,
                root = root,
                body = body,
                material = shelfMat,
                orbMaterial = orbMat,
                booksBroken = broken,
                booksRestored = restored,
                lamp = lamp,
                restoredObject = memory, readingDesk = table, insert = insert,
                seed = seed,
                progress = 0f,
                highlight = 0f
            };
        }

        private static void AddCabinetGeometry(WorldMergeMeshBuilder b)
        {
            Color wood = new Color(0.42f, 0.28f, 0.16f);
            Color woodDark = new Color(0.29f, 0.19f, 0.11f);
            Color woodLight = new Color(0.55f, 0.38f, 0.21f);
            Color brass = new Color(0.66f, 0.5f, 0.24f);
            b.Beam(new Vector3(0f, 0.06f, 0f), new Vector3(1.58f, 0.12f, 0.46f), woodDark);
            b.Beam(new Vector3(-0.745f, 1.07f, 0f), new Vector3(0.07f, 1.94f, 0.42f), wood);
            b.Beam(new Vector3(0.745f, 1.07f, 0f), new Vector3(0.07f, 1.94f, 0.42f), wood);
            b.Beam(new Vector3(0f, 1.07f, -0.185f), new Vector3(1.44f, 1.9f, 0.05f), woodDark);
            foreach (float y in new[] { 0.2f, 0.82f, 1.44f, 1.98f })
                b.Beam(new Vector3(0f, y, 0f), new Vector3(1.44f, 0.05f, 0.4f), wood);
            b.Beam(new Vector3(0f, 2.08f, 0.005f), new Vector3(1.62f, 0.08f, 0.49f), woodLight);
            b.Beam(new Vector3(0f, CabinetTop - .03f, 0.005f), new Vector3(1.5f, 0.06f, 0.41f), woodLight);
            b.Beam(new Vector3(0f, 0.012f, 0.225f), new Vector3(1.46f, 0.024f, 0.02f), brass);
            // Shallow framed side panels and the same brass tooling as the shelf lip.
            for (int side=-1; side<=1; side+=2)
            {
                void Trim(float x,float y,float z,float w,float h,float d,Color color)
                    => b.Beam(new Vector3(x*side,y,z),new Vector3(w,h,d),color);
                Trim(.783f,1.07f,0,.012f,1.844f,.383f,woodDark);
                Trim(.791f,1.07f,0,.008f,1.794f,.336f,wood);
                foreach (int end in new[]{-1,1})
                {
                    Trim(.798f,1.07f,end*.177f,.011f,1.818f,.012f,woodLight);
                    Trim(.797f,1.07f,end*.146f,.007f,1.702f,.006f,brass);
                    Trim(.797f,1.07f+end*.857f,0,.008f,.01f,.303f,brass);
                }
                foreach (float level in new[]{.82f,1.44f})
                    Trim(.799f,level,0,.014f,.033f,.352f,woodLight);
                foreach (float level in new[]{.511f,1.13f,1.68f})
                {
                    var p = new Vector3(.803f*side,level,0);
                    var across = Vector3.forward*(side*.072f);
                    var rise = Vector3.up*.11f;
                    b.Panel(p+rise,p+across,p-rise,p-across,brass);
                    p.x += side*.002f;
                    b.Panel(p+rise*.78f,p+across*.78f,p-rise*.78f,p-across*.78f,woodDark);
                }
                Trim(.745f,1.066f,.211f,.016f,1.82f,.006f,brass);
            }
            // Lamp stem.
            b.Beam(new Vector3(0.5f, 2.24f, 0.02f), new Vector3(0.09f, 0.1f, 0.09f), brass);
            b.Beam(new Vector3(0.5f, 2.4f, 0.02f), new Vector3(0.035f, 0.26f, 0.035f), brass);
        }

        private static void AddBook(WorldMergeMeshBuilder b, float x, float bottomY, float width, float height, float depth, Color color, float roll = 0f, float z = 0.04f)
        {
            float center = x + width * .5f;
            // Page block plus a dyed leather spine, two binding bands and a small title plate.
            Color leather = Color.Lerp(color, new Color(.19f,.13f,.08f), .34f);
            Color paper = new Color(.82f,.74f,.60f);
            Color gilt = new Color(.69f,.50f,.23f);
            b.Beam(new Vector3(center, bottomY + height * .5f, z), new Vector3(width * .82f, height * .92f, depth * .91f), paper, roll);
            // Extrude the three facets and headbands in the book's own tilted frame.
            var pivot = new Vector3(center,bottomY+height*.5f,z+depth*.5f);
            var rollRotation = Quaternion.Euler(0,0,roll);
            Vector3 Edge(int lane, float pageY, float lift=0)
            {
                float x = lane switch { 0 => -.5f, 1 => -.35f, 2 => .35f, _ => .5f };
                float crown = lane is 1 or 2 ? .011f : .004f;
                return pivot+rollRotation*new Vector3(x*width,pageY,crown+lift);
            }
            for (int lane=0; lane<3; lane++)
            {
                float half=height*.5f;
                void Band(float middle,float extent,float lift,Color finish)
                    => b.Panel(Edge(lane,middle-extent,lift),Edge(lane+1,middle-extent,lift),
                        Edge(lane+1,middle+extent,lift),Edge(lane,middle+extent,lift),finish);
                Band(0,half,0,leather);
                if (Mathf.Abs(roll)<.01f)
                {
                    Band(-height*.30f,.005f,.0016f,gilt);
                    Band(height*.29f,.005f,.0016f,gilt);
                    if (lane==1) Band(height*.09f,.022f,.0019f,Color.Lerp(paper,leather,.44f));
                }
                var bottom = Edge(lane,-half);
                var next = Edge(lane+1,-half);
                var top = Edge(lane,half);
                var adjacent = Edge(lane+1,half);
                var back = Vector3.back*.017f;
                b.Panel(bottom+back,next+back,next,bottom,leather);
                b.Panel(top,adjacent,adjacent+back,top+back,leather);
                if (lane==0) b.Panel(bottom,top,top+back,bottom+back,leather);
                if (lane==2) b.Panel(next+back,adjacent+back,adjacent,next,leather);
            }
            b.Beam(new Vector3(center, bottomY + height * .5f, z - depth * .5f), new Vector3(width, height, .013f), leather, roll);
            if (Mathf.Abs(roll) > .01f)
            {
                Vector3 origin=new Vector3(center,bottomY+height*.5f,z+depth*.5f+.014f);
                Quaternion angle=Quaternion.Euler(0,0,roll);
                for(int edge=0;edge<5;edge++)
                {
                    float y=-height*.44f+edge*.011f;
                    b.Beam(origin+angle*new Vector3(-width*.18f,y,0),new Vector3(width*(.62f-.09f*edge),.011f,.004f),Color.Lerp(paper,leather,.3f+edge*.14f),roll);
                }
                b.Beam(origin+angle*new Vector3(0,.035f,0),new Vector3(.006f,height*.55f,.004f),new Color(.085f,.04f,.018f),roll-9f);
            }
        }

        private static void AddBooks(WorldMergeMeshBuilder b, int seed, bool restored, int row)
        {
            var rnd = new System.Random(seed * 131 + row * 41 + 17 + (restored ? 999 : 1));
            float R() => (float)rnd.NextDouble();
            float[] bottoms = { 0.225f, 0.845f, 1.465f };
            Color page = new Color(0.84f, 0.79f, 0.66f);
            {
                float bottom = bottoms[row];
                if (restored)
                {
                    float x = -0.685f;
                    while (x < 0.665f)
                    {
                        float w = 0.042f + R() * 0.05f;
                        if (x + w > 0.69f) break;
                        float h = 0.28f + R() * 0.16f;
                        if (R() < 0.12f) h += 0.05f;
                        Color color = BookPalette[(int)(R() * BookPalette.Length)];
                        AddBook(b, x, bottom, w, h, 0.2f, color, 0f, 0.04f);
                        x += w + 0.006f;
                    }
                }
                else
                {
                    float x = -0.68f;
                    bool stacked = false;
                    while (x < 0.66f)
                    {
                        if (R() < 0.26f)
                        {
                            x += 0.08f + R() * 0.14f;
                            continue;
                        }
                        float w = 0.045f + R() * 0.05f;
                        if (x + w > 0.69f) break;
                        float h = 0.24f + R() * 0.16f;
                        Color color = BookPalette[(int)(R() * BookPalette.Length)] * 0.82f;
                        color.a = 1f;
                        float roll = R() < 0.24f ? (R() < 0.5f ? -10f : 10f) : 0f;
                        AddBook(b, x, bottom, w, h, 0.2f, color, roll, 0.04f);
                        x += w + (roll != 0f ? 0.055f : 0.01f);
                        if (!stacked && row == 1 && x > 0.15f)
                        {
                            stacked = true;
                            // A toppled little stack of two books.
                            b.Beam(new Vector3(x + 0.16f, bottom + 0.025f, 0.05f), new Vector3(0.3f, 0.05f, 0.2f), BookPalette[3], 0.03f);
                            b.Beam(new Vector3(x + 0.15f, bottom + 0.072f, 0.05f), new Vector3(0.26f, 0.042f, 0.19f), BookPalette[7], -0.06f);
                            x += 0.34f;
                        }
                    }
                }
            }
            if (!restored && row==0)
            {
                // A fallen book and loose pages on the floor in front of the shelf.
                b.Beam(new Vector3(0.2f, 0.035f, 0.62f), new Vector3(0.34f, 0.055f, 0.24f), new Color(0.55f, 0.34f, 0.22f), 0.32f);
                b.Beam(new Vector3(0.34f, 0.032f, 0.7f), new Vector3(0.18f, 0.01f, 0.12f), page, -0.6f);
                b.Beam(new Vector3(-0.12f, 0.028f, 0.75f), new Vector3(0.17f, 0.009f, 0.11f), page, 1.1f);
                b.Beam(new Vector3(0.02f, 0.04f, 0.52f), new Vector3(0.16f, 0.009f, 0.1f), page, 0.25f);
                b.Beam(new Vector3(-0.42f, 0.026f, 0.64f), new Vector3(0.15f, 0.009f, 0.1f), page, -1.3f);
            }
        }

        // ---------------- particles & audio ----------------

        private ParticleSystem MakeParticleSystem(string name, int capacity)
        {
            var go = new GameObject(name);
            go.layer = 0;
            go.transform.SetParent(worldRoot.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startLifetime = 100000f;
            main.startSpeed = 0f;
            main.startSize = 0.03f;
            main.maxParticles = capacity + 16;
            main.startColor = Color.white;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play();
            ps.Emit(capacity);
            return ps;
        }

        private void BuildParticles()
        {
            var rnd = new System.Random(77031);
            float R() => (float)rnd.NextDouble();
            ashSeeds = new AshSeed[AshCount];
            for (int i = 0; i < AshCount; i++)
            {
                ashSeeds[i] = new AshSeed
                {
                    basePos = new Vector3(Mathf.Lerp(-5.2f, 5.2f, R()), Mathf.Lerp(0f, 3.4f, R()), Mathf.Lerp(1.2f, 9.2f, R())),
                    fall = 0.16f + R() * 0.28f,
                    sway = 0.08f + R() * 0.22f,
                    phase = R() * 6.2832f,
                    size = 0.012f + R() * 0.03f,
                    twinkle = 0.3f + R() * 0.7f
                };
            }
            ashSystem = MakeParticleSystem("Hall Ash", AshCount);
            ashBuffer = new ParticleSystem.Particle[AshCount];

            goldSeeds = new GoldSeed[GoldCount];
            goldSystem = MakeParticleSystem("Purify Gold Dust", GoldCount);
            goldBuffer = new ParticleSystem.Particle[GoldCount];
            for (int i = 0; i < GoldCount; i++)
            {
                goldBuffer[i] = new ParticleSystem.Particle { startColor = new Color(1f, 0.85f, 0.45f, 0f), startSize = 0.02f, startLifetime = 100000f, remainingLifetime = 99999f, position = new Vector3(0f, -50f, 0f) };
            }
            goldSystem.SetParticles(goldBuffer, GoldCount);
        }

        private void BuildAudio()
        {
            irisNoise = gameObject.AddComponent<AudioSource>();
            irisNoise.playOnAwake = false;
            irisNoise.loop = true;
            irisNoise.spatialBlend = 0f;
            irisNoise.volume = 0f;
            irisNoise.clip = Resources.Load<AudioClip>("WorldMerge/Audio/sfx_iris_noise");
            irisNoise.Play();
            purifyAudio = gameObject.AddComponent<AudioSource>();
            purifyAudio.playOnAwake = false;
            purifyAudio.spatialBlend = 0f;
            purifyClip = Resources.Load<AudioClip>("WorldMerge/Audio/sfx_pageflip");
        }

        private void EmitGoldBurst(Vector3 shelfBase, float yaw)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            var rnd = new System.Random(Mathf.RoundToInt(Time.unscaledTime * 1000f) ^ 0x5f3a);
            float R() => (float)rnd.NextDouble();
            int spawned = 0;
            for (int i = 0; i < goldSeeds.Length && spawned < 64; i++)
            {
                Vector3 local = new Vector3(Mathf.Lerp(-0.75f, 0.75f, R()), Mathf.Lerp(0.25f, 2.1f, R()), Mathf.Lerp(0.12f, 0.6f, R()));
                Vector3 pos = shelfBase + rotation * local;
                Vector3 velocity = rotation * new Vector3((R() - 0.5f) * 0.9f, 0.35f + R() * 0.95f, 0.15f + R() * 0.75f);
                goldSeeds[spawned] = new GoldSeed { pos = pos, velocity = velocity, age = 0f, life = 1.3f + R() * 0.9f, size = 0.02f + R() * 0.035f, active = true };
                spawned++;
            }
        }

        // ---------------- per-frame world update ----------------

        private void UpdateWorld(float dt)
        {
            worldTime += dt;
            int guided = WorldMergeProgress.Selected >= 0 && CanInteract ? config.ShelfIndexForShard(WorldMergeProgress.Selected) : -1;
            ShowShelfRoute(guided);
            bool reduced = WorldMergeSettings.ReducedMotion;
            Vector3 camPos = view ? view.transform.position : Vector3.zero;

            if (shardVisuals != null)
            {
                for (int i = 0; i < shardVisuals.Length; i++)
                {
                    var shard = shardVisuals[i];
                    if (shard == null || !shard.root.activeSelf) continue;
                    float bob = reduced || hoverShard!=i ? 0f : Mathf.Sin(worldTime * 1.15f + shard.phase) * 0.05f;
                    shard.root.transform.position = shard.basePos + Vector3.up * bob;
                    float spin = reduced ? 0f : Mathf.Sin(worldTime*.52f)*7f;
                    Quaternion tilt = Quaternion.Euler(reduced ? 0f : Mathf.Sin(worldTime * 0.7f + shard.phase) * 5f, spin, 0f);
                    shard.core.localRotation = tilt;
                    shard.outline.localRotation = tilt;
                    if (shard.halo != null)
                    {
                        Vector3 toCam = shard.halo.position - camPos;
                        if (toCam.sqrMagnitude > 0.0001f)
                            shard.halo.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, reduced ? 0f : worldTime * 9f);
                    }
                    bool on = hoverShard == i && !BlocksGameMenu;
                    shard.coreMaterial.SetFloat("_Highlight", on ? 1f : 0f);
                    shard.coreMaterial.SetFloat("_Glow", on ? 1.1f : .46f);
                    if(shard.halo && shard.halo.gameObject.activeSelf!=on) shard.halo.gameObject.SetActive(on);
                    shard.outlineMaterial.SetFloat("_Highlight", on ? 1f : 0f);
                    shard.haloMaterial.SetFloat("_Highlight", on ? 1f : 0f);
                    if (shard.glow)
                    {
                        shard.glow.enabled = Calm && on;
                        shard.glow.intensity = (on ? 1.5f : 0.95f) * (0.85f + 0.15f * Mathf.Sin(worldTime * 2.6f + shard.phase));
                    }
                }
            }

            if (shelfVisuals != null)
            {
                bool reducedMotion = reduced;
                for (int s = 0; s < shelfVisuals.Length; s++)
                {
                    var shelf = shelfVisuals[s];
                    if (shelf == null) continue;
                    float target = guided == s ? 1f : hoverShelf == s && !BlocksGameMenu && CanInteract ? (hoverReady ? 1f : 0.4f) : 0f;
                    shelf.highlight = Mathf.MoveTowards(shelf.highlight, target, dt * 5f);
                    if (shelf.animating)
                    {
                        float t = Mathf.Clamp01((Time.unscaledTime - shelf.animStart) / Mathf.Max(0.05f, shelf.animDuration));
                        shelf.progress = Mathf.Lerp(shelf.animFrom, 1f, Mathf.SmoothStep(0f, 1f, t));
                        if (t >= 1f) shelf.animating = false;
                    }
                    ApplyShelfVisual(shelf, reducedMotion);
                }
            }

            UpdateGold(dt);
        }

        private float lastRestoration = -100f;

        private void ApplyShelfVisual(ShelfVisual shelf, bool reduced)
        {
            float p = Mathf.Clamp01(shelf.progress);
            if (shelf.readingDesk) shelf.readingDesk.localPosition = new Vector3(-1.31f-.19f*Mathf.SmoothStep(0,1,p),0,.33f);
            shelf.material.SetFloat("_Purify", p);
            shelf.material.SetFloat("_Highlight", shelf.highlight);
            float corruptPart = Mathf.Clamp01(1f - p * 2f);
            float warmPart = Mathf.Clamp01(p * 2f - 1f);
            shelf.orbMaterial.SetFloat("_Purify", warmPart);
            shelf.orbMaterial.SetFloat("_Intensity", Mathf.Lerp(1.5f, 1.9f, warmPart));
            for (int row=0;row<3;row++)
            {
                float slide=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f+.16f*row,.52f+.16f*row,p));
                var old=shelf.booksBroken[row];
                var bound=shelf.booksRestored[row];
                old.enabled=slide<.5f;
                bound.enabled=!old.enabled;
                float inset=reduced?0:.26f*(1-Mathf.Abs(2*slide-1));
                var moving=old.enabled?old:bound;
                moving.transform.localPosition=Vector3.back*inset;
            }
            if (shelf.restoredObject)
            {
                var relic=shelf.restoredObject;
                relic.gameObject.SetActive(p>.01f);
                float fit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.01f,.36f,p));
                relic.localPosition=new Vector3(-.43f,1.65f,.30f+(reduced?0:.4f*(1-fit)));
                relic.localScale=Vector3.one*(.38f*fit);
                relic.localRotation=Quaternion.Euler(0,reduced?0:(1-fit)*60,0);
            }
            if(shelf.insert)
            {
                float unfold=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.91f,p));
                shelf.insert.localRotation=Quaternion.Euler(0,0,reduced?0:168*(1-unfold));
            }
            if (shelf.lamp)
            {
                bool lit = Calm && (p > 0 || shelf.highlight > .01f);
                shelf.lamp.enabled = lit;
                if (lit)
                {
                    float pulse = 0.82f + 0.18f * Mathf.Sin(worldTime * 3.0f + shelf.seed);
                    shelf.lamp.color = Color.Lerp(new Color(1f, 0.16f, 0.22f, 1f), new Color(1f, 0.82f, 0.55f, 1f), warmPart);
                    float beat = (Time.unscaledTime - lastRestoration - shelf.index*.36f)/.62f;
                    float accent = !reduced && beat>0 && beat<1 ? Mathf.Sin(beat*Mathf.PI) : 0;
                    shelf.lamp.intensity = 1.75f * corruptPart * pulse + (2.35f + accent*2.7f) * warmPart;
                }
            }
        }

        private void BeginPurifyAnimation(ShelfVisual shelf)
        {
            shelf.animFrom = shelf.progress;
            shelf.animStart = Time.unscaledTime;
            shelf.animDuration = WorldMergeSettings.ReducedMotion ? 0.5f : 1.9f;
            shelf.animating = true;
            if (WorldMergeProgress.PurifiedShelfCount == 3)
                lastRestoration = Time.unscaledTime + shelf.animDuration;
        }

        private void UpdateAsh(float pollution01, bool calm)
        {
            if (ashSystem == null || ashBuffer == null) return;
            if (!ashSystem.gameObject.activeSelf) return;
            bool reduced = WorldMergeSettings.ReducedMotion;
            int activeCount = calm ? Mathf.RoundToInt(AshCount * PcVrQuality.Density * (reduced ? .55f : 1f)) : 0;
            Color ashColor = new Color(0.62f, 0.55f, 0.7f, 1f);
            Color goldColor = new Color(1f, 0.82f, 0.5f, 1f);
            Color baseColor = Color.Lerp(goldColor, ashColor, Mathf.Clamp01((pollution01 - 0.1f) / 0.7f));
            float t = worldTime;
            for (int i = 0; i < activeCount; i++)
            {
                var seed = ashSeeds[i];
                Vector3 p = seed.basePos;
                p.y = Mathf.Repeat(p.y - t * seed.fall, 3.4f) + 0.15f;
                if (!reduced)
                {
                    p.x += Mathf.Sin(t * 0.5f + seed.phase) * seed.sway;
                    p.z += Mathf.Cos(t * 0.4f + seed.phase * 1.3f) * seed.sway * 0.6f;
                }
                float twinkle = 0.55f + 0.45f * Mathf.Sin(t * (0.6f + seed.twinkle) + seed.phase * 2f);
                Color c = baseColor;
                float density = Mathf.Clamp01(0.12f + 0.88f * pollution01);
                c.a = Mathf.Clamp01((0.22f + 0.5f * pollution01) * twinkle * density);
                ashBuffer[i].position = p;
                ashBuffer[i].startColor = c;
                ashBuffer[i].startSize = seed.size;
                ashBuffer[i].startLifetime = 100000f;
                ashBuffer[i].remainingLifetime = 99999f;
                ashBuffer[i].velocity = Vector3.zero;
            }
            ashSystem.SetParticles(ashBuffer, activeCount);
        }

        private void UpdateGold(float dt)
        {
            if (goldSystem == null || goldBuffer == null || goldSeeds == null) return;
            bool any = false;
            for (int i = 0; i < goldSeeds.Length; i++)
            {
                var seed = goldSeeds[i];
                if (seed.active)
                {
                    any = true;
                    seed.age += dt;
                    if (seed.age >= seed.life)
                    {
                        seed.active = false;
                    }
                    else
                    {
                        seed.velocity += new Vector3(0f, 0.25f, 0f) * dt;
                        seed.velocity *= 1f - 0.6f * dt;
                        seed.pos += seed.velocity * dt;
                    }
                    goldSeeds[i] = seed;
                }
                Color c = new Color(1f, 0.83f, 0.42f, 0f);
                Vector3 pos = new Vector3(0f, -50f, 0f);
                float size = 0.02f;
                if (seed.active)
                {
                    float u = seed.age / seed.life;
                    c.a = Mathf.Clamp01((1f - u) * 1.4f) * Mathf.Clamp01(u * 12f);
                    pos = seed.pos;
                    size = seed.size;
                }
                goldBuffer[i].position = pos;
                goldBuffer[i].startColor = c;
                goldBuffer[i].startSize = size;
                goldBuffer[i].startLifetime = 100000f;
                goldBuffer[i].remainingLifetime = 99999f;
                goldBuffer[i].velocity = Vector3.zero;
            }
            if (any || goldDirty)
            {
                goldSystem.SetParticles(goldBuffer, GoldCount);
                goldDirty = any;
            }
            if (goldSystem.particleCount < GoldCount)
            {
                goldSystem.Play();
                goldSystem.Emit(GoldCount - goldSystem.particleCount);
            }
        }

        private bool goldDirty;

        readonly List<MeshRenderer> erodedSurfaces = new();
        Material erosion;
        float stain;

        void BindErosion()
        {
            var shader = Resources.Load<Shader>("WorldMerge/HallInk");
            if (!shader) return;
            erosion = Own(new Material(shader));
            var seal = FindFirstObjectByType<ArcaneArchive.Interaction.ForbiddenBookSealStand>();
            if (seal) erosion.SetVector("_SealPosition",new Vector4(seal.transform.position.x,seal.transform.position.z,0,1));
            stain = WorldMergeProgress.Pollution*.01f;
            foreach (var part in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                string id=part.name;
                if (!(id.StartsWith("V5_Timber_V5_Parquet_") || id.StartsWith("Structure_") ||
                      id.StartsWith("DoorHeaderFill_") || id.StartsWith("EntranceWallPanels_") ||
                      id.StartsWith("Shelves_IV4_Walnut_") || id.StartsWith("Gallery_V5_Border_"))) continue;
                if (!part.sharedMesh || !part.transform.root.name.StartsWith("Milan Library")) continue;
                if (!part.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled) continue;
                // Share the original geometry. Inheriting its transform also keeps
                // the ink attached when a moving partition opens.
                var film = Own(new GameObject("Ink seepage") { layer = part.gameObject.layer });
                film.transform.SetParent(part.transform,false);
                film.AddComponent<MeshFilter>().sharedMesh = part.sharedMesh;
                var skin=film.AddComponent<MeshRenderer>();
                var layers=new Material[part.sharedMesh.subMeshCount];
                for(int i=0;i<layers.Length;i++) layers[i]=erosion;
                skin.sharedMaterials=layers;
                skin.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                skin.receiveShadows=false;
                skin.enabled=false;
                erodedSurfaces.Add(skin);
            }
        }

        void DrawErosion(float amount, float dt)
        {
            stain=Mathf.MoveTowards(stain,amount,dt*.30f);
            if (!erosion) return;
            SetErosionVisible(stain>.001f);
            erosion.SetFloat("_Stain",stain);
            erosion.SetFloat("_Flow",WorldMergeSettings.ReducedMotion ? 0 : worldTime);
        }

        bool erosionVisible;
        void SetErosionVisible(bool visible)
        {
            if (visible==erosionVisible) return;
            erosionVisible=visible;
            foreach(var skin in erodedSurfaces) if(skin) skin.enabled=visible;
        }

        private void UpdateAtmosphere(float dt)
        {
            bool calm = Calm && !menu.IsOpen;
            float pollution01 = WorldMergeProgress.Pollution / 100f;
            DrawErosion(pollution01,dt);
            UpdateAsh(pollution01, calm);
            if (irisNoise != null)
            {
                bool audible = Calm && irisNoise.clip != null;
                float target = audible ? (0.05f + 0.15f * pollution01) * (WorldMergeSettings.ReducedMotion ? 0.6f : 1f) : 0f;
                irisNoise.volume = Mathf.MoveTowards(irisNoise.volume, target, dt * 0.6f);
                irisNoise.pitch = 0.82f + 0.28f * pollution01;
                if (audible && !irisNoise.isPlaying) irisNoise.Play();
                else if (!audible && irisNoise.isPlaying && irisNoise.volume <= 0.001f) irisNoise.Stop();
            }
            if (ashSystem && ashSystem.gameObject.activeSelf != Active) ashSystem.gameObject.SetActive(Active);
            if (ashSystem && ashSystem.particleCount < AshCount)
            {
                ashSystem.Play();
                ashSystem.Emit(AshCount - ashSystem.particleCount);
            }
        }
    }
}
