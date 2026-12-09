using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using G=ArcaneArchive.Visuals.Editor.KnightSanctuaryGeometry;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
    public static class KnightFidelityEntrance
    {
        const string Root="Assets/Art/Bosses/Knight/SanctuaryR3";
        const string Name="R22_EntranceFacade";
        public static void RunAndCheck()
        {
            string folder=Root+"/EntranceMeshes";
            Directory.CreateDirectory(folder);AssetDatabase.Refresh();G.Reset(folder);
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/BossTests/Knight_Sanctuary_R3_Preview.unity");
            var old=GameObject.Find(Name);if(old)Object.DestroyImmediate(old);
            var root=G.Node(Name,null,new Vector3(0,0,-35.1f)).transform;
            root.rotation=Quaternion.Euler(0,180,0);
            var stone=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/R3_Ivory_Marble_Foundation.mat");
            var gold=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/R3_Antique_Gold_Foundation.mat");
            var dark=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/R3_Bluegrey_Marble_Foundation.mat");
            if(!stone||!gold||!dark)throw new Exception("Entrance materials missing");
            foreach(float x in new[]{-26f,-18f,-10f,10f,18f,26f})
            {
                var bay=G.Node("Recessed entrance arcade",root,new Vector3(x,0,0)).transform;
                for(int layer=0;layer<3;layer++)
                {
                    float w=2.8f+layer*.24f,z=-.22f*layer;
                    G.Arch("Layered marble archivolt",bay,w,11.4f,4.8f+layer*.25f,.16f,z,stone);
                    G.Arch("Gold archivolt reveal",bay,w,11.4f,4.8f+layer*.25f,.027f,z-.15f,gold);
                    foreach(int side in new[]{-1,1})
                    {
                        var shaft=new Vector3(side*w,0,z);
                        G.Lathe("Attached shaft",bay,shaft,new[]{new Vector2(.26f,.3f),new Vector2(.26f,.65f),new Vector2(.15f,.9f),new Vector2(.15f,11),new Vector2(.30f,11.2f),new Vector2(.30f,11.4f)},stone,20);
                        foreach(float y in new[]{.8f,5.8f,11.1f})G.Ring("Shaft gold collar",bay,new Vector3(side*w,y,z),.20f,.035f,gold);
                    }
                }
                foreach(float x2 in new[]{-1.3f,1.3f})
                {
                    var inner=G.Node("Paired blind lancet",bay,new Vector3(x2,0,-.12f)).transform;
                    G.Arch("Lancet head",inner,1.05f,9,2.6f,.10f,0,stone);
                    foreach(float side in new[]{-1.05f,1.05f})G.Tube("Lancet stile",inner,new[]{new Vector3(side,1.8f,0),new Vector3(side,9,0)},.075f,stone);
                }
                for(int petal=0;petal<4;petal++)
                {
                    float a=petal*Mathf.PI*.5f;
                    G.Ring("Quatrefoil carved stone",bay,new Vector3(Mathf.Sin(a)*.48f,13.7f+Mathf.Cos(a)*.48f,-.2f),.58f,.085f,stone,true);
                }
                G.Box("Arcade plinth",bay,new Vector3(0,.28f,-.2f),new Vector3(7.2f,.56f,.9f),stone,.07f);
                // A framed upper blind panel ties the facade to the side gallery cornice.
                G.Arch("Upper blind arch",bay,2.2f,21.1f,3.3f,.13f,0,stone);
                foreach(float sx in new[]{-2.2f,2.2f})G.Tube("Upper stile",bay,new[]{new Vector3(sx,19.1f,0),new Vector3(sx,21.1f,0)},.12f,stone);
                G.Tube("Upper middle mullion",bay,new[]{new Vector3(0,19.1f,-.05f),new Vector3(0,23.5f,-.05f)},.07f,stone);
            }
            foreach(float y in new[]{18.1f,18.6f})
            {
                G.Box("Continuous carved stringcourse",root,new Vector3(0,y,-.16f),new Vector3(62,.23f,.75f),stone,.05f);
                G.Box("Stringcourse inset gold",root,new Vector3(0,y-.12f,-.55f),new Vector3(61.8f,.04f,.04f),gold,.008f);
            }
            // Main entry retains its opening; the ornament stays outside the playable 28m circle.
            for(int i=0;i<3;i++)
            {
                float w=4.8f+i*.27f;
                G.Arch("Entrance crown archivolt",root,w,11.2f,6+i*.22f,.17f,-.15f-i*.2f,stone);
                G.Arch("Entrance crown gilt",root,w,11.2f,6+i*.22f,.03f,-.32f-i*.2f,gold);
            }
            var rose=G.Node("Carved entrance rose",root,new Vector3(0,24,-.12f)).transform;
            foreach(float radius in new[]{3.7f,4.1f,4.45f})G.Ring("Rose stone moulding",rose,Vector3.zero,radius,.14f,stone,true);
            G.Ring("Rose gold reveal",rose,new Vector3(0,0,-.16f),4.1f,.035f,gold,true);
            G.Ring("Rose centre",rose,new Vector3(0,0,-.16f),.7f,.13f,stone,true);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;var dir=new Vector3(Mathf.Sin(a),Mathf.Cos(a),0);
                G.Tube("Rose radial mullion",rose,new[]{dir*.8f,dir*3.7f},.07f,stone);
                G.Ring("Rose petal",rose,dir*2.7f, .85f,.07f,stone,true);
            }
            // Shallow vestibule gives the dark doorway real depth instead of an unbounded black cutout.
            G.Box("Vestibule rear stone",root,new Vector3(0,8,5),new Vector3(10,16,.5f),dark,.05f);
            foreach(float side in new[]{-4.8f,4.8f})G.Box("Vestibule return",root,new Vector3(side,8,2.5f),new Vector3(.4f,16,5),stone,.06f);
            G.Box("Vestibule ceiling",root,new Vector3(0,16,2.5f),new Vector3(10,.4f,5),stone,.06f);
            var glass=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/R3_LanternWarmGlass.mat");
            foreach(float x in new[]{-6.2f,6.2f})
            {
                var lantern=G.Node("Entrance maintenance lantern",root,new Vector3(x,4.8f,-.9f)).transform;
                G.Box("Warm lantern glass",lantern,Vector3.zero,new Vector3(.42f,.72f,.42f),glass,.04f);
                foreach(float y in new[]{-.42f,.42f})G.Box("Lantern frame cap",lantern,new Vector3(0,y,0),new Vector3(.62f,.12f,.62f),gold,.035f);
                foreach(float sx in new[]{-.26f,.26f})foreach(float sz in new[]{-.26f,.26f})
                    G.Tube("Lantern corner",lantern,new[]{new Vector3(sx,-.4f,sz),new Vector3(sx,.4f,sz)},.025f,gold);
                G.Tube("Lantern bracket",lantern,new[]{new Vector3(0,.6f,.75f),new Vector3(0,.6f,0),new Vector3(0,.42f,0)},.045f,gold);
                var light=G.Node("Entrance warm pool",lantern,new Vector3(0,0,-.45f)).AddComponent<Light>();
                light.type=LightType.Point;light.range=12;light.intensity=22;light.color=new Color(1,.58f,.28f);light.shadows=LightShadows.None;
            }
            var roseLight=G.Node("Cornice rose uplight",root,new Vector3(0,18.9f,-4)).AddComponent<Light>();
            roseLight.type=LightType.Spot;roseLight.range=18;roseLight.spotAngle=80;roseLight.intensity=110;
            roseLight.color=new Color(.93f,.86f,.70f);roseLight.shadows=LightShadows.None;
            roseLight.transform.LookAt(root.TransformPoint(new Vector3(0,24,0)));
            G.Combine(root,Name);
            var renderers=root.GetComponentsInChildren<Renderer>();
            if(renderers.Any(x=>x.bounds.max.z>-28.5f))throw new Exception("Entrance intrudes into combat clearance");
            string path=Root+"/KnightR3Arena.prefab";var arena=PrefabUtility.LoadPrefabContents(path);
            try {
                var previous=arena.transform.Find(Name);if(previous)Object.DestroyImmediate(previous.gameObject);
                var copy=Object.Instantiate(root.gameObject,arena.transform);copy.name=Name;
                PrefabUtility.SaveAsPrefabAsset(arena,path);
            }finally{PrefabUtility.UnloadPrefabContents(arena);}
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs/KnightFidelity20261108/EntranceRound11");
            File.WriteAllText("Docs/KnightFidelity20261108/EntranceRound11/Geometry.txt",
                "6 layered bays; 6 upper blind panels; 1 entrance rose; recessed vestibule.\nCombined renderers: "+renderers.Length+"\nNearest world Z: "+renderers.Max(x=>x.bounds.max.z)+"\nCombat radius 28m unchanged; no added collision.\n");
            SanctuaryR3SurfacePass.RunFidelity();
            SanctuaryR3CombatCheck.Run();
        }
    }
}
