using System;
using System.Collections.Generic;
using ArcaneArchive.Core;
using ArcaneArchive.Interaction;
using ArcaneArchive.Player;
using ArcaneArchive.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ArcaneArchive.Visuals
{
    // Runtime-only purification example for the polluted hall (IMMonster_ThreeBoss_Book, main line only):
    // floating memory shards, an inspection view, a Tab memory backpack and corrupted side shelves that are
    // purified by selecting the matching shard. All persistent state lives in WorldMergeProgress.
    public sealed partial class WorldMergePurifier : MonoBehaviour
    {
        private const int InspectLayer = 27;
        private const float InspectDistance = 2.75f;

        public static bool BlocksGameMenu { get; private set; }
        // True while the crosshair rests on a memory shard or corrupted shelf, so E belongs to the purifier
        // and does not also open a nearby chapter station.
        public static bool ClaimsInteract { get; private set; }

        private WorldMergePurifyConfig config;
        private BookCampaign campaign;
        private RecoveryMenu menu;
        private FirstPersonController player;
        private BossEncounter encounter;
        private Camera view;
        private bool built;
        private bool builtWorld;
        private bool builtUi;

        private int hoverShard = -1;
        private int hoverShelf = -1;
        private bool hoverReady;
        private bool inspectOpen;
        private bool memoryRevealed;
        private int inspectIndex = -1;
        private bool backpackOpen;
        private float inspectYaw, inspectPitch, inspectZoom = 1f;
        private float toastUntil;
        private string toastText = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            BlocksGameMenu = false;
            ClaimsInteract = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryAttach(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            BlocksGameMenu = false;
            TryAttach(scene);
        }

        private static void TryAttach(Scene scene)
        {
            if (scene.name != "IMMonster_ThreeBoss_Book") return;
            if (FindFirstObjectByType<WorldMergePurifier>() != null) return;
            var controller = FindFirstObjectByType<FirstPersonController>();
            if (controller != null) controller.gameObject.AddComponent<WorldMergePurifier>();
        }

        private void Awake()
        {
            player = GetComponent<FirstPersonController>();
            menu = GetComponent<RecoveryMenu>();
            campaign = GetComponent<BookCampaign>();
            encounter = GetComponent<BossEncounter>();
            config = WorldMergePurifyConfig.Load();
            WorldMergeProgress.Load(config);
        }

        private void OnEnable()
        {
            WorldMergeProgress.Changed += OnProgressChanged;
        }

        private void OnDisable()
        {
            WorldMergeProgress.Changed -= OnProgressChanged;
            RestoreHallLights();
            ClaimsInteract = false;
            if (inspectOpen || backpackOpen)
            {
                inspectOpen = false;
                backpackOpen = false;
                BlocksGameMenu = false;
                if (inspectCam) inspectCam.enabled = false;
                if (inspectPanel) inspectPanel.SetActive(false);
                if (backpackPanel) backpackPanel.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            WorldMergeProgress.Changed -= OnProgressChanged;
            RestoreHallLights();
            BlocksGameMenu = false;
            DisposeInspectStage();
            if (inspectTexture) Destroy(inspectTexture);
            DisposeOwned();
            if (worldRoot) Destroy(worldRoot.gameObject);
        }

        private bool Active => campaign != null && campaign.MainLineRun;
        private bool CombatOrCinematic => campaign == null || campaign.CinematicPlaying || campaign.ShowingStory ||
                                          (encounter != null && (encounter.IsActive || encounter.DefeatPlaying));
        private bool Calm => Active && !CombatOrCinematic;
        private bool CanInteract => Calm && !menu.IsOpen && !BlocksGameMenu && player != null &&
                                    player.GameplayInputEnabled && player.CursorIsLocked && view != null;

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            view = encounter != null ? encounter.View : null;
            BuildWorld();
            BuildUi();
            RefreshHud();
            ApplyAllVisualStates();
        }

        private void Update()
        {
            EnsureBuilt();
            bool active = Active;
            ApplyHallAtmosphere();
            if (worldRoot && worldRoot.gameObject.activeSelf != active) worldRoot.gameObject.SetActive(active);
            bool showHud = Calm && backpackOpen && !menu.IsOpen;
            if (hudRoot && hudRoot.gameObject.activeSelf != showHud) hudRoot.gameObject.SetActive(showHud);
            if (!active)
            {
                ClaimsInteract = false;
                if (inspectOpen) CloseInspect(false);
                if (backpackOpen) CloseBackpack(false);
                if (irisNoise != null && irisNoise.isPlaying) irisNoise.Stop();
                return;
            }
            if (view == null && encounter != null) view = encounter.View;
            if (CombatOrCinematic && BlocksGameMenu)
            {
                if (inspectOpen) CloseInspect(true);
                if (backpackOpen) CloseBackpack(true);
            }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            UpdateWorld(dt);
            if (inspectOpen)
            {
                UpdateInspectInput();
                UpdateInspectVisual();
            }
            else if (backpackOpen)
            {
                UpdateBackpackInput();
            }
            else
            {
                UpdateWorldInput();
            }
            if (Time.unscaledTime >= lastRestoration + 1.4f && lastRestoration > 0 && CanInteract)
            {
                lastRestoration=-100f;
                ShowToast(WorldMergePurifyConfig.Pick("\u7eb8\u6865\u4e0a\u7684\u786c\u5e01\uff0c\u8fd8\u7559\u7740\u90a3\u9053\u7f3a\u53e3\u3002", "The coin on the paper bridge still has that notch."));
            }
            UpdateToast();
            UpdatePrompt();
            UpdateAtmosphere(dt);
        }

        // ---------------- world interaction ----------------

        private bool InteractPressed()
        {
            if (player != null && player.Bindings != null)
            {
                if (player.Bindings.SuppressInputThisFrame) return false;
                if (player.Bindings.InteractAction != null && player.Bindings.InteractPressed) return true;
            }
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        }

        private static bool TabPressed()
        {
            return TrackedView.ListPressed || Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
        }

        private static bool EscapePressed()
        {
            return TrackedView.Cancelled || Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        }

        private void UpdateWorldInput()
        {
            hoverShard = -1;
            hoverShelf = -1;
            hoverReady = false;
            ClaimsInteract = false;
            if (!CanInteract) return;
            if (TabPressed())
            {
                ToggleBackpack();
                return;
            }
            if (campaign && campaign.FieldStationReachable) return;
            FindTargets();
            ClaimsInteract = hoverShard >= 0 || hoverShelf >= 0;
            if (InteractPressed())
            {
                if (hoverShard >= 0) OpenInspect(hoverShard);
                else if (hoverShelf >= 0) TryPurify(hoverShelf);
            }
        }

        // The campaign and the purifier may update in either order. Rank visible memories once per
        // frame so the button, pointer and hint all resolve the same object, even after it is collected.
        int aimFrame = -1;
        int aimedShard = -1, aimedShelf = -1;
        float aimAngle, aimDepth;
        Vector3 aimPoint;
        internal bool HasMemoryAim
        {
            get
            {
                if (!isActiveAndEnabled || !CanInteract || !built) return false;
                if (aimFrame != Time.frameCount) ResolveMemoryAim();
                return aimedShard >= 0 || aimedShelf >= 0;
            }
        }

        internal bool MemoryCloserThan(Ray ray, Vector3 station)
        {
            if (!HasMemoryAim) return false;
            Vector3 delta = station - ray.origin;
            // A level gaze across a low station can graze the tall shelf behind it. Keep a deliberate
            // shelf aim, a selected match, a shard and a tracked ray on the normal ranking path.
            if (!TrackedView.Active && aimedShelf >= 0 && aimDepth > delta.magnitude &&
                aimAngle > 6f && ray.direction.y <= .1f &&
                !WorldMergeProgress.IsSelected(config.ShardIndexForShelf(aimedShelf)) &&
                Vector3.Angle(Vector3.ProjectOnPlane(ray.direction, Vector3.up),
                    Vector3.ProjectOnPlane(delta, Vector3.up)) < 9f)
                return false;
            return PreferAim(aimAngle, aimDepth, Vector3.Angle(ray.direction, delta), delta.magnitude);
        }

        // Within a narrow aiming tie, favour the foreground object.
        static bool PreferAim(float angle, float depth, float otherAngle, float otherDepth) =>
            Mathf.Abs(angle - otherAngle) < 1f ? depth < otherDepth : angle < otherAngle;

        void ResolveMemoryAim()
        {
            aimFrame = Time.frameCount;
            aimedShard = aimedShelf = -1;
            aimAngle = aimDepth = float.PositiveInfinity;
            var ray = TrackedView.Active ? TrackedView.Sample(view).Pointer :
                new Ray(view.transform.position,view.transform.forward);
            void Consider(Vector3 target, float limit, int shard, int shelf, Transform owner)
            {
                Vector3 delta = target - ray.origin;
                float distance = delta.magnitude;
                if (distance < .05f || (shard >= 0 && distance > config.collectibleRange)) return;
                float angle = Vector3.Angle(ray.direction, delta);
                if (angle > limit || !PreferAim(angle,distance,aimAngle,aimDepth)) return;
                if (!InteractionSight.IsClear(player.transform,ray.origin,target,owner)) return;
                if (TrackedView.Active && !InteractionSight.IsClear(player.transform,view.transform.position,target,owner)) return;
                aimAngle = angle;
                aimDepth = distance;
                aimedShard = shard;
                aimedShelf = shelf;
                aimPoint = ray.GetPoint(distance);
                if (shelf >= 0 && shelfVisuals[shelf].body.Raycast(ray,out var hit,distance)) aimPoint = hit.point;
            }

            for (int i=0; i<config.shards.Length; i++)
                if (ShardVisibleInWorld(i))
                    Consider(ShardBasePosition(i),config.inspectAimDegrees,i,-1,shardVisuals[i].root.transform);
            for (int i=0; i<config.shelves.Length; i++)
            {
                if (WorldMergeProgress.IsShelfPurified(i)) continue;
                Transform cabinet = shelfVisuals[i].root.transform;
                Vector3 flat = cabinet.position - player.transform.position;
                flat.y = 0;
                if (flat.sqrMagnitude > config.shelfRange * config.shelfRange) continue;
                Consider(cabinet.position + Vector3.up * 1.12f,config.shelfAimDegrees,-1,i,cabinet);
            }
        }

        private void FindTargets()
        {
            if (!HasMemoryAim) return;
            hoverShard = aimedShard;
            hoverShelf = aimedShelf;
            if (hoverShelf >= 0)
            {
                int shard = config.ShardIndexForShelf(hoverShelf);
                hoverReady = shard >= 0 && WorldMergeProgress.IsSelected(shard);
            }
            if (TrackedView.Active) TrackedAimGuide.Target(view,aimPoint,hoverShard >= 0 || hoverReady);
        }

        private bool ShardInWorld(int index)
        {
            if (config == null || config.shards == null || index < 0 || index >= config.shards.Length) return false;
            if (WorldMergeProgress.IsCollected(index) || WorldMergeProgress.IsUsed(index)) return false;
            int shelf = config.ShelfIndexForShard(index);
            return shelf < 0 || !WorldMergeProgress.IsShelfPurified(shelf);
        }

        private bool ShardVisibleInWorld(int index)
        {
            if (!ShardInWorld(index)) return false;
            return shardVisuals == null || index >= shardVisuals.Length || shardVisuals[index] == null || shardVisuals[index].root.activeSelf;
        }

        private Vector3 ShardBasePosition(int index)
        {
            Vector3 basePos = new Vector3(config.shards[index].x, config.shards[index].y, config.shards[index].z);
            if (shardVisuals != null && index < shardVisuals.Length && shardVisuals[index] != null)
                return shardVisuals[index].root.transform.position;
            return basePos;
        }

        // ---------------- inspection ----------------

        private void OpenInspect(int index)
        {
            if (index < 0 || index >= config.shards.Length) return;
            if (!ShardInWorld(index)) return;
            EnsureInspectStage();
            inspectOpen = true;
            inspectIndex = index;
            BlocksGameMenu = true;
            if (player)
            {
                player.SetGameplayInputEnabled(false);
                player.SetCursorLocked(false);
            }
            memoryRevealed = false;
            inspectYaw = 28f;
            inspectPitch = 10f;
            inspectZoom = 1f;
            ApplyInspectVisuals();
            if (inspectName) inspectName.text = config.ShardName(index);
            if (inspectMemory) inspectMemory.text = WorldMergePurifyConfig.Pick("转到背面，寻找藏在碎片里的记忆。", "Turn the object to find the memory on its reverse.");
            if (inspectSub) inspectSub.text = WorldMergePurifyConfig.Pick("记忆碎片", "Memory shard");
            if (inspectHint) inspectHint.text = TrackedView.Active
                ? WorldMergePurifyConfig.Pick("右扳机确认 · 取消后碎片仍在原地。", "Right trigger to confirm. Cancel leaves the shard in place.")
                : WorldMergePurifyConfig.Pick("R 复位视角 · 取消后碎片仍在原地。", "R resets view · cancelling leaves the shard in place.");
            if (inspectPanel) inspectPanel.SetActive(true);
            if (inspectCam)
            {
                inspectCam.enabled = true;
                UpdateInspectVisual();
            }
            HideWorldPromptNow();
            hoverShard = -1;
            hoverShelf = -1;
        }

        private void UpdateInspectInput()
        {
            if (EscapePressed())
            {
                CloseInspect();
                return;
            }
            if (Keyboard.current != null && (Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
            {
                CollectInspect();
                return;
            }
            if (Keyboard.current?.rKey.wasPressedThisFrame == true) { inspectYaw = 28; inspectPitch = 10; inspectZoom = 1; }
            if (TrackedView.Active && inspectIndex >= 0)
            {
                var axis = TrackedView.Sample(view).Navigate;
                if (axis.sqrMagnitude > .04f)
                {
                    float turn = Mathf.Min(.05f, Time.unscaledDeltaTime) * 122f;
                    inspectYaw += axis.x * turn;
                    inspectPitch = Mathf.Clamp(inspectPitch - axis.y * turn, -80, 80);
                }
            }
            if (Mouse.current == null || inspectIndex < 0) return;
            bool overUi = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (Mouse.current.leftButton.isPressed && !overUi)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                inspectYaw += delta.x * 0.55f;
                inspectPitch = Mathf.Clamp(inspectPitch - delta.y * 0.5f, -80f, 80f);
            }
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f) inspectZoom = Mathf.Clamp(inspectZoom - scroll * 0.0009f, 0.68f, 1.85f);
        }

        private void UpdateInspectVisual()
        {
            if (inspectModel == null || inspectCam == null) return;
            inspectModel.localRotation = Quaternion.Euler(inspectPitch, inspectYaw, 0f);
            if (!memoryRevealed && Mathf.Abs(Mathf.DeltaAngle(0, inspectYaw)) >= 120)
            {
                memoryRevealed = true;
                if (inspectMemory) inspectMemory.text = config.ShardMemory(inspectIndex);
            }
            inspectCam.transform.localPosition = new Vector3(0f, 0f, -InspectDistance * inspectZoom);
        }

        private void CollectInspect()
        {
            if (!inspectOpen || inspectIndex < 0) return;
            int index = inspectIndex;
            if (WorldMergeProgress.Collect(index))
            {
                ShowToast(WorldMergePurifyConfig.Pick("已收进记忆背包：", "Stored in memory backpack: ") + config.ShardName(index) +
                          (TrackedView.Active ? WorldMergePurifyConfig.Pick("   左主键打开背包","   Left primary to open bag") : WorldMergePurifyConfig.Pick("    [Tab] 打开记忆背包", "    [Tab] Open backpack")));
            }
            else ShowToast(WorldMergePurifyConfig.Pick("\u672a\u80fd\u4fdd\u5b58", "Could not save. Try again."));
            CloseInspect(true);
        }

        private void CloseInspect(bool restoreInput = true)
        {
            inspectOpen = false;
            inspectIndex = -1;
            if (inspectCam) inspectCam.enabled = false;
            if (inspectPanel) inspectPanel.SetActive(false);
            BlocksGameMenu = backpackOpen;
            if (restoreInput && !backpackOpen && player)
            {
                player.SetGameplayInputEnabled(true);
                player.SetCursorLocked(true);
                player.WaitForReleasedControls();
            }
        }

        // ---------------- backpack ----------------

        private void ToggleBackpack()
        {
            if (inspectOpen) return;
            if (!backpackOpen)
            {
                if (!Active || CombatOrCinematic || menu.IsOpen) return;
                toastUntil = 0;
                backpackOpen = true;
                BlocksGameMenu = true;
                if (player)
                {
                    player.SetGameplayInputEnabled(false);
                    player.SetCursorLocked(false);
                }
                RefreshBackpackRows();
                if (backpackPanel) backpackPanel.SetActive(true);
                HideWorldPromptNow();
                hoverShard = -1;
                hoverShelf = -1;
            }
            else CloseBackpack();
        }

        private void CloseBackpack(bool restoreInput = true)
        {
            backpackOpen = false;
            if (backpackPanel) backpackPanel.SetActive(false);
            BlocksGameMenu = inspectOpen;
            if (restoreInput && !inspectOpen && player && Active)
            {
                player.SetGameplayInputEnabled(true);
                player.SetCursorLocked(true);
                player.WaitForReleasedControls();
            }
        }

        private void UpdateBackpackInput()
        {
            if (EscapePressed() || TabPressed()) { CloseBackpack(); return; }
            var keys = Keyboard.current;
            if (keys == null) return;
            int index = keys.digit1Key.wasPressedThisFrame ? 0 : keys.digit2Key.wasPressedThisFrame ? 1 : keys.digit3Key.wasPressedThisFrame ? 2 : -1;
            if (index >= 0 && index < config.shards.Length && WorldMergeProgress.IsShardAvailable(index))
                OnBackpackRowClicked(index);
        }

        // ---------------- purification ----------------

        private void TryPurify(int shelfIndex)
        {
            if (shelfIndex < 0 || shelfIndex >= config.shelves.Length) return;
            if (WorldMergeProgress.IsShelfPurified(shelfIndex)) return;
            int shard = config.ShardIndexForShelf(shelfIndex);
            string shelfName = config.ShelfName(shelfIndex);
            if (shard < 0) return;
            string shardName = config.ShardName(shard);
            if (!WorldMergeProgress.IsCollected(shard))
            {
                ShowToast(WorldMergePurifyConfig.Pick("缺少对应的记忆碎片——需要「", "Missing memory shard — needs \"") + shardName + WorldMergePurifyConfig.Pick("」", "\""));
                return;
            }
            if (!WorldMergeProgress.IsShardAvailable(shard))
            {
                ShowToast(WorldMergePurifyConfig.Pick("该碎片已用于净化。", "That shard has already been used."));
                return;
            }
            if (WorldMergeProgress.Selected != shard)
            {
                int selected = WorldMergeProgress.Selected;
                if (selected < 0)
                    ShowToast(TrackedView.Active
                        ? WorldMergePurifyConfig.Pick("左主键打开背包，用右扳机选中「"+shardName+"」","Left primary to open bag, right trigger to select "+shardName)
                        : WorldMergePurifyConfig.Pick("请先按 Tab 打开记忆背包，选中「" + shardName + "」", "Press Tab, open the backpack and select \"" + shardName + "\""));
                else
                    ShowToast(WorldMergePurifyConfig.Pick("选中的「" + config.ShardName(selected) + "」不匹配——需要「" + shardName + "」", "Selected \"" + config.ShardName(selected) + "\" does not match — needs \"" + shardName + "\""));
                return;
            }
            int before = WorldMergeProgress.Pollution;
            // Changed is synchronous. Do not let restoration overwrite the initial pose.
            changingShelf = shelfIndex;
            try
            {
                if (!WorldMergeProgress.Purify(shelfIndex))
                {
                    ShowToast(WorldMergePurifyConfig.Pick("未能保存，请重试", "Could not save. Try again."));
                    return;
                }
            }
            finally { changingShelf = -1; }
            int after = WorldMergeProgress.Pollution;
            if (shelfVisuals != null && shelfIndex < shelfVisuals.Length && shelfVisuals[shelfIndex] != null)
                BeginPurifyAnimation(shelfVisuals[shelfIndex]);
            int other = config.ShardIndexForShelf(shelfIndex);
            if (other >= 0 && shardVisuals != null && other < shardVisuals.Length && shardVisuals[other] != null)
                shardVisuals[other].root.SetActive(false);
            EmitGoldBurst(new Vector3(config.shelves[shelfIndex].x, 0f, config.shelves[shelfIndex].z), config.shelves[shelfIndex].yaw);
            if (purifyAudio != null) purifyAudio.PlayOneShot(purifyClip, 0.55f);
            string pollutionNote = before != after
                ? WorldMergePurifyConfig.Pick(" · 污染值 " + before + " → " + after, " · Pollution " + before + " → " + after)
                : "";
            ShowToast(WorldMergePurifyConfig.Pick("净化成功 · ", "Purified · ") + shelfName + pollutionNote);
            hoverShelf = -1;
            hoverReady = false;
        }

        // ---------------- progress / notifications ----------------

        private int changingShelf = -1;
        private void OnProgressChanged()
        {
            EnsureBuilt();
            RefreshHud();
            if (!builtWorld) return;
            ApplyAllVisualStates(true);
            if (backpackOpen) RefreshBackpackRows();
        }

        private void ApplyAllVisualStates(bool skipAnimating = false)
        {
            if (!builtWorld) return;
            for (int i = 0; i < config.shelves.Length && shelfVisuals != null && i < shelfVisuals.Length; i++)
            {
                var visual = shelfVisuals[i];
                if (visual == null) continue;
                if (skipAnimating && (i == changingShelf || visual.animating)) continue;
                bool purified = WorldMergeProgress.IsShelfPurified(i);
                visual.progress = purified ? 1f : 0f;
                visual.animating = false;
            }
            for (int i = 0; i < config.shards.Length && shardVisuals != null && i < shardVisuals.Length; i++)
            {
                var visual = shardVisuals[i];
                if (visual == null) continue;
                bool visible = ShardInWorld(i);
                if (visual.root.activeSelf != visible) visual.root.SetActive(visible);
            }
            RefreshBackpackRows();
        }

        internal void ShowStoryToast(string message) => ShowToast(message);

        private void ShowToast(string message)
        {
            toastText = message ?? "";
            toastUntil = Time.unscaledTime + 3.4f;
            if (toastLabel) toastLabel.text = toastText;
        }

        private void UpdateToast()
        {
            if (!toastLabel || !toastRoot) return;
            float remaining = toastUntil - Time.unscaledTime;
            bool visible = remaining > 0f && toastText.Length > 0 && !menu.IsOpen && !campaign.ShowingStory && !BlocksGameMenu;
            if (toastRoot.activeSelf != visible) toastRoot.SetActive(visible);
            if (!visible) return;
            float alpha = Mathf.Clamp01(remaining / 0.45f);
            var c = toastLabel.color;
            c.a = alpha;
            toastLabel.color = c;
            if (toastBack) { var bc = toastBack.color; bc.a = 0.78f * alpha; toastBack.color = bc; }
        }

        private void UpdatePrompt()
        {
            if (Time.unscaledTime < toastUntil) { HideWorldPromptNow(); return; }
            if (!promptRoot || !promptLabel) return;
            string message = "";
            // Use the same choice for the input and both prompts.
            bool stationHere = campaign != null && campaign.FieldStationReachable;
            if (!stationHere && !BlocksGameMenu && CanInteract && hoverShard < 0 && hoverShelf < 0)
            {
                hoverShard = -1;
                hoverShelf = -1;
                hoverReady = false;
                FindTargets();
            }
            if (!stationHere && !BlocksGameMenu && CanInteract)
            {
                if (hoverShard >= 0)
                {
                    message = "[" + player.Bindings.Display("Interact") + "] " + WorldMergePurifyConfig.Pick("检视记忆碎片 · ", "Inspect memory shard · ") + config.ShardName(hoverShard);
                }
                else if (hoverShelf >= 0)
                {
                    int shelf = hoverShelf;
                    int shard = config.ShardIndexForShelf(shelf);
                    string shelfName = config.ShelfName(shelf);
                    string shardName = shard >= 0 ? config.ShardName(shard) : "";
                    if (hoverReady)
                        message = "[" + player.Bindings.Display("Interact") + "] " + WorldMergePurifyConfig.Pick("净化书架 · ", "Purify shelf · ") + shelfName;
                    else if (shard >= 0 && !WorldMergeProgress.IsCollected(shard))
                        message = shelfName + WorldMergePurifyConfig.Pick(" · 缺少「", " · Missing \"") + shardName + WorldMergePurifyConfig.Pick("」——在大厅中寻找发光的记忆碎片", "\" — look for a glowing memory shard in the hall");
                    else if (WorldMergeProgress.Selected < 0)
                        message = TrackedView.Active ? shelfName + WorldMergePurifyConfig.Pick(" · 左主键打开背包，选中"," · Left primary to open bag and select ") + shardName
                            : shelfName + WorldMergePurifyConfig.Pick(" · 需要先在记忆背包 [Tab] 选中「", " · Select \"") + shardName + WorldMergePurifyConfig.Pick("」碎片", "\" in the backpack [Tab]");
                    else
                        message = shelfName + WorldMergePurifyConfig.Pick(" · 选中的「", " · Selected \"") + config.ShardName(WorldMergeProgress.Selected) + WorldMergePurifyConfig.Pick("」不匹配，需要「", "\" does not match, needs \"") + shardName + WorldMergePurifyConfig.Pick("」", "\"");
                }
            }
            bool show = message.Length > 0;
            ClaimsInteract = show && (hoverShard >= 0 || hoverShelf >= 0);
            if (promptRoot.activeSelf != show) promptRoot.SetActive(show);
            if (show && promptLabel.text != message) promptLabel.text = message;
            if (promptLabel) promptLabel.color = hoverReady ? new Color(1f, 0.9f, 0.66f, 1f) : new Color(0.94f, 0.89f, 0.81f, 1f);
        }

        private void HideWorldPromptNow()
        {
            if (promptRoot) promptRoot.SetActive(false);
        }
    }
}
