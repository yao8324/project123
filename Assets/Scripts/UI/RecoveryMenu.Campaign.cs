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
            BookLabel(page,T("任务暂停"),new Vector2(0,150),new Vector2(650,48),36,paper);
            BookLabel(page,Campaign.FieldObjective,new Vector2(0,95),new Vector2(650,38),24,brass);
            BookLabel(page,Campaign.FieldDetail,new Vector2(0,37),new Vector2(650,65),22,paper);
            BookButton(page,T("继续任务"),new Vector2(0,-66),new Vector2(360,48),Resume,true,false);
            BookButton(page,T("设置"),new Vector2(0,-190),new Vector2(360,42),()=>ShowPage(Page.Settings),false,false);
            BookButton(page,T("结束任务并返回书页"),new Vector2(0,-132),new Vector2(360,42),Campaign.ReturnToBook,false,false);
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
            var front=BuildBookFrame("Campaign book");
            const float column=-68, width=565;
            int split=campaign.definition.book.title.IndexOf('/');
            string title=split>=0?campaign.definition.book.title.Substring(0,split).TrimEnd():campaign.definition.book.title;
            var heading=BookLabel(front,T(title),new Vector2(column,190),new Vector2(width,63),49,paper);
            heading.fontStyle=TMPro.FontStyles.Bold;
            var subtitle=BookLabel(front,LibraryLanguage.IsEnglish ? "WATCHTOWER ARCHIVE" : "RIFTWATCH",new Vector2(column,143),new Vector2(width,28),20,new Color(.73f,.65f,.53f));
            subtitle.characterSpacing=4;
            BookDecoration(front,"Heading rule",new Vector2(column,117),new Vector2(width,1),new Color(.34f,.281f,.211f));

            BookButton(front,T("开始故事"),new Vector2(column,77),new Vector2(width,51),()=>campaign.StartChapter(0,true),true);
            BookLabel(front,T("单章练习"),new Vector2(column,29),new Vector2(width,25),19,new Color(.77f,.699f,.593f));
            for(int i=0;i<campaign.definition.chapters.Length;i++)
            {
                int index=i;
                string chapter=T(campaign.definition.chapters[i].title).Replace(" · ","  ");
                BookButton(front,chapter,new Vector2(column,-8-i*48),new Vector2(width,40),()=>campaign.StartChapter(index,false));
            }

            BookButton(front,T("在线档案馆"),new Vector2(-285,-181),new Vector2(130,37),campaign.OpenSharedArchive);
            if(campaign.HasReport)
                BookButton(front,T("查看修复报告"),new Vector2(-142,-181),new Vector2(135,37),campaign.OpenReport);
            if (MemoryLibraryFlow.CanReturnToBedroom)
                BookButton(front,T("返回房间"),new Vector2(9,-181),new Vector2(112,37),MemoryLibraryFlow.ReturnToBedroom);
            else if(MemoryLibraryFlow.CanReturnToMenu)
                BookButton(front,T("返回主菜单"),new Vector2(9,-181),new Vector2(118,37),MemoryLibraryFlow.ReturnToMenu);
            else if(CurrentPage==Page.Menu)
                BookButton(front,T("退出游戏"),new Vector2(9,-181),new Vector2(112,37),()=>ShowPage(Page.Exit));
            BookButton(front,T("记忆上传阵"),new Vector2(150,-181),new Vector2(135,37),BeginArchiveExploration);
            BookButton(front,T("检索馆藏"),new Vector2(294,-181),new Vector2(120,37),()=>ShowPage(Page.Search));
            BookButton(front,T("设置"),new Vector2(-285,-229),new Vector2(130,37),()=>ShowPage(Page.Settings));
            BookButton(front,T("返回"),new Vector2(294,-229),new Vector2(119,37),HandleEscape);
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
            int page = 0;
            UnityEngine.UI.Button previous = null;
            UnityEngine.UI.Button advance = null;

            void DisplayPage()
            {
                var panel = panels[page];
                image.texture = panel.sheet;
                image.uvRect = ComicUv(panel, 492f / 298f);
                speaker.text = T(panel.speaker);
                caption.text = T(panel.caption);
                pagination.text = (page + 1) + " / " + panels.Length;
                previous.gameObject.SetActive(page > 0);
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
                if(!Campaign.ReturnsToBook)Button(p,T("返回书页"),new Vector2(-180,-176),new Vector2(270,46),Campaign.ReturnToBook);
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
                Button(p,T("返回书页"),new Vector2(-252,-172),new Vector2(232,46),Campaign.ReturnToBook);
            }
            if(Campaign.ContinueLabel==T("查阅维护手册"))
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
            Button(p,T("返回书页"),new Vector2(180,-140),new Vector2(270,46),Campaign.ReturnToBook);
            footer.text=T("第 ")+(Campaign.ChapterIndex+1)+T(" 章 / 3");
        }
    }
}
