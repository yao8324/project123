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
            Button(frame,LibraryLanguage.L("跳过演出", "Skip cinematic"),new Vector2(0,-300),new Vector2(230,42),Campaign.SkipCurrentCinematic);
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
                fieldHud=BookPanel(canvasObject.transform,"Field objective",Vector2.zero,BookPanelSize.Medium);
                fieldHud.GetComponent<Image>().raycastTarget=false;
                var rect=(RectTransform)fieldHud.transform;
                rect.anchorMin=rect.anchorMax=new Vector2(0,1);
                rect.pivot=new Vector2(0,1);
                rect.anchoredPosition=new Vector2(34,-30);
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
            BuildMainPause(page, false);
        }

        private void SaveAndReturnToTitle()
        {
            if (MemoryLibraryFlow.TryReturnToMenu()) return;
            if (footer) footer.text = LibraryLanguage.L("保存失败。旧检查点保留，请重试。", "Save failed. The previous checkpoint is retained. Please retry.");
        }

        void BuildMainPause(Transform page, bool combat)
        {
            BookLabel(page,LibraryLanguage.L("暂停","Paused"),new Vector2(0,150),new Vector2(650,48),36,paper);
            if (StorySlots.Running != null) BookLabel(page,StorySlots.Describe(StorySlots.Running),new Vector2(0,100),new Vector2(650,38),22,brass);
            BookButton(page,LibraryLanguage.L("继续","Continue"),new Vector2(0,52),new Vector2(360,48),Resume,true,false);
            BookButton(page,LibraryLanguage.L("设置","Settings"),new Vector2(0,-7),new Vector2(360,42),()=>ShowPage(Page.Settings),false,false);
            if (combat && Encounter.CanSkipCurrentFight)
                BookButton(page,LibraryLanguage.L("跳过本场战斗","Skip this fight"),new Vector2(0,-65),new Vector2(360,42),()=>Encounter.RequestSkip(),false,false);
            BookButton(page,LibraryLanguage.L("保存并返回标题","Save and return to title"),new Vector2(0,-138),new Vector2(360,48),SaveAndReturnToTitle,false,false);
        }

        void BuildStoryPause(Transform page)
        {
            BookLabel(page,LibraryLanguage.L("暂停","Paused"),new Vector2(0,150),new Vector2(650,48),36,paper);
            BookButton(page,LibraryLanguage.L("继续","Continue"),new Vector2(0,64),new Vector2(360,48),()=>ShowPage(Page.CampaignStory),true,false);
            BookButton(page,LibraryLanguage.L("跳过本段演出","Skip this sequence"),new Vector2(0,0),new Vector2(360,48),SkipStoryPresentation,false,false);
            BookButton(page,LibraryLanguage.L("设置","Settings"),new Vector2(0,-62),new Vector2(360,42),()=>ShowPage(Page.Settings),false,false);
            BookButton(page,LibraryLanguage.L("保存并返回标题","Save and return to title"),new Vector2(0,-130),new Vector2(360,46),SaveAndReturnToTitle,false,false);
        }

        void SkipStoryPresentation()
        {
            if (Campaign.CinematicPlaying) { Campaign.SkipCurrentCinematic(); return; }
            if (Campaign.StoryPanels?.Length > 0) { currentComic = Campaign.StoryPanels; comicPage = currentComic.Length - 1; }
            ShowPage(Page.CampaignStory);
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
            var face=Panel(parent,title,position,size,BookPanelStyle.Toolbar);
            var fill=BookDecoration(face.transform,"Button fill",Vector2.zero,size,Color.white);
            BookPanelStyle.Attach(face.transform,BookPanelSize.Small);
            var button=face.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic=fill.GetComponent<UnityEngine.UI.Image>();
            var colors=button.colors;
            colors.normalColor=primary?new Color(.68f,.53f,.32f):BookPanelStyle.Toolbar;
            colors.highlightedColor=primary?new Color(.80f,.64f,.40f):BookPanelStyle.Hover;
            colors.selectedColor=colors.highlightedColor;
            colors.pressedColor=primary?new Color(.58f,.455f,.28f):BookPanelStyle.Pressed;
            button.colors=colors;
            if(action!=null)button.onClick.AddListener(action);
            if (size.x <= 140 && LibraryLanguage.IsEnglish) left=false;
            var label=Label(face.transform,title,left?new Vector2(13,0):Vector2.zero,
                size-new Vector2(left?26:12,4),primary?25:19,primary?new Color(.118f,.087f,.057f):paper);
            if(left)label.alignment=TMPro.TextAlignmentOptions.MidlineLeft;
            if(primary)label.fontStyle=TMPro.FontStyles.Bold;
            return button;
        }

        void BuildCampaignComic(Transform parent, CampaignDefinition.ComicPanel[] panels)
        {
            var contents=new GameObject[panels.Length];
            var frames=new CampaignBookCover[panels.Length];
            for(int i=0;i<panels.Length;i++)
            {
                var panel=panels[i];
                float x=(i-(panels.Length-1)*.5f)*292;
                var border=Panel(parent,"Comic frame "+i,new Vector2(x,1),new Vector2(278,288),BookPanelStyle.Surface);
                frames[i]=BookPanelStyle.Attach(border.transform,BookPanelSize.Small);
                var inset=Panel(border.transform,"Comic art and caption",Vector2.zero,new Vector2(268,278),BookPanelStyle.Toolbar);
                contents[i]=inset;
                var art=new GameObject("Comic illustration",typeof(RectTransform),typeof(RawImage));
                art.transform.SetParent(inset.transform,false);
                var rect=(RectTransform)art.transform;
                rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);
                rect.sizeDelta=new Vector2(268,180);
                rect.anchoredPosition=new Vector2(0,44);
                var image=art.GetComponent<RawImage>();
                image.texture=panel.sheet;
                image.raycastTarget=false;
                image.uvRect = ComicUv(panel, 268f / 180f);

                var caption=BookPanel(inset.transform,"Comic caption",new Vector2(0,-92),BookPanelSize.Small,new Vector2(268,92));
                bool hasSpeaker=!string.IsNullOrEmpty(panel.speaker);
                if(hasSpeaker)
                {
                    var name=Label(caption.transform,T(panel.speaker),new Vector2(0,32),new Vector2(240,16),14,brass);
                    name.alignment=TextAlignmentOptions.Left;
                }
                var text=Label(caption.transform,T(panel.caption),new Vector2(0,hasSpeaker?-10:0),
                    new Vector2(240,hasSpeaker?60:80),17,paper);
                text.alignment=hasSpeaker?TextAlignmentOptions.TopLeft:TextAlignmentOptions.MidlineLeft;
                text.enableAutoSizing=true;
                text.fontSizeMin=LibraryLanguage.IsEnglish?11:14;
                text.fontSizeMax=17;
                contents[i].SetActive(i==0);
                frames[i].color=i==0?brass:BookPanelStyle.Tooling * .55f;
            }

            int revealed=1;
            string finalLabel=Campaign.ContinueLabel;
            Button advance=null;
            advance=Button(parent,panels.Length>1?T("下一格"):finalLabel,new Vector2(180,-176),new Vector2(270,46),()=>
            {
                if(revealed>=contents.Length){Campaign.ContinueStory();return;}
                frames[revealed-1].color=new Color(.43f,.34f,.25f);
                contents[revealed].SetActive(true);
                frames[revealed++].color=brass;
                if(revealed==contents.Length)advance.GetComponentInChildren<TMP_Text>().text=finalLabel;
            });
        }

        static Rect ComicUv(CampaignDefinition.ComicPanel panel, float artAspect)
        {
            if (panel.fullImage && panel.sheet)
            {
                float sourceAspect = (float)panel.sheet.width / panel.sheet.height;
                float cropWidth = Mathf.Min(1, artAspect / sourceAspect);
                float cropHeight = Mathf.Min(1, sourceAspect / artAspect);
                return new Rect((1 - cropWidth) * .5f, (1 - cropHeight) * .5f, cropWidth, cropHeight);
            }

            const float tileWidth = .5f;
            float visibleHeight = tileWidth / artAspect;
            return new Rect((panel.frame % 2) * tileWidth + .001f,
                (1 - panel.frame / 2) * tileWidth + (tileWidth - visibleHeight) * .5f +
                panel.verticalCropOffset, tileWidth - .002f, visibleHeight);
        }

        private SixthChimeStoryAudio storyAudio;
        private CampaignDefinition.ComicPanel[] currentComic;
        private int comicPage;
        internal void StopStoryAudio() { if (storyAudio) storyAudio.Stop(); }

        void BuildPagedCampaignComic(Transform parent, CampaignDefinition.ComicPanel[] panels)
        {
            var matte = BookPanel(parent, "Comic page frame", new Vector2(-153, 1), BookPanelSize.Small, new Vector2(500, 306));
            var art = new GameObject("Comic page illustration", typeof(RectTransform), typeof(RawImage));
            art.transform.SetParent(matte.transform, false);
            var rect = (RectTransform)art.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(492, 298);
            var image = art.GetComponent<RawImage>();
            image.raycastTarget = false;
            var sheet = BookPanel(parent, "Comic dialogue page", new Vector2(263, 1), BookPanelSize.Medium,
                new Vector2(290, 306));
            var textColor = paper;
            var speaker = Label(sheet.transform, "", new Vector2(0, 112), new Vector2(242, 29), 18, textColor);
            speaker.alignment = TextAlignmentOptions.Left;
            speaker.fontStyle = FontStyles.Bold;
            var caption = Label(sheet.transform, "", new Vector2(0, 14), new Vector2(242, 160), 22, textColor);
            caption.alignment = TextAlignmentOptions.TopLeft;
            caption.enableAutoSizing = true;
            caption.fontSizeMin = LibraryLanguage.IsEnglish ? 14 : 17;
            caption.fontSizeMax = 22;
            var pagination = Label(sheet.transform, "", new Vector2(-54, -115), new Vector2(135, 29), 16, textColor);
            if (!ReferenceEquals(currentComic, panels)) { currentComic = panels; comicPage = 0; }
            int page = Mathf.Clamp(comicPage,0,panels.Length-1);
            UnityEngine.UI.Button previous = null;
            UnityEngine.UI.Button advance = null;
            UnityEngine.UI.Button investigate = null;

            void DisplayPage()
            {
                comicPage = page;
                var panel = panels[page];
                if (!storyAudio) storyAudio = gameObject.AddComponent<SixthChimeStoryAudio>();
                storyAudio.Show(panel);
                image.texture = panel.sheet;
                image.uvRect = ComicUv(panel, 492f / 298f);
                speaker.text = T(panel.speaker);
                caption.text = T(panel.caption);
                pagination.text = (page + 1) + " / " + panels.Length;
                previous.gameObject.SetActive(page > 0);
                if (investigate) investigate.gameObject.SetActive(page == panels.Length - 1);
                advance.GetComponentInChildren<TMP_Text>().text =
                    page == panels.Length - 1 ? Campaign.ContinueLabel : T("下一格");
            }

            previous = Button(sheet.transform, T("上一格"), new Vector2(70, -115), new Vector2(92, 34), () =>
            {
                page--;
                DisplayPage();
            });
            advance = BookButton(parent, T("下一格"), new Vector2(246, -176), new Vector2(270, 46), () =>
            {
                if (page == panels.Length - 1)
                {
                    Campaign.ContinueStory();
                    return;
                }
                page++;
                DisplayPage();
            }, true, false);
            if (Campaign.CanInvestigateHall) investigate = BookButton(parent, LibraryLanguage.L("先调查大厅", "Explore the Hall"), new Vector2(-190,-176), new Vector2(270,46), Campaign.InvestigateHall);
            DisplayPage();
        }

        void BuildCampaignStory(Transform p)
        {
            if(!Campaign)return;
            var title=BookLabel(p,Campaign.StoryTitle,new Vector2(12,183),new Vector2(764,52),36,paper);
            title.fontStyle=TMPro.FontStyles.Bold;
            if(Campaign.StoryPanels!=null && Campaign.StoryPanels.Length>0)
            {
                if (Campaign.UsesPagedComic) BuildPagedCampaignComic(p, Campaign.StoryPanels);
                else BuildCampaignComic(p, Campaign.StoryPanels);
                if (!Campaign.MainLineRun && !Campaign.ReturnsToBook && !Campaign.CanInvestigateHall)
                    Button(p, Campaign.MainLineRun ? LibraryLanguage.L("保存退出", "Save and Exit") : T("返回书页"), new Vector2(-180,-176), new Vector2(270,46), Campaign.MainLineRun ? MemoryLibraryFlow.ReturnToMenu : Campaign.ReturnToBook);
                footer.text="";
                return;
            }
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
                else if (!Campaign.MainLineRun) Button(p, T("返回书页"), new Vector2(-252,-172), new Vector2(232,46), Campaign.ReturnToBook);
            }
            if(!Campaign.MainLineRun && Campaign.ContinueLabel==T("查阅维护手册"))
                Button(p,T("浏览共享档案"),new Vector2(0,-219),new Vector2(260,39),Campaign.OpenSharedArchive);
            footer.text="";
        }
        void BuildCampaignResult(Transform p)
        {
            bool won=Encounter.CurrentState==BossEncounter.State.Won;
            if(Campaign.MainLineRun)
            {
                Label(p,won ? LibraryLanguage.L("战后记录","After the battle") : LibraryLanguage.L("IRIS：我还在。","IRIS: I am still here."),new Vector2(0,120),new Vector2(820,60),34,brass);
                if(won) BookButton(p,LibraryLanguage.L("查看战后记录","Continue"),new Vector2(0,-15),new Vector2(360,52),()=>Campaign.AdvanceAfterVictory(),true,false);
                else BookButton(p,LibraryLanguage.L("重试","Retry"),new Vector2(0,-15),new Vector2(360,52),Encounter.Retry,true,false);
                BookButton(p,LibraryLanguage.L("保存并返回标题","Save and return to title"),new Vector2(0,-95),new Vector2(360,46),SaveAndReturnToTitle,false,false);
                return;
            }
            Label(p,won?(Encounter.FightSkipped?T("已跳过战斗"):T("本章战斗完成")):T("本次挑战失败"),new Vector2(0,120),new Vector2(820,60),34,brass);
            if(won)Button(p,T("查看战后记录"),new Vector2(0,-68),new Vector2(440,48),()=>Campaign.AdvanceAfterVictory());
            Button(p,T("重试本关"),new Vector2(-180,-140),new Vector2(270,46),()=>Encounter.Retry());
            Button(p,T("返回书页"),new Vector2(180,-140),new Vector2(270,46),Campaign.ReturnToBook);
        }

    }
}
