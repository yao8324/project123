using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    // Thin waveform strip drawn on the holographic screen canvas. Independent of OS font glyph coverage.
    public sealed class WorldMergeWaveform : MaskableGraphic
    {
        public float energy = 1f;
        public float glitch;
        public float speed = 2.4f;
        public float seed = 1f;
        public int samples = 110;
        public float thickness = 2.4f;

        protected override void Awake()
        {
            base.Awake();
            useLegacyMeshGeneration = false;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            float t = Time.unscaledTime * speed;
            var points = new Vector2[samples];
            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)(samples - 1);
                float x = Mathf.Lerp(rect.xMin, rect.xMax, u);
                float envelope = Mathf.Sin(Mathf.PI * u);
                float n = Mathf.PerlinNoise(u * 9f + seed * 3.1f, t * 0.7f + seed) * 2f - 1f;
                float wave = Mathf.Sin(u * 46f - t * 3.1f + seed) * 0.55f + Mathf.Sin(u * 19f + t * 1.7f) * 0.3f + n * 0.45f;
                float drop = 1f;
                if (glitch > 0.01f)
                {
                    float h = Mathf.Abs(Mathf.Sin(Mathf.Floor(u * 47f + seed) * 12.9898f + Mathf.Floor(Time.unscaledTime * 19f) * 78.233f) * 43758.5453f);
                    h -= Mathf.Floor(h);
                    if (h < glitch * 0.55f) drop = 0.05f;
                    wave += (h - 0.5f) * glitch * 1.4f;
                }
                points[i] = new Vector2(x, rect.center.y + wave * envelope * energy * rect.height * 0.48f * drop);
            }
            Color32 c = color;
            float half = thickness * 0.5f;
            for (int i = 0; i < samples - 1; i++)
            {
                Vector2 a = points[i], b = points[i + 1];
                Vector2 d = (b - a).normalized;
                Vector2 nrm = new Vector2(-d.y, d.x) * half;
                int v = vh.currentVertCount;
                vh.AddVert(a - nrm, c, Vector2.zero);
                vh.AddVert(a + nrm, c, Vector2.zero);
                vh.AddVert(b + nrm, c, Vector2.zero);
                vh.AddVert(b - nrm, c, Vector2.zero);
                vh.AddTriangle(v, v + 1, v + 2);
                vh.AddTriangle(v, v + 2, v + 3);
            }
        }
    }
}
