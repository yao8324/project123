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

        // Shared by the IMGUI encounter and the canvas menus. Keep the rollers
        // and ink at the margins when the manuscript opens to a different width.
        static Sprite scroll, wash;
        public static Sprite Scroll => scroll ? scroll : scroll = MakePaper(false);
        public static Sprite Wash => wash ? wash : wash = MakePaper(true);

        static Sprite MakePaper(bool brush)
        {
            int w = brush ? 256 : 512, h = brush ? 40 : 600;
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false) {
                name = brush ? "Ink wash" : "Blighted paper", wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[w*h];
            var random = new System.Random(611);
            for (int y=0; y<h; ++y)
            {
                float v=(y+.5f)/h;
                float edge = Mathf.Min(y,h-1-y);
                float tear = 2*Mathf.PerlinNoise(.19f*y,1)+6*Mathf.PerlinNoise(.04f*y,3);
                for (int x=0; x<w; ++x)
                {
                    float u=(x+.5f)/w;
                    float grain=(float)random.NextDouble()-.5f;
                    float d=Mathf.Min(x,w-1-x);
                    Color c;
                    if (brush)
                    {
                        float a = Mathf.Sin(Mathf.PI*u);
                        c = new Color(1,1,1,a*a*Mathf.Clamp01((edge+grain*3-1)*.25f)*(.86f+.24f*grain));
                    }
                    else if (edge < 24)
                    {
                        float roll = Mathf.Clamp01(1-Mathf.Abs(edge-14)/9f);
                        c = Color.Lerp(new Color(.10f,.078f,.07f),new Color(.51f,.36f,.21f),roll*roll);
                        if (d<9 || d>25 && d<28) c*=1.42f;
                        c.a = edge>=6 && (edge<=22 || d>24) && d>1 ? 1 : 0;
                    }
                    else
                    {
                        float lip = d-18-tear-grain*2;
                        float cloud = Mathf.PerlinNoise(x*.014f,y*.014f);
                        float tint = (cloud-.5f)*.042f + grain*.026f;
                        c = new Color(.105f+tint,.095f+tint,.104f+tint);
                        float pool = (x<w/2 ? 1-v : v);
                        float bleed = pool*pool*(28+cloud*60+12*Mathf.PerlinNoise(x*.1f,y*.11f))-lip;
                        c = Color.Lerp(c,new Color(.044f,.021f,.042f),Mathf.Clamp01(bleed*.15f));
                        if (bleed>0) c.r += .19f*Mathf.Exp(-bleed*.14f)*pool;
                        c *= Mathf.Lerp(.42f,1f,Mathf.Clamp01((edge-24)*.035f));
                        c.a = Mathf.Clamp01(lip);
                    }
                    pixels[y*w+x]=c;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            var sprite=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,100,0,
                SpriteMeshType.FullRect,brush ? Vector4.zero : new Vector4(92,84,92,84));
            sprite.hideFlags=HideFlags.HideAndDontSave;
            return sprite;
        }

        public static Transform AttachLargeCover(Transform panel)
        {
            var image=panel.GetComponent<Image>();
            image.color=Color.white;
            image.sprite=Scroll;
            image.type=Image.Type.Sliced;
            return panel;
        }

        internal static void Draw(Rect area, BookPanelSize size, Color? surface = null)
        {
            if (area.height > 220 && size != BookPanelSize.Small)
            {
                GUI.DrawTexture(area, Scroll.texture);
                return;
            }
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
