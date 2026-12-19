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

        private bool trackedSeat;
        private bool ReleaseTrackedSeat()
        {
            if(!trackedSeat && !ArcaneArchive.Core.TrackedView.Active)return false;
            trackedSeat=false;
            ArcaneArchive.Core.TrackedView.Seat(null);
            player.SetPoseOverride(false);
            seatMoving=seated=false;
            CloseCard();
            return true;
        }

        // Transfer weight before lowering the eyes. Keep the horizon level throughout.
        private IEnumerator SeatTransition(Vector3 from,Quaternion facing,Vector3 to,Quaternion end,bool down)
        {
            if(ArcaneArchive.Core.TrackedView.Active)
            {
                trackedSeat=down;
                ArcaneArchive.Core.TrackedView.Seat(down ? new Pose(to,end) : null);
                yield break;
            }
            float duration=down ? .91f : .69f;
            Vector3 forward=Vector3.ProjectOnPlane((down?end:facing)*Vector3.forward,Vector3.up).normalized;
            bool still=mode==Mode.Visitor ? reducedMotion : ArcaneArchive.Core.WorldMergeSettings.ReducedMotion;
            for(float t=0;!still && t<1;t+=Time.unscaledDeltaTime/duration)
            {
                float u=down?t:1-t;
                float slide=Ease(Mathf.InverseLerp(.02f,.89f,u));
                float sink=Ease(Mathf.InverseLerp(.27f,.91f,u));
                float turn=Ease(Mathf.InverseLerp(0,.82f,u));
                float lean=Mathf.Sin(Mathf.PI*Ease(Mathf.InverseLerp(.12f,.86f,u)));
                float settle=Mathf.Sin(Mathf.PI*Ease(Mathf.InverseLerp(.78f,1,u)));
                var eye=Vector3.Lerp(from,to,down?slide:1-slide)+forward*(.084f*lean);
                eye.y=Mathf.Lerp(from.y,to.y,down?sink:1-sink)-.021f*settle;
                var rotation=Quaternion.Slerp(facing,end,down?turn:1-turn)*Quaternion.Euler(6*lean,0,0);
                view.transform.SetPositionAndRotation(eye,rotation);
                yield return null;
            }
            view.transform.SetPositionAndRotation(to,end);
        }

        private IEnumerator RiseFromSeat(Vector3 from,Quaternion facing)
        {
            // TryReturnToSpawn has already validated the actual standing location.
            var to=view.transform.position;
            var end=view.transform.rotation;
            seatMoving=true;
            FreezeSelection();
            player.SetPoseOverride(true);
            if(!ArcaneArchive.Core.TrackedView.Active)view.transform.SetPositionAndRotation(from,facing);
            yield return SeatTransition(from,facing,to,end,false);
            player.SetPoseOverride(false);
            seatMoving=seated=false;
            CloseCard();
        }

        private IEnumerator SitDown(bool openDesktop)
        {
            seatMoving = true;
            FreezeSelection();
            player.SetPoseOverride(true);
            Vector3 from = view.transform.position;
            Quaternion facing = view.transform.rotation;
            Quaternion to = Quaternion.LookRotation(computerScreen.bounds.center - chairEye.position);
            yield return SeatTransition(from,facing,chairEye.position,to,true);
            seated = true;
            seatMoving = false;
            modal = false;
            if (openDesktop) ShowComputer();
        }

        private void StandUp()
        {
            if(ReleaseTrackedSeat())return;
            var from=view.transform.position;
            var facing=view.transform.rotation;
            Vector3 direction = computerScreen.bounds.center - chairStand.position;
            direction.y = 0;
            player.SetPoseOverride(false);
            if (!player.TryReturnToSpawn(chairStand.position, Quaternion.LookRotation(direction)))
            {
                player.SetPoseOverride(true);
                SetPrompt(L("旁边没有足够空间起身。", "No room to stand here."));
                return;
            }
            StartCoroutine(RiseFromSeat(from,facing));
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

