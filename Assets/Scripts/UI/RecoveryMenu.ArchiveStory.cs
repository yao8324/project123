using static ArcaneArchive.Core.RiftText;
using System;
using ArcaneArchive.Interaction;
using ArcaneArchive.Visuals;
using UnityEngine;

namespace ArcaneArchive.UI
{
    public sealed partial class RecoveryMenu
    {
        [Serializable]
        private struct ArchiveStoryPoint
        {
            public string title;
            public string action;
            public Vector3 position;
            public float yaw;
        }

        [SerializeField] private ArchiveStoryPoint[] archiveStoryPoints;

        private int archiveStoryIndex = -1;
        private ArchiveStoryProp[] archiveStoryProps;
        private bool archiveRelicsPrepared;

        private bool HasStoryTarget => archiveStoryIndex >= 0 && archiveStoryProps != null &&
            archiveStoryProps[archiveStoryIndex];
        private ArchiveStoryPoint StoryTarget => archiveStoryPoints[archiveStoryIndex];
        private Transform StoryTargetObject => archiveStoryProps[archiveStoryIndex].transform;
        private Vector3 StoryApproach => StoryTarget.position + Vector3.right * .72f;

        internal bool BeginElainePrologue()
        {
            if (!archiveShelf || archiveStoryPoints == null || archiveStoryPoints.Length != 4) return false;
            if (!EnterArchiveFloor(archiveStoryPoints[0].position)) return false;
            archiveExploration = true;
            archiveShelf.EnableNavigation();
            PrepareStoryProps(0, 1);
            Resume();
            return true;
        }

        private bool EnterArchiveFloor(Vector3 firstGoal)
        {
            Vector3 arrival = archiveShelf.IndoorArrival;
            Vector3 direction = Vector3.ProjectOnPlane(firstGoal - arrival, Vector3.up);
            return player.TryReturnToSpawn(arrival, Quaternion.LookRotation(direction));
        }

        private void PrepareStoryProps(int start, int count)
        {
            archiveStoryProps = new ArchiveStoryProp[archiveStoryPoints.Length];
            for (int i = start; i < start + count; i++)
            {
                var point = archiveStoryPoints[i];
                var obj = new GameObject(point.title);
                obj.transform.SetParent(archiveShelf.transform.parent, false);
                obj.transform.SetPositionAndRotation(point.position, Quaternion.Euler(0, point.yaw, 0));
                var prop = obj.AddComponent<ArchiveStoryProp>();
                prop.Initialize(i, carriedBookPrefab, archiveShelf.HighlightMaterial);
                archiveStoryProps[i] = prop;
            }
            SetStoryTarget(start);
        }

        private void SetStoryTarget(int index)
        {
            archiveStoryIndex = index;
            if (HasStoryTarget) archiveStoryProps[index].SetTarget(true);
            refreshRouteAt = 0;
        }

        private void ClearArchiveStoryProps()
        {
            if (archiveStoryProps != null)
                foreach (var prop in archiveStoryProps)
                {
                    if (!prop) continue;
                    prop.gameObject.SetActive(false);
                    Destroy(prop.gameObject);
                }
            archiveStoryProps = null;
            archiveStoryIndex = -1;
            archiveRelicsPrepared = false;
        }

        internal bool TryUseArchiveStoryProp(Camera view, bool pressed)
        {
            if (!HasStoryTarget) return false;
            Vector3 offset = player.transform.position - StoryTarget.position;
            if (Mathf.Abs(offset.y) > 1.2f || new Vector2(offset.x, offset.z).sqrMagnitude > 1.9f * 1.9f ||
                !InteractionSight.IsClear(player.transform, view.transform.position, StoryTarget.position + Vector3.up * .65f))
                return false;

            ShowPrompt("[" + player.Bindings.Display("Interact") + "] " + T(StoryTarget.action));
            if (!pressed) return true;

            archiveStoryProps[archiveStoryIndex].Complete();
            if (archiveStoryIndex == 0)
                Campaign.FinishElainePrologue();
            else if (archiveStoryIndex + 1 < archiveStoryProps.Length)
                SetStoryTarget(archiveStoryIndex + 1);
            else
            {
                SetStoryTarget(-1);
                archiveStatus = T("遗物已整理。旧日的工作记忆在掌纹里浮现，把它送进魔法阵。");
            }
            return true;
        }
    }
}
