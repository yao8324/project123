using UnityEngine;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        // Reuse the existing mirrored glove mesh. Its seams and thumb receive
        // identical bend weights so no skin or stitching slides under the paper.
        Material handCloth;
        readonly MeshRenderer[] gripParts = new MeshRenderer[4];
        readonly MaterialPropertyBlock[] fingerPose = new MaterialPropertyBlock[4];
        static readonly int GripId = Shader.PropertyToID("_Grip");

        void BindGlove(Transform hand, int side)
        {
            int first = side * 2;
            gripParts[first] = gripParts[first+1] = null;
            var glove = hand.Find("Glove");
            if (!glove || Mathf.Abs(glove.localScale.x - 100) > .01f) return;
            if (!handCloth)
            {
                var shader = Resources.Load<Shader>(ArchiveResources+"ReaderGlove");
                if (!shader || !shader.isSupported) return;
                handCloth = new Material(shader);
            }
            for (int j=first; j<first+2; j++)
            {
                var part = j==first ? glove : hand.Find("Stitch");
                if (!part || !part.TryGetComponent(out MeshRenderer renderer)) continue;
                var props = fingerPose[j] ??= new MaterialPropertyBlock();
                props.SetColor("_Tone",renderer.sharedMaterial.GetColor("_BaseColor"));
                gripParts[j] = renderer;
                renderer.sharedMaterial = handCloth;
            }
            Flex(side,0,0);
        }

        void Flex(int side, float lift, float width, float turn=0)
        {
            for (int j=side*2; j<side*2+2; j++)
            {
                if (!gripParts[j]) continue;
                fingerPose[j].SetVector(GripId,new Vector4(lift,width,turn,0));
                gripParts[j].SetPropertyBlock(fingerPose[j]);
            }
        }

        // All dimensions are metres in the book's hinge frame. Pivot about the
        // facing sheet rather than the board centres so closed leaves don't intersect.
        static readonly Vector3 Hinge = Vector3.back * .015f;
        void SetCover(float angle)
        {
            var rotation = Quaternion.Euler(0, angle, 0);
            movingCover.SetLocalPositionAndRotation(roomPaper ? Hinge - rotation * Hinge : Vector3.zero, rotation);
        }

        void BindReadingRig(Transform root, int index)
        {
            movingCover = root.Find("Moving cover");
            turningLeaf = root.Find("Turning leaf");
            leftHand = root.Find("Left hand");
            rightHand = root.Find("Right hand");
            if (bookSpace && ArcaneArchive.Core.TrackedView.HideReadingHands)
            {
                leftHand.gameObject.SetActive(false);
                rightHand.gameObject.SetActive(false);
            }
            BindGlove(leftHand, 0);
            BindGlove(rightHand, 1);
            if (!roomPaper) return;
            int dye = Mathf.Max(0, index) % 4;
            FitBoard(root, 1, dye);
            FitBoard(movingCover, -1, dye);

            var spine = root.Find("Flexible spine");
            // The cloth joint flexes with the boards. Its rounded shoulders cover
            // the hinge at both ends of the swing, including the view from above.
            if (spine)
            {
                const string key = "Rounded book joint";
                if (!crafted.TryGetValue(key, out var mesh))
                {
                    var b = new Craft();
                    Vector3 Ring(int i, float y, float radius)
                    {
                        float a = i * 2 * Mathf.PI / 20;
                        return new Vector3(Mathf.Cos(a)*radius, y, Mathf.Sin(a)*radius);
                    }
                    for (int i=0; i<20; i++)
                    {
                        void Band(float y, float h, float radius, Color color)
                            => b.Panel(Ring(i,y-h,radius), Ring(i,y+h,radius),
                                Ring(i+1,y+h,radius), Ring(i+1,y-h,radius), color);
                        Band(0, .161f, .009f, Morocco * (.56f + .32f*Mathf.Sin(i*.31416f)));
                        foreach (float y in new[] {-.138f, -.128f, .128f, .138f})
                            Band(y, .001f, .0094f, Bronze);
                    }
                    mesh = crafted[key] = b.Build(key);
                }
                MountPart(spine, mesh, new Vector3(0, 0, -.006f));
            }
        }

        void MountPart(Transform part, Mesh mesh, Vector3 offset)
        {
            part.localScale = Vector3.one;
            part.SetLocalPositionAndRotation(offset, Quaternion.identity);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = roomPaper;
        }

        void FitBoard(Transform root, int side, int dye)
        {
            var board = root.Find("Leather board");
            if (!board) return;
            foreach (Transform child in root)
            {
                if (child.name is "Gathered leaves" or "Endpaper" or "Printed line" or "Leaf line"
                    or "Gold cover inset" or "Leather cover inset" or "Cover stamp")
                    child.gameObject.SetActive(false);
            }
            string key = $"Handbound board {side} {dye}";
            if (!crafted.TryGetValue(key, out var mesh))
            {
                mesh = BuildBoard(key, side, ((Color)BindingDye(dye)).linear);
                crafted.Add(key, mesh);
            }
            MountPart(board, mesh, Vector3.zero);
        }

        // One draw per half, including the rounded corners, cut edges, book cloth
        // and endpaper. The central writing area stays flat under the type.
        static Mesh BuildBoard(string key, int side, Color cloth)
        {
            var b = new Craft();
            const float cx = .104f;
            var paper = new Color(.986f,.883f,.684f);
            var cut = new Color(.70f,.562f,.354f);
            Vector3 Corner(int i, float w, float h, float r, float z)
            {
                int quadrant = (i / 5) % 4;
                float a = (quadrant + .25f*(i%5)) * Mathf.PI*.5f;
                float x = quadrant is 0 or 3 ? w-r : r-w;
                float y = quadrant < 2 ? h-r : r-h;
                return new Vector3(side*cx+x+r*Mathf.Cos(a), y+r*Mathf.Sin(a), z);
            }
            void Rim(float w, float h, float r, float z, float inset, float depth, Color tint)
            {
                for (int i=0; i<20; i++)
                {
                    Vector3 Edge(int k, float d) => Corner(k,w-inset*d,h-inset*d,r-inset*d,z+depth*d);
                    b.Panel(Edge(i,0),Edge(i+1,0),Edge(i+1,1),Edge(i,1),tint);
                }
            }
            void Face(float w,float h,float r,float z,Color color,bool back)
            {
                var c = new Vector3(side*cx,0,z);
                for (int i=0; i<20; i++)
                {
                    var a = Corner(i,w,h,r,z);
                    var d = Corner(i+1,w,h,r,z);
                    b.Triangle(c,back ? a : d,back ? d : a,color);
                }
            }
            Face(.101f,.161f,.005f,.001f,cloth,false);
            Rim(.101f,.161f,.005f,.001f,-.002f,.002f,cloth*1.6f);
            Rim(.103f,.163f,.007f,.003f,0,.006f,cloth*.83f);
            Rim(.103f,.163f,.007f,.009f,.002f,.002f,cloth*1.26f);
            Face(.101f,.161f,.005f,.011f,cloth,true);
            // The front board carries the original printed jacket. A double
            // blind rule and a small brass lozenge finish the back.
            if (side > 0)
            {
                Rim(.094f,.154f,.006f,.0114f,.001f,0,Bronze);
                Rim(.091f,.151f,.005f,.0114f,.0006f,0,cloth*1.6f);
                b.Beam(new Vector3(cx,0,.0116f), new Vector3(.023f,.023f,.001f),Foil,45);
                b.Beam(new Vector3(cx,0,.0122f), new Vector3(.017f,.017f,.001f),cloth,45);
            }
            Rim(.098f,.153f,.004f,.0004f,-.001f,0, Foil*.78f);
            Rim(.096f,.151f,.003f,.0003f,-.001f,0, cloth*1.7f);
            const float page = -.0145f;
            for (int i=0; i<12; i++)
            {
                float z = page + i*.0013f;
                float lip = i%3==0 ? .00045f : 0;
                Rim(.094f+lip,.1485f+lip,.002f,z,0,.00131f,cut*(i%3==0 ? .8f : 1.08f));
            }
            var corner = new Vector3(side*.114f, 0, page);
            Vector3 x = Vector3.right*.084f, y = Vector3.up*.1485f;
            b.Panel(corner-x-y,corner-x+y,corner+x+y,corner+x-y,paper);
            if (side<0)
            {
                // A short cloth marker under the head of the book.
                var ribbon = new Color(.48f,.092f,.043f);
                var tip = new Vector3(-.042f, .174f, -.004f);
                var stem = Vector3.down*.029f;
                var edge = Vector3.right*.006f;
                b.Panel(tip-edge,tip+edge,tip+edge+stem,tip-edge+stem,ribbon,true);
                b.Panel(tip-edge,tip+edge,tip+edge+Vector3.up*.002f,tip-edge+Vector3.up*.002f,Foil,true);
            }
            // The gathered pages rise from the sewn fold. Shade across the
            // fold in vertex colours, so the shading stays put as the book moves.
            Vector3 Fold(float t, float y) => new Vector3(side*(.001f+.029f*t), y, page+.008f*Mathf.Pow(1-t,3));
            Color Shade(float t) => Color.Lerp(cut*.54f,paper,1-Mathf.Pow(1-t,3));
            for (int i=0; i<8; i++)
            {
                float u=i/8f, v=(i+1)/8f;
                if (side<0) (u,v)=(v,u);
                b.Gradient(Fold(u,-.1485f), Fold(u,.1485f), Fold(v,.1485f), Fold(v,-.1485f), Shade(u), Shade(v));
            }
            return b.Build(key);
        }
    }
}
