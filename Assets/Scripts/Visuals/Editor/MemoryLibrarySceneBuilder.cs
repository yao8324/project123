using System;
using System.IO;
using System.Linq;
using ArcaneArchive.Core;
using ArcaneArchive.Player;
using ArcaneArchive.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ArcaneArchive.Visuals.Editor
{
    public static class MemoryLibrarySceneBuilder
    {
        private const string Root = "Assets/CloudMemoryLibrary";
        private const string Reference = "Docs/CloudMemoryLibraryArt";
        private const string Models = Root + "/Models";
        private const string Materials = Root + "/Materials";
        private const string Scenes = Root + "/Scenes";
        private const string FontPath = "Assets/UI/Fonts/ArchiveChineseSDF.asset";
        private const string Controls = "Assets/Settings/InputSystem_Actions.inputactions";

        [MenuItem("Tools/Cloud Memory Library/Generate review scenes")]
        public static void Generate()
        {
            var scenePaths = new[] { ScenePath(MemoryLibraryFlow.Menu), ScenePath(MemoryLibraryFlow.Visitor),
                ScenePath(MemoryLibraryFlow.Bedroom) };
            if (!Application.isBatchMode && scenePaths.Any(File.Exists) &&
                !EditorUtility.DisplayDialog("Generate review scenes", "Replace the three generated library scenes?", "Replace", "Cancel"))
                return;
            foreach (string folder in new[] { Models, Materials, Scenes }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var library = ImportModel("Visitor_Library");
            var room = ImportModel("Story_Room");
            var books = MemoryLibraryBookModels.Build();
            CreateMenu();
            CreateVisitor(library, books.shelf, books.held);
            CreateBedroom(room);

            var existing = EditorBuildSettings.scenes.Where(scene => !scenePaths.Contains(scene.path));
            EditorBuildSettings.scenes = scenePaths.Select(path => new EditorBuildSettingsScene(path, true))
                .Concat(existing).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(scenePaths[0]);
            Debug.Log("Cloud Memory Library: three review scenes generated.");
        }

        private static string ScenePath(string scene) => $"{Scenes}/{scene}.unity";

        private static GameObject ImportModel(string name)
        {
            string path = $"{Models}/{name}.fbx";
            var sourcePath = $"{Reference}/{name}.fbx";
            if (File.Exists(sourcePath)) File.Copy(sourcePath, path, true);
            else if (!File.Exists(path)) throw new FileNotFoundException($"Missing library model: {path}", path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.bakeAxisConversion = true;
            importer.isReadable = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static GameObject PlaceModel(GameObject asset)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.sharedMaterials = Array.ConvertAll(renderer.sharedMaterials,
                    material => Material(material.name, material.color));
            }
            return model;
        }

        internal static Material Material(string name, Color color, bool emissive = false)
        {
            string path = $"{Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", .22f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * .2f);
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        public static void RefreshPlayableScenes()
        {
            var books = MemoryLibraryBookModels.Build();
            CreateVisitor(ImportModel("Visitor_Library"), books.shelf, books.held);
            CreateBedroom(ImportModel("Story_Room"));
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath(MemoryLibraryFlow.Menu));
        }

        private static Scene NewScene(Color ambient)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = ambient;
            RenderSettings.ambientIntensity = 1;
            return scene;
        }

        private static void CreateMenu()
        {
            var scene = NewScene(new Color(.35f, .43f, .55f));
            var camera = AddCamera(null, new Color32(32, 59, 77, 255));
            SetupScreen(MemoryLibraryScreen.Mode.Menu, null, camera, _ => {});
            Save(scene, MemoryLibraryFlow.Menu);
        }

        private static void CreateVisitor(GameObject asset, GameObject book, GameObject heldBook)
        {
            var scene = NewScene(new Color(.64f, .69f, .78f));
            var model = PlaceModel(asset);
            foreach (var name in new[] { "BookBridgeAndSatellite", "SpiralBookStaircase", "SampleShelfBooks" })
                Find(model, name).gameObject.SetActive(false);

            var floor = AddMeshCollider(Find(model, "CentralBookIsland"));
            AddMeshCollider(Find(model, "ShelvesAndBookDisplay"));
            Bounds deck = floor.bounds;
            Box("Continuous deck", new Vector3(deck.center.x, 0, deck.center.z),
                new Vector3(deck.size.x - .14f, .18f, deck.size.z - .14f), -.09f);
            EdgeWalls(deck, 1.9f);

            var spawn = Find(model, "LibrarySpawn");
            var slots = model.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("ShelfSlot_", StringComparison.Ordinal))
                .OrderBy(t => t.name, StringComparer.Ordinal).ToArray();
            if (slots.Length != 42) throw new InvalidOperationException($"Expected 42 shelf positions, got {slots.Length}.");
            var shelf = slots.Aggregate(Vector3.zero, (mean, slot) => mean + slot.position) / slots.Length;
            var towardSpawn = spawn.position - shelf;
            towardSpawn.x = 0;
            towardSpawn.y = 0;
            towardSpawn.Normalize();
            foreach (var slot in slots)
            {
                slot.position += towardSpawn * .10f;
                slot.rotation = Quaternion.LookRotation(-towardSpawn);
            }
            var player = MakePlayer(spawn.position, shelf, 2.85f, new Color32(156, 187, 211, 255), out var camera);
            var bookCamera = MilanFirstPersonSetup.AttachPresentationCamera(camera);
            bookCamera.enabled = false;
            Directional("Library key", new Vector3(43, -35, 0), new Color32(255, 244, 222, 255), 1.4f);
            Directional("Library fill", new Vector3(36, 140, 0), new Color32(186, 220, 255, 255), .62f);
            SetupScreen(MemoryLibraryScreen.Mode.Visitor, player, camera, config =>
            {
                config.FindProperty("bookPrefab").objectReferenceValue = book;
                config.FindProperty("heldBookPrefab").objectReferenceValue = heldBook;
                config.FindProperty("bookCamera").objectReferenceValue = bookCamera;
                var slotList = config.FindProperty("shelfSlots");
                slotList.arraySize = slots.Length;
                for (int i = 0; i < slots.Length; i++) slotList.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
                var samples = AssetDatabase.FindAssets("t:TextAsset", new[] { Root + "/SampleCollection" })
                    .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal).ToArray();
                if (samples.Length < 2) throw new InvalidOperationException("The demo needs both sample books.");
                var array = config.FindProperty("sampleBooks");
                array.arraySize = samples.Length;
                for (int i = 0; i < samples.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(samples[i]);
            });
            Save(scene, MemoryLibraryFlow.Visitor);
        }

        private static void CreateBedroom(GameObject asset)
        {
            var scene = NewScene(new Color(.66f, .59f, .52f));
            var model = PlaceModel(asset);
            var shell = AddMeshCollider(Find(model, "RoomFloorAndWalls"));
            AddMeshCollider(Find(model, "RoomFurniture"));
            var chair = AddMeshCollider(Find(model, "chairDesk"));
            var desk = AddMeshCollider(Find(model, "desk")).bounds;
            var approach = Find(model, "ComputerInteract");
            approach.position = new Vector3(desk.max.x + .28f, approach.position.y, desk.min.z - .38f);
            var screen = Find(model, "ComputerScreenSurface");
            var mesh = screen.GetComponent<MeshRenderer>();
            mesh.sharedMaterial = Material("Bedroom Screen", new Color32(84, 159, 189, 255), true);
            AddMeshCollider(screen);
            EdgeWalls(shell.bounds, 2.8f);
            var spawn = Find(model, "RoomSpawn");
            var roomReturn = Find(model, "RoomReturn");
            var player = MakePlayer(spawn.position, mesh.bounds.center, 2.45f, new Color32(167, 181, 197, 255), out var camera);
            Directional("Room daylight", new Vector3(39, -32, 0), new Color32(255, 233, 207, 255), .95f);
            var lamp = Find(model, "lampRoundTable").GetComponent<MeshRenderer>().bounds;
            Point("Room lamp", new Vector3(lamp.center.x, lamp.max.y + .033f, lamp.center.z),
                new Color32(255, 208, 146, 255), 1.12f, 1.55f);
            SetupScreen(MemoryLibraryScreen.Mode.Bedroom, player, camera, config =>
            {
                config.FindProperty("computerScreen").objectReferenceValue = mesh;
                config.FindProperty("roomReturn").objectReferenceValue = roomReturn;
                config.FindProperty("chair").objectReferenceValue = chair;
                config.FindProperty("chairEye").objectReferenceValue = Find(model, "ChairEye");
                config.FindProperty("chairStand").objectReferenceValue = Find(model, "ChairStand");
            });
            Save(scene, MemoryLibraryFlow.Bedroom);
        }

        private static Transform Find(GameObject model, string match) =>
            model.GetComponentsInChildren<Transform>(true).First(t => t.name == match);

        private static MeshCollider AddMeshCollider(Transform item)
        {
            var mesh = item.GetComponent<MeshFilter>().sharedMesh;
            var collider = item.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            return collider;
        }

        private static void EdgeWalls(Bounds bounds, float height)
        {
            Vector3 size = bounds.size;
            const float thickness = .16f;
            foreach (int side in new[] { -1, 1 })
            {
                Box("Side boundary", bounds.center + Vector3.right * side * size.x * .5f,
                    new Vector3(thickness, height, size.z), height * .5f);
                Box("End boundary", bounds.center + Vector3.forward * side * size.z * .5f,
                    new Vector3(size.x, height, thickness), height * .5f);
            }
        }

        private static void Box(string name, Vector3 center, Vector3 size, float y)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(center.x, y, center.z);
            go.AddComponent<BoxCollider>().size = size;
        }

        private static FirstPersonController MakePlayer(Vector3 spawn, Vector3 lookAt, float speed, Color background, out Camera camera)
        {
            var go = new GameObject("Visitor Player");
            var capsule = go.AddComponent<CharacterController>();
            capsule.height = 1.69f;
            capsule.center = Vector3.up * .845f;
            capsule.radius = .245f;
            capsule.stepOffset = .23f;
            capsule.skinWidth = .03f;
            capsule.minMoveDistance = 0;
            float targetHeight = lookAt.y;
            lookAt.y = spawn.y;
            go.transform.SetPositionAndRotation(spawn + Vector3.up * .08f, Quaternion.LookRotation(lookAt - spawn));
            camera = AddCamera(go.transform, background);
            camera.transform.localPosition = Vector3.up * 1.53f;
            float pitch = Mathf.Atan2(camera.transform.position.y - targetHeight, Vector3.Distance(spawn, lookAt));
            camera.transform.localRotation = Quaternion.Euler(pitch * Mathf.Rad2Deg, 0, 0);
            var player = go.AddComponent<FirstPersonController>();
            var controller = new SerializedObject(player);
            controller.FindProperty("inputActions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Controls);
            controller.FindProperty("cameraPivot").objectReferenceValue = camera.transform;
            controller.FindProperty("walkSpeed").floatValue = speed;
            controller.FindProperty("jumpSpeed").floatValue = 0;
            controller.FindProperty("sprintMultiplier").floatValue = 1;
            controller.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        private static Camera AddCamera(Transform parent, Color background)
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            go.transform.SetParent(parent, false);
            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.nearClipPlane = .05f;
            return camera;
        }

        private static void Directional(string name, Vector3 angle, Color color, float intensity)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.rotation = Quaternion.Euler(angle);
            var light = go.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
        }

        private static void Point(string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name, typeof(Light));
            go.transform.position = pos;
            var light = go.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
        }

        private static void SetupScreen(MemoryLibraryScreen.Mode mode, FirstPersonController player, Camera camera,
            Action<SerializedObject> additional)
        {
            var go = new GameObject("Memory Library", typeof(MemoryLibraryScreen));
            var config = new SerializedObject(go.GetComponent<MemoryLibraryScreen>());
            config.FindProperty("mode").enumValueIndex = (int)mode;
            config.FindProperty("player").objectReferenceValue = player;
            config.FindProperty("view").objectReferenceValue = camera;
            config.FindProperty("bakedFont").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            additional(config);
            config.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Save(Scene scene, string name)
        {
            if (!EditorSceneManager.SaveScene(scene, ScenePath(name)))
                throw new IOException($"Failed to save {ScenePath(name)}.");
        }
    }
}
