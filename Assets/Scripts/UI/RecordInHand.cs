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
            Color32 ink=new(23,34,49,255), blue=new(34,54,73,255), edge=new(65,85,96,255);
            Color32 gold=new(201,133,53,255), foil=new(255,208,114,255), ox=new(120,67,44,255);
            Color32 paper=new(247,232,198,255), light=new(255,243,208,255), shade=new(214,181,135,255);
            Color32 skin=new(225,156,102,255), lit=new(247,192,134,255), warm=new(177,101,64,255);
            Vector2 V(float x,float y)=>new(x,y);
            Vector2 Rad(float angle)=>V(Mathf.Cos(angle),Mathf.Sin(angle));
            void Quad(Color32 c,Vector2 a,Vector2 b,Vector2 d,Vector2 e)
            {
                int k=mesh.currentVertCount;
                mesh.AddVert(a,c,Vector2.zero);mesh.AddVert(b,c,Vector2.zero);
                mesh.AddVert(d,c,Vector2.zero);mesh.AddVert(e,c,Vector2.zero);
                mesh.AddTriangle(k,k+1,k+2);mesh.AddTriangle(k,k+2,k+3);
            }
            void Stroke(Color32 c,Vector2 a,Vector2 b,float w)
            {
                var n=Vector2.Perpendicular(b-a).normalized*w*.5f;
                Quad(c,a+n,b+n,b-n,a-n);
            }
            void Ring(Color32 c,Vector2 p,float r,float w,int steps=48)
            {
                for(int i=0;i<steps;i++)
                {
                    var a=Rad(2*Mathf.PI*i/steps);
                    var b=Rad(2*Mathf.PI*(i+1)/steps);
                    Quad(c,p+a*r,p+b*r,p+b*(r-w),p+a*(r-w));
                }
            }
            void Dot(Color32 c,Vector2 p,float r)=>Ring(c,p,r,r,18);
            void Round(Color32 c,Vector2 a,Vector2 b,float r)
            {
                Stroke(c,a,b,r*2);Dot(c,a,r);Dot(c,b,r);
            }
            void RectInk(Color32 c,float w,float h)=>Quad(c,V(-w,-h),V(-w,h),V(w,h),V(w,-h));
            RectInk(ink,230,233);RectInk(paper,226,229);
            RectInk(gold,214,217);RectInk(paper,213,216);
            // A faint printed sunburst behind the gilt cloth boards.
            for(int i=0;i<74;i++)
            {
                var a=Rad(i*.08491f);
                float end=206/Mathf.Max(Mathf.Abs(a.x),Mathf.Abs(a.y));
                Stroke(shade,a*(127+i%5*10),a*end,i%4==0?2:.75f);
            }
            for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2)
            {
                var p=V(s*201,k*204);
                Dot(ink,p,4);Dot(foil,p,2.5f);
            }
            float y=lift*34-34;
            Vector2 H(float u,float v)=>V(u,v+y);
            Vector2 P(float u,float v)=>H(-111+u-.148f*v,-113+v+.132f*u);
            void Board(Color32 c,float x,float b,float w,float h)=>
                Quad(c,P(x,b),P(x,b+h),P(x+w,b+h),P(x+w,b));
            // Palm behind the book, with a dark turn of cloth at the wrist.
            Quad(ink,H(54,-169),H(39,-30),H(137,5),H(161,-138));
            Quad(warm,H(60,-167),H(47,-33),H(132,1),H(155,-132));
            Round(ink,H(129,-48),H(116,42),29);
            Round(skin,H(129,-48),H(116,42),25);
            Board(ink,-9,-10,227,284);
            Board(blue,-6,-6,222,275);
            Board(shade,1,-3,210,38);
            for(int i=0;i<6;i++) Board(i%2==0?light:paper,3,1+3*i,208,1.7f);
            Board(ink,-10,17,232,267);
            Board(blue,-6,21,224,259);
            Board(edge,-5,24,6,253);
            Board(ink,6,21,11,259);
            Board(gold,19,22,2,257);
            for(int i=0;i<4;i++)
            {
                Board(ink,-8,43+68*i,27,13);
                Board(gold,-7,46+68*i,24,7);
                Board(foil,-5,50+68*i,15,2);
            }
            Board(gold,31,33,176,235);Board(ink,34,36,170,229);
            Board(gold,39,41,160,219);Board(blue,40,42,158,217);
            for(int i=0;i<4;i++)
            {
                float u=i%2==0?34:204,v=i<2?36:265;
                var a=P(u,v);var b=P(u+(i%2==0?28:-28),v);var c=P(u,v+(i<2?28:-28));
                Quad(gold,a,b,c,a);
                Stroke(foil,b,c,2);
                Dot(ink,P(u+(i%2==0?7:-7),v+(i<2?7:-7)),3);
            }
            Vector2 centre=P(119,151);
            Ring(gold,centre,66,1.7f);Ring(ink,centre,62,62);
            Ring(foil,centre,55,1);Ring(gold,centre,47,1.5f);
            for(int i=0;i<48;i++)
            {
                var d=Rad(i*Mathf.PI/24+.13f);
                Stroke(i%4==0?foil:gold,centre+d*57,centre+d*(i%4==0?64:60),i%4==0?2:1);
            }
            for(int i=-5;i<=5;i++)
            {
                float h=30-4*Mathf.Abs(i)+5*Mathf.Sin(i*2);
                Round(i%2==0?foil:gold,P(119+i*6.4f,151-h),P(119+i*6.4f,151+h),1.5f);
            }
            for(int i=-1;i<=1;i+=2)
            {
                var p=P(119,151+84*i);
                for(int j=-1;j<=1;j+=2)Quad(gold,p+V(0,14),p+V(j*5,0),p-V(0,14),p);
                Dot(foil,p,2.6f);
            }

            // The fingers curl around the fore edge. The thumb overlaps the spine-side palm.
            for(int i=0;i<4;i++)
            {
                var a=H(97+7*i,42-i*30);
                var b=H(125+5*i,43-i*31);
                float r=16-i*.9f;
                Round(ink,a,b,r+2);
                Round(warm,a,b,r-1);
                Round(skin,a+V(1,3),b+V(0,3),r-4);
                Round(lit,a+V(1,6),b+V(-4,7),3);
                Stroke(ox,a+V(9,4),a+V(11,-4),1.5f);
            }
            var tip=H(39+5*lift,-6+7*lift);
            var joint=H(73,-44);
            var baseJoint=H(99,-89);
            void Thumb(Color32 c,float radius)
            {
                Round(c,tip,joint,radius);
                Round(c,joint,baseJoint,radius+3);
                Round(c,baseJoint,H(115,-113),radius+8);
            }
            Thumb(ink,21);Thumb(warm,17);
            Round(skin,tip+V(2,1),joint+V(2,1),15);
            Round(skin,joint+V(2,2),baseJoint+V(4,4),17);
            Round(skin,baseJoint+V(3,4),H(115,-117),21);
            Round(lit,tip+V(6,7),joint+V(6,7),5);
            Round(ox,tip+V(-4,4),tip+V(4,-5),9);
            Round(new Color32(253,205,158,255),tip+V(-4,4),tip+V(4,-5),7.5f);
            Stroke(ox,joint+V(-8,-5),joint+V(3,5),1.6f);
            Stroke(ox,joint+V(-6,-9),joint+V(0,-4),1.2f);
            Stroke(ox,H(120,-82),H(131,-67),1.6f);

            Quad(ink,H(39,-115),H(165,-94),V(211,-229),V(69,-229));
            Quad(blue,H(45,-119),H(161,-100),V(205,-229),V(74,-229));
            Quad(edge,H(55,-126),H(85,-135),V(116,-229),V(86,-229));
            Quad(ink,H(40,-116),H(166,-94),H(180,-141),H(48,-163));
            Quad(ox,H(45,-120),H(163,-99),H(174,-137),H(52,-158));
            for(int i=0;i<2;i++) Stroke(gold,H(48+i*6,-123-31*i),H(163+9*i,-103-31*i),4);
            Dot(ink,H(141,-122),12);Dot(gold,H(141,-122),9);Dot(foil,H(138,-119),4);
        }
    }
}
