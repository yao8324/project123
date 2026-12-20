using ArcaneArchive.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        Transform bookSpace;

        void CreateHeldVolume()
        {
            if(!TrackedView.Active)
            {
                heldBook=Instantiate(heldBookPrefab,view.transform);
                return;
            }
            // The adapter can supply a controller/stand pose at the centre of the spread.
            // Otherwise sample the view once: looking away never drags the book along.
            bookSpace=new GameObject("World reading stand").transform;
            CenterBook();
            FollowBookAnchor();
            heldBook=Instantiate(heldBookPrefab,bookSpace,false);
            foreach(var child in heldBook.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer=gameObject.layer;
            bookCamera.enabled=false;
        }

        // Keep the stand clear of a nearby shelf. Sample only at pickup or
        // explicit recenter, never while the reader turns their head.
        readonly RaycastHit[] bookClearance = new RaycastHit[12];
        void CenterBook()
        {
            var eye = view.transform;
            var flat = Vector3.ProjectOnPlane(eye.forward,Vector3.up);
            if (flat.sqrMagnitude < .0001f) flat = Vector3.Cross(eye.right,Vector3.up);
            var rotation = Quaternion.LookRotation(flat.normalized,Vector3.up)
                * Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0,eye.eulerAngles.x),-35,40),0,0);
            Vector3 forward = rotation * Vector3.forward;
            Vector3 start = eye.position - Vector3.up*.105f;
            float distance = .66f;
            int count = Physics.BoxCastNonAlloc(start,new Vector3(.209f,.15f,.025f),forward,
                bookClearance,rotation,distance+.07f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for (int i=0; i<count; i++)
            {
                var hit = bookClearance[i];
                if (hit.distance <= 0 || hit.transform.IsChildOf(player.transform)) continue;
                distance = Mathf.Min(distance,Mathf.Max(.435f,hit.distance-.065f));
            }
            OrientBook(start + forward*distance, rotation * Quaternion.Euler(10,0,0));
        }

        void OrientBook(Vector3 point,Quaternion rotation)
        {
            var frame=rotation*Quaternion.Inverse(ReadingRotation);
            bookSpace.SetPositionAndRotation(point-frame*ReadingPosition,frame);
        }

        bool sweepingPage;
        Vector3 sweepOrigin;

        int PageGesture(TrackedControls input)
        {
            if (!bookSpace || !heldBook || !input.Guard || input.Select ||
                !TrackedView.TryHand(false, out var right))
            {
                sweepingPage = false;
                return 0;
            }
            if (TrackedView.GuardStarted)
            {
                sweepingPage = true;
                sweepOrigin = right.position;
                return 0;
            }
            if (!sweepingPage) return 0;
            Vector3 slide = heldBook.transform.InverseTransformDirection(right.position - sweepOrigin);
            if (Mathf.Abs(slide.x) < .115f || Mathf.Abs(slide.x) < Mathf.Abs(slide.y) * 1.25f) return 0;
            sweepingPage = false; // one leaf per grip
            return slide.x < 0 ? 1 : -1;
        }

        void FollowBookAnchor()
        {
            if (!bookSpace) return;
            var anchor = TrackedView.ReadingAnchor;
            if (anchor) { OrientBook(anchor.position,anchor.rotation); return; }
            if (!heldBook || handlingBook || pageMotion != null || readingIndex < 0) return;
            var input = TrackedView.Sample(view);
            if (!input.SkillModifier || input.Guard || input.Select || TrackedView.Centered ||
                !TrackedView.TryHand(true, out var left)) return;

            // Grip to move, release to pin. Use both palms for the lower corners when
            // available. A single hand carries the left board without rolling the horizon.
            var eye = view.transform;
            var across = heldBook.transform.right;
            Vector3 midpoint = left.position + across * .18f;
            if (TrackedView.TryHand(false, out var right))
            {
                Vector3 span = right.position - left.position;
                if (span.magnitude < .17f || span.magnitude > .69f || Vector3.Dot(span, across) < .1f) return;
                midpoint = (left.position + right.position) * .5f;
                across = span.normalized;
            }
            var forward = Vector3.ProjectOnPlane(midpoint-eye.position, Vector3.up);
            if (forward.sqrMagnitude < .035f) return;
            var upright = Quaternion.LookRotation(forward.normalized, Vector3.up);
            var palms = Vector3.Cross(across, Vector3.up);
            float yaw = Mathf.Clamp(Vector3.SignedAngle(forward, palms, Vector3.up), -28f, 28f);
            float roll = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(across.y, -1f, 1f)) * Mathf.Rad2Deg, -13, 13);
            float pitch = Mathf.Atan2(eye.position.y-midpoint.y-.12f, forward.magnitude) * Mathf.Rad2Deg;
            var orientation = upright * Quaternion.Euler(Mathf.Clamp(pitch + 7,-16,47), yaw, roll);
            var offset = midpoint + orientation * new Vector3(0,.12f,.026f) - eye.position;
            float range = Mathf.Clamp(offset.magnitude,.41f,.83f);
            var along = offset.normalized;
            // Ease only the book, never the head. Refuse a position inside the furniture.
            int count = Physics.BoxCastNonAlloc(eye.position, new Vector3(.206f,.15f,.022f), along,
                bookClearance,orientation,range+.045f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
            {
                var hit = bookClearance[i];
                if (hit.transform.IsChildOf(player.transform)) continue;
                range = Mathf.Min(range,hit.distance-.045f);
            }
            if (range < .36f) return;
            float blend = 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime);
            var pose = heldBook.transform;
            OrientBook(Vector3.Lerp(pose.position,eye.position + along*range,blend),
                Quaternion.Slerp(pose.rotation,orientation,blend));
        }

        void PlaceReadingText(bool folding = false)
        {
            if (!bookSpace && !folding) return;
            card.SetParent(heldBook.transform,false);
            card.sizeDelta = new Vector2(800,600);
            card.localScale = Vector3.one*PaperScale;
            card.localPosition = Vector3.back*.01545f;
            card.localRotation = Quaternion.identity;

            // Keep the scroll mask in the right page's plane and hinge the
            // left page around the sewn crease, less than a millimetre off the paper.
            var left = Area(card,"Inside cover",Vector2.zero,card.sizeDelta);
            for (int i=card.childCount-2; i>=0; --i)
            {
                var child = (RectTransform)card.GetChild(i);
                if (child.anchoredPosition.x<0) child.SetParent(left,false);
            }
            left.localRotation = movingCover.localRotation;
            left.localPosition = (movingCover.localPosition + left.localRotation*card.localPosition
                - card.localPosition)/card.localScale.x;
            var paper = card.gameObject.AddComponent<Canvas>();
            paper.renderMode = RenderMode.WorldSpace;
            paper.worldCamera = bookSpace ? view : bookCamera;
            if (folding)
            {
                foreach (var child in card.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = heldBook.layer;
                return;
            }
            card.gameObject.AddComponent<GraphicRaycaster>();
            TrackedView.Bind(paper);
        }

        void ReleaseHeldVolume()
        {
            sweepingPage = false;
            if(bookSpace)Destroy(bookSpace.gameObject);
            else if(heldBook)Destroy(heldBook);
            bookSpace=null;
            heldBook=null;
            if(bookCamera)bookCamera.enabled=false;
        }
    }
}
