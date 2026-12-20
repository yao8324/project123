using static ArcaneArchive.Core.RiftText;
using System;
using System.Collections.Generic;
using System.IO;
using ArcaneArchive.Interaction;
using ArcaneArchive.Knowledge;
using TMPro;
using UnityEngine;

namespace ArcaneArchive.UI
{
    public sealed partial class RecoveryMenu
    {
        private ForbiddenBookArchive forbiddenArchive;
        private ForbiddenBook pendingForbiddenBook;
        [SerializeField] private ForbiddenBookSealStand archiveShelf;
        [SerializeField] private Renderer memoryCircle;
        [SerializeField] private GameObject carriedBookPrefab;
        private ForbiddenBookSealStand sealStand;
        private bool archiveExploration;
        private DemoBookRecord archiveReadingRecord;
        private Page archiveReadingReturn;
        private TMP_Text archiveObjective;
        private string archiveStatus = "";
        private string archiveQuery = "";
        private int archiveSearchPage;
        private const int ArchiveResultsPerPage = 4;

        private ForbiddenBookArchive Archive => forbiddenArchive ??=
            new ForbiddenBookArchive(Path.Combine(Campaign && Campaign.MainLineRun ? ArcaneArchive.Core.StorySlots.RunRoot : ArcaneArchive.Core.LibraryDataPaths.Root, "ForbiddenArchive"));

        internal void ResetForbiddenArchiveVisit()
        {
            forbiddenArchive = null;
            if (archiveShelf) archiveShelf.ClearVisit();
            sealStand = null;
            archiveExploration = false;
            pendingForbiddenBook = null;
            archiveStatus = "";
            ClearCarriedBookPresentation();
            ClearArchiveStoryProps();
        }

        private static string MemoryCircleName => T("记忆上传阵");
        private bool StoryArchive => Campaign && Campaign.MainLineRun && Campaign.FilingArchive;
        internal bool ArchiveGuidanceActive => archiveExploration;
        internal bool IsCarryingArchiveBook => sealStand && sealStand.IsPending;
        private bool SeekingMemoryCircle => archiveExploration && memoryCircle && !HasStoryTarget &&
            !(sealStand && sealStand.IsPending) && !(Campaign && Campaign.ArchiveWardUnlocked);
        private Vector3 MemoryCircleCenter => memoryCircle.bounds.center;
        private float MemoryCircleRadius => Mathf.Min(memoryCircle.bounds.extents.x, memoryCircle.bounds.extents.z);
        private bool AtMemoryCircle
        {
            get
            {
                if (!SeekingMemoryCircle) return false;
                Vector3 offset = player.transform.position - MemoryCircleCenter;
                return Mathf.Abs(offset.y) < 1.2f &&
                    new Vector2(offset.x, offset.z).sqrMagnitude <= Mathf.Pow(MemoryCircleRadius, 2);
            }
        }

        internal void BeginArchiveExploration()
        {
            if (!archiveShelf || !memoryCircle)
            {
                SetArchiveStatus(T("本场景缺少记忆上传阵或封藏架。"));
                return;
            }

            if (archiveShelf.IsOutside(player.transform.position) && !EnterArchiveFloor(MemoryCircleCenter))
            {
                SetArchiveStatus(T("守藏院入口暂时被挡住。"));
                return;
            }
            archiveExploration = true;
            archiveShelf.EnableNavigation();
            // The scene-specific archive belongs to this story ID. A filed record already
            // exists on disk before the player approaches the shelf.
            if (StoryArchive && !Campaign.ArchiveWardUnlocked && !IsCarryingArchiveBook)
            {
                try
                {
                    var book = Archive.Search("现场记忆").Find(b => b.Title == "现场记忆");
                    if (book != null)
                    {
                        pendingForbiddenBook = book;
                        OnArchiveImported(true);
                        return;
                    }
                }
                catch (Exception e) when (IsArchiveError(e)) { SetArchiveStatus(e.Message); }
            }
            refreshRouteAt = 0;
            if (StoryArchive) FaceArchiveRoute(MemoryCircleCenter);
            Resume();
        }

        // Set the initial facing under the comic/record overlay only. During
        // exploration the player always retains control of the camera.
        private void FaceArchiveRoute(Vector3 goal)
        {
            Vector3 from=player.transform.position;
            shelfPath ??= new UnityEngine.AI.NavMeshPath();
            var path=archiveShelf.GetRoute(from,goal,shelfPath);
            foreach (var corner in path)
            {
                Vector3 direction=Vector3.ProjectOnPlane(corner-from,Vector3.up);
                if(direction.sqrMagnitude<.36f) continue;
                player.transform.rotation=Quaternion.LookRotation(direction);
                break;
            }
        }

        internal bool TryUseMemoryCircle(bool pressed)
        {
            if (!AtMemoryCircle) return false;
            ShowPrompt("[" + player.Bindings.Display("Interact") + (StoryArchive ? ArcaneArchive.Core.LibraryLanguage.L("] 确认现场记录", "] Confirm field record") : T("] 在魔法阵上传记忆")));
            if (pressed) ShowPage(Page.Upload);
            return true;
        }

        private void UpdateForbiddenArchiveObjective()
        {
            bool carrying = IsCarryingArchiveBook;
            bool filing = Campaign && Campaign.FilingArchive;
            bool visible = canvasObject && !IsOpen && (carrying || filing || SeekingMemoryCircle || HasStoryTarget);
            if (carrying && ArcaneArchive.Core.TrackedView.Active && promptObject && promptObject.activeSelf)
                visible = false;
            // Let the embers carry the route. Show instructions during a transfer
            // or as a fallback if no walkable path was found.
            if ((!carrying && AtMemoryCircle) || (!StoryArchive && shelfGuide && shelfGuide.isActiveAndEnabled &&
                !(filing && Campaign.ArchiveWardUnlocked))) visible=false;
            if (!visible)
            {
                if (archiveObjective) archiveObjective.transform.parent.gameObject.SetActive(false);
                return;
            }

            if (!archiveObjective)
            {
                var card = Panel(canvasObject.transform, "ArchiveObjective", new Vector2(0, -20), new Vector2(580, 38), new Color(0,0,0,.28f));
                var rect = (RectTransform)card.transform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1f);
                card.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                archiveObjective = Label(card.transform, "", Vector2.zero, new Vector2(560, 42), 20, paper);
            }

            archiveObjective.transform.parent.gameObject.SetActive(true);
            archiveObjective.text = filing && Campaign.ArchiveWardUnlocked ? T("护印已获得 · 打开菜单接通外环中继") :
                HasStoryTarget ? T("当前目标 · ") + T(StoryTarget.action) :
                carrying ? (StoryArchive ? ArcaneArchive.Core.LibraryLanguage.L("将记录放入发光书架", "Place the record on the glowing shelf") : T("当前目标 · 把手中的禁书带到发白光的书架")) :
                StoryArchive ? ArcaneArchive.Core.LibraryLanguage.L("当前目标 · 走进白光法阵，确认现场记录", "Objective · Enter the white circle and confirm the field record") :
                T("当前目标 · 走进地上的魔法阵，上传记忆");
        }

        private void BuildForbiddenArchive(Transform parent)
        {
            bool storyVisit = Campaign && Campaign.FilingArchive;
            bool hasPower = storyVisit && Campaign.ArchiveWardUnlocked;
            bool canUpload = AtMemoryCircle;
            if (StoryArchive && canUpload)
            {
                Label(parent, ArcaneArchive.Core.LibraryLanguage.L("第一次写入明天", "Writing Tomorrow"), new Vector2(0, 115), new Vector2(550, 48), 28, brass);
                Label(parent, ArcaneArchive.Core.LibraryLanguage.L("IRIS：你刚才来这里的时候，门外亮着几盏灯？\n\n门外只有一盏灯。你那边呢？", "IRIS: How many lamps were lit outside the door when you arrived?\n\nOnly one lamp is lit outside. What about your side?"), new Vector2(0, 23), new Vector2(560, 120), 21, paper);
                BookButton(parent, ArcaneArchive.Core.LibraryLanguage.L("确认现场记录", "Confirm Field Record"), new Vector2(0,-70), new Vector2(360, 46), ImportArchiveSample, true, false);
                return;
            }
            Label(parent, canUpload ? T("记忆上传阵") : T("守藏院 · 禁书馆藏"),
                new Vector2(0, 165), new Vector2(830, 44), 29, brass);
            Label(parent, canUpload ? T("上传一段记忆。魔法阵会把它凝成一本禁书。") :
                    hasPower ? T("禁书已封藏。你可以接通外环中继。") : T("站到地面的魔法阵中即可上传记忆。"),
                new Vector2(0, 112), new Vector2(825, 52), 20, paper);
            if (canUpload)
            {
                Button(parent, T("选择示例记忆"), new Vector2(-175, 54), new Vector2(300, 43), ImportArchiveSample);
                Button(parent, T("选择本地文件"), new Vector2(175, 54), new Vector2(300, 43), ImportArchiveFile);
            }
            var status = Label(parent, archiveStatus, new Vector2(0, -8), new Vector2(820, 57), 20, paper);
            status.richText = false;

            if (pendingForbiddenBook != null)
            {
                var book = Label(parent, T(pendingForbiddenBook.Title) + (pendingForbiddenBook.IsSealed ? T(" · 已封藏") : T(" · 待封藏")),
                    new Vector2(0, -56), new Vector2(820, 34), 21, brass);
                book.richText = false;
                Button(parent, T("阅读这本书"), new Vector2(170, -111), new Vector2(300, 42),
                    () => ReadArchiveBook(pendingForbiddenBook));
            }

            if (hasPower)
                Button(parent, T("接通外环中继"), new Vector2(165, -172), new Vector2(320, 44),
                    () => Campaign.AdvanceAfterArchive());
            Button(parent, T("检索馆藏"), new Vector2(-165, -172), new Vector2(250, 44), () => ShowPage(Page.Search));
            footer.text = T("支持 UTF-8 TXT / Markdown · 每个文件最多 256 KB");
        }

        private void ImportArchiveSample()
        {
            if (!AtMemoryCircle) return;
            if (StoryArchive)
            {
                try
                {
                    pendingForbiddenBook = Archive.ImportSample("现场记忆", "井底三处锚点已关闭，残留灵魂已处理。\n门外只有一盏灯。你那边呢？", out var existed);
                    OnArchiveImported(existed);
                }
                catch (Exception exception) when (IsArchiveError(exception)) { SetArchiveStatus(exception.Message); }
                return;
            }
            var sample = Resources.Load<TextAsset>("ForbiddenArchive/封印术残卷");
            if (!sample)
            {
                SetArchiveStatus(T("示例禁书缺失。你仍可选择本地文本。"));
                return;
            }

            try
            {
                pendingForbiddenBook = Archive.ImportSample(sample.name, sample.text, out var existed);
                OnArchiveImported(existed);
            }
            catch (Exception exception) when (IsArchiveError(exception))
            {
                SetArchiveStatus(exception.Message);
            }
        }

        private void ImportArchiveFile()
        {
            if (!AtMemoryCircle) return;
            if (ArcaneArchive.Core.TrackedView.Active) { ShowPage(Page.LocalFiles); return; }
            try { ImportArchivePath(ForbiddenBookFilePicker.SelectText()); }
            catch (Exception exception) when (IsArchiveError(exception)) { SetArchiveStatus(exception.Message); }
        }

        private void ImportArchivePath(string path)
        {
            if (!AtMemoryCircle) { ShowPage(Page.Upload); return; }
            try
            {
                if (string.IsNullOrEmpty(path))
                {
                    SetArchiveStatus(T("已取消选择，可以重新选择文件。"));
                    return;
                }
                pendingForbiddenBook = Archive.ImportFile(path, out var existed);
                OnArchiveImported(existed);
            }
            catch (Exception exception) when (IsArchiveError(exception))
            {
                SetArchiveStatus(exception.Message);
            }
        }

        private void OnArchiveImported(bool existed)
        {
            archiveStatus = existed ? T("馆藏已有这段记忆，已找到原书。") : T("记忆已凝成禁书。");
            sealStand = archiveShelf;
            sealStand.StartVisit(SealCarriedBook);
            refreshRouteAt = 0;
            bookManifestedAt = Time.unscaledTime;
            if (StoryArchive) FaceArchiveRoute(archiveShelf.ApproachPoint);
            Resume();
        }

        internal ForbiddenBookSealStand NearbyCarriedShelf(Camera view, float distance) =>
            sealStand && sealStand.CanInteractFrom(view, distance) ? sealStand : null;

        private void SealCarriedBook()
        {
            if (pendingForbiddenBook == null || IsOpen) return;
            try
            {
                Archive.Seal(pendingForbiddenBook);
                sealStand.MarkSealed();
                HidePrompt();
                ClearCarriedBookPresentation();
                if (!(Campaign && Campaign.FilingArchive)) archiveShelf.EnableNavigation();
                bool acquired = Campaign && Campaign.UnlockArchiveWard();
                if (acquired && Campaign.MainLineRun)
                {
                    Campaign.AdvanceAfterArchive();
                    var purifier = FindFirstObjectByType<ArcaneArchive.Visuals.WorldMergePurifier>();
                    if (purifier) purifier.ShowStoryToast(ArcaneArchive.Core.LibraryLanguage.L("现场记录已封藏 · 护印将抵消下一场首次伤害", "Field record sealed · Ward blocks the first hit in the next battle"));
                    return;
                }
                SetArchiveStatus(acquired
                    ? T("封藏完成。掌纹吸收了书中的术式。下一场战斗首次受击时，护印将抵消伤害。")
                    : T("封藏完成。可在馆藏中查找并阅读。"));
            }
            catch (Exception exception) when (IsArchiveError(exception))
            {
                SetArchiveStatus(exception.Message);
            }
        }

        private void SetArchiveStatus(string message)
        {
            archiveStatus = message;
            ShowPage(Page.Upload);
        }

        private void ReadArchiveBook(ForbiddenBook book)
        {
            if (archiveReadingRecord) Destroy(archiveReadingRecord);
            archiveReadingRecord = ScriptableObject.CreateInstance<DemoBookRecord>();
            archiveReadingRecord.title = T(book.Title);
            string body = T(book.Text);
            archiveReadingRecord.previewText = body.Length <= 12000 ? body :
                body.Substring(0, 12000) + T("\n\n（已显示前 12,000 个字符）");
            archiveReadingReturn = CurrentPage;
            selectedBook = archiveReadingRecord;
            ShowPage(Page.Reading);
        }

        private void BuildForbiddenSearch(Transform parent)
        {
            Label(parent, T("禁书馆藏"), new Vector2(0, 165), new Vector2(800, 44), 29, brass);
            var box = BookPanel(parent, "ArchiveSearchField", new Vector2(-115, 105), BookPanelSize.Small, new Vector2(520, 42), paper);
            var value = Label(box.transform, archiveQuery, Vector2.zero, new Vector2(485, 38), 19, ink);
            value.richText = false;
            value.alignment = TextAlignmentOptions.Left;
            var field = box.AddComponent<TMP_InputField>();
            field.textComponent = (TextMeshProUGUI)value;
            field.textViewport = (RectTransform)box.transform;
            field.characterLimit = 100;
            field.text = archiveQuery;
            field.onSubmit.AddListener(text => SearchArchive(text));
            if (ArcaneArchive.Core.TrackedView.Active)
            {
                field.richText = false;
                Button(parent, ArcaneArchive.Core.LibraryLanguage.L("键盘", "Keyboard"), new Vector2(211,105),
                    new Vector2(114,42), () => { draftSearch = field.text; ShowPage(Page.QueryKeys); });
                Button(parent, T("搜索"), new Vector2(332,105), new Vector2(110,42), () => SearchArchive(field.text));
            }
            else Button(parent, T("搜索"), new Vector2(253, 105), new Vector2(170, 42), () => SearchArchive(field.text));

            List<ForbiddenBook> books;
            try { books = Archive.Search(archiveQuery); }
            catch (Exception exception) when (IsArchiveError(exception))
            {
                footer.text = exception.Message;
                return;
            }

            var maxPage = Mathf.Max(0, (books.Count - 1) / ArchiveResultsPerPage);
            archiveSearchPage = Mathf.Clamp(archiveSearchPage, 0, maxPage);
            if (books.Count == 0)
                Label(parent, T("没有找到匹配的书籍。"), Vector2.zero, new Vector2(800, 50), 20, paper);
            for (int row = 0; row < ArchiveResultsPerPage; row++)
            {
                var index = archiveSearchPage * ArchiveResultsPerPage + row;
                if (index >= books.Count) break;
                var book = books[index];
                var item = Button(parent, T(book.Title) + (book.IsSealed ? T(" · 已封藏") : T(" · 待封藏")),
                    new Vector2(0, 44 - row * 46), new Vector2(760, 40), () => ReadArchiveBook(book));
                item.GetComponentInChildren<TMP_Text>().richText = false;
            }

            Button(parent, T("上一页"), new Vector2(-160, -158), new Vector2(140, 40),
                () => { archiveSearchPage--; ShowPage(Page.Search); }).interactable = archiveSearchPage > 0;
            Button(parent, T("下一页"), new Vector2(160, -158), new Vector2(140, 40),
                () => { archiveSearchPage++; ShowPage(Page.Search); }).interactable = archiveSearchPage < maxPage;
            footer.text = T("按书名或正文检索 · ") + books.Count + T(" 本");
        }

        private void SearchArchive(string query)
        {
            archiveQuery = query;
            archiveSearchPage = 0;
            ShowPage(Page.Search);
        }

        private static bool IsArchiveError(Exception exception) =>
            exception is IOException || exception is InvalidDataException ||
            exception is UnauthorizedAccessException || exception is PlatformNotSupportedException;
    }
}
