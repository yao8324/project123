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

        private static readonly Vector3 ReadingPosition = new(.263f, -.049f, .575f);
        private static readonly Quaternion ReadingRotation = Quaternion.Euler(22, -13, 5);
        private static readonly Vector3 RightGrip = new(.180f, -.125f, -.015f);
        private static readonly Vector3 ClosedGrip = RightGrip + Vector3.back * .035f;
        private static readonly Quaternion ShelfRotation = Quaternion.Euler(3, -5, -3);
        private Vector3 pickup;
        private float pickupScale;
        private const float CoverClosed = -175;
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
            bool saved = readingList.Contains(book);
            bool samePage = lastRead == index && bookmarks.TryGetValue(book, out int prior) && prior == start;
            float position = 1;
            if (samePage && card && card.Find("Book page") is RectTransform old)
                position = ReadingPositionInPage(old.GetComponent<ScrollRect>());
            lastRead = index;
            bookmarks[book] = start;
            int end = NextPage(content, start);
            int page = 1, pages = 1;
            for (int offset = NextPage(content, 0); offset < content.Length; offset = NextPage(content, offset))
            {
                ++pages;
                if (offset <= start) ++page;
            }

            OpenPanel(new Vector2(578, 636));
            card.anchoredPosition = new Vector2(-309, 0);
            veilUI.GetComponent<Image>().color = new Color32(14, 31, 36, 41);
            Color tab = book.markdown ? AmberTab : CyanTab;
            Box(card, "Type tab", -241, 298, 26, 40, tab);
            Label(card, "Format", book.markdown ? "MD" : "TXT", -214, 249, 76, 36, 17,
                book.markdown ? WarmInk : Teal, true);
            var address = Label(card, "Shelf address", addresses[index], -108, 249, 170, 36, 16, Muted);
            SingleLine(address, 14);
            ActionButton(card, saved ? L("移出书单", "Unsave") : L("加入书单", "Save"), 178, 254, 144, 43, () =>
            {
                if (pageMotion != null || handlingBook) return;
                ToggleList(index);
                ReadBook(index, start);
            }, saved ? Tone.Main : Tone.Soft, saved ? Symbol.Check : Symbol.Bookmark, 17);
            var title = Label(card, "Book title", BookTitle(index), 0, 193, 504, 64, 27, Ink, true);
            title.enableAutoSizing = true;
            title.fontSizeMax = 27;
            title.fontSizeMin = 17;
            title.overflowMode = TextOverflowModes.Ellipsis;
            Rule(card, 0, 150, 504);
            var body = TextViewport(card, "Book page", "Original text", content.Substring(start, end - start),
                0, -25, 504, 312, readingSize, Ink, Teal, true);
            var scroll = body.GetComponentInParent<ScrollRect>();
            void Size(int step)
            {
                float ratio = ReadingPositionInPage(scroll);
                readingSize = Mathf.Clamp(readingSize + step, 17, 29);
                body.fontSize = readingSize;
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = ratio;
            }
            Label(card, "Reading guide", L("滚轮浏览   ·   右键收起", "Scroll to read   ·   Right-click to close"),
                -93, -208, 320, 32, 15, Muted);
            var minus = SmallButton(card, L("缩小字号", "Smaller text"), Symbol.Minus, 119, -208, () => Size(-2), Tone.Soft);
            Label(card, "Type size", L("字号", "Size"), 164, -208, 51, 38, 16, Muted, true, TextAlignmentOptions.Center);
            var plus = SmallButton(card, L("放大字号", "Larger text"), Symbol.Plus, 210, -208, () => Size(2), Tone.Soft);
            void UpdateSizes()
            {
                SetAvailable(minus, readingSize > 17);
                SetAvailable(plus, readingSize < 29);
            }
            minus.onClick.AddListener(UpdateSizes);
            plus.onClick.AddListener(UpdateSizes);
            UpdateSizes();
            Rule(card, 0, -234, 504);
            if (pages > 1)
            {
                var prev = SmallButton(card, L("上一页", "Previous"), Symbol.Left, -230, -273,
                    () => TurnTo(index, PreviousPage(content, start), false), Tone.Soft);
                var next = SmallButton(card, L("下一页", "Next"), Symbol.Right, -48, -273,
                    () => TurnTo(index, end, true), Tone.Soft);
                SetAvailable(prev, start > 0);
                SetAvailable(next, end < content.Length);
            }
            var number = Label(card, "Page count", IsEnglish ? $"Page {page} / {pages}" : $"第 {page} / {pages} 页",
                pages > 1 ? -139 : -171, -273, pages > 1 ? 130 : 160, 40, 17, Muted, true,
                pages > 1 ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft);
            SingleLine(number, 14);
            ActionButton(card, L("合上书", "Close"), 174, -273, 152, 48,
                () => StartCoroutine(PutBookBack()), Tone.Main, Symbol.Book);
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

        private IEnumerator TakeBook(int index)
        {
            handlingBook = true;
            FreezeSelection();
            shelfBookInHand = bookObjects[index];
            var shelf = shelfBookInHand.transform;
            heldBook = Instantiate(heldBookPrefab, view.transform);
            bookCamera.fieldOfView = view.fieldOfView;
            bookCamera.enabled = true;
            var pose = heldBook.transform;
            movingCover = pose.Find("Moving cover");
            turningLeaf = pose.Find("Turning leaf");
            leftHand = pose.Find("Left hand");
            rightHand = pose.Find("Right hand");
            movingCover.localRotation = Quaternion.Euler(0, CoverClosed, 0);
            // Viewmodel space is independent of the shelving. Match the selected cover's
            // projection at arm's length so a distant shelf cannot expose a floating sleeve.
            Vector3 centre = view.transform.InverseTransformPoint(shelf.position);
            float range = Mathf.Max(.08f, centre.z);
            float reachDepth = Mathf.Clamp(range * .48f, .43f, .55f);
            var projected = seated ? new Vector3(.17f, -.3f, .44f) : centre * (reachDepth / range);
            projected.x = Mathf.Clamp(projected.x, -.12f, .12f);
            projected.y = Mathf.Clamp(projected.y, -.085f, .065f);
            pickupScale = Mathf.Clamp(shelf.lossyScale.y / .329f * reachDepth / range, .83f, 1.09f);
            pickup = projected - ShelfRotation * (Vector3.right * (.104f * pickupScale));
            pose.SetLocalPositionAndRotation(pickup, ShelfRotation);
            pose.localScale = Vector3.one * pickupScale;
            foreach (var renderer in pose.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = renderer.transform.IsChildOf(rightHand);
            rightHand.localPosition = new Vector3(.38f, -.58f, -.206f);
            leftHand.localPosition = new Vector3(-.38f, -.48f, -.12f);

            Vector3 reach = rightHand.localPosition;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .29f)
            {
                rightHand.localPosition = Vector3.Lerp(reach, ClosedGrip, Ease(t));
                yield return null;
            }

            if (!seated) shelfBookInHand.SetActive(false);
            foreach (var renderer in pose.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = true;
            UpdateGrip(0);
            var startRotation = pose.localRotation;
            var tucked = ReadingPosition - new Vector3(.122f, .03f, .032f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .42f)
            {
                float blend = Ease(t);
                pose.localPosition = Vector3.Lerp(pickup, tucked, blend)
                    + new Vector3(.014f, -.028f, -.056f) * Mathf.Sin(blend * Mathf.PI);
                pose.localRotation = Quaternion.Slerp(startRotation, ReadingRotation, blend);
                pose.localScale = Vector3.one * Mathf.Lerp(pickupScale, 1, blend);
                yield return null;
            }
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .30f)
            {
                float blend = Ease(t);
                pose.localPosition = Vector3.Lerp(tucked, ReadingPosition, blend);
                movingCover.localRotation = Quaternion.Euler(0, Mathf.Lerp(CoverClosed, CoverOpen, blend), 0);
                UpdateGrip(blend);
                yield return null;
            }
            pose.SetLocalPositionAndRotation(ReadingPosition, ReadingRotation);
            pose.localScale = Vector3.one;
            movingCover.localRotation = Quaternion.Euler(0, CoverOpen, 0);
            UpdateGrip(1);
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
            }
            int finished = readingIndex;
            readingIndex = -1;
            var pose = heldBook.transform;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .27f)
            {
                float blend = Ease(t);
                movingCover.localRotation = Quaternion.Euler(0, Mathf.Lerp(CoverOpen, CoverClosed, blend), 0);
                UpdateGrip(1 - blend);
                yield return null;
            }
            var from = pose.localPosition;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .37f)
            {
                float blend = Ease(t);
                pose.localPosition = Vector3.Lerp(from, pickup, blend)
                    + new Vector3(.014f, -.028f, -.056f) * Mathf.Sin(blend * Mathf.PI);
                pose.localRotation = Quaternion.Slerp(ReadingRotation, ShelfRotation, blend);
                pose.localScale = Vector3.one * Mathf.Lerp(1, pickupScale, blend);
                yield return null;
            }
            shelfBookInHand.SetActive(true);
            foreach (var part in pose.GetComponentsInChildren<Renderer>(true))
                part.enabled = part.transform.IsChildOf(rightHand);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .21f)
            {
                rightHand.localPosition = Vector3.Lerp(ClosedGrip, new Vector3(.38f, -.58f, -.206f), Ease(t));
                yield return null;
            }
            Destroy(heldBook);
            bookCamera.enabled = false;
            heldBook = shelfBookInHand = null;
            handlingBook = false;
            if (!seated && (guided || highlightedBook==finished))
                LeadTo(guided ? Stop.Lounge : Stop.None, false);
            CloseCard();
        }

        private void TurnTo(int index, int start, bool forward)
        {
            if (pageMotion != null) return;
            pageMotion = StartCoroutine(AnimateLeaf(index, start, forward));
        }

        private IEnumerator AnimateLeaf(int index, int start, bool forward)
        {
            turningLeaf.gameObject.SetActive(true);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .30f)
            {
                float a = forward ? Ease(t) : 1 - Ease(t);
                turningLeaf.localRotation = Quaternion.Euler(0, Mathf.Lerp(1, 172, a), 0);
                // Release the fore-edge before the leaf passes the thumb.
                float release = Mathf.Sin(t * Mathf.PI);
                rightHand.localPosition = RightGrip + new Vector3(.036f, -.019f, -.045f) * release;
                rightHand.localRotation = Quaternion.Euler(0, -14 * release, -7 * release);
                yield return null;
            }
            turningLeaf.gameObject.SetActive(false);
            UpdateGrip(1);
            pageMotion = null;
            ReadBook(index, start);
        }

        private void UpdateGrip(float openness)
        {
            var board = movingCover.localRotation;
            // Preserve contact on the angled board, including the depth of its outside edge.
            float catchBoard = Ease(Mathf.InverseLerp(.52f, .98f, openness));
            leftHand.localRotation = Quaternion.Slerp(Quaternion.identity, board, catchBoard);
            leftHand.localPosition = Vector3.Lerp(new Vector3(-.21f, -.43f, -.13f),
                board * new Vector3(-.180f, -.118f, -.015f), catchBoard);
            rightHand.localPosition = Vector3.Lerp(ClosedGrip, RightGrip, Ease(openness * 3));
            rightHand.localRotation = Quaternion.identity;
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
