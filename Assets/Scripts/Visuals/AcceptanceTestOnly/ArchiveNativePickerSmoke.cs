#if ARCHIVE_NATIVE_QA && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneArchive.Interaction;
using ArcaneArchive.Knowledge;
using ArcaneArchive.Player;
using ArcaneArchive.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneArchive.Visuals
{
    internal sealed class ArchiveNativePickerSmoke : MonoBehaviour
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private string report;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (System.Environment.GetCommandLineArgs().Contains("--archive-native-smoke"))
                new GameObject("Archive native picker smoke test").AddComponent<ArchiveNativePickerSmoke>();
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "NativePickerQA"));
            string storage = Path.Combine(output, System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(storage);
            report = Path.Combine(output, "result.txt");
            File.WriteAllText(report, "");
            string file = Path.Combine(storage, "Unity记忆验收.md");
            const string content = "# Windows 记忆验收\n这份本地文本用于测试取消、选择、成书和封藏。";
            File.WriteAllText(file, content);
            string save = Path.Combine(storage, "Archive");
            var archive = new ForbiddenBookArchive(save);
            yield return null;
            yield return new WaitForSecondsRealtime(.4f);

            var menu = FindFirstObjectByType<RecoveryMenu>();
            var player = FindFirstObjectByType<FirstPersonController>();
            typeof(RecoveryMenu).GetField("forbiddenArchive", PrivateInstance).SetValue(menu, archive);
            var circle = (Renderer)typeof(RecoveryMenu).GetField("memoryCircle", PrivateInstance).GetValue(menu);
            var shelf = (ForbiddenBookSealStand)typeof(RecoveryMenu).GetField("archiveShelf", PrivateInstance).GetValue(menu);
            if (!Check(Button("记忆上传阵"), "Windows book page exposes the memory circle")) yield break;
            Button("记忆上传阵").onClick.Invoke();
            if (!Check(player.TryReturnToSpawn(circle.bounds.center + Vector3.up * .08f, Quaternion.identity),
                "QA arrives inside the existing memory circle")) yield break;
            if (!Check(menu.TryUseMemoryCircle(true) && Button("选择本地文件"), "The ritual opens the real upload page")) yield break;

            File.AppendAllText(report, "WAIT_CANCEL\n");
            Button("选择本地文件").onClick.Invoke();
            if (!Check(menu.CurrentPage == RecoveryMenu.Page.Upload && archive.Search("").Count == 0 &&
                FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text.Contains("已取消选择")),
                "Cancelling the native file dialog leaves the ritual open with no imported data")) yield break;
            yield return new WaitForSecondsRealtime(.55f);

            File.AppendAllText(report, "WAIT_FILE " + file + "\n");
            Button("选择本地文件").onClick.Invoke();
            var results = archive.Search("记忆验收");
            if (!Check(results.Count == 1 && results[0].Text == content && menu.CurrentPage == RecoveryMenu.Page.Explore,
                "Selecting the Unicode Markdown path imports its exact text and resumes exploration")) yield break;
            yield return null;
            yield return null;
            if (!Check(GameObject.Find("CarriedForbiddenBook"), "The imported local file produces a held book")) yield break;

            Vector3 aim = Vector3.ProjectOnPlane(shelf.FocusPoint - shelf.ApproachPoint, Vector3.up);
            if (!Check(player.TryReturnToSpawn(shelf.ApproachPoint + Vector3.up * .08f, Quaternion.LookRotation(aim)),
                "QA arrives at the actual shelf")) yield break;
            yield return null;
            shelf.Interact(null);
            if (!Check(archive.Search("记忆验收").Single().IsSealed &&
                Directory.GetFiles(save, "*.sealed").Length == 1, "The locally imported book is sealed and searchable")) yield break;
            if (!Check(Button("阅读这本书"), "Sealed book is available to open")) yield break;
            Button("阅读这本书").onClick.Invoke();
            if (!Check(menu.CurrentPage == RecoveryMenu.Page.Reading &&
                FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text.Contains("本地文本用于测试")),
                "The reading page displays the imported text")) yield break;
            File.AppendAllText(report, "PASS native cancel, select, carry, seal, search and read\n");
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        private bool Check(bool ok, string message)
        {
            File.AppendAllText(report, (ok ? "PASS " : "FAIL ") + message + "\n");
            if (!ok) Application.Quit(1);
            return ok;
        }

        private static Button Button(string title) => FindObjectsByType<Button>(FindObjectsSortMode.None)
            .FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>() && b.GetComponentInChildren<TMP_Text>().text == title);
    }
}
#endif
