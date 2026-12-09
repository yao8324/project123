using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public enum BookPanelSize { Small, Medium, Large }

    public static class BookPanelStyle
    {
        public static readonly Color Surface = new Color(.105f, .091f, .079f, .97f);
        internal static readonly Color Toolbar = new Color(.146f, .129f, .111f, .97f);
        internal static readonly Color Hover = new Color(.30f, .23f, .15f);
        internal static readonly Color Pressed = new Color(.21f, .17f, .13f);
        internal static readonly Color Tooling = new Color(.69f, .53f, .33f);

        public static Vector2 DefaultSize(BookPanelSize size) => size switch
        {
            BookPanelSize.Large => new Vector2(1002, 608),
            BookPanelSize.Medium => new Vector2(490, 125),
            _ => new Vector2(260, 44)
        };

        internal static float Inset(BookPanelSize size) => size == BookPanelSize.Small ? 1 : 5;
        internal static float Line(BookPanelSize size) => size == BookPanelSize.Large ? 1.5f : 1;
        internal static float CornerLength(BookPanelSize size) => size == BookPanelSize.Large ? 26 : 9;

        public static CampaignBookCover Attach(Transform panel, BookPanelSize size)
        {
            var decoration = new GameObject("Book panel frame", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(CampaignBookCover));
            var rect = (RectTransform)decoration.transform;
            rect.SetParent(panel, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var frame = decoration.GetComponent<CampaignBookCover>();
            frame.SetPreset(size);
            frame.color = Tooling;
            frame.raycastTarget = false;
            return frame;
        }

        public static Transform AttachLargeCover(Transform panel)
        {
            AddDecor(panel,"Page edges",new Vector2(7,-2),new Vector2(979,597),new Color(.38f,.31f,.22f));
            AddDecor(panel,"Page edge rule",new Vector2(495,-2),new Vector2(1,595),new Color(.53f,.44f,.30f));
            var cover = AddDecor(panel,"Leather cover",new Vector2(-5,3),new Vector2(984,594),
                new Color(.105f,.096f,.089f));
            var frame = Attach(cover,BookPanelSize.Large).rectTransform;
            frame.anchorMin = frame.anchorMax = new Vector2(.5f,.5f);
            frame.anchoredPosition = new Vector2(15.5f,0);
            frame.sizeDelta = new Vector2(927,568);
            return cover;
        }

        static RectTransform AddDecor(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var child = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var image = child.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        internal static void Draw(Rect area, BookPanelSize size, Color? surface = null)
        {
            var oldColor = GUI.color;
            GUI.color = surface ?? Surface;
            DrawRect(area);
            float inset = Inset(size);
            var edge = new Rect(area.xMin + inset, area.yMin + inset, area.width - inset * 2, area.height - inset * 2);
            if (edge.width > 0 && edge.height > 0)
            {
                GUI.color = new Color(Tooling.r, Tooling.g, Tooling.b, .76f);
                DrawFrame(edge, Line(size));
                if (size != BookPanelSize.Small)
                {
                    float inner = size == BookPanelSize.Large ? 6 : 4;
                    edge = new Rect(edge.xMin + inner, edge.yMin + inner, edge.width - inner * 2, edge.height - inner * 2);
                    GUI.color = new Color(Tooling.r, Tooling.g, Tooling.b, .44f);
                    DrawFrame(edge, 1);
                }
            }
            GUI.color = oldColor;
        }

        static void DrawFrame(Rect edge, float line)
        {
            DrawRect(new Rect(edge.xMin, edge.yMin, edge.width, line));
            DrawRect(new Rect(edge.xMin, edge.yMax - line, edge.width, line));
            DrawRect(new Rect(edge.xMin, edge.yMin + line, line, edge.height - 2 * line));
            DrawRect(new Rect(edge.xMax - line, edge.yMin + line, line, edge.height - 2 * line));
        }

        static void DrawRect(Rect rect) => GUI.DrawTexture(rect, Texture2D.whiteTexture);
    }
}
