using UnityEngine;

namespace ArcaneArchive.Visuals
{
    /// <summary>Three readable silhouettes and the specific childhood object on each shard's reverse.</summary>
    internal static class MemoryArtifactGeometry
    {
        public static Mesh Body(int index)
        {
            var mesh = new WorldMergeMeshBuilder();
            Color bright = new Color(.85f, .9f, .9f);
            Color dark = new Color(.42f, .5f, .64f);
            if (index == 0)
            {
                mesh.Beam(new Vector3(0, 0, 0), new Vector3(.76f, .85f, .11f), dark, -8);
                mesh.Beam(new Vector3(-.39f, 0, 0), new Vector3(.095f, .95f, .18f), bright, -8);
                mesh.Beam(new Vector3(.39f, 0, 0), new Vector3(.095f, .95f, .18f), bright, -8);
                mesh.Beam(new Vector3(0, .46f, 0), new Vector3(.85f, .09f, .18f), bright, -8);
                mesh.Beam(new Vector3(0, -.46f, 0), new Vector3(.85f, .09f, .18f), bright, -8);
                mesh.Beam(new Vector3(0, 0, -.07f), new Vector3(.05f, .8f, .07f), bright, -8);
            }
            else if (index == 1)
            {
                mesh.Crystal(new Vector3(-.3f, -.1f, 0), .13f, .40f, bright, dark, 6, 14);
                mesh.Crystal(new Vector3(0, .15f, 0), .17f, .56f, bright, dark, 6, 16);
                mesh.Crystal(new Vector3(.3f, -.05f, 0), .14f, .42f, bright, dark, 6, 19);
                mesh.Beam(new Vector3(0, -.36f, 0), new Vector3(.66f, .065f, .1f), bright);
            }
            else
            {
                mesh.Beam(new Vector3(-.28f, -.04f, 0), new Vector3(.55f, .12f, .25f), bright, 27);
                mesh.Beam(new Vector3(.28f, -.04f, 0), new Vector3(.55f, .12f, .25f), bright, -27);
                mesh.Beam(new Vector3(0, .16f, 0), new Vector3(.22f, .08f, .3f), dark);
                mesh.Beam(new Vector3(0, -.28f, 0), new Vector3(.8f, .07f, .16f), bright);
            }
            return mesh.Build("Memory artifact " + index);
        }

        public static Mesh Reverse(int index)
        {
            var mesh = new WorldMergeMeshBuilder();
            if (index == 0)
            {
                Color sleeve = new Color(.28f, .43f, .54f);
                Color palm = new Color(.89f, .69f, .47f);
                mesh.Beam(new Vector3(-.18f, -.22f, .14f), new Vector3(.30f, .36f, .07f), sleeve, -20);
                mesh.Beam(new Vector3(-.21f, -.29f, .19f), new Vector3(.09f, .11f, .02f), new Color(.72f, .52f, .32f), -20);
                mesh.Beam(new Vector3(.05f, -.04f, .16f), new Vector3(.23f, .27f, .06f), palm, -22);
                for (int finger = 0; finger < 4; finger++)
                    mesh.Beam(new Vector3(-.025f + finger * .068f, .15f, .16f), new Vector3(.05f, .22f - finger * .014f, .055f), palm, -12);
            }
            else if (index == 1)
            {
                mesh.Crystal(new Vector3(.16f, -.04f, .24f), .11f, .35f, new Color(.9f, .97f, 1), new Color(.2f, .56f, .93f), 6, 25);
                mesh.Ring(new Vector3(.16f, -.04f, .34f), .19f, .02f, 0, 360, new Color(.43f, .75f, .94f), 40);
            }
            else
            {
                Color copper = new Color(.95f, .68f, .28f);
                mesh.Ring(new Vector3(0, .24f, .19f), .14f, .24f, 16, 360, copper, 40);
                mesh.Ring(new Vector3(0, .24f, .195f), .078f, .018f, 18, 360, new Color(.5f, .33f, .14f), 36);
                mesh.Beam(new Vector3(0, .14f, .19f), new Vector3(.22f, .025f, .015f), new Color(.94f, .83f, .64f));
            }
            return mesh.Build("Memory reverse detail " + index);
        }
        public static Mesh CopperLantern(bool lit)
        {
            var mesh = new WorldMergeMeshBuilder();
            Color brass = new Color(.61f, .39f, .20f);
            Color glass = lit ? new Color(1f, .77f, .39f) : new Color(.18f, .2f, .21f);
            Color darkBrass=new Color(.34f,.24f,.13f);
            Color edge=new Color(.83f,.60f,.29f);
            mesh.Beam(new Vector3(0,.035f,0), new Vector3(.35f,.07f,.35f), darkBrass);
            mesh.Beam(new Vector3(0,.082f,0), new Vector3(.32f,.035f,.32f), edge);
            mesh.Beam(new Vector3(0,.115f,0), new Vector3(.27f,.045f,.27f), brass);
            mesh.Beam(new Vector3(0,.27f,0), new Vector3(.23f,.32f,.23f), glass);
            foreach (float x in new[] { -.14f, .14f })
                foreach (float z in new[] { -.14f, .14f })
                    mesh.Beam(new Vector3(x,.27f,z), new Vector3(.035f,.38f,.035f), brass);
            foreach(float side in new[]{-1f,1f})
            {
                mesh.Beam(new Vector3(side*.13f,.31f,0),new Vector3(.012f,.26f,.018f),edge);
                mesh.Beam(new Vector3(0,.31f,side*.13f),new Vector3(.018f,.26f,.012f),edge);
                mesh.Beam(new Vector3(side*.13f,.20f,0),new Vector3(.019f,.020f,.23f),darkBrass);
                mesh.Beam(new Vector3(0,.20f,side*.13f),new Vector3(.23f,.020f,.019f),darkBrass);
            }
            mesh.Beam(new Vector3(0,.48f,0), new Vector3(.32f,.04f,.32f), darkBrass);
            mesh.Beam(new Vector3(0,.51f,0), new Vector3(.28f,.035f,.28f), edge);
            mesh.Beam(new Vector3(0,.545f,0), new Vector3(.17f,.04f,.17f), brass);
            mesh.Ring(new Vector3(0,.63f,0), .10f,.025f,0,360,brass,24);
            return mesh.Build(lit ? "Lit copper lantern" : "Unlit copper lantern");
        }
    }
}
