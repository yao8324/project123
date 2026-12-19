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

        void FollowBookAnchor()
        {
            var anchor=TrackedView.ReadingAnchor;
            if(bookSpace && anchor)OrientBook(anchor.position,anchor.rotation);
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
            if(bookSpace)Destroy(bookSpace.gameObject);
            else if(heldBook)Destroy(heldBook);
            bookSpace=null;
            heldBook=null;
            if(bookCamera)bookCamera.enabled=false;
        }
    }
}
