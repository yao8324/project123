using UnityEngine;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        // The imported table, stack and lamp are a single authored arrangement.
        // Keep the steam emitter tied to the top of the porcelain, not the collider.
        static readonly Vector3 Saucer = new(2.555f,.599f,-3.515f);

        static void DressReadingCorner(Craft b)
        {
            var table = new Vector3(2.32f,0,-3.48f);
            Turn(b,table,Bronze,(.023f,.259f),(.031f,.259f),(.037f,.249f),(.037f,.232f));
            Turn(b,table,Morocco,(.035f,.073f),(.045f,.073f),(.067f,.042f),(.108f,.022f));
            Turn(b,table,Bronze,(.091f,.031f),(.101f,.031f),(.11f,.019f));
            Turn(b,table,Bronze,(.488f,.019f),(.514f,.036f),(.546f,.079f),(.552f,.079f));
            Turn(b,table,Bronze,(.558f,.377f),(.57f,.378f),(.575f,.376f));
            Turn(b,table,Foil,(.595f,.377f),(.599f,.373f),(.599f,.366f));

            var lamp = new Vector3(4.15f,0,-2.68f);
            Turn(b,lamp,Walnut,(.035f,.225f),(.044f,.218f),(.044f,.058f));
            Turn(b,lamp,Bronze,(.044f,.076f),(.059f,.076f),(.082f,.037f),(.142f,.019f));
            Turn(b,lamp,Foil,(.074f,.05f),(.08f,.05f),(.084f,.038f));
            Turn(b,lamp,Walnut,(1.54f,.019f),(1.57f,.023f),(1.72f,.023f),(1.74f,.019f));
            Turn(b,lamp,Foil,(1.71f,.025f),(1.72f,.025f));
            Turn(b,lamp+Vector3.left*.48f,Bronze,(1.877f,.024f),(1.906f,.044f),(1.936f,.096f));

            // Jackets wrap the three plain page blocks already in the FBX.
            // No titles, colliders or registration slots on these decorative books.
            for (int i=0; i<3; i++)
            {
                var c = new Vector3(2.28f,.617f+i*.035f,-3.46f);
                var q = Quaternion.AngleAxis(-12*i,Vector3.up);
                var cover = i switch { 0 => Morocco, 1 => new Color(.39f,.058f,.042f), _ => new Color(.83f,.685f,.454f) };
                var ink = i==2 ? Morocco : Foil;
                void Box(float x,float y,float z,float w,float h,float d,Color tint)
                    => b.Beam(c+q*new Vector3(x,y,z),new Vector3(w,h,d),tint,q);
                // Split shared colour interfaces between volumes to prevent z-fighting.
                Box(0,.016f,0,.278f,.003f,.198f,cover);
                Box(0,-.0155f,0,.278f,.0036f,.198f,cover);
                Box(0,0,.096f,.276f,.031f,.007f,cover);
                foreach (float x in new[] {-.111f,-.102f,.102f,.111f})
                    Box(x,0,.0997f,.003f,.028f,.001f,ink);
                Box(0,0,.1f,.062f,.003f,.001f,ink);
                for (int k=-2; k<=2; k++)
                    Box(-.1353f,k*.0055f,0,.0008f,.001f,.183f,new Color(.56f,.403f,.236f));
                if (i!=2) continue;
                foreach (int side in new[]{-1,1})
                {
                    Box(0,.0179f,side*.087f,.253f,.0005f,.0016f,ink);
                    Box(side*.126f,.0179f,0,.0016f,.0005f,.174f,ink);
                    Box(side*.085f,.0179f,0,.05f,.0005f,.0016f,Bronze);
                }
                // Repeat the clock motif from the hall on the upper volume.
                for (int j=0; j<40; j++)
                {
                    var frame = q*Quaternion.AngleAxis(j*9,Vector3.up);
                    b.Beam(c+frame*new Vector3(0,.0179f,.047f),new Vector3(.0076f,.0006f,.0019f),ink,frame);
                    if (j%5==0) b.Beam(c+frame*new Vector3(0,.0179f,.037f),new Vector3(.0025f,.0006f,.009f),Bronze,frame);
                }
                Box(.015f,.0179f,0,.034f,.0006f,.003f,ink);
                Box(0,.0179f,.011f,.003f,.0006f,.024f,ink);
                Box(-.078f,0,-.112f,.013f,.002f,.038f,new Color(.44f,.043f,.027f));
            }
        }
    }
}
