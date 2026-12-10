using System.Collections;
using UnityEngine;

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

        private static readonly Vector3 ReadingPosition = new(.275f, -.104f, .575f);
        private static readonly Quaternion ReadingRotation = Quaternion.Euler(22, -13, 5);
        private const float CoverClosed = -175;
        private const float CoverOpen = -11;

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
            var shelfPosition = view.transform.InverseTransformPoint(shelf.position);
            var pickedPosition = shelfPosition - new Vector3(.075f, 0, .025f);
            pose.localPosition = pickedPosition;
            pose.localRotation = Quaternion.Euler(0, -76, 0);
            pose.localScale = Vector3.one * .80f;
            foreach (var renderer in pose.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = renderer.transform.IsChildOf(rightHand);
            rightHand.localPosition = new Vector3(.28f, -.47f, -Mathf.Max(.28f, shelfPosition.z * .65f));
            leftHand.localPosition = new Vector3(-.38f, -.48f, -.12f);

            Vector3 reach = rightHand.localPosition;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .29f)
            {
                rightHand.localPosition = Vector3.Lerp(reach, new Vector3(.10f, -.093f, -.028f), Ease(t));
                yield return null;
            }

            shelfBookInHand.SetActive(false);
            foreach (var renderer in pose.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = true;
            var startRotation = pose.localRotation;
            var tucked = ReadingPosition - new Vector3(.06f, .045f, 0);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .42f)
            {
                float blend = Ease(t);
                pose.localPosition = Vector3.Lerp(pickedPosition, tucked, blend);
                pose.localRotation = Quaternion.Slerp(startRotation, ReadingRotation, blend);
                pose.localScale = Vector3.one * Mathf.Lerp(.80f, 1, blend);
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
            ReadBook(index, 0);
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
            readingIndex = -1;
            var pose = heldBook.transform;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .27f)
            {
                float blend = Ease(t);
                movingCover.localRotation = Quaternion.Euler(0, Mathf.Lerp(CoverOpen, CoverClosed, blend), 0);
                UpdateGrip(1 - blend);
                yield return null;
            }
            var target = view.transform.InverseTransformPoint(shelfBookInHand.transform.position) - new Vector3(.075f, 0, .025f);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .37f)
            {
                float blend = Ease(t);
                pose.localPosition = Vector3.Lerp(ReadingPosition, target, blend);
                pose.localRotation = Quaternion.Slerp(ReadingRotation, Quaternion.Euler(0, -76, 0), blend);
                pose.localScale = Vector3.one * Mathf.Lerp(1, .80f, blend);
                yield return null;
            }
            shelfBookInHand.SetActive(true);
            Destroy(heldBook);
            bookCamera.enabled = false;
            heldBook = shelfBookInHand = null;
            handlingBook = false;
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
                rightHand.localPosition = new Vector3(.180f - .085f * Mathf.Sin(t * Mathf.PI), -.125f, -.015f - .046f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            turningLeaf.gameObject.SetActive(false);
            UpdateGrip(1);
            pageMotion = null;
            ReadBook(index, start);
        }

        private void UpdateGrip(float openness)
        {
            leftHand.localPosition = Vector3.Lerp(new Vector3(-.015f, -.215f, -.12f),
                new Vector3(-.179f, -.126f, -.015f), openness);
            rightHand.localPosition = Vector3.Lerp(new Vector3(.100f, -.093f, -.028f),
                new Vector3(.180f, -.125f, -.015f), openness);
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
