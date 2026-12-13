using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    // Thin line symbols share a 24-unit grid. They don't depend on the OS font's symbol coverage.
    internal enum Symbol
    {
        None, Library, Book, Room, Settings, Globe, Folder, Plus, Replace, History, Gallery,
        Right, Left, Close, Check, Search, Bookmark, Minus, Route, Monitor, Home, Info, Alert,
        Reticle
    }

    [AddComponentMenu(""), RequireComponent(typeof(CanvasRenderer))]
    public sealed class LibrarySymbol : MaskableGraphic
    {
        private Symbol kind;
        private VertexHelper mesh;
        private float unit;
        private Vector2 centre;

        internal void Draw(Symbol symbol)
        {
            useLegacyMeshGeneration = false;
            kind = symbol;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            mesh = vh;
            var rect = rectTransform.rect;
            unit = Mathf.Min(rect.width, rect.height) / 24f;
            centre = rect.center;

            switch (kind)
            {
                case Symbol.Library:
                    Path(2, 7, 2, 18, 12, 22, 22, 18, 22, 7);
                    Path(5, 4, 5, 15, 12, 18.5f, 19, 15, 19, 4);
                    Path(8, 2, 8, 12, 12, 15, 16, 12, 16, 2);
                    Segment(12, 4, 12, 10, 2.6f);
                    break;
                case Symbol.Book:
                    Path(12, 6, 8, 4, 2, 4, 2, 18, 8, 18, 12, 20, 16, 18, 22, 18, 22, 4, 16, 4, 12, 6, 12, 20);
                    break;
                case Symbol.Room:
                    Path(3, 21, 5, 21, 5, 3, 19, 3, 19, 21, 21, 21);
                    Path(5, 3, 14, 6, 14, 21, 5, 21);
                    Segment(10.8f, 13, 11.1f, 13, 2.25f);
                    break;
                case Symbol.Settings:
                    Ring(12, 12, 8.2f);
                    Ring(12, 12, 3);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4;
                        Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                        Segment(12 + d.x * 8, 12 + d.y * 8, 12 + d.x * 10, 12 + d.y * 10, 2.55f);
                    }
                    break;
                case Symbol.Globe:
                    Ring(12, 12, 9.5f);
                    Ring(12, 12, 4.3f, 9.5f);
                    Segment(3, 12, 21, 12);
                    break;
                case Symbol.Folder:
                    Path(2, 19, 2, 5, 9, 5, 11, 8, 21, 8, 21, 11);
                    Path(2, 19, 5, 11, 22, 11, 19, 19, 2, 19);
                    break;
                case Symbol.Plus:
                    Segment(12, 5, 12, 19);
                    Segment(5, 12, 19, 12);
                    break;
                case Symbol.Minus: Segment(5, 12, 19, 12); break;
                case Symbol.Replace:
                    Path(3, 8, 20, 8, 16, 4);
                    Path(21, 16, 4, 16, 8, 20);
                    break;
                case Symbol.History:
                    Ring(12, 12, 9, 9, 205, 514);
                    Path(2, 4, 2.8f, 9, 7.5f, 8.2f);
                    Path(12, 7, 12, 12, 16, 14);
                    break;
                case Symbol.Gallery:
                    Path(2, 20, 2, 7, 7, 7, 7, 20, 2, 20);
                    Path(7, 20, 7, 3, 12, 3, 12, 20, 7, 20);
                    Path(14, 6, 18, 5, 22, 19, 18, 20, 14, 6);
                    break;
                case Symbol.Right:
                    Path(13, 5, 20, 12, 13, 19);
                    Segment(4, 12, 20, 12);
                    break;
                case Symbol.Left:
                    Path(11, 5, 4, 12, 11, 19);
                    Segment(4, 12, 20, 12);
                    break;
                case Symbol.Close: Segment(5, 5, 19, 19); Segment(5, 19, 19, 5); break;
                case Symbol.Check: Path(3, 12, 9, 18, 21, 5); break;
                case Symbol.Search: Ring(10, 10, 7); Segment(15, 15, 21, 21, 2); break;
                case Symbol.Bookmark: Path(5, 21, 5, 3, 19, 3, 19, 21, 12, 16, 5, 21); break;
                case Symbol.Route: Path(2, 10, 21, 3, 14, 22, 11, 13, 2, 10, 11, 13, 21, 3); break;
                case Symbol.Monitor:
                    Path(2, 4, 22, 4, 22, 17, 2, 17, 2, 4);
                    Segment(12, 17, 12, 21); Segment(7, 21, 17, 21);
                    break;
                case Symbol.Home: Path(2, 11, 12, 3, 22, 11, 20, 11, 20, 21, 14, 21, 14, 14, 10, 14, 10, 21, 4, 21, 4, 11, 2, 11); break;
                case Symbol.Info:
                    Ring(12, 12, 9.5f);
                    Segment(12, 11, 12, 16.5f); Segment(12, 7, 12, 7.4f, 2.1f);
                    break;
                case Symbol.Alert:
                    Path(2, 20, 12, 3, 22, 20, 2, 20);
                    Segment(12, 10, 12, 13); Segment(12, 16, 12, 16.2f, 2);
                    break;
                case Symbol.Reticle:
                    Ring(12, 12, 7);
                    Segment(12, 12, 12, 12.1f, 4);
                    break;
            }
            mesh = null;
        }

        private void Path(params float[] points)
        {
            for (int i = 2; i < points.Length; i += 2)
                Segment(points[i - 2], points[i - 1], points[i], points[i + 1]);
        }

        private void Ring(float x, float y, float rx, float ry = 0, int start = 0, int end = 360)
        {
            if (ry == 0) ry = rx;
            float px = x + Mathf.Cos(start * Mathf.Deg2Rad) * rx, py = y + Mathf.Sin(start * Mathf.Deg2Rad) * ry;
            for (int a = start + 12; a < end + 12; a += 12)
            {
                float t = Mathf.Min(a, end) * Mathf.Deg2Rad;
                float qx = x + Mathf.Cos(t) * rx, qy = y + Mathf.Sin(t) * ry;
                Segment(px, py, qx, qy, 1.65f, .1f);
                px = qx; py = qy;
            }
        }

        private void Segment(float x1, float y1, float x2, float y2, float weight = 1.75f, float extend = .52f)
        {
            Vector2 a = centre + new Vector2(x1 - 12, 12 - y1) * unit;
            Vector2 b = centre + new Vector2(x2 - 12, 12 - y2) * unit;
            Vector2 d = (b - a).normalized;
            Vector2 n = new(-d.y, d.x);
            a -= d * (extend * unit);
            b += d * (extend * unit);
            float w = weight * .5f * unit;
            float edge = Mathf.Min(.5f, w * .75f);
            Color32 ink = color, clear = ink;
            clear.a = 0;
            void Pair(float offset, Color32 c)
            {
                mesh.AddVert(a + offset * n, c, new Vector2(.5f, .5f));
                mesh.AddVert(b + offset * n, c, new Vector2(.5f, .5f));
            }
            int j = mesh.currentVertCount;
            Pair(-w - edge, clear); Pair(-w + edge, ink);
            Pair(w - edge, ink); Pair(w + edge, clear);
            for (int i = j; i < j + 6; i += 2)
            {
                mesh.AddTriangle(i, i + 2, i + 1);
                mesh.AddTriangle(i + 1, i + 2, i + 3);
            }
        }
    }
}
