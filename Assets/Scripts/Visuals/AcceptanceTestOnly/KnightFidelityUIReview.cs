#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ArcaneArchive.Core;
using UnityEngine;
namespace ArcaneArchive.Visuals
{
    // Explicit development-player render probe. Calls game APIs, not a human-input test.
    public sealed class KnightFidelityUIReview : MonoBehaviour
    {
        string output;readonly List<string> errors=new List<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-fidelity-ui-review");
            if(i<0)return;
            if(i+1>=args.Length){Application.Quit(1);return;}
            var probe=new GameObject("Explicit native UI review").AddComponent<KnightFidelityUIReview>();
            probe.output=Path.GetFullPath(args[i+1]);Directory.CreateDirectory(probe.output);
            Application.runInBackground=true;Application.targetFrameRate=60;
        }
        void Log(string text,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)errors.Add(text+"\n"+stack);}
        IEnumerator Start()
        {
            Application.logMessageReceived+=Log;
            yield return null;yield return null;
            var campaign=FindFirstObjectByType<BookCampaign>();
            if(!campaign){errors.Add("No campaign");Finish();yield break;}
            yield return new WaitForEndOfFrame();Capture("01_book");
            if(!campaign.StartChapter(2,false)){errors.Add("Knight chapter did not open");Finish();yield break;}
            yield return null;yield return new WaitForEndOfFrame();Capture("02_knight_story");
            if(!campaign.ContinueStory()){errors.Add("Knight battle did not begin");Finish();yield break;}
            yield return new WaitForSeconds(1);yield return new WaitForEndOfFrame();Capture("03_opening_dialogue");
            yield return new WaitForSeconds(6);yield return new WaitForEndOfFrame();Capture("04_reply_dialogue");
            campaign.ReturnToBook();yield return null;yield return new WaitForEndOfFrame();Capture("05_returned_book");
            if(campaign.Active)errors.Add("Return to book failed");Finish();
        }
        void Capture(string name)
        {
            try{var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(output,name+".png"),image.EncodeToPNG());Destroy(image);}
            catch(Exception ex){errors.Add(ex.ToString());}
        }
        void Finish(){Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(output,"Review.txt"),"Native development player; game APIs drive navigation; actual screen capture includes UI. Not human-input acceptance.\nErrors:\n"+string.Join("\n",errors)+"\nResult: "+(errors.Count==0?"passed":"failed"));Application.Quit(errors.Count==0?0:1);}
    }
}
#endif
