using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
    // Deliberately separate from all production character builders and encounter prefabs.
    public static class KnightAnatomyReview
    {
        const string Root="Assets/Art/Bosses/Knight/AnatomyReview";
        const string Docs="Docs/KnightFidelity20261108/AnatomyRound21";
        public static void Run()
        {
            try { BuildAndCheck(); EditorApplication.Exit(0); }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        static void BuildAndCheck()
        {
            Directory.CreateDirectory(Docs);
            string fbx=Root+"/Paladin_Anatomy_R31.fbx";
            AssetDatabase.ImportAsset(fbx,ImportAssetOptions.ForceSynchronousImport);
            var importer=(ModelImporter)AssetImporter.GetAtPath(fbx);
            importer.animationType=ModelImporterAnimationType.Generic;
            importer.importAnimation=false;importer.isReadable=true;
            importer.skinWeights=ModelImporterSkinWeights.Custom;
            importer.maxBonesPerVertex=32;importer.minBoneWeight=.000001f;
            importer.optimizeGameObjects=false;
            var bodyMat=Material("Anatomy_Charcoal",new Color(.035f,.042f,.050f),.18f);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),"R28_MatteCharcoal"),bodyMat);
            importer.SaveAndReimport();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if(!model)throw new Exception("Anatomical FBX was not imported");
            var actor=new GameObject("Paladin_Anatomy_Review");
            var imported=(GameObject)PrefabUtility.InstantiatePrefab(model);
            imported.transform.SetParent(actor.transform,false);
            imported.transform.localRotation=Quaternion.Euler(0,180,0); // Match Unity +Z facing without changing anatomy.
            var skins=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if(skins.Length!=1)throw new Exception("Expected one continuous human skinned mesh, got "+skins.Length);
            var skin=skins[0];skin.updateWhenOffscreen=true;skin.quality=SkinQuality.Auto;
            if(skin.sharedMaterial!=bodyMat)throw new Exception("Charcoal material remap missing");
            if(skin.bones.Any(b=>!b))throw new Exception("Imported skin has missing bones");
            var counts=skin.sharedMesh.GetBonesPerVertex();var weights=skin.sharedMesh.GetAllBoneWeights();
            int maxInfluences=0,cursor=0;float maxWeightError=0;
            try {
                for(int i=0;i<counts.Length;i++){
                    maxInfluences=Math.Max(maxInfluences,counts[i]);float sum=0;
                    for(int j=0;j<counts[i];j++)sum+=weights[cursor++].weight;
                    maxWeightError=Math.Max(maxWeightError,Mathf.Abs(1-sum));
                }
            }finally{counts.Dispose();weights.Dispose();}
            if(maxInfluences<=4||maxWeightError>.001f)throw new Exception("Source weights lost during import: max influences="+maxInfluences+", normalization error="+maxWeightError);
            var baked=new Mesh();skin.BakeMesh(baked,false);
            File.WriteAllText(Docs+"/ScaleDiagnosis.txt","Renderer bounds="+skin.bounds+"\nLocal bounds="+skin.localBounds+"\nSkin scale="+skin.transform.lossyScale+"\nBaked local bounds="+baked.bounds+"\nRoot scale="+actor.transform.lossyScale+"\nImporter fileScale="+importer.fileScale+"\nImporter globalScale="+importer.globalScale);
            // Measure the actual skin equation in world space. BakeMesh output already carries
            // the FBX unit scale here; TransformPoint would count that scale a second time.
            var mesh=skin.sharedMesh;var vertices=mesh.vertices;var bindposes=mesh.bindposes;
            var matrices=skin.bones.Select((bone,index)=>bone.localToWorldMatrix*bindposes[index]).ToArray();
            var influences=mesh.GetBonesPerVertex();var boneWeights=mesh.GetAllBoneWeights();
            var points=new Vector3[vertices.Length];int offset=0;
            try {
                for(int i=0;i<vertices.Length;i++)
                    for(int j=0;j<influences[i];j++){
                        var w=boneWeights[offset++];points[i]+=matrices[w.boneIndex].MultiplyPoint3x4(vertices[i])*w.weight;
                    }
            }finally{influences.Dispose();boneWeights.Dispose();}
            var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);
            Object.DestroyImmediate(baked);
            if(Mathf.Abs(bounds.size.y-2.24f)>.03f)throw new Exception("Imported height differs from 2.24 m: "+bounds.size);
            PrefabUtility.SaveAsPrefabAsset(actor,Root+"/Paladin_Anatomy_Review.prefab");
            var floor=GameObject.CreatePrimitive(PrimitiveType.Plane);floor.name="ReviewFloor";floor.transform.position=new Vector3(0,-.01f,0);floor.GetComponent<Renderer>().sharedMaterial=Material("Anatomy_StudioFloor",new Color(.42f,.42f,.42f),.05f);
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.48f,.48f,.48f);RenderSettings.fog=false;
            Light("Key",new Vector3(35,145,0),1.6f);Light("Fill",new Vector3(25,-35,0),.75f);
            var camera=new GameObject("AnatomyReviewCamera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.16f,.16f);camera.orthographic=true;camera.orthographicSize=1.27f;camera.nearClipPlane=.05f;camera.farClipPlane=30;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            Capture(camera,new Vector3(0,1.12f,6),"Unity_Front.png");
            Capture(camera,new Vector3(6,1.12f,0),"Unity_Side.png");
            Capture(camera,new Vector3(0,1.12f,-6),"Unity_Back.png");
            camera.transform.position=new Vector3(0,1.12f,6);camera.transform.LookAt(new Vector3(0,1.12f,0));
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/BossTests/Knight_Anatomy_Review.unity");
            AssetDatabase.SaveAssets();
            var report=new StringBuilder();report.AppendLine("ANATOMY UNITY IMPORT: PASS");report.AppendLine("Skinned meshes: "+skins.Length);report.AppendLine("Vertices: "+skin.sharedMesh.vertexCount);report.AppendLine("Skin bones: "+skin.bones.Length);report.AppendLine("Maximum influences per vertex: "+maxInfluences);report.AppendLine("Maximum normalization error: "+maxWeightError);report.AppendLine("World bounds: "+bounds.size.ToString("F6"));report.AppendLine("Material: "+skin.sharedMaterial.name);report.AppendLine("Production knight prefab/config/scene were not modified. No gameplay or attack acceptance claimed.");File.WriteAllText(Docs+"/UnityImportCheck.txt",report.ToString());Debug.Log(report.ToString());
        }
        static Material Material(string name,Color color,float smoothness)
        {
            string path=Root+"/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){var shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)throw new Exception("URP Lit shader missing");mat=new Material(shader){name=name};AssetDatabase.CreateAsset(mat,path);}
            mat.SetColor("_BaseColor",color);mat.SetFloat("_Metallic",0);mat.SetFloat("_Smoothness",smoothness);EditorUtility.SetDirty(mat);return mat;
        }
        static void Light(string name,Vector3 angles,float intensity){var light=new GameObject(name).AddComponent<Light>();light.type=LightType.Directional;light.intensity=intensity;light.transform.rotation=Quaternion.Euler(angles);light.shadows=LightShadows.Soft;}
        static void Capture(Camera camera,Vector3 position,string filename)
        {
            camera.transform.position=position;camera.transform.LookAt(new Vector3(0,1.12f,0));
            var rt=RenderTexture.GetTemporary(1000,1400,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var previous=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            var tex=new Texture2D(1000,1400,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1000,1400),0,0);tex.Apply();File.WriteAllBytes(Docs+"/"+filename,tex.EncodeToPNG());Object.DestroyImmediate(tex);camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);
        }
    }
}
