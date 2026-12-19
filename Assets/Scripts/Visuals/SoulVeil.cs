using UnityEngine;
using ArcaneArchive.Soulbinder;

namespace ArcaneArchive.Visuals
{
    // Keep the original materials and bones intact across a cancelled cinematic or retry.
    internal sealed class SoulVeil
    {
        readonly SkinnedMeshRenderer skin;
        readonly Material[] originals, ashes;
        readonly float low, high;

        internal SoulVeil(Transform actor)
        {
            skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();
            var shader=Resources.Load<Shader>("WorldMerge/SoulVeil");
            if(!skin || !shader || !shader.isSupported)return;
            low=skin.bounds.min.y-.4f;
            high=skin.bounds.max.y+.35f;
            originals=skin.sharedMaterials;
            ashes=new Material[originals.Length];
            for(int i=0;i<ashes.Length;i++)
            {
                var source=originals[i];
                var mat=ashes[i]=new Material(shader);
                if(source && source.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",source.GetColor("_BaseColor"));
                if(source && source.HasProperty("_BaseMap"))mat.SetTexture("_BaseMap",source.GetTexture("_BaseMap"));
            }
            skin.sharedMaterials=ashes;
        }

        internal void Sample(float fraction)
        {
            if(ashes==null)return;
            float height=Mathf.Lerp(high,low,fraction);
            foreach(var mat in ashes)mat.SetFloat("_Burn",height);
        }

        internal void Release()
        {
            if(ashes==null)return;
            if(skin)skin.sharedMaterials=originals;
            foreach(var mat in ashes)Object.Destroy(mat);
        }
    }
}
