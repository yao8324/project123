using System.Collections;
using System.Collections.Generic;
using System.IO;
using ArcaneArchive.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
namespace ArcaneArchive.Visuals.Editor
{
    public static partial class KnightAnatomyCombatCheck
    {
        // Controlled render of the real encounter/rig/VFX; not a human playthrough or a performance capture.
        static IEnumerator RecordUpgrade()
        {
            string output=KnightAnatomyCombatBuild.Docs+"/Frames";Directory.CreateDirectory(output);
            var cameraObject=new GameObject("Combat upgrade recording camera");var camera=cameraObject.AddComponent<Camera>();camera.CopyFrom(e.View);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=e.View.GetUniversalAdditionalCameraData().renderPostProcessing;
            camera.fieldOfView=50;camera.allowMSAA=true;
            var rt=RenderTexture.GetTemporary(960,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var texture=new Texture2D(960,720,TextureFormat.RGB24,false);var old=RenderTexture.active;camera.targetTexture=rt;
            var segments=new List<string>{"move,start_seconds,end_seconds"};int frame=0;
            try
            {
                foreach(var move in new[]{KnightMove.OathCombo,KnightMove.SealThrust,KnightMove.SealBolts,KnightMove.OrbitSweep,KnightMove.LeapCleave,KnightMove.BlinkChase,KnightMove.BlinkBarrage,KnightMove.Heavenfall})
                {
                    Reset();e.transform.position=e.Arena.transform.TransformPoint(new Vector3(0,.08f,move==KnightMove.SealThrust?26.5f:move==KnightMove.OathCombo||move==KnightMove.OrbitSweep?5:20));Physics.SyncTransforms();
                    e.BeginKnightMove(move);var spec=e.KnightCurrentSpec;float seconds=spec.warning+spec.duration+spec.recovery+(move==KnightMove.OathCombo?.78f:move==KnightMove.BlinkBarrage?(spec.warning+spec.duration)*2:0);
                    int start=frame,total=Mathf.CeilToInt(seconds*24);
                    for(int i=0;i<total;i++)
                    {
                        Step(1/24f);
                        // Follow only horizontally: leap height and landing remain visible in the fixed-height view.
                        Vector3 ground=e.Arena.boss.position;ground.y=e.Arena.transform.position.y;
                        Vector3 offset=move==KnightMove.LeapCleave?new Vector3(4,5,12):new Vector3(3,2.8f,8.5f);
                        camera.transform.position=ground+offset;camera.transform.LookAt(ground+Vector3.up*(move==KnightMove.LeapCleave?2.8f:1.6f));
                        camera.Render();RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,960,720),0,0);texture.Apply();
                        File.WriteAllBytes(output+"/frame_"+frame.ToString("D5")+".jpg",texture.EncodeToJPG(85));frame++;
                        if(i%4==0)yield return null;
                    }
                    segments.Add(move+","+(start/24f).ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+","+(frame/24f).ToString("F3",System.Globalization.CultureInfo.InvariantCulture));
                }
                File.WriteAllLines(KnightAnatomyCombatBuild.Docs+"/RecordingSegments.csv",segments);
                checks.Add("Recorded controlled Unity combat frames at 24 samples/s; not a measured frame-rate test");
            }
            finally{camera.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(texture);Object.DestroyImmediate(cameraObject);Reset();}
        }
    }
}
