using ArcaneArchive.Core;
using ArcaneArchive.Soulbinder;
using TMPro;
using UnityEngine;
using static ArcaneArchive.Core.RiftText;

namespace ArcaneArchive.UI
{
    // The first encounter's desktop choices use IMGUI. A tracked view uses
    // this menu's existing panel styles and the same encounter callbacks.
    public sealed partial class RecoveryMenu
    {
        enum SoulPage { None, Entry, Lost, Choice, Completed }
        SoulPage soulPage;
        GameObject soulPanel;
        internal bool SoulChoiceVisible => soulPanel;
        TMP_Text soulHint;
        string lastDecision, lastFailure;
        float nextSoulHint;

        void PresentSoulbinder()
        {
            var level=soulbinder;
            bool visible=TrackedView.Active && !IsOpen && !level.DefeatPlaying;
            var page=!visible ? SoulPage.None : !level.Started ? SoulPage.Entry :
                level.Completed ? SoulPage.Completed : level.ConsoleOpen ? SoulPage.Choice :
                level.Model.Phase==EncounterPhase.Lost ? SoulPage.Lost : SoulPage.None;
            string decision=level.Record?.decision;
            string failure=level.PendingSaveError ? level.SaveError : null;
            if (soulHint) soulHint.transform.parent.gameObject.SetActive(visible && page==SoulPage.None);
            if (visible && page==SoulPage.None) RefreshSoulHint();
            if (page==soulPage && lastDecision==decision && lastFailure==failure) return;
            soulPage=page;
            lastDecision=decision;
            lastFailure=failure;
            if (soulPanel)
            {
                soulPanel.SetActive(false);
                Destroy(soulPanel);
                soulPanel=null;
            }
            if (page==SoulPage.None) return;
            string L(string zh,string en)=>LibraryLanguage.L(zh,en);
            soulPanel=BookPanel(canvasObject.transform,"Soulbinder choices",Vector2.zero,BookPanelSize.Large,
                new Vector2(790,514));
            var root=soulPanel.transform;
            var title=Label(root,"",new Vector2(0,172),new Vector2(640,56),32,brass);
            var note=Label(root,"",new Vector2(0,106),new Vector2(648,78),21,paper);
            var wide=new Vector2(474,54);
            var half=new Vector2(296,52);
            void Option(string label,float y,UnityEngine.Events.UnityAction act,bool main=false) =>
                BookButton(root,label,new Vector2(0,y),wide,act,main,false);

            if (page==SoulPage.Choice)
            {
                bool bound=decision=="Contract", rests=decision=="Contain";
                title.text=L("残留的灵魂","The remaining soul");
                note.text=bound ? L("契约已立。后续主线战斗生命降至 20% 时，灵魂会救你一次。",
                    "Bound. Once in a later story fight, at 20% HP the soul will save you.") :
                    rests ? L("灵魂已在灯中安歇。","The soul rests in the lantern.") :
                    L("让它在灯中安歇，还是与你同行？","Let it rest in the lamp, or take it with you?");
                BookButton(root,L("安置灵魂","Let it rest"),new Vector2(-155,35),half,
                    ()=>level.Choose("Contain"),rests,false);
                BookButton(root,L("缔结契约","Form a pact"),new Vector2(155,35),half,
                    ()=>level.Choose("Contract"),bound,false);
                if (failure!=null)
                {
                    var status=Label(root,T("未保存：")+failure,new Vector2(0,-29),new Vector2(648,58),18,paper);
                    status.overflowMode=TextOverflowModes.Ellipsis;
                    Button(root,T("重试保存"),new Vector2(-155,-89),half,()=>level.Save());
                    Button(root,L("不保存，继续","Continue unsaved"),new Vector2(155,-89),half,level.AllowUnsaved);
                }
                else if (bound || rests)
                    Option(SoulbinderCampaignBridge.Active ? L("发送安全信号","Send the safety signal") :
                        T("完成关卡并离场"),-71,level.ExitDemo,true);
                Option(L("暂时离开","Step away"),-157,level.ReturnToHall);
                return;
            }

            if (page==SoulPage.Entry)
            {
                title.text=T("缚魂者 · 五印同召 V3");
                note.text=T(level.Message);
                Option(T("进入大厅 · 开始完整关卡"),13,()=>level.Begin(),true);
                if (SoulbinderCampaignBridge.Active) Option(T("返回主菜单"),-55,level.BackToMenu);
                else if (level.Record!=null) Option(T("继续已保存的战后进度"),-55,level.ContinueSaved);
                Label(root,L("左扳机挥剑   ·   右握把格挡   ·   右扳机交互   ·   右次键暂停",
                    "Left trigger · attack    Right grip · guard    Right trigger · use    Right secondary · pause"),
                    new Vector2(0,-146),new Vector2(645,62),19,paper);
                return;
            }
            title.text=page==SoulPage.Lost ? T("挑战失败") : T("关卡完成");
            note.text=page==SoulPage.Lost ? T("你被军团击败 · 重试会重置锚点、军团和生命") :
                (decision=="Contract" ? T("你与灵魂建立契约。未来援助资格 ×1。") : T("你解除了敌对束缚，灵魂得到安全收容。"))
                +"\n"+(level.SaveError==null ? T("进度已保存。") : T("本次选择未保存。"));
            Option(T("重新挑战"),-14,()=>level.Begin(true),true);
            Option(T("返回主菜单"),-90,level.BackToMenu);
        }

        void RefreshSoulHint()
        {
            if (!soulHint)
            {
                var plate=Panel(canvasObject.transform,"Seals",new Vector2(0,186),new Vector2(715,45),new Color(.04f,.027f,.056f,.6f));
                plate.GetComponent<UnityEngine.UI.Image>().sprite=BookPanelStyle.Wash;
                soulHint=Label(plate.transform,"",Vector2.zero,new Vector2(680,44),19,paper);
            }
            if (Time.unscaledTime<nextSoulHint) return;
            nextSoulHint=Time.unscaledTime+.16f;
            var model=soulbinder.Model;
            string L(string zh,string en)=>LibraryLanguage.L(zh,en);
            string Crystal(int i)=>model.Anchors[i] ? ((int)model.AnchorHealth[i]).ToString() : L("已碎","broken");
            soulHint.text=model.Phase==EncounterPhase.Won
                ? soulbinder.AtConsole ? L("右扳机 · 处理灵魂契约","Right trigger · Open the console") :
                    L("跟随光线前往北侧控制台","Follow the trail to the north console")
                : model.Channel ? T("打断进度 ")+(int)model.InterruptProgress+" / 180"
                : model.Cast==Invocation.Casting ? T("群体召唤")
                : L("西侧水晶 ","West crystal ")+Crystal(0)+L("    东侧水晶 ","    East ")+Crystal(1)+L("    北侧水晶 ","    North ")+Crystal(2)
                    +"      "+T("军团 ")+model.Occupied+" / 5";
        }
    }
}
