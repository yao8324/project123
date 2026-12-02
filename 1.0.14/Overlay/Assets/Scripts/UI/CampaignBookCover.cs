using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed class CampaignBookCover : Image
    {
        [SerializeField] BookPanelSize preset = BookPanelSize.Large;
        internal void SetPreset(BookPanelSize size)
        {
            preset = size;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var area = GetPixelAdjustedRect();
            float inset = BookPanelStyle.Inset(preset);
            var outside = new Rect(area.xMin + inset, area.yMin + inset, area.width - 2 * inset, area.height - 2 * inset);
            if (outside.width <= 0 || outside.height <= 0) return;
            Rectangle(mesh, outside, BookPanelStyle.Line(preset), Tint(.76f));
            if (preset == BookPanelSize.Small) return;

            inset += preset == BookPanelSize.Large ? 6 : 4;
            var inside = new Rect(area.xMin + inset, area.yMin + inset, area.width - 2 * inset, area.height - 2 * inset);
            if (inside.width <= 0 || inside.height <= 0) return;
            Rectangle(mesh, inside, 1, Tint(.44f));
            if (preset == BookPanelSize.Medium)
            {
                float corner = Mathf.Min(BookPanelStyle.CornerLength(preset), inside.height * .25f);
                SmallCorner(mesh, new Vector2(inside.xMin, inside.yMin), corner, corner);
                SmallCorner(mesh, new Vector2(inside.xMax, inside.yMin), -corner, corner);
                SmallCorner(mesh, new Vector2(inside.xMin, inside.yMax), corner, -corner);
                SmallCorner(mesh, new Vector2(inside.xMax, inside.yMax), -corner, -corner);
                return;
            }

            Corner(mesh, new Vector2(inside.xMin, inside.yMax), 1, -1);
            Corner(mesh, new Vector2(inside.xMax, inside.yMax), -1, -1);
            Corner(mesh, new Vector2(inside.xMin, inside.yMin), 1, 1);
            Corner(mesh, new Vector2(inside.xMax, inside.yMin), -1, 1);

            EdgeMark(mesh, new Vector2(inside.center.x, inside.yMax), Vector2.right);
            EdgeMark(mesh, new Vector2(inside.center.x, inside.yMin), Vector2.right);
            EdgeMark(mesh, new Vector2(inside.xMin, inside.center.y), Vector2.up);
            EdgeMark(mesh, new Vector2(inside.xMax, inside.center.y), Vector2.up);
        }

        void SmallCorner(VertexHelper mesh, Vector2 origin, float x, float y)
        {
            Stroke(mesh, origin, origin + new Vector2(x, 0), 1, Tint(.9f));
            Stroke(mesh, origin, origin + new Vector2(0, y), 1, Tint(.9f));
        }

        void Corner(VertexHelper mesh, Vector2 origin, float x, float y)
        {
            var brass = Tint(.87f);
            var shadow = Tint(.55f);
            var horizontal = new Vector2(x, 0);
            var vertical = new Vector2(0, y);
            var elbow = origin + (horizontal + vertical) * 13;
            Stroke(mesh, elbow + horizontal * 37, elbow, 1.15f, brass);
            Stroke(mesh, elbow, elbow + vertical * 37, 1.15f, brass);
            var diagonally = (horizontal + vertical).normalized;
            var across = (horizontal - vertical).normalized;
            var diamond = elbow + diagonally * 11f;
            Diamond(mesh, diamond, diagonally, across, 7, 3.6f, brass);

            Curl(mesh, elbow + horizontal * 34 + vertical * 2, horizontal, vertical, shadow);
            Curl(mesh, elbow + horizontal * 2 + vertical * 34, vertical, horizontal, shadow);
            Diamond(mesh, elbow + horizontal * 48, horizontal, vertical, 3.4f, 1.8f, shadow);
            Diamond(mesh, elbow + vertical * 48, vertical, horizontal, 3.4f, 1.8f, shadow);
        }

        static void Curl(VertexHelper mesh, Vector2 start, Vector2 axis, Vector2 inward, Color32 tint)
        {
            Vector2 controlA = start - axis * 18 + inward;
            Vector2 controlB = start - axis * 15 + inward * 22;
            Vector2 finish = start - axis * 4 + inward * 14;
            var previous = start;
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f;
                var next = Vector2.Lerp(
                    Vector2.Lerp(Vector2.Lerp(start, controlA, t), Vector2.Lerp(controlA, controlB, t), t),
                    Vector2.Lerp(Vector2.Lerp(controlA, controlB, t), Vector2.Lerp(controlB, finish, t), t), t);
                Stroke(mesh, previous, next, 1.1f, tint);
                previous = next;
            }
        }

        void EdgeMark(VertexHelper mesh, Vector2 position, Vector2 axis)
        {
            var normal = new Vector2(-axis.y, axis.x);
            Diamond(mesh, position, axis, normal, 9, 3.8f, Tint(.82f));
            Diamond(mesh, position - axis * 14, axis, normal, 2.5f, 1.4f, Tint(.62f));
            Diamond(mesh, position + axis * 14, axis, normal, 2.5f, 1.4f, Tint(.62f));
        }

        static void Rectangle(VertexHelper mesh, Rect r, float width, Color32 tint)
        {
            var a = new Vector2(r.xMin, r.yMin);
            var b = new Vector2(r.xMax, r.yMin);
            var c = new Vector2(r.xMax, r.yMax);
            var d = new Vector2(r.xMin, r.yMax);
            Stroke(mesh, a, b, width, tint);
            Stroke(mesh, b, c, width, tint);
            Stroke(mesh, c, d, width, tint);
            Stroke(mesh, d, a, width, tint);
        }

        static void Diamond(VertexHelper mesh, Vector2 position, Vector2 axis, Vector2 normal,
            float length, float width, Color32 tint)
        {
            var a = position - axis * length;
            var b = position + normal * width;
            var c = position + axis * length;
            var d = position - normal * width;
            Stroke(mesh, a, b, 1, tint);
            Stroke(mesh, b, c, 1, tint);
            Stroke(mesh, c, d, 1, tint);
            Stroke(mesh, d, a, 1, tint);
        }

        static void Stroke(VertexHelper mesh, Vector2 start, Vector2 end, float width, Color32 tint)
        {
            var direction = (end - start).normalized;
            var side = new Vector2(-direction.y, direction.x) * (width * .5f);
            int i = mesh.currentVertCount;
            mesh.AddVert(start - side, tint, Vector2.zero);
            mesh.AddVert(start + side, tint, Vector2.zero);
            mesh.AddVert(end + side, tint, Vector2.zero);
            mesh.AddVert(end - side, tint, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }

        Color32 Tint(float opacity)
        {
            var value = color;
            value.a *= opacity;
            return value;
        }
    }
}

