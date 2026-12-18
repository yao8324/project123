using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ArcaneArchive.Visuals.Editor
{
    /// <summary>Exports only visible architecture from the real campaign scene. No game logic is cloned.</summary>
    public static class CampaignHallStageBuilder
    {
        private const string Source = "Assets/Scenes/IMMonster_ThreeBoss_Book.unity";
        private const string Target = "Assets/CloudMemoryLibrary/Resources/WorldMerge/CampaignHall.prefab";

        // Export the authored hall collision separately so cinematics remain render-only.
        public static void RunCollision()
        {
            const string target="Assets/CloudMemoryLibrary/Resources/WorldMerge/CampaignHallCollision.prefab";
            Scene scene=EditorSceneManager.OpenScene(Source,OpenSceneMode.Additive);
            GameObject root=new GameObject("Campaign hall collision");
            try
            {
                var source=scene.GetRootGameObjects().Single(item=>item.name.StartsWith("Milan Library",StringComparison.Ordinal));
                int count=0;
                foreach(var collider in source.GetComponentsInChildren<Collider>(false))
                {
                    if(!collider.enabled||collider.isTrigger)continue;
                    if((collider.bounds.ClosestPoint(new Vector3(0,1.73f,7.8f))-new Vector3(0,1.73f,7.8f)).sqrMagnitude>45f*45f)continue;
                    if(collider is not (BoxCollider or MeshCollider or SphereCollider or CapsuleCollider))continue;
                    var item=new GameObject(collider.name);
                    item.transform.SetParent(root.transform,false);
                    item.transform.SetPositionAndRotation(collider.transform.position,collider.transform.rotation);
                    item.transform.localScale=collider.transform.lossyScale;
                    // Copy only the collider component and its authored shape, never gameplay objects.
                    UnityEditorInternal.ComponentUtility.CopyComponent(collider);
                    if(!UnityEditorInternal.ComponentUtility.PasteComponentAsNew(item))throw new InvalidDataException("Collider export failed: "+collider.name);
                    item.layer=0;
                    count++;
                }
                if(count<20)throw new InvalidDataException("Campaign collision export did not find the hall.");
                PrefabUtility.SaveAsPrefabAsset(root,target);
                AssetDatabase.SaveAssets();
                Debug.Log($"SIXTH_CHIME_CAMPAIGN_COLLISION source={Source} count={count} target={target}");
            }
            finally
            {
                Object.DestroyImmediate(root);
                EditorSceneManager.CloseScene(scene,true);
            }
        }

        public static void Run()
        {
            Scene scene = EditorSceneManager.OpenScene(Source, OpenSceneMode.Additive);
            GameObject root = new GameObject("Campaign hall architecture");
            try
            {
                var source = scene.GetRootGameObjects().Single(item => item.name.StartsWith("Milan Library", StringComparison.Ordinal));
                Vector3 entrance = new Vector3(0, 1.73f, 7.8f);
                int meshes = 0, lights = 0;
                foreach (var renderer in source.GetComponentsInChildren<MeshRenderer>(false))
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    if (!renderer.enabled || !filter || !filter.sharedMesh ||
                        (renderer.bounds.ClosestPoint(entrance) - entrance).sqrMagnitude > 45f * 45f) continue;
                    var item = new GameObject(renderer.name);
                    item.transform.SetParent(root.transform, false);
                    item.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
                    item.transform.localScale = renderer.transform.lossyScale;
                    item.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    var copied = item.AddComponent<MeshRenderer>();
                    copied.sharedMaterials = renderer.sharedMaterials;
                    copied.shadowCastingMode = ShadowCastingMode.Off;
                    copied.receiveShadows = false;
                    meshes++;
                }
                foreach (var light in source.GetComponentsInChildren<Light>(false))
                {
                    if (!light.enabled || (light.type != LightType.Directional &&
                        Vector3.Distance(light.transform.position, entrance) > 22f)) continue;
                    var item = new GameObject(light.name);
                    item.transform.SetParent(root.transform, false);
                    item.transform.SetPositionAndRotation(light.transform.position, light.transform.rotation);
                    var copy = item.AddComponent<Light>();
                    copy.type = light.type;
                    copy.color = light.color;
                    copy.intensity = light.intensity;
                    copy.range = light.range;
                    copy.spotAngle = light.spotAngle;
                    copy.innerSpotAngle = light.innerSpotAngle;
                    copy.shadows = LightShadows.None;
                    copy.cullingMask = 1 << WorldMergeStage.DarkLayer;
                    lights++;
                }
                if (meshes < 50) throw new InvalidDataException("Campaign architecture export did not find the actual hall.");
                PrefabUtility.SaveAsPrefabAsset(root, Target);
                AssetDatabase.SaveAssets();
                Debug.Log($"SIXTH_CHIME_CAMPAIGN_HALL source={Source} meshes={meshes} lights={lights} target={Target}");
            }
            finally
            {
                Object.DestroyImmediate(root);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
