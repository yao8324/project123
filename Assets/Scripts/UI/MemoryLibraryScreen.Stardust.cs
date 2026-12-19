using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private bool cleanShot, expandedWing;
        private Mesh dustMesh;
        private MeshRenderer dustRenderer;
        private readonly List<Vector3> dustVertices = new(256);
        private readonly List<Vector4> dustUV = new(256);
        private readonly List<int> dustIndices = new(384);
        private const float DustReach = 5.6f;
        private const float Spacing = .29f;

        // A short history of real positions follows Iris, even when she moves off the centreline.
        private struct Speck
        {
            public Vector3 position;
            public float born;
        }
        private readonly Speck[] wake = new Speck[24];
        private int wakeHead, wakeCount;
        private float lastEmission;

        private void ToggleCleanShot()
        {
            cleanShot = !cleanShot;
            reticle.SetActive(!cleanShot && !seated);
            SetPrompt("");
            TintFile(highlightedBook);
            if (hovered != highlightedBook) TintFile(hovered);
            nextRoute = 0;
        }

        private void CreateStardust()
        {
            var go = new GameObject("Iris stardust", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(arrival.parent, true);
            dustMesh = new Mesh { name = "Local guide marks" };
            dustMesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = dustMesh;
            dustRenderer = go.GetComponent<MeshRenderer>();
            dustRenderer.sharedMaterial = pathInk;
            dustRenderer.shadowCastingMode = ShadowCastingMode.Off;
            dustRenderer.receiveShadows = false;
            dustRenderer.enabled = false;
        }

        private void ClearWake()
        {
            wakeHead = wakeCount = 0;
            lastEmission = 0;
        }

        private void HideStardust()
        {
            if (dustRenderer) dustRenderer.enabled = false;
            ClearWake();
        }

        // One draw call. UV.z selects a soft mote, four-point glint or engraved turn mark.
        private void GuideQuad(Vector3 p, Vector3 right, Vector3 up, int kind, float opacity)
        {
            if (opacity < .012f) return;
            int n = dustVertices.Count;
            dustVertices.Add(p - right - up);
            dustVertices.Add(p + right - up);
            dustVertices.Add(p + right + up);
            dustVertices.Add(p - right + up);
            dustUV.Add(new Vector4(-1, -1, kind, opacity));
            dustUV.Add(new Vector4(1, -1, kind, opacity));
            dustUV.Add(new Vector4(1, 1, kind, opacity));
            dustUV.Add(new Vector4(-1, 1, kind, opacity));
            dustIndices.Add(n); dustIndices.Add(n + 1); dustIndices.Add(n + 2);
            dustIndices.Add(n); dustIndices.Add(n + 2); dustIndices.Add(n + 3);
        }

        private void Spark(Vector3 p, float size, float opacity, bool star)
        {
            GuideQuad(p, view.transform.right * size, view.transform.up * size, star ? 1 : 0, opacity);
        }

        private void DrawWake(float fade)
        {
            if (!iris || !iris.gameObject.activeSelf || reducedMotion || relocating)
            {
                ClearWake();
                return;
            }
            float now = Time.unscaledTime;
            if (moveGuide && guideScale > .4f && now - lastEmission > .046f)
            {
                lastEmission = now;
                wake[wakeHead] = new Speck { position = iris.position - Vector3.up * .18f, born = now };
                wakeHead = (wakeHead + 1) % wake.Length;
                wakeCount = Mathf.Min(wake.Length, wakeCount + 1);
            }
            for (int i = 0; i < wakeCount; i++)
            {
                float age = (now - wake[i].born) / 1.08f;
                if (age >= 1) continue;
                float a = i * 2.4f;
                var drift = new Vector3(.16f * Mathf.Cos(a), -.36f - .15f * Mathf.Sin(a), .16f * Mathf.Sin(a));
                Vector3 p = wake[i].position + drift * age;
                float alpha = fade * (1 - age * age) * .8f;
                Spark(p, i % 4 == 0 ? .061f : .024f, alpha, i % 4 == 0);
            }
        }

        private static float SmoothRange(float a, float b, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, value));

        private void DrawStardust()
        {
            float fade = SmoothRange(.5f, 2.45f, goalDistance);
            if (fade == 0) { HideStardust(); return; }
            dustVertices.Clear();
            dustUV.Clear();
            dustIndices.Clear();
            DrawWake(fade);
            float time = reducedMotion ? 0 : Time.unscaledTime;
            float front = iris && !reducedMotion && destination == Stop.Shelf
                ? Mathf.Clamp((time - departure - .13f) * 4.9f, 0, DustReach + 1)
                : DustReach + 1;
            float Visibility(float d) => fade * SmoothRange(.42f, 1.1f, d)
                * (1 - SmoothRange(3.25f, DustReach, d)) * SmoothRange(0, .85f, front - d);

            // Anchor spacing to the remaining distance, so walking forward doesn't drag the stars.
            float next = Mathf.Repeat(goalDistance, Spacing);
            float travelled = 0;
            float lastTurn = -2;
            for (int i = 1; i < trail.Count && travelled < DustReach; i++)
            {
                Vector3 edge = trail[i] - trail[i - 1];
                float length = edge.magnitude;
                if (length < .001f) continue;
                Vector3 axis = edge / length;
                Vector3 side = Vector3.Cross(Vector3.up, axis).normalized;
                float end = travelled + length;
                for (; next < end && next < DustReach; next += Spacing)
                {
                    float alpha = Visibility(next);
                    if (alpha < .01f) continue;
                    int id = Mathf.RoundToInt((goalDistance - next) / Spacing);
                    float phase = id * 2.4f;
                    float drift = Mathf.Sin(phase + time * 1.65f);
                    var p = trail[i - 1] + axis * (next - travelled);
                    p = TrailPoint(p) + side * (.145f * Mathf.Sin(phase) + .028f * drift);
                    p.y += .16f + .09f * Mathf.Cos(phase * 1.7f) + .042f * drift;
                    bool star = id % 3 == 0;
                    Spark(p, directBridge ? (star ? .185f : .092f) : star ? .084f : .037f, alpha * (.83f + .17f * drift), star);
                    if (id % 2 == 0)
                        Spark(p - side * .19f + Vector3.up * .073f, .022f, alpha * .72f, false);
                }
                travelled = end;
                if (i + 1 >= trail.Count || end - lastTurn < 1.1f || nav.OnStair(trail[i])) continue;
                var outgoing = Vector3.ProjectOnPlane(trail[i + 1] - trail[i], Vector3.up).normalized;
                var incoming = Vector3.ProjectOnPlane(edge, Vector3.up).normalized;
                if (outgoing.sqrMagnitude < .5f || Vector3.Dot(incoming, outgoing) > .84f) continue;
                lastTurn = end;
                GuideQuad(TrailPoint(trail[i]), Vector3.Cross(Vector3.up, outgoing) * .32f,
                    outgoing * .32f, 2, Visibility(end));
            }
            dustRenderer.enabled = dustVertices.Count > 0;
            if (!dustRenderer.enabled) return;
            dustMesh.Clear();
            dustMesh.SetVertices(dustVertices);
            dustMesh.SetUVs(0, dustUV);
            dustMesh.SetTriangles(dustIndices, 0);
        }
    }
}
