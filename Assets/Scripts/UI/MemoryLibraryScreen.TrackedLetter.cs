using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        // Replay the original lounge shots on the letter. The head keeps its own
        // pose, projection and background; only this lens sees the actors.
        const int LetterActorLayer = 31; // The existing book presentation layer.
        Camera letterLens;
        RawImage letterPicture;
        RenderTexture letterFrame;
        Transform[] cast;
        int[] castLayers;
        RectTransform letterSkip;
        int formerCanvasLayer = -1;

        void BeginLetterFilm(RectTransform root)
        {
            var rect = Area(root, "Reading corner film", Vector2.zero, Vector2.zero);
            Fill(rect);
            rect.SetAsFirstSibling();
            letterPicture = rect.gameObject.AddComponent<RawImage>();
            letterPicture.raycastTarget = false;
            int screenLayer = ArcaneArchive.Visuals.WorldMergeDirector.ProjectionLayer;
            // Unity batches world-space graphics under the root canvas.
            // Exclude that canvas as well, so the lens never films its own screen.
            formerCanvasLayer = libraryPanel.gameObject.layer;
            libraryPanel.gameObject.layer = screenLayer;
            foreach (var part in root.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = screenLayer;

            letterFrame = new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32)
                { name = "Morning in the library", filterMode = FilterMode.Bilinear };
            letterPicture.texture = letterFrame;
            letterLens = new GameObject("Reading corner lens").AddComponent<Camera>();
            letterLens.CopyFrom(view);
            var data = letterLens.GetUniversalAdditionalCameraData();
            data.allowXRRendering = false;
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            letterLens.allowHDR = false;
            letterLens.allowMSAA = false;
            letterLens.targetTexture = letterFrame;
            letterLens.depth = view.depth - 1;
            letterLens.nearClipPlane = .01f;
            letterLens.aspect = 16f/9;
            letterLens.ResetWorldToCameraMatrix();
            letterLens.ResetProjectionMatrix();
            letterLens.cullingMask = (view.cullingMask | (1 << LetterActorLayer)) & ~(1 << screenLayer);

            // The reading rig is released with this lens. Leave any external
            // ReadingAnchor untouched, even on a mid-sequence skip.
            heldBook.transform.SetParent(letterLens.transform, false);
            foreach (var part in heldBook.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = LetterActorLayer;
            if (iris)
            {
                cast = iris.GetComponentsInChildren<Transform>(true);
                castLayers = new int[cast.Length];
                for (int i=0; i<cast.Length; i++)
                {
                    castLayers[i] = cast[i].gameObject.layer;
                    cast[i].gameObject.layer = LetterActorLayer;
                }
            }
            pointer.Bind(letterSkip);
        }

        void EndLetterFilm()
        {
            if (formerCanvasLayer >= 0 && libraryPanel) libraryPanel.gameObject.layer = formerCanvasLayer;
            formerCanvasLayer = -1;
            if (cast != null)
                for (int i=0; i<cast.Length; i++)
                    if (cast[i]) cast[i].gameObject.layer = castLayers[i];
            cast = null;
            castLayers = null;
            if (letterLens)
            {
                letterLens.enabled = false;
                letterLens.targetTexture = null;
                Destroy(letterLens.gameObject);
            }
            if (letterPicture) letterPicture.texture = null;
            if (letterFrame)
            {
                letterFrame.Release();
                Destroy(letterFrame);
            }
            letterLens = null;
            letterFrame = null;
            letterPicture = null;
            letterSkip = null;
        }
    }
}
