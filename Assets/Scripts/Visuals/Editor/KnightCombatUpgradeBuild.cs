using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using UnityEngine;
using ArcaneArchive.Core;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
    public static class KnightCombatUpgradeBuild
    {
        public const string Root="Assets/Art/Bosses/Knight/CombatUpgrade20261109";
        public const string Scene="Assets/Scenes/BossTests/Knight_CombatUpgrade_Review.unity";
        public const string Docs="Docs/KnightCombatUpgrade20261109";
        public static void Run()
        {
            try
            {
                Directory.CreateDirectory(Root);Directory.CreateDirectory(Docs);AssetDatabase.Refresh();
                var baseline=AssetDatabase.LoadAssetAtPath<KnightDefinition>(SanctuaryR3CombatBuilder.Config);
                var candidate=Object.Instantiate(baseline);candidate.name="Knight_R94_CombatUpgrade";
                candidate.extendedCombat=true;candidate.walkSpeed=3.2f;candidate.chaseSpeed=5.2f;candidate.thrustTravel=24;candidate.thrustSpeed=22;
                candidate.projectileSpeed=24;candidate.barrageSpeed=18;candidate.barrageHomingDuration=.6f;candidate.barrageCommitDistance=3;
                candidate.barrageHomingSpeed=60;candidate.barrageHomingBudget=25;candidate.pursuitLeapTravel=22;candidate.pursuitLeapHeight=5;candidate.leapFlightDuration=1;candidate.blinkTravel=12;candidate.thunderRange=38;
                Set(candidate,KnightMove.SealThrust,.65f,.25f,1.18f,.9f,26.8f,1.6f,new[]{1.1f});
                var spear=candidate.Get(KnightMove.SealBolts);spear.title="审判光矛";spear.hint="三枚光矛依次发射 · 横移或正面吞印";
                Set(candidate,KnightMove.SealBolts,1,.2f,.85f,1,44,0,new[]{.1f,.38f,.66f});
                Set(candidate,KnightMove.LeapCleave,.8f,.4f,1.15f,1.2f,3.5f,0,new[]{1f});
                Set(candidate,KnightMove.BlinkChase,1,.35f,.65f,1,4.5f,0,new[]{0f});
                Set(candidate,KnightMove.BlinkBarrage,1.1f,.3f,.55f,1.3f,38,0,new[]{.12f});candidate.Get(KnightMove.BlinkBarrage).arc=60;
                Set(candidate,KnightMove.Heavenfall,.9f,.35f,1.55f,1.5f,2.8f,0,new[]{.1f,.75f,1.4f});
                string path=Root+"/KnightCombat.asset";var saved=AssetDatabase.LoadAssetAtPath<KnightDefinition>(path);
                if(saved){EditorUtility.CopySerialized(candidate,saved);Object.DestroyImmediate(candidate);}else{saved=candidate;AssetDatabase.CreateAsset(saved,path);}
                var scene=EditorSceneManager.OpenScene("Assets/Scenes/BossTests/Knight_Anatomy_R94_Review.unity");
                Object.FindFirstObjectByType<KnightTrialLauncher>().definition=saved;EditorSceneManager.SaveScene(scene,Scene);AssetDatabase.SaveAssets();
                File.WriteAllText(Docs+"/CandidateBuild.txt","R94 arena/model retained. Candidate combat config created; production not yet promoted.\nScene="+Scene+"\n");
                KnightAnatomyCombatCheck.Run();
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
        }
        static void Set(KnightDefinition config,KnightMove move,float warning,float commit,float duration,float recovery,float reach,float width,float[] impacts)
        {var m=config.Get(move);m.warning=warning;m.lockTime=commit;m.duration=duration;m.recovery=recovery;m.reach=reach;m.width=width;m.impacts=impacts;}
        public static void BuildMacReview()
        {
            var config=AssetDatabase.LoadAssetAtPath<KnightDefinition>(SanctuaryR3CombatBuilder.Config);
            var pipeline=config.arena.GetComponent<KnightSanctuaryLighting>().pipeline;
            var included=new List<UniversalRenderPipelineAsset>();
            BuildTarget.StandaloneOSX.TryGetRenderPipelineAssets(included);
            if(!included.Contains(pipeline))throw new Exception("Knight runtime pipeline is missing from build feature analysis; SSAO would be stripped");
            File.WriteAllText(Docs+"/BuildPipelineCheck.txt","PASS runtime knight pipeline included in native build feature analysis: "+AssetDatabase.GetAssetPath(pipeline)+"\n");
            ThreeBossBuilder.BuildMacReview();
        }
        public static void PromoteAndCheck()
        {
            try
            {
                foreach(string folder in new[]{"Near","Distance"})if(!File.ReadAllText(Docs+"/"+folder+"/RuntimeCheck.txt").TrimEnd().EndsWith("Failure: none"))throw new Exception("Missing passing "+folder+" acceptance");
                var source=AssetDatabase.LoadAssetAtPath<KnightDefinition>(Root+"/KnightCombat.asset");var target=AssetDatabase.LoadAssetAtPath<KnightDefinition>(SanctuaryR3CombatBuilder.Config);
                if(source.arena!=target.arena)throw new Exception("Combat upgrade must keep R94 arena");
                EditorUtility.CopySerialized(source,target);EditorUtility.SetDirty(target);AssetDatabase.SaveAssets();
                File.WriteAllText(Docs+"/Promotion.txt","Promoted combat parameters and effects on existing R94 production arena.\n");ThreeBossCampaignAcceptance.Run();
            }
            catch(Exception ex){Debug.LogException(ex);EditorApplication.Exit(1);}
        }
    }
}
