using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneArchive.Core;
using ArcaneArchive.Player;
using ArcaneArchive.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ArcaneArchive.Visuals.Editor
{
    public static class Integration112Setup
    {
        public static void Run()
        {
            var scene=EditorSceneManager.OpenScene(ThreeBossBuilder.Scene);
            var campaign=UnityEngine.Object.FindFirstObjectByType<BookCampaign>();
            var data=campaign.definition;
            var art=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ThreeBoss/Comics/Riftwatch112.png");
            if(!art)art=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/ThreeBoss/Comics/Soulbinder.png");
            data.prologueComic=Panels(art,data.prologue,0);
            data.archiveComic=Panels(art,data.archiveIntro,1);
            data.manualComic=Panels(art,data.manual,1);
            data.endingComic=Panels(art,data.ending,0);
            for(int i=0;i<data.chapters.Length;i++)
            {
                data.chapters[i].introductionComic=Panels(art,data.chapters[i].introduction,i==0?0:i==1?2:3);
                data.chapters[i].aftermathComic=Panels(art,data.chapters[i].aftermath,1);
            }
            var menu=campaign.GetComponent<RecoveryMenu>();
            var settings=new SerializedObject(menu);
            settings.FindProperty("spawnPosition").vector3Value=new Vector3(0,.08f,7.8f);
            settings.ApplyModifiedPropertiesWithoutUndo();
            PlayerSettings.bundleVersion="1.0.12";
            PlayerSettings.productName="Riftwatch";
            EditorUtility.SetDirty(data);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("INTEGRATION_112_READY "+art.name);
        }

        static CampaignDefinition.ComicPanel[] Panels(Texture2D art,string text,int frame)
        {
            text=text.Replace("\r","").Replace("\n\n","\n").Trim();
            var chunks=new List<string>();
            while(text.Length>0)
            {
                int length=Math.Min(76,text.Length);
                if(length<text.Length)
                {
                    int stop=text.LastIndexOfAny(new[]{'。','！','？','\n'},length-1,length);
                    if(stop>=length/2)length=stop+1;
                }
                chunks.Add(text.Substring(0,length).Trim());
                text=text.Substring(length).Trim();
            }
            if(chunks.Count>3)throw new InvalidOperationException("Comic needs another page for: "+text);
            return chunks.Select(c=>new CampaignDefinition.ComicPanel{sheet=art,frame=frame,caption=c}).ToArray();
        }
    }
}

