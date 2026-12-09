using System;
using System.IO;
using System.Runtime.InteropServices;

namespace ArcaneArchive.Knowledge
{
    internal static class ForbiddenBookFilePicker
    {
        public static string SelectText()
        {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.OpenFilePanelWithFilters("选择禁书文本", "",
                new[] { "文本与 Markdown", "txt,md" });
#elif UNITY_STANDALONE_WIN
            const int pathCapacity = 32768;
            var path = Marshal.AllocHGlobal(pathCapacity * sizeof(char));
            try
            {
                Marshal.WriteInt16(path, 0);
                var dialog = new OpenFileName
                {
                    Size = Marshal.SizeOf<OpenFileName>(),
                    Owner = GetActiveWindow(),
                    Filter = "文本与 Markdown\0*.txt;*.md\0\0",
                    FilterIndex = 1,
                    File = path,
                    FileCapacity = pathCapacity,
                    Title = "选择禁书文本",
                    Flags = Explorer | FileMustExist | PathMustExist | NoChangeDirectory
                };
                if (GetOpenFileNameW(ref dialog)) return Marshal.PtrToStringUni(path);
                if (CommDlgExtendedError() != 0) throw new IOException("无法打开文件选择窗口，请重试。");
                return string.Empty;
            }
            finally { Marshal.FreeHGlobal(path); }
#else
            throw new PlatformNotSupportedException("当前平台可使用示例禁书。选择本地文件支持 Windows 和 Unity 编辑器。");
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private const int Explorer = 0x00080000;
        private const int FileMustExist = 0x00001000;
        private const int PathMustExist = 0x00000800;
        private const int NoChangeDirectory = 0x00000008;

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
