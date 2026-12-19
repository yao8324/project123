using static ArcaneArchive.Core.LibraryLanguage;
using System;
using System.IO;
using System.Linq;

namespace ArcaneArchive.Knowledge
{
    // A and D are the permanent reading cases. Every gallery adds two independent sides.
    internal sealed class ArchivePlacement
    {
        internal const int Capacity = 84;
        internal const int Featured = 3;
        internal const int PerSide = 7;
        internal const int LobbySize = 2 * Featured;
        internal const int GallerySize = 2 * PerSide;
        private const int MaxRooms = (Capacity - Featured + PerSide - 1) / PerSide;

        public readonly int[] Slots;
        public readonly int Rooms;
        private readonly int[,] galleryCounts;

        // New books fill vacant addresses, while an existing address belongs to its document identity.
        // The legacy mode is used once when opening a pre-address catalogue, preserving its previous layout.
        public ArchivePlacement(VisitorBook[] books, bool legacy = false)
        {
            if (books.Length > Capacity) throw new InvalidDataException("Catalogue capacity exceeded.");
            Slots = new int[books.Length];
            if (legacy) AssignLegacy(books);
            var occupied = new bool[LobbySize + MaxRooms * GallerySize];
            for (int i = 0; i < books.Length; i++)
            {
                int slot = books[i].shelfAddress - 1;
                if (books[i].shelfAddress == 0) continue;
                if (slot < 0 || slot >= occupied.Length || occupied[slot] || Side(slot) != (books[i].markdown ? 1 : 0))
                    throw new InvalidDataException("Invalid or duplicate catalogue address.");
                occupied[slot] = true;
                Slots[i] = slot;
            }

            for (int side = 0; side < 2; side++)
            {
                int ordinal = 0;
                foreach (int index in Sorted(books, side).Where(i => books[i].shelfAddress == 0))
                {
                    int slot = SlotAt(side, ordinal++);
                    while (occupied[slot]) slot = SlotAt(side, ordinal++);
                    occupied[slot] = true;
                    Slots[index] = slot;
                    books[index].shelfAddress = slot + 1;
                }
            }

            int highest = Slots.Length == 0 ? -1 : Slots.Max();
            Rooms = highest < LobbySize ? 0 : (highest - LobbySize) / GallerySize + 1;
            galleryCounts = new int[Rooms, 2];
            foreach (int slot in Slots)
                if (slot >= LobbySize) galleryCounts[(slot - LobbySize) / GallerySize, Side(slot)]++;
        }

        private static int Side(int slot) => slot < LobbySize ? slot / Featured : (slot - LobbySize) % GallerySize / PerSide;

        private static int SlotAt(int side, int ordinal)
        {
            if (ordinal < Featured) return side * Featured + ordinal;
            int overflow = ordinal - Featured;
            return LobbySize + overflow / PerSide * GallerySize + side * PerSide + overflow % PerSide;
        }

        private static IOrderedEnumerable<int> Sorted(VisitorBook[] books, int side) => Enumerable.Range(0, books.Length)
            .Where(i => books[i].markdown == (side == 1))
            .OrderBy(i => books[i].title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(i => books[i].title, StringComparer.Ordinal).ThenBy(i => books[i].text, StringComparer.Ordinal);

        // This is the previous centred, balanced placement policy. Migrating an old catalogue must keep
        // even a partly filled gallery at its exact historical address before subsequent appends.
        private static void AssignLegacy(VisitorBook[] books)
        {
            var sides = new[] { Sorted(books, 0).ToArray(), Sorted(books, 1).ToArray() };
            int rooms = (Math.Max(0, sides.Max(indices => indices.Length) - Featured) + PerSide - 1) / PerSide;
            for (int side = 0; side < sides.Length; side++)
            {
                int[] indices = sides[side];
                int next = 0;
                while (next < Math.Min(Featured, indices.Length))
                {
                    books[indices[next]].shelfAddress = side * Featured + next + 1;
                    next++;
                }
                int extra = Math.Max(0, indices.Length - Featured);
                for (int room = 0; room < rooms; room++)
                {
                    int count = extra / rooms + (room < extra % rooms ? 1 : 0);
                    int first = LobbySize + room * GallerySize + side * PerSide + (PerSide - count) / 2;
                    for (int j = 0; j < count; j++) books[indices[next++]].shelfAddress = first + j + 1;
                }
            }
        }

        public int SideCount(int room, int side) => galleryCounts[room, side];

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
