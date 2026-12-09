using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using ArcaneArchive.Core;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
    public static class KnightAnatomyCombatBuild
    {
        public static string Root => Argument("-knight-review-root", "Assets/Art/Bosses/Knight/AnatomyCombat");
        public static string Scene => Argument("-knight-review-scene", "Assets/Scenes/BossTests/Knight_Anatomy_Combat.unity");
        static string Argument(string name,string fallback) { var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,name);return i>=0&&i+1<args.Length?args[i+1]:fallback; }
        public static string Docs { get { var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-knight-review-docs");return i>=0&&i+1<args.Length?args[i+1]:"Docs/KnightFidelity20261108/IntegrationRound28"; } }
        public static void Run(){try{Build();KnightAnatomyCombatCheck.Run();}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
        public static void PromoteAndCheckCampaign()
        {
            try {
                if(!File.ReadAllText(Docs+"/RuntimeCheck.txt").EndsWith("Failure: none"))throw new Exception("Anatomical combat acceptance must pass before promotion");
                var source=AssetDatabase.LoadAssetAtPath<KnightDefinition>(SanctuaryR3CombatBuilder.Config);
                var arena=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"/KnightAnatomyArena.prefab").GetComponent<BossArena>();
                var campaign=AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/Art/ThreeBoss/Campaign.asset");
                if(campaign.chapters[2].knight!=source)throw new Exception("Campaign third chapter does not use the expected knight definition");
                string previous=AssetDatabase.GetAssetPath(source.arena);source.arena=arena;EditorUtility.SetDirty(source);AssetDatabase.SaveAssets();
                File.WriteAllText(Docs+"/Promotion.txt","Production knight arena replaced after controlled runtime checks.\nPrevious arena="+previous+"\nCurrent arena="+AssetDatabase.GetAssetPath(source.arena)+"\nThird book chapter references this same KnightR3 definition.\nCombat/story values retained.\n");
                if(File.Exists("Docs/ThreeBoss/Acceptance.txt")&&!File.Exists(Docs+"/CampaignAcceptanceBeforeR38.txt"))File.Copy("Docs/ThreeBoss/Acceptance.txt",Docs+"/CampaignAcceptanceBeforeR38.txt");
                ThreeBossCampaignAcceptance.Run();
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static void BuildWindowsR38()
        {
            try {
                if(!File.ReadAllText("Docs/ThreeBoss/Acceptance.txt").TrimEnd().EndsWith("Failure: none"))throw new Exception("Campaign acceptance must pass before packaging");
                if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))throw new Exception("Windows build support is unavailable");
                string output=Path.GetFullPath("Builds/FullGame_R38_20261108/IMMonster.exe");Directory.CreateDirectory(Path.GetDirectoryName(output));
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ThreeBossBuilder.Scene},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4HC});
                File.WriteAllText(Docs+"/WindowsBuild.txt",$"Result: {report.summary.result}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\nBytes: {report.summary.totalSize}\nSeconds: {report.summary.totalTime.TotalSeconds}\nOutput: {output}\nWindows native playthrough not performed.\n");
                if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("R38 Windows build failed");
                EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static T Save<T>(T value,string path) where T:Object
        {var old=AssetDatabase.LoadAssetAtPath<T>(path);if(old){EditorUtility.CopySerialized(value,old);Object.DestroyImmediate(value);return old;}AssetDatabase.CreateAsset(value,path);return value;}
        public static void Build()
        {
            Directory.CreateDirectory(Root+"/Animations");Directory.CreateDirectory(Docs);AssetDatabase.Refresh();
            string file=Root+"/"+Argument("-knight-review-fbx","Paladin_Anatomy_R38.fbx");AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
            var importer=(ModelImporter)AssetImporter.GetAtPath(file);importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation=true;importer.isReadable=true;importer.importLights=false;importer.importCameras=false;importer.optimizeGameObjects=false;
            importer.skinWeights=ModelImporterSkinWeights.Custom;importer.maxBonesPerVertex=32;importer.minBoneWeight=.000001f;
            var definitions=importer.defaultClipAnimations;foreach(var c in definitions){c.keepOriginalPositionXZ=true;c.keepOriginalPositionY=true;c.keepOriginalOrientation=true;c.loopTime=false;}importer.clipAnimations=definitions;importer.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(file);if(!model)throw new Exception("R38 model missing");
            var arenaRoot=PrefabUtility.LoadPrefabContents(Argument("-knight-source-arena",SanctuaryR3CombatBuilder.Root+"/KnightR3Arena.prefab"));
            try {
                var arena=arenaRoot.GetComponent<BossArena>();var adapter=arena.boss.GetComponent<SanctuaryR3CombatVisuals>();if(!adapter||!adapter.actor)throw new Exception("Existing R3 visual adapter missing");
                Object.DestroyImmediate(adapter.actor.gameObject);
                var actor=(GameObject)PrefabUtility.InstantiatePrefab(model,arena.boss);actor.name="Paladin_Anatomy_R38";actor.transform.localPosition=Vector3.zero;actor.transform.localRotation=Quaternion.Euler(0,180,0);actor.transform.localScale=Vector3.one;
                adapter.actor=actor.GetComponent<Animator>();adapter.actor.applyRootMotion=false;adapter.actor.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>()){
                    skin.updateWhenOffscreen=true;skin.quality=SkinQuality.Auto;
                    skin.sharedMaterials=skin.sharedMaterials.Select(m=>{
                        string name=System.Text.RegularExpressions.Regex.Replace(m.name,@"\.\d{3}$","");
                        var mat=AssetDatabase.LoadAssetAtPath<Material>(SanctuaryR3CombatBuilder.Root+"/Materials/"+name+".mat");
                        if(!mat&&name.StartsWith("R28_"))mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Bosses/Knight/AnatomyReview/Anatomy_Charcoal.mat");
                        if(!mat)throw new Exception("Missing existing material for "+name);return mat;
                    }).ToArray();
                }
                var clips=AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();int removed=0;
                adapter.clips=new[]{"A01_SlowWalk","A02_Dash","A03_JumpAttack"}.Select(name=>{
                    var original=clips.FirstOrDefault(c=>c.name.Contains(name));if(!original)throw new Exception("Missing clip "+name);
                    var clip=Object.Instantiate(original);clip.name="R38_"+name+"_InPlace";
                    foreach(var binding in AnimationUtility.GetCurveBindings(clip)){
                        string bone=binding.path.Split('/').Last();
                        // Root travel was authored on the anatomical pelvis. Combat owns world movement.
                        if((bone=="Root"||bone=="Pelvis")&&binding.propertyName.StartsWith("m_LocalPosition")){AnimationUtility.SetEditorCurve(clip,binding,null);removed++;}
                    }
                    return Save(clip,Root+"/Animations/"+clip.name+".anim");
                }).ToArray();
                if(removed<9)throw new Exception("Missing locomotion stripping, count="+removed);
                foreach(string name in new[]{"Root","Pelvis","Spine","Head","UpperArm.R","Forearm.R","Hand.R","UpperArm.L","Forearm.L","Hand.L","Thigh.R","Shin.R","Foot.R","Thigh.L","Shin.L","Foot.L"})
                    if(!actor.GetComponentsInChildren<Transform>().Any(t=>t.name==name))throw new Exception("Missing combat bone "+name);
                var saved=PrefabUtility.SaveAsPrefabAsset(arenaRoot,Root+"/KnightAnatomyArena.prefab").GetComponent<BossArena>();
                var source=AssetDatabase.LoadAssetAtPath<KnightDefinition>(SanctuaryR3CombatBuilder.Config);var config=Object.Instantiate(source);config.arena=saved;config=Save(config,Root+"/KnightAnatomy.asset");
                var scene=EditorSceneManager.OpenScene(SanctuaryR3CombatBuilder.Scene);var launcher=Object.FindFirstObjectByType<KnightTrialLauncher>();launcher.definition=config;
                var font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Art/ThreeBoss/ThreeBossChinese.asset");if(!font)throw new Exception("Campaign font missing");if(!font.HasCharacter('旦')){if(!font.TryAddCharacters("旦",out var missing))throw new Exception("Narrative glyph unavailable: "+missing);EditorUtility.SetDirty(font);}launcher.font=font;Object.FindFirstObjectByType<BossEncounter>().combatFont=font;EditorSceneManager.SaveScene(scene,Scene);
                AssetDatabase.SaveAssets();File.WriteAllText(Docs+"/UnityBuild.txt","R38 anatomical rig wired to existing combat and copied story configuration.\nSkinned meshes="+actor.GetComponentsInChildren<SkinnedMeshRenderer>().Length+"\nRemoved movement curves="+removed+"\nScene="+Scene+"\nProduction config uses this arena="+(source.arena==saved)+"\n");
            }finally{PrefabUtility.UnloadPrefabContents(arenaRoot);}
        }
    }
}
