using System.Collections.Generic;
using ArcaneArchive.Core;
using TMPro;
using UnityEngine;

namespace ArcaneArchive.Visuals
{
    // Gate furnishings in campaign coordinates. Opening, actual hall, cover and recovered library share this mesh recipe.
    public sealed class ChimeHallLandmarks : MonoBehaviour
    {
        private static readonly Color Bronze = new(.62f,.40f,.19f);
        private static readonly Color Gold = new(.92f,.72f,.38f);
        private static readonly Color Stone = new(.34f,.28f,.22f);
        private readonly List<Object> assets = new();
        private Material surface;
        private Mesh litLantern, unlitLantern;
        private MeshFilter innerLantern;
        private Transform minuteHand, hourHand;
        private TMP_Text reading;
        private Light innerLight;
        private string clock;
        private bool? innerLit;

        public static ChimeHallLandmarks Create(Transform parent, int layer, string clock, bool bothLit)
        {
            var root = new GameObject("Shared gate · clock and pair of lamps");
            root.transform.SetParent(parent,false);
            root.layer=layer;
            var landmarks=root.AddComponent<ChimeHallLandmarks>();
            landmarks.Build();
            landmarks.SetState(clock,bothLit);
            return landmarks;
        }

        private T Own<T>(T asset) where T : Object { assets.Add(asset); return asset; }

        private Transform Render(string label, Transform parent, Mesh mesh, Vector3 position)
        {
            var obj=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            obj.layer=gameObject.layer;
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition=position;
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=surface;
            return obj.transform;
        }

        private void Build()
        {
            surface=Own(new Material(Resources.Load<Shader>("WorldMerge/ArtifactDetail")));
            var face=new WorldMergeMeshBuilder();
            face.Ring(new Vector3(0,0,-.045f),.29f,.58f,0,360,Stone,64);
            face.Ring(Vector3.zero,.54f,.16f,0,360,Bronze,64);
            face.Ring(new Vector3(0,0,.025f),.235f,.47f,0,360,new Color(.105f,.14f,.14f),64);
            face.Ring(new Vector3(0,0,.035f),.47f,.022f,0,360,Gold,64);
            for(int tick=0;tick<60;tick++)
            {
                float angle=tick*6f*Mathf.Deg2Rad;
                bool hour=tick%5==0;
                var center=new Vector3(Mathf.Sin(angle)*.405f,Mathf.Cos(angle)*.405f,.05f);
                face.Beam(center,new Vector3(hour?.028f:.012f,hour?.078f:.027f,.014f),hour?Gold:Bronze,-tick*6);
            }
            face.Ring(new Vector3(0,0,.065f),.025f,.05f,0,360,Gold,24);
            var clockFace=Render("Tower clock face",transform,Own(face.Build("Chime clock housing")),new Vector3(0,3.4f,3.53f));
            var minutes=new WorldMergeMeshBuilder();
            minutes.Beam(new Vector3(0,.15f,0),new Vector3(.019f,.32f,.017f),Gold);
            var hours=new WorldMergeMeshBuilder();
            hours.Beam(new Vector3(0,.1f,0),new Vector3(.043f,.23f,.024f),Bronze);
            hourHand=Render("Hour hand",clockFace,Own(hours.Build("Clock hour hand")),new Vector3(0,0,.079f));
            minuteHand=Render("Minute hand",clockFace,Own(minutes.Build("Clock minute hand")),new Vector3(0,0,.103f));
            var label=new GameObject("Clock reading",typeof(TextMeshPro));
            label.layer=gameObject.layer;
            label.transform.SetParent(clockFace,false);
            label.transform.localPosition=new Vector3(0,-.30f,.12f);
            label.transform.localRotation=Quaternion.Euler(0,180,0);
            label.transform.localScale=Vector3.one*.065f;
            reading=label.GetComponent<TMP_Text>();
            reading.font=Own(LibraryFonts.Create());
            reading.rectTransform.sizeDelta=new Vector2(5,1.6f);
            reading.fontSize=4;
            reading.alignment=TextAlignmentOptions.Center;
            reading.color=Gold;

            var plinth=new WorldMergeMeshBuilder();
            plinth.Beam(new Vector3(0,.31f,0),new Vector3(1.08f,.62f,.42f),Stone);
            plinth.Beam(new Vector3(0,.64f,0),new Vector3(1.18f,.085f,.48f),Bronze);
            plinth.Beam(new Vector3(0,.08f,0),new Vector3(1.14f,.12f,.46f),Bronze);
            plinth.Beam(new Vector3(0,.32f,.22f),new Vector3(.86f,.025f,.018f),Gold);
            var stand=Render("Paired lantern stone stand",transform,Own(plinth.Build("Paired lantern stand")),new Vector3(-2.4f,0,3.60f));
            if(gameObject.layer==0)
            {
                var collider=stand.gameObject.AddComponent<BoxCollider>();
                collider.center=new Vector3(0,.34f,0);
                collider.size=new Vector3(1.18f,.68f,.48f);
            }
            litLantern=Own(MemoryArtifactGeometry.CopperLantern(true));
            unlitLantern=Own(MemoryArtifactGeometry.CopperLantern(false));
            var outer=Render("Outer copper lantern",transform,litLantern,new Vector3(-2.14f,.69f,3.60f));
            var inner=Render("Inner copper lantern",transform,unlitLantern,new Vector3(-2.66f,.69f,3.60f));
            innerLantern=inner.GetComponent<MeshFilter>();
            AddLamp(outer);
            innerLight=AddLamp(inner);
        }

        private Light AddLamp(Transform parent)
        {
            var root=new GameObject("Lantern warm light",typeof(Light));
            root.layer=gameObject.layer;
            root.transform.SetParent(parent,false);
            root.transform.localPosition=Vector3.up*.27f;
            var light=root.GetComponent<Light>();
            light.type=LightType.Point;
            light.intensity=1.15f;
            light.range=2.4f;
            light.color=new Color(1f,.66f,.32f);
            light.cullingMask=gameObject.layer==0 ? ~0 : 1<<gameObject.layer;
            light.shadows=LightShadows.None;
            return light;
        }

        public void SetState(string time, bool bothLit)
        {
            if(clock!=time)
            {
                clock=time;
                reading.text=time;
                var parts=time.Split(':');
                if(parts.Length==2 && int.TryParse(parts[0],out int hour) && int.TryParse(parts[1],out int minute))
                {
                    minuteHand.localRotation=Quaternion.Euler(0,0,minute*6f);
                    hourHand.localRotation=Quaternion.Euler(0,0,(hour%12+minute/60f)*30f);
                }
            }
            if(innerLit!=bothLit)
            {
                innerLit=bothLit;
                innerLantern.sharedMesh=bothLit?litLantern:unlitLantern;
                innerLight.enabled=bothLit;
            }
        }

        // Preserve authored detail and materials. A shared daylight finish only alters base colors and local lighting.
        public static void RestoreAppearance(Transform model, int layer)
        {
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials=renderer.sharedMaterials;
                for(int index=0;index<materials.Length;index++)
                {
                    var material=materials[index];
                    if(!material)continue;
                    var property=material.HasProperty("_BaseColor") ? "_BaseColor" : material.HasProperty("_Color") ? "_Color" : null;
                    if(property==null)continue;
                    var original=material.GetColor(property);
                    var name=renderer.name.ToLowerInvariant();
                    bool metal=name.Contains("brass")||name.Contains("gold")||name.Contains("bronze")||name.Contains("gilt");
                    bool wood=name.Contains("wood")||name.Contains("joinery")||name.Contains("walnut")||name.Contains("door");
                    var target=metal?new Color(.86f,.67f,.35f):wood?new Color(.68f,.48f,.32f):new Color(.91f,.89f,.79f);
                    var color=Color.Lerp(original,target,metal||wood?.30f:.42f);
                    color.a=original.a;
                    var block=new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(block,index);
                    block.SetColor(property,color);
                    renderer.SetPropertyBlock(block,index);
                }
            }
            foreach(var light in model.GetComponentsInChildren<Light>(true))
            {
                light.cullingMask=1<<layer;
                light.intensity*=1.30f;
                light.color=Color.Lerp(light.color,new Color(1f,.89f,.72f),.55f);
            }
        }

        private void OnDestroy() { foreach(var asset in assets) if(asset) Destroy(asset); }
    }
}
