using ArcaneArchive.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        Canvas libraryPanel;
        CanvasScaler scaling;
        bool spatial;
        RectTransform lastPanel;
        PanelPointer pointer;

        // Menus sit in a fixed world plane until another menu is opened or
        // recenter is requested. Only the small walking HUD follows the view.
        void PositionPanel(bool walking)
        {
            var eye = view.transform;
            // The collider is a little narrower than the padded armrests.
            // Reserve room for the full panel, including its lower corners.
            float distance = mode == Mode.Menu ? 1.45f : walking ? .78f : 1.05f;
            if (mode != Mode.Menu)
            {
                int count = Physics.BoxCastNonAlloc(eye.position, new Vector3(.29f,.19f,.014f), eye.forward,
                    bookClearance,eye.rotation,distance+.14f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                for (int i=0; i<count; ++i)
                {
                    var hit=bookClearance[i];
                    if (hit.distance<=0 || (player && hit.transform.IsChildOf(player.transform))) continue;
                    distance=Mathf.Min(distance,Mathf.Max(.36f,hit.distance-.136f));
                }
            }
            canvas.SetPositionAndRotation(eye.position + eye.forward*distance, eye.rotation);
            canvas.localScale = Vector3.one * (distance * (walking ? .00104f : .00127f));
        }

        void SetSpatialMode(bool enabled)
        {
            spatial = enabled;
            lastPanel = null;
            if (!libraryPanel)
            {
                libraryPanel = canvas.GetComponent<Canvas>();
                scaling = canvas.GetComponent<CanvasScaler>();
            }
            if (!enabled)
            {
                pointer?.ClearPoint();
                canvas.localScale = Vector3.one;
                canvas.localRotation = Quaternion.identity;
                libraryPanel.renderMode = RenderMode.ScreenSpaceOverlay;
                libraryPanel.worldCamera = null;
                scaling.enabled = true;
                reticle.SetActive(!modal && !seated && !cleanShot);
                return;
            }
            pointer ??= new PanelPointer(transform,view);
            reticle.SetActive(false);
            scaling.enabled = false;
            libraryPanel.renderMode = RenderMode.WorldSpace;
            libraryPanel.worldCamera = view;
            canvas.sizeDelta = new Vector2(1280,720);
            PositionPanel(false);
        }

        bool PointAtPanel(TrackedControls input)
        {
            if (card != lastPanel)
            {
                lastPanel = card;
                pointer.Bind(card);
                if (!bookSpace) PositionPanel(false);
            }

            if (TrackedView.Centered)
            {
                if (!bookSpace) PositionPanel(false);
                else if (!TrackedView.ReadingAnchor) CenterBook();
            }
            if (readingIndex>=0)
            {
                TrackedAimGuide.Reading(view);
                int step = PageGesture(input);
                if (step == 0) step = TrackedView.PageStep;
                if (step != 0) { ChangeLeaf(step); return true; }
            }
            if (TrackedView.Selected) pointer.Bind(card);
            return pointer.PointAt(card, input, true);
        }
    }
}
