using UnityEngine;

namespace ArcaneArchive.Visuals
{
    public sealed partial class SealRepairCinematic : MonoBehaviour
    {
        static readonly Color Stone = new(.51f, .48f, .43f);
        static readonly Color Brass = new(.69f, .50f, .26f);
        static readonly Color Cyan = new(.20f, .88f, 1f);
        static readonly Color Amber = new(1f, .43f, .14f);
        readonly Transform[] segments = new Transform[8];
        readonly LineRenderer[] glyphs = new LineRenderer[8];
        readonly Vector3[][] glyphPoints = new Vector3[8][];
        readonly Mesh[] meshes = new Mesh[8];
        readonly Transform[] repairers = new Transform[2];
        readonly Transform[] arms = new Transform[2];
        readonly Transform[] tools = new Transform[2];
        Material stone, brass, cloth, hood, litGlyph, sparks, unlitGlyph, fractureLight;
        LineRenderer crack;
        bool repair;

        public void Initialize(bool restoring, Material surface)
        {
            repair = restoring;
            stone = surface ? new Material(surface) : Lit(Stone,.13f);
            stone.color=Stone;
            brass = Lit(new Color(.43f,.30f,.15f),.32f);
            cloth = Lit(new Color(.175f,.14f,.115f),.1f);
            hood = Lit(new Color(.31f,.25f,.18f),.12f);
            litGlyph = Paint(Cyan);
            sparks = Paint(Cyan);
            unlitGlyph = Paint(new Color(.19f, .31f, .39f));
            fractureLight = Paint(Amber);
            Primitive("Seal dais", PrimitiveType.Cube, transform, new Vector3(0, -1.25f, -.04f),
                new Vector3(3.20f, .21f, 1.16f), Quaternion.identity, stone);
            Primitive("Seal support", PrimitiveType.Cube, transform, new Vector3(0, -1.0f, -.14f),
                new Vector3(.43f, .57f, .46f), Quaternion.identity, brass);
            Primitive("Seal backplate", PrimitiveType.Cylinder, transform, new Vector3(0, 0, -.20f),
                new Vector3(2.12f, .06f, 2.12f), Quaternion.Euler(90, 0, 0), brass);
            BuildVault();
            BuildCore();
            BuildDebris();

            for (int i = 0; i < segments.Length; i++)
            {
                float start = i * 45 + 1.5f;
                var tile = new GameObject("Seal segment " + (i + 1), typeof(MeshFilter), typeof(MeshRenderer));
                tile.transform.SetParent(transform, false);
                meshes[i] = Arc(start);
                tile.GetComponent<MeshFilter>().sharedMesh = meshes[i];
                tile.GetComponent<MeshRenderer>().sharedMaterial = stone;
                segments[i] = tile.transform;
                float a = (start + 19) * Mathf.Deg2Rad;
                var outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                var tangent = new Vector3(-outward.y, outward.x, 0);
                var center = outward * .80f + Vector3.forward * .025f;
                glyphPoints[i] = new[] { center - .11f * tangent - .07f * outward,
                    center + .10f * outward, center + .11f * tangent - .07f * outward,
                    center - .07f * outward, center + .10f * outward };
                if(i%2!=0)
                    glyphPoints[i]=new[]{center-.105f*tangent-.092f*outward,center+.105f*tangent-.092f*outward,
                        center-.032f*tangent+.095f*outward,center+.105f*tangent+.062f*outward};
                glyphs[i] = Trace(tile.transform, .025f);
            }

            BuildDial();
            crack = Trace(transform, .042f);
            crack.positionCount = Seam.Length;
            crack.SetPositions(Seam);
            if (repair)
            {
                MakeRepairer(0,-.74f);
                MakeRepairer(1,.80f);
            }
            Sample(0);
        }

        public void Sample(float time)
        {
            float opening = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.65f,time));
            float fracture = repair ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, .88f, time)) : opening;
            AnimateVault(time,fracture);
            Pulse(time);
            for (int i = 0; i < segments.Length; i++)
            {
                float angle = (22.5f + i * 45) * Mathf.Deg2Rad;
                var outward = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                segments[i].localPosition = outward * (fracture * .24f) + Vector3.forward * (fracture * (i % 2 == 0 ? .15f : -.045f));
                segments[i].localRotation = Quaternion.Euler(fracture * 6 * Mathf.Sin(angle), 0, 0);

                float stroke = repair ? Mathf.Clamp01(time * 10 - i) : 1;
                bool lit = repair ? stroke > 0 : time < .31f + (i * 3 % 8) * .072f;
                glyphs[i].sharedMaterial = lit ? litGlyph : unlitGlyph;
                var points = glyphPoints[i];
                float written = stroke * (points.Length - 1);
                int full = Mathf.Min(points.Length - 2, Mathf.FloorToInt(written));
                var line = glyphs[i];
                line.enabled = stroke > 0;
                line.positionCount = full + 2;
                for (int p = 0; p <= full; p++) line.SetPosition(p, points[p]);
                line.SetPosition(full + 1, Vector3.Lerp(points[full], points[full + 1], written - full));
            }
            crack.enabled = fracture > .04f;
            crack.sharedMaterial = fractureLight;
            crack.transform.localPosition=Vector3.forward*fracture*.013f;
            crack.widthMultiplier = Mathf.Lerp(.012f, .045f, fracture);

            if (!repair) return;
            for (int i = 0; i < repairers.Length; i++)
            {
                float side = i == 0 ? -1 : 1;
                float sweep = Mathf.SmoothStep(0,1,Mathf.PingPong(time * 5 + i * .4f, 1));
                var shoulder=new Vector3(side*.72f,-.88f,.43f);
                var tip=new Vector3(side*Mathf.Lerp(.72f,.54f,sweep),Mathf.Lerp(-.86f,-.58f,sweep),.10f);
                if (time > .89f) tip = Vector3.Lerp(tip, shoulder + Vector3.down * .23f, Mathf.InverseLerp(.89f, 1, time));
                Stretch(arms[i], shoulder, Vector3.Lerp(shoulder, tip, .98f));
                tools[i].localPosition = tip;
                repairers[i].localRotation = Quaternion.Euler(0, side * (12f + sweep * 11f), 0);
            }
        }

        void MakeRepairer(int i, float x)
        {
            var actor = new GameObject("Repairer " + (i + 1)).transform;
            actor.SetParent(transform, false);
            actor.localPosition=new Vector3(x,-1.01f,.45f);
            actor.localScale=Vector3.one*.44f;
            repairers[i] = actor;
            Primitive("Robe", PrimitiveType.Capsule, actor, new Vector3(0, -.20f, 0),
                new Vector3(.35f, .50f, .32f), Quaternion.identity, cloth);
            Primitive("Shoulders", PrimitiveType.Sphere, actor, new Vector3(0, .17f, 0),
                new Vector3(.48f, .30f, .33f), Quaternion.identity, hood);
            Primitive("Hood", PrimitiveType.Sphere, actor, new Vector3(0, .42f, 0),
                new Vector3(.28f, .33f, .29f), Quaternion.identity, hood);
            arms[i] = Primitive("Drawing arm", PrimitiveType.Capsule, transform, Vector3.zero,
                Vector3.one, Quaternion.identity, cloth);
            tools[i] = Primitive("Runic stylus", PrimitiveType.Sphere, transform, Vector3.zero,
                Vector3.one * .044f, Quaternion.identity, sparks);
        }

        static void Stretch(Transform arm, Vector3 start, Vector3 end)
        {
            Vector3 delta = end - start;
            arm.localPosition = (start + end) * .5f;
            arm.localRotation = Quaternion.FromToRotation(Vector3.up, delta);
            arm.localScale=new Vector3(.058f,delta.magnitude*.54f,.058f);
        }

        static Material Paint(Color color) =>
            new(Shader.Find("Universal Render Pipeline/Unlit")) { color = color };

        static Transform Primitive(string label, PrimitiveType shape, Transform parent, Vector3 position,
            Vector3 scale, Quaternion rotation, Material material)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = label;
            Destroy(part.GetComponent<Collider>());
            part.GetComponent<Renderer>().sharedMaterial = material;
            var t = part.transform;
            t.SetParent(parent, false);
            t.SetLocalPositionAndRotation(position, rotation);
            t.localScale = scale;
            return t;
        }

        LineRenderer Trace(Transform parent, float width)
        {
            var trace = new GameObject("Runic trace", typeof(LineRenderer)).GetComponent<LineRenderer>();
            trace.transform.SetParent(parent, false);
            trace.useWorldSpace = false;
            trace.sharedMaterial = litGlyph;
            trace.widthMultiplier = width;
            trace.numCapVertices = 4;
            trace.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return trace;
        }

        static Mesh Arc(float start)
        {
            const int divisions=10;
            var low=new Vector3[divisions+1];
            var high=new Vector3[divisions+1];
            for(int i=0;i<=divisions;i++)
            {
                float angle=(start+42f*i/divisions)*Mathf.Deg2Rad;
                var radial=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                low[i]=radial*.63f;
                high[i]=radial*(1.03f+Mathf.Sin(i*3.5f+start)*.008f);
            }
            return Extrude("Stone wedge",low,high,.19f);
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes) if (mesh) Destroy(mesh);
            Destroy(stone);
            Destroy(brass);
            Destroy(cloth);
            Destroy(hood);
            Destroy(litGlyph);
            Destroy(sparks);
            Destroy(unlitGlyph);
            Destroy(fractureLight);
            foreach(var mesh in coreMeshes)if(mesh)Destroy(mesh);
            if(vaultMaterial)Destroy(vaultMaterial);
            foreach(var mesh in inlays)if(mesh)Destroy(mesh);
            if(gilt)Destroy(gilt);
        }
    }
}

