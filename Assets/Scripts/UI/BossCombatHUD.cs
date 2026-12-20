using static ArcaneArchive.Core.RiftText;
using ArcaneArchive.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed class BossCombatHUD : MonoBehaviour
    {
        private IPlayerCombatEncounter encounter;
        private ArcaneArchive.Player.PlayerCombat combat;
        private GameObject root;
        private TMP_FontAsset font;
        private SkillCooldownBadge[] skillBadges;
        private Image staminaFill;
        private TMP_Text staminaText;
        private ArcaneArchive.Player.PlayerMelee melee;
        private TMP_Text bossName, life, power, instruction, message,staminaStatus;
        private Image bossFill, playerFill, hurt, hurtLeft, hurtRight;
        private Image entryFade, narrativeBackdrop;
        private TMP_Text narrative;
        private Sprite barSprite;
        private float hurtAt = -10;
        private static readonly Color Gold = new Color(.74f, .60f, .33f);
        private static readonly Color Paper = new Color(.94f, .90f, .81f);
        public void Initialize(IPlayerCombatEncounter owner, ArcaneArchive.Player.PlayerCombat playerCombat, TMP_FontAsset typeface)
        {
            encounter = owner; combat = playerCombat; font = typeface;melee=GetComponent<ArcaneArchive.Player.PlayerMelee>();
            barSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),new Vector2(.5f,.5f));
            root = new GameObject("BossCombatHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = .5f;
            TrackedSurface.Attach(canvas,owner.View);
            bossName = Text("", new Vector2(.5f, 1), new Vector2(0, -38), new Vector2(700, 34), 24, Gold);
            bossFill = Bar(new Vector2(.5f, 1), new Vector2(0, -68), new Vector2(660, 9), Gold);
            playerFill = Bar(new Vector2(0, 0), new Vector2(154, 91), new Vector2(230, 9), new Color(.64f, .25f, .25f));
            life = Text("", new Vector2(0, 0), new Vector2(154, 114), new Vector2(270, 28), 18, Paper);
            staminaStatus=Text("",new Vector2(0,0),new Vector2(154,17),new Vector2(300,23),13,Paper);
            power = Text("", new Vector2(1, 0), new Vector2(-185, 72), new Vector2(330, 50), 18, Paper);
            instruction = Text("", new Vector2(.5f, 0), new Vector2(0, 26), new Vector2(700, 30), 16, Paper);
            message = Text("", new Vector2(.5f, 1), new Vector2(0, -112), new Vector2(900, 40), 21, Paper);
            message.enableAutoSizing = true;
            message.fontSizeMin = 14;
            message.fontSizeMax = 21;
            bool firstBattle=owner is ArcaneArchive.Soulbinder.SoulbinderLevel;
            narrativeBackdrop=Box("Combat narrative backdrop",new Vector2(.5f,0),new Vector2(0,207),new Vector2(firstBattle?560:1040,firstBattle?72:64),BookPanelStyle.Surface);
            BookPanelStyle.Attach(narrativeBackdrop.transform, BookPanelSize.Medium);
            narrative=Text("",new Vector2(.5f,0),new Vector2(0,207),new Vector2(firstBattle?540:1000,60),firstBattle?18:19,Paper);
            staminaFill=Bar(new Vector2(0,0),new Vector2(154,39),new Vector2(230,9),new Color(.36f,.67f,.50f));
            staminaText=Text("",new Vector2(0,0),new Vector2(154,62),new Vector2(300,28),17,Paper);
            skillBadges=new SkillCooldownBadge[4];
            for(int i=0;i<4;i++)
            {
                var slot=new GameObject("Melee skill "+(i+1),typeof(RectTransform),typeof(SkillCooldownBadge));
                slot.transform.SetParent(root.transform,false);
                var rect=(RectTransform)slot.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,0);
                rect.sizeDelta=new Vector2(100,110);rect.anchoredPosition=new Vector2((i-1.5f)*112,101);
                skillBadges[i]=slot.GetComponent<SkillCooldownBadge>();
                if(melee && melee.loadout)skillBadges[i].Initialize(melee.loadout.skills[i],i+1,font,melee.loadout.skillTimerRing);
            }
            if (TrackedView.Active) TrackedLayout();
            hurt = Box("HurtEdge", new Vector2(.5f, 0), new Vector2(0, 4), new Vector2(1280, 8), Color.clear);
            hurtLeft=Box("Injury left",new Vector2(0,.5f),new Vector2(4,0),new Vector2(8,2000),Color.clear);
            hurtRight=Box("Injury right",new Vector2(1,.5f),new Vector2(-4,0),new Vector2(8,2000),Color.clear);
            entryFade=Box("EntryFade",new Vector2(.5f,.5f),Vector2.zero,Vector2.zero,Color.black);
            var fadeRect=entryFade.rectTransform;fadeRect.anchorMin=Vector2.zero;fadeRect.anchorMax=Vector2.one;fadeRect.offsetMin=fadeRect.offsetMax=Vector2.zero;
        }
        // Keep vitals above the tracked sword hand and outside the central warning area.
        // The four badges mirror the stick directions used to trigger each skill.
        void TrackedLayout()
        {
            void Move(RectTransform rect,float x,float y)
            {
                rect.anchorMin=rect.anchorMax=Vector2.one*.5f;
                rect.anchoredPosition=new Vector2(x,y);
            }
            const float left = -482;
            void MoveBar(Image fill,float y)
            {
                int i=fill.transform.GetSiblingIndex();
                Move((RectTransform)root.transform.GetChild(i-1),left,y);
                Move(fill.rectTransform,left,y);
            }
            Move(life.rectTransform,left,238);
            MoveBar(playerFill,215);
            Move(staminaText.rectTransform,left,185);
            MoveBar(staminaFill,161);
            Move(staminaStatus.rectTransform,left,133);
            Move(power.rectTransform,left,88);
            var paper = Box("Vital signs",Vector2.one*.5f,new Vector2(left,159),new Vector2(276,216),new Color(.064f,.046f,.051f,.73f));
            paper.transform.SetAsFirstSibling();
            BookPanelStyle.Attach(paper.transform,BookPanelSize.Small);
            var titleWash = Box("Name wash",Vector2.one*.5f,new Vector2(0,322),new Vector2(581,43),new Color(.06f,.04f,.035f,.75f));
            titleWash.sprite = BookPanelStyle.Wash;
            titleWash.transform.SetAsFirstSibling();
            Move(instruction.rectTransform,0,120);
            Move(narrativeBackdrop.rectTransform,0,68);
            Move(narrative.rectTransform,0,68);
            narrativeBackdrop.rectTransform.sizeDelta=new Vector2(660,66);
            narrative.rectTransform.sizeDelta=new Vector2(638,60);
            narrative.enableAutoSizing=true;
            narrative.fontSizeMin=14;
            narrative.fontSizeMax=narrative.fontSize;
            life.fontSize=staminaText.fontSize=21;
            staminaStatus.fontSize=16;
            staminaStatus.rectTransform.sizeDelta = new Vector2(254,35);
            staminaStatus.fontSizeMin=13;
            staminaStatus.fontSizeMax=16;
            staminaStatus.enableAutoSizing=true;
            instruction.fontSize=19;
            message.rectTransform.sizeDelta=new Vector2(678,54);
            Move((RectTransform)skillBadges[0].transform,522,286);
            Move((RectTransform)skillBadges[1].transform,587,166);
            Move((RectTransform)skillBadges[2].transform,522,46);
            Move((RectTransform)skillBadges[3].transform,457,166);
        }

        public void Refresh()
        {
            if (!root || encounter==null || !combat) return;
            root.SetActive(!encounter.IsPaused && !encounter.IsFinished);
            entryFade.color=new Color(0,0,0,Mathf.Clamp01(1-encounter.BattleTime/.45f));
            bossName.text = T(encounter.DisplayName);
            bossFill.fillAmount = encounter.BossHealth / encounter.MaxBossHealth;
            playerFill.fillAmount = combat.Health / encounter.Definition.playerHealth;
            staminaStatus.text=melee && melee.Exhausted?T("体力耗尽  ")+melee.ExhaustionRemaining.ToString("F1")+"s":combat.GuardBroken?T("破防  ")+combat.GuardBreakRemaining.ToString("F1")+"s":combat.GuardNeedsRelease?T("松开防御键 · 重新格挡"):combat.Guarding?T("格挡中 · 持续消耗体力"):T("技能只需冷却，不消耗体力");
            life.text = T("生命  ") + Mathf.CeilToInt(combat.Health) + " / " + encounter.Definition.playerHealth;
            var b = GetComponent<LibraryInputBindings>();
            string absorb = b ? b.Display("Absorb") : T("右键");
            string fire = b ? b.Display("Attack") : T("左键");
            power.text = T("封印力量  ") + Mathf.RoundToInt(combat.Power) + T("%\n吞印  ") +
                (combat.AbsorbCooldown > 0 ? combat.AbsorbCooldown.ToString("F1") + "s" : T("就绪"));
            instruction.text = TrackedView.Active
                ? LibraryLanguage.L("左扳机挥剑    右握把格挡    左握把与右摇杆施放技能","Left trigger · attack     Right grip · guard     Left grip + right stick · skills")
                : (b ? b.Display("Sprint") : "Shift") + T(" 突进    ") + fire + T(" 连斩    ") + absorb + T(" 举盾    I 装备    Esc 暂停");
            if(melee && melee.loadout)
            {
                staminaFill.fillAmount=melee.Stamina/melee.loadout.maxStamina;
                staminaFill.color=melee.Exhausted || combat.GuardBroken || melee.Stamina<24?new Color(.9f,.28f,.18f):combat.Guarding?Gold:new Color(.36f,.67f,.50f);
                staminaText.text=T("体力  ")+Mathf.CeilToInt(melee.Stamina)+" / "+melee.loadout.maxStamina;
                for(int i=0;i<4;i++)
                {
                    var skill=melee.loadout.skills[i];float cooldown=melee.Cooldown(i);
                    skillBadges[i].Refresh(cooldown,skill.cooldown,encounter.BattleTime);
                }
            }
            string caption=encounter.CombatNarrative;
            narrative.text=encounter is BossEncounter ? T(caption) ?? "" : caption;
            bool hasNarrative=!string.IsNullOrEmpty(narrative.text);
            narrative.gameObject.SetActive(hasNarrative);narrativeBackdrop.gameObject.SetActive(hasNarrative);
            message.text = T(encounter.Message) ?? "";
            bool showHints=BossPresentationSettings.ShowHints;
            message.gameObject.SetActive(showHints);
            bool volley = encounter is ArcaneArchive.Soulbinder.SoulbinderLevel first && first.MagicCharging;
            if (volley) message.text = ArcaneArchive.Core.LibraryLanguage.L("魔法齐射 · 向侧面闪避","Magic volley · Dodge sideways");
            var opponent=encounter as BossEncounter;
            bool phase=opponent && opponent.CurrentState==BossEncounter.State.PhaseBreak;
            bool danger=volley || (opponent && opponent.CurrentState==BossEncounter.State.Telegraph);
            message.color=phase?Gold:danger?new Color(1,.68f,.32f):Paper;
            message.fontStyle=phase||danger?FontStyles.Bold:FontStyles.Normal;
            float pulse=phase && !WorldMergeSettings.ReducedMotion?Mathf.Sin(encounter.BattleTime*5)*.035f+.055f:0;
            message.transform.localScale=Vector3.one*(1+pulse);
            bossFill.color=phase?new Color(1,.8f,.43f):Gold;
            instruction.alpha=1-Mathf.SmoothStep(0,1,(encounter.BattleTime-11)/2);
            instruction.gameObject.SetActive(showHints && !danger && !phase && instruction.alpha>0);
            if(!showHints && !(melee && melee.Exhausted) && !combat.GuardBroken)staminaStatus.text="";
            hurt.color = hurtLeft.color = hurtRight.color = new Color(.85f,.15f,.12f,.62f*Mathf.Clamp01(1-(Time.unscaledTime-hurtAt)/.42f));
        }
        public void Hurt() => hurtAt = Time.unscaledTime;
        public void Hide() { if (root) root.SetActive(false); }
        private Image Bar(Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            Box("BarBackground", anchor, pos, size + new Vector2(4, 4), new Color(.12f, .09f, .12f, .95f));
            var fill = Box("BarFill", anchor, pos, size, color);
            fill.sprite = barSprite;
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0;
            return fill;
        }
        private Image Box(string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(root.transform, false);
            var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = anchor; rect.sizeDelta = size; rect.anchoredPosition = pos;
            var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false; return image;
        }
        private TMP_Text Text(string value, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)); go.transform.SetParent(root.transform, false);
            var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = anchor; rect.sizeDelta = size; rect.anchoredPosition = pos;
            var text = go.GetComponent<TextMeshProUGUI>(); text.font = font; text.text = value; text.fontSize = fontSize;
            text.color = color; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false; text.extraPadding = true; return text;
        }
        private void OnDestroy() { if (root) Destroy(root); if(barSprite) Destroy(barSprite); }
    }
}
