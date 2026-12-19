using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    // Coordinates are in the left comic panel, measured from its centre.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class RecordInHand : MaskableGraphic
    {
        float lift;
        public void Lift(float value)
        {
            if (Mathf.Approximately(lift,value)) return;
            lift=value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Color32 ink=new(22,34,48,255), gold=new(198,132,60,255), paper=new(246,229,192,255);
            Color32 shadow=new(134,76,49,255), skin=new(226,166,110,255), blue=new(47,68,82,255);
            float y=48*lift-48;
            void Quad(Color32 c,Vector2 a,Vector2 b,Vector2 d,Vector2 e)
            {
                int i=mesh.currentVertCount;
                foreach(var pos in new[]{a,b,d,e}) mesh.AddVert(pos,c,Vector2.zero);
                mesh.AddTriangle(i,i+1,i+2);
                mesh.AddTriangle(i,i+2,i+3);
            }
            // Cloth binding, page block, inset gilt rules and seal.
            Vector2 P(float u,float v)=>new(-120+u-.13f*v,y-107+v+.14f*u);
            void Cover(Color32 c,float x,float h,float w,float length)=>
                Quad(c,P(x,h),P(x,h+length),P(x+w,h+length),P(x+w,h));
            Cover(ink,-6,-18,238,305);
            Cover(paper,0,-12,226,24);
            Cover(ink,-6,0,238,287);
            Cover(gold,15,0,4,287);
            Cover(gold,31,16,182,254);
            Cover(blue,34,19,176,248);
            Cover(ink,41,26,162,234);
            Cover(gold,45,30,154,226);
            Cover(ink,47,32,150,222);
            for(int i=-4;i<=4;i++) {
                float h=42-7*Mathf.Abs(i);
                Cover(gold,120+i*12,143-h,4,2*h);
            }
            // Fingers curl behind the fore edge. The thumb settles on the cover.
            Vector2 H(float x,float v)=>new(x,y+v);
            Quad(ink,new(60,-233),H(63,-72),H(172,-50),new(221,-233));
            Quad(blue,new(70,-233),H(71,-88),H(165,-72),new(210,-233));
            Quad(gold,H(69,-133),H(70,-120),H(177,-101),H(179,-114));
            Quad(shadow,H(72,-108),H(95,-28),H(164,-13),H(164,-94));
            for(int i=0;i<4;i++)
            {
                float b=-73+i*23, x=113-.13f*(b+107);
                Quad(ink,H(x,b),H(x,b+23),H(166-i*3,b+32),H(161,b+2));
                Quad(skin,H(x+3,b+4),H(x+3,b+20),H(160-i*3,b+27),H(157,b+5));
            }
            float tip=27+lift*12;
            Quad(ink,H(70,-101),H(tip-6,-6),H(tip+17,9),H(142,-67));
            Quad(skin,H(77,-104),H(tip,-7),H(tip+16,3),H(139,-70));
            Quad(paper,H(tip+9,-12),H(tip+6,-6),H(tip+16,0),H(tip+28,-10));
        }
    }
}
