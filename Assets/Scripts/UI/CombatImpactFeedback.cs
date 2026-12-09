using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed class CombatImpactFeedback : MonoBehaviour
    {
        const float HurtDuration = .38f;
        const float GuardDuration = .22f;
        const float HitDuration = .19f;

        GameObject overlay;
        Texture2D vignette;
        RawImage edge, direction;
        readonly RawImage[] hitStrokes = new RawImage[4];
        float hurtAt = float.NegativeInfinity;
        float guardAt = float.NegativeInfinity;
        float hitAt = float.NegativeInfinity;
        float hurtStrength;
        bool hasDirection;

        void Awake()
        {
            overlay = new GameObject("Combat impact", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 310;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;

            vignette = CreateVignette();
            edge = AddImage("Damage vignette", vignette, Vector2.zero, Vector2.zero, 0);
            var rect = edge.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            direction = AddImage("Incoming direction", Texture2D.whiteTexture, Vector2.zero, new Vector2(30, 4), 0);
            for (int i = 0; i < hitStrokes.Length; i++)
            {
                float angle = 45 + 90 * i;
                var offset = Quaternion.Euler(0, 0, angle) * Vector3.right * 17;
                hitStrokes[i] = AddImage("Confirmed hit", Texture2D.whiteTexture, offset, new Vector2(9, 2), angle);
            }
            ResetFeedback();
        }

        public void Hurt(Camera view, Vector3? source, float lostHealthFraction)
        {
            if (lostHealthFraction <= 0) return;
            hurtAt = Time.unscaledTime;
            hurtStrength = Mathf.Lerp(.40f, .80f, Mathf.Clamp01(lostHealthFraction * 4));
            hasDirection = false;
            if (view && source.HasValue)
            {
                Vector3 incoming = Vector3.ProjectOnPlane(source.Value - view.transform.position, Vector3.up);
                if (incoming.sqrMagnitude > .001f)
                {
                    var forward = Vector3.Cross(view.transform.right, Vector3.up);
                    var projected = new Vector2(Vector3.Dot(view.transform.right, incoming), Vector3.Dot(forward, incoming)).normalized;
                    direction.rectTransform.anchoredPosition = projected * 76;
                    direction.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(projected.y, projected.x) * Mathf.Rad2Deg + 90);
                    hasDirection = true;
                }
            }
            Refresh();
        }

        public void Guarded()
        {
            hurtAt = float.NegativeInfinity;
            hasDirection = false;
            guardAt = Time.unscaledTime;
            Refresh();
        }

        public void ConfirmHit()
        {
            hitAt = Time.unscaledTime;
            Refresh();
        }

        public void ResetFeedback()
        {
            hurtAt = guardAt = hitAt = float.NegativeInfinity;
            hasDirection = false;
            overlay.SetActive(false);
        }

        void OnDisable()
        {
            if (overlay) ResetFeedback();
        }
        void LateUpdate()
        {
            if (overlay.activeSelf) Refresh();
        }

        void Refresh()
        {
            float now = Time.unscaledTime;
            float hurt = Mathf.Clamp01(1 - (now - hurtAt) / HurtDuration);
            float guard = Mathf.Clamp01(1 - (now - guardAt) / GuardDuration);
            float hit = Mathf.Clamp01(1 - (now - hitAt) / HitDuration);
            edge.color = hurt > 0 ? new Color(.84f, .055f, .10f, hurt * hurt * hurtStrength)
                                 : new Color(.15f, .73f, .96f, guard * guard * .35f);
            direction.color = new Color(1f, .27f, .30f, hasDirection ? hurt : 0);
            foreach (var stroke in hitStrokes) stroke.color = new Color(1f, .87f, .53f, hit);
            overlay.SetActive(hurt > 0 || guard > 0 || hit > 0);
        }

        RawImage AddImage(string imageName, Texture2D texture, Vector2 position, Vector2 size, float angle)
        {
            var image = new GameObject(imageName, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            var rect = image.rectTransform;
            rect.SetParent(overlay.transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            rect.localRotation = Quaternion.Euler(0, 0, angle);
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        static Texture2D CreateVignette()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = 2f * x / (size - 1) - 1;
                    float ny = 2f * y / (size - 1) - 1;
                    float radius = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.62f, 1.34f, radius));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        void OnDestroy()
        {
            if (overlay) Destroy(overlay);
            if (vignette) Destroy(vignette);
        }
    }
}
