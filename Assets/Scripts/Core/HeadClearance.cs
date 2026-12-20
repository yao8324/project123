using UnityEngine;

namespace ArcaneArchive.Core
{
    // A real head may leave its character capsule. Never push the tracked camera back.
    internal sealed class HeadClearance
    {
        const float Radius = .085f, Warning = .12f;
        readonly RaycastHit[] hits = new RaycastHit[16];
        readonly Collider[] overlaps = new Collider[12];
        readonly Transform body;
        readonly Camera view;
        Renderer veil;
        Material tint;
        float opacity;
        public bool Blocked { get; private set; }

        public HeadClearance(Camera camera, Transform player)
        {
            view = camera;
            body = player;
        }

        bool Obstacle(Collider hit) => hit && !hit.transform.IsChildOf(body);

        float Proximity(Vector3 origin, Vector3 eye)
        {
            var offset = eye - origin;
            float length = offset.magnitude;
            int inside = Physics.OverlapSphereNonAlloc(eye, Radius, overlaps,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < inside; i++)
                if (Obstacle(overlaps[i])) return 1;
            if (length < .01f) return 0;

            int count = Physics.SphereCastNonAlloc(origin, Radius, offset / length, hits,
                length + Warning, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = length + Warning;
            for (int i = 0; i < count; i++)
                if (Obstacle(hits[i].collider)) nearest = Mathf.Min(nearest, hits[i].distance);
            return Mathf.SmoothStep(1, 0, (nearest - length) / Warning);
        }

        public void Evaluate(Vector3 origin)
        {
            float amount = Proximity(origin, view.transform.position);
            Blocked = amount > .96f;
            opacity = Mathf.Max(amount, opacity - Time.unscaledDeltaTime * 6f);
            if (opacity < .005f)
            {
                if (veil) veil.enabled = false;
                return;
            }
            if (!veil)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Head clearance";
                var physical = quad.GetComponent<Collider>();
                physical.enabled = false;
                Object.Destroy(physical);
                quad.transform.SetParent(view.transform, false);
                quad.transform.localPosition = Vector3.forward * Mathf.Max(.3f, view.nearClipPlane + .1f);
                veil = quad.GetComponent<Renderer>();
                veil.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                veil.receiveShadows = false;
                tint = new Material(Resources.Load<Shader>("WorldMerge/HeadClearance"));
                veil.sharedMaterial = tint;
            }
            veil.enabled = true;
            tint.SetFloat("_Opacity", opacity);
        }

        public void Clear()
        {
            if (veil) Object.Destroy(veil.gameObject);
            if (tint) Object.Destroy(tint);
            Blocked = false;
        }
    }
}
