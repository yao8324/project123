using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcaneArchive.Visuals.Editor
{
    internal static class MemoryLibraryBookModels
    {
        private const string Root = "Assets/CloudMemoryLibrary";

        public static (GameObject shelf, GameObject held) Build()
        {
            var bevel = BuildRoundedPanel();
            var cover = MemoryLibrarySceneBuilder.Material("Reader Book Cover", new Color32(42, 91, 110, 255), true);
            var edge = MemoryLibrarySceneBuilder.Material("Book Worn Binding", new Color32(66, 120, 132, 255));
            var gold = MemoryLibrarySceneBuilder.Material("Book Brass Inlay", new Color32(198, 155, 83, 255));
            var paper = MemoryLibrarySceneBuilder.Material("Reader Book Paper", new Color32(246, 231, 197, 255));
            var leaf = MemoryLibrarySceneBuilder.Material("Book Page Edges", new Color32(188, 159, 119, 255));
            var cloth = MemoryLibrarySceneBuilder.Material("Reader Coat", new Color32(43, 61, 78, 255));
            var glove = MemoryLibrarySceneBuilder.Material("Reader Glove", new Color32(134, 90, 67, 255));
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var sphereMesh = sphere.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(sphere);

            var shelf = new GameObject("VisitorBook");
            AddMesh(shelf, bevel, cover);
            shelf.transform.localScale = new Vector3(.103f, .273f, .027f);
            // The visible spine is on the root so the existing search highlight can tint it.
            var model = new GameObject("Binding and pages").transform;
            model.SetParent(shelf.transform, false);
            model.localScale = new Vector3(1 / .103f, 1 / .273f, 1 / .027f);
            var box = shelf.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0, 1.15f);
            box.size = new Vector3(1.21f, 1.02f, 3.45f);
            Panel(model, "Paper block", new Vector3(0, 0, .041f), new Vector3(.085f, .241f, .079f), paper, bevel);
            for (int side = -1; side <= 1; side += 2)
                Panel(model, "Leather cover", new Vector3(.050f * side, 0, .042f), new Vector3(.013f, .269f, .111f), edge, bevel);
            foreach (float height in new[] { -.10f, -.082f, .083f, .103f })
                Panel(model, "Raised spine band", new Vector3(0, height, -.013f), new Vector3(.101f, .006f, .012f), gold, bevel);
            var mark = Panel(model, "Brass emblem", new Vector3(0, .027f, -.016f), new Vector3(.036f, .036f, .007f), gold, bevel);
            mark.localRotation = Quaternion.Euler(0, 0, 45);
            for (int i = -2; i <= 2; i++)
                Panel(model, "Visible leaf edge", new Vector3(i * .014f, 0, .081f), new Vector3(.0015f, .226f, .0015f), leaf, bevel);
            var shelfAsset = PrefabUtility.SaveAsPrefabAsset(shelf, Root + "/VisitorBook.prefab");
            Object.DestroyImmediate(shelf);

            var held = new GameObject("HeldLibraryBook");
            var rig = held.transform;
            Panel(rig, "Flexible spine", new Vector3(0, 0, .009f), new Vector3(.026f, .322f, .035f), cover, bevel);
            var movingCover = new GameObject("Moving cover").transform;
            movingCover.SetParent(rig, false);
            for (int side = -1; side <= 1; side += 2)
            {
                var parent = side < 0 ? movingCover : rig;
                float x = side * .104f;
                Panel(parent, "Leather board", new Vector3(x, 0, .019f), new Vector3(.211f, .329f, .017f), cover, bevel);
                Panel(parent, "Endpaper", new Vector3(x, 0, .010f), new Vector3(.196f, .309f, .010f), edge, bevel);
                Panel(parent, "Gathered leaves", new Vector3(x, -.001f, -.001f), new Vector3(.187f, .297f, .027f), paper, bevel);
                for (int i = 0; i < 4; i++)
                    Panel(parent, "Leaf line", new Vector3(x, -.141f, -.010f + i * .006f), new Vector3(.172f, .007f, .0015f), leaf, bevel);
                Panel(parent, "Gold cover inset", new Vector3(x, 0, .028f), new Vector3(.128f, .231f, .0025f), gold, bevel);
                Panel(parent, "Leather cover inset", new Vector3(x, 0, .030f), new Vector3(.121f, .222f, .0025f), cover, bevel);
                var ornament = Panel(parent, "Cover stamp", new Vector3(x, .025f, .033f), new Vector3(.048f, .048f, .003f), gold, bevel);
                ornament.localEulerAngles = new Vector3(0, 0, 45);
                for (int line = 0; line < 6; line++)
                    Panel(parent, "Printed line", new Vector3(x - side * (line == 5 ? .026f : 0), .059f - line * .024f, -.015f),
                        new Vector3(line == 5 ? .082f : .131f, .0025f, .0016f), leaf, bevel);
            }
            var turningPage = new GameObject("Turning leaf").transform;
            turningPage.SetParent(rig, false);
            Panel(turningPage, "Leaf", new Vector3(.099f, 0, -.020f), new Vector3(.187f, .29f, .002f), paper, bevel);
            turningPage.gameObject.SetActive(false);
            MakeHand(rig, -1, sphereMesh, bevel, glove, cloth, gold);
            MakeHand(rig, 1, sphereMesh, bevel, glove, cloth, gold);
            int layer = LayerMask.NameToLayer("FirstPersonViewModel");
            foreach (var item in held.GetComponentsInChildren<Transform>(true)) item.gameObject.layer = layer;
            foreach (var renderer in held.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            var heldAsset = PrefabUtility.SaveAsPrefabAsset(held, Root + "/HeldLibraryBook.prefab");
            Object.DestroyImmediate(held);
            return (shelfAsset, heldAsset);
        }

        private static void MakeHand(Transform parent, int side, Mesh sphere, Mesh bevel, Material glove, Material coat, Material cuff)
        {
            var hand = new GameObject(side < 0 ? "Left hand" : "Right hand").transform;
            hand.SetParent(parent, false);
            var arm = Panel(hand, "Coat sleeve", new Vector3(side * .052f, -.111f, -.090f),
                new Vector3(.074f, .215f, .097f), coat, sphere);
            arm.localEulerAngles = new Vector3(-27, 0, side * 21);
            var wrist = Panel(hand, "Cuff", new Vector3(side * .027f, -.051f, -.041f),
                new Vector3(.062f, .028f, .064f), cuff, bevel);
            wrist.localEulerAngles = arm.localEulerAngles;
            Panel(hand, "Glove palm", new Vector3(side * .006f, -.009f, .002f), new Vector3(.077f, .086f, .055f), glove, sphere);
            for (int i = 0; i < 4; i++)
            {
                var finger = Panel(hand, "Curled finger", new Vector3(side * (.026f - i * .016f), .020f + i * .005f, -.010f),
                    new Vector3(.022f, .047f - Mathf.Abs(i - 1) * .004f, .032f), glove, sphere);
                finger.localEulerAngles = new Vector3(38, 0, side * 8);
            }
            var thumb = Panel(hand, "Thumb over cover", new Vector3(-side * .033f, .001f, -.036f),
                new Vector3(.024f, .062f, .028f), glove, sphere);
            thumb.localEulerAngles = new Vector3(10, 0, side * 55);
        }

        private static Transform Panel(Transform parent, string name, Vector3 position, Vector3 scale, Material material, Mesh mesh)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            AddMesh(item, mesh, material);
            return item.transform;
        }

        private static void AddMesh(GameObject item, Mesh mesh, Material material)
        {
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Mesh BuildRoundedPanel()
        {
            string path = Root + "/BookPanelMesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh) return mesh;

            var outline = new Vector2[16];
            for (int corner = 0; corner < 4; corner++)
            {
                float start = corner * Mathf.PI / 2;
                var center = new Vector2(Mathf.Cos(start + .7854f), Mathf.Sin(start + .7854f)) * .574f;
                for (int i = 0; i < 4; i++)
                {
                    float angle = start + i * Mathf.PI / 6;
                    outline[corner * 4 + i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .094f;
                }
            }

            var vertices = new Vector3[66];
            for (int i = 0; i < 16; i++)
            {
                vertices[i] = (Vector3)(outline[i] * .92f) + Vector3.back * .5f;
                vertices[i + 16] = (Vector3)outline[i] + Vector3.back * .40f;
                vertices[i + 32] = (Vector3)outline[i] + Vector3.forward * .40f;
                vertices[i + 48] = (Vector3)(outline[i] * .92f) + Vector3.forward * .5f;
            }
            vertices[64] = Vector3.back * .5f;
            vertices[65] = Vector3.forward * .5f;

            var triangles = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 16; i++)
            {
                int next = (i + 1) % 16;
                triangles.AddRange(new[] { 64, next, i, 65, 48 + i, 48 + next });
                for (int ring = 0; ring < 3; ring++)
                {
                    int a = 16 * ring;
                    triangles.AddRange(new[] { a + i, a + next, a + 16 + i, a + next, a + next + 16, a + 16 + i });
                }
            }
            mesh = new Mesh { name = "Bevelled book panel", vertices = vertices, triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
