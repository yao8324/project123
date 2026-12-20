using static ArcaneArchive.Core.RiftText;
using TMPro;
using UnityEngine.UI;
using UnityEngine;
using ArcaneArchive.Core;
namespace ArcaneArchive.UI
{
    public sealed partial class RecoveryMenu
    {
        BookCampaign Campaign => GetComponent<BookCampaign>();
        CanvasGroup cinematicTitleGroup, objectiveGroup;
        readonly RectTransform[] bars = new RectTransform[2];
        static readonly Color InkNight = new Color32(23,28,37,255);
        static readonly Color InkPaper = new Color32(244,231,200,255);
        static readonly Color InkOchre = new Color32(224,173,92,255);

        void BuildCampaignCinematic()
        {
            body=Panel(overlay.transform,"Story cinematic",Vector2.zero,Vector2.zero,Color.clear);
            var frame=(RectTransform)body.transform;
            frame.anchorMin=Vector2.zero;
            frame.anchorMax=Vector2.one;
            frame.offsetMin=frame.offsetMax=Vector2.zero;

            if(Campaign.SealScreen)
            {
                var screen=new GameObject("Vault screen",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                screen.transform.SetParent(frame,false);
                screen.texture=Campaign.SealScreen;
                screen.raycastTarget=false;
                var fit=screen.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectRatio=16f/9;
                fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            }
            AddCinematicBar(frame,0);
            AddCinematicBar(frame,1);
            var title=Label(frame,Campaign.StoryTitle,Vector2.zero,new Vector2(880,62),32,InkPaper);
            title.rectTransform.anchorMin=new Vector2(.065f,0);
            title.rectTransform.anchorMax=new Vector2(.935f,0);
            title.rectTransform.sizeDelta=new Vector2(0,58);
            title.textWrappingMode=TextWrappingModes.NoWrap;
            title.enableAutoSizing=true;
            title.fontSizeMin=14;
            title.fontSizeMax=31;
            title.rectTransform.anchoredPosition=new Vector2(0,36);
            cinematicTitleGroup=title.gameObject.AddComponent<CanvasGroup>();
            cinematicTitleGroup.alpha=0;
            var skipLabel=TrackedView.Active?LibraryLanguage.L("跳过演出 · 右次键","Skip · Right secondary"):
                LibraryLanguage.L("跳过演出 · Space","Skip cinematic · Space");
            var skip=Button(frame,skipLabel,Vector2.zero,new Vector2(260,44),Campaign.SkipCurrentCinematic);
            var skipRect=(RectTransform)skip.transform;
            skipRect.anchorMin=skipRect.anchorMax=Vector2.one;
            skipRect.pivot=new Vector2(1,.5f);
            skipRect.anchoredPosition=new Vector2(-24,-36);
        }

        void AddCinematicBar(RectTransform frame,float edge)
        {
            var bar=(RectTransform)Panel(frame,"Letterbox",Vector2.zero,Vector2.zero,Color.black).transform;
            bar.anchorMin=new Vector2(0,edge);
            bar.anchorMax=new Vector2(1,edge);
            bar.pivot=new Vector2(.5f,edge);
            bar.sizeDelta=new Vector2(0,72);
            bar.anchoredPosition=Vector2.zero;
            bars[(int)edge]=bar;
            bar.sizeDelta=Vector2.zero;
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
                fieldHud=Panel(canvasObject.transform,"Field objective",Vector2.zero,new Vector2(490,125),Color.clear);
                fieldHud.GetComponent<Image>().raycastTarget=false;
                var rect=(RectTransform)fieldHud.transform;
                rect.anchorMin=rect.anchorMax=new Vector2(0,1);
                rect.pivot=new Vector2(0,1);
                rect.anchoredPosition=new Vector2(34,-30);
                fieldTitle=BookLabel(fieldHud.transform,"",new Vector2(0,36),new Vector2(444,31),24,paper);
                fieldDetail=BookLabel(fieldHud.transform,"",new Vector2(0,-2),new Vector2(444,47),18,paper);
                fieldHint=BookLabel(fieldHud.transform,"",new Vector2(0,-41),new Vector2(444,23),18,brass);
                objectiveGroup=fieldHud.AddComponent<CanvasGroup>();
                objectiveGroup.blocksRaycasts=false;
                objectiveGroup.alpha=0;
                fieldTitle.color=Color.white;
                fieldTitle.fontStyle=FontStyles.Bold;
                fieldHint.color=new Color32(234,202,144,255);
                foreach(var line in new[]{fieldTitle,fieldDetail,fieldHint})
                {
                    line.alignment=TextAlignmentOptions.MidlineLeft;
                    line.outlineColor=new Color32(14,11,10,193);
                    line.outlineWidth=.13f;
                }
            }
            objectiveVisible=true;
            if (!fieldHud.activeSelf) fieldHud.SetActive(true);
            bool compact=string.IsNullOrEmpty(detail);
            ((RectTransform)fieldHud.transform).sizeDelta=new Vector2(490,compact?86:125);
            fieldTitle.rectTransform.anchoredPosition=new Vector2(0,compact?17:36);
            fieldHint.rectTransform.anchoredPosition=new Vector2(0,compact?-18:-41);
            fieldTitle.text=title;
            fieldDetail.text=detail;
            fieldHint.text=hint;
        }

        bool objectiveVisible;
        public void HideFieldObjective()
        {
            objectiveVisible=false;
        }

        void BuildPause(bool combat)
        {
            bool skip = combat && (soulbinder ? soulbinder.CanSkipFight : Encounter.CanSkipFight);
            bool mainStory = soulbinder ? SoulbinderCampaignBridge.SequentialStory : Campaign && Campaign.MainLineRun;
            int rows = combat ? (skip ? 6 : 5) : 3;
            body = Panel(overlay.transform,"Page_"+CurrentPage,Vector2.zero,new Vector2(442,198+rows*48),Color.white);
            var page = BookPanelStyle.AttachLargeCover(body.transform);
            float top = rows*24+22;
            Label(page,combat ? T("战斗暂停") : LibraryLanguage.L("暂停","Paused"),
                new Vector2(0,top),new Vector2(325,48),28,brass);
            float y=top-63;
            void Row(string title,UnityEngine.Events.UnityAction action,bool main=false)
            {
                BookButton(page,title,new Vector2(0,y),new Vector2(306,44),action,main,false);
                y-=48;
            }
            Row(combat ? T("继续战斗") : T("继续任务"),Resume,true);
            if(combat)
            {
                Row(TrackedView.Active ? LibraryLanguage.L("属性与装备","Equipment") : T("属性与装备  [I]"),()=>{equipmentFromMenu=true;ShowPage(Page.Equipment);});
                Row(T("战斗按键"),()=>ShowPage(Page.CombatControls));
            }
            Row(T("设置"),()=>ShowPage(Page.Settings));
            if(skip) Row(LibraryLanguage.L("跳过本场战斗","Skip this battle"),()=>{ Resume(); if(soulbinder) soulbinder.SkipFight(); else Encounter.SkipFight(); });
            Row(mainStory ? LibraryLanguage.L("保存退出","Save and Exit") : T("返回书页"),
                ()=>{ if(soulbinder) soulbinder.BackToMenu();
                      else if(mainStory) SaveAndExitStory();
                      else if(Campaign) Campaign.ReturnToBook(); else Encounter.ReturnToLibrary(); });
        }

        Transform BuildBookFrame(string pageName)
        {
            body=Panel(overlay.transform,pageName,Vector2.zero,BookPanelStyle.DefaultSize(BookPanelSize.Large),
                new Color(.105f,.079f,.064f));
            return BookPanelStyle.AttachLargeCover(body.transform);
        }

        void BuildCampaignBook()
        {
            var campaign=Campaign;
            var front=BuildBookFrame("Memory Archive");
            const float column=-68, width=565;
            var heading=BookLabel(front,LibraryLanguage.L("回忆档案","Memory Archive"),new Vector2(column,190),new Vector2(width,63),42,paper);
            heading.fontStyle=TMPro.FontStyles.Bold;
            BookLabel(front,LibraryLanguage.L("污染区练习 · 不改变主线","Practice · Story progress is unchanged"),new Vector2(column,134),new Vector2(width,38),19,brass);
            BookDecoration(front,"Heading rule",new Vector2(column,109),new Vector2(width,1),new Color(.34f,.281f,.211f));
            for(int i=0;i<campaign.definition.chapters.Length;i++)
            {
                int index=i;
                string chapter=T(campaign.definition.chapters[i].title).Replace(" · ","  ");
                BookButton(front,chapter,new Vector2(column,68-i*54),new Vector2(width,47),()=>campaign.StartChapter(index,false));
            }
            if(campaign.HasReport) BookButton(front,LibraryLanguage.L("查看修复报告","Read Repair Report"),new Vector2(column,-110),new Vector2(width,42),campaign.OpenReport);
            BookButton(front,T("设置"),new Vector2(-222,-190),new Vector2(215,42),()=>ShowPage(Page.Settings));
            if (MemoryLibraryFlow.CanReturnToBedroom)
                BookButton(front,LibraryLanguage.L("返回接收站","Back to receiving room"),new Vector2(40,-190),new Vector2(285,42),MemoryLibraryFlow.ReturnToBedroom);
            else if(MemoryLibraryFlow.CanReturnToMenu)
                BookButton(front,T("返回主菜单"),new Vector2(40,-190),new Vector2(285,42),MemoryLibraryFlow.ReturnToMenu);
            else
                BookButton(front,T("返回"),new Vector2(40,-190),new Vector2(285,42),HandleEscape);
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
            var face=Panel(parent,title,position,size,Color.clear);
            var fill=BookDecoration(face.transform,"Button fill",Vector2.zero,size,Color.white);
            fill.GetComponent<UnityEngine.UI.Image>().sprite=BookPanelStyle.Wash;
            var button=face.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic=fill.GetComponent<UnityEngine.UI.Image>();
            var colors=button.colors;
            colors.normalColor=new Color(.80f,.54f,.27f,primary?.16f:.015f);
            colors.highlightedColor=new Color(.97f,.69f,.34f,.48f);
            colors.selectedColor=colors.highlightedColor;
            colors.pressedColor=new Color(.62f,.28f,.15f,.54f);
            button.colors=colors;
            button.targetGraphic.canvasRenderer.SetColor(colors.normalColor);
            if(action!=null)button.onClick.AddListener(action);
            if (size.x <= 140 && LibraryLanguage.IsEnglish) left=false;
            var label=Label(face.transform,title,left?new Vector2(13,0):Vector2.zero,
                size-new Vector2(left?26:12,4),primary?22:19,primary?new Color(1,.87f,.61f):paper);
            if(parent.name=="Illustrated chapter" && position.y>0) label.color=InkNight;
            if(left)label.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            if(primary)label.fontStyle=TMPro.FontStyles.Bold;
            return button;
        }

        private SixthChimeStoryAudio storyAudio;
        internal void StopStoryAudio() { if (storyAudio) storyAudio.Stop(); }

        private CampaignDefinition.ComicPanel[] currentPages;
        private int currentPageIndex;

        private void BuildStoryPause()
        {
            body=Panel(overlay.transform,"Story pause",Vector2.zero,new Vector2(450,410),Color.white);
            var content=BookPanelStyle.AttachLargeCover(body.transform);
            BookLabel(content,LibraryLanguage.L("暂停","Paused"),new Vector2(0,158),new Vector2(360,48),30,paper);
            BookButton(content,LibraryLanguage.L("继续","Continue"),new Vector2(0,84),new Vector2(306,48),()=>ShowPage(Page.CampaignStory),true,false);
            BookButton(content,T("设置"),new Vector2(0,28),new Vector2(306,44),()=>ShowPage(Page.Settings));
            BookButton(content,LibraryLanguage.L("跳过当前演出","Skip this presentation"),new Vector2(0,-28),new Vector2(306,44),()=>
            {
                if(Campaign.CinematicPlaying){ShowPage(Page.CampaignStory);Campaign.SkipCurrentCinematic();return;}
                if(Campaign.StoryPanels?.Length>0){currentPages=Campaign.StoryPanels;currentPageIndex=currentPages.Length-1;}
                ShowPage(Page.CampaignStory);
            });
            BookButton(content,LibraryLanguage.L("保存退出","Save and Exit"),new Vector2(0,-92),new Vector2(306,44),SaveAndExitStory);
        }

        void BuildPagedCampaignComic(Transform parent, CampaignDefinition.ComicPanel[] panels)
        {
            var ink=parent.gameObject.AddComponent<ChimeStoryFrame>();
            Panel(parent,"Left keyline",new Vector2(-362,59),new Vector2(469,475),InkNight);
            Panel(parent,"Right keyline",new Vector2(239,59),new Vector2(715,475),InkNight);
            ink.Initialize();
            Panel(parent,"Dialogue ink",new Vector2(0,-278),new Vector2(1280,164),InkNight);
            var heading=Label(parent,Campaign.StoryTitle,new Vector2(-160,326),new Vector2(860,47),27,InkNight);
            heading.alignment=TextAlignmentOptions.Left;
            heading.enableAutoSizing=true;
            heading.fontSizeMin=17;heading.fontSizeMax=27;
            var speaker=Label(parent,"",new Vector2(-171,-231),new Vector2(838,32),21,InkOchre);
            speaker.alignment=TextAlignmentOptions.Left;
            speaker.fontStyle=FontStyles.Bold;
            var caption=Label(parent,"",new Vector2(-171,-293),new Vector2(838,92),26,InkPaper);
            caption.alignment=TextAlignmentOptions.TopLeft;
            caption.enableAutoSizing=true;
            caption.fontSizeMin=14;
            caption.fontSizeMax=26;
            caption.lineSpacing=4;
            var pagination=Label(parent,"",new Vector2(277,326),new Vector2(153,34),20,InkNight);
            if(!Campaign.ReturnsToBook && !Campaign.CanInvestigateHall)
                Button(parent,Campaign.MainLineRun?LibraryLanguage.L("\u4fdd\u5b58\u9000\u51fa","Save and Exit"):T("\u8fd4\u56de\u4e66\u9875"),new Vector2(488,326),new Vector2(207,42),Campaign.MainLineRun?SaveAndExitStory:Campaign.ReturnToBook);
            if(!ReferenceEquals(currentPages,panels)){currentPages=panels;currentPageIndex=0;}
            int page = Mathf.Clamp(currentPageIndex,0,panels.Length-1);
            UnityEngine.UI.Button previous = null;
            UnityEngine.UI.Button advance = null;
            UnityEngine.UI.Button investigate = null;

            void DisplayPage()
            {
                currentPageIndex=page;
                var panel = panels[page];
                if (!storyAudio) storyAudio = gameObject.AddComponent<SixthChimeStoryAudio>();
                storyAudio.Show(panel);
                ink.Show(Campaign.definition,panel,page,storyAudio);
                speaker.text = T(panel.speaker);
                caption.text = T(panel.caption);
                pagination.text = (page + 1) + " / " + panels.Length;
                previous.gameObject.SetActive(page > 0);
                if (investigate) investigate.gameObject.SetActive(page == panels.Length - 1);
                advance.GetComponentInChildren<TMP_Text>().text =
                    page == panels.Length - 1 ? Campaign.ContinueLabel : T("下一格");
            }

            previous = Button(parent, T("上一格"), new Vector2(424,-318), new Vector2(326,45), () =>
            {
                page--;
                DisplayPage();
            });
            advance = BookButton(parent, T("下一格"), new Vector2(424,-249), new Vector2(326,56), () =>
            {
                if (page == panels.Length - 1)
                {
                    Campaign.ContinueStory();
                    return;
                }
                page++;
                DisplayPage();
            }, true, false);
            if (Campaign.CanInvestigateHall) investigate = BookButton(parent, LibraryLanguage.L("先调查大厅", "Explore the Hall"), new Vector2(488,326), new Vector2(207,42), Campaign.InvestigateHall);
            DisplayPage();
        }

        void BuildCampaignStory(Transform p)
        {
            if(!Campaign)return;
            var title=BookLabel(p,Campaign.StoryTitle,new Vector2(12,183),new Vector2(764,52),36,paper);
            title.fontStyle=TMPro.FontStyles.Bold;
            var story=BookLabel(p,Campaign.StoryText,new Vector2(12,-7),new Vector2(764,238),24,paper);
            story.alignment=TMPro.TextAlignmentOptions.TopLeft;
            story.lineSpacing=6;
            story.paragraphSpacing=12;
            story.enableAutoSizing=true;
            story.fontSizeMin=19;
            story.fontSizeMax=24;
            if(Campaign.ReturnsToBook)
                Button(p,Campaign.ContinueLabel,new Vector2(0,-172),new Vector2(270,46),Campaign.CompleteEnding);
            else
            {
                BookButton(p,Campaign.ContinueLabel,new Vector2(246,-172),new Vector2(272,46),()=>Campaign.ContinueStory(),true,false);
                if (Campaign.CanInvestigateHall) BookButton(p, LibraryLanguage.L("先调查大厅", "Explore the Hall"), new Vector2(-252,-172), new Vector2(232,46), Campaign.InvestigateHall);
                else Button(p, Campaign.MainLineRun ? LibraryLanguage.L("保存退出", "Save and Exit") : T("返回书页"), new Vector2(-252,-172), new Vector2(232,46), Campaign.MainLineRun ? MemoryLibraryFlow.ReturnToMenu : Campaign.ReturnToBook);
            }
            if(!Campaign.MainLineRun && Campaign.ContinueLabel==T("查阅维护手册"))
                Button(p,T("浏览共享档案"),new Vector2(0,-219),new Vector2(260,39),Campaign.OpenSharedArchive);
            footer.text="";
        }
        void BuildCampaignResult(Transform p)
        {
            bool won=Encounter.CurrentState==BossEncounter.State.Won;
            Label(p,won?(Encounter.FightSkipped?T("已跳过战斗"):T("本章战斗完成")):T("本次挑战失败"),new Vector2(0,120),new Vector2(820,60),34,brass);
            Label(p,T(Campaign.Chapter.title)+"\n"+(won?T("修复小组发来了进度。翻到下一页。"):T("观察预警，格挡和侧移；重试会恢复生命与场地。")),new Vector2(0,30),new Vector2(840,110),23,paper);
            if(won)Button(p,Campaign.Sequential?T("查看战后记录"):T("查看战后剧情"),new Vector2(0,-68),new Vector2(440,48),()=>Campaign.AdvanceAfterVictory());
            Button(p,T("重试本关"),new Vector2(-180,-140),new Vector2(270,46),()=>Encounter.Retry());
            Button(p,Campaign.MainLineRun ? LibraryLanguage.L("退出到标题","Exit to title") : T("返回书页"),new Vector2(180,-140),new Vector2(270,46),Campaign.MainLineRun ? MemoryLibraryFlow.ReturnToMenu : Campaign.ReturnToBook);
            footer.text=T("第 ")+(Campaign.ChapterIndex+1)+T(" 章 / 3");
        }
    }
}
