using ArcaneArchive.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    // One device-independent ray per active surface. All tests are in world
    // coordinates, including controls on the hinged left page.
    internal sealed class PanelPointer
    {
        readonly Transform owner;
        readonly Camera view;
        RectTransform pointMarker;
        Selectable pointed;
        PointerEventData pointerData;
        readonly List<Selectable> choices = new();
        readonly List<ScrollRect> scrolls = new();

        public PanelPointer(Transform owner, Camera view)
        {
            this.owner = owner;
            this.view = view;
        }

        void Ring(float size,Color color)
        {
            var icon = new GameObject("Aim",typeof(RectTransform),typeof(LibrarySymbol)).GetComponent<LibrarySymbol>();
            icon.rectTransform.SetParent(pointMarker,false);
            icon.rectTransform.sizeDelta=Vector2.one*size;
            icon.color=color;
            icon.Draw(Symbol.Reticle);
            icon.raycastTarget=false;
        }

        public void DrawPoint(Vector3 point, bool hot)
        {
            if (!pointMarker)
            {
                var marker = new GameObject("Reading pointer",typeof(RectTransform),typeof(Canvas));
                pointMarker = (RectTransform)marker.transform;
                if (!(owner is RectTransform)) pointMarker.SetParent(owner,false);
                var face = marker.GetComponent<Canvas>();
                face.renderMode = RenderMode.WorldSpace;
                face.worldCamera = view;
                face.sortingOrder = 910;
                Ring(32,Color.white);
                Ring(24,new Color32(12,77,79,255));
            }
            TrackedAimGuide.Target(view,point,hot);
            pointMarker.gameObject.SetActive(true);
            Vector3 delta = point - view.transform.position;
            pointMarker.SetPositionAndRotation(point - delta.normalized*.005f,view.transform.rotation);
            pointMarker.localScale = Vector3.one*(Mathf.Clamp(delta.magnitude,.25f,2)*(hot ? .00104f : .00078f));
        }

        public void Release()
        {
            if (pointMarker) Object.Destroy(pointMarker.gameObject);
        }

        public void ClearPoint()
        {
            if (pointMarker) pointMarker.gameObject.SetActive(false);
            HoverChoice(null);
        }

        void HoverChoice(Selectable next)
        {
            if (next == pointed) return;
            pointerData ??= new PointerEventData(EventSystem.current);
            if (pointed) ExecuteEvents.Execute(pointed.gameObject,pointerData,ExecuteEvents.pointerExitHandler);
            pointed = next;
            if (next) ExecuteEvents.Execute(next.gameObject,pointerData,ExecuteEvents.pointerEnterHandler);
        }

        // Project the controller ray directly onto each board. A flat screen-pixel
        // conversion would give different selections in the left and right eyes.
        internal static bool OnPaper(Ray ray, RectTransform rect, out Vector3 hit)
        {
            hit = default;
            float dot = Vector3.Dot(ray.direction,rect.forward);
            if (dot < .001f) return false;
            float distance = Vector3.Dot(rect.position - ray.origin,rect.forward)/dot;
            if (distance < 0 || distance > 3.1f) return false;
            hit = ray.GetPoint(distance);
            return rect.rect.Contains(rect.InverseTransformPoint(hit));
        }

        void ScrollPaper(float axis)
        {
            if (Mathf.Abs(axis)<.22f) return;
            foreach (var scroll in scrolls)
            {
                if (!scroll || !scroll.isActiveAndEnabled || !scroll.vertical || !scroll.content) continue;
                var window = scroll.viewport ? scroll.viewport : (RectTransform)scroll.transform;
                float overflow = scroll.content.rect.height - window.rect.height;
                if (overflow < 1) continue;
                scroll.StopMovement();
                float delta = Mathf.Sign(axis)*Mathf.InverseLerp(.22f,1,Mathf.Abs(axis))
                    * window.rect.height * 1.4f * Mathf.Min(Time.unscaledDeltaTime,.05f);
                scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + delta / overflow);
                break;
            }
        }

        public void Bind(RectTransform card)
        {
            card.GetComponentsInChildren(true, choices);
            card.GetComponentsInChildren(true, scrolls);
        }

        public bool PointAt(RectTransform card, TrackedControls input, bool accept)
        {
            ScrollPaper(input.Navigate.y);
            Selectable target = null;
            Vector3 hit = default;
            for (int i=choices.Count-1; i>=0; --i)
            {
                var item = choices[i];
                if (!item || !item.isActiveAndEnabled || !item.IsInteractable() || item is Scrollbar) continue;
                if (!OnPaper(input.Pointer,(RectTransform)item.transform,out hit)) continue;
                var mask = item.GetComponentInParent<RectMask2D>();
                if (mask && !mask.rectTransform.rect.Contains(mask.rectTransform.InverseTransformPoint(hit))) continue;
                target = item;
                break;
            }
            HoverChoice(target);
            if (target || OnPaper(input.Pointer,card,out hit)) DrawPoint(hit,target);
            else ClearPoint();
            if (!target || !accept) return false;
            if (target is Slider slider && input.Select)
            {
                var bounds = (RectTransform)slider.transform;
                float x = bounds.InverseTransformPoint(hit).x;
                slider.normalizedValue = Mathf.InverseLerp(bounds.rect.xMin,bounds.rect.xMax,x);
                return true;
            }
            if (!TrackedView.Selected || pointerData == null) return false;
            pointerData.position = view.WorldToScreenPoint(hit);
            pointerData.button = PointerEventData.InputButton.Left;
            ExecuteEvents.Execute(target.gameObject,pointerData,ExecuteEvents.pointerClickHandler);
            return true;
        }
    }
}
