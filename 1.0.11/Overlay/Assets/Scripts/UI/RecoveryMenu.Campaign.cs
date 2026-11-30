using UnityEngine;
using ArcaneArchive.Core;
namespace ArcaneArchive.UI
{
    public sealed partial class RecoveryMenu
    {
        BookCampaign Campaign => GetComponent<BookCampaign>();
        CanvasGroup cinematicTitleGroup;

        void BuildCampaignCinematic()
        {
            body=Panel(overlay.transform,"Story cinematic",Vector2.zero,Vector2.zero,Color.clear);
            var frame=(RectTransform)body.transform;
            frame.anchorMin=Vector2.zero;
            frame.anchorMax=Vector2.one;
            frame.offsetMin=frame.offsetMax=Vector2.zero;

            AddCinematicBar(frame,0);
            AddCinematicBar(frame,1);
            var title=Label(frame,Campaign.StoryTitle,Vector2.zero,new Vector2(880,62),36,paper);
            title.rectTransform.anchorMin=title.rectTransform.anchorMax=new Vector2(.5f,0);
            title.rectTransform.anchoredPosition=new Vector2(0,36);
            cinematicTitleGroup=title.gameObject.AddComponent<CanvasGroup>();
            cinematicTitleGroup.alpha=0;
        }

        void AddCinematicBar(RectTransform frame,float edge)
        {
            var bar=(RectTransform)Panel(frame,"Letterbox",Vector2.zero,Vector2.zero,Color.black).transform;
            bar.anchorMin=new Vector2(0,edge);
            bar.anchorMax=new Vector2(1,edge);
            bar.pivot=new Vector2(.5f,edge);
            bar.sizeDelta=new Vector2(0,72);
            bar.anchoredPosition=Vector2.zero;
        }
        GameObject fieldHud;
        TMPro.TMP_Text fieldTitle, fieldDetail, fieldHint;
        public Vector3 CampaignEntrance => spawnPosition;
        public bool TryReturnToCampaignEntrance()
        {
            Physics.SyncTransforms();
            return player.TryReturnToSpawn(spawnPosition,Quaternion.Euler(0,180,0));
        }

        public void ShowFieldObjective(string title,string detail,string hint)
        {
            if(!fieldHud)
            {
                fieldHud=BookDecoration(canvasObject.transform,"Field objective",Vector2.zero,
                    new Vector2(490,125),new Color(.095f,.084f,.071f,.96f));
                var rect=(RectTransform)fieldHud.transform;
                rect.anchorMin=rect.anchorMax=new Vector2(0,1);
                rect.pivot=new Vector2(0,1);
                rect.anchoredPosition=new Vector2(34,-30);
                BookDecoration(fieldHud.transform,"Objective binding",new Vector2(-242,0),
                    new Vector2(3,125),brass);
                fieldTitle=BookLabel(fieldHud.transform,"",new Vector2(0,36),new Vector2(444,31),24,paper);
                fieldDetail=BookLabel(fieldHud.transform,"",new Vector2(0,-2),new Vector2(444,47),18,paper);
                fieldHint=BookLabel(fieldHud.transform,"",new Vector2(0,-41),new Vector2(444,23),18,brass);
            }
            fieldHud.SetActive(true);
            fieldTitle.text=title;
            fieldDetail.text=detail;
            fieldHint.text=hint;
        }

        public void HideFieldObjective()
        {
            if(fieldHud)fieldHud.SetActive(false);
        }

        void BuildCampaignFieldPause(Transform page)
        {
            BookLabel(page,"任务暂停",new Vector2(0,150),new Vector2(650,48),36,paper);
            BookLabel(page,Campaign.FieldObjective,new Vector2(0,95),new Vector2(650,38),24,brass);
            BookLabel(page,Campaign.FieldDetail,new Vector2(0,37),new Vector2(650,65),22,paper);
            BookButton(page,"继续任务",new Vector2(0,-66),new Vector2(360,48),Resume,true,false);
            BookButton(page,"结束任务并返回书页",new Vector2(0,-132),new Vector2(360,42),Campaign.ReturnToBook,false,false);
        }

        Transform BuildBookFrame(string pageName)
        {
            body=Panel(overlay.transform,pageName,Vector2.zero,new Vector2(1002,608),new Color(.105f,.079f,.064f));
            var binding=body.transform;
            BookDecoration(binding,"Page edges",new Vector2(7,-2),new Vector2(979,597),new Color(.38f,.31f,.22f));
            BookDecoration(binding,"Page edge rule",new Vector2(495,-2),new Vector2(1,595),new Color(.53f,.44f,.30f));
            var front=BookDecoration(binding,"Leather cover",new Vector2(-5,3),new Vector2(984,594),new Color(.105f,.096f,.089f)).transform;
            BookDecoration(front,"Rounded binding edge",new Vector2(-474,0),new Vector2(32,592),new Color(.15f,.12f,.095f));
            BookDecoration(front,"Binding hinge",new Vector2(-457,0),new Vector2(2,590),new Color(.245f,.189f,.137f));

            var frame=new GameObject("Embossed book frame",typeof(RectTransform),typeof(CanvasRenderer));
            var frameRect=(RectTransform)frame.transform;
            frameRect.SetParent(front,false);
            frameRect.anchoredPosition=new Vector2(15.5f,0);
            frameRect.sizeDelta=new Vector2(927,568);
            var tooling=frame.AddComponent<CampaignBookCover>();
            tooling.color=new Color(.62f,.48f,.31f);
            tooling.raycastTarget=false;

            return front;
        }

        void BuildCampaignBook()
        {
            var campaign=Campaign;
            var front=BuildBookFrame("Campaign book");
            const float column=-68, width=565;
            int split=campaign.definition.book.title.IndexOf('/');
            string title=split>=0?campaign.definition.book.title.Substring(0,split).TrimEnd():campaign.definition.book.title;
            var heading=BookLabel(front,title,new Vector2(column,190),new Vector2(width,63),49,paper);
            heading.fontStyle=TMPro.FontStyles.Bold;
            var subtitle=BookLabel(front,"RIFTWATCH",new Vector2(column,143),new Vector2(width,28),20,new Color(.73f,.65f,.53f));
            subtitle.characterSpacing=4;
            BookDecoration(front,"Heading rule",new Vector2(column,117),new Vector2(width,1),new Color(.34f,.281f,.211f));

            BookButton(front,"开始故事",new Vector2(column,77),new Vector2(width,51),()=>campaign.StartChapter(0,true),true);
            BookLabel(front,"单章练习",new Vector2(column,29),new Vector2(width,25),19,new Color(.77f,.699f,.593f));
            for(int i=0;i<campaign.definition.chapters.Length;i++)
            {
                int index=i;
                string chapter=campaign.definition.chapters[i].title.Replace(" · ","  ");
                BookButton(front,chapter,new Vector2(column,-8-i*48),new Vector2(width,40),()=>campaign.StartChapter(index,false));
            }

            BookButton(front,"在线档案馆",new Vector2(-285,-181),new Vector2(130,37),campaign.OpenSharedArchive);
            if(campaign.HasReport)
                BookButton(front,"查看修复报告",new Vector2(-142,-181),new Vector2(135,37),campaign.OpenReport);
            if(CurrentPage==Page.Menu)
                BookButton(front,"退出游戏",new Vector2(9,-181),new Vector2(112,37),()=>ShowPage(Page.Exit));
            BookButton(front,"返回",new Vector2(155,-181),new Vector2(119,37),HandleEscape);
        }

        GameObject BookDecoration(Transform parent,string name,Vector2 position,Vector2 size,Color color)
        {
            var piece=Panel(parent,name,position,size,color);
            piece.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
            return piece;
        }

        TMPro.TMP_Text BookLabel(Transform parent,string title,Vector2 position,Vector2 size,int fontSize,Color color)
        {
            var label=Label(parent,title,position,size,fontSize,color);
            label.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            return label;
        }

        UnityEngine.UI.Button BookButton(Transform parent,string title,Vector2 position,Vector2 size,
            UnityEngine.Events.UnityAction action,bool primary=false,bool left=true)
        {
            var face=Panel(parent,title,position,size,primary?new Color(.58f,.45f,.26f):new Color(.31f,.26f,.20f));
            var fill=BookDecoration(face.transform,"Button fill",Vector2.zero,size-new Vector2(4,4),Color.white);
            var button=face.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic=fill.GetComponent<UnityEngine.UI.Image>();
            var colors=button.colors;
            colors.normalColor=primary?new Color(.68f,.53f,.32f):new Color(.146f,.129f,.111f);
            colors.highlightedColor=primary?new Color(.80f,.64f,.40f):new Color(.25f,.209f,.159f);
            colors.selectedColor=colors.highlightedColor;
            colors.pressedColor=primary?new Color(.58f,.455f,.28f):new Color(.19f,.16f,.125f);
            button.colors=colors;
            if(action!=null)button.onClick.AddListener(action);
            var label=Label(face.transform,title,left?new Vector2(13,0):Vector2.zero,
                size-new Vector2(left?26:12,4),primary?25:19,primary?new Color(.118f,.087f,.057f):paper);
            if(left)label.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            if(primary)label.fontStyle=TMPro.FontStyles.Bold;
            return button;
        }

        void BuildCampaignStory(Transform p)
        {
            if(!Campaign)return;
            var title=BookLabel(p,Campaign.StoryTitle,new Vector2(12,158),new Vector2(764,56),36,paper);
            title.fontStyle=TMPro.FontStyles.Bold;
            var story=BookLabel(p,Campaign.StoryText,new Vector2(12,-7),new Vector2(764,238),24,paper);
            story.alignment=TMPro.TextAlignmentOptions.TopLeft;
            story.lineSpacing=6;
            story.paragraphSpacing=12;
            story.enableAutoSizing=true;
            story.fontSizeMin=19;
            story.fontSizeMax=24;
            if(Campaign.ReturnsToBook)
                Button(p,Campaign.ContinueLabel,new Vector2(0,-172),new Vector2(270,46),Campaign.ReturnToBook);
            else
            {
                BookButton(p,Campaign.ContinueLabel,new Vector2(246,-172),new Vector2(272,46),()=>Campaign.ContinueStory(),true,false);
                Button(p,"返回书页",new Vector2(-252,-172),new Vector2(232,46),Campaign.ReturnToBook);
            }
            if(Campaign.ContinueLabel=="查阅维护手册")
                Button(p,"浏览共享档案",new Vector2(0,-219),new Vector2(260,39),Campaign.OpenSharedArchive);
            footer.text="";
        }
        void BuildCampaignResult(Transform p)
        {
            bool won=Encounter.CurrentState==BossEncounter.State.Won;
            Label(p,won?"本章战斗完成":"本次挑战失败",new Vector2(0,120),new Vector2(820,60),34,brass);
            Label(p,Campaign.Chapter.title+"\n"+(won?"修复小组发来了进度。翻到下一页。":"观察预警，格挡和侧移；重试会恢复生命与场地。"),new Vector2(0,30),new Vector2(840,110),23,paper);
            if(won)Button(p,Campaign.Sequential?"查看战后记录":"查看战后剧情",new Vector2(0,-68),new Vector2(440,48),()=>Campaign.AdvanceAfterVictory());
            Button(p,"重试本关",new Vector2(-180,-140),new Vector2(270,46),()=>Encounter.Retry());
            Button(p,"返回书页",new Vector2(180,-140),new Vector2(270,46),Campaign.ReturnToBook);
            footer.text="第 "+(Campaign.ChapterIndex+1)+" 章 / 3";
        }
    }
}
