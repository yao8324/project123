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
    public static class KnightFidelityFacade
    {
        const string Root="Assets/Art/Bosses/Knight/SanctuaryR3";
        const string Name="R18_SealFacade";
        public static void ImportLimbReliefAndCheck()
        {
            // FBX-level remap also covers newly added ornaments in existing prefab variants.
            string path=Root+"/Paladin_R3_Animated.fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            var gold=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/R3_Wings_AntiqueGold.mat");
            if(!importer||!gold)throw new Exception("Knight FBX or gold material missing");
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"R3_Wings_AntiqueGold"),gold);
            importer.SaveAndReimport();
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/Paladin_R3_FirstPass.prefab");
            var relief=prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(x=>x.name.StartsWith("R21_")).ToArray();
            if(relief.Length!=4||relief.Any(x=>!x.sharedMesh||x.sharedMaterials.Any(m=>m!=gold)))
                throw new Exception("Four skinned R21 ornaments must resolve to the existing URP gold material");
            Directory.CreateDirectory("Docs/KnightFidelity20261108/ArmorRound10");
            File.WriteAllText("Docs/KnightFidelity20261108/ArmorRound10/UnityImport.txt",
                string.Join("\n",relief.Select(x=>x.name+": "+x.sharedMesh.vertexCount+" vertices; URP gold mapped")));
            SanctuaryR3CombatCheck.Run();
        }
        public static void ImportTorsoAndCheck()
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(Root+"/Paladin_R3_Animated.fbx");
            var ivory=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/R3_Armor_IvoryEnamel.mat");
            var gold=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/R3_Wings_AntiqueGold.mat");
            if(!importer||!ivory||!gold)throw new Exception("Torso import assets missing");
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"R3_Armor_IvoryEnamel"),ivory);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"R3_Wings_AntiqueGold"),gold);
            importer.SaveAndReimport();
            // The blade previously reused near-black joint steel and disappeared against the hall.
            string weaponPath=Root+"/Materials/R3_Weapon_BurnishedSteel.mat";
            var steel=AssetDatabase.LoadAssetAtPath<Material>(weaponPath);
            if(!steel){steel=new Material(ivory);steel.name="R3_Weapon_BurnishedSteel";AssetDatabase.CreateAsset(steel,weaponPath);}
            steel.SetColor("_BaseColor",new Color(.48f,.53f,.59f));steel.SetFloat("_Metallic",.88f);steel.SetFloat("_Smoothness",.45f);
            EditorUtility.SetDirty(steel);
            string actorPath=Root+"/Paladin_R3_FirstPass.prefab";
            var contents=PrefabUtility.LoadPrefabContents(actorPath);
            try {
                var blade=contents.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x=>x.name.StartsWith("S01_DiamondSectionBlade"));
                blade.sharedMaterial=steel;
                PrefabUtility.SaveAsPrefabAsset(contents,actorPath);
            }finally{PrefabUtility.UnloadPrefabContents(contents);}
            AssetDatabase.SaveAssets();
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(actorPath);
            var parts=prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(x=>x.name.StartsWith("R23_")).ToArray();
            if(parts.Length!=7||parts.Any(x=>!x.sharedMesh||x.sharedMaterials.Any(m=>m!=gold&&m!=ivory)))
                throw new Exception("Seven R23 armor parts must retain skinning and URP materials");
            Directory.CreateDirectory("Docs/KnightFidelity20261108/TorsoRound13");
            File.WriteAllText("Docs/KnightFidelity20261108/TorsoRound13/UnityImport.txt",string.Join("\n",parts.Select(x=>x.name+": "+x.sharedMesh.vertexCount+" vertices; material="+x.sharedMaterial.name)));
            SanctuaryR3CombatCheck.Run();
        }
        public static void ImportFoundationAndCheck()
        {
            string path=Root+"/Paladin_R3_Animated.fbx";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            foreach(string name in new[]{"R3_Armor_IvoryEnamel","R3_Wings_AntiqueGold","R3_Armor_ShadowSteel"})
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),name),AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/"+name+".mat"));
            importer.SaveAndReimport();
            // Rest joints changed. Old copied clips would reapply the old translations.
            var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
            int removed=0;
            foreach(string name in new[]{"A01_SlowWalk","A02_Dash","A03_JumpAttack"})
            {
                var clip=Object.Instantiate(clips.Single(c=>c.name.Contains(name)));clip.name=name+"_InPlace";
                foreach(var binding in AnimationUtility.GetCurveBindings(clip))
                    if((binding.path=="Root"||binding.path.EndsWith("/Root"))&&binding.propertyName.StartsWith("m_LocalPosition"))
                    {AnimationUtility.SetEditorCurve(clip,binding,null);removed++;}
                string output=Root+"/Animations/"+clip.name+".anim";
                var previous=AssetDatabase.LoadAssetAtPath<AnimationClip>(output);
                if(previous){EditorUtility.CopySerialized(clip,previous);Object.DestroyImmediate(clip);}
                else AssetDatabase.CreateAsset(clip,output);
            }
            if(removed<9)throw new Exception("New foundation clips did not strip all root translations");
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Docs/KnightFidelity20261108/FoundationRound14");
            File.WriteAllText("Docs/KnightFidelity20261108/FoundationRound14/AnimationImport.txt","Rebuilt all three in-place clips from R24 FBX; preserved asset GUIDs. Root translation curves removed: "+removed);
            SanctuaryR3CombatCheck.Run();
        }
        public static void CharacterAndCheck()
        {
            SanctuaryR3SurfacePass.RunFidelity();
            SanctuaryR3CombatCheck.Run();
        }
        public static void StoryAndCheck()
        {
            var config=AssetDatabase.LoadAssetAtPath<ArcaneArchive.Core.KnightDefinition>(Root+"/KnightR3.asset");
            config.openingDialogue="圣骑士：停下。封印门一旦关闭，外面的人就再也进不来了。";
            config.openingReply="你：蓝绳还系在转运箱上。撤离没有结束，我不会让你现在封门。";
            config.phaseDialogue="圣骑士：你身上的力量会让封印失效……我不能把他们交给一场赌局！";
            config.phaseReply="你：我知道自己是什么。但这一次，我要把他们带出去。";
            config.victoryNarrative="他的剑尖垂下，黄金羽翼收拢。门后的呼救仍未停止。\n圣骑士：那就证明你的选择。保持导流，我们一起带他们撤离。";
            config.defeatNarrative="圣骑士挡在封印门前，仍没有关门。\n还有人未能撤离。重新站起来，寻找守门誓约中的破绽。";
            EditorUtility.SetDirty(config);AssetDatabase.SaveAssets();
            SanctuaryR3CombatCheck.Run();
        }
        public static void FixEntryAndCheck()
        {
            var scene=EditorSceneManager.OpenScene(SanctuaryR3CombatBuilder.Scene);
            var entry=Object.FindFirstObjectByType<ArcaneArchive.Core.BossEncounter>();
            entry.transform.SetPositionAndRotation(new Vector3(-8,.08f,-.8f),Quaternion.Euler(0,90,0));
            EditorSceneManager.SaveScene(scene);
            SanctuaryR3CombatCheck.Run();
        }
        public static void Run()
        {
            string meshes=Root+"/FacadeMeshes";
            Directory.CreateDirectory(meshes);AssetDatabase.Refresh();G.Reset(meshes);
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/BossTests/Knight_Sanctuary_R3_Preview.unity");
            var previous=GameObject.Find(Name);if(previous)Object.DestroyImmediate(previous);
            var facade=G.Node(Name,null).transform;
            var ivory=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/R3_Ivory_Marble_Foundation.mat");
            var gold=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/R3_Antique_Gold_Foundation.mat");
            if(!ivory||!gold)throw new Exception("Facade material missing");
            foreach(float x in new[]{-25f,-17f,17f,25f})
            {
                var bay=G.Node("Layered blind arcade",facade,new Vector3(x,0,35.1f)).transform;
                for(int layer=0;layer<3;layer++)
                {
                    float width=3.1f+layer*.24f,z=-layer*.22f;
                    G.Arch("Carved pointed archivolt",bay,width,12,5+layer*.32f,.17f,z,ivory);
                    G.Arch("Inset gold archivolt",bay,width,12,5+layer*.32f,.035f,z-.17f,gold);
                    foreach(int side in new[]{-1,1})
                    {
                        float sx=side*width;
                        G.Lathe("Attached marble shaft",bay,new Vector3(sx,0,z),new[]{new Vector2(.25f,.65f),new Vector2(.22f,1),new Vector2(.17f,1.2f),new Vector2(.17f,11.65f),new Vector2(.29f,11.85f),new Vector2(.29f,12)},ivory,20);
                        foreach(float h in new[]{1.05f,6.4f,11.8f})G.Ring("Gilded shaft collar",bay,new Vector3(sx,h,z),.23f,.045f,gold);
                    }
                }
                // Smaller paired lancets and a quatrefoil make the relief legible at battle distance.
                foreach(float lx in new[]{-1.45f,1.45f})
                {
                    var lancet=G.Node("Inner lancet",bay,new Vector3(lx,0,-.12f)).transform;
                    G.Arch("Inner lancet stone",lancet,1.22f,9.8f,2.5f,.12f,0,ivory);
                    G.Arch("Inner lancet gilding",lancet,1.22f,9.8f,2.5f,.025f,-.12f,gold);
                    foreach(float dx in new[]{-1.22f,1.22f})G.Tube("Lancet stile",lancet,new[]{new Vector3(dx,2,0),new Vector3(dx,9.8f,0)},.10f,ivory);
                }
                for(int petal=0;petal<4;petal++)
                {
                    float a=petal*Mathf.PI/2;
                    G.Ring("Quatrefoil stone tracery",bay,new Vector3(Mathf.Sin(a)*.52f,14.1f+Mathf.Cos(a)*.52f,-.20f),.65f,.10f,ivory,true);
                    G.Ring("Quatrefoil gold reveal",bay,new Vector3(Mathf.Sin(a)*.52f,14.1f+Mathf.Cos(a)*.52f,-.31f),.65f,.025f,gold,true);
                }
                G.Box("Carved arcade footing",bay,new Vector3(0,.35f,-.15f),new Vector3(7.6f,.7f,1.15f),ivory,.1f);
                G.Box("Upper cornice",bay,new Vector3(0,18.8f,0),new Vector3(7.8f,.3f,.7f),ivory,.06f);
                G.Box("Cornice gold inset",bay,new Vector3(0,18.65f,-.37f),new Vector3(7.6f,.055f,.05f),gold,.01f);
            }
            foreach(float x in new[]{-21f,21f}) {
                G.Ring("Spandrel stone medallion",facade,new Vector3(x,21.5f,35.0f),1.65f,.16f,ivory,true);
                G.Ring("Spandrel gold medallion",facade,new Vector3(x,21.5f,34.82f),1.65f,.04f,gold,true);
                for(int petal=0;petal<8;petal++){
                    float a=petal*Mathf.PI/4;
                    G.Ring("Spandrel rosette",facade,new Vector3(x+Mathf.Sin(a)*.82f,21.5f+Mathf.Cos(a)*.82f,34.95f),.53f,.055f,ivory,true);
                }
            }
            G.Combine(facade,"R18_SealFacade");
            foreach(var renderer in facade.GetComponentsInChildren<Renderer>())
                if(renderer.bounds.min.z<28.5f)throw new Exception("Facade intrudes into combat clearance");
            var arena=PrefabUtility.LoadPrefabContents(Root+"/KnightR3Arena.prefab");
            try {
                var old=arena.transform.Find(Name);if(old)Object.DestroyImmediate(old.gameObject);
                var copy=Object.Instantiate(facade.gameObject,arena.transform);copy.name=Name;
                PrefabUtility.SaveAsPrefabAsset(arena,Root+"/KnightR3Arena.prefab");
            }finally{PrefabUtility.UnloadPrefabContents(arena);}
            var oldVault=GameObject.Find("R19_VaultRibs");if(oldVault)Object.DestroyImmediate(oldVault);
            var vault=G.Node("R19_VaultRibs",null).transform;
            foreach(float z in new[]{-24f,-12f,0f,12f,24f}) {
                foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1}) {
                    var points=new Vector3[65];var fillet=new Vector3[65];
                    for(int i=0;i<points.Length;i++){
                        float t=i/64f,u=1-t;
                        float y=24+12*Mathf.Sqrt(Mathf.Max(0,4-(1+u)*(1+u)))/Mathf.Sqrt(3);
                        points[i]=new Vector3(side*30*u,y-.56f,z+end*6*u);fillet[i]=points[i]-Vector3.up*.30f;
                    }
                    G.Tube("Deep intersecting vault moulding",vault,points,.28f,ivory,12);
                    G.Tube("Recessed gold groin fillet",vault,fillet,.045f,gold,8);
                }
                // Short crown liernes produce a four-point star around the carved boss.
                var star=new Vector3[129];var goldStar=new Vector3[129];
                for(int i=0;i<star.Length;i++){
                    float a=i*Mathf.PI*2/128,r=2.5f+1.5f*Mathf.Cos(4*a);
                    float x=Mathf.Cos(a)*r,localZ=Mathf.Sin(a)*r*.48f;
                    float px=Mathf.Sqrt(Mathf.Max(0,4-Mathf.Pow(1+Mathf.Abs(x)/30,2)))/Mathf.Sqrt(3);
                    float pz=Mathf.Sqrt(Mathf.Max(0,4-Mathf.Pow(1+Mathf.Abs(localZ)/6,2)))/Mathf.Sqrt(3);
                    star[i]=new Vector3(x,24+12*Mathf.Max(px,pz)-.48f,z+localZ);goldStar[i]=star[i]-Vector3.up*.18f;
                }
                G.Tube("Star crown lierne",vault,star,.16f,ivory,10);
                G.Tube("Star crown gilding",vault,goldStar,.035f,gold,8);
                G.Lathe("Pendant floral keystone",vault,new Vector3(0,35.5f,z),new[]{new Vector2(.12f,-.85f),new Vector2(.32f,-.65f),new Vector2(.63f,-.28f),new Vector2(.85f,-.12f),new Vector2(.65f,.1f)},ivory,24);
                G.Ring("Keystone golden collar",vault,new Vector3(0,35.2f,z),.62f,.06f,gold);
            }
            G.Combine(vault,"R19_VaultRibs");
            foreach(var renderer in vault.GetComponentsInChildren<Renderer>())if(renderer.bounds.min.y<22)throw new Exception("Ceiling rib enters gameplay height");
            var vaultArena=PrefabUtility.LoadPrefabContents(Root+"/KnightR3Arena.prefab");
            try {
                var old=vaultArena.transform.Find(vault.name);if(old)Object.DestroyImmediate(old.gameObject);
                var copy=Object.Instantiate(vault.gameObject,vaultArena.transform);copy.name=vault.name;
                PrefabUtility.SaveAsPrefabAsset(vaultArena,Root+"/KnightR3Arena.prefab");
            }finally{PrefabUtility.UnloadPrefabContents(vaultArena);}
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            SanctuaryR3SurfacePass.RunFidelity();
            Debug.Log("R18_FACADE_COMPLETE: four layered bays, 2 combined renderers, clearance outside 28m arena.");
        }
    }
}
