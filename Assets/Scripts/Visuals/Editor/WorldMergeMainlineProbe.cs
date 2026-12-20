using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using ArcaneArchive.Core;
using ArcaneArchive.Player;
using ArcaneArchive.Soulbinder;
using ArcaneArchive.UI;
using ArcaneArchive.Visuals;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ArcaneArchive.Visuals.Editor
{
    // One-click end-to-end review of the unified main line: menu -> opening (skipped) -> three chapters
    // with real relay repairs -> ending -> rebirth -> recovered library. Run from a clean purify save.
    [InitializeOnLoad]
    public static class WorldMergeMainlineProbe
    {
        private const string KeyName = "WorldMergeMainlineProbe";
        private static string Cold => Environment.GetEnvironmentVariable("CHIME_COLD_STEP");
        private static string Output => Path.Combine(LibraryDataPaths.RequireIsolatedTestRoot(), "mainline-probe" + (Cold == null ? "" : "-" + int.Parse(Cold)));
        private static string LogFile => Path.Combine(Output, "mainline_log.txt");
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static bool English => Environment.GetEnvironmentVariable("CHIME_ENGLISH") == "1";
        private static string B(string zh, string en) => English ? en : zh;
        private static readonly List<string> Lines = new();
        private static readonly List<string> Errors = new();
        private static readonly Stack<IEnumerator> Stack = new Stack<IEnumerator>();
        private static Keyboard keyboard;
        private static BossTestInputScope inputScope;
        private static double deadline;
        private static bool subscribed;
        private static int listenerWarnings;
        static WorldMergeMainlineProbe() { EditorApplication.playModeStateChanged += OnPlayMode; subscribed = true; }

        private const string TrackingKey=KeyName+"Tracked";
        private static bool tracked;
        private static TrackedControls simulated;

        // Opt-in, display-only simulation. No hardware or XR loader is required.
        public static void RunTracked()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || TrackedView.Active)
                throw new InvalidOperationException("Start the tracked probe from Edit Mode without a connected XR session.");
            SessionState.SetBool(TrackingKey,true);
            try { Run(); }
            catch { SessionState.EraseBool(TrackingKey); throw; }
        }

        private static IEnumerator Choose(Button button)
        {
            if (!tracked)
            {
                button.onClick.Invoke();
                yield break;
            }
            if (!button) throw new InvalidOperationException("Expected a tracked choice.");
            string label=button.name;
            yield return WaitReal(.12f);
            var plane=button.GetComponentInParent<Canvas>().rootCanvas;
            if (plane.renderMode!=RenderMode.WorldSpace || !plane.worldCamera || !plane.worldCamera.enabled)
                throw new InvalidOperationException("No world-space surface for "+label);
            var rect=(RectTransform)button.transform;
            bool selected=false;
            void Activated()=>selected=true;
            button.onClick.AddListener(Activated);
            Vector3 origin=plane.worldCamera.transform.position;
            simulated.Pointer=new Ray(origin,rect.TransformPoint(rect.rect.center)-origin);
            for(int frame=Time.frameCount+2;Time.frameCount<frame;) yield return null;
            simulated.Select=true;
            for(int frame=Time.frameCount+3;Time.frameCount<frame;) yield return null;
            simulated=default;
            if (button) button.onClick.RemoveListener(Activated);
            Check(selected,"Tracked pointer selected "+label);
            for(int frame=Time.frameCount+2;Time.frameCount<frame;) yield return null;
        }

        public static void Run()
        {
            LibraryDataPaths.RequireIsolatedTestRoot();
            if (English) LibraryLanguage.SelectEnglish(true);
            string progressPath = WorldMergeProgress.SaveFilePath;
            if (File.Exists(progressPath))
                throw new InvalidOperationException("Mainline probe requires a fresh isolated profile; existing progress was preserved.");
            if (Directory.Exists(Output))
                throw new InvalidOperationException("Mainline probe evidence already exists; prepare a new isolated profile.");
            Directory.CreateDirectory(Output);
            File.WriteAllText(LogFile, "Partial F6 integration probe with position fixtures, UI=" + (SessionState.GetBool(TrackingKey,false) ? "simulated tracked ray" : "callbacks") + ", english=" + English + ", isolated profile: " + LibraryDataPaths.RequireIsolatedTestRoot() + "\n");
            SessionState.SetBool(KeyName, true);
            if (!subscribed)
            {
                EditorApplication.playModeStateChanged += OnPlayMode;
                subscribed = true;
            }
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(
                $"Assets/CloudMemoryLibrary/Scenes/{MemoryLibraryFlow.Menu}.unity");
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(KeyName, false) || state != PlayModeStateChange.EnteredPlayMode) return;
            tracked=SessionState.GetBool(TrackingKey,false);
            if (tracked)
            {
                simulated=default;
                TrackedView.UseTracking=true;
                TrackedView.ReadControls=_=>simulated;
            }
            Lines.Clear();
            Errors.Clear();
            listenerWarnings = 0;
            deadline = EditorApplication.timeSinceStartup + 390;
            Stack.Clear();
            Stack.Push(Cold == null || Cold == "0" ? Review() : CheckCold());
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }

        // Nested IEnumerators yielded from the review coroutine are driven here like Unity's own scheduler.
        private static bool Step()
        {
            if (Stack.Count == 0) return false;
            var top = Stack.Peek();
            if (!top.MoveNext()) { Stack.Pop(); return true; }
            var nested = top.Current as IEnumerator;
            if (nested != null) Stack.Push(nested);
            return true;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (message.IndexOf("audio listeners in the scene", StringComparison.OrdinalIgnoreCase) >= 0)
                listenerWarnings++;
            if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) &&
                !stack.Contains("UnityEditor.Search.SearchDatabase"))
                Errors.Add(message + "\n" + stack);
        }

        private static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline)
                    throw new TimeoutException("Mainline probe timed out in scene " + SceneManager.GetActiveScene().name);
                if (EditorApplication.isPaused) EditorApplication.isPaused = false;
                EditorApplication.QueuePlayerLoopUpdate();
                if (!Step()) Finish(null);
            }
            catch (Exception error) { Finish(error.GetBaseException()); }
        }

        private static void Log(string message)
        {
            Lines.Add(message);
            File.AppendAllText(LogFile, message + "\n");
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("CHECK FAILED: " + message);
            Log("PASS  " + message);
        }

        private static void Finish(Exception failure)
        {
            EditorApplication.update -= Tick;
            Stack.Clear();
            Application.logMessageReceived -= OnLog;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            inputScope?.Dispose();
            SessionState.EraseBool(KeyName);
            SessionState.EraseBool(TrackingKey);
            if (tracked)
            {
                TrackedView.ReadControls=null;
                TrackedView.UseTracking=false;
                tracked=false;
            }
            EditorSceneManager.playModeStartScene = null;
            bool passed = failure == null && Errors.Count == 0;
            var tail = new List<string>();
            if (failure != null) tail.Add("FAIL  " + failure);
            foreach (var error in Errors) tail.Add("ERROR " + error);
            tail.Add(passed ? "RESULT PASS" : "RESULT FAIL");
            foreach (var line in tail) Log(line);
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }

        private static Button FindButton(string label) =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>()?.text == label ||
                (!b.GetComponentInChildren<TMP_Text>() && b.gameObject.name == label));

        private static Button FindButtonContaining(string fragment) =>
            Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b =>
                !string.IsNullOrEmpty(fragment) && (b.GetComponentInChildren<TMP_Text>()?.text?.Contains(fragment) ?? false));

        private static IEnumerator WaitReal(float seconds)
        {
            double until = Time.realtimeSinceStartupAsDouble + seconds;
            while (Time.realtimeSinceStartupAsDouble < until) yield return null;
        }

        private static IEnumerator Shot(string name, float settle = 0.35f)
        {
            var score=GameObject.Find("Sixth Chime · Score");
            if(score)
                Log(name+" | audio: "+string.Join(", ",score.GetComponents<AudioSource>().Where(x=>x.isPlaying && x.clip)
                    .Select(x=>x.clip.name+"@"+x.timeSamples+" "+x.volume.ToString("F2"))));
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + "/" + name + ".png"));
            yield return WaitReal(settle);
        }

        private static IEnumerator Until(Func<bool> condition, string what, float timeout = 30f)
        {
            double until = Time.realtimeSinceStartupAsDouble + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartupAsDouble > until)
                    throw new TimeoutException("Timed out waiting for " + what);
                yield return null;
            }
        }

        private static void Keys(params Key[] keys) =>
            InputSystem.QueueStateEvent(Keyboard.current ?? keyboard, new KeyboardState(keys));

        private static IEnumerator Press(Key key, int holdFrames = 4)
        {
            if (tracked && key==Key.E) simulated.Select=true;
            else if (tracked && (key==Key.Escape || key==Key.Space)) simulated.Back=true;
            else Keys(key);
            for (int untilFrame = Time.frameCount + holdFrames; Time.frameCount < untilFrame;) yield return null;
            simulated=default;
            Keys();
            for (int untilFrame = Time.frameCount + 2; Time.frameCount < untilFrame;) yield return null;
        }

        private static object Flag(BookCampaign c, string field)
        {
            var f = typeof(BookCampaign).GetField(field, Private);
            return f != null ? f.GetValue(c) : null;
        }

        private static IEnumerator PlaceAtStation(BookCampaign campaign, FirstPersonController player)
        {
            Vector3 target = campaign.FieldTarget;
            Vector3 anchor = Object.FindFirstObjectByType<RecoveryMenu>().CampaignEntrance;
            Vector3 dir = Vector3.ProjectOnPlane(anchor - target, Vector3.up);
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            dir.Normalize();
            Vector3 feet = target + dir * 1.25f;
            Vector3 probe = new Vector3(feet.x, target.y + 1.2f, feet.z);
            if (Physics.Raycast(probe, Vector3.down, out var floorHit, 9f, ~0, QueryTriggerInteraction.Ignore) && floorHit.normal.y >= .75f)
                feet.y = floorHit.point.y + 0.05f;
            Vector3 look = target - feet;
            look.y = 0;
            bool placed = player.TryReturnToSpawn(feet, Quaternion.LookRotation(look));
            Log("  station at " + target.ToString("F2") + " feet " + feet.ToString("F2") + " placed=" + placed);
            yield return null;
            if (tracked)
            {
                // The fixture teleports the player facing level. Aim the simulated hand at the actual marker.
                var focus = (Vector3)typeof(BookCampaign).GetProperty("StationFocus", Private).GetValue(campaign);
                var origin = Camera.main.transform.position;
                simulated.Pointer = new Ray(origin, focus - origin);
            }
            yield return WaitReal(0.25f);
            Log("  fieldActive=" + campaign.FieldActive + " objective=" + campaign.FieldObjective + " player=" + player.transform.position.ToString("F2"));
            if (StorySlots.Running?.checkpoint == StoryCheckpoint.Relay)
            {
                var station = Object.FindFirstObjectByType<CampaignFieldStation>();
                var beacon = station ? station.transform.Find("Relay beacon") : null;
                Check(beacon, "Relay beacon present");
                bool guarded = true;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 side = Quaternion.Euler(0, i * 45f, 0) * Vector3.forward;
                    guarded &= Physics.Raycast(beacon.position + side * .65f, -side, out var hit,
                        .65f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && hit.transform.IsChildOf(station.transform);
                }
                Check(guarded, "Chapter " + (StorySlots.Running.chapter + 1) + " guards the rotating relay from eight directions");
            }
        }

        private static IEnumerator PressRelayAndCheck(BookCampaign campaign, FirstPersonController player, string tag, int expectedPollution)
        {
            yield return PlaceAtStation(campaign, player);
            yield return WaitReal(0.4f);
            yield return Shot(tag + "_station");
            yield return Press(Key.E);
            yield return Until(() => campaign.ShowingStory, tag + " relay station opens its story");
            Log(tag + ": pollution=" + WorldMergeProgress.Pollution + " expected=" + expectedPollution +
                " story=" + campaign.StoryTitle + " repairs=" + WorldMergeProgress.IsNodeSatisfied("repair1") + "/" +
                WorldMergeProgress.IsNodeSatisfied("repair2") + "/" + WorldMergeProgress.IsNodeSatisfied("repair3"));
            Check(WorldMergeProgress.Pollution == expectedPollution, tag + " lowers pollution to " + expectedPollution);
        }

        private static IEnumerator AdvanceStory(BookCampaign campaign, string tag, float settle = 0.6f)
        {
            yield return Until(() => campaign != null && campaign.ShowingStory, tag + " story panel", 20f);
            yield return Until(() => campaign == null || !campaign.CinematicPlaying, tag + " cinematic ends", 15f);
            yield return WaitReal(settle);
            var live = Object.FindFirstObjectByType<BookCampaign>();
            if (!live) { Log(tag + ": campaign gone"); yield break; }
            yield return Shot(tag + "_first_page", .2f);
            if(tag=="m4_archive_panel" && Environment.GetEnvironmentVariable("CHIME_KNOCK_PREVIEW")=="1")
            {
                var pen=GameObject.Find("Pen and table");
                Check(pen!=null,"Physical knock insert is present");
                yield return Until(()=>pen.GetComponent<CanvasGroup>().alpha>.95f,"Knock insert appears after speech",25);
                yield return Shot(tag+"_pen",.2f);
            }
            for (int page = 0; page < 20; page++)
            {
                var image=GameObject.Find("Comic page illustration")?.GetComponent<RawImage>();
                if (image)
                {
                    Check(image.texture,tag+" page "+(page+1)+" has its imported panel texture");
                    Log("  Panel="+image.texture.name);
                    if (new[]{"anchorWell","burnedManual","repeatedRecord","gateRelay","coreDais","coreDanger","lastStroke","ledgerSigned","dawnDesk"}.Contains(image.texture.name))
                        yield return Shot("plate-"+tag+"-"+(page+1)+"-"+image.texture.name,.12f);
                }
                Button next=FindButton(B("下一格","Next"));
                if (!next) break;
                yield return Choose(next);
                yield return WaitReal(.15f);
            }
            string label = live.ContinueLabel;
            string title = live.StoryTitle;
            Button button = FindButton(label);
            if (button == null) button = FindButtonContaining(label);
            string clickedText = button ? (button.GetComponentInChildren<TMP_Text>()?.text ?? button.name) : "(none)";
            Log(tag + ": story=[" + title + "] continue=[" + label + "] button=[" + clickedText + "]");
            yield return Shot(tag + "_story", 0.3f);
            Check(button && button.isActiveAndEnabled && button.interactable, tag + " has a visible, usable story button");
            yield return Choose(button);
            yield return null;
            yield return null;
            var after = Object.FindFirstObjectByType<BookCampaign>();
            if (after) Log(tag + ": after click showing=" + after.ShowingStory + " cinematic=" + after.CinematicPlaying +
                " field=" + after.FieldActive + " chapter=" + after.ChapterIndex + " story=[" + after.StoryTitle + "] error=[" + after.Error + "]");
        }

        private static IEnumerator SkipInput(int chapter)
        {
            if(chapter>1 && Environment.GetEnvironmentVariable("CHIME_RETRY")=="1"){
                var encounter=Object.FindFirstObjectByType<BossEncounter>();
                // Inject defeat only, then exercise the real retry UI and subsequent skip.
                encounter.Finish(false);
                yield return Until(()=>FindButton(B("重试本关","Retry chapter")),"retry button",10);
                Check(!FindButton(B("返回书页","Back to book")) && !FindButton(B("跳过本场战斗","Skip this battle")),"No chapter menu or skip on defeat");
                yield return Choose(FindButton(B("重试本关","Retry chapter")));
                yield return WaitReal(.6f);
                Check(encounter.IsActive && !encounter.IsFinished,"Retry reactivates battle "+chapter);
            }
            if(Environment.GetEnvironmentVariable("CHIME_PAUSE_ROUTE")!="1"){
                Keys(Key.F6);
                yield return WaitReal(1.25f);
                Keys();
                yield return Shot("victory-"+chapter+"-A",chapter==3?1.9f:.98f);
                yield return Shot("victory-"+chapter+"-B",chapter==3?1.8f:1.15f);
                yield return Shot("victory-"+chapter+"-C",.12f);
                yield return null;
                yield break;
            }
            yield return Press(Key.Escape,4);
            yield return WaitReal(.45f);
            Vector2 point;
            if(chapter==1){
                var level=Object.FindFirstObjectByType<SoulbinderLevel>();
                Check(level && level.Paused,"first arena paused");
                point=new Vector2(Screen.width*.5f,Screen.height*(1-522f/900));
            }else{
                var btn=FindButton(B("跳过本场战斗","Skip this battle"));
                Check(btn && btn.interactable,"pause skip available in arena "+chapter);
                point=RectTransformUtility.WorldToScreenPoint(null,btn.transform.position);
            }
            yield return Shot("pause-"+chapter);
            var mouse=InputSystem.AddDevice<Mouse>("PauseProbeMouse");
            foreach(bool down in new[]{false,true,false}){
                InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left,down));
                yield return WaitReal(.2f);
            }
            InputSystem.RemoveDevice(mouse);
            Log("Simulated pause click "+chapter+" at "+point);
        }

        // A live ordinary-input trial before the route's explicit F6 shortcut. No health or AI mutation.
        private static IEnumerator TrialSoulbinder(SoulbinderLevel level)
        {
            yield return Until(()=>level.Model.Phase==EncounterPhase.Combat,"normal first battle begins",15);
            Vector3 before=level.player.transform.position;
            Keys(Key.W);yield return WaitReal(.5f);Keys();yield return WaitReal(.2f);
            Check(Vector3.Distance(before,level.player.transform.position)>.4f,"W moves the player in the live arena");
            // The nearest target wins each slash. Approach from the side most
            // clear of the five live adds, preserving their AI and hit boxes.
            Vector3 bossPosition = level.boss.position;
            float Clearance(Vector3 candidate) => level.Actors.Where(a => a)
                .Select(a => (candidate-a.transform.position).sqrMagnitude).DefaultIfEmpty(100f).Min();
            var approaches = Enumerable.Range(0,8)
                .Select(i => bossPosition + Quaternion.Euler(0,45*i,0)*Vector3.forward*2.15f)
                .OrderByDescending(Clearance);
            bool placed = approaches.Any(feet => level.player.TryReturnToSpawn(feet + Vector3.up*.1f,
                Quaternion.LookRotation(bossPosition - feet)));
            Check(placed,"Combat contact fixture is on free floor");
            yield return Until(()=> level.player.CursorIsLocked && level.player.GameplayInputEnabled, "combat input ready",5);
            var blade=level.player.GetComponent<PlayerMelee>();
            uint swings=blade.SwingSequence, hits=blade.HitSequence;
            float health=level.Model.BossHealth;
            var mouse=InputSystem.AddDevice<Mouse>("NormalCombatProbeMouse");
            try
            {
                yield return WaitReal(.16f);
                for(int attack=0;attack<3 && level.Model.BossHealth>=health;attack++)
                {
                    InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left,true));
                    yield return WaitReal(.2f);
                    InputSystem.QueueStateEvent(mouse,new MouseState());
                    yield return WaitReal(.65f);
                }
                Log("Live trial: swings="+(blade.SwingSequence-swings)+" hits="+(blade.HitSequence-hits)+
                    " distance="+Vector3.Distance(level.player.transform.position, level.boss.position).ToString("F2"));
                Check(blade.SwingSequence>swings && blade.HitSequence>hits,"Mouse input swings the sword and registers contact");
                Check(level.Model.BossHealth<health,"Actual left mouse sword input reduces boss HP from "+health+" to "+level.Model.BossHealth);
                yield return Shot("normal-first-hit");
                yield return Press(Key.Escape);
                Check(level.Paused,"Escape opens the first arena pause");
                float clock=level.Model.Time;
                yield return WaitReal(.6f);
                Check(level.Model.Time==clock,"Pause stops the first arena combat clock");
                yield return Press(Key.Escape);
                Check(!level.Paused,"Escape resumes active first arena");
                float playerHealth=level.Model.PlayerHealth;
                double end=Time.realtimeSinceStartupAsDouble+35;
                while(level.Model.Phase==EncounterPhase.Combat && Time.realtimeSinceStartupAsDouble<end)
                    yield return null;
                Log("Ordinary-input trial: player HP "+playerHealth+" -> "+level.Model.PlayerHealth+", phase "+level.Model.Phase);
                if(level.Model.Phase==EncounterPhase.Lost)
                {
                    yield return WaitReal(.4f);
                    yield return Shot("normal-first-defeat");
                    yield return Press(Key.Enter);
                    yield return Until(()=>level.Model.Phase==EncounterPhase.Intro || level.Model.Phase==EncounterPhase.Combat,"retry from ordinary defeat",8);
                    Check(level.Model.PlayerHealth==100 && level.Model.AnchorHealth.All(h=>h==EncounterModel.AnchorMaxHealth),"Retry restores the player and all three anchors");
                    yield return Shot("normal-first-retry");
                }
                else Check(level.Model.PlayerHealth<playerHealth,"Live enemy AI inflicts player damage");
            }
            finally { InputSystem.RemoveDevice(mouse); }
        }

        private static IEnumerator OpenNorthConsole(SoulbinderLevel level)
        {
            yield return Until(()=>level && level.Model.Phase==EncounterPhase.Won && !level.DefeatPlaying,"Won arena available",20);
            Vector3 feet=level.console.position-Vector3.forward*2.15f;feet.y=.12f;
            Check(level.player.TryReturnToSpawn(feet,Quaternion.identity),"Fixture approaches the physical north console");
            yield return WaitReal(.35f);yield return Press(Key.E);
            yield return Until(()=>level.ConsoleOpen,"North console E did not open",8);
        }

        private static IEnumerator CheckCold()
        {
            inputScope = new BossTestInputScope();
            keyboard = InputSystem.AddDevice<Keyboard>("ColdProbeKeyboard");
            yield return null;
            yield return Until(()=>FindButton(B("继续","Continue")),"cold title",25);
            yield return Choose(FindButton(B("继续","Continue")));
            yield return Until(()=>Object.FindFirstObjectByType<BookCampaign>() != null,"campaign",25);
            var campaign=Object.FindFirstObjectByType<BookCampaign>();
            if(Cold=="3"){
                yield return Until(()=>campaign.FilingArchive,"carry scene",15);
                var menu=Object.FindFirstObjectByType<RecoveryMenu>();
                var shelf=(Component)typeof(RecoveryMenu).GetField("archiveShelf",Private).GetValue(menu);
                Check((bool)shelf.GetType().GetProperty("IsPending").GetValue(shelf),"cold start restores carried field book");
                yield return Shot("carried");
                yield break;
            }
            yield return Until(()=>campaign.ShowingStory,"briefing",20);
            yield return AdvanceStory(campaign,"cold-briefing");
            yield return Until(()=>Object.FindFirstObjectByType<SoulbinderLevel>()?.Started==true,"cold soulbinder",25);
            var level=Object.FindFirstObjectByType<SoulbinderLevel>();
            yield return OpenNorthConsole(level);
            Check(SoulbinderCampaignBridge.SequentialStory && !level.boss.gameObject.activeSelf,"restored story console without reviving the boss");
            if(Cold=="1"){
                Check(level.Record.decision=="Pending","pending decision preserved");
                if (tracked) yield return Choose(FindButton(B("缔结契约","Form a pact")));
                else level.Choose("Contract");
                Check(level.Record.assistTokens==1 && level.SaveError==null,"contract saved once");
                yield break;
            }
            Check(level.Record.decision=="Contract" && level.Record.assistTokens==1,"contract restored once");
            if (tracked) yield return Choose(FindButton(B("发送安全信号","Send the safety signal")));
            else level.ExitDemo();
            yield return Until(()=>campaign.ShowingStory && campaign.Victories==1,"aftermath",25);
            yield return AdvanceStory(campaign,"cold-after");
            yield return Until(()=>campaign.FilingArchive,"archive",15);
            var recovery=Object.FindFirstObjectByType<RecoveryMenu>();
            var circle=(Renderer)typeof(RecoveryMenu).GetField("memoryCircle",Private).GetValue(recovery);
            Vector3 point=circle.bounds.center;point.y=circle.bounds.min.y+.04f;
            var player=Object.FindFirstObjectByType<FirstPersonController>();
            Check(player.TryReturnToSpawn(point,Quaternion.identity),"circle position fixture");
            yield return WaitReal(.6f);
            yield return Press(Key.E);
            yield return Until(()=>FindButton(B("确认现场记录","Confirm Field Record")),"field record",12);
            yield return Choose(FindButton(B("确认现场记录","Confirm Field Record")));
            yield return WaitReal(.6f);
            var stand=(Component)typeof(RecoveryMenu).GetField("archiveShelf",Private).GetValue(recovery);
            Check((bool)stand.GetType().GetProperty("IsPending").GetValue(stand),"book in hand before exit");
        }

        private static IEnumerator Review()
        {
            Application.runInBackground = true;
            EditorApplication.isPaused = false;
            Time.timeScale = 1;
            inputScope = new BossTestInputScope();
            keyboard = InputSystem.AddDevice<Keyboard>("WorldMergeMainlineProbeKeyboard");
            yield return null;
            Log("keyboard added=" + keyboard.name + " current=" + (Keyboard.current != null ? Keyboard.current.name : "null"));
            for (int untilFrame = Time.frameCount + 6; Time.frameCount < untilFrame;) yield return null;
            Log("scene=" + SceneManager.GetActiveScene().name + " pollution(start)=" + WorldMergeProgress.Pollution +
                " save=" + WorldMergeProgress.SaveFilePath + " saveExists=" + File.Exists(WorldMergeProgress.SaveFilePath));
            Check(SceneManager.GetActiveScene().name == MemoryLibraryFlow.Menu, "Main menu scene opens");
            Check(WorldMergeProgress.Pollution == 100, "Fresh save starts at pollution 100");
            yield return Shot("m0_menu");

            var startButton = FindButton(B("开始游戏","Start Game"));
            Check(startButton, "Main menu exposes the single primary button 开始游戏");
            yield return Choose(startButton);
            yield return Until(() => WorldMergeDirector.Busy, "opening sequence starts", 10f);
            yield return WaitReal(English ? 6.2f : 1.4f);
            yield return Shot("m1_opening");
            var director = Object.FindFirstObjectByType<WorldMergeDirector>();
            Check(director != null, "Opening director owns the screen");
            yield return Press(Key.Space, 4);
            yield return WaitReal(0.6f);
            if (Object.FindFirstObjectByType<WorldMergeDirector>() != null)
            {
                Log("Space did not skip the opening; clicking the overlay skip button (keyboard current=" +
                    (Keyboard.current != null ? Keyboard.current.name : "null") + ")");
                Button skipButton = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b =>
                {
                    string text = b.GetComponentInChildren<TMP_Text>()?.text ?? "";
                    return text.Contains("跳过") || text.IndexOf("skip", StringComparison.OrdinalIgnoreCase) >= 0;
                });
                if (skipButton) skipButton.onClick.Invoke();
                else
                {
                    var skip = typeof(WorldMergeDirector).GetMethod("RequestSkip", Private);
                    var d = Object.FindFirstObjectByType<WorldMergeDirector>();
                    if (skip != null && d != null) skip.Invoke(d, null);
                }
                yield return WaitReal(0.5f);
            }
            if (Object.FindFirstObjectByType<WorldMergeDirector>() == null) Log("Opening skipped through real input");
            else Log("Opening skip via reflection/unavailable");

            yield return Until(() => SceneManager.GetActiveScene().name == MemoryLibraryFlow.Riftwatch, "handoff enters the Riftwatch campaign scene", 15f);
            var campaign = Object.FindFirstObjectByType<BookCampaign>();
            yield return Until(() => campaign && campaign.ShowingStory, "main line prologue opens", 15f);
            Check(campaign.MainLineRun && campaign.Sequential && campaign.ChapterIndex == 0,
                "Opening handoff starts the sequential main line at chapter 1");
            Check(WorldMergeProgress.Pollution == 100, "Main line starts with pollution 100");
            var player = campaign.GetComponent<FirstPersonController>();
            Log("after handoff: mainLine=" + campaign.MainLineRun + " sequential=" + campaign.Sequential +
                " chapter=" + campaign.ChapterIndex + " story=" + campaign.StoryTitle + " pollution=" + WorldMergeProgress.Pollution);
            yield return WaitReal(0.8f);
            yield return Until(()=>!campaign.CinematicPlaying && FindButton(B("下一格","Next")),"First comic ready",25);
            yield return Choose(FindButton(B("下一格","Next")));yield return WaitReal(.25f);
            Check(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t=>t.text=="2 / 4"),"Comic advanced to its second page");
            yield return Press(Key.Escape);yield return Until(()=>FindButton(B("设置","Settings")),"Comic pause available");
            yield return Choose(FindButton(B("设置","Settings")));yield return WaitReal(.35f);yield return Press(Key.Escape);
            yield return Until(()=>FindButton(B("继续","Continue")),"Settings returns to story pause");
            yield return Choose(FindButton(B("继续","Continue")));yield return WaitReal(.25f);
            Check(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t=>t.text=="2 / 4"),"Comic pause restores the same page");
            yield return Shot("m2a-comic-restored");
            yield return AdvanceStory(campaign, "m2_prologue");
            // Prologue -> archive relay station inside the hall.
            yield return Until(() => campaign.FieldActive, "archive station appears", 10f);
            yield return PressRelayAndCheck(campaign, player, "m3_archive", 100);
            yield return AdvanceStory(campaign, "m4_archive_panel"); // Archive -> Manual
            if (Environment.GetEnvironmentVariable("CHIME_ART_PREVIEW")=="1")
            {
                Log("ART PREVIEW ONLY - no combat or ending checks");
                yield break;
            }
            yield return AdvanceStory(campaign, "m5_manual");         // Manual -> physical well station
            yield return Until(()=>campaign.FieldActive,"Well station appears",10);
            yield return PressRelayAndCheck(campaign,player,"m5_well",100);
            yield return AdvanceStory(campaign, "m5b_briefing");      // Briefing -> Soulbinder external scene
            Log("chapter 1 started: pollution=" + WorldMergeProgress.Pollution);

            SoulbinderLevel level = null;
            double loadDeadline = Time.realtimeSinceStartupAsDouble + 20;
            double nextReport = 0;
            while (Time.realtimeSinceStartupAsDouble < loadDeadline)
            {
                if (SoulbinderCampaignBridge.Active && !SoulbinderCampaignBridge.Transitioning)
                {
                    level = Object.FindFirstObjectByType<SoulbinderLevel>();
                    if (level != null && level.Started) break;
                }
                if (Time.realtimeSinceStartupAsDouble >= nextReport)
                {
                    nextReport = Time.realtimeSinceStartupAsDouble + 1.5;
                    var c = Object.FindFirstObjectByType<BookCampaign>();
                    Log("  waiting soulbinder: scene=" + SceneManager.GetActiveScene().name + " bridge=" + SoulbinderCampaignBridge.Active +
                        "/" + SoulbinderCampaignBridge.Transitioning + " level=" + (level != null) + " started=" + (level != null && level.Started) +
                        " campaign=" + (c != null) + (c != null ? " showing=" + c.ShowingStory + " field=" + c.FieldActive + " chapter=" + c.ChapterIndex + " story=[" + c.StoryTitle + "] error=[" + c.Error + "]" : ""));
                }
                yield return null;
            }
            if (level == null) throw new TimeoutException("Soulbinder chapter did not load");
            Log("soulbinder loaded: started=" + level.Started + " automated=" + level.Automated);
            level.Automated = false;
            // Preserve the active story slot checkpoint path.
            yield return WaitReal(1.2f);
            yield return Shot("m6_ch1_soulbinder");
            if(Environment.GetEnvironmentVariable("CHIME_NORMAL_TRIAL")=="1") yield return TrialSoulbinder(level);
            yield return SkipInput(1);
            double skipEnd = Time.realtimeSinceStartupAsDouble + 6;
            while (level && !level.DefeatPlaying && !level.ConsoleOpen && Time.realtimeSinceStartupAsDouble < skipEnd) yield return null;
            Log("soulbinder skip: defeatPlaying=" + level.DefeatPlaying + " console=" + level.ConsoleOpen + " defeat=" + level.Model.Phase);
            yield return Until(() => level != null && level.Model.Phase==EncounterPhase.Won && !level.DefeatPlaying, "Soulbinder victory settles", 25f);
            Check(!level.ConsoleOpen,"Skipping the fight preserves the physical console interaction.");
            yield return OpenNorthConsole(level);
            yield return Shot("m7_ch1_console");
            if(Cold=="0"){
                Check(level.Record.decision=="Pending" && level.SaveError==null,"pending victory persisted");
                yield break;
            }
            if (tracked) yield return Choose(FindButton(B("缔结契约","Form a pact")));
            else level.Choose("Contract");
            Check(level.Record.decision == "Contract" && level.Record.assistTokens == 1, "Contract choice records exactly one future assistance entitlement");
            yield return Shot("m7b_contract_selected");
            if (tracked) yield return Choose(FindButton(B("发送安全信号","Send the safety signal")));
            else level.ExitDemo();
            yield return Until(() => !SoulbinderCampaignBridge.Active, "Soulbinder bridge returns to the library", 20f);
            yield return Until(() => campaign && campaign.ShowingStory && campaign.Victories == 1, "chapter 1 aftermath", 15f);
            Log("chapter 1 aftermath: victories=" + campaign.Victories + " pollution=" + WorldMergeProgress.Pollution +
                " story=[" + campaign.StoryTitle + "]");
            yield return WaitReal(0.6f);
            yield return Shot("m8_ch1_aftermath");
            yield return AdvanceStory(campaign, "m8b_ch1_aftermath_continue"); // Aftermath -> archive exploration
            yield return WaitReal(0.8f);
            Check(campaign.FilingArchive && !campaign.ShowingStory, "Chapter 1 aftermath opens archive exploration");
            yield return Shot("m9_archive_exploration");
            var menu = Object.FindFirstObjectByType<RecoveryMenu>();
            var circle = (Renderer)typeof(RecoveryMenu).GetField("memoryCircle", Private).GetValue(menu);
            Vector3 center = circle.bounds.center;
            center.y = circle.bounds.min.y + .04f;
            Check(player.TryReturnToSpawn(center, Quaternion.identity), "Fixture positions player at field-record circle");
            yield return WaitReal(.4f);
            yield return Press(Key.E);
            yield return Until(() => FindButton(B("确认现场记录","Confirm Field Record")), "field-record confirmation page", 10f);
            yield return Shot("m9b_field_record");
            yield return Choose(FindButton(B("确认现场记录","Confirm Field Record")));
            yield return WaitReal(.4f);
            var shelf = (Component)typeof(RecoveryMenu).GetField("archiveShelf", Private).GetValue(menu);
            var shelfType = shelf.GetType();
            Check((bool)shelfType.GetProperty("IsPending").GetValue(shelf), "Confirmation manifests a carried field record");
            var shelfFeet = (Vector3)shelfType.GetProperty("ApproachPoint").GetValue(shelf);
            Vector3 bay = (Vector3)shelfType.GetProperty("FocusPoint").GetValue(shelf);
            Vector3 towards = bay - shelfFeet; towards.y = 0;
            Check(player.TryReturnToSpawn(shelfFeet, Quaternion.LookRotation(towards)), "Fixture positions player at archive stand");
            yield return WaitReal(.4f);
            var trim = shelf.transform.Find("SealShelfHighlight").GetComponent<Renderer>();
            var bounds = trim.bounds;
            bool TouchesRail(float side) => Physics.CheckSphere(bounds.center + Vector3.up * bounds.extents.y * side,
                .025f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Check(trim.enabled && TouchesRail(1) && TouchesRail(-1), "Field record marker touches both solid shelf rails");
            if (tracked)
            {
                var eye = Camera.main.transform;
                var hand = eye.TransformPoint(new Vector3(.18f, -.22f, .15f));
                simulated.Pointer = new Ray(hand, Vector3.up);
                yield return Press(Key.E);
                Check(!campaign.ArchiveWardUnlocked && trim.enabled, "An off-target trigger does not file the record");
                simulated.Pointer = new Ray(hand, bay - hand);
                yield return WaitReal(.2f);
            }
            yield return Shot("m9c_record_shelf");
            yield return Press(Key.E);
            yield return WaitReal(.4f);
            Check(campaign.ArchiveWardUnlocked, "Field record sealed and ward awarded");
            Check(!trim || !trim.enabled, "Filing removes the inlay");
            yield return Until(() => campaign.FieldActive, "chapter 1 repair relay appears", 10f);

            yield return PressRelayAndCheck(campaign, player, "m10_repair1", 70);
            yield return AdvanceStory(campaign, "m10b_outer_relay");
            yield return AdvanceStory(campaign, "m11_ch2_briefing"); // Briefing -> chapter 2 encounter

            var encounter = campaign.GetComponent<BossEncounter>();
            yield return Until(() => encounter.IsActive, "chapter 2 encounter begins", 20f);
            yield return WaitReal(1.4f);
            yield return Shot("m12_ch2_combat");
            yield return Press(Key.Escape);yield return Until(()=>FindButton(B("设置","Settings")),"Combat pause menu");
            yield return Choose(FindButton(B("设置","Settings")));yield return WaitReal(.35f);
            yield return Press(Key.F6);Check(!encounter.FightSkipped && !encounter.IsFinished,"F6 cannot bypass the battle from Settings");
            yield return Press(Key.Escape);yield return WaitReal(.3f);
            yield return Press(Key.Escape);yield return WaitReal(.35f);
            yield return SkipInput(2);
            yield return Until(() => encounter.FightSkipped && encounter.CurrentState == BossEncounter.State.Won,
                "chapter 2 fight skips to victory", 20f);
            yield return Until(() => !encounter.DefeatPlaying, "chapter 2 defeat animation ends", 20f);
            yield return WaitReal(0.5f);
            yield return Shot("m13_ch2_result");
            Check(!FindButtonContaining(B("查看战后","View field log")) && campaign.ShowingStory, "Chapter 2 directly enters aftermath without results");
            yield return Until(() => campaign.ShowingStory && campaign.Victories == 2, "chapter 2 aftermath", 15f);
            Log("chapter 2 aftermath: victories=" + campaign.Victories + " pollution=" + WorldMergeProgress.Pollution +
                " story=[" + campaign.StoryTitle + "]");
            yield return AdvanceStory(campaign, "m14_ch2_aftermath"); // Aftermath -> repair field
            yield return Until(() => campaign.FieldActive, "chapter 2 repair relay appears", 10f);

            yield return PressRelayAndCheck(campaign, player, "m15_repair2", 40);
            yield return AdvanceStory(campaign, "m15b_ch2_relay"); // RelayComic -> chapter 3 briefing
            yield return AdvanceStory(campaign, "m16_ch3_briefing"); // Briefing -> knight + ArenaReveal cinematic
            yield return Until(() => encounter.IsActive, "chapter 3 knight encounter begins", 20f);
            yield return Until(() => !campaign.ShowingStory && !campaign.CinematicPlaying, "chapter 3 arena reveal ends", 15f);
            yield return WaitReal(1.2f);
            yield return Shot("m17_ch3_knight");
            yield return SkipInput(3);
            yield return Until(() => encounter.FightSkipped && encounter.CurrentState == BossEncounter.State.Won,
                "chapter 3 fight skips to victory", 20f);
            yield return Until(() => !encounter.DefeatPlaying, "chapter 3 defeat animation ends", 20f);
            yield return WaitReal(0.5f);
            Check(!FindButtonContaining(B("查看战后","View field log")) && campaign.ShowingStory, "Chapter 3 directly enters aftermath without results");
            yield return Until(() => campaign.ShowingStory && campaign.Victories == 3, "chapter 3 aftermath", 15f);
            Log("chapter 3 aftermath: victories=" + campaign.Victories + " pollution=" + WorldMergeProgress.Pollution +
                " story=[" + campaign.StoryTitle + "]");
            yield return AdvanceStory(campaign, "m18_ch3_aftermath"); // Aftermath -> repair field
            yield return Until(() => campaign.FieldActive, "chapter 3 repair relay appears", 10f);
            yield return PlaceAtStation(campaign, player);
            yield return WaitReal(0.5f);
            yield return Shot("m19_repair3_station");
            yield return Press(Key.E);
            yield return Until(() => campaign.ShowingStory, "chapter 3 relay opens its story", 10f);
            Log("repair 3: pollution=" + WorldMergeProgress.Pollution + " repairs=" + WorldMergeProgress.IsNodeSatisfied("repair3"));
            Check(WorldMergeProgress.Pollution == 10, "Third repair lowers pollution to 10");
            yield return AdvanceStory(campaign, "m19b_repair3_relay"); // RelayComic -> AdvanceChapter -> Ending cinematic
            yield return Until(() => FindButtonContaining(B("请馆员引导","Guide the stroke")), "final trace becomes available", 10f);
            yield return Shot("m20a_trace");
            if (tracked) yield return Choose(FindButton(B("请馆员引导","Guide the stroke")));
            else yield return Press(Key.Enter);
            // Wait on the visible clock. The guide's five strokes can take
            // longer than their nominal duration on a slow editor frame.
            var seal = Object.FindFirstObjectByType<CoreSealSequence>();
            var faceField = typeof(CoreSealSequence).GetField("sanctuary", Private);
            Material clockFace = null;
            yield return Until(() => seal && (clockFace = faceField.GetValue(seal) as Material),
                "seal clock appears", 10f);
            yield return Until(() => clockFace && clockFace.GetFloat("_Beat") == 5f, "fifth chime", 10f);
            yield return Shot("m20b_fifth_chime");
            var score = GameObject.Find("Sixth Chime · Score");
            Check(score && !score.GetComponents<AudioSource>().Any(x => x.loop && x.isPlaying),
                "Library music and room tone stay paused through the fifth chime");
            yield return Until(() => clockFace && clockFace.GetFloat("_Beat") == 6f, "sixth chime", 6f);
            yield return Shot("m20c_sixth_chime");
            Check(score && !score.GetComponents<AudioSource>().Any(x => x.loop && x.isPlaying),
                "Library music and room tone stay paused through the sixth chime");
            yield return Until(() => clockFace && clockFace.GetFloat("_Minute") >= 61f, "clock reaches 06:01", 6f);
            yield return Shot("m20d_0601");
            yield return Until(() => campaign.Complete && !campaign.CinematicPlaying, "ending cinematic ends", 25f);
            yield return WaitReal(0.8f);
            yield return Shot("m20_ending");
            Check(score && score.GetComponents<AudioSource>().Count(x => x.loop && x.isPlaying && x.volume > 0f) >= 2,
                "Music and room tone resume after the seal");
            Log("ending panel: story=[" + campaign.StoryTitle + "] complete=" + campaign.Complete + " pollution=" + WorldMergeProgress.Pollution);

            for (int page = 0; page < 20 && FindButton(B("下一格","Next")); page++) { yield return Choose(FindButton(B("下一格","Next"))); yield return WaitReal(.2f); }
            var endingButton = FindButton(campaign.ContinueLabel) ?? FindButtonContaining(campaign.ContinueLabel);
            Log("ending: continueLabel=[" + campaign.ContinueLabel + "] button=" + (endingButton != null));
            Check(endingButton && endingButton.isActiveAndEnabled && endingButton.interactable, "Ending has a visible, usable confirmation button");
            yield return Choose(endingButton);
            yield return null;
            yield return Until(() => WorldMergeDirector.Busy, "rebirth sequence starts", 10f);
            Log("rebirth started: pollution=" + WorldMergeProgress.Pollution + " finalSeal=" + WorldMergeProgress.IsNodeSatisfied("finalSeal") + " complete=" + campaign.Complete);
            Check(WorldMergeProgress.Pollution == 0, "Final seal lowers pollution to 0");
            yield return WaitReal(0.9f);
            yield return Shot("m21_rebirth_early", 0.2f);
            yield return WaitReal(2.0f);
            yield return Shot("m22_rebirth_reignite", 0.2f);
            yield return WaitReal(2.2f);
            yield return Shot("m23_rebirth_white", 0.2f);
            yield return Until(() => SceneManager.GetActiveScene().name == MemoryLibraryFlow.Visitor, "rebirth hands off to the recovered library", 25f);
            yield return WaitReal(1.2f);
            yield return Shot("m24_recovered_prompt", 0.2f);
            yield return WaitReal(6f);
            Check(!FindButton(B("接续《纸桥》","Continue Paper Bridge")), "Recovered library waits for player invitation");
            var visitor = Object.FindFirstObjectByType<FirstPersonController>();
            var visitorScreen = Object.FindFirstObjectByType<MemoryLibraryScreen>();
            object Field(string id)=>typeof(MemoryLibraryScreen).GetField(id,Private).GetValue(visitorScreen);
            Check((bool)Field("directBridge"),"First visit leads straight to the reading corner");
            var lastPage=((List<GameObject>)Field("bookObjects"))[0].GetComponent<Collider>().bounds;
            var tableFrame=((Collider)Field("readingTable")).transform.parent;
            var stackTop=tableFrame.TransformPoint(new Vector3(2.28f,.7052f,-3.46f));
            var cupRim=tableFrame.TransformPoint(new Vector3(2.555f,.736f,-3.515f));
            Check(lastPage.min.y>=stackTop.y && lastPage.min.y-stackTop.y<.003f &&
                  Vector3.ProjectOnPlane(lastPage.center-stackTop,Vector3.up).magnitude<.005f &&
                  lastPage.SqrDistance(cupRim)>.079f*.079f,
                  "Paper Bridge rests on the book stack and clears the cup");
            var seat=((Collider)Field("lounge")).bounds.center;
            var table=((Collider)Field("readingTable")).bounds.center;
            var feet=seat+new Vector3(-1.15f,0,1.39f);feet.y=.08f;
            Check(visitor.TryReturnToSpawn(feet,Quaternion.LookRotation(Vector3.ProjectOnPlane(table-feet,Vector3.up))),"Approached the lounge");
            yield return WaitReal(.55f);
            yield return Press(Key.E);
            yield return Shot("chair-turn",.42f);
            yield return Shot("chair-settle",.12f);
            yield return Until(()=>(bool)Field("handlingBook") || (int)Field("readingIndex")>=0,"Book pickup begins",5);
            yield return Shot("book-reach",.51f);
            yield return Shot("book-lift",.43f);
            yield return Shot("book-open",.10f);
            yield return Until(()=>FindButton(B("合上书","Close")),"Book opens when seated",9);
            yield return Shot("reading");
            yield return Choose(FindButton(B("合上书","Close")));
            yield return WaitReal(.2f);
            yield return Shot("book-close",.18f);
            yield return Until(()=>(bool)Field("farewellPlaying"),"Letter starts",6);
            yield return Shot("book-lower",.15f);
            if (tracked)
            {
                var lens = (Camera)Field("letterLens");
                var head = (Camera)Field("view");
                var guide = (Transform)Field("iris");
                var image = (RawImage)Field("letterPicture");
                Check(lens && head && head != lens && head.enabled && lens.targetTexture && image.texture == lens.targetTexture,
                    "A separate camera renders the farewell, leaving the head active");
                Check((head.cullingMask & (1 << guide.gameObject.layer)) == 0 &&
                      (lens.cullingMask & (1 << image.canvas.rootCanvas.gameObject.layer)) == 0,
                    "Guide cannot block the letter and the film cannot include its own screen");
            }
            foreach(float time in new[]{3f,13f,15f,18f,21f,27f,35f,43f,47f,52f,56f})
            {
                yield return Until(()=>(float)Field("farewellTime")>time,"Letter "+time,32);
                var voice=GameObject.Find("Tomorrow").GetComponents<AudioSource>()[1];
                Log("Letter "+time+" / "+(voice.clip?voice.clip.name:"none")+" "+voice.timeSamples);
                yield return Shot("letter-"+time,.12f);
            }
            yield return Until(()=>StorySlots.Selected.farewellSeen,"Farewell saved",8);
            yield return WaitReal(.45f);
            if (tracked) Check(!(Camera)Field("letterLens") && !(RenderTexture)Field("letterFrame"),
                "Natural ending releases the second camera and render texture");
            Check(((Array)Field("books")).Length>=4,"Memory volumes available");
            yield return Press(Key.Escape);
            yield return Until(()=>!(bool)Field("seatMoving") && !(bool)Field("seated"),"Standing after farewell",4);
            yield return Press(Key.Escape);
            yield return Until(()=>FindButton(B("接续《纸桥》","Continue Paper Bridge")),"Visitor menu after farewell",6);
            yield return Shot("m25_recovered_menu");
            Log("recovered library: buttons=" + string.Join(",", Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .Select(b => b.GetComponentInChildren<TMP_Text>()?.text ?? b.name).Where(t => !string.IsNullOrEmpty(t)).Distinct().Take(14)));
            Check(FindButton(B("我的馆藏","My library")) && FindButton(B("浏览示例","Browse samples")) && FindButton(B("返回主菜单","Main menu")),
                "Recovered library shows the original entrance choices without clearing the collection");
            yield return Choose(FindButton(B("记忆档案 · 剧情回放","Memories & replays")));
            yield return Shot("memories");
            yield return Choose(FindButton(B("章节漫画","Illustrated chapters")));
            yield return WaitReal(.3f);
            yield return Choose(FindButton(B("序章","Prologue")));
            yield return Shot("comic-replay");
            yield return Choose(FindButton(B("返回章节","Chapters")));
            yield return WaitReal(.25f);
            yield return Choose(FindButton(B("返回档案","Back")));
            yield return WaitReal(.25f);
            yield return Choose(FindButton(B("重温《明天见》","Replay See You Tomorrow")));
            yield return WaitReal(1.5f);
            if (tracked) yield return Choose(FindButton(B("跳过演出","Skip")));
            else yield return Press(Key.Space);
            yield return Until(()=>FindButton(B("四本记忆之书","Four memory volumes")),"Letter replay returns to archive",6);
            if (tracked) Check(!(Camera)Field("letterLens") && !(RenderTexture)Field("letterFrame"),
                "Skipping the replay releases the second camera and render texture");
            yield return Choose(FindButton(B("四本记忆之书","Four memory volumes")));
            yield return WaitReal(.6f);
            yield return Shot("memory-shelf");
            Check(WorldMergeProgress.Pollution == 0 && File.Exists(WorldMergeProgress.SaveFilePath),
                "Final pollution 0 is persisted on disk");
            Check(listenerWarnings == 0, "No missing or duplicate listener warnings across scene changes (" + listenerWarnings + ")");
            Log("final: pollution=" + WorldMergeProgress.Pollution + " save=" + File.ReadAllText(WorldMergeProgress.SaveFilePath).Replace("\n", " ").Replace("\r", ""));
        }
    }
}
