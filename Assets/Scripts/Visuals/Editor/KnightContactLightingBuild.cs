using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using ArcaneArchive.Core;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
    public static class KnightContactLightingBuild
    {
        public static void Run()
        {
            try
            {
                const string sourceRoot="Assets/Art/Bosses/Knight/AnatomyReviewR92";
                string root=KnightAnatomyCombatBuild.Root,docs=KnightAnatomyCombatBuild.Docs;
                Directory.CreateDirectory(root);Directory.CreateDirectory(docs);AssetDatabase.Refresh();
                string arenaPath=root+"/KnightAnatomyArena.prefab";
                if(!AssetDatabase.LoadAssetAtPath<GameObject>(arenaPath)&&!AssetDatabase.CopyAsset(sourceRoot+"/KnightAnatomyArena.prefab",arenaPath))throw new Exception("Could not clone source arena");
                var original=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Art/Bosses/Knight/SanctuaryR3/Lighting/R3URP.asset");
                string pipePath=root+"/R93ContactLighting.asset";
                var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipePath);
                if(!pipeline){pipeline=Object.Instantiate(original);AssetDatabase.CreateAsset(pipeline,pipePath);}
                var originalSerialized=new SerializedObject(original);var sourceRenderer=(UniversalRendererData)originalSerialized.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue;
                string rendererPath=root+"/R93Renderer.asset";
                var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if(!renderer){renderer=Object.Instantiate(sourceRenderer);AssetDatabase.CreateAsset(renderer,rendererPath);}
                var ao=renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
                if(!ao){ao=ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();ao.name="Knight contact shading";AssetDatabase.AddObjectToAsset(ao,renderer);renderer.rendererFeatures.Add(ao);}
                var settings=new SerializedObject(ao);
                settings.FindProperty("m_Settings.Intensity").floatValue=1.2f;
                settings.FindProperty("m_Settings.Radius").floatValue=.10f;
                settings.FindProperty("m_Settings.DirectLightingStrength").floatValue=.5f;
                settings.FindProperty("m_Settings.Downsample").boolValue=false;
                settings.FindProperty("m_Settings.Source").enumValueIndex=1;
                settings.FindProperty("m_Settings.Samples").enumValueIndex=1;
                settings.FindProperty("m_Settings.AfterOpaque").boolValue=false;
                settings.ApplyModifiedPropertiesWithoutUndo();ao.SetActive(true);ao.Create();EditorUtility.SetDirty(ao);EditorUtility.SetDirty(renderer);renderer.SetDirty();
                var ps=new SerializedObject(pipeline);ps.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue=renderer;ps.FindProperty("m_AdditionalLightShadowsSupported").boolValue=true;ps.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pipeline);
                var contents=PrefabUtility.LoadPrefabContents(arenaPath);
                try
                {
                    var lighting=contents.GetComponent<KnightSanctuaryLighting>();if(!lighting)throw new Exception("Lighting owner missing");lighting.pipeline=pipeline;
                    foreach(var light in contents.GetComponentsInChildren<Light>(true))
                    {
                        if(light.name=="R3_NaveBounceFill")light.intensity=88;
                        if(light.name=="R3_InteriorFill")light.intensity=72;
                    }
                    var keyTransform=contents.transform.Find("R93_WindowKey");
                    var key=keyTransform?keyTransform.GetComponent<Light>():new GameObject("R93_WindowKey").AddComponent<Light>();
                    key.transform.SetParent(contents.transform,false);key.transform.localPosition=new Vector3(-8,10,8);key.transform.localRotation=Quaternion.LookRotation(new Vector3(0,1.2f,0)-key.transform.localPosition);
                    key.type=LightType.Spot;key.range=55;key.spotAngle=100;key.innerSpotAngle=65;key.intensity=300;key.color=new Color(1,.94f,.84f);key.shadows=LightShadows.Soft;key.shadowBias=.03f;key.shadowNormalBias=.08f;key.shadowNearPlane=.1f;
                    PrefabUtility.SaveAsPrefabAsset(contents,arenaPath);
                }
                finally{PrefabUtility.UnloadPrefabContents(contents);}
                var arena=AssetDatabase.LoadAssetAtPath<GameObject>(arenaPath).GetComponent<BossArena>();
                var source=AssetDatabase.LoadAssetAtPath<GameObject>(sourceRoot+"/KnightAnatomyArena.prefab").GetComponent<BossArena>();
                var currentSkins=arena.boss.GetComponentsInChildren<SkinnedMeshRenderer>(true);var oldSkins=source.boss.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if(currentSkins.Length!=oldSkins.Length)throw new Exception("Renderer count changed");
                foreach(var skin in currentSkins){var before=oldSkins.Single(x=>x.name==skin.name);if(before.sharedMesh!=skin.sharedMesh||!before.sharedMaterials.SequenceEqual(skin.sharedMaterials))throw new Exception("Geometry/material changed: "+skin.name);}
                if(arena.GetComponentsInChildren<Collider>(true).Length!=source.GetComponentsInChildren<Collider>(true).Length)throw new Exception("Collider count changed");
                string configPath=root+"/KnightAnatomy.asset";var config=AssetDatabase.LoadAssetAtPath<KnightDefinition>(configPath);
                if(!config){config=Object.Instantiate(AssetDatabase.LoadAssetAtPath<KnightDefinition>(sourceRoot+"/KnightAnatomy.asset"));AssetDatabase.CreateAsset(config,configPath);}config.arena=arena;EditorUtility.SetDirty(config);
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/BossTests/Knight_Anatomy_R92_Review.unity");Object.FindFirstObjectByType<KnightTrialLauncher>().definition=config;EditorSceneManager.SaveScene(scene,KnightAnatomyCombatBuild.Scene);
                AssetDatabase.SaveAssets();
                File.WriteAllText(docs+"/PresentationBuild.txt","Source R92 meshes/materials and collider count verified unchanged.\nIndependent renderer/pipeline; only sanctuary owns pipeline while active.\nSSAO intensity=1.2 radius=0.10 direct=0.5; depth normals, full resolution, 8 samples.\nWindow key spot intensity=300, range=55, cone=100, soft shadows; nave fill=88 interior fill=72.\nPerformance not measured.\n");
                KnightAnatomyCombatCheck.Run();
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
        }
    }
}
