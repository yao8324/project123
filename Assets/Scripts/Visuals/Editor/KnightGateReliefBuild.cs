using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArcaneArchive.Core;
using G=ArcaneArchive.Visuals.Editor.KnightSanctuaryGeometry;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
 public static class KnightGateReliefBuild
 {
  const string Root="Assets/Art/Bosses/Knight/AnatomyReviewR78";
  const string Source="Assets/Art/Bosses/Knight/AnatomyReviewR77";
  const string Materials="Assets/Art/Bosses/Knight/SanctuaryR3/Materials/";
  const string Docs="Docs/KnightFidelity20261108/GateRound69";
  static Material gold,steel;
  static Vector3[] Arc(float radius,float start,float span,float z)
  {return Enumerable.Range(0,97).Select(i=>{float a=(start+span*i/96)*Mathf.Deg2Rad;return new Vector3(radius*Mathf.Cos(a),10.8f+radius*Mathf.Sin(a),z);}).ToArray();}
  static void Bolt(Transform parent,Vector3 p,float radius=.065f)
  {
   var o=G.Lathe("Cast hexagonal fastener",parent,p,new[]{new Vector2(radius*.8f,0),new Vector2(radius,.015f),new Vector2(radius,.055f),new Vector2(radius*.65f,.075f)},gold,6);o.transform.localRotation=Quaternion.Euler(-90,0,0);
  }
  public static void Run()
  {
   try {Build();KnightAnatomyCombatCheck.Run();}catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
  }
  static void Build()
  {
   Directory.CreateDirectory(Root+"/GateMeshes");Directory.CreateDirectory(Docs);AssetDatabase.Refresh();G.Reset(Root+"/GateMeshes");
   gold=AssetDatabase.LoadAssetAtPath<Material>(Materials+"R3_Antique_Gold_Foundation.mat");steel=AssetDatabase.LoadAssetAtPath<Material>(Materials+"R3_Gunmetal_Foundation.mat");if(!gold||!steel)throw new Exception("Gate materials missing");
   var root=PrefabUtility.LoadPrefabContents(Source+"/KnightAnatomyArena.prefab");
   try {
    var arena=root.GetComponent<BossArena>();if(Mathf.Abs(arena.radius-28)>.01f)throw new Exception("Expected 56m combat diameter");int colliders=root.GetComponentsInChildren<Collider>(true).Length;
    var relief=G.Node("R78_ForgedSealDetails",root.transform).transform;
    foreach(float start in new[]{-70f,110f}){
     foreach(float rad in new[]{5.31f,5.49f})G.Tube("Raised seal rim",relief,Arc(rad,start,140,35.625f),.024f,gold,8);
     G.Tube("Inner fine seal border",relief,Arc(4.80f,start,140,35.625f),.018f,gold,8);
     for(int i=0;i<=14;i++){
      float a=(start+140*i/14)*Mathf.Deg2Rad;Bolt(relief,new Vector3(5.40f*Mathf.Cos(a),10.8f+5.40f*Mathf.Sin(a),35.60f),.048f);
     }
     // Paired spear marks reinforce the broken-circle seal without filling its open center.
     for(int i=1;i<7;i++){
      float a=(start+140*i/7)*Mathf.Deg2Rad;var radial=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);var tangent=new Vector3(-Mathf.Sin(a),Mathf.Cos(a),0);var c=new Vector3(0,10.8f,35.61f);
      var points=new[]{c+radial*4.98f-tangent*.09f,c+radial*5.15f,c+radial*4.98f+tangent*.09f};G.Tube("Inset seal spear",relief,points,.017f,gold,8);
     }
    }
    // Existing 15.4m crossbar receives a recessed strap and distinct rolled edges.
    G.Box("Crossbar dark inset",relief,new Vector3(0,9.8f,35.28f),new Vector3(15.1f,.28f,.08f),steel,.025f);
    foreach(float y in new[]{9.56f,10.04f})G.Box("Crossbar rolled gold lip",relief,new Vector3(0,y,35.27f),new Vector3(15.4f,.055f,.10f),gold,.02f);
    foreach(int side in new[]{-1,1}){
     foreach(float x in new[]{1.3f,3.8f,6.5f}){
      G.Box("Lock beam saddle",relief,new Vector3(side*x,9.8f,35.17f),new Vector3(.26f,.85f,.18f),gold,.035f);
      foreach(float y in new[]{9.53f,10.07f})Bolt(relief,new Vector3(side*x,y,35.065f),.065f);
     }
     for(int i=0;i<16;i++)Bolt(relief,new Vector3(side*(.8f+i*.43f),9.8f,35.21f),.048f);
     float cx=side*.36f;
     G.Box("Split central locking plate",relief,new Vector3(cx,9.8f,35.03f),new Vector3(.55f,1.74f,.20f),steel,.10f);
     foreach(float dx in new[]{-.255f,.255f})G.Box("Lock plate vertical border",relief,new Vector3(cx+dx,9.8f,34.90f),new Vector3(.045f,1.50f,.055f),gold,.012f);
     foreach(float y in new[]{9.02f,10.58f})G.Box("Lock plate end cap",relief,new Vector3(cx,y,34.91f),new Vector3(.46f,.10f,.075f),gold,.025f);
     G.Ring("Lock rosette outer ring",relief,new Vector3(cx,9.8f,34.88f),.18f,.027f,gold,true);
     G.Ring("Lock rosette inner ring",relief,new Vector3(cx,9.8f,34.875f),.105f,.015f,gold,true);
     for(int k=0;k<6;k++){float a=k*Mathf.PI/3;Bolt(relief,new Vector3(cx+.135f*Mathf.Sin(a),9.8f+.135f*Mathf.Cos(a),34.85f),.025f);}
     foreach(float y in new[]{9.25f,10.35f})Bolt(relief,new Vector3(cx,y,34.88f),.07f);
    }
    G.Combine(relief,"R78_SealHardware");var renderers=relief.GetComponentsInChildren<Renderer>();
    if(renderers.Any(x=>x.bounds.min.z<28.5f))throw new Exception("New gate detail enters combat clearance");
    if(root.GetComponentsInChildren<Collider>(true).Length!=colliders)throw new Exception("Gate refinement changed collision");
    if(arena.boss.GetComponent<SanctuaryR3CombatVisuals>().actor.GetComponent<LODGroup>().lodCount!=2)throw new Exception("Distance model lost");
    var saved=PrefabUtility.SaveAsPrefabAsset(root,Root+"/KnightAnatomyArena.prefab").GetComponent<BossArena>();
    var config=Object.Instantiate(AssetDatabase.LoadAssetAtPath<KnightDefinition>(Source+"/KnightAnatomy.asset"));config.arena=saved;var old=AssetDatabase.LoadAssetAtPath<KnightDefinition>(Root+"/KnightAnatomy.asset");if(old){EditorUtility.CopySerialized(config,old);Object.DestroyImmediate(config);config=old;}else AssetDatabase.CreateAsset(config,Root+"/KnightAnatomy.asset");
    var scene=EditorSceneManager.OpenScene("Assets/Scenes/BossTests/Knight_Anatomy_R77_Review.unity");Object.FindFirstObjectByType<KnightTrialLauncher>().definition=config;EditorSceneManager.SaveScene(scene,KnightAnatomyCombatBuild.Scene);AssetDatabase.SaveAssets();
    File.WriteAllText(Docs+"/GateBuild.txt",$"Existing ring and beam retained; raised details added\nCombat radius={arena.radius}\nColliders unchanged={colliders}\nAdded renderers={renderers.Length}\nNearest added z={renderers.Min(x=>x.bounds.min.z)}\nAdded mesh vertices={relief.GetComponentsInChildren<MeshFilter>().Sum(x=>x.sharedMesh.vertexCount)}\nTwo knight LODs retained\n");
   }finally{PrefabUtility.UnloadPrefabContents(root);}
  }
 }
}
