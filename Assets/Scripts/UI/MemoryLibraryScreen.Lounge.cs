using static ArcaneArchive.Core.LibraryLanguage;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArcaneArchive.UI
{
    public sealed partial class MemoryLibraryScreen
    {
        private Vector3 standPoint;
        private Quaternion benchFacing;
        private float seatYaw, seatPitch;

        private IEnumerator SitInLounge()
        {
            seatMoving = true;
            FreezeSelection();
            standPoint = player.transform.position;
            player.SetPoseOverride(true);
            var eye = lounge.bounds.center + Vector3.up * (lounge.bounds.size.y * .47f);
            var from = view.transform.position;
            var turn = view.transform.rotation;
            benchFacing = Quaternion.LookRotation(Vector3.ProjectOnPlane(terminal.bounds.center - eye, Vector3.up));
            seatYaw = seatPitch = 0;
            for (float t = 0; !reducedMotion && t < 1; t += Time.unscaledDeltaTime/.48f)
            {
                view.transform.SetPositionAndRotation(Vector3.Lerp(from,eye,Ease(t)),Quaternion.Slerp(turn,benchFacing,Ease(t)));
                yield return null;
            }
            view.transform.SetPositionAndRotation(eye,benchFacing);
            seated = true;
            modal = seatMoving = false;
            if (destination == Stop.Lounge) destination = Stop.None;
            reticle.SetActive(false);
            if (directBridge) yield return TakeBook(lastRead);
        }

        private void LoungeInput(bool interact)
        {
            var delta = Mouse.current?.delta.ReadValue() ?? Vector2.zero;
            seatYaw = Mathf.Clamp(seatYaw+delta.x*.092f,-102,102);
            seatPitch = Mathf.Clamp(seatPitch-delta.y*.092f,-55,62);
            view.transform.rotation = benchFacing * Quaternion.Euler(seatPitch,seatYaw,0);
            if (farewellDone)
                SetPrompt(Time.unscaledTime < farewellRestUntil ? "" : L("左键续读    ·    Esc 起身", "Click to read    ·    Esc to stand"));
            else SetPrompt(lastRead < 0 ? L("阅读角     ·     B  书单      鼠标环视      Esc  起身", "Lounge   ·   B  List     Mouse  Look     Esc  Get up")
                : (IsEnglish ? $"Click to read {BookTitle(lastRead)}     B  List     Esc  Get up" : $"左键续读《{BookTitle(lastRead)}》     B  书单      Esc  起身"));
            if (interact && lastRead>=0) StartCoroutine(TakeBook(lastRead));
            else if (interact) ShowSelection(true);
        }

        private void LeaveLounge()
        {
            var facing = Quaternion.Euler(0,view.transform.eulerAngles.y,0);
            var eye = view.transform.position;
            var rotation = view.transform.rotation;
            player.SetPoseOverride(false);
            Vector3 alternative = lounge.bounds.center - Vector3.right*1.4f;
            alternative.y = standPoint.y;
            if (!player.TryReturnToSpawn(standPoint,facing) && !player.TryReturnToSpawn(alternative,facing)
                && !player.TryReturnToSpawn(arrival.position,Quaternion.identity))
            {
                player.SetPoseOverride(true);
                view.transform.SetPositionAndRotation(eye,rotation);
                SetPrompt(L("起身空间不足，请重试", "No room to stand. Try again."));
                return;
            }
            seated = false;
            CloseCard();
        }
    }
}
