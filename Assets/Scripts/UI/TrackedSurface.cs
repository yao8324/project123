using ArcaneArchive.Core;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    // A tracked scene keeps its existing canvases, callbacks and layout units.
    // HUDs follow the eyes. Menus stay in the world while a choice is made.
    [DefaultExecutionOrder(800)]
    internal sealed class TrackedSurface : MonoBehaviour
    {
        Camera eye;
        RectTransform rect;
        Func<bool> modal;
        PanelPointer pointer;
        bool pinned;
        float refresh;
        int entered;
        readonly RaycastHit[] clearance = new RaycastHit[12];

        internal static void Attach(Canvas canvas, Camera view, Func<bool> isOpen=null)
        {
            if (!TrackedView.Active) return;
            var surface = canvas.gameObject.AddComponent<TrackedSurface>();
            surface.rect = (RectTransform)canvas.transform;
            surface.eye = view ? view : Camera.main;
            surface.modal = isOpen;
            canvas.pixelPerfect=false;
            if (canvas.TryGetComponent(out CanvasScaler scaler)) scaler.enabled=false;
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = surface.eye;
            surface.rect.sizeDelta = new Vector2(1280,720);
            if (surface.eye) surface.Place(false);
        }

        void Place(bool focus)
        {
            Transform head = eye.transform;
            float distance = focus ? 1.12f : .80f;
            int count = Physics.BoxCastNonAlloc(head.position,new Vector3(.26f,.17f,.014f),head.forward,
                clearance,head.rotation,distance+.08f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for (int i=0;i<count;i++)
            {
                var hit = clearance[i];
                if (hit.distance<=0 || head.IsChildOf(hit.transform)) continue;
                distance = Mathf.Min(distance, Mathf.Max(.37f,hit.distance-.085f));
            }
            rect.SetPositionAndRotation(head.position+head.forward*distance,head.rotation);
            rect.localScale=Vector3.one*(distance*(focus ? .00128f : .00112f));
        }

        void LateUpdate()
        {
            if (!rect) return;
            if (!eye)
            {
                eye = Camera.main;
                if (!eye) return;
                GetComponent<Canvas>().worldCamera = eye;
            }
            if (!eye.enabled) return;
            bool focus = modal != null && modal();
            var input = TrackedView.Sample(eye);
            if (!focus || !pinned || TrackedView.Centered) Place(focus);
            if (!focus)
            {
                pointer?.ClearPoint();
                pinned = false;
                return;
            }
            pointer ??= new PanelPointer(transform,eye);
            if (!pinned) entered = Time.frameCount;
            // The same canvas can be repopulated in place. Refresh on presses,
            // without searching the entire UI tree on every frame.
            if (!pinned || Time.unscaledTime>=refresh || TrackedView.Selected)
            {
                pointer.Bind(rect);
                refresh = Time.unscaledTime+.2f;
            }
            pinned = true;
            pointer.PointAt(rect,input,Time.frameCount!=entered);
        }

        void OnDestroy() => pointer?.Release();

        void OnDisable()
        {
            pointer?.ClearPoint();
            pinned=false;
        }
    }
}
