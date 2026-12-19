using static ArcaneArchive.Core.RiftText;
using ArcaneArchive.Visuals;
using ArcaneArchive.Interaction;
using UnityEngine;
using ArcaneArchive.UI;
using UnityEngine.AI;

namespace ArcaneArchive.Soulbinder
{
    public sealed partial class SoulbinderLevel
    {
        [SerializeField] private Material consoleGuideLight;
        private ArchiveShelfGuide consoleGuide;
        private LineRenderer consoleBeacon;
        private NavMeshPath consolePath;
        private Vector3[] consoleRoute = System.Array.Empty<Vector3>();
        private float refreshConsoleRouteAt;
        private const float ConsoleUseRange = 3.5f;

        private bool ShowConsoleGuide => Started && Model.Phase == EncounterPhase.Won &&
            !Paused && !ConsoleOpen && !Completed && console;

        private bool IsNearConsole => console &&
            (player.transform.position - console.position).sqrMagnitude < ConsoleUseRange * ConsoleUseRange;

        private void PresentConsoleGuide()
        {
            if (!ShowConsoleGuide || !consoleGuideLight)
            {
                HideConsoleGuide();
                return;
            }

            if (!consoleBeacon)
            {
                var marker = new GameObject("SoulbinderConsoleBeacon");
                marker.transform.SetParent(console, false);
                consoleBeacon = marker.AddComponent<LineRenderer>();
                consoleBeacon.sharedMaterial = consoleGuideLight;
                consoleBeacon.useWorldSpace = false;
                consoleBeacon.loop = true;
                consoleBeacon.startWidth = consoleBeacon.endWidth = .045f;
                consoleBeacon.positionCount = 48;
                for (int i = 0; i < consoleBeacon.positionCount; i++)
                {
                    float angle = i * 2 * Mathf.PI / consoleBeacon.positionCount;
                    consoleBeacon.SetPosition(i, new Vector3(Mathf.Sin(angle) * .82f, .36f, Mathf.Cos(angle) * .82f));
                }
            }
            consoleBeacon.enabled = true;

            if (Time.unscaledTime >= refreshConsoleRouteAt)
            {
                refreshConsoleRouteAt = Time.unscaledTime + .2f;
                consolePath ??= new NavMeshPath();
                consoleRoute = NavMesh.SamplePosition(player.transform.position, out var start, 1.4f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(console.position - Vector3.forward * 2.35f, out var finish, 1.5f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(start.position, finish.position, NavMesh.AllAreas, consolePath) &&
                    consolePath.status == NavMeshPathStatus.PathComplete
                        ? consolePath.corners : System.Array.Empty<Vector3>();
            }

            if (consoleRoute.Length < 2 || IsNearConsole)
            {
                if (consoleGuide) consoleGuide.gameObject.SetActive(false);
                return;
            }
            if (!consoleGuide)
            {
                var guide = new GameObject("SoulbinderConsoleGuide");
                guide.transform.SetParent(console, false);
                consoleGuide = guide.AddComponent<ArchiveShelfGuide>();
                consoleGuide.Initialize();
            }
            consoleGuide.gameObject.SetActive(true);
            consoleGuide.Present(consoleRoute);
        }

        private void HideConsoleGuide()
        {
            if (consoleBeacon) consoleBeacon.enabled = false;
            if (consoleGuide) consoleGuide.gameObject.SetActive(false);
            refreshConsoleRouteAt = 0;
        }

        private void DrawConsoleGuide(float scaleX, float scaleY)
        {
            if (!ShowConsoleGuide) return;
            var projected = view.WorldToViewportPoint(console.position + Vector3.up * 1.5f);
            bool onScreen = projected.z > 0 && projected.x > .13f && projected.x < .87f &&
                projected.y > .10f && projected.y < .90f &&
                InteractionSight.IsClear(player.transform, view.transform.position, console.position + Vector3.up * 1.5f);

            float x = onScreen ? projected.x * Screen.width / scaleX : 720;
            float y = onScreen ? (1 - projected.y) * Screen.height / scaleY : 112;
            string name = T("北侧控制台");
            if (!onScreen)
            {
                var next = consoleRoute.Length > 1 ? consoleRoute[1] : console.position;
                var forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
                var towards = Vector3.ProjectOnPlane(next - player.transform.position, Vector3.up);
                float angle = Vector3.SignedAngle(forward, towards, Vector3.up);
                x = angle > 24 ? 1300 : angle < -24 ? 140 : 720;
                y = x == 720 ? 112 : 450;
                name = (angle > 24 ? "→ " : angle < -24 ? "← " : "↑ ") + name;
            }

            Panel(new Rect(x - 118, y - 20, 236, 40), BookPanelSize.Small);
            GUI.Label(new Rect(x - 108, y - 13, 216, 30),
                name + "  ·  " + Mathf.CeilToInt(Vector3.Distance(player.transform.position, console.position)) + " m", small);
            if (IsNearConsole)
            {
                Panel(new Rect(510, 656, 420, 42), BookPanelSize.Small);
                GUI.Label(new Rect(526, 665, 390, 29),
                    T("按 ") + player.Bindings.Display("Interact") + T(" 处理缚魂装置"), label);
            }
        }
    }
}
