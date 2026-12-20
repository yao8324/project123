using static ArcaneArchive.Core.LibraryLanguage;
using System;
using System.Linq;
using System.Text;
using ArcaneArchive.Knowledge;
using TMPro;
using UnityEngine;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        [Serializable] private sealed class BoundsFile { public Volume[] bounds = Array.Empty<Volume>(); }
        [Serializable] private sealed class Volume
        {
            public string name = "";
            public float x = 0, y = 0, z = 0, width = 0, height = 0, depth = 0, tilt = 0;
        }

        private Material roomPaper, filePaper;
        private Transform arrival;
        private Collider terminal;
        private int[] places;
        private string[] addresses;
        private int hovered = -1;

        private Transform stair;
        private static readonly Color CyanTab = new Color32(0, 158, 174, 255);
        private static readonly Color AmberTab = new Color32(228, 147, 21, 255);
        private static readonly Color LabelInk = new Color32(32, 50, 60, 255);
        private const string ArchiveResources = "WhiteArchive/";

        private GameObject galleryModel;
        private BoundsFile galleryBoxes;
        private Transform dock, entranceWall, additions;
        private int roomCount;
        private float summaryUntil;
        private int ImportLimit => arrival ? ArchivePlacement.Capacity : shelfSlots.Length;
        private string CollectionSummary => roomCount == 0 ? (IsEnglish ? $"Main hall  ·  Files {books.Length}" : $"{books.Length} 份文档 · 主馆")
            : (IsEnglish ? $"Files {books.Length}  ·  Wings {roomCount}  ·  {Mathf.Abs(entranceWall.position.z):0.#} m added" : $"{books.Length} 份文档 · 主馆 + {roomCount} 段展廊 · 延伸 {Mathf.Abs(entranceWall.position.z):0.#} 米");

        private static Transform[] FindSlots(Transform root, int count) =>
            Enumerable.Range(1, count).Select(i => root.Find($"File_{i:00}")).ToArray();

        private void InstallArchive()
        {
            var model = Resources.Load<GameObject>(ArchiveResources + "WhiteArchive");
            var shader = Resources.Load<Shader>(ArchiveResources + "Paper");
            var layout = Resources.Load<TextAsset>(ArchiveResources + "ArchiveBounds");
            galleryModel = Resources.Load<GameObject>(ArchiveResources + "Gallery");
            var moduleLayout = Resources.Load<TextAsset>(ArchiveResources + "GalleryBounds");
            if (!model || !layout || !shader || !shader.isSupported || !galleryModel || !moduleLayout) return;
            var kit = galleryModel.transform;
            galleryBoxes = JsonUtility.FromJson<BoundsFile>(moduleLayout.text);
            var boxes = JsonUtility.FromJson<BoundsFile>(layout.text);
            if (!kit.Find("NextDock") || !kit.Find("Entrance") || !kit.Find("West") || !kit.Find("East")
                || !kit.Find("FrontID") || !kit.Find("RearID")
                || !kit.Find("WestNumber") || !kit.Find("EastNumber") || galleryBoxes.bounds.Length == 0
                || FindSlots(kit, ArchivePlacement.GallerySize).Any(slot => !slot)) return;
            var gallery = Instantiate(model);
            gallery.name = "White Archive";
            var slots = FindSlots(gallery.transform, ArchivePlacement.LobbySize);
            var entry = gallery.transform.Find("Arrival");
            var cap = gallery.transform.Find("EndCap");
            dock = gallery.transform.Find("ExpansionDock");
            if (slots.Any(slot => !slot) || !entry || !cap || !dock || boxes.bounds.Length == 0)
            {
                Destroy(gallery);
                return;
            }
            roomPaper = new Material(shader);
            PrepareDaylight();
            filePaper = new Material(shader);
            filePaper.SetFloat("_Flat", 1);
            entranceWall = new GameObject("Movable entrance").transform;
            entranceWall.SetParent(gallery.transform, true);
            cap.SetParent(entranceWall, true);
            Furnish(gallery, boxes, true, true);
            // Keep the original scene and all of its authored slots as a fallback for missing assets.
            shelfSlots[0].root.gameObject.SetActive(false);
            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root.name is "Side boundary" or "End boundary" or "Continuous deck") root.SetActive(false);
            shelfSlots = slots;
            arrival = entry;
            if(!ArcaneArchive.Core.TrackedView.Active)view.fieldOfView = 66;
            view.backgroundColor = new Color32(228, 234, 236, 255);
            Physics.SyncTransforms();
            player.TryReturnToSpawn(arrival.position, Quaternion.identity);
        }

        private void Furnish(GameObject section, BoundsFile layout, bool west, bool east)
        {
            FinishSection(section);
            foreach (var b in layout.bounds)
            {
                if ((!west && b.name.StartsWith("West ", StringComparison.Ordinal)) ||
                    (!east && b.name.StartsWith("East ", StringComparison.Ordinal))) continue;
                var obj = new GameObject(b.name, typeof(BoxCollider));
                var parent = b.name.StartsWith("EndCap ", StringComparison.Ordinal) ? entranceWall : section.transform;
                obj.transform.SetParent(parent, false);
                obj.transform.SetPositionAndRotation(section.transform.position + new Vector3(b.x, b.y, b.z),
                    Quaternion.Euler(b.tilt, 0, 0));
                var box = obj.GetComponent<BoxCollider>();
                box.size = new Vector3(b.width, b.height, b.depth);
                if (b.name == "Search terminal") terminal = box;
                if (b.name == "Lounge") lounge = box;
                if (b.name == "Table" && section.transform == lounge?.transform.parent) readingTable=box;
                if (b.name == "Grand stair") stair = obj.transform;
            }
        }

        private void OpenCase(Transform unit, string side, int count)
        {
            unit.Find(side).gameObject.SetActive(count > 0);
            if (count == 0) return;
            var label = DisplayLabel(unit, side + "Number", $"{count:00}  FILE{(count == 1 ? "" : "S")}", 1.78f);
            label.rectTransform.sizeDelta = new Vector2(2.35f, .42f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
        }

        private TextMeshPro DisplayLabel(Transform unit, string marker, string text, float size)
        {
            var label = new GameObject("Gallery label", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(unit, false);
            label.transform.position = unit.Find(marker).position;
            label.rectTransform.sizeDelta = new Vector2(.94f, .52f);
            label.font = font;
            label.fontSize = size;
            label.color = LabelInk;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = text;
            return label;
        }

        private Transform[] ExpandArchive(bool keepPosition)
        {
            var plan = new ArchivePlacement(books);
            places = plan.Slots;
            roomCount = plan.Rooms;
            if (additions)
            {
                // Remove old colliders immediately, even when two imports happen on the same frame.
                additions.gameObject.SetActive(false);
                Destroy(additions.gameObject);
            }
            additions = new GameObject("Generated galleries").transform;
            additions.SetParent(arrival.parent, true);
            var points = new Transform[shelfSlots.Length + roomCount * ArchivePlacement.GallerySize];
            shelfSlots.CopyTo(points, 0);
            Vector3 start = arrival.position, edge = dock.position;
            for (int n = 0; n < roomCount; n++)
            {
                var wing = Instantiate(galleryModel, edge, Quaternion.identity, additions);
                wing.name = $"Gallery {n + 1:00}";
                int west = plan.SideCount(n, 0), east = plan.SideCount(n, 1);
                Furnish(wing, galleryBoxes, west > 0, east > 0);
                OpenCase(wing.transform, "West", west);
                OpenCase(wing.transform, "East", east);
                string number = (n + 1).ToString("00");
                DisplayLabel(wing.transform, "FrontID", number, 3.55f);
                DisplayLabel(wing.transform, "RearID", number, 3.55f).transform.rotation = Quaternion.Euler(0, 180, 0);
                FindSlots(wing.transform, ArchivePlacement.GallerySize)
                    .CopyTo(points, shelfSlots.Length + n * ArchivePlacement.GallerySize);
                edge = wing.transform.Find("NextDock").position;
                start = wing.transform.Find("Entrance").position;
            }
            entranceWall.position = edge - dock.position;
            Physics.SyncTransforms();
            // Appending at the computer leaves the visitor looking at the same screen.
            // A newly populated side can occupy an old lounge: in that case use the safe entry.
            var here = player.transform.position;
            bool blocked = keepPosition && Physics.OverlapCapsule(here+Vector3.up*.45f,here+Vector3.up*1.45f,.28f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(c=>c.transform.IsChildOf(additions));
            if ((!keepPosition || blocked) && !player.TryReturnToSpawn(start, Quaternion.identity))
                player.TryReturnToSpawn(arrival.position, Quaternion.identity);
            summaryUntil = Time.unscaledTime + 4;
            return points;
        }

        void LightReadingRoom()
        {
            var air=gameObject.AddComponent<ArcaneArchive.Visuals.LibraryAtmosphere>();
            air.Motes(arrival.position+new Vector3(.1f,2.4f,4),Quaternion.identity,
                new Vector3(9,5,10),new Color(1,.8f,.39f,.61f),.048f,23);
            if(readingTable)
            {
                var cup = readingTable.transform.parent.TransformPoint(Saucer);
                air.Motes(cup + Vector3.up*.153f,
                    Quaternion.identity,new Vector3(.04f,.022f,.035f),new Color(.96f,.92f,.8f,.20f),.09f,17,true);
            }
        }

        System.Collections.IEnumerator SendToShelf(GameObject target)
        {
            // A visual copy keeps the actual shelf collider and reading target stable.
            var copy=Instantiate(target);
            foreach(var collider in copy.GetComponentsInChildren<Collider>())collider.enabled=false;
            var start=view.transform.TransformPoint(new Vector3(.16f,-.12f,.83f));
            var facing=view.transform.rotation*Quaternion.Euler(-12,-22,9);
            var size=target.transform.localScale;
            var clip=Resources.Load<AudioClip>("WorldMerge/Audio/sfx_pageflip");
            if(clip)AudioSource.PlayClipAtPoint(clip,start,.36f);
            var originals=target.GetComponentsInChildren<Renderer>();
            foreach(var part in originals)part.forceRenderingOff=true;
            try
            {
                // Show the cover, approach from the aisle, then lower it behind the brass stops.
                var rest=target.transform.position;
                var approach=rest+Vector3.back*.24f+Vector3.up*.054f;
                for(float u=0;u<1 && target && target.activeSelf && !handlingBook;u+=Time.unscaledDeltaTime/1.55f)
                {
                    float flight=Ease(Mathf.InverseLerp(.22f,.8f,u));
                    float slide=Ease(Mathf.InverseLerp(.8f,.93f,u));
                    float lower=Ease(Mathf.InverseLerp(.93f,1,u));
                    var arc=Vector3.up*(Mathf.Sin(Mathf.PI*flight)*.46f);
                    copy.transform.position=Vector3.Lerp(start,approach,flight)+arc
                        +Vector3.forward*(.24f*slide)-Vector3.up*(.054f*lower);
                    copy.transform.rotation=Quaternion.Slerp(facing,target.transform.rotation,flight);
                    copy.transform.localScale=size*Mathf.Lerp(.08f,1,Ease(Mathf.InverseLerp(0,.16f,u)));
                    yield return null;
                }
            }
            finally
            {
                foreach(var part in originals)if(part)part.forceRenderingOff=false;
                if(copy)Destroy(copy);
            }
        }

        private void PlaceFiles(bool append)
        {
            var points = arrival ? ExpandArchive(append) : shelfSlots;
            if (!arrival) places = Enumerable.Range(0, books.Length).ToArray();
            addresses = new string[books.Length];
            hovered = -1;

            for (int i = 0; i < books.Length; i++)
            {
                int slot = places[i];
                var point = points[slot];
                addresses[i] = arrival ? ArchivePlacement.Address(slot) : (IsEnglish ? $"Slot {slot + 1:00}" : $"书位 {slot + 1:00}");
                if (arrival && daylight) PlaceBookStand(point.position, slot < ArchivePlacement.LobbySize);
                var item = arrival ? MakeFile(i, point.position) : Instantiate(bookPrefab, point.position, point.rotation);
                item.name = $"馆藏 {i+1:00}";
                bookObjects.Add(item);
                bookTargets.Add(item.GetComponent<Collider>(), i);
                TintFile(i);
            }
        }

        private GameObject MakeFile(int index, Vector3 position)
        {
            var book = books[index];
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var t = item.transform;
            t.position = position;
            float depth = Mathf.Lerp(.066f, .152f, Mathf.Log(1 + Encoding.UTF8.GetByteCount(book.text), 2) / 18f);
            t.localScale = new Vector3(.387f, .589f, depth);
            item.GetComponent<MeshRenderer>().sharedMaterial = filePaper;
            if (daylight) item.GetComponent<MeshFilter>().sharedMesh = BoundVolume();

            var detail = new GameObject("Document cover").transform;
            detail.SetParent(t, false);
            detail.localScale = new Vector3(1 / .387f, 1 / .589f, 1 / depth);
            detail.localPosition = Vector3.back * .5f;
            var color = book.markdown ? AmberTab : CyanTab;
            void Mark(float x, float y, float w, float h, Color tint)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.name = "Binding";
                bar.GetComponent<Collider>().enabled = false;
                bar.transform.SetParent(detail, false);
                bar.transform.localPosition = new Vector3(x, y, -.002f);
                bar.transform.localScale = new Vector3(w, h, .003f);
                var mesh = bar.GetComponent<MeshRenderer>();
                mesh.sharedMaterial = filePaper;
                var props = new MaterialPropertyBlock();
                props.SetColor("_BaseColor", tint);
                mesh.SetPropertyBlock(props);
            }
            if (daylight) Emboss(detail,index%4);
            else Mark(-.148f, .24f, .046f, .11f, color);
            if (!daylight) Mark(0, -.172f, .311f, .0035f, new Color32(139, 154, 158, 255));
            void Type(string name, string label, float y, float size, float height, Color ink)
            {
                var text = new GameObject(name, typeof(TextMeshPro)).GetComponent<TextMeshPro>();
                text.transform.SetParent(detail, false);
                text.rectTransform.sizeDelta = new Vector2(daylight ? .284f : .316f, height);
                text.transform.localPosition = new Vector3(0, y, -.005f);
                text.font = name == "File title" ? Medium() : font;
                text.color = daylight ? new Color32(255,244,209,255) : ink;
                text.fontSize = size;
                text.richText = false;
                text.parseCtrlCharacters = false;
                text.alignment = daylight ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.enableAutoSizing = true;
                text.fontSizeMax = size;
                text.fontSizeMin = size * .75f;
                text.text = label;
            }
            Type("File title", BookTitle(index), daylight?.145f:0, .448f, daylight?.113f:.21f, LabelInk);
            Type("Shelf label", (book.markdown ? "MD" : "TXT") + "   /   " + addresses[index], daylight?-.216f:-.186f, .243f, .086f, LabelInk);
            return item;
        }

        static Color32 BindingDye(int index) => (index % 4) switch
        {
            0 => new Color32(34,75,93,255), 1 => new Color32(118,49,38,255),
            2 => new Color32(46,87,70,255), _ => new Color32(41,54,97,255)
        };

        private void TintFile(int i)
        {
            if (i < 0 || i >= bookObjects.Count) return;
            var props = new MaterialPropertyBlock();
            bool marked = !cleanShot && i == highlightedBook;
            bool pointed = !cleanShot && i == hovered;
            if (arrival && daylight)
            {
                Color32 binding = BindingDye(i);
                if (pointed && !marked) binding = new Color32(27,116,123,255);
                props.SetColor("_BaseColor", binding);
                props.SetFloat("_Bound", 1);
                var face=bookObjects[i].transform.GetChild(0).Find("Binding "+(i%4));
                if(face){
                    var foil=face.GetComponent<MeshRenderer>();
                    var accent=new MaterialPropertyBlock();
                    foil.GetPropertyBlock(accent);
                    accent.SetFloat("_Chosen",marked ? (reducedMotion ? 3 : 2) : pointed ? 1 : 0);
                    foil.SetPropertyBlock(accent);
                }
                if (pointed && !marked) props.SetColor("_EmissionColor", new Color(.045f,.022f,.009f,1));
            }
            else if (arrival)
            {
                Color baseColor = pointed ? new Color32(159,231,235,255) : new Color32(250,249,245,255);
                props.SetColor("_BaseColor", marked ? new Color32(255,224,161,255) : baseColor);
                if (marked) props.SetColor("_EmissionColor", new Color(.16f,.085f,.02f,1));
            }
            else if (marked)
            {
                props.SetColor("_BaseColor", Gold);
                props.SetColor("_EmissionColor", Gold * .8f);
            }
            bookObjects[i].GetComponent<MeshRenderer>().SetPropertyBlock(props);
        }

        private void Hover(int index)
        {
            if (index == hovered) return;
            int previous = hovered;
            hovered = index;
            TintFile(previous);
            TintFile(index);
        }

        private string VisitHint()
        {
            if (spatial) return L("左摇杆移动    右扳机交互    左主键书单    右次键返回",
                "Left stick to move    Right trigger to use    Left primary for list    Right secondary to go back");
            if (Registering) return L("前往登记桌 · G 开关导览 · Esc 菜单", "Go to registration · G Guide on/off · Esc Menu");
            if (highlightedBook < 0 && Time.unscaledTime < summaryUntil)
                return (practice ? L("扩建演示    ·    ", "Demo  ·  ") : "") + CollectionSummary + L("     ·     WASD 移动    鼠标环视", "   ·   WASD move    Mouse look");
            if (!arrival && highlightedBook >= 0) return addresses[highlightedBook] + "    ·    " + BookTitle(highlightedBook);
            if (destination == Stop.Shelf)
                return L("左键取书     ·     B  书单     ·     X  结束定位     ·     G  向导     ·     H  净屏", "Click to read    B  List    X  End route    G  Guide    H  Hide HUD");
            return L("WASD  移动     左键交互     F  检索     B  书单     G  向导     H  净屏     Esc  菜单", "WASD  Move    Click  Use    F  Search    B  List    G  Guide    H  Hide HUD    Esc  Menu");
        }
    }
}
