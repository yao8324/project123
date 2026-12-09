using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using ArcaneArchive.Core;

namespace ArcaneArchive.Visuals.Editor
{
    public static class KnightArmorRefinementBuild
    {
        static string Argument(string name,string fallback)
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,name);
            return i>=0&&i+1<args.Length?args[i+1]:fallback;
        }
        public static void Run()
        {
            try
            {
                KnightAnatomyCombatBuild.Build();
                string root=KnightAnatomyCombatBuild.Root;
                KnightDistanceLodBuild.BuildAt(root,root,KnightAnatomyCombatBuild.Docs,
                    root+"/"+Argument("-knight-distance-fbx","Paladin_R81_LOD1.fbx"),KnightAnatomyCombatBuild.Scene);
                ApplyIvoryMaterial(root);
                var arena=AssetDatabase.LoadAssetAtPath<GameObject>(root+"/KnightAnatomyArena.prefab");
                string sourceArena=Argument("-knight-source-arena",SanctuaryR3CombatBuilder.Root+"/KnightR3Arena.prefab");
                var baseline=AssetDatabase.LoadAssetAtPath<GameObject>(sourceArena);
                int colliders=arena.GetComponentsInChildren<Collider>(true).Length;
                if(colliders!=baseline.GetComponentsInChildren<Collider>(true).Length)
                    throw new Exception("Arena collider count changed during actor replacement");
                var actor=arena.GetComponent<BossArena>().boss.GetComponent<SanctuaryR3CombatVisuals>().actor;
                var group=actor.GetComponent<LODGroup>();
                if(!group||group.lodCount!=2||actor.GetComponentsInChildren<LODGroup>(true).Length!=1)
                    throw new Exception("Expected one two-level knight LOD group");
                File.WriteAllText(KnightAnatomyCombatBuild.Docs+"/EnvironmentPreservation.txt",
                    "Source arena="+sourceArena+"\nCollider count="+colliders+"\nActor rebuilt with new matched near/distance meshes\n");
                if(Array.IndexOf(Environment.GetCommandLineArgs(),"-knight-require-uv")>=0)CheckUVs(actor);
                KnightAnatomyCombatCheck.Run();
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
        }
        static void CheckUVs(Animator actor)
        {
            var report=new System.Text.StringBuilder("Imported near and distance primary texture coordinates\n");
            foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh=skin.sharedMesh;var uv=mesh.uv;
                if(uv.Length!=mesh.vertexCount)throw new Exception("Missing UV vertices: "+skin.name);
                Vector2 lo=new Vector2(float.PositiveInfinity,float.PositiveInfinity),hi=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
                foreach(var v in uv)
                {
                    if(float.IsNaN(v.x)||float.IsNaN(v.y)||float.IsInfinity(v.x)||float.IsInfinity(v.y))throw new Exception("Nonfinite UV: "+skin.name);
                    lo=Vector2.Min(lo,v);hi=Vector2.Max(hi,v);
                }
                if(hi.x-lo.x<.00001f||hi.y-lo.y<.00001f)throw new Exception("Collapsed UV extent: "+skin.name);
                report.AppendLine(skin.name+" vertices="+mesh.vertexCount+" UV="+uv.Length+" min="+lo+" max="+hi);
            }
            File.WriteAllText(KnightAnatomyCombatBuild.Docs+"/ImportedUVCheck.txt",report.ToString());
        }
        static void ApplyIvoryMaterial(string root)
        {
            const string name="R3_Armor_IvoryEnamel";
            bool dielectric=Array.IndexOf(Environment.GetCommandLineArgs(),"-knight-dielectric-enamel")>=0;
            string path=root+(dielectric?"/R83_IvoryEnamel.mat":"/R81_IvoryEnamel.mat");
            var source=AssetDatabase.LoadAssetAtPath<Material>(SanctuaryR3CombatBuilder.Root+"/Materials/"+name+".mat");
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(source);AssetDatabase.CreateAsset(material,path);}
            material.SetColor("_BaseColor",new Color(.88f,.86f,.79f,1));
            material.SetColor("_Color",new Color(.88f,.86f,.79f,1));
            material.SetFloat("_Metallic",dielectric?0:.45f);material.SetFloat("_Smoothness",dielectric?.60f:.58f);
            EditorUtility.SetDirty(material);
            var contents=PrefabUtility.LoadPrefabContents(root+"/KnightAnatomyArena.prefab");
            try
            {
                var actor=contents.GetComponent<BossArena>().boss.GetComponent<SanctuaryR3CombatVisuals>().actor;
                foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var materials=skin.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)if(materials[i]==source)materials[i]=material;
                    skin.sharedMaterials=materials;
                }
                PrefabUtility.SaveAsPrefabAsset(contents,root+"/KnightAnatomyArena.prefab");
                AssetDatabase.SaveAssets();
            }
            finally{PrefabUtility.UnloadPrefabContents(contents);}
        }
    }
}
