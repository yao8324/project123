using static ArcaneArchive.Core.LibraryLanguage;
using System.Collections;
using UnityEngine;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        [SerializeField] private Collider chair;
        [SerializeField] private Transform chairEye;
        [SerializeField] private Transform chairStand;
        private bool seated;
        private bool seatMoving;

        private IEnumerator SitDown(bool openDesktop)
        {
            seatMoving = true;
            FreezeSelection();
            player.SetPoseOverride(true);
            Vector3 from = view.transform.position;
            Quaternion facing = view.transform.rotation;
            Quaternion to = Quaternion.LookRotation(computerScreen.bounds.center - chairEye.position);
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .46f)
            {
                float blend = Ease(t);
                view.transform.SetPositionAndRotation(Vector3.Lerp(from, chairEye.position, blend), Quaternion.Slerp(facing, to, blend));
                yield return null;
            }
            view.transform.SetPositionAndRotation(chairEye.position, to);
            seated = true;
            seatMoving = false;
            modal = false;
            if (openDesktop) ShowComputer();
        }

        private void StandUp()
        {
            Vector3 direction = computerScreen.bounds.center - chairStand.position;
            direction.y = 0;
            player.SetPoseOverride(false);
            if (!player.TryReturnToSpawn(chairStand.position, Quaternion.LookRotation(direction)))
            {
                player.SetPoseOverride(true);
                SetPrompt(L("旁边没有足够空间起身。", "No room to stand here."));
                return;
            }
            seated = false;
            CloseCard();
        }

        private void UpdateBedroom(bool interact, string key, Collider target)
        {
            if (seated)
            {
                string menuKey = player.Bindings.Display("Menu");
                SetPrompt(IsEnglish ? $"Seated   ·   [{key}] Use PC   ·   [{menuKey}] Get up" : $"已就坐   ·   [{key}] 操作电脑   ·   [{menuKey}] 起身");
                if (interact) ShowComputer();
                return;
            }

            if (target && target == chair && Vector3.Distance(player.transform.position, chairStand.position) < 1.7f)
            {
                SetPrompt((IsEnglish ? $"Chair   ·   [{key}] Sit" : $"椅子   ·   [{key}] 坐下"));
                if (interact) StartCoroutine(SitDown(false));
                return;
            }
            bool atDesk = target && target.gameObject == computerScreen.gameObject &&
                Vector3.Distance(player.transform.position, chairStand.position) < 2.35f;
            SetPrompt(atDesk ? (IsEnglish ? $"Computer   ·   [{key}] Sit and use" : $"电脑   ·   [{key}] 就坐并操作") : L("走近书桌，对准椅子或电脑", "Approach the desk and aim at the chair or computer."));
            if (atDesk && interact) StartCoroutine(SitDown(true));
        }
    }
}

