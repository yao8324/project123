using UnityEngine;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        // Unit dimensions keep the existing box collider, projection and variable file thickness.
        // Red selects cloth (0), paper (1) or tooling (2). Green modulates the edge shading.
        private Mesh BoundVolume()
        {
            const string key = "Archive hardback";
            if (crafted.TryGetValue(key, out var mesh)) return mesh;
            var b = new Craft();
            var cloth = new Color(0, 1, 0);
            var gold = new Color(2, 1, 0);
            b.Beam(Vector3.zero, new Vector3(.946f, .955f, .811f), new Color(1, 1, 0));
            foreach (int side in new[] { -1, 1 })
            {
                // Two bevels around each board leave a thin lip beyond the text block.
                float z = .451f * side;
                b.Beam(new Vector3(0, 0, z), new Vector3(.983f, .989f, .098f), cloth);
                Vector3 Corner(int corner, float x, float y) => corner switch
                    {
                        0 => new Vector3(x, -y, z), 1 => new Vector3(x, y, z),
                        2 => new Vector3(-x, y, z), _ => new Vector3(-x, -y, z)
                    };
                for (int edge = 0; edge < 4; edge++)
                {
                    int next = (edge + 1) % 4;
                    var a = Corner(edge,.4915f,.4945f);
                    var c = Corner(next,.4915f,.4945f);
                    var v1 = Corner(edge,.5f,.5f);
                    var v2 = Corner(next,.5f,.5f);
                    var thin = Vector3.forward * .019f;
                    var wide = Vector3.forward * .049f;
                    b.Panel(a-wide, c-wide, v2-thin, v1-thin, new Color(0, 1.19f, 0));
                    b.Panel(v1-thin, v2-thin, v2+thin, v1+thin, cloth);
                    b.Panel(v1+thin, v2+thin, c+wide, a+wide, new Color(0, .84f, 0));
                }
            }
            // The spine curves across the page block. The bands follow the same profile.
            Vector3 Spine(int step, float y, float relief)
            {
                float angle = step * Mathf.PI / 10;
                return new Vector3(-.46f - (.055f + relief)*Mathf.Sin(angle), y, -.497f*Mathf.Cos(angle));
            }
            for (int i = 0; i < 10; i++)
            {
                void Strip(float y, float halfHeight, float relief, Color tint)
                    => b.Panel(Spine(i,y-halfHeight,relief), Spine(i+1,y-halfHeight,relief),
                        Spine(i+1,y+halfHeight,relief), Spine(i,y+halfHeight,relief), tint);
                Strip(0, .494f, 0, cloth);
                foreach (float y in new[] { -.413f, -.365f, .365f, .413f })
                {
                    Strip(y, .012f, .005f, new Color(0, .62f, 0));
                    Strip(y, .0035f, .007f, gold);
                }
                // Inset title panel, fillets and a small foil diamond wrap around the curve.
                if (i >= 2 && i < 8)
                {
                    Strip(.092f,.163f,.004f,new Color(0,.72f,0));
                    Strip(.092f,.144f,.006f,new Color(0,1.14f,0));
                    Strip(.235f,.0035f,.008f,gold);
                    Strip(-.05f,.0035f,.008f,gold);
                    if (i >= 3 && i < 7)
                    {
                        float a = (2-Mathf.Abs(i-5))*.022f;
                        float c = (2-Mathf.Abs(i-4))*.022f;
                        b.Panel(Spine(i,.092f-a,.009f),Spine(i+1,.092f-c,.009f),
                            Spine(i+1,.092f+c,.009f),Spine(i,.092f+a,.009f),gold);
                    }
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    var a = Spine(i,.494f*end,0);
                    var c = Spine(i+1,.494f*end,0);
                    var inset = new Vector3(-.452f,.494f*end,0);
                    b.Triangle(inset,end>0?a:c,end>0?c:a,new Color(0,.81f,0));
                    Strip(end*.478f,.006f,.003f,gold);
                }
            }
            mesh = b.Build(key);
            crafted.Add(key, mesh);
            return mesh;
        }

        // The stand belongs to the gallery, never to the volume that flies in or leaves the shelf.
        private void PlaceBookStand(Vector3 center, bool featured)
        {
            var stand = Detail(additions, featured ? "Atrium book rest" : "Gallery book rest", 17, !featured, b =>
            {
                Color oak = new Color(.173f,.077f,.041f);
                Color inset = new Color(.025f,.081f,.082f);
                Color brass = new Color(.71f,.413f,.146f);
                Color edge = new Color(.965f,.674f,.286f);
                Color shade = new Color(.053f,.028f,.02f);
                void Rail(float y, float width, float h, float depth, Color color)
                    => b.Beam(new Vector3(0,y,.003f), new Vector3(width,h,depth), color);
                float w = featured ? .504f : .414f;
                Rail(-.378f,w,.009f,.196f,shade);
                Rail(-.371f,w-.006f,.006f,.19f,brass);
                Rail(-.352f,w-.018f,.033f,.182f,oak);
                Rail(-.334f,w-.009f,.005f,.189f,edge);
                Rail(-.328f,w-.021f,.008f,.18f,inset);
                b.Beam(new Vector3(0,-.352f,-.089f),new Vector3(w-.045f,.022f,.005f),inset);
                foreach (int s in new[] { -1, 1 })
                {
                    b.Beam(new Vector3(s*(w*.25f-.004f),-.352f,-.092f),new Vector3(w*.5f-.044f,.002f,.002f),brass);
                    float x = s*.124f;
                    b.Beam(new Vector3(x,-.31f,.001f),new Vector3(.028f,.028f,.177f),brass);
                    b.Beam(new Vector3(x,-.296f,0),new Vector3(.031f,.004f,.168f),shade);
                    b.Beam(new Vector3(x,-.296f,-.085f),new Vector3(.021f,.05f,.015f),brass);
                    b.Beam(new Vector3(x,-.273f,-.085f),new Vector3(.025f,.007f,.017f),edge);
                    b.Beam(new Vector3(x,-.298f,-.093f),new Vector3(.01f,.01f,.003f),inset,45);
                    b.Beam(new Vector3(x,-.298f,-.095f),new Vector3(.005f,.005f,.002f),edge,45);
                }
                b.Beam(new Vector3(0,-.352f,-.094f),new Vector3(.013f,.013f,.003f),edge,45);
                if (!featured) return;
                // Recessed panel with the same little compass diamonds as the cover.
                b.Beam(new Vector3(0,0,.101f),new Vector3(.635f,.675f,.027f),oak);
                b.Beam(new Vector3(0,0,.086f),new Vector3(.604f,.645f,.007f),inset);
                foreach (int s in new[] { -1, 1 })
                {
                    b.Beam(new Vector3(s*.297f,0,.081f),new Vector3(.004f,.634f,.004f),brass);
                    b.Beam(new Vector3(0,s*.315f,.081f),new Vector3(.598f,.004f,.004f),brass);
                    float x = s*.249f;
                    b.Beam(new Vector3(x,0,.08f),new Vector3(.029f,.029f,.005f),brass,45);
                    b.Beam(new Vector3(x,0,.076f),new Vector3(.019f,.019f,.005f),inset,45);
                    b.Beam(new Vector3(x,0,.072f),new Vector3(.009f,.009f,.005f),edge,45);
                    foreach (int y in new[] { -1, 1 })
                    {
                        b.Beam(new Vector3(x,y*.154f,.08f),new Vector3(.003f,.245f,.004f),brass);
                        b.Beam(new Vector3(x,y*.276f,.08f),new Vector3(.012f,.012f,.005f),edge,45);
                    }
                }
            });
            stand.position = center;
        }
    }
}
