using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.Build.Reporting;
using ArcaneArchive.Core;
using TMPro;
namespace ArcaneArchive.Visuals.Editor
{
    public static class FullGameIntegratedBuilder
    {
        const string Docs="Docs/ReleaseIntegration";
        public static void Prepare()
        {
            Directory.CreateDirectory(Docs);Directory.CreateDirectory("Docs/ThreeBoss");
            FullGame109Builder.Prepare();
            var campaign=AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/Art/ThreeBoss/Campaign.asset");
            var knight=campaign.chapters[2].knight;
            if(campaign.chapters[0].externalScene!="SoulbinderComplete")throw new Exception("Latest first chapter lost");
            if(!knight.extendedCombat || knight.thrustTravel!=24 || knight.Get(KnightMove.SealBolts).reach!=44)throw new Exception("Knight upgrade missing");
            if(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(knight.arena))!="0672c91eb03b946f18d3ff3d42d16239")throw new Exception("R94 arena was replaced");
            var pipes=new List<UniversalRenderPipelineAsset>();BuildTarget.StandaloneWindows64.TryGetRenderPipelineAssets(pipes);
            if(!pipes.Contains(knight.arena.GetComponent<KnightSanctuaryLighting>().pipeline))throw new Exception("Knight pipeline would be stripped from Windows build");
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/ThreeBoss/ThreeBossChinese.asset");
            string chars=string.Concat(knight.moves.Select(m=>m.title+m.hint))+knight.openingDialogue+knight.openingReply+knight.phaseDialogue+knight.phaseReply;
            font.TryAddCharacters(new string(chars.Where(c=>!char.IsControl(c)).Distinct().ToArray()),out string missing);
            if(!string.IsNullOrWhiteSpace(missing))throw new Exception("Missing knight UI glyphs: "+missing);
            EditorUtility.SetDirty(font);AssetDatabase.SaveAssets();
            File.WriteAllText(Docs+"/Preflight.txt","PASS latest Soulbinder scene and five-minion release retained.\nPASS R94 arena, 24m thrust, 44m spears and extended skills retained.\nPASS runtime knight pipeline included in Windows feature analysis.\nPASS knight HUD glyphs present.\n");
        }
        public static void Verify(){try{Prepare();ThreeBossCampaignAcceptance.Run();}catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}}
        public static void BuildWindows()
        {
            try
            {
                if(!File.ReadAllText("Docs/Release109/Acceptance.txt").TrimEnd().EndsWith("Failure: none"))throw new Exception("Integrated campaign must pass first");
                Prepare();
                PlayerSettings.productName="IM MONSTER - Legacy";PlayerSettings.bundleVersion="1.0.10";
                PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=800;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
                string output="Builds/IMMonster/IMMonster.exe";Directory.CreateDirectory(Path.GetDirectoryName(output));
                var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{FullGame109Builder.MainScene,FullGame109Builder.SoulScene},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4HC});
                File.WriteAllText(Docs+"/WindowsBuild.txt",$"Result: {r.summary.result}\nErrors: {r.summary.totalErrors}\nWarnings: {r.summary.totalWarnings}\nBytes: {r.summary.totalSize}\nOutput: {Path.GetFullPath(output)}\n"+string.Join("\n",r.steps.SelectMany(s=>s.messages).Where(m=>m.type==LogType.Warning||m.type==LogType.Error).Select(m=>m.content)));
                EditorApplication.Exit(r.summary.result==BuildResult.Succeeded?0:1);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
    }
}
