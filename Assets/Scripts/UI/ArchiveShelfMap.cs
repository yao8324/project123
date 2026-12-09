using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    internal sealed class ArchiveShelfMap : RawImage
    {
        private const int Size = 160;
        private const int Radius = 78;
        private static readonly Color32 Background = new(23, 22, 32, 228);
        private static readonly Color32 Rim = new(199, 178, 137, 255);
        private static readonly Color32 Trail = new(191, 172, 252, 255);
        private static readonly Color32 Player = new(237, 215, 154, 255);
        private readonly Color32[] background = new Color32[Size * Size];
        private readonly Color32[] pixels = new Color32[Size * Size];
        private Texture2D map;
        private float refreshAt;

        public void Present(Vector3 position, Vector3 facing, Vector3 target, Vector3[] corners)
        {
            if (!map) Initialize();
            if (Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + .10f;
            Array.Copy(background, pixels, pixels.Length);

            var forward = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
            var right = Vector3.Cross(Vector3.up, forward);
            float extent = Mathf.Max(7, Vector3.ProjectOnPlane(target - position, Vector3.up).magnitude);
            float scale = (Radius - 12f) / extent;
            for (int i = 1; i < corners.Length; i++)
            {
                Vector2 a = Project(corners[i - 1] - position, forward, right, scale);
                Vector2 b = Project(corners[i] - position, forward, right, scale);
                int dots = Mathf.CeilToInt(Vector2.Distance(a, b) / 6f);
                for (int j = 0; j < dots; j++)
                    DrawDot(Vector2.Lerp(a, b, (float)j / dots), 1, Trail);
            }

            Vector2 goal = Project(target - position, forward, right, scale);
            DrawDot(goal, 6, Trail);
            DrawDot(goal, 3, Color.white);
            for (int y = -5; y <= 8; y++)
            {
                int width = Mathf.FloorToInt((8 - y) * .44f);
                for (int x = -width; x <= width; x++) pixels[(Size / 2 + y) * Size + Size / 2 + x] = Player;
            }
            map.SetPixels32(pixels);
            map.Apply(false, false);
        }

        private void Initialize()
        {
            map = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
                { name = "Archive route map", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), Vector2.one * (Size / 2f));
                if (distance <= Radius) background[y * Size + x] = distance > Radius - 2 ? Rim : Background;
            }
            texture = map;
        }

        private static Vector2 Project(Vector3 offset, Vector3 forward, Vector3 right, float scale) =>
            Vector2.ClampMagnitude(new Vector2(Vector3.Dot(offset, right), Vector3.Dot(offset, forward)) * scale, Radius - 10);

        private void DrawDot(Vector2 position, int radius, Color32 tint)
        {
            int cx = Size / 2 + Mathf.RoundToInt(position.x);
            int cy = Size / 2 + Mathf.RoundToInt(position.y);
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
                if (x * x + y * y <= radius * radius) pixels[(cy + y) * Size + cx + x] = tint;
        }

        protected override void OnDestroy()
        {
            if (map) Destroy(map);
            base.OnDestroy();
        }
    }
}
