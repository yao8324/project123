using ArcaneArchive.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    // The spread owns only its presentation. Story progression stays with BookCampaign.
    public sealed class ChimeStoryFrame : MonoBehaviour
    {
        const string Folder="WorldMerge/InkStory/";
        RawImage left,right,detail;
        RectTransform page;
        CanvasGroup detailGroup;
        Texture open,closed,quiet,noise,pen,tap;
        bool knocking,portrait;
        float start;
        Rect baseUv;
        int number;

        RawImage PanelAt(string label,float x,float y,float w,float h)
        {
            var panel=new GameObject(label,typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            panel.transform.SetParent(transform,false);
            panel.rectTransform.anchoredPosition=new Vector2(x,y);
            panel.rectTransform.sizeDelta=new Vector2(w,h);
            panel.raycastTarget=false;
            return panel;
        }

        public void Initialize()
        {
            page=(RectTransform)transform;
            left=PanelAt("Ink insert",-362,59,460,466);
            right=PanelAt("Comic page illustration",239,59,706,466);
            detail=PanelAt("Pen and table",239,-37,706,274);
            detailGroup=detail.gameObject.AddComponent<CanvasGroup>();
            detailGroup.blocksRaycasts=false;

        }

        static Texture Plate(string name)=>Resources.Load<Texture2D>(Folder+name);
        static Rect Crop(Texture source,float ratio)
        {
            if(!source)return new Rect(0,0,1,1);
            float aspect=(float)source.width/source.height;
            float w=Mathf.Min(1,ratio/aspect),h=Mathf.Min(1,aspect/ratio);
            return new Rect((1-w)*.5f,(1-h)*.5f,w,h);
        }

        // Match the original panel identity, including when the optional coin page is omitted.
        static readonly (string left,string right)[][] Scenes={
            new[]{("clock","tower"),("anchors","quake"),("face","hall"),("signal","chief")},
            new[]{("face","door"),("signal","keeper"),("note","signal"),("signal","one"),("face","quill")},
            new[]{("anchors","anchorWell"),("signal","lever"),("quill","burnedManual")},
            new[]{("dawn","dawnDesk"),("two","saved"),("clock","home")},
            new[]{("door","anchorWell"),("signal","door")},
            new[]{("anchors","lich"),("clock","signal"),("quill","one")},
            new[]{("one","chief"),("signal","dark"),("face","door"),("signal","keeper")},
            new[]{("note","repeatedRecord"),("clock","warden"),("signal","repeatedRecord"),("face","lever")},
            new[]{("note","warden"),("signal","quake")},
            new[]{("door","lever"),("clock","pull"),("signal","chief"),("face","lever"),("note","keeper"),("quill","reports"),("signal","keeper"),("face","gateRelay")},
            new[]{("quill","coreDais"),("clock","knight"),("signal","coreDanger"),("one","door"),("signal","knight")},
            new[]{("signal","tower"),("face","hall"),("clock","lever"),("signal","chief"),("one","door")},
            new[]{("face","open"),("note","saved"),("signal","open"),("bridge","saved"),("quill","lastStroke"),("face","ledgerSigned"),("quill","gateRelay")}
        };
        static (string left,string right) Shot(CampaignDefinition story,CampaignDefinition.ComicPanel p)
        {
            int Index(CampaignDefinition.ComicPanel[] section)=>section==null?-1:System.Array.IndexOf(section,p);
            int group=0,index=Index(story.prologueComic);
            if(index<0){group=1; index=Index(story.archiveComic);}
            if(index<0){group=2; index=Index(story.manualComic);}
            if(index<0){group=3; index=Index(story.endingComic);}
            for(int i=0;i<story.chapters.Length && index<0;i++)
            {
                var ch=story.chapters[i];
                group=4+i*3; index=Index(ch.introductionComic);
                if(index<0){group++;index=Index(ch.aftermathComic);}
                if(index<0){group++;index=Index(ch.relayComic);}
            }
            if(index>=0 && group<Scenes.Length && index<Scenes[group].Length)return Scenes[group][index];
            return ("clock","hall");
        }

        SixthChimeStoryAudio sound;
        RecordInHand record;
        float penDelay;
        internal void Show(CampaignDefinition story,CampaignDefinition.ComicPanel p,int n,SixthChimeStoryAudio audio)
        {
            number=n;
            start=Time.unscaledTime;
            sound=audio;
            penDelay=audio.PenDelay;
            bool takeRecord=story.chapters.Length>0 && System.Array.IndexOf(story.chapters[0].aftermathComic,p)==2;
            if(takeRecord && !record)
            {
                var go=new GameObject("Receiving the field record",typeof(RectTransform),typeof(CanvasRenderer),typeof(RecordInHand));
                record=go.GetComponent<RecordInHand>();
                record.raycastTarget=false;
                record.rectTransform.SetParent(transform,false);
                record.rectTransform.sizeDelta=new Vector2(460,466);
            }
            if(record) record.gameObject.SetActive(takeRecord);
            var shot=Shot(story,p);
            string key=shot.left;
            portrait=key=="face";
            open=Plate(key); closed=portrait?Plate("blink"):null;
            left.texture=open;
            left.uvRect=Crop(open,460f/466);
            knocking=shot.left=="face" && shot.right=="door" && System.Array.IndexOf(story.archiveComic,p)==0;
            quiet=Plate(shot.right);
            noise=knocking?Plate("scratch"):null;
            right.texture=quiet;
            baseUv=Crop(quiet,706f/466);
            detail.gameObject.SetActive(knocking);
            if(knocking)
            {
                pen=Plate("pen");tap=Plate("tap");
                detail.texture=pen;
                detail.uvRect=Crop(pen,706f/274);
            }
            Update();
        }

        void Update()
        {
            if(!page)return;
            var bounds=((RectTransform)page.parent).rect;
            float scale=Mathf.Min(bounds.width/1280f,bounds.height/720f);
            page.localScale=Vector3.one*scale;
            float t=Time.unscaledTime-start;
            bool still=WorldMergeSettings.ReducedMotion;
            float blinkTime=(t+number*.41f)%4.4f;
            if(portrait)left.texture=!still && blinkTime>2.35f && blinkTime<2.48f ? closed : open;
            float k=still?0:Mathf.SmoothStep(0,1,t/5f);
            Vector2 size=baseUv.size*(1-.055f*k);
            right.uvRect=new Rect(baseUv.center-size*.5f,size);
            float cut=still?0:1-Mathf.SmoothStep(0,1,t/.32f);
            left.rectTransform.anchoredPosition=new Vector2(-362-3*cut,59);
            right.rectTransform.anchoredPosition=new Vector2(239+3*cut,59);
            if(record && record.gameObject.activeSelf)
            {
                float lift=still?1:Mathf.SmoothStep(0,1,t/1.1f);
                record.rectTransform.anchoredPosition=new Vector2(-362,59);
                record.Lift(lift);
            }
            if(!knocking)return;
            float beat=sound.TapTime;
            float revealTime=t-penDelay;
            right.texture=beat>=2.82f && beat<3.40f?noise:quiet;
            float strike=Mathf.Min(Mathf.Abs(beat-.07f),Mathf.Abs(beat-.55f));
            detail.texture=!still && strike<.085f ? tap:pen;
            float reveal=Mathf.SmoothStep(0,1,(revealTime+.48f)/.33f);
            detailGroup.alpha=still?1:reveal;
            detail.rectTransform.anchoredPosition=new Vector2(239,still?-37:-37-(1-reveal)*45);
        }
    }
}
