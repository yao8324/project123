using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArcaneArchive.Core;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
 public static class KnightSurfaceMaterialBuild
 {
  const string Root="Assets/Art/Bosses/Knight/AnatomyReviewR79";
  const string Source="Assets/Art/Bosses/Knight/AnatomyReviewR78";
  const string OldMaterials="Assets/Art/Bosses/Knight/SanctuaryR3/Materials/";
  const string Docs="Docs/KnightFidelity20261108/SurfaceRound70";
  public static void Run(){try{Build();KnightAnatomyCombatCheck.Run();}catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}}
  static Material Make(string name,Material source,float bump)
  {
   var path=Root+"/Materials/R79_"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(!material){material=new Material(source);AssetDatabase.CreateAsset(material,path);}else EditorUtility.CopySerialized(source,material);material.name="R79_"+name;
   foreach(string suffix in new[]{"Albedo","Normal","Mask"}){
    string texturePath=Root+"/Textures/"+name+"_"+suffix+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);if(!importer)throw new Exception("Missing texture "+texturePath);
    importer.textureType=suffix=="Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=suffix=="Albedo";importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Repeat;importer.filterMode=FilterMode.Trilinear;importer.anisoLevel=4;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=false;importer.SaveAndReimport();
    var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);if(!texture||texture.width!=2048)throw new Exception("Unexpected texture import "+texturePath);
    material.SetTexture(suffix=="Albedo"?"_BaseMap":suffix=="Normal"?"_BumpMap":"_MetallicGlossMap",texture);
   }
   material.SetColor("_BaseColor",Color.white);material.SetFloat("_Smoothness",1);material.SetFloat("_SmoothnessTextureChannel",0);material.SetFloat("_BumpScale",bump);material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");material.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");EditorUtility.SetDirty(material);return material;
  }
  static void Build()
  {
   Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Docs);AssetDatabase.Refresh();
   string[] oldNames={"R3_Gunmetal_Foundation","R3_Ivory_Marble_Foundation","R3_Antique_Gold_Foundation"};string[] newNames={"GateSteel","IvoryMarble","AntiqueGold"};float[] bump={.45f,.35f,.15f};var materials=new Dictionary<Material,Material>();
   for(int i=0;i<oldNames.Length;i++){var old=AssetDatabase.LoadAssetAtPath<Material>(OldMaterials+oldNames[i]+".mat");if(!old)throw new Exception("Missing original surface material");materials.Add(old,Make(newNames[i],old,bump[i]));}
   var root=PrefabUtility.LoadPrefabContents(Source+"/KnightAnatomyArena.prefab");
   try{
    var arena=root.GetComponent<BossArena>();int changed=0;var counts=materials.Keys.ToDictionary(x=>x.name,x=>0);int collisionCount=root.GetComponentsInChildren<Collider>(true).Length;
    foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)){
     var slots=renderer.sharedMaterials;bool dirty=false;
     for(int i=0;i<slots.Length;i++)if(slots[i]&&materials.TryGetValue(slots[i],out var replacement)){counts[slots[i].name]++;slots[i]=replacement;changed++;dirty=true;}
     if(dirty)renderer.sharedMaterials=slots;
    }
    if(counts.Any(x=>x.Value==0))throw new Exception("A material family was not applied");
    if(arena.radius!=28||root.GetComponentsInChildren<Collider>(true).Length!=collisionCount)throw new Exception("Material pass changed gameplay geometry");
    var actor=arena.boss.GetComponent<SanctuaryR3CombatVisuals>().actor;if(actor.GetComponent<LODGroup>().lodCount!=2)throw new Exception("Knight LOD lost");
    var saved=PrefabUtility.SaveAsPrefabAsset(root,Root+"/KnightAnatomyArena.prefab").GetComponent<BossArena>();
    var config=Object.Instantiate(AssetDatabase.LoadAssetAtPath<KnightDefinition>(Source+"/KnightAnatomy.asset"));config.arena=saved;var previous=AssetDatabase.LoadAssetAtPath<KnightDefinition>(Root+"/KnightAnatomy.asset");if(previous){EditorUtility.CopySerialized(config,previous);Object.DestroyImmediate(config);config=previous;}else AssetDatabase.CreateAsset(config,Root+"/KnightAnatomy.asset");
    var scene=EditorSceneManager.OpenScene("Assets/Scenes/BossTests/Knight_Anatomy_R78_Review.unity");Object.FindFirstObjectByType<KnightTrialLauncher>().definition=config;EditorSceneManager.SaveScene(scene,KnightAnatomyCombatBuild.Scene);AssetDatabase.SaveAssets();
    File.WriteAllText(Docs+"/MaterialBuild.txt",string.Join("\n",counts.Select(x=>x.Key+" changed slots="+x.Value))+"\nTotal replaced="+changed+"\nOriginal materials untouched\n2048 maps: sRGB albedo, linear normal/mask, mipmapped, repeat, trilinear, 4x anisotropy\nCombat radius="+arena.radius+"; colliders="+collisionCount+"\nTwo knight LODs retained; actor materials not replaced\n");
   }finally{PrefabUtility.UnloadPrefabContents(root);}
  }
 }
}
