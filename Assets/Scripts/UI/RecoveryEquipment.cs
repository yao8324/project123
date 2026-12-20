using static ArcaneArchive.Core.RiftText;
using ArcaneArchive.Player;
using ArcaneArchive.Core;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ArcaneArchive.UI
{
    public sealed partial class RecoveryMenu
    {
        [SerializeField] private ArcaneArchive.Soulbinder.SoulbinderLevel soulbinder;
        bool equipmentFromMenu;
        public void ToggleEquipment()
        {
            if(soulbinder ? soulbinder.IsFinished : Encounter && Encounter.IsFinished)return;
            if(CurrentPage==Page.Equipment){if(equipmentFromMenu)Open();else Resume();return;}
            equipmentFromMenu=IsOpen;ShowPage(Page.Equipment);
        }
        void BuildEquipment(Transform parent)
        {
            var melee=GetComponent<PlayerMelee>();
            if(!melee || !melee.loadout){Label(parent,T("尚未装备剑盾"),Vector2.zero,new Vector2(800,50),28,paper);return;}
            var data=melee.loadout;
            var combat=GetComponent<PlayerCombat>();
            var encounter=combat.Encounter;
            var definition=soulbinder?soulbinder.Definition:Encounter.Definition;
            Label(parent,T("行者档案"),new Vector2(-262,165),new Vector2(330,45),30,brass);
            Label(parent,T("逆誓剑  /  缄眼盾"),new Vector2(-262,126),new Vector2(340,32),18,paper);
            var preview=new GameObject("EquipmentPreview",typeof(RectTransform),typeof(RawImage));preview.transform.SetParent(parent,false);
            var rect=(RectTransform)preview.transform;rect.sizeDelta=new Vector2(330,320);rect.anchoredPosition=new Vector2(-262,-54);
            preview.AddComponent<EquipmentPreview>().Initialize(data);
            Label(parent,TrackedView.Active ? LibraryLanguage.L("右摇杆旋转，查看装备正背面","Turn with right stick") : T("拖动模型查看正背面"),new Vector2(-262,-229),new Vector2(330,24),14,new Color(.72f,.67f,.58f));
            float health=encounter?.IsActive==true?combat.Health:definition.playerHealth;
            EquipmentText(parent,T("生命"),health.ToString("F0")+" / "+definition.playerHealth,165);
            EquipmentText(parent,T("体力"),melee.Stamina.ToString("F0")+" / "+data.maxStamina,129);
            EquipmentText(parent,T("防御"),T("共用体力 / 耗尽破防"),93);
            EquipmentText(parent,T("剑伤 / 斩距"),data.lightDamage+" / "+data.lightReach.ToString("F1")+T(" 米"),57);
            Label(parent,T("近战技艺"),new Vector2(155,8),new Vector2(480,34),23,brass);
            for(int i=0;i<4;i++)
            {
                var skill=data.skills[i];float y=-37-i*42;
                string key = TrackedView.Active ? i switch
                {
                    0 => LibraryLanguage.L("上","Up"), 1 => LibraryLanguage.L("右","Right"),
                    2 => LibraryLanguage.L("下","Down"), _ => LibraryLanguage.L("左","Left")
                } : (i+1).ToString();
                var title=Label(parent,key+"  "+T(skill.title),new Vector2(42,y),new Vector2(222,34),19,paper);title.alignment=TextAlignmentOptions.Left;
                if (TrackedView.Active) { title.fontSizeMin=14;title.fontSizeMax=19;title.enableAutoSizing=true; }
                var values=Label(parent,skill.damage+T(" 伤害   ")+T("冷却")+" "+skill.cooldown+"s",new Vector2(275,y),new Vector2(236,34),16,new Color(.78f,.73f,.65f));values.alignment=TextAlignmentOptions.Right;
                var line=Panel(parent,"SkillRule",new Vector2(155,y-19),new Vector2(480,1),new Color(brass.r,brass.g,brass.b,.22f));
                line.GetComponent<Image>().raycastTarget=false;
            }
            Label(parent,TrackedView.Active ? LibraryLanguage.L("左扳机连斩 · 右握把持盾 / 弹反 / 吞印","Left trigger to strike · Right grip to guard") : T("左键连斩 · 右键持盾 / 弹反 / 吞印"),new Vector2(155,-216),new Vector2(485,28),17,paper);
            footer.text=TrackedView.Active ? LibraryLanguage.L("左握把配合右摇杆选择技能 · 右次键返回","Left grip + right stick for skills · Right secondary to return") : T("I 关闭档案  ·  Esc 返回  ·  查看期间暂停角色与战斗");
        }
        void EquipmentText(Transform parent,string title,string value,float y)
        {
            var left=Label(parent,title,new Vector2(20,y),new Vector2(210,30),19,new Color(.76f,.70f,.59f));left.alignment=TextAlignmentOptions.Left;
            var right=Label(parent,value,new Vector2(270,y),new Vector2(260,30),21,paper);right.alignment=TextAlignmentOptions.Right;
            Panel(parent,"AttributeRule",new Vector2(155,y-18),new Vector2(480,1),new Color(brass.r,brass.g,brass.b,.23f));
        }
    }
}
