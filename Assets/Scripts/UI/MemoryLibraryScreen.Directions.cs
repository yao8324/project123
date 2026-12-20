using static ArcaneArchive.Core.LibraryLanguage;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private readonly List<Vector3> trail = new();
        private ArchiveNavigator nav;
        private Transform veil, horizon, runway;
        private Material floorGlow;
        private Material mist, gate, pathInk;
        private RectTransform overlay, compass, cue, toast, marker, markerPlate;
        private TMP_Text heading, detail, caption, toastText, mapTitle, focusTag;
        private bool mapHidden;
        private float nextRoute, revealAt = -1, unlockTime, goalDistance;
        private Vector3 routeOrigin;
        private Stop currentStop;
        private int currentFile;
        private Vector3 focal, approach;
        private Texture2D radar;
        private const int MapSize = 192;
        private readonly Color32[] pixels = new Color32[MapSize * MapSize];
        private static readonly Color32 MapInk = new(12, 42, 36, 253);
        private static readonly Color32 MapPath = new(42, 91, 77, 255);
        private static readonly Color32 MapTarget = new(255, 225, 158, 255);

        private void RefreshFloor(bool open, float formerEdge)
        {
            if (!overlay) CreateDirections();
            nav=new ArchiveNavigator(arrival.parent, stair);
            if (iris) iris.gameObject.SetActive(false);
            float offset = .92f;
            horizon.position=new Vector3(0,3.44f,dock.position.z+entranceWall.position.z+offset);
            veil.gameObject.SetActive(open && !reducedMotion);
            veil.position=new Vector3(0,3.44f,formerEdge+offset);
            gate.SetFloat("_Open",0);
            expandedWing = open;
            runway.gameObject.SetActive(false);
            HideStardust();
            if (open)
            {
                float length=veil.position.z-horizon.position.z;
                runway.localScale=new Vector3(3.45f,length,1);
                runway.SetPositionAndRotation(new Vector3(0,.016f,veil.position.z-length*.5f),Quaternion.Euler(90,0,0));
                floorGlow.SetFloat("_Runway",length);
                floorGlow.SetFloat("_Reveal",reducedMotion?1:0);
            }
            revealAt=-1;
            unlockTime=Time.unscaledTime;
            nextRoute=0;
        }

        private Transform FogPlane(string name,Material mat)
        {
            var plane=GameObject.CreatePrimitive(PrimitiveType.Quad);
            plane.name=name;
            plane.GetComponent<Collider>().enabled=false;
            plane.GetComponent<MeshRenderer>().sharedMaterial=mat;
            plane.transform.SetParent(arrival.parent,true);
            plane.transform.localScale=new Vector3(13.62f,7.15f,1);
            return plane.transform;
        }

        private void CreateDirections()
        {
            InstallDocent();
            mist=new Material(Resources.Load<Shader>(ArchiveResources+"Mist"));
            gate=new Material(mist);
            horizon=FogPlane("Unopened archive",mist);
            veil=FogPlane("Opening archive",gate);
            pathInk=new Material(Resources.Load<Shader>(ArchiveResources+"Guide"));
            floorGlow=new Material(pathInk);
            runway=FogPlane("Gallery light strips",floorGlow);
            CreateStardust();
            overlay=Area(canvas,"Visitor guidance",Vector2.zero,Vector2.zero);
            overlay.anchorMin=Vector2.zero; overlay.anchorMax=Vector2.one;
            overlay.gameObject.AddComponent<CanvasGroup>().blocksRaycasts=false;
            overlay.SetAsFirstSibling();
            cue = Box(overlay, "Guide step", 199, -82, 348, 114, Sheet);
            cue.anchorMin = cue.anchorMax = new Vector2(0, 1);
            Grain(cue);
            Rule(cue, 0, 13, 306);
            Icon(cue, Symbol.Route, -144, 30, 19, Pine);
            caption = Label(cue, "Directions", "", 21, 30, 287, 26, 14, Teal, true);
            heading = Label(cue, "Destination", "", 1, -3, 306, 32, 20, Ink, true);
            detail = Label(cue, "Action", "", 1, -32, 306, 28, 16, Muted);
            SingleLine(caption, 12);
            SingleLine(heading, 16);
            SingleLine(detail, 13);

            compass = Area(overlay, "Floor map", new Vector2(-107, -100), new Vector2(150, 150));
            compass.anchorMin = compass.anchorMax = Vector2.one;
            radar = new Texture2D(MapSize, MapSize, TextureFormat.RGBA32, false) { name = "Archive plan", wrapMode = TextureWrapMode.Clamp };
            compass.gameObject.AddComponent<RawImage>().texture = radar;
            var legend = Box(compass, "Map legend", 0, -96, 150, 31, Sheet);
            mapTitle = Label(legend, "Floor", "", 0, 0, 140, 29, 14, Ink, true, TextAlignmentOptions.Center);
            Label(compass, "North", "N", 0, 59, 22, 22, 13, Color.white, true, TextAlignmentOptions.Center);
            toast = Box(overlay, "Intake notice", 0, -52, 480, 48, Sheet);
            toast.anchorMin = toast.anchorMax = new Vector2(.5f, 1);
            Grain(toast);
            Rivet(toast, -225, 13);
            Rivet(toast, 225, 13);
            toastText = Label(toast, "Message", "", 0, 0, 426, 43, 17, Teal, true, TextAlignmentOptions.Center);
            SingleLine(toastText);
            marker = Area(overlay, "Location", Vector2.zero, new Vector2(152, 36));
            markerPlate = Box(marker, "Plaque", 0, 0, 152, 36, Pine, true);
            Box(markerPlate, "Gold inlay", 0, -15, 125, 1, MapTarget);
            focusTag = Label(marker, "Tag", "", 0, 0, 138, 31, 15, MapTarget, true, TextAlignmentOptions.Center);
            SingleLine(focusTag, 12);
        }

        private void LateUpdate()
        {
            if (spatial && !modal && !handlingBook && !farewellPlaying) PositionPanel(true);
            if (mode!=Mode.Visitor) return;
            AnimateEyes();
            FloatBook();
            if(bookSpace)FollowBookAnchor();
            if (farewellPlaying) return;
            if (heldBook && bookCamera.enabled) FitReadingView();
            if (card && !reducedMotion && !heldBook)
            {
                float p=Ease(Mathf.Clamp01((Time.unscaledTime-panelTime)/.14f));
                card.localScale=Vector3.one*Mathf.Lerp(.968f,1,p);
            }
            if(!overlay) return;
            bool show=!modal && !handlingBook && !seated && !seatMoving;
            overlay.gameObject.SetActive(show && !cleanShot);
            if (show) { UpdateMist(); UpdateWingStory(); }
            bool guiding = show && !cleanShot && guided && destination != Stop.None;
            runway.gameObject.SetActive(expandedWing && guiding);
            if (!show || cleanShot)
            {
                HideStardust();
                if (iris && farewellDone && seated && guided && !cleanShot && !handlingBook && !modal)
                    SitWithIris();
                else AnimateDocent(false);
                return;
            }
            compass.gameObject.SetActive(!mapHidden);
            bool active=destination!=Stop.None;
            cue.gameObject.SetActive(active);
            toast.gameObject.SetActive(Time.unscaledTime < noticeUntil);
            if(toast.gameObject.activeSelf)
            {
                toastText.text=notice;
                float slide=reducedMotion?0:Mathf.Max(0,noticeUntil-Time.unscaledTime-5.18f);
                toast.anchoredPosition=new Vector2(0,-50-slide*54);
            }
            bool refresh = Time.unscaledTime >= nextRoute || currentStop != destination ||
                currentFile != highlightedBook || (routeOrigin - player.transform.position).sqrMagnitude > .17f;
            if (refresh)
            {
                nextRoute=Time.unscaledTime+.10f;
                routeOrigin=player.transform.position;
                currentStop=destination;
                currentFile=highlightedBook;
                RebuildTrail();
                if(!mapHidden) PaintRadar();
            }
            UpdateMarker();
            if (guiding && (refresh || beginDeparture || !iris || !iris.gameObject.activeSelf ||
                Time.unscaledTime - departure < 1f)) ChooseGuideSpot();
            AnimateDocent(guiding);
            if (spatial && guiding && trail.Count>1)
                ArcaneArchive.Core.TrackedAimGuide.Route(view,trail,TrailPoint);
            if (guiding && trail.Count > 1 && !followingPlayer) DrawStardust();
            else HideStardust();
        }

        private void UpdateMist()
        {
            mist.SetFloat("_Motion",reducedMotion?0:1);
            gate.SetFloat("_Motion",reducedMotion?0:1);
            if(!veil.gameObject.activeSelf)return;
            float now=Time.unscaledTime;
            var here=player.transform.position;
            float distance=here.z-veil.position.z;
            if(revealAt<0 && (distance<4.8f || now-unlockTime>18f))revealAt=now;
            if(revealAt<0)return;
            float blend=Mathf.Max((now-revealAt)/1.95f,1-Mathf.Clamp01(distance/3.15f));
            gate.SetFloat("_Open",Ease(blend));
            floorGlow.SetFloat("_Reveal",reducedMotion?1:Ease(blend));
            if(blend>=1 || reducedMotion)veil.gameObject.SetActive(false);
        }

        // The polyline already interpolates the two endpoints of each stair flight.
        private Vector3 TrailPoint(Vector3 p) => p + Vector3.up * (nav.OnStair(p) ? .152f : .043f);

        private void RebuildTrail()
        {
            trail.Clear();
            if(destination==Stop.None)return;
            var here=player.transform.position;
            string label;
            if(destination==Stop.Shelf && highlightedBook>=0)
            {
                int i=highlightedBook;
                focal=bookObjects[i].transform.position;
                approach=focal-Vector3.forward*1.35f;
                approach.y=focal.y>nav.Upper?nav.Upper:0;
                label=BookTitle(i);
                focusTag.text=addresses[i];
                detail.text=addresses[i]+(spatial ? L("   ·   右扳机取书", "   ·   Right trigger to read") : L("   ·   左键取书", "   ·   Click to read"));
            }
            else
            {
                bool chairGoal=destination==Stop.Lounge;
                focal=(chairGoal?lounge:terminal).bounds.center;
                approach=focal+(chairGoal?new Vector3(-1.3f,0,1.1f):Vector3.back*1.37f);
                approach.y=0;
                label=chairGoal?L("到红沙发坐下阅读", "Sit in the red chair"):L("前往馆藏电脑", "Go to the library PC");
                focusTag.text=chairGoal?L("阅读角", "Lounge"):L("馆藏电脑", "Library PC");
                detail.text=chairGoal?spatial ? L("右扳机坐下，继续读上一本书","Right trigger to sit and resume reading.") : L("左键坐下，继续读上一本书", "Click to sit and resume reading."):practice && books.Length==3 ?
                    L("在电脑选择「加入《纸桥》」", "Choose Add Paper Bridge."):spatial ? L("右扳机使用，添加或检索文档","Right trigger to add or find files.") : L("左键使用，添加或检索文档", "Click to add or find a file.");
            }
            if (directBridge && destination == Stop.Lounge)
                detail.text=L("坐下读完《纸桥》的最后一页","Read the last page of Paper Bridge");
            if (destination == Stop.Terminal && Registering)
            {
                label = L("前往登记桌", "Go to registration");
                focusTag.text = L("登记桌", "Registration");
                detail.text = spatial ? L("指向电脑，扣动右扳机登记","Aim at the PC and press the right trigger") : L("对准桌上电脑，左键登记", "Click the computer to register");
            }
            else if (destination == Stop.Terminal && personalRoute)
                detail.text = L("UTF-8 · TXT / Markdown · 每份 ≤ 256 KB", "UTF-8 · TXT / Markdown · 256 KB max");
            bool loungeTag = destination == Stop.Lounge;
            if (markerPlate.gameObject.activeSelf == loungeTag)
            {
                markerPlate.gameObject.SetActive(!loungeTag);
                focusTag.color = loungeTag ? new Color32(255, 211, 99, 255) : MapTarget;
                focusTag.outlineColor = new Color32(71, 41, 16, 255);
                focusTag.outlineWidth = loungeTag ? .16f : 0;
            }
            heading.text=label;
            nav.Build(here,approach,trail);
            goalDistance=0;
            for(int i=1;i<trail.Count;i++)goalDistance+=Vector3.Distance(trail[i-1],trail[i]);
            bool up=approach.y>here.y+1.4f;
            bool down=approach.y<here.y-1.4f;
            var facingDirection=spatial?Vector3.ProjectOnPlane(view.transform.forward,Vector3.up).normalized:player.transform.forward;
            bool turnBack = Vector3.Dot((trail[Mathf.Min(1,trail.Count-1)]-here).normalized,facingDirection)<-.33f;
            string where=up?L("上楼", "Go up"):down?L("下楼", "Go down"):goalDistance<.85f?L("已抵达", "Arrived"):
                turnBack?L("请转身", "Turn back"):guided || spatial ? L("跟随路径", "Follow the trail") : L("查看地图", "Check map");
            string stage = directBridge ? L("IRIS  /  最后一页","IRIS  /  Last page") : guided ? L("IRIS  /  导览", "IRIS  /  Tour") : L("定位", "Route");
            caption.text=$"{stage}  ·  {where}  ·  {goalDistance:0.0} m";
            if (destination==Stop.Shelf && guided && veil.gameObject.activeSelf && revealAt<0)
                detail.text=turnBack?L("回头跟我来，靠近雾幕即可开通。", "Turn around and walk to the mist."):L("跟我靠近雾幕，看看新展廊。", "Follow me through the mist.");
        }

        private void UpdateMarker()
        {
            if(destination==Stop.Terminal && !Registering)
            {
                marker.gameObject.SetActive(false);
                return;
            }
            var screen=view.WorldToViewportPoint(focal+Vector3.up*.60f);
            bool visible=destination!=Stop.None && screen.z>.02f && screen.x>.09f && screen.x<.91f &&
                screen.y>.18f && screen.y<.87f && goalDistance<10 &&
                (destination!=Stop.Shelf || highlightedBook>=0);
            if(visible && Physics.Linecast(view.transform.position,focal,out var hit,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
                visible=destination switch {
                    Stop.Shelf => bookTargets.TryGetValue(hit.collider,out int i) && i==highlightedBook,
                    Stop.Terminal => hit.collider==terminal,
                    Stop.Lounge => hit.collider==lounge,
                    _ => false };
            marker.gameObject.SetActive(visible);
            if (!visible && guided && destination != Stop.None && (screen.z <= 0 || screen.x < .09f || screen.x > .91f))
            {
                bool right = (screen.x >= .5f) == (screen.z > 0);
                marker.gameObject.SetActive(true);
                marker.anchorMin = marker.anchorMax = new Vector2(right ? .91f : .09f, .48f);
                marker.anchoredPosition = Vector2.zero;
                focusTag.text = right ? L("向右转  →", "Turn right  →") : L("←  向左转", "←  Turn left");
            }
            if(visible)
            {
                focusTag.text = destination == Stop.Shelf ? addresses[highlightedBook] :
                    destination == Stop.Lounge ? L("阅读角","Lounge") : Registering ? L("登记桌","Registration") : L("馆藏电脑","Library PC");
                marker.anchorMin=marker.anchorMax=new Vector2(screen.x,screen.y);
                marker.anchoredPosition=Vector2.up*(reducedMotion?0:3*Mathf.Sin(Time.unscaledTime*3));
            }
        }

        private void PaintRadar()
        {
            const int c=MapSize/2;
            const float scale=9;
            var here=player.transform.position;
            int f=here.y>nav.Upper*.5f?1:0;
            for(int y=-c;y<c;y++)for(int x=-c;x<c;x++)
            {
                int rr=x*x+y*y;
                var point=here+new Vector3(x/scale,0,y/scale);
                    pixels[(y + c) * MapSize + x + c] = rr > 9025 ? new Color32(0, 0, 0, 0) : rr > 8649 ? new Color32(252, 252, 246, 255) :
                        nav.OnStair(point) ? new Color32(115, 146, 121, 255) : nav.Walkable(point, f) ? MapPath : MapInk;
            }
            void Dot(Vector3 pos,int r,Color32 color,bool clamp=false)
            {
                Vector2 d=new Vector2(pos.x-here.x,pos.z-here.z)*scale;
                if(d.magnitude>85){ if(!clamp)return; d=d.normalized*85; }
                int ax=c+Mathf.RoundToInt(d.x), ay=c+Mathf.RoundToInt(d.y);
                for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++)
                    if(x*x+y*y<=r*r)pixels[(ay+y)*MapSize+ax+x]=color;
            }
            if(f==0)
            {
                float boundary=veil.gameObject.activeSelf ? veil.position.z : horizon.position.z;
                for(int j=-22;j<=22;j++)
                    Dot(new Vector3(.245f*j,0,boundary+.12f*Mathf.Sin(j)),1,new Color32(171,184,149,240));
                Dot(terminal.bounds.center,5,new Color32(71,238,230,255));
                Dot(lounge.bounds.center,5,new Color32(255,109,92,255));
            }
            for(int i=0;i<books.Length;i++)
            {
                var pos=bookObjects[i].transform.position;
                if((pos.y>nav.Upper?1:0)==f)Dot(pos,2,books[i].markdown?AmberTab:CyanTab);
            }
            for(int i=1;guided && i<trail.Count;i++)
            {
                if ((trail[i-1].y>nav.Upper*.5f?1:0)!=f) break;
                float length=Vector3.Distance(trail[i-1],trail[i]);
                for(float step=0;step<length;step+=.18f)
                    Dot(Vector3.Lerp(trail[i - 1], trail[i], step / length), 2, MapTarget);
            }
            if(trail.Count>0)
            {
                Vector3 target=approach;
                if((approach.y>nav.Upper*.5f?1:0)!=f)target=stair.position;
                Vector3 direction=Vector3.ProjectOnPlane(target-here,Vector3.up);
                if (direction.magnitude*scale>85)
                {
                    Vector3 axis=direction.normalized;
                    for(int n=0;n<10;n++)
                    {
                        var p=here+axis*((85-n)/scale);
                        Dot(p,Mathf.Min(5,n/2+1),MapTarget);
                    }
                }
                else { Dot(target,7,MapInk,true); Dot(target,5,MapTarget,true); }
            }
            for(int y=-6;y<=10;y++)for(int x=-5;x<=5;x++)
                if(Mathf.Abs(x)<=(10-y)*.36f && y>=-3-Mathf.Abs(x)*.5f)
                    Dot(here+(player.transform.forward*y+player.transform.right*x)/scale,1,Color.white);
            radar.SetPixels32(pixels); radar.Apply(false);
            int gallery = Mathf.Max(0,Mathf.CeilToInt((dock.position.z-here.z)/6));
            mapTitle.text=nav.OnStair(here)?L("楼梯  /  STAIRS", "Stairs"):gallery>0?(IsEnglish ? $"Wing {gallery:00}   ·   M" : $"展廊  {gallery:00}   ·   M"):
                (IsEnglish ? $"Hall 0{f}   ·   M" : $"主馆  0{f}   ·   M");
        }

        private void DisposeDirections()
        {
            if (dustMesh) Destroy(dustMesh);
            if (radar) Destroy(radar);
            if (mist) Destroy(mist);
            if (gate) Destroy(gate);
            if (pathInk) Destroy(pathInk);
            if (floorGlow) Destroy(floorGlow);
        }
    }
}
