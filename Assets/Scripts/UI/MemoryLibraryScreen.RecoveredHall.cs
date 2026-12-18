using ArcaneArchive.Core;
using ArcaneArchive.Visuals;
using TMPro;
using UnityEngine;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private GameObject restoredHall;
        private Transform registerDesk;
        private Material registerSurface;
        private bool inRestoredHall, foyerSettings;
        private float galleryFarClip;
        private bool galleryOcclusion;
        private Color galleryBackground;
        private CameraClearFlags galleryClearFlags;

        // The recovered main hall uses the battle scene's actual render and collision exports.
        // The existing searchable library is its new exhibition wing, opened by the registration desk.
        private bool InstallRecoveredHall()
        {
            var architecture=Resources.Load<GameObject>("WorldMerge/CampaignHall");
            var collision=Resources.Load<GameObject>("WorldMerge/CampaignHallCollision");
            if(!architecture || !collision || !arrival) return false;
            restoredHall=new GameObject("Recovered main hall");
            restoredHall.transform.position=new Vector3(0,0,130);
            var geometry=Instantiate(architecture,restoredHall.transform);
            geometry.name="Restored campaign hall architecture";
            ChimeHallLandmarks.RestoreAppearance(geometry.transform,0);
            Instantiate(collision,restoredHall.transform).name="Authored campaign collision";
            ChimeHallLandmarks.Create(restoredHall.transform,0,"06:01",true);
            BuildRegisterDesk();
            Physics.SyncTransforms();
            if(!player.TryReturnToSpawn(restoredHall.transform.TransformPoint(new Vector3(0,.05f,7.8f)),Quaternion.Euler(0,180,0)))
            {
                Destroy(restoredHall);
                restoredHall=null;
                Debug.LogWarning("[The Sixth Chime] Restored hall entrance is not walkable.");
                return false;
            }
            galleryFarClip=view.farClipPlane;
            galleryOcclusion=view.useOcclusionCulling;
            galleryBackground=view.backgroundColor;
            galleryClearFlags=view.clearFlags;
            // The restored hall is placed outside the visitor scene's baked occlusion volume.
            view.useOcclusionCulling=false;
            view.clearFlags=CameraClearFlags.SolidColor;
            view.backgroundColor=new Color(.65f,.70f,.73f);
            view.farClipPlane=48;
            inRestoredHall=true;
            return true;
        }

        private void BuildRegisterDesk()
        {
            registerDesk=new GameObject("Recovered registration desk").transform;
            registerDesk.SetParent(restoredHall.transform,false);
            registerDesk.localPosition=new Vector3(0,.02f,5.25f);
            registerSurface=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            registerSurface.color=new Color(.37f,.24f,.13f);
            void Part(string label,Vector3 position,Vector3 size,bool solid)
            {
                var part=GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.name=label;
                part.transform.SetParent(registerDesk,false);
                part.transform.localPosition=position;
                part.transform.localScale=size;
                part.GetComponent<MeshRenderer>().sharedMaterial=registerSurface;
                if(!solid)Destroy(part.GetComponent<Collider>());
            }
            Part("Register legs",new Vector3(0,.45f,0),new Vector3(.92f,.9f,.53f),true);
            Part("Register tabletop",new Vector3(0,.95f,0),new Vector3(1.16f,.12f,.68f),true);
            Part("Register plaque",new Vector3(0,1.18f,-.12f),new Vector3(.76f,.34f,.04f),false);
            var sign=new GameObject("Register inscription",typeof(TextMeshPro));
            sign.transform.SetParent(registerDesk,false);
            sign.transform.localPosition=new Vector3(0,1.18f,-.085f);
            sign.transform.localRotation=Quaternion.Euler(0,180,0);
            sign.transform.localScale=Vector3.one*.11f;
            var text=sign.GetComponent<TMP_Text>();
            text.font=font;
            text.fontSize=3.3f;
            text.rectTransform.sizeDelta=new Vector2(7,2.9f);
            text.alignment=TextAlignmentOptions.Center;
            text.color=new Color(.98f,.86f,.59f);
            text.text=L("入馆登记","REGISTER");
        }

        private void RestoredHallInput()
        {
            if(!registerDesk)return;
            Vector3 focus=registerDesk.position+Vector3.up*1.15f;
            Vector3 delta=focus-view.transform.position;
            bool reachable=delta.magnitude<2.5f && Vector3.Angle(view.transform.forward,delta)<35f;
            if(reachable && Physics.Linecast(view.transform.position,focus,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                reachable=hit.transform.IsChildOf(registerDesk);
            if(reachable)
            {
                recoveredPrompt=false;
                SetPrompt("["+player.Bindings.Display("Interact")+"] "+L("入馆登记","Register"));
                if(player.Bindings.InteractAction.WasPressedThisFrame())ShowFoyerRegister();
            }
            else if(recoveredPrompt && Time.unscaledTime<recoveredPromptUntil)
                SetPrompt(L("IRIS：欢迎回来。登记台就在门前。","IRIS: Welcome back. The register is beside the gate."));
            else
            {
                recoveredPrompt=false;
                SetPrompt("");
            }
        }

        private void ShowFoyerRegister()
        {
            OpenPanel(new Vector2(630,415));
            Label(card,"Register",L("入馆登记","Visitor register"),0,153,530,52,32,Ink,true);
            Rule(card,0,109,520);
            ActionButton(card,L("接续《纸桥》","Continue Paper Bridge"),0,51,488,64,StartPractice,Tone.Main,Symbol.Book,24);
            ActionButton(card,L("其他馆藏","Other collections"),0,-22,488,54,ShowFoyerCollections,Tone.Soft,Symbol.Library,22);
            ActionButton(card,L("返回大厅","Return to hall"),0,-130,250,48,CloseCard,Tone.Plain,Symbol.Left,19);
        }

        private void ShowFoyerCollections()
        {
            OpenPanel(new Vector2(630,415));
            Label(card,"Collections",L("其他馆藏","Other collections"),0,153,530,52,32,Ink,true);
            Rule(card,0,109,520);
            ActionButton(card,L("我的馆藏","My library"),0,51,488,64,ShowPersonalRegister,Tone.Main,Symbol.Folder,24);
            ActionButton(card,L("浏览示例","Browse samples"),0,-22,488,54,LoadIslandTour,Tone.Soft,Symbol.Book,22);
            ActionButton(card,L("返回登记","Back to register"),0,-130,250,48,ShowFoyerRegister,Tone.Plain,Symbol.Left,19);
        }

        private void ShowFoyerPause()
        {
            OpenPanel(new Vector2(530,390));
            Label(card,"Paused",L("暂停","Paused"),0,132,435,50,32,Ink,true);
            ActionButton(card,L("继续","Continue"),0,65,390,55,CloseCard,Tone.Main,Symbol.Right,23);
            ActionButton(card,L("设置","Settings"),0,-4,390,50,()=>{foyerSettings=true;ShowLanguageSettings();},Tone.Soft,Symbol.Settings,21);
            ActionButton(card,L("保存并返回标题","Save and return to title"),0,-75,390,50,MemoryLibraryFlow.ReturnToMenu,Tone.Soft,Symbol.Left,20);
        }

        private void EnterExhibitionWing()
        {
            if(!inRestoredHall || !arrival)return;
            if(!player.TryReturnToSpawn(arrival.position,Quaternion.identity))
            {
                Debug.LogWarning("[The Sixth Chime] Exhibition wing entrance unavailable; staying in the restored hall.");
                return;
            }
            inRestoredHall=false;
            view.farClipPlane=galleryFarClip;
            view.useOcclusionCulling=galleryOcclusion;
            view.backgroundColor=galleryBackground;
            view.clearFlags=galleryClearFlags;
            restoredHall.SetActive(false);
            recoveredPrompt=false;
            SetPrompt("");
        }
    }
}
