using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    // Fill the canvas without stretching the painting. Anchor the open book to the right
    // of the title when a 4:3 game view cuts off part of the illustration.
    [AddComponentMenu("")]
    public sealed class LibraryCover : RawImage
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (!texture || r.height <= 0 || r.width <= 0) return;
            float ratio = (r.width / r.height) / (texture.width / (float)texture.height);
            float w = Mathf.Min(1, ratio), h = Mathf.Min(1, 1 / ratio);
            float u = (1 - w) * .70f, v = (1 - h) * .5f;
            void Strand(float offset, float opacity)
            {
                int i = vh.currentVertCount;
                float x = r.xMin + r.width * offset;
                float s = u + w * offset;
                Color tint = color;
                tint.a *= opacity;
                vh.AddVert(new Vector2(x, r.yMin), tint, new Vector2(s, v));
                vh.AddVert(new Vector2(x, r.yMax), tint, new Vector2(s, v + h));
                if (i < 2) return;
                vh.AddTriangle(i - 2, i - 1, i + 1);
                vh.AddTriangle(i - 2, i + 1, i);
            }
            Strand(0, .10f);
            Strand(.25f, .135f);
            Strand(.36f, .23f);
            Strand(.44f, .49f);
            Strand(.53f, .90f);
            Strand(.59f, 1);
            Strand(1, 1);
        }
    }
}
