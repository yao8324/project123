using UnityEngine;

namespace ArcaneArchive.Visuals
{
    internal sealed class ArchiveShelfGuide : MonoBehaviour
    {
        private const int DustCount = 38;
        private const float DustSpacing = .32f;
        private readonly Transform[] dust = new Transform[DustCount];
        private readonly Transform[] wings = new Transform[4];
        private Transform fairy;
        private Mesh sphere;

        public void Initialize(Material light)
        {
            // Use Unity's shared sphere mesh. The guide visuals never participate in collision or interaction.
            var sample = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sample.SetActive(false);
            sphere = sample.GetComponent<MeshFilter>().sharedMesh;
            Destroy(sample);

            fairy = new GameObject("ArchiveGuideFairy").transform;
            fairy.SetParent(transform, false);
            MakeLight("Fairy body", fairy, Vector3.zero, new Vector3(.105f, .17f, .11f), light);
            for (int i = 0; i < wings.Length; i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                wings[i] = new GameObject("Fairy wing pivot").transform;
                wings[i].SetParent(fairy, false);
                wings[i].localPosition = Vector3.right * (side * .05f);
                bool upper = i < 2;
                var wing = MakeLight("Fairy wing", wings[i], new Vector3(side * (upper ? .09f : .06f), upper ? .065f : -.05f, 0),
                    new Vector3(upper ? .22f : .14f, .09f, .026f), light);
                wing.localRotation = Quaternion.Euler(0, 0, (upper ? 35 : -32) * side);
            }
            for (int i = 0; i < dust.Length; i++)
                dust[i] = MakeLight("Magic dust", transform, Vector3.zero, Vector3.one * .04f, light);
        }

        public void Present(Vector3[] route)
        {
            float time = Time.unscaledTime;
            float distance = 0;
            for (int i = 1; i < route.Length; i++) distance += Vector3.Distance(route[i - 1], route[i]);

            Vector3 lead = Sample(route, Mathf.Min(2.6f, distance));
            Vector3 next = Sample(route, Mathf.Min(3.15f, distance));
            Vector3 forward = Vector3.ProjectOnPlane(next - lead, Vector3.up);
            if (forward.sqrMagnitude > .01f) fairy.rotation = Quaternion.LookRotation(forward);
            fairy.position = lead + Vector3.up * (1.35f + Mathf.Sin(time * 5) * .10f);
            for (int i = 0; i < wings.Length; i++)
                wings[i].localRotation = Quaternion.Euler(0, Mathf.Sin(time * 25) * 48 * (i % 2 == 0 ? -1 : 1), 0);

            float flow = Mathf.Repeat(time * .70f, DustSpacing);
            for (int i = 0; i < dust.Length; i++)
            {
                float along = .34f + i * DustSpacing + flow;
                bool visible = along <= distance;
                dust[i].gameObject.SetActive(visible);
                if (!visible) continue;
                Vector3 p = Sample(route, along);
                p.x += .11f * Mathf.Sin(i * 7.1f + time * 2);
                p.z += .10f * Mathf.Cos(i * 6.2f + time * 2);
                p.y += .17f + .10f * Mathf.Sin(i * 2.7f + time * 3);
                dust[i].position = p;
                dust[i].localScale = Vector3.one * (.034f + .024f * (.5f + .5f * Mathf.Sin(i * 2.1f + time * 4)));
            }
        }

        private static Vector3 Sample(Vector3[] route, float distance)
        {
            for (int i = 1; i < route.Length; i++)
            {
                float length = Vector3.Distance(route[i - 1], route[i]);
                if (distance <= length && length > .0001f)
                    return Vector3.Lerp(route[i - 1], route[i], distance / length);
                distance -= length;
            }
            return route[route.Length - 1];
        }

        private Transform MakeLight(string name, Transform parent, Vector3 position, Vector3 scale, Material light)
        {
            var lightObject = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = position;
            lightObject.transform.localScale = scale;
            lightObject.GetComponent<MeshFilter>().sharedMesh = sphere;
            var renderer = lightObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = light;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return lightObject.transform;
        }
    }
}
