using static ArcaneArchive.Core.RiftText;
using System;
using UnityEngine;
using UnityEngine.AI;

namespace ArcaneArchive.Interaction
{
    [RequireComponent(typeof(BoxCollider))]
    internal sealed class ForbiddenBookSealStand : MonoBehaviour, IInteractable
    {
        public static string DisplayName => T("禁书封藏架");
        [SerializeField] private NavMeshData navigation;
        [SerializeField] private Material highlightMaterial;
        [SerializeField] private Transform entrance;
        [SerializeField] private Vector3 indoorArrival;

        private Action seal;
        private BoxCollider target;
        private LineRenderer outline;
        private NavMeshDataInstance navInstance;

        public bool HasBook { get; private set; }
        public bool IsPending => seal != null && !HasBook;
        public Material HighlightMaterial => highlightMaterial;
        public Vector3 FocusPoint => transform.TransformPoint(target.center);
        public Vector3 NamePoint => transform.TransformPoint(target.center + Vector3.up * (target.size.y * .5f + .2f));
        public Vector3 ApproachPoint => transform.position + transform.forward * 1.2f;
        public Vector3 IndoorArrival => indoorArrival;
        public string InteractionPrompt => HasBook ? T("禁书已封藏") : IsPending ? T("封藏手中的禁书") : T("请先从封藏工作台带一本禁书");

        private void Awake()
        {
            target = GetComponent<BoxCollider>();
        }

        public void StartVisit(Action onSeal)
        {
            ClearVisit();
            seal = onSeal;
            EnableNavigation();
        }

        public void EnableNavigation()
        {
            if (navigation && !navInstance.valid) navInstance = NavMesh.AddNavMeshData(navigation);
        }

        public void SetHighlightVisible(bool visible)
        {
            if (!visible)
            {
                if (outline) outline.enabled = false;
                return;
            }

            if (!outline && highlightMaterial)
            {
                var marker = new GameObject("SealShelfHighlight");
                marker.transform.SetParent(transform, false);
                outline = marker.AddComponent<LineRenderer>();
                outline.useWorldSpace = false;
                outline.loop = true;
                outline.sharedMaterial = highlightMaterial;
                outline.startWidth = outline.endWidth = .055f;
                outline.numCornerVertices = 2;
                Vector3 center = target.center;
                // Centre the guide inside the left bay, clear of the centre upright.
                center.x += target.size.x * .245f;
                center.y -= target.size.y * .11f;
                float width = Mathf.Min(.39f,target.size.x * .19f);
                float height = Mathf.Min(.23f,target.size.y * .5f);
                outline.positionCount = 4;
                outline.SetPositions(new[]
                {
                    center + new Vector3(-width, height, 0),
                    center + new Vector3(width, height, 0),
                    center + new Vector3(width, -height, 0),
                    center + new Vector3(-width, -height, 0)
                });
            }
            if (outline) outline.enabled = true;
        }

        public bool CanInteractFrom(Camera view, float distance)
        {
            if (!IsPending || (target.ClosestPoint(view.transform.position) - view.transform.position).sqrMagnitude > distance * distance)
                return false;

            Vector3 towards = FocusPoint - view.transform.position;
            Vector3 flat = Vector3.ProjectOnPlane(towards, Vector3.up);
            Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
            return Vector3.Dot(flat.normalized, forward.normalized) > .72f &&
                !Physics.Linecast(view.transform.position, FocusPoint, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public Vector3[] GetRoute(Vector3 from, Vector3 destination, NavMeshPath path)
        {
            if (!navInstance.valid ||
                !NavMesh.SamplePosition(from, out var start, 1.6f, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(destination, out var end, 1.5f, NavMesh.AllAreas))
                return Array.Empty<Vector3>();
            return NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete ? path.corners : Array.Empty<Vector3>();
        }

        public bool IsOutside(Vector3 position) => entrance && entrance.InverseTransformPoint(position).z < 0;

        public void Interact(PlayerInteractor interactor)
        {
            if (IsPending) seal.Invoke();
        }

        public void MarkSealed()
        {
            HasBook = true;
            StopGuidance();
        }

        public void ClearVisit()
        {
            HasBook = false;
            seal = null;
            StopGuidance();
        }

        private void StopGuidance()
        {
            SetHighlightVisible(false);
            if (navInstance.valid) navInstance.Remove();
        }

        private void OnDisable() => ClearVisit();
    }
}
