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
        private MeshRenderer outline;
        private Mesh inlay;
        private Vector3 focus;
        private bool attemptedFit;
        private NavMeshDataInstance navInstance;

        public bool HasBook { get; private set; }
        public bool IsPending => seal != null && !HasBook;
        public Material HighlightMaterial => highlightMaterial;
        public Vector3 FocusPoint => transform.TransformPoint(focus);
        public Vector3 NamePoint => FocusPoint + transform.up * .47f;
        public Vector3 ApproachPoint => transform.TransformPoint(new Vector3(focus.x, 0, 1.2f));
        public Vector3 IndoorArrival => indoorArrival;
        public string InteractionPrompt => HasBook ? T("禁书已封藏") : IsPending ? T("封藏手中的禁书") : T("请先从封藏工作台带一本禁书");

        private void Awake()
        {
            target = GetComponent<BoxCollider>();
            focus = target.center;
        }

        public void StartVisit(Action onSeal)
        {
            ClearVisit();
            seal = onSeal;
            if (!attemptedFit && highlightMaterial) FitToShelf();
            EnableNavigation();
        }

        public void EnableNavigation()
        {
            if (navigation && !navInstance.valid) navInstance = NavMesh.AddNavMeshData(navigation);
        }

        public void SetHighlightVisible(bool visible)
        {
            if (visible && !outline && highlightMaterial && !attemptedFit) FitToShelf();
            if (outline) outline.enabled = visible;
        }

        // The stand's trigger is in the aisle. Look inside the original bay once and
        // measure the actual opening, including the different depths of wood and brass.
        private void FitToShelf()
        {
            attemptedFit = true;
            Vector3 seed = target.center + new Vector3(target.size.x * .245f, -target.size.y * .11f, 0);
            Vector3 origin = transform.TransformPoint(seed);
            Vector3 normal = transform.forward;
            bool Cast(Vector3 start, Vector3 direction, float range, out RaycastHit hit) =>
                Physics.Raycast(start, direction, out hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            if (!Cast(origin, -normal, 1.6f, out var back)) return;
            Vector3 inside = origin - normal * (back.distance * .65f);
            if (!Cast(inside, -transform.right, 1.4f, out var a) ||
                !Cast(inside, transform.right, 1.4f, out var b) ||
                !Cast(inside, -transform.up, .75f, out var c) ||
                !Cast(inside, transform.up, .75f, out var d)) return;
            float left = transform.InverseTransformPoint(a.point).x;
            float right = transform.InverseTransformPoint(b.point).x;
            float bottom = transform.InverseTransformPoint(c.point).y - .025f;
            float top = transform.InverseTransformPoint(d.point).y + .015f;
            if (right - left < .35f || top - bottom < .18f) return;

            float x = (left + right) * .5f, y = (bottom + top) * .5f;
            bool Surface(float u, float v, out float z)
            {
                Vector3 start = transform.TransformPoint(new Vector3(u, v, seed.z));
                bool found = Cast(start, -normal, back.distance * .9f, out var face);
                z = found ? transform.InverseTransformPoint(face.point).z : 0;
                return found;
            }
            if (!Surface(x, bottom, out float low) || !Surface(x, top, out float high) ||
                !Surface(left - .012f, y, out float near) || !Surface(right + .012f, y, out float far)) return;

            // Fixed, shallow inlays stay attached at grazing angles and in both eyes.
            // The posts return into the opening, so the illuminated corners meet the rails.
            var mesh = new ArcaneArchive.Visuals.WorldMergeMeshBuilder();
            void Rail(float row, float face)
            {
                mesh.Beam(new Vector3(x, row, face), new Vector3(right - left, .012f, .007f), Color.white);
                foreach (float side in new[] {left, right})
                    mesh.Beam(new Vector3(side, row, face + .003f), new Vector3(.024f,.024f,.008f), Color.white, 45);
            }
            void Post(float side, float face)
            {
                mesh.Beam(new Vector3(side, y, face - .006f), new Vector3(.012f, top - bottom, .019f), Color.white);
            }
            Rail(bottom, low);
            Rail(top, high);
            Post(left, near);
            Post(right, far);

            var marker = new GameObject("SealShelfHighlight", typeof(MeshFilter), typeof(MeshRenderer));
            marker.transform.SetParent(transform, false);
            inlay = mesh.Build("Field record • shelf inlay");
            marker.GetComponent<MeshFilter>().sharedMesh = inlay;
            outline = marker.GetComponent<MeshRenderer>();
            outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            outline.receiveShadows = false;
            outline.sharedMaterial = highlightMaterial;
            outline.enabled = false;

            // Keep level desktop aiming easy. Move the actual ray target up to the wood,
            // leaving just enough clearance for the raised trim and oblique hand rays.
            float front = Mathf.Max(Mathf.Max(low, high), Mathf.Max(near, far));
            focus = new Vector3(x, y, front + .016f);
            target.center = new Vector3(x, target.center.y, focus.z);
            target.size = new Vector3(right - left + .08f, target.size.y, .024f);
        }

        private void OnDestroy()
        {
            if (inlay) Destroy(inlay);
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
