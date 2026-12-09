using UnityEngine;

namespace ArcaneArchive.Visuals
{
    internal sealed class ArchiveStoryProp : MonoBehaviour
    {
        private Material wood, cloth, paper, ribbon;
        private Mesh bodyMesh;
        private LineRenderer highlight;
        private Transform[] scatteredBooks;
        private int kind;

        internal void Initialize(int propKind, GameObject bookPrefab, Material markerMaterial)
        {
            kind = propKind;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            wood = new Material(shader) { color = new Color(.18f, .085f, .04f) };
            cloth = new Material(shader) { color = new Color(.14f, .16f, .19f) };
            paper = new Material(shader) { color = new Color(.77f, .65f, .45f) };
            ribbon = new Material(shader) { color = new Color(.10f, .25f, .42f) };

            switch (kind)
            {
                case 0:
                    Box("Registration table", new Vector3(0, .74f, 0), new Vector3(.92f, .09f, .54f), wood);
                    for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                        Box("Desk leg", new Vector3(x * .36f, .35f, z * .20f), new Vector3(.07f, .70f, .07f), wood);
                    Box("Bequest letter", new Vector3(-.08f, .81f, 0), new Vector3(.32f, .025f, .21f), paper);
                    Box("Blue ribbon", new Vector3(-.08f, .826f, 0), new Vector3(.027f, .012f, .22f), ribbon);
                    Box("Wax stamp", new Vector3(.21f, .83f, .04f), new Vector3(.074f, .067f, .07f), wood);
                    break;
                case 1:
                    scatteredBooks = new Transform[3];
                    for (int i = 0; i < scatteredBooks.Length; i++)
                    {
                        var book = Instantiate(bookPrefab, transform);
                        book.name = "Scattered archive book";
                        foreach (var collider in book.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                        book.transform.SetLocalPositionAndRotation(
                            new Vector3((i - 1) * .38f, .035f, (i % 2) * .23f),
                            Quaternion.Euler(0, i * 39 - 31, 0));
                        book.transform.localScale = Vector3.one * .68f;
                        scatteredBooks[i] = book.transform;
                    }
                    break;
                case 2:
                    BuildBodyBag();
                    Box("Drawstring", new Vector3(0, .13f, -.72f), new Vector3(.29f, .018f, .025f), paper);
                    break;
                case 3:
                    Box("Blue-ribbon envelope", new Vector3(.10f, .055f, .04f), new Vector3(.38f, .08f, .28f), paper);
                    Box("Binding ribbon", new Vector3(.10f, .102f, .04f), new Vector3(.035f, .02f, .30f), ribbon);
                    Box("Registrar badge", new Vector3(-.19f, .05f, -.09f), new Vector3(.14f, .03f, .095f), wood);
                    Box("Badge plate", new Vector3(-.19f, .069f, -.09f), new Vector3(.11f, .012f, .069f), paper);
                    break;
            }

            if (markerMaterial)
            {
                highlight = gameObject.AddComponent<LineRenderer>();
                highlight.sharedMaterial = markerMaterial;
                highlight.loop = true;
                highlight.useWorldSpace = false;
                highlight.startWidth = highlight.endWidth = .031f;
                highlight.positionCount = 40;
                for (int i = 0; i < highlight.positionCount; i++)
                {
                    float angle = i * 2 * Mathf.PI / highlight.positionCount;
                    highlight.SetPosition(i, new Vector3(Mathf.Cos(angle) * .68f, .036f,
                        Mathf.Sin(angle) * (kind == 2 ? 1.0f : .64f)));
                }
                highlight.enabled = false;
            }
        }

        internal void SetTarget(bool enabled)
        {
            if (highlight) highlight.enabled = enabled;
        }

        internal void Complete()
        {
            SetTarget(false);
            if (kind == 1)
                for (int i = 0; i < scatteredBooks.Length; i++)
                    scatteredBooks[i].SetLocalPositionAndRotation(new Vector3(.27f, .03f + .078f * i, .12f), Quaternion.identity);
            if (kind == 3) gameObject.SetActive(false);
        }

        private void Box(string objectName, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = objectName;
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            var collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
        }

        private void BuildBodyBag()
        {
            const int sides = 20;
            float[] width = { .11f, .15f, .27f, .32f, .29f, .25f, .22f, .19f, .17f, .14f, .11f };
            float[] height = { .09f, .16f, .18f, .20f, .20f, .17f, .13f, .12f, .10f, .10f, .07f };
            var verts = new Vector3[width.Length * sides];
            var indices = new System.Collections.Generic.List<int>();
            for (int section = 0; section < width.Length; section++)
            for (int side = 0; side < sides; side++)
            {
                float angle = side * Mathf.PI * 2 / sides;
                float z = Mathf.Lerp(-.92f, .92f, (float)section / (width.Length - 1));
                float fold = .012f * Mathf.Sin(side * 3.1f + section * 2.3f);
                verts[section * sides + side] = new Vector3(Mathf.Cos(angle) * (width[section] + fold),
                    .02f + height[section] * (.5f + .5f * Mathf.Sin(angle)), z);
                if (section == 0) continue;
                int lower = (section - 1) * sides + side;
                int upper = section * sides + side;
                int adjacent = (side + 1) % sides - side;
                indices.Add(lower); indices.Add(upper); indices.Add(upper + adjacent);
                indices.Add(lower); indices.Add(upper + adjacent); indices.Add(lower + adjacent);
            }
            for (int i = 1; i < sides - 1; i++)
            {
                indices.Add(0); indices.Add(i); indices.Add(i + 1);
                int end = (width.Length - 1) * sides;
                indices.Add(end); indices.Add(end + i + 1); indices.Add(end + i);
            }
            for (int i = 0; i < indices.Count; i += 3)
                (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);

            bodyMesh = new Mesh { name = "Closed canvas body bag", vertices = verts, triangles = indices.ToArray() };
            bodyMesh.RecalculateNormals();
            var bag = new GameObject("Closed canvas body bag", typeof(MeshFilter), typeof(MeshRenderer));
            bag.transform.SetParent(transform, false);
            bag.GetComponent<MeshFilter>().sharedMesh = bodyMesh;
            bag.GetComponent<MeshRenderer>().sharedMaterial = cloth;
        }

        private void OnDestroy()
        {
            if (wood) Destroy(wood);
            if (cloth) Destroy(cloth);
            if (paper) Destroy(paper);
            if (ribbon) Destroy(ribbon);
            if (bodyMesh) Destroy(bodyMesh);
        }
    }
}
