using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArcaneArchive.Core;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
    public static class KnightDistanceLodBuild
    {
        const string Root="Assets/Art/Bosses/Knight/AnatomyReviewR77";
        const string Source="Assets/Art/Bosses/Knight/AnatomyReviewR76";
        const string Docs="Docs/KnightFidelity20261108/PerformanceRound68";
        public static void Run()
        {
            try { Build();KnightAnatomyCombatCheck.Run(); }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
        }
        static void Build()
        {
            BuildAt(Root,Source,Docs,Root+"/Paladin_R76_LOD1.fbx","Assets/Scenes/BossTests/Knight_Anatomy_R76_Review.unity");
        }
        public static void BuildAt(string Root,string Source,string Docs,string file,string sourceScene)
        {
            Directory.CreateDirectory(Docs);AssetDatabase.Refresh();
            var importer=(ModelImporter)AssetImporter.GetAtPath(file);
            if(!importer)throw new Exception("Distance FBX not imported");
            importer.animationType=ModelImporterAnimationType.Generic;importer.importAnimation=false;importer.isReadable=true;importer.importLights=false;importer.importCameras=false;importer.optimizeGameObjects=false;
            importer.skinWeights=ModelImporterSkinWeights.Custom;importer.maxBonesPerVertex=32;importer.minBoneWeight=.000001f;importer.SaveAndReimport();
            var lowModel=AssetDatabase.LoadAssetAtPath<GameObject>(file);
            var root=PrefabUtility.LoadPrefabContents(Source+"/KnightAnatomyArena.prefab");
            try {
                var arena=root.GetComponent<BossArena>();var actor=arena.boss.GetComponent<SanctuaryR3CombatVisuals>().actor;
                var high=actor.GetComponentsInChildren<SkinnedMeshRenderer>();
                var bones=high.SelectMany(x=>x.bones).Distinct().ToDictionary(x=>x.name);
                var low=new System.Collections.Generic.List<Renderer>();long highVertices=0,lowVertices=0;
                foreach(var src in lowModel.GetComponentsInChildren<SkinnedMeshRenderer>()){
                    var match=high.Single(x=>x.name==src.name);
                    if(src.sharedMesh.bindposes.Length!=src.bones.Length)throw new Exception("Distance bind pose count differs");
                    var remapped=src.bones.Select(x=>bones.TryGetValue(x.name,out var bone)?bone:throw new Exception("Missing shared bone "+x.name)).ToArray();
                    // Both exports use the exact same rest skeleton. Check matrices by bone name.
                    for(int i=0;i<src.bones.Length;i++){
                        int hi=Array.FindIndex(match.bones,x=>x.name==src.bones[i].name);
                        if(hi<0)throw new Exception("Distance bone missing from matching near mesh");
                        for(int k=0;k<16;k++)if(Mathf.Abs(src.sharedMesh.bindposes[i][k]-match.sharedMesh.bindposes[hi][k])>.0001f)throw new Exception("Distance bind pose drift: "+src.name);
                    }
                    var go=new GameObject("Distance_"+src.name);go.transform.SetParent(match.transform.parent,false);go.transform.localPosition=match.transform.localPosition;go.transform.localRotation=match.transform.localRotation;go.transform.localScale=match.transform.localScale;
                    var skin=go.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=src.sharedMesh;skin.sharedMaterials=match.sharedMaterials;skin.bones=remapped;skin.rootBone=match.rootBone;skin.localBounds=match.localBounds;skin.quality=SkinQuality.Auto;skin.updateWhenOffscreen=false;low.Add(skin);
                    lowVertices+=skin.sharedMesh.vertexCount;
                }
                foreach(var h in high){highVertices+=h.sharedMesh.vertexCount;h.updateWhenOffscreen=false;}
                if(high.Length!=low.Count||lowVertices>=highVertices*.55)throw new Exception("Insufficient distance reduction or renderer mismatch");
                var group=actor.gameObject.AddComponent<LODGroup>();group.fadeMode=LODFadeMode.None;group.SetLODs(new[]{new LOD(.30f,high.Cast<Renderer>().ToArray()),new LOD(0,low.ToArray())});group.localReferencePoint=new Vector3(0,1.2f,0);group.size=6;group.animateCrossFading=false;
                var saved=PrefabUtility.SaveAsPrefabAsset(root,Root+"/KnightAnatomyArena.prefab").GetComponent<BossArena>();
                var config=Object.Instantiate(AssetDatabase.LoadAssetAtPath<KnightDefinition>(Source+"/KnightAnatomy.asset"));config.arena=saved;
                var old=AssetDatabase.LoadAssetAtPath<KnightDefinition>(Root+"/KnightAnatomy.asset");if(old){EditorUtility.CopySerialized(config,old);Object.DestroyImmediate(config);config=old;}else AssetDatabase.CreateAsset(config,Root+"/KnightAnatomy.asset");
                var scene=EditorSceneManager.OpenScene(sourceScene);Object.FindFirstObjectByType<KnightTrialLauncher>().definition=config;EditorSceneManager.SaveScene(scene,KnightAnatomyCombatBuild.Scene);AssetDatabase.SaveAssets();
                File.WriteAllText(Docs+"/LODBuild.txt",$"Near vertices={highVertices}\nDistance vertices={lowVertices}\nReduction={1.0-(double)lowVertices/highVertices:P2}\nRenderers per level={high.Length}\nShared Animator count={actor.GetComponentsInChildren<Animator>().Length}\nShared rest bind matrices verified by bone name\nNear transition=.30 screen relative height; group size=6m; no far culling\nNear geometry unchanged; performance FPS not measured\n");
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }
    }
}
