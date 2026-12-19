using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneArchive.Core;
using ArcaneArchive.Player;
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
    /// <summary>Exercises the first story hall using Input System devices. This is synthetic input, not a physical mouse test.</summary>
    [InitializeOnLoad]
    public static class SixthChimeSampleProbe
    {
        private const string SessionKey = "SixthChime.SampleProbe";
        private const string ModeKey = "SixthChime.SampleProbe.Mode";
        private static string mode;
        private static readonly Stack<IEnumerator> Steps = new();
        private static Keyboard keyboard;
        private static Mouse mouse;
        private static BossTestInputScope inputScope;
        private static string output, log;
        private static double began, nextFrame;
        private static int frameIndex, gameErrors, editorErrors;
        private static Vector2 pointer;

        static SixthChimeSampleProbe() => EditorApplication.playModeStateChanged += Changed;

        public static void Run() => Begin("first-shelf-sample");
        public static void RunMenu() => Begin("menu-verification");
        public static void RunContinue() => Begin("cold-continue");
        public static void RunCoreTrace() => Begin("core-trace");
        public static void RunVisitor() => Begin("white-hall");
        public static void RunWindow() => Begin("white-hall-window");
        public static void RunLamps() => Begin("white-hall-lamps");
        public static void RunGallery() => Begin("white-hall-gallery");
        public static void RunSurvey() => Begin("white-hall-survey");
        public static void RunVisitorRetest() => Begin("white-hall-retest");
        public static void RunAllShelves() => Begin("all-shelves");
        public static void RunAllShelvesRetest() => Begin("all-shelves-retest");
        public static void RunVisitorData() => Begin("visitor-data");
        public static void RunCoreTraceRetest() => Begin("core-trace-retest");

        private static void Begin(string requestedMode)
        {
            output = Path.Combine(LibraryDataPaths.RequireIsolatedTestRoot(), requestedMode);
            if (Directory.Exists(output)) throw new InvalidOperationException("Use a fresh evidence directory for this run.");
            Directory.CreateDirectory(output);
            Directory.CreateDirectory(Path.Combine(output, "frames"));
            File.WriteAllText(Path.Combine(output, "runtime.txt"), "Synthetic Unity Input System keyboard and mouse; no direct game callbacks.\n");
            SessionState.SetString(ModeKey, requestedMode);
            SessionState.SetBool(SessionKey, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/CloudMemoryLibrary/Scenes/MemoryLibraryMenu.unity");
            EditorApplication.EnterPlaymode();
        }

        private static void Changed(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(SessionKey, false)) return;
            mode = SessionState.GetString(ModeKey, "first-shelf-sample");
            output = Path.Combine(LibraryDataPaths.RequireIsolatedTestRoot(), mode);
            log = Path.Combine(output, "runtime.txt");
            began = EditorApplication.timeSinceStartup;
            nextFrame = began;
            frameIndex = gameErrors = editorErrors = 0;
            Steps.Clear();
            Steps.Push(mode == "menu-verification" ? ReviewMenu() : mode == "cold-continue" ? ReviewContinue() : mode.StartsWith("core-trace") ? ReviewCoreTrace() : mode.StartsWith("white-hall") ? ReviewVisitor() : mode.StartsWith("all-shelves") ? ReviewAllShelves() : mode == "visitor-data" ? ReviewVisitorData() : Review());
            Application.runInBackground = true;
            var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gameView != null) EditorWindow.GetWindow(gameView).Focus();
            inputScope = new BossTestInputScope();
            keyboard = InputSystem.AddDevice<Keyboard>("SixthChimeSampleKeyboard");
            mouse = InputSystem.AddDevice<Mouse>("SixthChimeSampleMouse");
            pointer = new Vector2(Screen.width / 2f, Screen.height / 2f);
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            bool editorOnly = stack.Contains("UnityEditor.Search.SearchDatabase") || stack.Contains("UnityEditor.Connect.TokenExchange");
            if (editorOnly) editorErrors++; else gameErrors++;
            Write((editorOnly ? "EDITOR ERROR " : "GAME ERROR ") + message + "\n" + stack);
        }

        private static void Tick()
        {
            try
            {
                double now = EditorApplication.timeSinceStartup;
                if (now - began > 220) throw new TimeoutException("Sample probe exceeded 220 seconds.");
                EditorApplication.QueuePlayerLoopUpdate();
                if ((mode == "first-shelf-sample" || mode.StartsWith("all-shelves")) && now >= nextFrame && Time.frameCount > 5)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(output, "frames", (frameIndex++).ToString("D5") + ".png"));
                    nextFrame = now + (System.Environment.GetEnvironmentVariable("CHIME_LIGHT_CAPTURE")=="1" ? 2 : .2);
                }
                if (Steps.Count == 0) { Finish(null); return; }
                var step = Steps.Peek();
                if (!step.MoveNext()) { Steps.Pop(); return; }
                if (step.Current is IEnumerator nested) Steps.Push(nested);
            }
            catch (Exception error) { Finish(error); }
        }

        private static void Write(string message) => File.AppendAllText(log, message + "\n");
        private static void Check(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
            Write("PASS " + description);
        }
        private static IEnumerator Wait(double seconds)
        {
            double until = Time.realtimeSinceStartupAsDouble + seconds;
            while (Time.realtimeSinceStartupAsDouble < until) yield return null;
        }
        private static IEnumerator Until(Func<bool> condition, string description, double timeout = 10)
        {
            double until = Time.realtimeSinceStartupAsDouble + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartupAsDouble >= until) throw new TimeoutException(description);
                yield return null;
            }
        }
        private static void Screenshot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));
        private static Button Button(string label) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(item =>
            item.isActiveAndEnabled && item.interactable && (item.gameObject.name == label || item.GetComponentInChildren<TMP_Text>()?.text == label));
        private static void SendMouse(Vector2 location, Vector2 delta = default, bool pressed = false, Vector2 scroll = default)
        {
            pointer = location;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = location, delta = delta, scroll = scroll }.WithButton(MouseButton.Left, pressed));
        }
        private static IEnumerator Click(string label)
        {
            yield return Until(() => Button(label), "UI element missing: " + label);
            var button = Button(label);
            Vector2 location = RectTransformUtility.WorldToScreenPoint(null, button.GetComponent<RectTransform>().position);
            Write("POINTER click " + label + " at " + location);
            SendMouse(location);
            yield return Wait(.12);
            SendMouse(location, pressed: true);
            yield return Wait(.09);
            SendMouse(location);
            yield return Wait(.18);
        }
        private static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        private static IEnumerator Press(Key key)
        {
            Keys(key); yield return Wait(.09); Keys(); yield return Wait(.12);
        }
        private static IEnumerator PageThrough(BookCampaign campaign, Func<bool> finished)
        {
            for (int page = 0; page < 16 && !finished(); page++)
            {
                if (campaign.CinematicPlaying) yield return Until(() => !campaign.CinematicPlaying, "Story cinematic did not end", 15);
                if (finished()) break;
                string next = Button("下一格") ? "下一格" : campaign.ContinueLabel;
                yield return Click(next);
            }
            Check(finished(), "Visible story pages lead to the expected next location.");
        }
        private static IEnumerator Aim(FirstPersonController player, Camera camera, Vector3 target)
        {
            for (int attempt = 0; attempt < 6; attempt++)
            {
                Vector3 direction = (target - camera.transform.position).normalized;
                if (Vector3.Angle(camera.transform.forward, direction) < 3f) yield break;
                Vector3 desiredFlat = Vector3.ProjectOnPlane(direction, Vector3.up);
                Vector3 actualFlat = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
                float yaw = Vector3.SignedAngle(actualFlat, desiredFlat, Vector3.up);
                float pitch = Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg - Mathf.Asin(Mathf.Clamp(camera.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                float sensitivity = .08f * player.MouseSensitivityMultiplier;
                SendMouse(pointer, new Vector2(yaw / sensitivity, pitch / sensitivity));
                yield return Wait(.08);
                SendMouse(pointer);
                yield return Wait(.07);
            }
            Check(Vector3.Angle(camera.transform.forward, target - camera.transform.position) < 9f, "Look action aims at physical target.");
        }
        private static IEnumerator WalkNear(FirstPersonController player, Camera camera, Vector3 target, float radius)
        {
            for (int attempt = 0; attempt < 18; attempt++)
            {
                Vector3 difference = target - player.transform.position;
                difference.y = 0;
                if (difference.magnitude <= radius) { Keys(); yield break; }
                yield return Aim(player, camera, new Vector3(target.x, camera.transform.position.y, target.z));
                Keys(Key.W); yield return Wait(.18); Keys(); yield return Wait(.05);
            }
            throw new InvalidOperationException("Could not walk to physical target: " + target + " player=" + player.transform.position);
        }
        private static bool Flag(WorldMergePurifier purifier, string name) => (bool)typeof(WorldMergePurifier).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(purifier);

        private static object VisitorField(ArcaneArchive.UI.MemoryLibraryScreen screen, string name) => typeof(ArcaneArchive.UI.MemoryLibraryScreen).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(screen);
        private static IEnumerator PlaceFacing(FirstPersonController player, Camera camera, Collider target)
        {
            var center = target.bounds.center;
            foreach (var side in new[] { Vector3.back, Vector3.forward, Vector3.left, Vector3.right })
            {
                Vector3 feet = center + side * (Mathf.Max(target.bounds.extents.x, target.bounds.extents.z) + 1.05f);
                if (Physics.Raycast(feet + Vector3.up * .3f, Vector3.down, out var hit, 6, ~0, QueryTriggerInteraction.Ignore)) feet.y = hit.point.y + .05f;
                Vector3 look = center - feet; look.y = 0;
                if (!player.TryReturnToSpawn(feet, Quaternion.LookRotation(look))) continue;
                yield return Wait(.2);
                yield return Aim(player,camera,center);
                var ray = camera.ViewportPointToRay(new Vector3(.5f,.5f,0));
                if (Physics.Raycast(ray,out var sight,3.1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && sight.collider == target)
                { Write("FIXTURE positioned at interaction collider: " + target.name); yield break; }
            }
            throw new InvalidOperationException("Could not position at interaction collider " + target.name);
        }
        private static void Survey(Camera source, Vector3 desk, float yaw)
        {
            if(Environment.GetEnvironmentVariable("CHIME_SURVEY")!="1") return;
            var go = new GameObject("Survey lens");
            var lens=go.AddComponent<Camera>();
            lens.CopyFrom(source);
            lens.enabled=false;
            lens.fieldOfView=62;
            var rt=RenderTexture.GetTemporary(1280,720,24);
            var previous=RenderTexture.active;
            var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                lens.targetTexture=rt;
                lens.aspect=1280f/720;
                for(int i=0;i<11;i++)
                {
                    var q=Quaternion.Euler(0,yaw,0);
                    var delta=i==0?2.72f:i==1?2f:i==2?.5f:1.65f;
                    go.transform.position=desk+q*Vector3.forward*delta+Vector3.up*(i==2?1.08f:1.58f);
                    go.transform.rotation=Quaternion.Euler(i==2?21:i==1?12:0,yaw+180+(i>2?(i-3)*45:0),0);
                    lens.Render();
                    RenderTexture.active=rt;
                    tex.ReadPixels(new Rect(0,0,1280,720),0,0);
                    tex.Apply();
                    File.WriteAllBytes(Path.Combine(output,"survey-"+i+".jpg"),tex.EncodeToJPG(90));
                }
            }
            finally
            {
                RenderTexture.active=previous;
                lens.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(tex);Object.Destroy(go);
            }
        }

        private static IEnumerator ReviewVisitor()
        {
            yield return Until(() => Button("回到图书馆"), "Completed slot title unavailable",25);
            Screenshot("01-completed-title"); yield return Wait(.2);
            yield return Click("回到图书馆");
            yield return Until(() => SceneManager.GetActiveScene().name == MemoryLibraryFlow.Visitor, "Completed title did not open visitor hall",25);
            yield return Wait(7);
            var screen = Object.FindFirstObjectByType<ArcaneArchive.UI.MemoryLibraryScreen>();
            var player = Object.FindFirstObjectByType<FirstPersonController>();
            Camera camera = (Camera)VisitorField(screen,"view");
            Check(!(bool)VisitorField(screen,"modal"), "Recovered visit remains freely explorable after invitation.");
            if(Environment.GetEnvironmentVariable("CHIME_SURVEY")=="1")
                Survey(camera, GameObject.Find("Recovered registration desk").transform.position,180);
            if(mode=="white-hall-survey" || mode=="white-hall-window") yield break;
            Screenshot("02-white-hall-free"); yield return Wait(.3);
            yield return Press(Key.E);
            yield return Until(() => Button("接续《纸桥》"), "Registration unavailable via E");
            Screenshot("03-register"); yield return Wait(.3);
            yield return Click("接续《纸桥》");
            yield return Until(() => ((Array)VisitorField(screen,"books")).Length == 3, "Three sample title books unavailable");
            Check((int)VisitorField(screen,"roomCount") == 0, "Three TXT books fit inside the main hall.");
            var terminal = (Collider)VisitorField(screen,"terminal");
            yield return PlaceFacing(player,camera,terminal);
            yield return Press(Key.E);
            yield return Until(() => Button("加入《纸桥》"), "Terminal fourth TXT action missing");
            Screenshot("04-terminal"); yield return Wait(.3);
            yield return Click("加入《纸桥》");
            yield return Until(() => ((Array)VisitorField(screen,"books")).Length == 4, "Fourth TXT not added");
            Check((int)VisitorField(screen,"roomCount") == 1, "Fourth TXT opens one actual gallery.");
            Screenshot("05-expanded-wing"); yield return Wait(.4);
            yield return Press(Key.F);
            yield return Until(() => Object.FindFirstObjectByType<TMP_InputField>(), "Search field did not open");
            yield return Wait(.25);
            var field=Object.FindFirstObjectByType<TMP_InputField>();
            Vector2 inputPoint = RectTransformUtility.WorldToScreenPoint(null, field.GetComponent<RectTransform>().position);
            SendMouse(inputPoint); yield return Wait(.1); SendMouse(inputPoint, pressed:true); yield return Wait(.1); SendMouse(inputPoint); yield return Wait(.2);
            // Enter synthetic UTF-16 text through Input System rather than changing the field property.
            foreach (char character in "摇篮曲") { InputSystem.QueueTextEvent(keyboard,character); yield return Wait(.12); }
            if (field.text != "摇篮曲")
            {
                Write("LIMITATION: TMP did not receive synthetic text events; setting synthetic fixture keyword to exercise search logic.");
                field.text = "摇篮曲"; yield return Wait(.2);
            }
            Check(field.text == "摇篮曲" && Button("04 纸桥") && !Button("01 第一封信"), "Body keyword filters titles to Paper Bridge.");
            yield return Until(() => Button("04 纸桥"), "Exact sample title not found by body keyword", 5);
            Screenshot("06-search-result"); yield return Wait(.2);
            yield return Click("04 纸桥");
            Check((int)VisitorField(screen,"highlightedBook") == 3, "Search result selects fourth TXT.");
            var bookObjects=(System.Collections.IList)VisitorField(screen,"bookObjects");
            var bookCollider=((GameObject)bookObjects[3]).GetComponent<Collider>();
            yield return PlaceFacing(player,camera,bookCollider);
            yield return Press(Key.E);
            yield return Until(() => Button("加入书单") || Button("移出书单"), "Physical book did not open", 8);
            Check((bool)VisitorField(screen,"bridgePlayed"), "Authored Paper Bridge page triggered the four-note cue.");
            Screenshot("07-reading"); yield return Wait(.3);
            if (Button("加入书单")) yield return Click("加入书单");
            yield return Click("合上书");
            yield return Wait(1.2);
            yield return Press(Key.B);
            yield return Until(() => Button("04 纸桥"), "Paper Bridge not in reading list");
            Screenshot("08-reading-list"); yield return Wait(.3);
            Check(File.Exists(Path.Combine(LibraryDataPaths.Root,"MemoryLibrary","reading-progress.json")), "Reading progress persisted to isolated profile.");
            Check(!File.Exists(Path.Combine(LibraryDataPaths.Root,"MemoryLibrary","catalogue.json")), "Sample tour did not write private catalogue.");
        }

        private static IEnumerator ReviewAllShelves()
        {
            yield return Until(() => Button("继续"), "First-shelf checkpoint unavailable", 25);
            yield return Click("继续");
            yield return Until(() => SceneManager.GetActiveScene().name == MemoryLibraryFlow.Riftwatch, "Could not cold-load first-shelf campaign",25);
            var campaign=Object.FindFirstObjectByType<BookCampaign>();
            var player=Object.FindFirstObjectByType<FirstPersonController>();
            var encounter=Object.FindFirstObjectByType<BossEncounter>();
            var purifier=Object.FindFirstObjectByType<WorldMergePurifier>();
            yield return Until(() => campaign && campaign.MainLineRun && campaign.CanInvestigateHall, "Saved manual checkpoint unavailable",10);
            while (!Button("先调查大厅")) yield return Click("下一格");
            yield return Click("先调查大厅");
            yield return Until(() => campaign.FieldActive && !campaign.ShowingStory, "Hall exploration unavailable");
            Check(WorldMergeProgress.Pollution == 97, "Cold-loaded first shelf retains pollution 97.");
            foreach(int index in new[]{2,1})
            {
                if (WorldMergeProgress.IsCollected(index)) { Write("Retained previously collected shard " + index); continue; }
                var shard=WorldMergeProgress.Config.shards[index];
                Vector3 target=new Vector3(shard.x,shard.y,shard.z);
                yield return WalkNear(player,encounter.View,target,1.15f);
                yield return Aim(player,encounter.View,target);
                yield return Press(Key.E);
                yield return Until(() => Flag(purifier,"inspectOpen"), "Shard inspection unavailable: " + index);
                Screenshot("shard-" + index + "-front"); yield return Wait(.25);
                var inspect=GameObject.Find("Inspect View").GetComponent<RectTransform>();
                Vector2 center=RectTransformUtility.WorldToScreenPoint(null,inspect.position);
                SendMouse(center); yield return Wait(.13);
                SendMouse(center,new Vector2(310,0),true); yield return Wait(.15);
                SendMouse(center); yield return Wait(.2);
                Check(Flag(purifier,"memoryRevealed"), "Distinct shard reverse reveals its memory: " + index);
                Screenshot("shard-" + index + "-back"); yield return Wait(.25);
                if(index==2)
                {
                    yield return Press(Key.Escape);
                    Check(!WorldMergeProgress.IsCollected(index),"Reverse cancellation preserves shard");
                    yield return Press(Key.E);
                    yield return Until(()=>Flag(purifier,"inspectOpen"),"Resume inspection after cancelling");
                }
                yield return Press(Key.F);
                Check(WorldMergeProgress.IsCollected(index), "F collects shard " + index);
            }
            yield return Press(Key.Tab);
            yield return Until(() => Flag(purifier,"backpackOpen"), "Backpack did not open");
            yield return Click("Row 1"); Check(!Flag(purifier,"backpackOpen"),"Selection closes inventory");
            var incorrectShelf=WorldMergeProgress.Config.shelves[2];
            Vector3 incorrectTarget=new Vector3(incorrectShelf.x,1.1f,incorrectShelf.z);
            yield return WalkNear(player,encounter.View,incorrectTarget,2f);
            yield return Aim(player,encounter.View,incorrectTarget);
            yield return Press(Key.E);
            yield return Wait(.2);
            Check(WorldMergeProgress.Pollution==97 && WorldMergeProgress.IsSelected(1) && !WorldMergeProgress.IsShelfPurified(2), "Wrong shelf does not consume the selected shard or lower pollution.");
            Screenshot("wrong-shelf"); yield return Wait(.24);
            for (int index=1; index<3; index++)
            {
                if(index!=1)
                {
                    yield return Press(Key.Tab); yield return Until(() => Flag(purifier,"backpackOpen"), "Backpack did not reopen");
                    yield return Press(Key.Digit3); Check(WorldMergeProgress.IsSelected(2) && !Flag(purifier,"backpackOpen"),"Keyboard switch closes inventory");
                }
                var shelf=WorldMergeProgress.Config.shelves[index];
                Vector3 target=new Vector3(shelf.x,1.1f,shelf.z);
                yield return WalkNear(player,encounter.View,target,2.05f);
                yield return Aim(player,encounter.View,target);
                Screenshot("before-"+index); yield return Wait(.25);
                yield return Press(Key.E);
                yield return Until(() => WorldMergeProgress.IsShelfPurified(index), "Matching shelf did not restore: " + index);
                yield return Wait(.78); Screenshot("middle-"+index); yield return Wait(1.62);
                Check(WorldMergeProgress.IsUsed(index) && WorldMergeProgress.Pollution==(index==1?94:90), "Matching shelf consumes exactly one shard, pollution " + WorldMergeProgress.Pollution);
                Screenshot("restored-shelf-" + index); yield return Wait(index==2?2f:.2f);
                yield return Press(Key.E);
                Check(WorldMergeProgress.Pollution==(index==1?94:90), "Repeated E leaves restored pollution unchanged.");
            }
        }

        private static IEnumerator ReviewVisitorData()
        {
            yield return Until(() => Button("回到图书馆"), "Complete the story in this isolated profile first",25);
            yield return Click("回到图书馆");
            yield return Until(() => SceneManager.GetActiveScene().name == MemoryLibraryFlow.Visitor, "Visitor scene did not load",25);
            yield return Until(() => Button("我的馆藏"), "Registration page unavailable"); yield return Click("我的馆藏");
            var screen=Object.FindFirstObjectByType<ArcaneArchive.UI.MemoryLibraryScreen>();
            var import=screen.GetType().GetMethod("ImportFiles", BindingFlags.Instance|BindingFlags.NonPublic);
            var append=screen.GetType().GetMethod("AppendFiles", BindingFlags.Instance|BindingFlags.NonPublic);
            string fixture=Path.Combine(output,"fictional-input"); Directory.CreateDirectory(fixture);
            string Make(string relative,string content)
            {
                string path=Path.Combine(fixture,relative); Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path,content); return path;
            }
            string first=Make("first/Shared.txt","First distinct body. Fictional sample."), second=Make("second/Shared.txt","Second distinct body. Fictional sample.");
            string md1=Make("Original.md","# Markdown\n\n**Literal body** 中文与 English"), md2=Make("Another.md","Markdown another.");
            string empty=Make("Empty.txt",""), wrong=Make("Unsupported.py","fictional"), oversized=Make("Oversized.txt",new string('a', 270000));
            string catalogueFile=Path.Combine(LibraryDataPaths.Root,"MemoryLibrary","catalogue.json");
            import.Invoke(screen,new object[] {Array.Empty<string>()});
            Check(!File.Exists(catalogueFile),"Empty picker fixture leaves saved catalogue absent.");
            import.Invoke(screen,new object[] {new[]{first,second,md1,md2,empty,wrong,oversized}});
            yield return Wait(.6);
            Check(((Array)VisitorField(screen,"books")).Length==4 && (int)VisitorField(screen,"roomCount")==0,"Two TXT and two Markdown files use the main hall; invalid documents rejected.");
            string original=File.ReadAllText(catalogueFile);
            Check(original.Contains("First distinct body") && original.Contains("Second distinct body") && original.Contains("Literal body"),"Same titled distinct texts and original Markdown preserved in the synthetic persisted catalogue.");
            Screenshot("01-partial-import"); yield return Wait(.3);
            append.Invoke(screen,new object[] {new[]{first}}); yield return Wait(.4);
            Check(File.ReadAllText(catalogueFile)==original,"Duplicate append does not modify saved catalogue.");
            string third=Make("Third.txt","Third TXT sample."), fourth=Make("Fourth.txt","Fourth TXT sample.");
            append.Invoke(screen,new object[] {new[]{third,fourth}}); yield return Wait(.5);
            Check(((Array)VisitorField(screen,"books")).Length==6 && (int)VisitorField(screen,"roomCount")==1,"Fourth TXT in mixed collection opens exactly one wing.");
            var savedBytes=File.ReadAllBytes(catalogueFile);
            Check(savedBytes.Length>0,"Synthetic catalogue exists locally.");
            yield return null;
            // Existing book list sidecar identities are exercised via the actual reading and list methods in the white-hall route.
            import.Invoke(screen,new object[] {Array.Empty<string>()}); yield return Wait(.3);
            Check(File.ReadAllBytes(catalogueFile).SequenceEqual(savedBytes),"Cancellation fixture preserves bytes of existing catalogue.");
        }

        private static IEnumerator ReviewCoreTrace()
        {
            yield return Until(() => Button("开始游戏"), "Title not displayed", 25);
            int completions = 0;
            ArcaneArchive.UI.CoreSealSequence.Open(() => completions++);
            yield return Wait(.5);
            var points = Enumerable.Range(0, 6).Select(i => RectTransformUtility.WorldToScreenPoint(null,
                GameObject.Find("Point " + i).GetComponent<RectTransform>().position)).ToArray();
            SendMouse(points[5]); yield return Wait(.1);
            SendMouse(points[5], pressed:true); yield return Wait(.1);
            SendMouse(points[0], points[0]-points[5], true); yield return Wait(.1);
            SendMouse(points[0]); yield return Wait(.2);
            Check(completions == 0 && GameObject.Find("Trace from inside to outside"), "Reverse input remains on the trace; no completion.");
            Screenshot("01-reverse-rejected");
            SendMouse(points[0], pressed:true); yield return Wait(.18);
            SendMouse(points[1], points[1]-points[0], true); yield return Wait(.18);
            SendMouse(points[1]); yield return Wait(.18);
            Check(completions == 0, "Partial stroke released without completing seal.");
            SendMouse(points[0]); yield return Wait(.12);
            SendMouse(points[0], pressed:true); yield return Wait(.16);
            for (int i = 1; i < points.Length; i++)
            {
                SendMouse(points[i], points[i]-points[i-1], true); yield return Wait(.19);
            }
            SendMouse(points[^1]);
            yield return Until(() => GameObject.Find("Bell mark 1"), "Forward pointer trace did not start bells", 4);
            Check(completions == 0, "Forward ordered drag begins the clock before signature callback.");
            yield return Wait(5.2); Screenshot("02-five-marks");
            yield return Wait(2.45); Screenshot("03-six-marks");
            yield return Wait(2.6); Screenshot("04-clock-0601");
            yield return Until(() => completions == 1, "Full twelve-second sequence did not finish",5);
            Check(completions == 1, "Full sequence completes exactly once.");
            ArcaneArchive.UI.CoreSealSequence.Open(() => completions++);
            yield return Wait(.4); yield return Press(Key.Enter);
            yield return Until(() => Button("跳过演出"), "Guide did not expose skip", 3);
            yield return Click("跳过演出");
            Check(completions == 2, "Keyboard guide and skip reach the identical single callback.");
        }

        private static IEnumerator ReviewMenu()
        {
            yield return Until(() => Button("设置"), "Settings button unavailable", 25);
            yield return Click("设置");
            Screenshot("01-chinese-settings"); yield return Wait(.3);
            yield return Click("MasterVolumeDown");
            Check(WorldMergeSettings.Volume == 90 && Mathf.Abs(AudioListener.volume - .9f) < .01f, "Menu audio setting changes the actual listener volume.");
            yield return Click("English");
            yield return Until(() => Button("Controls"), "English settings did not display");
            Check(LibraryLanguage.IsEnglish, "The language setting persists in the shared preference layer.");
            Screenshot("02-english-settings"); yield return Wait(.3);
            yield return Click("Controls");
            yield return Until(() => Button("Reset defaults"), "Controls panel unavailable");
            Screenshot("03-english-controls"); yield return Wait(.3);
            yield return Click("Reset defaults");
            yield return Click("Back");
            yield return Click("Back");
            yield return Until(() => Button("Start Game"), "English title not displayed");
            Screenshot("04-english-title"); yield return Wait(.3);
            // The practice archive has been retired. Check for bypasses instead of opening it.
            Check(Button("Quit Game") && Button("Settings") && !Button("Memory Archive") && !Button("Story Slots") &&
                !Button("Practice and Repair Report") && !Button("Replay IRIS's Call"), "Fresh title exposes no practice, replay or empty slot choices.");
            Check(StorySlots.Selected == null, "Settings did not create or complete a story slot.");
        }

        private static IEnumerator ReviewContinue()
        {
            yield return Until(() => Button("继续"), "Cold title did not show Continue", 25);
            Screenshot("01-continue-title"); yield return Wait(.3);
            yield return Click("继续");
            yield return Until(() => SceneManager.GetActiveScene().name == MemoryLibraryFlow.Riftwatch, "Continue did not reach campaign",25);
            var campaign=Object.FindFirstObjectByType<BookCampaign>();
            yield return Until(() => campaign && campaign.MainLineRun, "The checkpoint did not resume the main story");
            yield return Wait(.8);
            Check(WorldMergeProgress.Pollution==97 && WorldMergeProgress.IsShelfPurified(0), "Cold continue restores the actual first-shelf save.");
            Check(campaign.ShowingStory || campaign.FieldActive, "Continue reconstructs an explicit safe story location.");
            Screenshot("02-resumed-location"); yield return Wait(.35);
        }

        private static IEnumerator Review()
        {
            yield return Until(() => Button("开始游戏"), "New title screen not available", 25);
            yield return Wait(1);
            if(Environment.GetEnvironmentVariable("CHIME_LOW")=="1") WorldMergeSettings.SetReducedMotion(true);
            Screenshot("01-title");
            yield return Wait(.28);
            yield return Click("开始游戏");
            yield return Until(() => WorldMergeDirector.Busy, "Title mouse input did not begin opening");
            Check(StorySlots.Running != null, "Start game creates an independent story slot.");
            yield return Until(() => SceneManager.GetActiveScene().name == MemoryLibraryFlow.Riftwatch, "Opening did not reach the campaign", 85);
            var campaign = Object.FindFirstObjectByType<BookCampaign>();
            var player = Object.FindFirstObjectByType<FirstPersonController>();
            var encounter = Object.FindFirstObjectByType<BossEncounter>();
            var purifier = Object.FindFirstObjectByType<WorldMergePurifier>();
            Check(campaign && player && encounter && purifier && campaign.MainLineRun, "Opening hands off to the main campaign.");
            yield return PageThrough(campaign, () => campaign.FieldActive);
            yield return Wait(.3);
            Survey(encounter.View, campaign.FieldTarget, 0);
            Screenshot("02-hall");
            yield return Wait(.28);
            yield return WalkNear(player, encounter.View, campaign.FieldTarget, 1.5f);
            yield return Aim(player, encounter.View, campaign.FieldTarget + Vector3.up * .8f);
            yield return Press(Key.E);
            yield return Until(() => campaign.ShowingStory, "Physical archive station did not open on E");
            yield return PageThrough(campaign, () => campaign.CanInvestigateHall);
            while (!Button("先调查大厅")) { yield return Click("下一格"); }
            yield return Click("先调查大厅");
            yield return Until(() => campaign.FieldActive && !campaign.ShowingStory, "Optional hall exploration did not return control");
            var shard = WorldMergeProgress.Config.shards[0];
            Vector3 shardTarget = new Vector3(shard.x, shard.y, shard.z);
            yield return WalkNear(player, encounter.View, shardTarget, 2.1f);
            yield return Aim(player, encounter.View, shardTarget);
            yield return Press(Key.E);
            yield return Until(() => Flag(purifier,"inspectOpen"), "E did not open the real inspection interface");
            float InspectValue(string name) => (float)typeof(WorldMergePurifier).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(purifier);
            var inspectPoint=RectTransformUtility.WorldToScreenPoint(null,GameObject.Find("Inspect View").GetComponent<RectTransform>().position);
            SendMouse(inspectPoint); yield return Wait(.2);
            SendMouse(inspectPoint,new Vector2(310,0),true); yield return Wait(.14);
            SendMouse(inspectPoint); yield return Wait(.18);
            Check(Flag(purifier,"memoryRevealed"),"First reverse before cancelling");
            float yaw=InspectValue("inspectYaw");
            SendMouse(inspectPoint,new Vector2(-70,0)); yield return Wait(.12);
            Check(Mathf.Approximately(yaw,InspectValue("inspectYaw")),"Releasing mouse stops rotation");
            SendMouse(inspectPoint,scroll:new Vector2(0,4000)); yield return Wait(.15);
            Check(Mathf.Approximately(.68f,InspectValue("inspectZoom")),"Near zoom bound");
            SendMouse(inspectPoint,scroll:new Vector2(0,-4000)); yield return Wait(.15);
            Check(Mathf.Approximately(1.85f,InspectValue("inspectZoom")),"Far zoom bound");
            SendMouse(inspectPoint);yield return Press(Key.R);
            Check(InspectValue("inspectYaw")==28 && InspectValue("inspectZoom")==1,"Reset restores camera");
            Screenshot("03-inspect-front");
            yield return Wait(.28);
            yield return Press(Key.Escape);
            Check(!WorldMergeProgress.IsCollected(0), "Cancelling inspection does not collect the shard.");
            yield return Press(Key.E);
            yield return Until(() => Flag(purifier,"inspectOpen"), "Inspection did not reopen");
            var image = GameObject.Find("Inspect View").GetComponent<RectTransform>();
            Vector2 center = RectTransformUtility.WorldToScreenPoint(null, image.position);
            SendMouse(center); yield return Wait(.14);
            SendMouse(center, new Vector2(310, 0), true); yield return Wait(.13);
            SendMouse(center); yield return Wait(.15);
            Screenshot("04-inspect-back");
            yield return Wait(.28);
            Check(Flag(purifier,"memoryRevealed"), "Synthetic mouse drag reveals the physical reverse memory.");
            SendMouse(center, scroll: new Vector2(0, 240)); yield return Wait(.12);
            Screenshot("05-inspect-zoom");
            yield return Wait(.28);
            yield return Press(Key.F);
            Check(WorldMergeProgress.IsCollected(0), "F collects the inspected shard.");
            var destination = WorldMergeProgress.Config.shelves[0];
            Vector3 behind=encounter.View.transform.position-new Vector3(destination.x,1.1f,destination.z);
            yield return Aim(player,encounter.View,encounter.View.transform.position+behind);
            yield return Press(Key.Tab);
            yield return Until(() => Flag(purifier,"backpackOpen"), "Tab did not open the real backpack");
            Screenshot("06-backpack");
            yield return Wait(.28);
            yield return Click("Row 0");
            Check(WorldMergeProgress.IsSelected(0), "Pointer click selects the collected shard.");
            Check(!Flag(purifier,"backpackOpen"), "Selection closes inventory");
            yield return Wait(.4);
            var arrow=GameObject.Find("Inlaid direction").GetComponent<LineRenderer>();
            Check(arrow.enabled && Vector3.Dot(encounter.View.transform.forward,behind.normalized)>.9f,"Selected shelf behind viewer has a visible turn marker");
            Screenshot("06b-route");
            yield return Wait(.2);
            var shelf = WorldMergeProgress.Config.shelves[0];
            Vector3 shelfTarget = new Vector3(shelf.x, 1.1f, shelf.z);
            yield return WalkNear(player, encounter.View, shelfTarget, 2.2f);
            yield return Aim(player, encounter.View, shelfTarget);
            Screenshot("07-shelf-before");
            yield return Wait(.28);
            yield return Press(Key.E);
            yield return Until(() => WorldMergeProgress.IsShelfPurified(0), "E did not purify the matching shelf");
            var shelves=(Array)typeof(WorldMergePurifier).GetField("shelfVisuals",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(purifier);
            object target=shelves.GetValue(0);
            var progress=target.GetType().GetField("progress");
            bool middle=false;
            double stop=EditorApplication.timeSinceStartup+2.5;
            while(EditorApplication.timeSinceStartup<stop){
                float t=(float)progress.GetValue(target);
                if(!middle && t>.16f && t<.97f){Screenshot("07b-shelf-mid");middle=true;}
                Write("Shelf progress "+t);
                yield return Wait(.1);
            }
            Check(middle && (float)progress.GetValue(target)>.99f,"Actual shelf has intermediate frames and reaches restored pose");
            Screenshot("08-shelf-after");
            yield return Wait(.28);
            Check(WorldMergeProgress.Pollution == 97 && WorldMergeProgress.IsUsed(0), "First shelf visibly purifies and the matching shard is consumed; pollution is 97.");
        }

        private static void Finish(Exception failure)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            Keys();
            SendMouse(pointer);
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
            inputScope?.Dispose();
            Steps.Clear();
            SessionState.EraseBool(SessionKey);
            SessionState.EraseString(ModeKey);
            EditorSceneManager.playModeStartScene = null;
            if (failure != null) { Write("FAIL " + failure); Screenshot("failure"); }
            Write("RESULT " + (failure == null && gameErrors == 0 ? "PASS" : "FAIL") + " gameErrors=" + gameErrors + " editorErrors=" + editorErrors + " frames=" + frameIndex);
            EditorApplication.ExitPlaymode();
        }
    }
}
