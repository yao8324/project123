using ArcaneArchive.Core;
using ArcaneArchive.Visuals;
using ArcaneArchive.Knowledge;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        [SerializeField] CampaignDefinition memories;
        bool revisiting,replayOpening;
        void ShowMemories()
        {
            OpenClipboard(550,570);
            Label(card,"Memories",L("记忆档案","Memories"),0,196,440,48,28,Ink,true,TextAlignmentOptions.Center);
            RegisterRow(L("重温开场","Replay opening"),Symbol.Gallery,128,ReplayIntro);
            if(memories)RegisterRow(L("章节漫画","Illustrated chapters"),Symbol.Book,76,ShowChapterList);
            if(farewellDone && lounge && terminal)
                RegisterRow(L("重温《明天见》","Replay See You Tomorrow"),Symbol.Gallery,24,()=>StartCoroutine(ReplayLetter()));
            if(farewellDone)RegisterRow(L("四本记忆之书","Four memory volumes"),Symbol.Book,-80,()=>OpenVolumes(true));
            var path=LibraryDataPaths.ReadPath(StorySlots.SelectedReportPath);
            if(File.Exists(path))RegisterRow(L("查阅修复报告","Seal repair report"),Symbol.Book,-28,()=>ShowRepairReport(path));
            ActionButton(card,L("返回登记","Back to register"),0,-186,280,46,ShowVisitMenu,Tone.Main,Symbol.Left,18);
        }

        [System.Serializable] sealed class VolumeSet { public VisitorBook[] books; }

        void OpenVolumes(bool locate)
        {
            if(!arrival || !farewellDone || !memories)return;
            var source=Resources.Load<TextAsset>("WorldMerge/Memories");
            if(!source)return;
            var volumes=JsonUtility.FromJson<VolumeSet>(source.text).books;
            if(volumes==null || volumes.Length!=4)return;
            if(books.Length>0 && IsStorySample(books[0],"04 纸桥.txt"))
            {
                var collection=new VisitorBook[5];
                collection[0]=books[0];
                System.Array.Copy(volumes,0,collection,1,4);
                volumes=collection;
            }
            SetBooks(volumes);
            if(seated)lastRead=0;
            if(locate) HighlightBook(volumes.Length-4);
            else if(guided) LeadTo(Stop.Terminal,false);
            Announce(L("四本记忆之书已入藏 · 按 F 检索","Four memories shelved · F to search"));
        }

        void ReplayIntro()
        {
            if(WorldMergeDirector.Busy)return;
            replayOpening=true;
            card.gameObject.SetActive(false);
            if(veilUI)veilUI.gameObject.SetActive(false);
            WorldMergeDirector.ReplayOpening(()=>{if(this){replayOpening=false;ShowMemories();}});
        }

        IEnumerator ReplayLetter()
        {
            var position=view.transform.position;
            var rotation=view.transform.rotation;
            var route=destination;
            revisiting=true;
            handlingBook=true;
            RemoveCard();
            player.SetPoseOverride(true);
            var eye=lounge.bounds.center+Vector3.up*(lounge.bounds.size.y*.47f);
            benchFacing=Quaternion.LookRotation(Vector3.ProjectOnPlane(terminal.bounds.center-eye,Vector3.up));
            view.transform.SetPositionAndRotation(eye,benchFacing);
            heldBook=Instantiate(heldBookPrefab,view.transform);
            var pose=heldBook.transform;
            pose.localScale=Vector3.one;
            movingCover=pose.Find("Moving cover");
            turningLeaf=pose.Find("Turning leaf");
            leftHand=pose.Find("Left hand");
            rightHand=pose.Find("Right hand");
            movingCover.localRotation=Quaternion.Euler(0,CoverOpen,0);
            UpdateGrip(1);
            FitReadingView();
            yield return PlayFarewell();
            revisiting=false;
            destination=route;
            player.SetPoseOverride(false);
            view.transform.SetPositionAndRotation(position,rotation);
            ShowMemories();
        }

        void ShowChapterList()
        {
            OpenClipboard(560,570);
            Label(card,"Chapters",L("章节漫画","Chapters"),0,192,440,48,28,Ink,true,TextAlignmentOptions.Center);
            int row=0;
            void Section(string name,params CampaignDefinition.ComicPanel[][] groups)
            {
                var pages=new List<CampaignDefinition.ComicPanel>();
                foreach(var group in groups)if(group!=null)foreach(var item in group)if(item!=null)pages.Add(item);
                if(pages.Count>0)RegisterRow(name,Symbol.Book,128-52*row++,()=>ShowChapterPages(pages));
            }
            Section(L("序章","Prologue"),memories.prologueComic,memories.archiveComic,memories.manualComic);
            int i=0;
            foreach(var c in memories.chapters)
                Section(L("第 "+(++i)+" 章","Chapter "+i),c.introductionComic,c.aftermathComic,c.relayComic);
            Section(L("终章","Epilogue"),memories.endingComic);
            ActionButton(card,L("返回档案","Back"),0,-184,260,46,ShowMemories,Tone.Main,Symbol.Left,18);
        }

        void ShowChapterPages(List<CampaignDefinition.ComicPanel> pages)
        {
            OpenPanel(new Vector2(1280,720),true);
            Box(card,"Parchment",0,0,1280,720,Sheet);
            var art=Area(card,"Panels",Vector2.zero,new Vector2(1280,720));
            var frame=art.gameObject.AddComponent<ChimeStoryFrame>();
            frame.Initialize();
            var sounds=art.gameObject.AddComponent<SixthChimeStoryAudio>();
            var count=Label(card,"Page","",0,326,300,38,20,Teal,true,TextAlignmentOptions.Center);
            var caption=Label(card,"Caption","",-125,-263,900,144,25,Ink,false);
            caption.enableAutoSizing=true;caption.fontSizeMin=15;caption.fontSizeMax=25;
            int page=0;
            void Display(int offset)
            {
                page=Mathf.Clamp(page+offset,0,pages.Count-1);
                var item=pages[page];
                sounds.Show(item);
                frame.Show(memories,item,page,sounds);
                caption.text=RiftText.T(item.speaker)+"    "+RiftText.T(item.caption);
                count.text=(page+1)+" / "+pages.Count;
            }
            ActionButton(card,L("上一页","Previous"),476,-224,190,44,()=>Display(-1),Tone.Soft,Symbol.Left,18);
            ActionButton(card,L("下一页","Next"),476,-283,190,44,()=>{if(page==pages.Count-1)ShowChapterList();else Display(1);},Tone.Main,Symbol.Right,18);
            ActionButton(card,L("返回章节","Chapters"),476,324,190,44,ShowChapterList,Tone.Soft,Symbol.Left,18);
            Display(0);
        }
    }
}
