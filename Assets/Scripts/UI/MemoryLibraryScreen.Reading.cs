using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        [SerializeField] private GameObject heldBookPrefab;
        [SerializeField] private Camera bookCamera;
        private GameObject heldBook;
        private GameObject shelfBookInHand;
        private Transform movingCover;
        private Transform turningLeaf;
        private Transform leftHand;
        private Transform rightHand;
        private Coroutine pageMotion;
        private bool handlingBook;
        private int readingIndex = -1;

        private static readonly Vector3 ReadingPosition = new(0, -.018f, .328f);
        private static readonly Quaternion ReadingRotation = Quaternion.Euler(0, 5.5f, 0);
        private static readonly Vector3 RightGrip = new(.180f, -.125f, -.015f);
        private static readonly Vector3 Tucked = new(-.106f, -.006f, .066f);
        private static readonly Vector3 ClosedGrip = RightGrip + Vector3.back * .035f;
        private static readonly Quaternion ShelfRotation = Quaternion.Euler(3, -5, -3);
        private Vector3 pickup;
        private float pickupScale;
        private const float CoverClosed = -180;
        private const float CoverOpen = -11;

        private int readingSize = 21;

        private static float ReadingPositionInPage(ScrollRect scroll)
        {
            scroll.StopMovement();
            return scroll.content.rect.height > scroll.viewport.rect.height ?
                Mathf.Clamp01(scroll.verticalNormalizedPosition) : 1f;
        }

        private void ReadBook(int index, int start)
        {
            var book = books[index];
            string content = BookBody(index);
            start = Mathf.Clamp(start, 0, Mathf.Max(0, content.Length - 1));
            if (start > 0 && char.IsLowSurrogate(content[start])) start--;
            bool saved = readingList.Contains(book);
            bool samePage = lastRead == index && bookmarks.TryGetValue(book, out int prior) && prior == start;
            float position = 1;
            if (samePage && card && card.Find("Book page") is RectTransform old)
                position = ReadingPositionInPage(old.GetComponent<ScrollRect>());
            lastRead = index;
            bookmarks[book] = start;
            SaveReadingProgress(book);
            int end = NextPage(content, start);
            ReadStorySample(index, content.Substring(start, end - start));
            int page = 1, pages = 1;
            for (int offset = NextPage(content, 0); offset < content.Length; offset = NextPage(content, offset))
            {
                ++pages;
                if (offset <= start) ++page;
            }

            // The 3D cover, leaves and hands are the entire reading surface.
            OpenPanel(new Vector2(800, 600), true);
            var address = Label(card, "Shelf address", addresses[index], -195, 195, 283, 36, 16, Muted);
            SingleLine(address);
            Rule(card, -195, 165, 283, Brass);
            Icon(card, Symbol.Library, -195, 92, 38, Teal);
            var title = Label(card, "Book title", BookTitle(index), -195, -6, 272, 138, 31, Ink, true, TextAlignmentOptions.Center);
            title.font = DisplayFace();
            title.enableAutoSizing = true;
            title.fontSizeMax = 31;
            title.fontSizeMin = 17;
            title.overflowMode = TextOverflowModes.Ellipsis;
            Label(card, "Format", book.markdown ? "MARKDOWN" : "TXT", -195, -114, 236, 34, 14, Muted, false, TextAlignmentOptions.Center);
            ActionButton(card, saved ? L("移出书单", "Unsave") : L("加入书单", "Save"), 267, 196, 148, 42, () =>
            {
                if (pageMotion != null || handlingBook) return;
                ToggleList(index);
                ReadBook(index, start);
            }, Tone.Plain, saved ? Symbol.Check : Symbol.Bookmark, 16);
            Rule(card, 195, 165, 288, Brass);
            var body = TextViewport(card, "Book page", "Original text", content.Substring(start, end - start),
                195, bookSpace ? -12 : -34, 294, bookSpace ? 318 : 365, readingSize, Ink, Teal, true);
            var scroll = body.GetComponentInParent<ScrollRect>();
            void Size(int step)
            {
                float ratio = ReadingPositionInPage(scroll);
                readingSize = Mathf.Clamp(readingSize + step, 17, 29);
                body.fontSize = readingSize;
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = ratio;
            }
            if (bookSpace)
            {
                var hold = Label(card, "Holding guide", L("左握把捧书  ·  右握把横扫翻页", "Left grip to hold · Right to swipe"),
                    -191, -151, 291, 30, 16, Ink, false, TextAlignmentOptions.Center);
                var turn = Label(card,"Reading guide",L("右摇杆滚动及翻页","Right stick to scroll / turn"),
                    -170,-181,226,28,16,Ink,false,TextAlignmentOptions.Center);
                SingleLine(hold);
                SingleLine(turn);
            }
            else Label(card, "Reading guide", L("滚轮浏览  ·  ← → 翻页", "Scroll  ·  ← → Turn page"),
                -170, -183, 254, 32, 14, Muted);
            var minus = SmallButton(card, L("缩小字号", "Smaller text"), Symbol.Minus, -238, -232, () => Size(-2), Tone.Plain);
            Label(card, "Type size", L("字号", "Size"), -192, -232, 51, 38, 16, Muted, true, TextAlignmentOptions.Center);
            var plus = SmallButton(card, L("放大字号", "Larger text"), Symbol.Plus, -146, -232, () => Size(2), Tone.Plain);
            void UpdateSizes()
            {
                SetAvailable(minus, readingSize > 17);
                SetAvailable(plus, readingSize < 29);
            }
            minus.onClick.AddListener(UpdateSizes);
            plus.onClick.AddListener(UpdateSizes);
            UpdateSizes();
            Rule(card, 173, -230, 245);
            if (pages > 1)
            {
                var prev = SmallButton(card, L("上一页", "Previous"), Symbol.Left, 74, -259,
                    () => TurnTo(index, PreviousPage(content, start), false), Tone.Plain);
                var next = SmallButton(card, L("下一页", "Next"), Symbol.Right, 255, -259,
                    () => TurnTo(index, end, true), Tone.Plain);
                SetAvailable(prev, start > 0);
                SetAvailable(next, end < content.Length);
            }
            var number = Label(card, "Page count", IsEnglish ? $"Page {page} / {pages}" : $"第 {page} / {pages} 页",
                pages > 1 ? 165 : 131, -259, pages > 1 ? 130 : 160, 40, 17, Muted, true,
                pages > 1 ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft);
            SingleLine(number, 14);
            ActionButton(card, L("合上书", "Close"), 113, 196, 130, 42,
                () => StartCoroutine(PutBookBack()), Tone.Plain, Symbol.Book);
            PlaceReadingText();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = position;
        }

        private static int NextPage(string content, int start)
        {
            int end = Mathf.Min(start + PageCharacters, content.Length);
            return end < content.Length && char.IsLowSurrogate(content[end]) ? end - 1 : end;
        }

        private static int PreviousPage(string content, int start)
        {
            int previous = 0;
            for (int next = 0; next < start; next = NextPage(content, next)) previous = next;
            return previous;
        }

        private void FitReadingView()
        {
            if(bookSpace || ArcaneArchive.Core.TrackedView.Active)return;
            float height = Mathf.Max(720, canvas.rect.height);
            bookCamera.fieldOfView = Mathf.Atan(height / 720f * Mathf.Tan(30 * Mathf.Deg2Rad)) * 2 * Mathf.Rad2Deg;
        }

        // Trace the same arc in both directions. The board clears the brass lip
        // before it travels toward the camera, then squares up in both hands.
        void CarryVolume(Transform pose,float u)
        {
            float travel=Ease(Mathf.InverseLerp(.13f,1,u));
            float lift=Ease(Mathf.InverseLerp(0,.29f,u))*(1-travel);
            float arc=Mathf.Sin(travel*Mathf.PI);
            var tucked=ReadingPosition+Tucked;
            pose.localPosition=Vector3.Lerp(pickup,tucked,travel)
                +Vector3.up*(lift*(seated?.052f:.035f))+new Vector3(.009f,-.008f,-.022f)*arc;
            pose.localRotation=Quaternion.Slerp(ShelfRotation,ReadingRotation,travel)
                *Quaternion.Euler(-7*arc,5*arc,3*arc);
            pose.localScale=Vector3.one*Mathf.Lerp(pickupScale,1,travel);
            rightHand.localRotation=Quaternion.Euler(5*arc,0,-4*arc);
        }

        void SpreadVolume(Transform pose,float open)
        {
            float hinge=Ease(open);
            float arc=Mathf.Sin(Mathf.PI*hinge);
            // Give the fore-edge space to pass between the lens and the spine.
            pose.localPosition=ReadingPosition+Tucked*(1-hinge)
                +new Vector3(0,.004f,bookSpace ? .016f : .119f)*arc;
            pose.localRotation=ReadingRotation*Quaternion.Euler(-3*arc,-3*arc,3*arc);
            pose.localScale=Vector3.one;
            SetCover(Mathf.Lerp(CoverClosed,CoverOpen,hinge));
            UpdateGrip(hinge);
        }

        private IEnumerator TakeBook(int index)
        {
            handlingBook = true;
            FreezeSelection();
            shelfBookInHand = bookObjects[index];
            var shelf = shelfBookInHand.transform;
            CreateHeldVolume();
            // Match the UI's 720-unit minimum height even on narrower displays.
            FitReadingView();
            bookCamera.enabled = !bookSpace;
            var pose = heldBook.transform;
            BindReadingRig(pose, index);
            MatchHeldCover();
            SetCover(CoverClosed);
            // Viewmodel space is independent of the shelving. Match the selected cover's
            // projection at arm's length so a distant shelf cannot expose a floating sleeve.
            Vector3 centre = view.transform.InverseTransformPoint(shelf.position);
            float range = Mathf.Max(.08f, centre.z);
            float reachDepth = Mathf.Clamp(range * .48f, .43f, .55f);
            var projected = seated ? new Vector3(.17f, -.3f, .44f) : centre * (reachDepth / range);
            projected.x = Mathf.Clamp(projected.x, -.12f, .12f);
            projected.y = seated ? -.284f : Mathf.Clamp(projected.y, -.085f, .065f);
            pickupScale = Mathf.Clamp(shelf.lossyScale.y / .329f * reachDepth / range, .83f, 1.09f);
            pickup = projected - ShelfRotation * (Vector3.right * (.104f * pickupScale));
            if(bookSpace)
            {
                pickup=ReadingPosition+new Vector3(-.106f,-.092f,.075f);
                pickupScale=1;
            }
            pose.SetLocalPositionAndRotation(pickup, ShelfRotation);
            pose.localScale = Vector3.one * pickupScale;
            foreach (var renderer in pose.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = renderer.transform.IsChildOf(rightHand);
            rightHand.localPosition = new Vector3(.38f, -.58f, -.206f);
            leftHand.localPosition = new Vector3(-.38f, -.48f, -.12f);

            Vector3 reach = rightHand.localPosition;
            for (float t = 0; !reducedMotion && t < 1; t += Time.unscaledDeltaTime / .31f)
            {
                float arc=Mathf.Sin(Ease(t)*Mathf.PI);
                rightHand.localPosition = Vector3.Lerp(reach, ClosedGrip, Ease(t))+new Vector3(.038f,.039f,-.018f)*arc;
                rightHand.localRotation=Quaternion.Euler(7*arc,10*arc,-12*arc);
                Flex(1,1-Ease(Mathf.InverseLerp(.63f,1,t)),1);
                yield return null;
            }

            if (!seated || directBridge) shelfBookInHand.SetActive(false);
            foreach (var renderer in pose.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = renderer.name != "Printed line";
            UpdateGrip(0);
            for (float t=0; !reducedMotion && t<1; t+=Time.unscaledDeltaTime/.47f)
            {
                CarryVolume(pose,t);
                yield return null;
            }
            for (float t=0; !reducedMotion && t<1; t+=Time.unscaledDeltaTime/.48f)
            {
                SpreadVolume(pose,t);
                yield return null;
            }
            SpreadVolume(pose,1);
            ArcaneArchive.Visuals.LibraryScore.TurnPage();
            readingIndex = index;
            handlingBook = false;
            ReadBook(index, bookmarks.TryGetValue(books[index],out var page) ? page : 0);
        }

        private IEnumerator PutBookBack()
        {
            handlingBook = true;
            FreezeSelection();
            RemoveCard();
            if (pageMotion != null)
            {
                StopCoroutine(pageMotion);
                pageMotion = null;
                turningLeaf.gameObject.SetActive(false);
                heldBook.transform.localPosition=ReadingPosition;
            }
            int finished = readingIndex;
            readingIndex = -1;
            var pose=heldBook.transform;
            UpdateGrip(1);
            for(float t=0; !reducedMotion && t<1;t+=Time.unscaledDeltaTime/.39f)
            {
                SpreadVolume(pose,1-t);
                yield return null;
            }
            SpreadVolume(pose,0);
            ArcaneArchive.Visuals.LibraryScore.TurnPage();
            if (FinishBridge(finished))
            {
                yield return PlayFarewell();
                yield break;
            }
            for(float t=0; !reducedMotion && t<1;t+=Time.unscaledDeltaTime/.51f)
            {
                CarryVolume(pose,1-t);
                yield return null;
            }
            CarryVolume(pose,0);
            shelfBookInHand.SetActive(true);
            foreach (var part in pose.GetComponentsInChildren<Renderer>(true))
                part.enabled = part.transform.IsChildOf(rightHand);
            for (float t = 0; !reducedMotion && t < 1; t += Time.unscaledDeltaTime / .29f)
            {
                float release=Ease(t);
                rightHand.localRotation=Quaternion.Euler(0,-14*release,-9*release);
                Flex(1,Ease(Mathf.Min(1,t*3)),1);
                rightHand.localPosition = Vector3.Lerp(ClosedGrip, new Vector3(.38f, -.58f, -.206f), release)
                    +Vector3.back*.045f*Mathf.Sin(release*Mathf.PI);
                yield return null;
            }
            ReleaseHeldVolume();
            shelfBookInHand = null;
            handlingBook = false;
            if (!seated && (guided || highlightedBook==finished))
            {
                bool farewell = !farewellDone && farewellSlot != null && bridgePlayed &&
                    finished >= 0 && IsStorySample(books[finished], "04 纸桥.txt");
                LeadTo(!guided ? Stop.None : farewell ? Stop.Lounge : Stop.Terminal, false);
            }
            CloseCard();
            ClosedStorySample();
        }

        void ChangeLeaf(int step)
        {
            if (readingIndex < 0 || pageMotion != null || handlingBook) return;
            var book = books[readingIndex];
            string content = BookBody(readingIndex);
            int current = bookmarks[book];
            int target = step > 0 ? NextPage(content,current) : PreviousPage(content,current);
            if (target != current && target < content.Length) TurnTo(readingIndex,target,step>0);
        }

        private void TurnTo(int index, int start, bool forward)
        {
            if (pageMotion != null || handlingBook || index!=readingIndex) return;
            if (reducedMotion)
            {
                ArcaneArchive.Visuals.LibraryScore.TurnPage();
                ReadBook(index,start);
                return;
            }
            pageMotion = StartCoroutine(AnimateLeaf(index, start, forward));
        }

        private IEnumerator AnimateLeaf(int index, int start, bool forward)
        {
            // The moving leaf occludes the type instead of blanking both pages.
            if (!bookSpace) PlaceReadingText(true);
            var block = card.gameObject.AddComponent<CanvasGroup>();
            block.blocksRaycasts = false;
            block.interactable = false;
            PrepareSheet();
            turningLeaf.gameObject.SetActive(true);
            if (card.Find("Book page") is RectTransform page)
            {
                var scroll = page.GetComponent<ScrollRect>();
                scroll.StopMovement();
                string text = BookBody(index);
                var body = page.GetComponentInChildren<TMP_Text>();
                var target = text.Substring(start,NextPage(text,start)-start);
                SetLeafType(page,forward ? body.text : target,forward ? scroll.content.anchoredPosition.y : 0);
                if (forward)
                {
                    body.text = target;
                    scroll.verticalNormalizedPosition = 1;
                }
            }
            ArcaneArchive.Visuals.LibraryScore.TurnPage();
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .44f)
            {
                float swing=Ease(Mathf.InverseLerp(.08f,.92f,t));
                float a=forward?swing:1-swing;
                float lift=Mathf.Sin(swing*Mathf.PI);
                CurlPage(a,forward);
                BendType(a);
                float release=Mathf.Sin(Mathf.PI*Ease(Mathf.Clamp01(t*1.21f)));
                var hand=forward?rightHand:leftHand;
                float side=forward?1:-1;
                var board=forward?Quaternion.identity:movingCover.localRotation;
                var roll=Quaternion.Euler(5*lift,-16*side*release,-9*side*release);
                var thumb=new Vector3(-side*.04f,.028f,-.016f);
                var grip=forward?RightGrip:new Vector3(-.18f,-.118f,-.015f);
                Flex(forward ? 1 : 0, release, 0, lift);
                hand.localPosition=(forward ? Vector3.zero : movingCover.localPosition)+board*(grip+thumb-roll*thumb)
                    +new Vector3(side*(.018f*release-.021f*lift),.018f*lift,-.026f*release);
                hand.localRotation=board*roll;
                yield return null;
            }
            turningLeaf.gameObject.SetActive(false);
            heldBook.transform.localPosition=ReadingPosition;
            UpdateGrip(1);
            pageMotion = null;
            ReadBook(index, start);
        }

        private void UpdateGrip(float openness)
        {
            var board = movingCover.localRotation;
            // Preserve contact on the angled board, including the depth of its outside edge.
            float catchBoard = Ease(Mathf.InverseLerp(.07f, .54f, openness));
            leftHand.localRotation = Quaternion.Slerp(Quaternion.identity, board, catchBoard);
            leftHand.localPosition = Vector3.Lerp(new Vector3(-.21f, -.43f, -.13f),
                movingCover.localPosition + board * new Vector3(-.180f, -.118f, -.015f), catchBoard);
            Flex(0, 1-catchBoard, 0);
            Flex(1, .35f*Mathf.Sin(Mathf.PI*Ease(openness*3)), 1-Ease(openness*3));
            float follow=Mathf.Sin(openness*Mathf.PI);
            var brace=Quaternion.Euler(0,-6*follow,-4*follow);
            var thumb=new Vector3(-.04f,.028f,-.016f);
            rightHand.localPosition = Vector3.Lerp(ClosedGrip, RightGrip, Ease(openness * 3))+thumb-brace*thumb;
            rightHand.localRotation = brace;
        }

        private void FreezeSelection()
        {
            modal = true;
            SetPrompt("");
            player.SetGameplayInputEnabled(false);
            player.SetCursorLocked(true);
        }

        private static float Ease(float value) => Mathf.SmoothStep(0, 1, value);
    }
}
