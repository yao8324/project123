using static ArcaneArchive.Core.RiftText;
using System;
using System.Collections.Generic;
using ArcaneArchive.Interaction;
using ArcaneArchive.Knowledge;
using ArcaneArchive.Player;
using ArcaneArchive.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace ArcaneArchive.UI
{
    public sealed partial class RecoveryMenu
    {
        private sealed class WorldName
        {
            public RectTransform rect;
            public TMP_Text label;
        }

        private Camera guidanceCamera;
        private WorldName shelfName, circleName, storyName;
        private LineRenderer circleHighlight;
        private DemoBookTarget[] namedBooks;
        private readonly Dictionary<DemoBookTarget, WorldName> bookNames = new();
        private readonly HashSet<DemoBookRecord> shownBookRecords = new();
        private ArchiveShelfGuide shelfGuide;
        private NavMeshPath shelfPath;
        private Vector3[] shelfRoute = Array.Empty<Vector3>();
        private float refreshRouteAt;
        private GameObject carriedBookVisual;
        private SwordShieldView archiveCarryView;
        private float bookManifestedAt;

        private TMP_Text objectiveTag;
        private void TrackObjective(Vector3 point, string title)
        {
            if (!guidanceCamera) guidanceCamera = player.GetComponentInChildren<Camera>(true);
            if (!guidanceCamera) return;
            var p = guidanceCamera.WorldToViewportPoint(point);
            // A nearby marker already has a prompt. Keep its name off the beacon and held book.
            if (p.z > 0 && p.x > .12f && p.x < .88f && p.y > .05f && p.y < .96f &&
                (point - guidanceCamera.transform.position).sqrMagnitude < 4f) return;
            if (!objectiveTag)
            {
                var plate = Panel(canvasObject.transform, "Objective direction", Vector2.zero,
                    new Vector2(180,36), new Color(.045f,.064f,.078f,.94f));
                plate.GetComponent<Image>().raycastTarget = false;
                objectiveTag = Label(plate.transform, "", Vector2.zero, new Vector2(174,34), 18, brass);
                objectiveTag.raycastTarget = false;
            }
            bool visible = p.z > 0 && p.x > .09f && p.x < .91f && p.y > .1f && p.y < .9f;
            bool right = (p.x >= .5f) == (p.z > 0);
            var rect = (RectTransform)objectiveTag.transform.parent;
            rect.anchorMin = rect.anchorMax = visible ? new Vector2(p.x,p.y) :
                new Vector2(right ? .91f : .09f,.48f);
            rect.anchoredPosition = Vector2.zero;
            objectiveTag.text = visible ? title : right ? title+"  →" : "←  "+title;
            rect.gameObject.SetActive(true);
        }

        private void UpdateWorldGuidance()
        {
            if (objectiveTag) objectiveTag.transform.parent.gameObject.SetActive(false);
            if (canvasObject && !IsOpen && !WorldMergePurifier.BlocksGameMenu && Campaign && Campaign.FieldActive && !(Encounter && Encounter.IsActive))
                TrackObjective(Campaign.FieldTarget + Vector3.up*1.32f, Campaign.StationName);
            if (!canvasObject || IsOpen || WorldMergePurifier.BlocksGameMenu || (Campaign && Campaign.MainLineRun && !Campaign.FilingArchive) || (Encounter && Encounter.IsActive))
            {
                foreach (var entry in bookNames.Values) SetVisible(entry, false);
                SetVisible(shelfName, false);
                SetVisible(circleName, false);
                SetVisible(storyName, false);
                HideShelfRoute();
                if (archiveShelf) archiveShelf.SetHighlightVisible(false);
                if (circleHighlight) circleHighlight.enabled = false;
                if (carriedBookVisual) carriedBookVisual.SetActive(false);
                return;
            }

            if (!guidanceCamera) guidanceCamera = player.GetComponentInChildren<Camera>(true);
            if (!guidanceCamera) return;
            if (!StoryArchive) UpdateBookNames();
            if (!archiveShelf) return;

            bool carrying = archiveShelf.IsPending;
            archiveShelf.SetHighlightVisible(carrying);
            UpdateCarriedBook(carrying);
            bool seeking = SeekingMemoryCircle;
            bool storyTarget = HasStoryTarget;
            SetCircleHighlight(seeking);
            Vector3 goal = storyTarget ? StoryApproach : seeking ? MemoryCircleCenter : archiveShelf.ApproachPoint;
            if (carrying || seeking || storyTarget)
            {
                if (Time.unscaledTime >= refreshRouteAt)
                {
                    shelfPath ??= new NavMeshPath();
                    shelfRoute = archiveShelf.GetRoute(player.transform.position, goal, shelfPath);
                    refreshRouteAt = Time.unscaledTime + .20f;
                }
                PresentShelfRoute();
            }
            else
            {
                HideShelfRoute();
            }

            if (StoryArchive)
            {
                SetVisible(shelfName,false);
                SetVisible(circleName,false);
                SetVisible(storyName,false);
                if (carrying) TrackObjective(archiveShelf.NamePoint, ArcaneArchive.Core.LibraryLanguage.L("发光书架","Glowing shelf"));
                else if (seeking && !AtMemoryCircle) TrackObjective(MemoryCircleCenter + Vector3.up,ArcaneArchive.Core.LibraryLanguage.L("领取记录","Field record"));
                return;
            }
            PlaceWorldName(ref shelfName, "SealShelfName", ForbiddenBookSealStand.DisplayName,
                archiveShelf.NamePoint, archiveShelf.FocusPoint, archiveShelf.transform, 4.2f);
            if (memoryCircle && seeking && !AtMemoryCircle)
                PlaceWorldName(ref circleName, "MemoryCircleName", MemoryCircleName,
                    MemoryCircleCenter + Vector3.up * 1.15f, MemoryCircleCenter + Vector3.up * .08f, memoryCircle.transform, 4.5f);
            else SetVisible(circleName, false);
            if (storyTarget)
                PlaceWorldName(ref storyName, "ArchiveStoryName", T(StoryTarget.title),
                    StoryTarget.position + Vector3.up * 1.21f, StoryTarget.position + Vector3.up * .40f, StoryTargetObject, 4.5f);
            else SetVisible(storyName, false);
        }

        private void UpdateBookNames()
        {
            namedBooks ??= FindObjectsByType<DemoBookTarget>(FindObjectsSortMode.None);
            shownBookRecords.Clear();
            foreach (var book in namedBooks)
            {
                if (!book) continue;
                bookNames.TryGetValue(book, out var name);
                var record = book.Record;
                var target = book.GetComponentInChildren<Collider>();
                if (!book.isActiveAndEnabled || !record || !target || shownBookRecords.Contains(record))
                {
                    SetVisible(name, false);
                    continue;
                }

                var bounds = target.bounds;
                Vector3 above = new Vector3(bounds.center.x, bounds.max.y + .18f, bounds.center.z);
                if (PlaceWorldName(ref name, "BookWorldName", T(record.title), above, bounds.center, book.transform, 3.8f))
                    shownBookRecords.Add(record);
                if (name != null) bookNames[book] = name;
            }
        }

        private bool PlaceWorldName(ref WorldName name, string objectName, string text,
            Vector3 point, Vector3 sightPoint, Transform owner, float distance)
        {
            var cameraPosition = guidanceCamera.transform.position;
            var viewport = guidanceCamera.WorldToViewportPoint(point);
            bool visible = viewport.z > 0 && viewport.x > .13f && viewport.x < .87f &&
                viewport.y > .08f && viewport.y < .91f && (sightPoint - cameraPosition).sqrMagnitude < distance * distance;
            if (visible) visible = InteractionSight.IsClear(player.transform, cameraPosition, sightPoint, owner);
            if (!visible)
            {
                SetVisible(name, false);
                return false;
            }

            name ??= CreateWorldName(objectName, new Vector2(196, 38));
            var rootRect = (RectTransform)canvasObject.transform;
            var safeViewport = new Vector2(viewport.x, Mathf.Min(viewport.y, .84f));
            name.rect.anchoredPosition = Vector2.Scale(safeViewport - new Vector2(.5f, .5f), rootRect.rect.size);
            SetText(name, text);
            SetVisible(name, true);
            return true;
        }

        private WorldName CreateWorldName(string name, Vector2 size)
        {
            var card = BookPanel(canvasObject.transform, name, Vector2.zero, BookPanelSize.Small, size);
            card.GetComponent<Image>().raycastTarget = false;
            var label = Label(card.transform, "", Vector2.zero, size - new Vector2(14, 4), 18, paper);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return new WorldName { rect = (RectTransform)card.transform, label = label };
        }

        private static void SetText(WorldName name, string text)
        {
            if (name.label.text != text) name.label.text = text;
        }

        private static void SetVisible(WorldName name, bool visible)
        {
            if (name != null && name.rect && name.rect.gameObject.activeSelf != visible)
                name.rect.gameObject.SetActive(visible);
        }

        private void PresentShelfRoute()
        {
            if (shelfRoute.Length < 2)
            {
                if (shelfGuide) shelfGuide.gameObject.SetActive(false);
                return;
            }
            if (!shelfGuide)
            {
                var guide = new GameObject("ArchiveShelfGuide");
                guide.transform.SetParent(archiveShelf.transform, false);
                shelfGuide = guide.AddComponent<ArchiveShelfGuide>();
                shelfGuide.Initialize();
            }

            shelfGuide.gameObject.SetActive(true);
            shelfGuide.Present(shelfRoute);
        }

        private void HideShelfRoute()
        {
            if (shelfGuide) shelfGuide.gameObject.SetActive(false);
            refreshRouteAt = 0;
        }

        private void SetCircleHighlight(bool visible)
        {
            if (visible && !circleHighlight && archiveShelf.HighlightMaterial)
            {
                var circle = new GameObject("MemoryCircleHighlight");
                circle.transform.SetParent(memoryCircle.transform, false);
                circleHighlight = circle.AddComponent<LineRenderer>();
                circleHighlight.sharedMaterial = archiveShelf.HighlightMaterial;
                circleHighlight.loop = true;
                circleHighlight.startWidth = circleHighlight.endWidth = .036f;
                circleHighlight.positionCount = 64;
                for (int i = 0; i < circleHighlight.positionCount; i++)
                {
                    float angle = i * 2 * Mathf.PI / circleHighlight.positionCount;
                    circleHighlight.SetPosition(i, MemoryCircleCenter +
                        new Vector3(Mathf.Cos(angle) * MemoryCircleRadius, .035f, Mathf.Sin(angle) * MemoryCircleRadius));
                }
            }
            if (circleHighlight) circleHighlight.enabled = visible;
        }

        private void UpdateCarriedBook(bool carrying)
        {
            if (!carrying) return;
            var eye = guidanceCamera.transform;
            if (!carriedBookVisual && carriedBookPrefab)
            {
                archiveCarryView = player.GetComponentInChildren<SwordShieldView>(true);
                carriedBookVisual = Instantiate(carriedBookPrefab, eye);
                carriedBookVisual.name = "CarriedForbiddenBook";
                foreach (var collider in carriedBookVisual.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
                if (archiveCarryView && archiveCarryView.presentationCamera)
                {
                    int layer = archiveCarryView.gameObject.layer;
                    foreach (var piece in carriedBookVisual.GetComponentsInChildren<Transform>(true))
                        piece.gameObject.layer = layer;
                }
            }
            if (!carriedBookVisual) return;
            carriedBookVisual.SetActive(true);
            float growth = Mathf.SmoothStep(.05f, 1f, (Time.unscaledTime - bookManifestedAt) / .48f);
            carriedBookVisual.transform.localScale = Vector3.one * (.43f * growth);
            Vector3 palm = archiveCarryView && archiveCarryView.shieldPivot ?
                archiveCarryView.shieldPivot.position : eye.TransformPoint(new Vector3(.28f, -.28f, .51f));
            var frame = ArcaneArchive.Core.TrackedView.TryHand(false, out var hand) ? hand.rotation : eye.rotation;
            carriedBookVisual.transform.SetPositionAndRotation(
                palm + frame * new Vector3(-.035f, .095f + .028f * (1 - growth), .10f),
                frame * Quaternion.Euler(-42f, -18f, 12f));
        }

        private void ClearCarriedBookPresentation()
        {
            if (carriedBookVisual) carriedBookVisual.SetActive(false);
        }
    }
}
