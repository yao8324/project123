using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ArcaneArchive.Visuals
{
    // Runtime-built opening/rebirth stage: a real white-library model rendered twice (glorious + corrupted) for the
    // dual-world composite, plus the holographic screen and particle fields. The second hall uses render-only architecture exported from the campaign scene.
    public sealed partial class WorldMergeStage : MonoBehaviour
    {
        // Layers 28/29 are unused by the project and included by the renderer's opaque and transparent layer masks.
        // (Layer 30 "TemporalAfterimages" is excluded from the renderer's transparent pass, so it cannot host the hologram.)
        public const int BrightLayer = 29;
        public const int DarkLayer = 28;
        public static readonly Color VoidColor = new Color(0.008f, 0.013f, 0.032f, 1f);
        public static readonly Color DarkVoidColor = new Color(0.040f, 0.028f, 0.062f, 1f);
        public const float ScreenWidth = 4.2f;
        public const float ScreenHeight = 2.28f;
        public static readonly Vector3 ScreenCenter = new Vector3(0f, 2.52f, -4.25f);
        public static readonly Vector3 EmblemAnchor = new Vector3(0f, 3.86f, 0.55f);

        private enum RevealGroup { Shell = 0, Shelves = 1, Structure = 2 }

        private readonly struct RevealEntry
        {
            public readonly Renderer Renderer;
            public readonly RevealGroup Group;
            public RevealEntry(Renderer renderer, RevealGroup group) { Renderer = renderer; Group = group; }
        }

        private readonly List<RevealEntry> revealEntries = new();
        private readonly List<GameObject> ownedObjects = new();
        private readonly List<Material> ownedMaterials = new();
        private readonly List<Mesh> ownedMeshes = new();
        private readonly List<GameObject> lanterns = new();
        private readonly List<MeshFilter> innerLanterns = new();
        private Mesh restoredLantern;

        public RenderTexture BrightTexture { get; private set; }
        public RenderTexture DarkTexture { get; private set; }
        public Camera BrightCamera { get; private set; }
        public Camera DarkCamera { get; private set; }
        public Transform ScreenRoot { get; private set; }
        public Transform ScreenCanvasRoot { get; set; }
        public Material HoloMaterial { get; private set; }
        public Material CompositeMaterial { get; private set; }
        public Transform BrightModel { get; private set; }
        public Transform DarkModel { get; private set; }
        public Material EmblemBrightMaterial { get; private set; }
        public Material EmblemDarkMaterial { get; private set; }
        public Transform BrightEmblem { get; private set; }
        public Transform DarkEmblem { get; private set; }
        public bool IsBuilt { get; private set; }

        public bool Build(int width, int height)
        {
            if (IsBuilt) return true;
            var prefab = Resources.Load<GameObject>("WhiteArchive/WhiteArchive");
            var campaignHall = Resources.Load<GameObject>("WorldMerge/CampaignHall");
            var sunlit = Resources.Load<Shader>("WhiteArchive/Sunlit");
            var daylight = Resources.Load<Texture2D>("WhiteArchive/Daylight");
            var hallSun = Resources.Load<Texture2D>("WhiteArchive/WhiteArchiveSun");
            var atlas = Resources.Load<Texture2D>("WhiteArchive/Illuminated");
            var holoShader = Resources.Load<Shader>("WorldMerge/HoloScreen");
            var compositeShader = Resources.Load<Shader>("WorldMerge/StageComposite");
            var corruptShader = Resources.Load<Shader>("WorldMerge/CorruptedSurface");
            var emblemShader = Resources.Load<Shader>("WorldMerge/Emblem");
            if (!prefab || !campaignHall || !sunlit || !daylight || !hallSun || !holoShader || !compositeShader || !corruptShader || !emblemShader)
            {
                Debug.LogError("[WorldMerge] Stage assets missing.");
                return false;
            }

            BrightTexture = new RenderTexture(Mathf.Max(64, width), Mathf.Max(64, height), 24, RenderTextureFormat.ARGB32)
            { name = "WorldMerge Bright RT", antiAliasing = 1, useMipMap = false, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            DarkTexture = new RenderTexture(Mathf.Max(64, width), Mathf.Max(64, height), 24, RenderTextureFormat.ARGB32)
            { name = "WorldMerge Dark RT", antiAliasing = 1, useMipMap = false, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            BrightTexture.Create();
            DarkTexture.Create();

            // ---- Cameras ----
            var brightGo = Own(new GameObject("World Merge Bright Camera"));
            brightGo.transform.SetParent(transform, false);
            BrightCamera = brightGo.AddComponent<Camera>();
            BrightCamera.cullingMask = 1 << BrightLayer;
            BrightCamera.clearFlags = CameraClearFlags.SolidColor;
            BrightCamera.backgroundColor = VoidColor;
            BrightCamera.targetTexture = BrightTexture;
            BrightCamera.nearClipPlane = 0.05f;
            BrightCamera.farClipPlane = 120f;
            BrightCamera.fieldOfView = 55f;
            BrightCamera.depth = -10;
            BrightCamera.allowHDR = false;
            BrightCamera.allowMSAA = false;
            var brightData = BrightCamera.GetUniversalAdditionalCameraData();
            brightData.allowXRRendering = false;
            brightData.renderPostProcessing = false;
            brightData.renderShadows = false;
            brightData.requiresColorOption = CameraOverrideOption.Off;
            brightData.requiresDepthOption = CameraOverrideOption.Off;

            var darkGo = Own(new GameObject("World Merge Dark Camera"));
            darkGo.transform.SetParent(transform, false);
            DarkCamera = darkGo.AddComponent<Camera>();
            DarkCamera.cullingMask = 1 << DarkLayer;
            DarkCamera.clearFlags = CameraClearFlags.SolidColor;
            DarkCamera.backgroundColor = DarkVoidColor;
            DarkCamera.targetTexture = DarkTexture;
            DarkCamera.nearClipPlane = 0.05f;
            DarkCamera.farClipPlane = 120f;
            DarkCamera.fieldOfView = 55f;
            DarkCamera.depth = -11;
            DarkCamera.allowHDR = false;
            DarkCamera.allowMSAA = false;
            DarkCamera.enabled = false;
            var darkData = DarkCamera.GetUniversalAdditionalCameraData();
            darkData.allowXRRendering = false;
            darkData.renderPostProcessing = false;
            darkData.renderShadows = false;
            darkData.requiresColorOption = CameraOverrideOption.Off;
            darkData.requiresDepthOption = CameraOverrideOption.Off;

            // ---- Glorious hall (real white archive model, sunlit procedural material) ----
            var brightRoot = Own(new GameObject("Glorious Hall"));
            brightRoot.transform.SetParent(transform, false);
            BrightModel = Instantiate(prefab, brightRoot.transform).transform;
            BrightModel.name = "White archive model";
            BrightModel.localPosition = Vector3.zero;
            BrightModel.localRotation = Quaternion.identity;
            BrightModel.localScale = Vector3.one;
            var daylightMaterial = Own(new Material(sunlit));
            daylightMaterial.SetFloat("_Drift",ArcaneArchive.Core.WorldMergeSettings.ReducedMotion?0:1);
            daylightMaterial.SetTexture("_Daylight", daylight);
            daylightMaterial.SetTexture("_Sun", hallSun);
            daylightMaterial.SetTexture("_Atlas", atlas);
            foreach (var r in BrightModel.GetComponentsInChildren<MeshRenderer>(true))
            {
                int finish = r.name switch
                {
                    "Atrium" => 1, "Binders" => 2, "Stiles" => 3,
                    "West" or "East" or "EndCap" => 4,
                    "Balustrade" or "Staircase" => 5, "Display bays" => 6,
                    "Reading lamp" => 7, "Reading chair" => 8, "Document fins" => 9,
                    "Treads" => 10, "Page layers" => 11, "Directory" => 12,
                    "Wayfinding" or "Print" => 13, "Cove lighting" => 15,
                    "Floor joints" or "Skylight fins" => 0, _ => 14
                };
                SetLayer(r.gameObject, BrightLayer);
                if (finish == 0) { r.enabled = false; continue; }
                r.sharedMaterial = daylightMaterial;
                var props = new MaterialPropertyBlock();
                props.SetFloat("_Part", finish);
                props.SetFloat("_Wing", 0f);
                props.SetFloat("_Origin", 0f);
                props.SetFloat("_Chosen", 0f);
                props.SetTexture("_Sun", hallSun);
                r.SetPropertyBlock(props);
                RevealGroup group = r.name == "Atrium" ? RevealGroup.Shell
                    : r.name is "Staircase" or "Treads" or "Reading chair" or "Reading lamp" or "Table" or "Balustrade" or "Skylight fins" or "Cove lighting" or "Floor joints"
                        ? RevealGroup.Structure : RevealGroup.Shelves;
                revealEntries.Add(new RevealEntry(r, group));
            }

            // ---- Actual campaign hall ----
            // The campaign entrance faces -Z. Map its camera height and axis to this stage's +Z view.
            var darkRoot = Own(new GameObject("Campaign Hall"));
            darkRoot.transform.SetParent(transform, false);
            DarkModel = Instantiate(campaignHall, darkRoot.transform).transform;
            DarkModel.name = "Campaign hall geometry";
            DarkModel.localRotation = Quaternion.Euler(0, 180, 0);
            DarkModel.localPosition = new Vector3(0, 0.49f, -0.95f);
            SetLayer(DarkModel.gameObject, DarkLayer);
            ChimeGate.Mount(DarkModel,"05:50",DarkLayer);
            foreach (var light in DarkModel.GetComponentsInChildren<Light>())
            {
                light.cullingMask = 1 << DarkLayer;
                light.intensity *= 0.5f;
                light.color = Color.Lerp(light.color, new Color(0.84f, 0.52f, 0.43f), 0.25f);
            }

            // One physical lantern on each side, shared across both time states.
            var lanternMaterial = Own(new Material(Resources.Load<Shader>("WorldMerge/ArtifactDetail")));
            void Desk(Transform parent, Vector3 position, int layer, bool manual)
            {
                var table = Own(new GameObject("Registration table"));
                table.layer=layer;
                table.transform.SetParent(parent,false);
                table.transform.localPosition=position;
                table.transform.localRotation=Quaternion.Euler(0,manual?0:180,0);
                table.AddComponent<MeshFilter>().sharedMesh=OwnMesh(CampaignFieldStation.WritingDesk(manual));
                table.AddComponent<MeshRenderer>().sharedMaterial=lanternMaterial;
                lanterns.Add(table);
            }
            Desk(DarkModel,new Vector3(0,.02f,3.75f),DarkLayer,true);
            Desk(transform,new Vector3(-1.665f,0,-5.23f),BrightLayer,false);
            MakeLantern("Outer copper lantern", new Vector3(-1.94f,.805f,-5.23f),true,BrightLayer,lanternMaterial);
            MakeLantern("Inner copper lantern", new Vector3(-1.39f,.805f,-5.23f),false,BrightLayer,lanternMaterial);

            // ---- Shared emblem anchor (hanging library emblem) ----
            EmblemBrightMaterial = Own(new Material(emblemShader));
            EmblemBrightMaterial.SetColor("_Tint", Color.white);
            EmblemBrightMaterial.SetFloat("_Glow", 1.28f);
            EmblemBrightMaterial.SetFloat("_Pulse", 1f);
            EmblemBrightMaterial.SetFloat("_Fade", 1f);
            EmblemDarkMaterial = Own(new Material(corruptShader));
            EmblemDarkMaterial.SetColor("_BaseColor", new Color(0.42f, 0.3f, 0.2f, 1f));
            EmblemDarkMaterial.SetColor("_BaseColor2", new Color(0.12f, 0.08f, 0.12f, 1f));
            EmblemDarkMaterial.SetColor("_VeinColor", new Color(0.95f, 0.1f, 0.22f, 1f));
            EmblemDarkMaterial.SetFloat("_Corruption", 1f);
            EmblemDarkMaterial.SetFloat("_Emission", 1.35f);
            EmblemDarkMaterial.SetFloat("_GoldVein", 0f);

            BrightEmblem = MakeEmblem("Glorious Emblem", WorldMergeEmblemMesh.Build(false), EmblemBrightMaterial, BrightLayer);
            DarkEmblem = MakeEmblem("Corrupted Emblem", WorldMergeEmblemMesh.Build(true), EmblemDarkMaterial, DarkLayer);

            // ---- Holographic screen ----
            var screenGo = Own(new GameObject("Holo Screen"));
            screenGo.transform.SetParent(transform, false);
            screenGo.transform.position = ScreenCenter;
            ScreenRoot = screenGo.transform;
            SetLayer(screenGo, BrightLayer);
            var glass = Own(new GameObject("Glass"));
            glass.transform.SetParent(ScreenRoot, false);
            SetLayer(glass, BrightLayer);
            var glassMesh = OwnMesh(MakeScreenQuad());
            glass.AddComponent<MeshFilter>().sharedMesh = glassMesh;
            var glassRenderer = glass.AddComponent<MeshRenderer>();
            HoloMaterial = Own(new Material(holoShader));
            HoloMaterial.SetFloat("_Aspect", ScreenWidth / ScreenHeight);
            glassRenderer.sharedMaterial = HoloMaterial;
            glassRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glassRenderer.receiveShadows = false;

            CompositeMaterial = Own(new Material(compositeShader));
            CompositeMaterial.SetTexture("_MainTex", BrightTexture);
            CompositeMaterial.SetTexture("_DarkTex", DarkTexture);

            BuildParticles();
            IsBuilt = true;
            return true;
        }

        private void MakeLantern(string name, Vector3 position, bool lit, int layer, Material material)
        {
            var item = Own(new GameObject(name));
            item.transform.SetParent(transform, false);
            item.transform.localPosition = position;
            item.layer = layer;
            var filter = item.AddComponent<MeshFilter>();
            filter.sharedMesh = OwnMesh(MemoryArtifactGeometry.CopperLantern(lit));
            lanterns.Add(item);
            if (!lit) innerLanterns.Add(filter);
            item.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        public void SetLanterns(bool visible, bool restored = false)
        {
            foreach (var lantern in lanterns) if (lantern.activeSelf != visible) lantern.SetActive(visible);
            if (!restored) return;
            if (!restoredLantern) restoredLantern = OwnMesh(MemoryArtifactGeometry.CopperLantern(true));
            foreach (var lamp in innerLanterns) lamp.sharedMesh = restoredLantern;
        }

        private Transform brightChain;

        private Transform MakeEmblem(string name, Mesh mesh, Material material, int layer)
        {
            var go = Own(new GameObject(name));
            go.transform.SetParent(transform, false);
            go.transform.position = EmblemAnchor;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var filter = go.AddComponent<MeshFilter>();
            Mesh recorded = OwnMesh(mesh);
            filter.sharedMesh = recorded;
            SetLayer(go, layer);
            if (layer == BrightLayer)
            {
                // Bright suspension chain from the roof.
                var chainMesh = OwnMesh(MakeChain(EmblemAnchor.y + 0.66f, 7.5f, 0.024f, new Color(0.78f, 0.58f, 0.28f)));
                var chain = Own(new GameObject("Glorious Emblem chain"));
                chain.transform.SetParent(transform, false);
                chain.transform.position = new Vector3(EmblemAnchor.x, 0, EmblemAnchor.z);
                chain.AddComponent<MeshFilter>().sharedMesh = chainMesh;
                chain.AddComponent<MeshRenderer>().sharedMaterial = EmblemBrightMaterial;
                SetLayer(chain, layer);
                brightChain = chain.transform;
            }
            return go.transform;
        }

        public void SetEmblems(bool bright, bool dark)
        {
            if (BrightEmblem && BrightEmblem.gameObject.activeSelf != bright) BrightEmblem.gameObject.SetActive(bright);
            if (brightChain && brightChain.gameObject.activeSelf != bright) brightChain.gameObject.SetActive(bright);
            if (DarkEmblem && DarkEmblem.gameObject.activeSelf != dark) DarkEmblem.gameObject.SetActive(dark);
        }

        private static Mesh MakeChain(float fromY, float toY, float width, Color color)
        {
            var b = new WorldMergeMeshBuilder();
            b.Beam(new Vector3(0, (fromY + toY) * .5f, 0), new Vector3(width, toY - fromY, width), color);
            return b.Build("Emblem chain");
        }

        private static Mesh MakeScreenQuad()
        {
            var b = new WorldMergeMeshBuilder();
            b.Quad(Vector3.zero, ScreenWidth, ScreenHeight, Color.white);
            return b.Build("Holo Screen Quad");
        }

        private bool SetBrightReveal(RevealGroup group, bool visible)
        {
            bool changed = false;
            foreach (var entry in revealEntries)
            {
                if (entry.Group != group || entry.Renderer.enabled == visible) continue;
                entry.Renderer.enabled = visible;
                changed = true;
            }
            return changed;
        }

        public void HideAllBrightGeometry()
        {
            SetBrightReveal(RevealGroup.Shell, false);
            SetBrightReveal(RevealGroup.Shelves, false);
            SetBrightReveal(RevealGroup.Structure, false);
        }

        public void RevealBrightGeometry(bool shell, bool shelves, bool structure)
        {
            SetBrightReveal(RevealGroup.Shell, shell);
            SetBrightReveal(RevealGroup.Shelves, shelves);
            SetBrightReveal(RevealGroup.Structure, structure);
        }

        public void SetHoloState(float reveal, float glitch, float erode, float fade)
        {
            if (!HoloMaterial) return;
            HoloMaterial.SetFloat("_Reveal", reveal);
            HoloMaterial.SetFloat("_Glitch", glitch);
            HoloMaterial.SetFloat("_Erode", erode);
            HoloMaterial.SetFloat("_Fade", fade);
        }

        public void SetScreenVisible(bool visible)
        {
            if (ScreenRoot && ScreenRoot.gameObject.activeSelf != visible) ScreenRoot.gameObject.SetActive(visible);
        }

        public void SetScreenPose(float scale, float roll, Vector3 offset)
        {
            if (!ScreenRoot) return;
            ScreenRoot.position = ScreenCenter + offset;
            ScreenRoot.rotation = Quaternion.Euler(0, 0, roll);
            ScreenRoot.localScale = new Vector3(scale, scale, scale);
        }

        public void SetDarkCameraActive(bool active)
        {
            if (DarkCamera && DarkCamera.enabled != active) DarkCamera.enabled = active;
        }

        public void SetCameraPose(Vector3 position, Vector3 lookAt, float fov)
        {
            var rot = Quaternion.LookRotation(lookAt - position, Vector3.up);
            if (BrightCamera)
            {
                BrightCamera.transform.SetPositionAndRotation(position, rot);
                BrightCamera.fieldOfView = fov;
            }
            if (DarkCamera)
            {
                DarkCamera.transform.SetPositionAndRotation(position, rot);
                DarkCamera.fieldOfView = fov;
            }
        }

        public void SetBrightCameraActive(bool active)
        {
            if (BrightCamera && BrightCamera.enabled != active) BrightCamera.enabled = active;
        }

        public void Dispose()
        {
            if (BrightTexture) { BrightTexture.Release(); Destroy(BrightTexture); BrightTexture = null; }
            if (DarkTexture) { DarkTexture.Release(); Destroy(DarkTexture); DarkTexture = null; }
            foreach (var m in ownedMaterials) if (m) Destroy(m);
            ownedMaterials.Clear();
            foreach (var mesh in ownedMeshes) if (mesh) Destroy(mesh);
            ownedMeshes.Clear();
            Destroy(gameObject);
        }

        private GameObject Own(GameObject go)
        {
            ownedObjects.Add(go);
            return go;
        }

        private Material Own(Material m)
        {
            ownedMaterials.Add(m);
            return m;
        }

        private Mesh OwnMesh(Mesh m)
        {
            ownedMeshes.Add(m);
            return m;
        }

        private static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayer(child.gameObject, layer);
        }
    }
}
