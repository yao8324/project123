using System;
using System.Collections.Generic;
using System.IO;
using System.Security;
using ArcaneArchive.Core;
using static ArcaneArchive.Core.LibraryLanguage;

namespace ArcaneArchive.Knowledge
{
    // The headset browser only lists one folder at a time. It never indexes the PC or
    // changes the source documents. Only explicit choices go to the regular importer.
    internal static class LocalDocuments
    {
        internal readonly struct Entry
        {
            internal readonly string Name, Path;
            internal readonly bool Folder, TooLarge;
            internal Entry(string name, string path, bool folder = true, bool large = false)
            {
                Name = name;
                Path = path;
                Folder = folder;
                TooLarge = large;
            }
        }

        internal static List<Entry> Places()
        {
            var places = new List<Entry>();
            void Add(string name, string path)
            {
                if (!string.IsNullOrWhiteSpace(path) &&
                    !places.Exists(item => string.Equals(item.Path, path, StringComparison.OrdinalIgnoreCase)))
                    places.Add(new Entry(name, path));
            }
            if (!LibraryDataPaths.IsTest)
            {
                Add(L("桌面","Desktop"), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
                Add(L("文档","Documents"), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                if (home.Length > 0) Add(L("下载","Downloads"), Path.Combine(home, "Downloads"));
            }
            string inbox = Path.Combine(LibraryDataPaths.Root, "Inbox");
            try { Directory.CreateDirectory(inbox); }
            catch (Exception error) when (Unavailable(error)) { }
            Add(L("资料收件箱","Inbox"), inbox);
            return places;
        }

        internal static bool Unavailable(Exception error) => error is IOException ||
            error is UnauthorizedAccessException || error is SecurityException || error is NotSupportedException;

        const FileAttributes Skip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint;

        internal static List<Entry> ReadFolder(string directory)
        {
            var folder = new DirectoryInfo(directory);
            if ((folder.Attributes & FileAttributes.ReparsePoint) != 0) throw new UnauthorizedAccessException();
            var rows = new List<Entry>();
            foreach (var item in folder.EnumerateFileSystemInfos())
            {
                try
                {
                    if ((item.Attributes & Skip) != 0) continue;
                    if (item is DirectoryInfo) rows.Add(new Entry(item.Name, item.FullName));
                    else if (item is FileInfo file &&
                        (file.Extension.Equals(".txt", StringComparison.OrdinalIgnoreCase) ||
                         file.Extension.Equals(".md", StringComparison.OrdinalIgnoreCase)))
                        rows.Add(new Entry(file.Name, file.FullName, false, file.Length > ForbiddenBookArchive.MaximumBytes));
                }
                catch (Exception error) when (Unavailable(error)) { } // e.g. moved during enumeration
            }
            rows.Sort((a,b) => a.Folder == b.Folder ? StringComparer.CurrentCultureIgnoreCase.Compare(a.Name,b.Name) :
                a.Folder ? -1 : 1);
            return rows;
        }
    }
}
