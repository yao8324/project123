using System;
using System.Linq;
using ArcaneArchive.Core;
using ArcaneArchive.Player;
using ArcaneArchive.UI;
using ArcaneArchive.Visuals.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ArcaneArchive.Soulbinder
{
    public static class SoulbinderSwordShieldSetup
    {
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SoulbinderComplete.unity");
            var level = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SoulbinderLevel>(true)).Single();
            Connect(level);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("SOULBINDER_SWORD_SHIELD_CONNECTED");
        }

        internal static void Connect(SoulbinderLevel level)
        {
            var sourceScene = SceneManager.GetSceneByPath(ThreeBossBuilder.Scene);
            bool openedSource = !sourceScene.isLoaded;
            if (openedSource) sourceScene = EditorSceneManager.OpenScene(ThreeBossBuilder.Scene, OpenSceneMode.Additive);
            try
            {
                var sourceEncounter = sourceScene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<BossEncounter>(true)).Single();
                var sourceMelee = sourceEncounter.GetComponent<PlayerMelee>();
                var player = level.player.gameObject;
                var melee = player.GetComponent<PlayerMelee>();
                if (!melee) melee = player.AddComponent<PlayerMelee>();
                melee.loadout = sourceMelee.loadout;
                if (!melee.view)
                {
                    var sourceView = sourceMelee.view;
                    var camera = Object.Instantiate(sourceView.presentationCamera, level.view.transform, false);
                    camera.name = sourceView.presentationCamera.name;
                    level.view.GetUniversalAdditionalCameraData().cameraStack.Add(camera);
                    level.view.cullingMask &= ~(1 << sourceView.gameObject.layer);
                    var model = Object.Instantiate(sourceView, level.view.transform, false);
                    model.name = sourceView.name;
                    model.melee = melee;
                    model.viewCamera = level.view;
                    model.presentationCamera = camera;
                    melee.view = model;
                }

                var menu = player.GetComponent<RecoveryMenu>();
                if (!menu) menu = player.AddComponent<RecoveryMenu>();
                var menuConfig = new SerializedObject(menu);
                menuConfig.FindProperty("uiFont").objectReferenceValue = sourceEncounter.combatFont;
                menuConfig.FindProperty("soulbinder").objectReferenceValue = level;
                menuConfig.ApplyModifiedPropertiesWithoutUndo();

                var levelConfig = new SerializedObject(level);
                levelConfig.FindProperty("combatFont").objectReferenceValue = sourceEncounter.combatFont;
                levelConfig.FindProperty("combatDefinition").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<BossDefinition>("Assets/Art/ThreeBoss/WardenCombat.asset");
                levelConfig.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(level.gameObject.scene);
            }
            finally
            {
                if (openedSource) EditorSceneManager.CloseScene(sourceScene, true);
            }
        }
    }
}
