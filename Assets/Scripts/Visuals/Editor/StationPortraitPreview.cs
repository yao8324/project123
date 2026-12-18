using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace ArcaneArchive.Visuals.Editor
{
    public static class StationPortraitPreview
    {
        public static void Run()
        {
            if(!Application.isBatchMode) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var station=new GameObject().AddComponent<CampaignFieldStation>();
            foreach(string id in new[]{"RepairForeman","Librarian"})
            {
                var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/ThreeBoss/NPCs/Riftwatch_"+id+".prefab");
                station.PlaceCharacter(id,prefab,Vector3.forward,id=="Librarian"?-.38f:.38f,id!="Librarian");
            }
            var cam=new GameObject().AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(new Vector3(0,1.28f,2.8f),Quaternion.Euler(0,180,0));
            cam.orthographic=true;cam.orthographicSize=.54f;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.15f,.17f,.2f);
            var key=new GameObject().AddComponent<Light>();
            key.type=LightType.Directional;key.intensity=1.9f;
            key.transform.rotation=Quaternion.Euler(31,153,0);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=Color.gray;
            var target=new RenderTexture(1440,900,24);
            cam.targetTexture=target;
            foreach(var bone in station.GetComponentsInChildren<Transform>())
                if(bone.name=="Neck") bone.localRotation=Quaternion.Euler(4,21,0);
            cam.Render();
            RenderTexture.active=target;
            var pic=new Texture2D(1440,900,TextureFormat.RGB24,false);
            pic.ReadPixels(new Rect(0,0,1440,900),0,0);pic.Apply();
            System.IO.File.WriteAllBytes("Logs/StationPortrait.png",pic.EncodeToPNG());
            station.gameObject.SetActive(false);
            var skulls=new ArcaneArchive.Soulbinder.SoulSkullVisual();
            skulls.Create(new Vector3(.33f,1.28f,0),Vector3.forward);
            skulls.Create(new Vector3(-.19f,1.28f,0),new Vector3(.78f,0,.62f));
            cam.orthographicSize=.48f;
            cam.transform.position+=Vector3.left*.11f;
            cam.Render();
            RenderTexture.active=target;
            pic.ReadPixels(new Rect(0,0,1440,900),0,0);pic.Apply();
            System.IO.File.WriteAllBytes("Logs/SkullPreview.png",pic.EncodeToPNG());
            skulls.Release();
            RenderTexture.active=null; cam.targetTexture=null;target.Release();
        }
    }
}
