using static ArcaneArchive.Core.LibraryLanguage;
using System;
using System.Linq;

namespace ArcaneArchive.Knowledge
{
    // A and D are the two permanent reading cases. Every gallery adds two independent sides.
    internal sealed class ArchivePlacement
    {
        internal const int Capacity = 84;
        internal const int Featured = 3;
        internal const int PerSide = 7;
        internal const int LobbySize = 2 * Featured;
        internal const int GallerySize = 2 * PerSide;

        public readonly int[] Slots;
        public readonly int Rooms;
        private readonly int[] extra = new int[2];

        public ArchivePlacement(VisitorBook[] books)
        {
            Slots = new int[books.Length];
            int notes = books.Count(book => book.markdown);
            extra[0] = Math.Max(0, books.Length - notes - Featured);
            extra[1] = Math.Max(0, notes - Featured);
            Rooms = (extra.Max() + PerSide - 1) / PerSide;
            for (int side = 0; side < 2; side++)
            {
                // Keep the file picker order in the search UI. Address assignment is order independent.
                int[] indices = Enumerable.Range(0, books.Length).Where(i => books[i].markdown == (side == 1))
                    .OrderBy(i => books[i].title, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(i => books[i].title, StringComparer.Ordinal).ThenBy(i => books[i].text, StringComparer.Ordinal)
                    .ToArray();
                int next = 0;
                while (next < Math.Min(Featured, indices.Length))
                {
                    Slots[indices[next]] = side * Featured + next;
                    next++;
                }
                for (int room = 0; room < Rooms; room++)
                {
                    int count = SideCount(room, side);
                    int first = LobbySize + room * GallerySize + side * PerSide + (PerSide - count) / 2;
                    for (int j = 0; j < count; j++) Slots[indices[next++]] = first + j;
                }
            }
        }

        // Keep contiguous alphabetical ranges and share the last partial group across rooms.
        public int SideCount(int room, int side) =>
            extra[side] / Rooms + (room < extra[side] % Rooms ? 1 : 0);

        public static string Address(int slot)
        {
            if (slot < LobbySize)
                return (slot < Featured ? L("00 层 · A", "L0 · A") : L("01 层 · D", "L1 · D")) + (slot % Featured + 1).ToString("00");
            int local = slot - LobbySize;
            char zone = local % GallerySize < PerSide ? 'T' : 'M';
            return (IsEnglish ? $"G{local / GallerySize + 1:00} · {zone}{local % PerSide + 1:00}" : $"廊 {local / GallerySize + 1:00} · {zone}{local % PerSide + 1:00}");
        }
    }
}
