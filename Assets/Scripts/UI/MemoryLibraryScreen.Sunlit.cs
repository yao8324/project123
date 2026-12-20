using UnityEngine;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private Material daylight;
        private Texture2D hallSun, gallerySun;
        private void PrepareDaylight()
        {
            var shader = Resources.Load<Shader>(ArchiveResources + "Sunlit");
            var sky = Resources.Load<Texture2D>(ArchiveResources + "Daylight");
            hallSun = Resources.Load<Texture2D>(ArchiveResources + "WhiteArchiveSun");
            gallerySun = Resources.Load<Texture2D>(ArchiveResources + "GallerySun");
            if (!shader || !shader.isSupported || !sky || !hallSun || !gallerySun) return;
            daylight = new Material(shader);
            daylight.SetFloat("_Drift",ArcaneArchive.Core.WorldMergeSettings.ReducedMotion?0:1);
            daylight.SetTexture("_Daylight", sky);
            daylight.SetTexture("_Atlas",Resources.Load<Texture2D>(ArchiveResources+"Illuminated"));
        }

        private void FinishSection(GameObject section)
        {
            bool wing = section.transform.Find("NextDock");
            foreach (var part in section.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!daylight) { part.sharedMaterial = roomPaper; continue; }
                var finish = part.name switch
                {
                    "Atrium" => 1, "Binders" => 2, "Stiles" => 3,
                    "West" or "East" or "EndCap" => 4,
                    "Balustrade" or "Staircase" => 5, "Display bays" => 6,
                    "Reading lamp" => 7, "Reading chair" => 8, "Document fins" => 9,
                    "Treads" => 10, "Page layers" => 11, "Directory" => 12,
                    "Wayfinding" or "Print" => 13, "Cove lighting" => 15,
                    "Floor joints" or "Skylight fins" => 0, _ => 14
                };
                if (finish == 0) { part.enabled = false; continue; }
                ApplyFinish(part, finish, section.transform.position.z, wing);
            }
            if (daylight) DressSection(section.transform, wing);
        }

        private void ApplyFinish(MeshRenderer r, int finish, float z, bool wing)
        {
            r.sharedMaterial = daylight;
            var props = new MaterialPropertyBlock();
            props.SetFloat("_Part",finish);
            props.SetFloat("_Wing",wing ? 1 : 0);
            props.SetFloat("_Origin",z);
            props.SetTexture("_Sun", wing ? gallerySun : hallSun);
            r.SetPropertyBlock(props);
        }

        // Geometry is shared across repeated gallery modules. Decorations never carry colliders.
        private readonly System.Collections.Generic.Dictionary<string, Mesh> crafted = new();
        private void ReleaseFinishes()
        {
            foreach (var mesh in crafted.Values) if (mesh) Destroy(mesh);
            crafted.Clear();
            if (daylight) Destroy(daylight);
            if (handCloth) Destroy(handCloth);
        }

        private sealed class Craft
        {
            private readonly System.Collections.Generic.List<Vector3> vertices = new();
            private readonly System.Collections.Generic.List<Color> colors = new();
            private readonly System.Collections.Generic.List<int> triangles = new();
            public void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, bool both = false)
            {
                int i = vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                for (int j=0;j<4;++j) colors.Add(color);
                triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
                triangles.Add(i); triangles.Add(i+2); triangles.Add(i+3);
                if (both) Panel(d,c,b,a,color);
            }
            public void Gradient(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color start,Color end)
            {
                Panel(a,b,c,d,start);
                colors[^2]=colors[^1]=end;
            }
            public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color tint)
            {
                int i=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                colors.Add(tint); colors.Add(tint); colors.Add(tint);
                triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
            }
            public void Picture(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float x,float y,float w,float h)
            {
                Panel(a,b,c,d,Color.white);
                Color UV(float i,float j)=>new Color((x+2+(w-4)*i)/2048,1-(y+2+(h-4)*j)/2048,0);
                int k=colors.Count-4;
                colors[k]=UV(0,1);colors[k+1]=UV(0,0);colors[k+2]=UV(1,0);colors[k+3]=UV(1,1);
            }
            public void Beam(Vector3 pos,Vector3 span,Color tint,float roll = 0)
                => Beam(pos,span,tint,Quaternion.Euler(0,0,roll));
            public void Beam(Vector3 pos,Vector3 span,Color tint,Quaternion q)
            {
                Vector3 x=q*Vector3.right*(span.x*.5f),y=q*Vector3.up*(span.y*.5f),z=q*Vector3.forward*(span.z*.5f);
                void Face(Vector3 center, Vector3 u, Vector3 v)
                    => Panel(center-u-v,center+u-v,center+u+v,center-u+v,tint);
                Face(pos+x,y,z); Face(pos-x,z,y);
                Face(pos+y,z,x); Face(pos-y,x,z);
                Face(pos+z,x,y); Face(pos-z,y,x);
            }
            public Mesh Build(string label)
            {
                var mesh = new Mesh { name = label };
                mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();mesh.RecalculateBounds();
                return mesh;
            }
        }
        private Transform Detail(Transform parent,string label,int finish,bool wing,System.Action<Craft> draw)
        {
            if(!crafted.TryGetValue(label,out var mesh))
            {
                var geometry=new Craft();draw(geometry);
                mesh=geometry.Build(label);
                crafted.Add(label,mesh);
            }
            var go = new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            ApplyFinish(go.GetComponent<MeshRenderer>(),finish,parent.position.z,wing);
            return go.transform;
        }
        private Transform skyBook, sparks;
        private static readonly Color Foil = new Color(1f,.68f,.245f);
        private static readonly Color Morocco = new Color(.015f,.123f,.152f);
        private void DressSection(Transform section, bool wing)
        {
            float length=wing?6:19.5f, center=wing?-3:.3f;
            Detail(section,wing?"Gallery roof":"Atrium roof",16,wing,b=>{
                Color ivory=new Color(.96f,.886f,.77f);
                for(int j=-3;j<=3;j++)
                    b.Beam(new Vector3(1.65f*j,7.02f,center),new Vector3(.084f,.105f,length),ivory);
                for(int j=wing?-3:-4;j<=(wing?0:5);j++)
                    b.Beam(new Vector3(0,7.04f,1.95f*j),new Vector3(13.43f,.09f,.085f),ivory);
            });
            Foliage(section,wing);
            Joinery(section,wing);
            if (wing) return;
            Detail(section,"Oak cornices",19,false,b=>{
                b.Beam(new Vector3(-4.14f,2.174f,-2.689f),new Vector3(3.44f,.085f,.65f),Color.white);
                b.Beam(new Vector3(-4.14f,.079f,-2.675f),new Vector3(3.38f,.14f,.62f),Color.white);
                b.Beam(new Vector3(-1.69f,.846f,-.83f),new Vector3(1.54f,.05f,.94f),Color.white);
                b.Beam(new Vector3(-1.69f,.06f,-.83f),new Vector3(1.49f,.115f,.88f),Color.white);
            });
            Detail(section,"Gilt edges",18,false,b=>{
                foreach(float x in new[]{-5.784f,-2.498f})
                    b.Beam(new Vector3(x,1.105f,-2.964f),new Vector3(.016f,2.08f,.011f),Color.white);
                for(int i=-1;i<=1;i++)
                    b.Beam(new Vector3(-4.14f+i*1.055f,.716f,-2.949f),new Vector3(.255f,.023f,.04f),Color.white);
                for(int i=-3;i<=3;i++)
                    b.Beam(new Vector3(1.65f*i,6.967f,center),new Vector3(.019f,.009f,length),Color.white);
            });
            skyBook=Detail(section,"Book of light",17,false,DrawBook);
            skyBook.localScale=Vector3.one*1.16f;
            sparks=Detail(section,"Sun motes",17,false,b=>{
                var random = new System.Random(143);
                for(int j=0;j<65;j++)
                {
                    float angle=(float)random.NextDouble()*6.2832f;
                    float h=(float)random.NextDouble()*2.9f;
                    float radius=.25f+(float)random.NextDouble()*.71f;
                    var mid=new Vector3(radius*Mathf.Cos(angle),h+.34f,radius*Mathf.Sin(angle));
                    float size=.006f+.014f*(float)random.NextDouble();
                    Color dust=new Color(1.46f,.86f,.29f);
                    b.Beam(mid,Vector3.one*size,dust,45);
                    if(j%6==0){
                        b.Beam(mid,new Vector3(.009f,.105f,.009f),dust);
                        b.Beam(mid,new Vector3(.06f,.008f,.009f),dust);
                    }
                }
            });
            FloatBook();
        }

        private void FloatBook()
        {
            if(!skyBook)return;
            float t=reducedMotion?0:Time.time;
            skyBook.localPosition=new Vector3(.68f,3.78f+.065f*Mathf.Sin(t*1.26f),.6f);
            sparks.localPosition=skyBook.localPosition;
            sparks.localRotation=Quaternion.Euler(0,12*t,0);
            skyBook.localRotation=Quaternion.Euler(-19f+2*Mathf.Sin(t),-22f+8*Mathf.Sin(.64f*t),-5);
        }

        private static void DrawBook(Craft b) => DrawBook(b,true);

        private static void DrawBook(Craft b, bool floating)
        {
            int leaves = floating ? 12 : 5;
            int strips = floating ? 18 : 9;
            for(int s=-1;s<=1;s+=2)
            {
                float roll=s*19;
                Vector3 Axis(float x,float y,float z)=>Quaternion.Euler(0,0,roll)*new Vector3(x*s,y,z);
                b.Beam(Axis(.51f,0,0),new Vector3(1.04f,.083f,1.34f),Morocco,roll);
                b.Beam(Axis(.51f,.046f,0),new Vector3(1.03f,.014f,1.32f),Foil,roll);
                b.Beam(Axis(.51f,-.043f,0),new Vector3(.926f,.01f,1.224f),Foil,roll);
                b.Beam(Axis(.51f,-.05f,0),new Vector3(.90f,.01f,1.2f),Morocco,roll);
                for(int leaf=0;leaf<leaves;leaf++)
                {
                    float t=leaf/(leaves-1f);
                    Vector3 Page(float x,float z)=>Axis(x*(.985f-.20f*t*t*t),.064f+t*.08f+
                        .158f*t*Mathf.Sin(x*2.93f)+.294f*t*t*t*x,z*.615f);
                    if(leaf==leaves-1 && floating) Leaves(b,s,Page);
                    else if (leaf==leaves-1)
                    {
                        for(int i=-4;i<=4;i++)
                        {
                            float z=i*.172f;
                            var up=Vector3.up*.009f;
                            b.Panel(Page(.13f,z)+up,Page(.75f,z)+up,Page(.75f,z+.024f)+up,Page(.13f,z+.024f)+up,Bronze,true);
                        }
                    }
                    Color paper=Color.Lerp(new Color(.64f,.313f,.078f),new Color(1.2f,1.034f,.77f),t);
                    for(int j=0;j<strips;j++)
                    {
                        float x=(float)j/strips,y=(float)(j+1)/strips;
                        b.Panel(Page(x,-1),Page(y,-1),Page(y,1),Page(x,1),paper,true);
                        if(leaf<6)
                        {
                            var v=Vector3.down*.012f;
                            b.Panel(Page(x,-1),Page(y,-1),Page(y,-1)+v,Page(x,-1)+v,paper*.85f,true);
                        }
                    }
                }
            }
            b.Beam(Vector3.zero,new Vector3(.092f,.1f,1.36f),Morocco);
            b.Beam(new Vector3(.014f,-.145f,-.69f),new Vector3(.08f,.36f,.024f),Foil,11);
            if (!floating) return;
            for(int i=0;i<6;i++)
            {
                float a=i*1.68f;
                Vector3 Sheet(float f,float h)=>new Vector3(.16f+.5f*Mathf.Sin(a+f),.82f+i*.355f+.42f*f+.075f*Mathf.Sin(f*5)+h*.09f,.45f*Mathf.Cos(a+f)+h*.21f);
                for(int j=0;j<12;j++){
                    float x=j/12f,y=(j+1)/12f;
                    b.Panel(Sheet(x,-1),Sheet(x,1),Sheet(y,1),Sheet(y,-1),new Color(1.23f,1.05f,.69f),true);
                }
            }
        }
        private static void Fig(Craft b)
        {
            var clay=new Color(.87f,.776f,.64f);
            Vector3 Ring(float angle,float y,float radius)=>new Vector3(radius*Mathf.Cos(angle),y,radius*Mathf.Sin(angle));
            void Vessel(float lo,float bottom,float hi,float top,Color color)
            {
                for(int i=0;i<28;i++){
                    float a=i*Mathf.PI/14,c=(i+1)*Mathf.PI/14;
                    b.Panel(Ring(a,lo,bottom),Ring(a,hi,top),Ring(c,hi,top),Ring(c,lo,bottom),color,true);
                }
            }
            Vessel(0,.172f,.034f,.18f,Foil);
            Vessel(.034f,.18f,.389f,.232f,clay);
            Vessel(.389f,.232f,.405f,.232f,Foil);
            Vessel(.405f,.232f,.417f,.215f,clay);
            Vessel(.417f,.215f,.395f,0,new Color(.08f,.04f,.02f));
            for(int i=0;i<29;i++)
            {
                float a=i*2.39996f,h=.69f+.91f*i/29;
                var axis=Ring(a,0,1);
                var tangent=Vector3.Cross(axis,Vector3.up);
                var root=axis*.048f+Vector3.up*.38f;
                var tip=Vector3.up*h+axis*(.25f+.073f*Mathf.Sin(i*19)-.007f*i);
                var edge=tangent*.006f;
                b.Panel(root-edge,root+edge,tip+edge,tip-edge,new Color(.09f,.18f,.054f),true);
                Color green=Color.Lerp(new Color(.018f,.086f,.047f),new Color(.205f,.45f,.157f),.47f+.46f*Mathf.Cos(a));
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 Leaf(float t,float q)
                    {
                        float bell=Mathf.Sin(t*Mathf.PI);
                        return tip+axis*(t*.355f)+Vector3.up*(.22f*bell+t*(h-1.23f)*.58f-.037f*bell*q)
                            +tangent*(side*.095f*q*bell);
                    }
                    for(int j=0;j<8;j++)
                    {
                        float u=j/8f,v=(j+1)/8f;
                        b.Panel(Leaf(u,0),Leaf(v,0),Leaf(v,1),Leaf(u,1),green*(1+side*.16f),true);
                    }
                }
            }
        }
        private void Foliage(Transform section,bool wing)
        {
            void Put(float x,float y,float z,float scale)
            {
                var pot=Detail(section,"Ficus",16,wing,Fig);
                pot.localPosition=new Vector3(x,y,z);pot.localScale=Vector3.one*scale;
            }
            if(wing)
            {
                Put(-5.8f,.455f,-4.94f,.79f);Put(5.8f,.455f,-4.94f,.79f);
            }
            else
            {
                Put(-1.105f,.914f,-.94f,.21f);
                Put(-5.44f,2.217f,-2.65f,.53f);
                Put(-2.88f,2.217f,-2.65f,.38f);
                Put(4.33f,.0f,-3.91f,.92f);
                Put(-2.37f,3.21f,6.07f,1.1f);
                Put(2.94f,3.21f,6.07f,1.12f);
            }
        }

        private void Emboss(Transform parent,int variant)
        {
            Detail(parent,"Binding "+variant,20,false,b=>
                Print(b,new Vector3(0,0,-.001f),.371f,.568f,512*variant,0,512,768));
        }
        // The texture atlas uses top-left coordinates in pixels.
        private static void Print(Craft b,Vector3 center,float w,float h,float x,float y,float tw,float th)
        {
            var u=Vector3.right*(w/2);var v=Vector3.up*(h/2);
            b.Picture(center-u-v,center-u+v,center+u+v,center+u-v,x,y,tw,th);
        }

        private static void Turn(Craft b,Vector3 center,Color color,params (float y,float radius)[] profile)
        {
            for(int j=0;j<32;j++){
                Vector3 At(int side,int row)
                {
                    float a=(side+j)*Mathf.PI/16;
                    var (y,r)=profile[row];
                    return center+new Vector3(r*Mathf.Cos(a),y,r*Mathf.Sin(a));
                }
                for(int i=1;i<profile.Length;i++)
                    b.Panel(At(0,i-1),At(0,i),At(1,i),At(1,i-1),color);
            }
        }
        private static void Ring(Craft b,Vector3 center,float radius,float width,Color tint)
        {
            for(int j=0;j<80;j++){
                Vector3 At(int i,float r){
                    float a=(i+j)*Mathf.PI/40;
                    return center+new Vector3(Mathf.Sin(a)*r,Mathf.Cos(a)*r,0);
                }
                b.Panel(At(0,radius-width),At(0,radius),At(1,radius),At(1,radius-width),tint,true);
            }
        }
        private static readonly Color Bronze=new Color(.61f,.323f,.107f);
        private static readonly Color Walnut=new Color(.22f,.081f,.034f);
        private static readonly Color Moss=new Color(.054f,.238f,.14f);

        private void MatchHeldCover()
        {
            if(!daylight||!shelfBookInHand)return;
            var source=shelfBookInHand.transform.Find("Document cover");
            if(!source)return;
            var copy=Instantiate(source,movingCover,false);
            foreach(var binding in copy.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Taking the book can interrupt its arrival on the same frame.
                binding.forceRenderingOff=false;
                if(binding.name.StartsWith("Binding "))ApplyFinish(binding,20,0,false);
            }
            copy.localScale=new Vector3(.547f,.565f,.56f);
            copy.localPosition=new Vector3(-.104f,0,.0118f);
            copy.localRotation=Quaternion.Euler(0,180,0);
            foreach(var child in copy.GetComponentsInChildren<Transform>(true))child.gameObject.layer=movingCover.GetChild(0).gameObject.layer;
        }

        private static void Ivy(Craft b,Vector3 anchor,int count)
        {
            for(int j=0;j<count;j++){
                float h=.24f+.67f*Mathf.Abs(Mathf.Cos(8.47f*j));
                Vector3 Path(float u)=>anchor+new Vector3(.15f*j+.048f*Mathf.Sin(u*5+j),-.96f*u*h,-.038f-.08f*Mathf.Sin(u*2.9f));
                int steps=(int)(12*h)+2;
                for(int k=0;k<steps;k++){
                    float u=(float)k/steps;
                    var a=Path(u);var tip=Path((float)(k+1)/steps);
                    var r=Vector3.right*.004f;
                    b.Panel(a-r,a+r,tip+r,tip-r,Moss,true);
                    float sign=k%2==0?1:-1;
                    var dir=new Vector3(sign*.097f,-.091f,-.023f)*(1-.45f*u);
                    var side=new Vector3(.054f,.06f*sign,.021f)*(1-.45f*u);
                    var col=Color.Lerp(Moss,new Color(.32f,.59f,.19f),Mathf.Abs(Mathf.Sin(23*j+17*k)));
                    var fold=a+dir*.49f-Vector3.forward*.04f;
                    b.Panel(a,a+side+dir*.25f,a+dir,fold,col,true);
                    b.Panel(a,fold,a+dir,a-side+dir*.25f,col*.65f,true);
                }
            }
        }

        private static void Leaves(Craft b,int s,System.Func<float,float,Vector3> page)
        {
            var ink=new Color(.46f,.205f,.058f);
            void Rule(float x,float z,float x2,float z2, float r)
            {
                var a=page(x,z)+Vector3.up*.006f;
                var c=page(x2,z2)+Vector3.up*.006f;
                Vector3 d=Vector3.Cross(c-a,Vector3.up).normalized*r;
                b.Panel(a-d,a+d,c+d,c-d,ink,true);
            }
            for(int j=1;j<=16;j++){
                float x=j/18f;
                
                if(j==1||j==16)Rule(x,-.89f,x,.89f,.005f);
                if(j<16)foreach(int side in new[]{-1,1})Rule(x,.89f*side,x+1/18f,.89f*side,.005f);
            }
            if(s<0){
                for(int row=0;row<16;row++){
                    if(row%6==5)continue;
                    for(int j=2;j<(row%6==4?10:15);j++){
                        float z=-.735f+.096f*row;
                        Rule(j/18f,z,(j+.93f)/18f,z,.007f);
                    }
                }
            }else{
                foreach(float radius in new[]{.14f,.23f,.29f,.32f}){
                    for(int j=0;j<64;j++){
                        float a=j*Mathf.PI/32,c=(j+1)*Mathf.PI/32;
                        Rule(.48f+radius*Mathf.Cos(a),radius*Mathf.Sin(a)*1.45f,
                            .48f+radius*Mathf.Cos(c),radius*Mathf.Sin(c)*1.45f,.004f);
                        if(j%4==0)Rule(.48f+.24f*Mathf.Cos(a),.345f*Mathf.Sin(a),.48f+.28f*Mathf.Cos(a),.406f*Mathf.Sin(a),.005f);
                    }
                }
            }
        }

        private void Joinery(Transform root,bool wing)
        {
            Detail(root,wing?"Gallery pendants":"Atrium pendants",22,wing,b=>{
                void Lamp(float x,float y,float z,float r)
                {
                    Vector3 c=new Vector3(x,y,z);
                    Turn(b,c,Bronze,(r*.88f,.016f),(7.05f-y,.016f));
                    Turn(b,c,Bronze,(.83f*r,.57f*r),(.98f*r,.46f*r),(1.1f*r,.21f*r),(1.34f*r,.21f*r),(1.36f*r,0));
                    Turn(b,c,Bronze,(-1.22f*r,0),(-1.01f*r,.29f*r),(-.91f*r,.29f*r));
                    Turn(b,c,new Color(2f,1.4f,.65f),(-r,0),(-.95f*r,.34f*r),(-.65f*r,.81f*r),(-.23f*r,r),(.36f*r,r),(.75f*r,.8f*r),(.94f*r,.44f*r));
                    Turn(b,c,Bronze,(-.15f*r,1.015f*r),(-.06f*r,1.015f*r));
                }
                if(wing){
                    Lamp(-4.95f,3.36f,-3.86f,.204f); Lamp(4.95f,3.36f,-3.86f,.204f);
                    Lamp(-4.42f,3.91f,-3.93f,.146f); Lamp(4.42f,3.91f,-3.93f,.146f);
                }else{
                    for(int side=-1;side<=1;side+=2){
                        Lamp(1.74f*side,4.44f,-1.93f,.184f);
                        Lamp(2.16f*side,5.12f,-1.61f,.147f);
                        Lamp(1.42f*side,5.61f,-2.55f,.12f);
                        Lamp(4.07f*side,5.66f,6.84f,.22f);
                    }
                }
            });
            Detail(root,wing?"Gallery vines":"Cascading ivy",16,wing,b=>{
                if(wing){
                    Ivy(b,new Vector3(-5.3f,5.85f,-.32f),6);
                }else{
                    Ivy(b,new Vector3(-5.92f,5.55f,-2.53f),4);
                    Ivy(b,new Vector3(-3.16f,5.55f,-2.53f),6);
                    Ivy(b,new Vector3(4.73f,3.29f,.52f),6);
                    Ivy(b,new Vector3(3.02f,2.17f,.48f),5);
                    Ivy(b,new Vector3(4.09f,2.17f,.48f),4);
                }
            });
            if(wing)return;
            Detail(root,"Woven risers",10,false,b=>{
                for(int j=0;j<18;j++){
                    float y=.179f+j*.17778f;
                    b.Beam(new Vector3(.82f,y-.079f,-.169f+.32f*j),new Vector3(1.55f,.165f,.035f),Color.white);
                }
            });
            Detail(root,"Library crest",20,false,b=>Print(b,new Vector3(-4.13f,3.93f,-2.407f),2.29f,2.29f,0,768,1024,1024));
            Detail(root,"Observatory dial",21,false,b=>Print(b,new Vector3(3.46f,4.46f,.919f),2.02f,2.02f,1024,768,1024,1024));
            Detail(root,"Cabinet mouldings",16,false,b=>{
                void Frame(float x,float y,float z,float width,float height,float r,float depth,Color finish){
                    foreach(int s in new[]{-1,1}){
                        b.Beam(new Vector3(x+s*(width-r)/2,y,z),new Vector3(r,height,depth),finish);
                        b.Beam(new Vector3(x,y+s*(height-r)/2,z),new Vector3(width-2*r,r,depth),finish);
                    }
                }
                var panel=new Vector3(-4.13f,3.93f,-2.362f);
                b.Beam(panel,new Vector3(2.45f,2.45f,.085f),Walnut);
                Frame(-4.13f,3.93f,-2.406f,2.41f,2.41f,.038f,.052f,Bronze);
                Frame(-4.13f,3.93f,-2.42f,2.32f,2.32f,.019f,.038f,Foil);
                Ring(b,new Vector3(3.46f,4.46f,.91f),1.056f,.062f,Bronze);
                Ring(b,new Vector3(3.46f,4.46f,.9f),1.082f,.019f,Foil);
                for(int s=-1;s<=1;s+=2){
                    float x=-4.14f+s*1.066f;
                    Frame(x,.486f,-2.967f,.985f,.585f,.023f,.021f,Walnut);
                    Frame(x,.486f,-2.982f,.94f,.536f,.009f,.008f,Bronze);
                    b.Beam(new Vector3(x,.624f,-3.013f),new Vector3(.247f,.024f,.036f),Foil);
                    for(int j=-1;j<=1;j+=2)b.Beam(new Vector3(x+j*.105f,.624f,-2.988f),new Vector3(.03f,.03f,.066f),Bronze);
                }
                foreach(float y in new[]{.142f,.9f,1.727f,2.138f,2.206f})
                    b.Beam(new Vector3(-4.14f,y,-2.983f),new Vector3(3.374f,.014f,.065f),Bronze);
                for(int i=0;i<17;i++){
                    float z=.153f+i*.32f,y=.188f+i*.17778f;
                    b.Beam(new Vector3(.82f,y-.008f,z-.335f),new Vector3(1.575f,.012f,.017f),Bronze);
                }
                for(int s=-1;s<=1;s+=2){
                    float x=.82f+s*1.395f;
                    Turn(b,new Vector3(x,0,-.16f),Bronze,(0,.113f),(.122f,.113f),(.19f,.074f),(.24f,.064f),(1.11f,.064f),(1.15f,.101f),(1.22f,.092f),(1.25f,0));
                    Turn(b,new Vector3(x,1.25f,-.16f),Foil,(0,.04f),(.048f,.08f),(.092f,.063f),(.12f,0));
                }
                b.Beam(new Vector3(-1.69f,.43f,-1.28f),new Vector3(1.39f,.694f,.062f),Morocco);
                Frame(-1.69f,.43f,-1.318f,1.32f,.627f,.018f,.022f,Bronze);
                Frame(-1.69f,.43f,-1.32f,1.26f,.567f,.008f,.009f,Foil);
                Ring(b,new Vector3(-1.69f,.43f,-1.325f),.185f,.009f,Foil);
                b.Beam(new Vector3(-1.69f,.43f,-1.326f),new Vector3(.126f,.126f,.012f),Bronze,45);
            });
            Detail(root,"Walnut surrounds",19,false,b=>{
                foreach(int side in new[]{-1,1}){
                    for(int j=0;j<5;j++)
                        b.Beam(new Vector3(-4.13f+side*(1.275f+j*.09f),3.84f,-2.361f),new Vector3(.047f,3.2f,.058f),Walnut);
                }
                for(int j=0;j<19;j++)
                    b.Beam(new Vector3(2.491f+j*.108f,4.426f,.998f),new Vector3(.064f,4.32f,.05f),Walnut);
            });
            Detail(root,"Library tea",16,false,b=>{
                DressReadingCorner(b);
                var p=Saucer;
                Turn(b,p,Bronze,(0,.096f),(.014f,.111f),(.026f,.111f),(.017f,.05f),(.017f,0));
                Turn(b,p,new Color(.98f,.9f,.72f),(.017f,.043f),(.03f,.044f),(.051f,.067f),(.134f,.078f),(.141f,.074f),(.127f,.065f));
                Turn(b,p,Foil,(.127f,.078f),(.137f,.079f));
                Turn(b,p,new Color(.17f,.056f,.015f),(.128f,.066f),(.128f,0));
                Ring(b,p+new Vector3(.079f,.086f,0),.04f,.013f,Bronze);
                // Small brass protectors wrap around the registration counter's four corners.
                var counter = new Vector3(-1.693f,.913f,-.83f);
                for (int x=-1; x<=1; x+=2)
                for (int z=-1; z<=1; z+=2)
                {
                    var tip = counter + new Vector3(x*.82f,0,z*.465f);
                    b.Beam(tip+new Vector3(-x*.055f,-.026f,z*.001f),new Vector3(.112f,.057f,.007f),Bronze);
                    b.Beam(tip+new Vector3(x*.001f,-.026f,-z*.055f),new Vector3(.007f,.057f,.112f),Bronze);
                    b.Beam(tip+new Vector3(-x*.057f,.001f,-z*.011f),new Vector3(.12f,.005f,.028f),Bronze);
                    b.Beam(tip+new Vector3(-x*.011f,.001f,-z*.071f),new Vector3(.028f,.005f,.092f),Bronze);
                    foreach(float inset in new[]{.024f,.088f})
                        b.Beam(tip+new Vector3(-x*inset,-.026f,z*.006f),Vector3.one*.009f,Foil,45);
                }
                var desk=new Vector3(-1.69f,.931f,-1.146f);
                b.Beam(desk,new Vector3(.668f,.025f,.179f),Walnut);
                for(int row=0;row<4;row++)for(int i=0;i<14;i++)
                {
                    if(row==0&&i>3&&i<10)continue;
                    b.Beam(desk+new Vector3((i-6.5f)*.046f,.018f,(row-1.5f)*.04f),new Vector3(.04f,.017f,.033f),new Color(.86f,.745f,.53f));
                }
                b.Beam(desk+new Vector3(0,.018f,-.06f),new Vector3(.264f,.017f,.033f),Bronze);
            });
        }
    }
}
