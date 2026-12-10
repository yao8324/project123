using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace ArcaneArchive.Knowledge
{
    internal static class ForbiddenBookFilePicker
    {
        private static readonly string[] TextFilters = { "文本与 Markdown", "txt,md" };

        public static string SelectText()
        {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.OpenFilePanelWithFilters("选择禁书文本", "", TextFilters);
#elif UNITY_STANDALONE_WIN
            var selection = OpenWindowsDialog("选择禁书文本", false);
            return selection.Length == 0 ? string.Empty : selection[0];
#else
            throw new PlatformNotSupportedException("当前平台可使用示例禁书。");
#endif
        }

        public static string[] SelectVisitorFiles()
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            return OpenWindowsDialog("选择要加入馆藏的 TXT / Markdown 文件", true);
#elif UNITY_EDITOR
            var path = UnityEditor.EditorUtility.OpenFilePanelWithFilters("选择馆藏文本", "", TextFilters);
            return string.IsNullOrEmpty(path) ? Array.Empty<string>() : new[] { path };
#else
            throw new PlatformNotSupportedException("本地文件选择支持 Windows。请使用示例馆藏。");
#endif
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        private const int Explorer = 0x00080000;
        private const int FileMustExist = 0x00001000;
        private const int PathMustExist = 0x00000800;
        private const int NoChangeDirectory = 0x00000008;
        private const int AllowMultiSelect = 0x00000200;

        private static string[] OpenWindowsDialog(string title, bool multiple)
        {
            const int capacity = 32768;
            var buffer = Marshal.AllocHGlobal(capacity * sizeof(char));
            try
            {
                Marshal.Copy(new char[capacity], 0, buffer, capacity);
                var dialog = new OpenFileName
                {
                    Size = Marshal.SizeOf<OpenFileName>(),
                    Owner = GetActiveWindow(),
                    Filter = "文本与 Markdown\0*.txt;*.md\0\0",
                    FilterIndex = 1,
                    File = buffer,
                    FileCapacity = capacity,
                    Title = title,
                    Flags = Explorer | FileMustExist | PathMustExist | NoChangeDirectory |
                        (multiple ? AllowMultiSelect : 0)
                };
                if (!GetOpenFileNameW(ref dialog))
                {
                    if (CommDlgExtendedError() != 0)
                        throw new IOException("无法读取文件选择结果，请减少所选文件后重试。");
                    return Array.Empty<string>();
                }

                var fields = new List<string>();
                int offset = 0;
                while (offset < capacity && Marshal.ReadInt16(buffer, offset * sizeof(char)) != 0)
                {
                    int end = offset;
                    while (end < capacity && Marshal.ReadInt16(buffer, end * sizeof(char)) != 0) end++;
                    fields.Add(Marshal.PtrToStringUni(IntPtr.Add(buffer, offset * sizeof(char)), end - offset));
                    offset = end + 1;
                }
                if (fields.Count <= 1) return fields.ToArray();

                var paths = new string[fields.Count - 1];
                for (int i = 0; i < paths.Length; i++) paths[i] = Path.Combine(fields[0], fields[i + 1]);
                return paths;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFileName
        {
            public int Size;
            public IntPtr Owner, Instance;
            public string Filter;
            public IntPtr CustomFilter;
            public int CustomFilterCapacity, FilterIndex;
            public IntPtr File;
            public int FileCapacity;
            public IntPtr FileTitle;
            public int FileTitleCapacity;
            public string InitialDirectory, Title;
            public int Flags;
            public short FileOffset, FileExtension;
            public string DefaultExtension;
            public IntPtr Data, Hook, Template, Reserved;
            public int ReservedSize, ExtendedFlags;
        }

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOpenFileNameW(ref OpenFileName dialog);

        [DllImport("comdlg32.dll", ExactSpelling = true)]
        private static extern uint CommDlgExtendedError();

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern IntPtr GetActiveWindow();
#endif
    }
}
