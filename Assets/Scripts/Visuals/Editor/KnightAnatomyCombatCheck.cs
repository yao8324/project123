using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using ArcaneArchive.Core;
using ArcaneArchive.Player;
using ArcaneArchive.UI;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
    [InitializeOnLoad] public static partial class KnightAnatomyCombatCheck
    {
        const string Key="KnightAnatomyCombatCheck";const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
        static BossEncounter e;static IEnumerator run;static BossTestInputScope input;static double deadline;
        static readonly List<string> checks=new List<string>(),errors=new List<string>();
        static KnightAnatomyCombatCheck(){EditorApplication.playModeStateChanged+=Changed;}
        public static void Run(){Directory.CreateDirectory(KnightAnatomyCombatBuild.Docs);SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(KnightAnatomyCombatBuild.Scene);EditorApplication.isPlaying=true;}
        static void Changed(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool(Key,false))return;checks.Clear();errors.Clear();run=null;e=null;deadline=EditorApplication.timeSinceStartup+240;Application.logMessageReceived+=Log;EditorApplication.update+=Tick;}
        static void Log(string text,string stack,LogType type){if((type==LogType.Error||type==LogType.Exception||type==LogType.Assert)&&!stack.Contains("UnityEditor.Search"))errors.Add(text);}
        static void Tick(){try{if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Anatomy combat check timed out");if(run==null){e=Object.FindFirstObjectByType<BossEncounter>();if(!e||!e.IsActive)return;run=Review();}if(!run.MoveNext())Finish(null);}catch(Exception ex){Finish(ex.GetBaseException().ToString());}}
        static void Set(string name,object value){typeof(BossEncounter).GetField(name,Flags).SetValue(e,value);}
        static object Call(string name,params object[] args){return typeof(BossEncounter).GetMethod(name,Flags).Invoke(e,args);}
        static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks.Add(message);}
        static void Step(float dt){Set("combatTime",e.BattleTime+dt);Call("TickKnight",dt);Call("TickShots",dt);Call("PresentBoss",dt);Physics.SyncTransforms();}
        static void Reset(){Call("ClearAttacks");e.Arena.boss.localPosition=Vector3.zero;e.Arena.boss.localRotation=Quaternion.identity;e.transform.position=e.Arena.transform.TransformPoint(new Vector3(0,.08f,20));Call("SetState",BossEncounter.State.Observe);Physics.SyncTransforms();}
        static IEnumerator Review()
        {
            input=new BossTestInputScope();e.enabled=false;e.GetComponent<FirstPersonController>().enabled=false;e.GetComponent<KnightTrialLauncher>().enabled=false;e.GetComponent<RecoveryMenu>().Resume();Set("focusLost",false);
            typeof(PlayerCombat).GetField("<Health>k__BackingField",Flags).SetValue(e.Combat,100000f);
            if(Environment.GetCommandLineArgs().Contains("-knight-upgrade-check"))
            {
                var config=(KnightDefinition)typeof(BossEncounter).GetField("knightDefinition",Flags).GetValue(e);
                Check(config.IsMoveEnabled(KnightMove.SealBolts),"Long range gold spears enabled in actual encounter");
                Check(config.thrustTravel>=24,"Large arena pursuit travel at least 24 m");
                Check(config.Get(KnightMove.SealBolts).reach>=44,"Gold spear range at least 44 m");
            }
            var visual=e.Arena.boss.GetComponent<SanctuaryR3CombatVisuals>();Check(visual.actor.name=="Paladin_Anatomy_R38","Actual encounter instantiated anatomical knight");
            Check(visual.actor.GetComponentsInChildren<SkinnedMeshRenderer>().Any(s=>s.name.StartsWith("R28_Continuous")),"Continuous anatomical body is present in the running actor");
            Check(e.KnightNarrative.Contains("封印门"),"Existing evacuation opening narrative is retained");e.GetComponent<BossCombatHUD>().Refresh();
            Check(e.GetComponentsInChildren<TMPro.TMP_Text>().Any(t=>t.gameObject.activeInHierarchy&&t.text==e.KnightNarrative),"Opening narrative reaches visible HUD");
            var bones=visual.actor.GetComponentsInChildren<Transform>();var root=bones.First(b=>b.name=="Root");var pelvis=bones.First(b=>b.name=="Pelvis");
            Check(visual.clips.Length==3&&visual.clips.All(c=>c&&c.length>.5f),"All three imported in-place clips assigned");
            var args=Environment.GetCommandLineArgs();int forceIndex=Array.IndexOf(args,"-knight-force-lod");
            if(forceIndex>=0){int level=int.Parse(args[forceIndex+1]);var lod=visual.actor.GetComponent<LODGroup>();Check(lod&&level>=0&&level<lod.lodCount,"Requested LOD exists");lod.ForceLOD(level);checks.Add("Forced review LOD="+level);}

            Reset();Step(.01f);Capture("Idle");
            if(args.Contains("-knight-portrait-views")){
                var origin=e.Arena.boss.position;
                CaptureEnvironment("Knight_Front",e.Arena.transform.InverseTransformPoint(origin+new Vector3(0,1.4f,4.8f)),e.Arena.transform.InverseTransformPoint(origin+Vector3.up*1.4f),40);
                CaptureEnvironment("Knight_Quarter",e.Arena.transform.InverseTransformPoint(origin+new Vector3(2.6f,1.5f,4.4f)),e.Arena.transform.InverseTransformPoint(origin+Vector3.up*1.4f),40);
                CaptureEnvironment("Knight_Side",e.Arena.transform.InverseTransformPoint(origin+new Vector3(4.8f,1.4f,0)),e.Arena.transform.InverseTransformPoint(origin+Vector3.up*1.4f),40);
                CaptureEnvironment("Knight_Front_NoShadows",e.Arena.transform.InverseTransformPoint(origin+new Vector3(0,1.4f,4.8f)),e.Arena.transform.InverseTransformPoint(origin+Vector3.up*1.4f),40,false);
                CaptureEnvironment("Knight_Quarter_NoShadows",e.Arena.transform.InverseTransformPoint(origin+new Vector3(2.6f,1.5f,4.4f)),e.Arena.transform.InverseTransformPoint(origin+Vector3.up*1.4f),40,false);
            }
            if(args.Contains("-knight-scene-views")){
                CaptureEnvironment("Hall",new Vector3(0,2,-26),new Vector3(0,13,25),65);
                CaptureEnvironment("Gate",new Vector3(4,9,19),new Vector3(0,10.8f,35.4f),62);
                CaptureEnvironment("Lock",new Vector3(2,10,31),new Vector3(0,9.8f,35.3f),60);
                CaptureEnvironment("Column",new Vector3(-23,5,14),new Vector3(-30,7,12),55);
            }

            if(Environment.GetCommandLineArgs().Contains("-knight-material-studies"))CaptureMaterialStudies(visual.actor);
            if(Environment.GetCommandLineArgs().Contains("-knight-shadow-diagnostic")){Capture("Idle_NoShadows",false);Capture("Idle_DepthRange",true,.1f,200);Capture("Idle_MSAA4",true,0,0,4);Capture("Idle_SingleSample",true,0,0,1);WriteRendererInventory();checks.Add("Original camera clipping near="+e.View.nearClipPlane+" far="+e.View.farClipPlane);checks.Add("Shadow diagnostic only; full combat checks not executed in this run");yield break;}
            foreach(int phase in new[]{1,2}){
                if(phase==2){Reset();Call("SetState",BossEncounter.State.Recovery);e.DamageBoss(900,true);Check(e.Phase==2&&!e.IsFinished,"Real damage triggers phase two without replacing encounter logic");}
                foreach(var move in new[]{KnightMove.OathCombo,KnightMove.SealThrust,KnightMove.SealBolts,KnightMove.OrbitSweep,KnightMove.Heavenfall,KnightMove.LeapCleave,KnightMove.BlinkChase,KnightMove.BlinkBarrage}.Where(m=>e.KnightConfig.IsMoveEnabled(m))){
                    Reset();if(e.KnightExtended&&move==KnightMove.SealThrust){e.transform.position=e.Arena.transform.TransformPoint(new Vector3(0,.08f,26.5f));Physics.SyncTransforms();}e.BeginKnightMove(move);var spec=e.KnightCurrentSpec;bool attack=false,lodChecked=false,chargeCaptured=false;float peak=0,travel=0;int selected=0;
                    int frames=Mathf.CeilToInt((spec.warning+spec.duration+e.RecoveryDuration+.4f+(phase==2?1.5f:0))*60);
                    for(int frame=0;frame<frames;frame++){
                        Step(1/60f);if(attack&&e.CurrentState==BossEncounter.State.Observe)break;peak=Mathf.Max(peak,e.Arena.boss.localPosition.y);travel=Mathf.Max(travel,new Vector2(e.Arena.boss.localPosition.x,e.Arena.boss.localPosition.z).magnitude);selected=Mathf.Max(selected,visual.CurrentClip);
                        if(e.KnightExtended && e.CurrentState==BossEncounter.State.Telegraph && e.AttackElapsed>=spec.warning*.7f && !chargeCaptured)
                        {var windup=e.Arena.boss.GetComponent<KnightWindupEffects>();Check(windup&&windup.ActiveSignature=="KnightWindup_"+move&&windup.WindupLineCount>0,"Distinct windup for "+move);Capture("Charge_"+move);chargeCaptured=true;}
                        if(e.CurrentState==BossEncounter.State.Attack){attack=true;if(!lodChecked&&visual.actor.GetComponent<LODGroup>()){VerifyDistancePose(visual.actor);lodChecked=true;}if(phase==1&&frame%30==0)Capture(move.ToString());}
                        if(root.localPosition.magnitude>.02f)throw new Exception("Imported root drift during "+move);
                        if(Vector3.Distance(pelvis.position,e.Arena.boss.position)>3f)throw new Exception("Visual root motion doubled during "+move);
                        if(bones.Any(b=>float.IsNaN(b.position.x)||float.IsInfinity(b.position.x)))throw new Exception("Non-finite pose during "+move);
                        if(frame%30==0)yield return null;
                    }
                    checks.Add("TRACE "+move+" phase="+phase+" travel="+travel+" peak="+peak+" clip="+selected);
                    Check(attack,"Phase "+phase+" "+move+" reaches attack with new rig");
                    if(move==KnightMove.SealThrust)Check(selected==1&&Mathf.Abs(travel-(e.KnightExtended?24:8))<.15f,"Dash uses clip and configured controller travel");
                    if(move==KnightMove.LeapCleave)Check(selected==2&&Mathf.Abs(peak-e.KnightConfig.pursuitLeapHeight)<.05f,"Leap uses clip and configured apex");
                }
            }
            if(e.KnightExtended)CheckUpgradeBehavior();
            if(e.KnightExtended && args.Contains("-knight-record-upgrade")){deadline=EditorApplication.timeSinceStartup+600;var recording=RecordUpgrade();while(recording.MoveNext())yield return recording.Current;}
            Check(e.Arena.boss.GetComponentsInChildren<Transform>().Any(t=>t.name=="R3_BladeTip"),"Blade effect socket derived from new skinned sword");
            Reset();e.DamageBoss(100000,true);Check(e.CurrentState==BossEncounter.State.Won,"Victory remains connected");yield return null;e.Retry();yield return null;
            Check(e.BossHealth==1400&&e.Combat.Health==100,"Retry restores configured boss/player health");e.Finish(false);Check(e.CurrentState==BossEncounter.State.Lost,"Defeat remains connected");
            Check(errors.Count==0,"No captured runtime errors");
        }
        static void CheckUpgradeBehavior()
        {
            Reset();e.BeginKnightMove(KnightMove.BlinkBarrage);
            for(int i=0;i<54;i++)Step(1/60f);
            Check(Vector3.Distance(e.KnightMobilityDestination,e.Arena.boss.position)<.01f,"Barrage warning stays at actual destination after blink");
            Reset();e.transform.position=e.Arena.transform.TransformPoint(new Vector3(0,.08f,12.5f));Physics.SyncTransforms();
            e.BeginKnightMove(KnightMove.SealThrust);int dashImpacts=e.KnightImpactCount;for(int i=0;i<72;i++)Step(1/60f);
            Check(e.KnightImpactCount==dashImpacts+1,"Close pursuit releases impact feedback at contact rather than fixed long-range timing");for(int i=0;i<38;i++)Step(1/60f);
            Check(e.KnightImpactCount==dashImpacts+1,"Pursuit impact feedback releases only once");
            Check(Mathf.Abs(e.Arena.boss.localPosition.z-10)<.15f,"Pursuit stops 2.5 m before a nearer stationary target");
            Reset();e.BeginKnightMove(KnightMove.SealBolts);
            for(int i=0;i<36;i++)Step(1/60f);
            Check(e.Message!=e.KnightCurrentSpec.hint && !e.KnightSpearVisible(0),"No early three-spear cue during retreat");
            for(int i=0;i<20;i++)Step(1/60f);
            Check(e.Message==e.KnightCurrentSpec.hint && e.KnightSpearVisible(0) && !e.KnightSpearVisible(1),
                "Spear cue precedes release and each lance appears separately");
            Vector3 locked=e.KnightSpearTarget(0);e.transform.position+=Vector3.right*4;Physics.SyncTransforms();Step(1/60f);
            Check(Vector3.Distance(locked,e.KnightSpearTarget(0))<.001f,"First spear aim stays fixed after commit");
            Check(Vector3.Distance(locked,e.KnightSpearTarget(1))>3.9f,"Later spear can aim until its own commit");
            Reset();e.BeginKnightMove(KnightMove.SealBolts);Call("SpawnKnightBolt",0);
            var list=(IList)typeof(BossEncounter).GetField("shots",Flags).GetValue(e);var shot=list[list.Count-1];var type=shot.GetType();
            Vector3 velocity=(Vector3)type.GetField("velocity").GetValue(shot);float life=(float)type.GetField("life").GetValue(shot);
            Check(Mathf.Abs(velocity.magnitude-24)<.001f && Mathf.Abs(velocity.magnitude*life-44)<.001f,"Actual spear spawn has 24 m/s speed and 44 m travel budget");
            Check(!(bool)type.GetField("homing").GetValue(shot),"Committed spear has no homing");
            object[] selection={KnightMove.OathCombo};
            Check(!(bool)typeof(BossEncounter).GetMethod("TryChooseUpgradedKnightMove",Flags).Invoke(e,selection),"Next attack waits for outstanding ranged projectiles");
            Reset();
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Upgrade acceptance obstacle";wall.transform.position=e.Arena.transform.TransformPoint(new Vector3(0,2,6));wall.transform.localScale=new Vector3(6,4,1);Physics.SyncTransforms();
            try
            {
                float hp=e.Combat.Health;e.BeginKnightMove(KnightMove.SealThrust);for(int i=0;i<115;i++)Step(1/60f);
                Check(e.Arena.boss.localPosition.z<5.5f && e.Combat.Health==hp,"Dash sweep stops at a wall without damaging through it");
                Reset();e.BeginKnightMove(KnightMove.SealBolts);Call("SpawnKnightBolt",1);Call("TickShots",.5f);
                Check(list.Count==0 && e.Combat.Health==hp,"Fast spear sweep hits intervening wall at low frame rate");
            }
            finally{Object.DestroyImmediate(wall);Physics.SyncTransforms();}
            Reset();e.Arena.boss.localPosition=new Vector3(0,0,-20);e.transform.position=e.Arena.transform.TransformPoint(new Vector3(0,.08f,20));Physics.SyncTransforms();
            e.BeginKnightMove(KnightMove.SealBolts);
            float remainingProtection=(float)typeof(PlayerCombat).GetField("invulnerability",Flags).GetValue(e.Combat);
            checks.Add("Long range test initial hurt protection="+remainingProtection);
            // Manual encounter stepping does not tick PlayerCombat's hurt-protection clock.
            typeof(PlayerCombat).GetField("invulnerability",Flags).SetValue(e.Combat,0f);
            float beforeHit=e.Combat.Health;Call("SpawnKnightBolt",0);
            for(int i=0;i<19;i++)Call("TickShots",.1f);
            Check(e.Combat.Health<beforeHit,"Actual spear hits player across 40 m of arena");
            Reset();e.BeginKnightMove(KnightMove.BlinkBarrage);Call("SpawnKnightBarrage",0);Check(list.Count==5,"Barrage spawns five projectiles per round");
            shot=list[0];type=shot.GetType();e.transform.position+=Vector3.right*6;Physics.SyncTransforms();
            for(int i=0;i<31;i++)Call("SteerKnightBarrage",shot,.02f);
            Check((float)type.GetField("homingUsed").GetValue(shot)<=25.01f && !(bool)type.GetField("homing").GetValue(shot),"Barrage homing stops by 0.6 s and never exceeds 25 degrees");
            Vector3 finalVelocity=(Vector3)type.GetField("velocity").GetValue(shot);e.transform.position+=Vector3.left*15;
            Call("SteerKnightBarrage",shot,.3f);Check(Vector3.Distance(finalVelocity,(Vector3)type.GetField("velocity").GetValue(shot))<.001f,"Barrage does not reacquire after tracking ends");
            Reset();e.BeginKnightMove(KnightMove.LeapCleave);Step(.4f);
            var windup=e.Arena.boss.GetComponent<KnightWindupEffects>();int count=windup.WindupLineCount;
            float clock=e.BattleTime;for(int i=0;i<10;i++)Call("PresentBoss",0f);
            Check(e.BattleTime==clock && windup.WindupLineCount==count,"Repeated presentation without battle time does not advance or duplicate windup");
            Call("ClearAttacks");Check(windup.WindupLineCount==0&&windup.EchoCount==0,"Cancellation clears windup and pursuit echoes");
            Reset();
        }
        static void CaptureMaterialStudies(Animator actor)
        {
            var skins=actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var original=skins.ToDictionary(x=>x,x=>x.sharedMaterials);
            var copies=original.Values.SelectMany(x=>x).Distinct().ToDictionary(x=>x,x=>new Material(x));
            var probes=e.Arena.GetComponentsInChildren<ReflectionProbe>(true);
            var intensities=probes.ToDictionary(x=>x,x=>x.intensity);
            float reflection=RenderSettings.reflectionIntensity;
            var directionals=e.Arena.GetComponentsInChildren<Light>(true).Where(x=>x.type==LightType.Directional).ToArray();
            var oldDirections=directionals.ToDictionary(x=>x,x=>x.transform.rotation);
            var oldLightColors=directionals.ToDictionary(x=>x,x=>x.color);
            var oldLightIntensities=directionals.ToDictionary(x=>x,x=>x.intensity);
            var sky=RenderSettings.ambientSkyColor;var equator=RenderSettings.ambientEquatorColor;var ground=RenderSettings.ambientGroundColor;
            var origin=e.Arena.boss.position;
            Action<string> shot=label=>CaptureEnvironment("Study_"+label,e.Arena.transform.InverseTransformPoint(origin+new Vector3(2.6f,1.5f,4.4f)),e.Arena.transform.InverseTransformPoint(origin+Vector3.up*1.4f),40);
            var report=new System.Text.StringBuilder();
            report.AppendLine("Default reflection intensity="+reflection+" probes="+probes.Length);
            foreach(var probe in probes)report.AppendLine(probe.name+" intensity="+probe.intensity+" mode="+probe.mode+" texture="+(probe.texture?probe.texture.name:"none"));
            try
            {
                shot("Baseline");
                foreach(var skin in skins)skin.sharedMaterials=original[skin].Select(x=>copies[x]).ToArray();
                foreach(var entry in copies)
                {
                    var mat=entry.Value;
                    if(entry.Key.name.Contains("Gold")){mat.SetFloat("_Smoothness",.50f);mat.SetFloat("_BumpScale",.05f);}
                    if(entry.Key.name.Contains("Ivory")){mat.SetColor("_BaseColor",new Color(.78f,.76f,.70f,1));mat.SetFloat("_Smoothness",.42f);}
                }
                shot("Satin");
                RenderSettings.reflectionIntensity=1.6f;
                foreach(var probe in probes)probe.intensity=intensities[probe]*1.6f;
                shot("Satin_BrightReflection");
                foreach(var entry in copies)entry.Value.CopyPropertiesFromMaterial(entry.Key);
                shot("Original_BrightReflection");
                foreach(var light in directionals){report.AppendLine("Directional "+light.name+" intensity="+light.intensity+" rotation="+light.transform.eulerAngles);light.intensity=1.25f;light.color=new Color(1,.94f,.84f);light.transform.rotation=Quaternion.Euler(35,155,0);}
                RenderSettings.ambientSkyColor=new Color(.35f,.37f,.40f);RenderSettings.ambientEquatorColor=new Color(.24f,.23f,.22f);RenderSettings.ambientGroundColor=new Color(.16f,.15f,.14f);
                shot("RakingKey");
            }
            finally
            {
                foreach(var skin in skins)skin.sharedMaterials=original[skin];
                foreach(var probe in probes)probe.intensity=intensities[probe];
                RenderSettings.reflectionIntensity=reflection;
                RenderSettings.ambientSkyColor=sky;RenderSettings.ambientEquatorColor=equator;RenderSettings.ambientGroundColor=ground;
                foreach(var light in directionals){light.intensity=oldLightIntensities[light];light.color=oldLightColors[light];light.transform.rotation=oldDirections[light];}
                foreach(var mat in copies.Values)Object.DestroyImmediate(mat);
            }
            File.WriteAllText(KnightAnatomyCombatBuild.Docs+"/MaterialStudies.txt",report.ToString()+"Study materials and reflection intensities restored before full combat checks.\n");
        }
        static void VerifyDistancePose(Animator actor)
        {
            var skins=actor.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach(var low in skins.Where(x=>x.name.StartsWith("Distance_"))){
                var high=skins.Single(x=>x.name==low.name.Substring("Distance_".Length));
                var a=new Mesh();var b=new Mesh();
                try {
                    high.BakeMesh(a);low.BakeMesh(b);a.RecalculateBounds();b.RecalculateBounds();
                    if(b.vertices.Any(v=>float.IsNaN(v.x)||float.IsInfinity(v.x)||float.IsNaN(v.y)||float.IsInfinity(v.y)||float.IsNaN(v.z)||float.IsInfinity(v.z)))throw new Exception("Non-finite distance pose "+low.name);
                    if(Vector3.Distance(a.bounds.center,b.bounds.center)>.05f||Vector3.Distance(a.bounds.extents,b.bounds.extents)>.08f)throw new Exception("Distance pose bounds diverged "+low.name);
                }finally{Object.DestroyImmediate(a);Object.DestroyImmediate(b);}
            }
            checks.Add("Distance pose finite and bounds within 5cm center / 8cm extents of near pose");
        }
        static void Capture(string label,bool shadows=true,float near=0,float far=0,int samples=0)
        {
            var go=new GameObject("R38 verification camera");var camera=go.AddComponent<Camera>();camera.CopyFrom(e.View);camera.GetUniversalAdditionalCameraData().renderPostProcessing=e.View.GetUniversalAdditionalCameraData().renderPostProcessing;
            camera.GetUniversalAdditionalCameraData().renderShadows=shadows;
            if(near>0){camera.nearClipPlane=near;camera.farClipPlane=far;}
            camera.transform.position=e.Arena.boss.position+new Vector3(3,2.5f,8);camera.transform.LookAt(e.Arena.boss.position+Vector3.up*1.5f);camera.fieldOfView=50;
            // Match the sanctuary pipeline instead of forcing a single-sample verification target.
            if(samples==0){var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;samples=pipeline?pipeline.msaaSampleCount:1;}
            camera.allowMSAA=samples>1;
            var rt=RenderTexture.GetTemporary(1200,1000,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,samples);var previous=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var tex=new Texture2D(1200,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1200,1000),0,0);tex.Apply();File.WriteAllBytes(KnightAnatomyCombatBuild.Docs+"/Unity_"+label+".png",tex.EncodeToPNG());camera.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);
        }
        static void CaptureEnvironment(string label,Vector3 position,Vector3 target,float fov,bool shadows=true)
        {
            var go=new GameObject("Environment verification camera");var camera=go.AddComponent<Camera>();camera.CopyFrom(e.View);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=e.View.GetUniversalAdditionalCameraData().renderPostProcessing;
            camera.GetUniversalAdditionalCameraData().renderShadows=shadows;
            camera.transform.position=e.Arena.transform.TransformPoint(position);camera.transform.LookAt(e.Arena.transform.TransformPoint(target));camera.fieldOfView=fov;camera.nearClipPlane=.1f;camera.farClipPlane=150;
            var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;int samples=pipeline?pipeline.msaaSampleCount:1;camera.allowMSAA=samples>1;
            var rt=RenderTexture.GetTemporary(1600,1000,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,samples);var old=RenderTexture.active;camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();File.WriteAllBytes(KnightAnatomyCombatBuild.Docs+"/Environment_"+label+".png",tex.EncodeToPNG());
            camera.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(go);
        }
        static void WriteRendererInventory()
        {
            var renderers=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r=>r.enabled&&r.gameObject.activeInHierarchy).ToArray();
            var rows=new List<string>();
            foreach(var group in renderers.GroupBy(r=>{
                var skin=r as SkinnedMeshRenderer;var filter=r.GetComponent<MeshFilter>();var mesh=skin?skin.sharedMesh:filter?filter.sharedMesh:null;
                return (mesh?mesh.GetInstanceID().ToString():"none")+"|"+r.localToWorldMatrix.ToString("F4");
            }).Where(g=>g.Count()>1))rows.Add("DUPLICATE "+string.Join(" / ",group.Select(r=>r.transform.root.name+":"+r.name)));
            rows.Add("Active renderers="+renderers.Length);
            rows.Add("Pipeline="+UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name);
            rows.Add("Materials="+string.Join(",",renderers.SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.name+":"+m.shader.name).Distinct()));
            File.WriteAllText(KnightAnatomyCombatBuild.Docs+"/RendererInventory.txt",string.Join("\n",rows));
        }
        static void Finish(string failure){input?.Dispose();input=null;SessionState.SetBool(Key,false);Application.logMessageReceived-=Log;EditorApplication.update-=Tick;File.WriteAllText(KnightAnatomyCombatBuild.Docs+"/RuntimeCheck.txt",string.Join("\n",checks)+"\nErrors:\n"+string.Join("\n",errors)+"\nFailure: "+(failure??"none"));if(failure==null)Debug.Log("R38_RUNTIME_CHECK_COMPLETE");else Debug.LogError(failure);EditorApplication.Exit(failure==null?0:1);}
    }
}
