using System.Collections.Generic;
using UnityEngine;

namespace ArcaneArchive.Visuals
{
    // Small procedural mesh builder for the shared stage emblem and screen quad.
    internal sealed class WorldMergeMeshBuilder
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Color> colors = new();
        private readonly List<int> triangles = new();
        private readonly List<Vector2> uvs = new();

        public void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, bool both = false)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int k = 0; k < 4; k++) { colors.Add(color); uvs.Add(Vector2.zero); }
            triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
            triangles.Add(i); triangles.Add(i+2); triangles.Add(i+3);
            if (both) Panel(d, c, b, a, color);
        }

        public void Quad(Vector3 center, float width, float height, Color color)
        {
            Vector3 x = Vector3.right * (width * .5f), y = Vector3.up * (height * .5f);
            int i = vertices.Count;
            vertices.Add(center - x - y); vertices.Add(center - x + y);
            vertices.Add(center + x + y); vertices.Add(center + x - y);
            colors.Add(color); colors.Add(color); colors.Add(color); colors.Add(color);
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(1, 0));
            triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        // Faceted memory crystal: an irregular elongated bipyramid with a waist ring and flat-shaded faces.
        public void Crystal(Vector3 center, float radius, float height, Color top, Color bottom, int sides = 6, int seed = 7)
        {
            float H = height * 0.5f;
            Vector3 apexTop = center + new Vector3(0, H, 0);
            Vector3 apexBottom = center + new Vector3(0.02f * radius, -H, 0);
            var ringTop = new Vector3[sides];
            var ringBottom = new Vector3[sides];
            var colTop = new Color[sides];
            var colBottom = new Color[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / sides;
                float jitter = Mathf.Sin(seed * 1.7f + i * 2.31f) * 0.14f;
                float jitter2 = Mathf.Sin(seed * 3.1f + i * 4.13f) * 0.12f;
                ringTop[i] = center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius * (0.92f + jitter) + Vector3.up * (height * 0.11f + height * 0.05f * jitter2);
                ringBottom[i] = center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius * (0.78f + jitter2) * 0.92f - Vector3.up * (height * 0.15f + height * 0.04f * jitter);
                colTop[i] = Color.Lerp(bottom, top, 0.62f + 0.1f * jitter);
                colBottom[i] = Color.Lerp(bottom, top, 0.28f + 0.1f * jitter2);
            }
            void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
            {
                int i = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                colors.Add(ca); colors.Add(cb); colors.Add(cc);
                uvs.Add(Vector2.zero); uvs.Add(Vector2.zero); uvs.Add(Vector2.zero);
                triangles.AddRange(new[] { i, i + 1, i + 2 });
            }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Tri(apexTop, ringTop[i], ringTop[j], top, colTop[i], colTop[j]);
                // Two triangles for the waist band.
                Tri(ringTop[i], ringBottom[i], ringTop[j], colTop[i], colBottom[i], colTop[j]);
                Tri(ringTop[j], ringBottom[i], ringBottom[j], colTop[j], colBottom[i], colBottom[j]);
                Tri(apexBottom, ringBottom[j], ringBottom[i], bottom, colBottom[j], colBottom[i]);
            }
        }

        public void Beam(Vector3 center, Vector3 size, Color color, float roll = 0)
        {
            Quaternion q = Quaternion.Euler(0, 0, roll);
            Vector3 x = q * Vector3.right * (size.x * .5f), y = q * Vector3.up * (size.y * .5f), z = Vector3.forward * (size.z * .5f);
            void Face(Vector3 c, Vector3 u, Vector3 v) => Panel(c - u - v, c + u - v, c + u + v, c - u + v, color);
            Face(center + x, y, z); Face(center - x, z, y);
            Face(center + y, z, x); Face(center - y, x, z);
            Face(center + z, x, y); Face(center - z, y, x);
        }

        public void Ring(Vector3 center, float radius, float width, float fromDeg, float toDeg, Color color, int segments = 48)
        {
            float a0 = fromDeg * Mathf.Deg2Rad, a1 = toDeg * Mathf.Deg2Rad;
            for (int j = 0; j < segments; j++)
            {
                float t0 = Mathf.Lerp(a0, a1, j / (float)segments), t1 = Mathf.Lerp(a0, a1, (j + 1) / (float)segments);
                Vector3 Dir(float a, float r) => center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0);
                Panel(Dir(t0, radius - width * .5f), Dir(t0, radius + width * .5f), Dir(t1, radius + width * .5f), Dir(t1, radius - width * .5f), color, true);
            }
        }

        // Rounded horizontal section with a narrow bevel above and below. Winding is
        // consistent across the corner arcs so the wood and brass catch the same light.
        public void Slab(float height, float width, float thickness, float depth, float radius, Color finish)
        {
            const int count = 16;
            float bevel = Mathf.Min(thickness*.24f, .0045f);
            Vector3 At(int i, float y, float inset)
            {
                int quadrant = i%count/4;
                float a = (quadrant + (i%4)/3f)*Mathf.PI*.5f;
                float cx = (quadrant == 0 || quadrant == 3 ? 1 : -1)*(width*.5f-radius);
                float cz = (quadrant < 2 ? 1 : -1)*(depth*.5f-radius);
                return new Vector3(cx+Mathf.Cos(a)*(radius-inset), height+y, cz+Mathf.Sin(a)*(radius-inset));
            }
            float half = thickness*.5f;
            for (int i=0;i<count;i++)
            {
                void Strip(float y1,float inset1,float y2,float inset2,float tint)
                {
                    var edge = finish*tint;
                    edge.a = 1;
                    Panel(At(i,y1,inset1),At(i,y2,inset2),At(i+1,y2,inset2),At(i+1,y1,inset1),edge);
                }
                Strip(-half,bevel,bevel-half,0,.8f);
                Strip(bevel-half,0,half-bevel,0,1);
                Strip(half-bevel,0,half,bevel,1.24f);
            }
            // Opposite points on the outline form the upper and lower cap strips.
            for (int i=0; i<count/2-1; i++)
            {
                int a = count-1-i;
                Panel(At(i,half,bevel),At(a,half,bevel),At(a-1,half,bevel),At(i+1,half,bevel),finish);
                Panel(At(i,-half,bevel),At(i+1,-half,bevel),At(a-1,-half,bevel),At(a,-half,bevel),finish);
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    internal static class WorldMergeEmblemMesh
    {
        private static readonly Color GoldLight = new Color(1.24f, 1.02f, 0.66f);
        private static readonly Color GoldMid = new Color(0.98f, 0.72f, 0.32f);
        private static readonly Color GoldDeep = new Color(0.62f, 0.4f, 0.15f);

        // Same silhouette in both worlds: complete in the Glorious Library, cracked and incomplete in the Corrupted Library.
        public static Mesh Build(bool broken)
        {
            var b = new WorldMergeMeshBuilder();
            Vector3 o = Vector3.zero;
            b.Ring(o, 0.62f, 0.085f, broken ? -70f : 0f, broken ? 252f : 360f, GoldMid, 56);
            if (!broken) b.Ring(o, 0.62f, 0.085f, -90f, -70f, GoldDeep, 8);
            b.Ring(o, 0.47f, 0.022f, 0f, broken ? 300f : 360f, GoldDeep, 48);

            // Rays between the inner rings; the broken variant loses some rays.
            for (int i = 0; i < 16; i++)
            {
                if (broken && (i % 5 == 2 || i % 7 == 3)) continue;
                float a = i * Mathf.PI * 2f / 16f + (broken ? 0.07f : 0f);
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                float r0 = 0.29f, r1 = 0.43f;
                float w = 0.016f;
                Vector3 side = new Vector3(-dir.y, dir.x, 0) * w;
                Color c = i % 2 == 0 ? GoldLight : GoldMid;
                if (broken && i % 4 == 1) c = GoldDeep;
                b.Panel(o + dir * r0 - side, o + dir * r1 - side * 0.4f, o + dir * r1 + side * 0.4f, o + dir * r0 + side, c, true);
            }

            // Open book at the centre.
            Vector3 bookOffset = broken ? new Vector3(0.03f, -0.025f, 0.01f) : Vector3.zero;
            float tilt = broken ? 4f : 0f;
            Quaternion q = Quaternion.Euler(0, 0, tilt);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hinge = q * new Vector3(0.02f * s, -0.1f, 0) + bookOffset;
                Vector3 p0 = hinge;
                Vector3 p1 = hinge + q * new Vector3(0.27f * s, 0.02f, 0);
                Vector3 p2 = hinge + q * new Vector3(0.25f * s, 0.24f, 0);
                Vector3 p3 = hinge + q * new Vector3(0, 0.18f, 0);
                b.Panel(p0, p1, p2, p3, broken && s < 0 ? GoldDeep : GoldLight, true);
                // Page lines.
                for (int line = 1; line <= 2; line++)
                {
                    float f = line / 3f;
                    Vector3 l0 = Vector3.Lerp(p0, p3, f) + Vector3.Lerp(p1, p2, f) * 0.06f;
                    Vector3 l1 = Vector3.Lerp(p1, p2, f) * 0.92f + Vector3.Lerp(p0, p3, f) * 0.06f;
                    b.Panel(l0 + Vector3.up * 0.006f, l1 + Vector3.up * 0.006f, l1 - Vector3.up * 0.006f, l0 - Vector3.up * 0.006f, GoldDeep, true);
                }
            }
            b.Beam(o + bookOffset + new Vector3(0, -0.115f, 0.005f), new Vector3(0.05f, 0.03f, 0.04f), GoldMid);
            return b.Build(broken ? "Emblem broken" : "Emblem complete");
        }
    }
}
