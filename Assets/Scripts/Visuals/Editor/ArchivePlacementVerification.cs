using System;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneArchive.Core;

namespace ArcaneArchive.Visuals.Editor
{
    /// <summary>Reproduces the report's count and append experiments against the actual catalogue types.</summary>
    public static class ArchivePlacementVerification
    {
        private static readonly Assembly Runtime = typeof(StorySlots).Assembly;
        private static readonly Type BookType = Runtime.GetType("ArcaneArchive.Knowledge.VisitorBook", true);
        private static readonly Type PlacementType = Runtime.GetType("ArcaneArchive.Knowledge.ArchivePlacement", true);
        private static readonly Type CatalogueType = Runtime.GetType("ArcaneArchive.Knowledge.VisitorCatalogue", true);
        private static readonly FieldInfo Address = BookType.GetField("shelfAddress");
        private static readonly FieldInfo Title = BookType.GetField("title");
        private static readonly FieldInfo Markdown = BookType.GetField("markdown");

        public static void Run()
        {
            string root = LibraryDataPaths.RequireIsolatedTestRoot();
            string log = Path.Combine(root, "placement-verification.txt");
            if (File.Exists(log)) throw new InvalidOperationException("Use a fresh isolated test profile.");
            void Log(string line) => File.AppendAllText(log, line + "\n");
            void Check(bool condition, string line)
            {
                Require(condition, line);
                Log("PASS " + line);
            }
            try
            {
                int pairs = 0, assignments = 0;
                for (int text = 0; text <= 84; text++)
                    for (int notes = 0; notes <= 84 - text; notes++)
                    {
                        Array books = MakeBooks(text, notes);
                        object plan = Plan(books);
                        int rooms = Math.Max(0, Math.Max(text, notes) - 3 + 6) / 7;
                        Validate(books, plan, rooms);
                        Array reversed = MakeBooks(text, notes, reverse: true);
                        object reversePlan = Plan(reversed);
                        Require(Slots(plan).SequenceEqual(Slots(reversePlan).Reverse()), "Fresh placement changed with input order.");
                        pairs++;
                        assignments += books.Length;
                    }
                Check(pairs == 3655 && assignments == 204680, $"All {pairs} count pairs / {assignments} book assignments unique, format-correct, order independent and minimal.");
                int moved = AppendSeries(false);
                Check(moved == 0, "83 consecutive TXT additions: 0 existing addresses moved (previously 66)." );
                moved = AppendSeries(true);
                Check(moved == 0, "83 consecutive mixed-format additions including alphabetically earlier titles: 0 existing addresses moved.");

                // Opening a legacy file must preserve its old centred address; successful append writes new metadata.
                string directory = Path.Combine(root, "MemoryLibrary");
                Directory.CreateDirectory(directory);
                string cataloguePath = Path.Combine(directory, "catalogue.json");
                string legacy = "{\"books\":[" + string.Join(",", Enumerable.Range(1,4).Select(i =>
                    "{\"title\":\"Book " + i + "\",\"text\":\"Body " + i + "\",\"markdown\":false}")) + "]}";
                File.WriteAllText(cataloguePath, legacy);
                object catalogue = Activator.CreateInstance(CatalogueType, directory);
                Array original = Load(catalogue);
                int[] old = Slots(Plan(original));
                Check(old.SequenceEqual(new[]{0,1,2,9}), "Legacy four-book catalogue retains the old G01 T04 address.");
                Check(File.ReadAllText(cataloguePath) == legacy, "Legacy read leaves original JSON unchanged.");
                string earlier = Path.Combine(root, "00 Earlier.txt");
                File.WriteAllText(earlier, "Unique earlier text.");
                Array appended = Import(catalogue, original, earlier);
                int[] updated = Slots(Plan(appended));
                Check(updated.Take(4).SequenceEqual(old) && updated[4] == 6, "Appending an earlier title fills G01 T01 without relocating G01 T04.");
                Array loaded = Load(Activator.CreateInstance(CatalogueType,directory));
                Check(Slots(Plan(loaded)).SequenceEqual(updated) && File.ReadAllText(cataloguePath).Contains("\"layoutVersion\":1"), "Versioned catalogue retains exact addresses after reload.");
                byte[] stable = File.ReadAllBytes(cataloguePath);
                Check(Import(catalogue, loaded, earlier).Length == 0 && File.ReadAllBytes(cataloguePath).SequenceEqual(stable), "Duplicate import leaves addresses and saved bytes unchanged.");
                Array full = MakeBooks(83,1);
                Plan(full);
                string another = Path.Combine(root,"Another.txt");
                File.WriteAllText(another,"Another synthetic file.");
                object[] overflow = {new[]{earlier,another},84,null,true,full};
                var overflowResult=(Array)CatalogueType.GetMethod("ImportFiles").Invoke(catalogue,overflow);
                string overflowNotice=(string)overflow[2];
                Check(overflowResult.Length==0 && overflowNotice.Contains(Path.GetFileName(earlier)) &&
                    overflowNotice.Contains(Path.GetFileName(another)) && File.ReadAllBytes(cataloguePath).SequenceEqual(stable),
                    "Capacity rejection names every overflow file and does not rewrite catalogue bytes.");
                string invalid = File.ReadAllText(cataloguePath).Replace("\"shelfAddress\":7", "\"shelfAddress\":1");
                Require(invalid != File.ReadAllText(cataloguePath), "Corruption fixture did not alter its target.");
                File.WriteAllText(cataloguePath, invalid);
                bool rejected = false;
                try { Load(catalogue); }
                catch (TargetInvocationException e) when (e.InnerException is InvalidDataException) { rejected = true; }
                Check(rejected && File.ReadAllText(cataloguePath) == invalid, "Duplicate address in a versioned catalogue is rejected and original bytes retained.");
                Log("RESULT PASS");
            }
            catch (Exception error) { Log("RESULT FAIL " + error); throw; }
        }

        private static Array MakeBooks(int text, int notes, bool reverse=false)
        {
            var books = Array.CreateInstance(BookType, text + notes);
            for(int i=0;i<books.Length;i++)
            {
                var book=NewBook("Title " + i.ToString("00"), i>=text);
                books.SetValue(book, reverse ? books.Length-1-i : i);
            }
            return books;
        }

        private static object NewBook(string title, bool markdown)
        {
            var book = Activator.CreateInstance(BookType);
            Title.SetValue(book,title);
            Markdown.SetValue(book,markdown);
            BookType.GetField("text").SetValue(book,"Synthetic " + title);
            return book;
        }

        private static object Plan(Array books) => Activator.CreateInstance(PlacementType, new object[]{books,false});
        private static int[] Slots(object plan) => (int[])PlacementType.GetField("Slots").GetValue(plan);
        private static int Rooms(object plan) => (int)PlacementType.GetField("Rooms").GetValue(plan);
        private static Array Load(object catalogue) => (Array)CatalogueType.GetMethod("LoadSaved").Invoke(catalogue,new object[]{84});
        private static Array Import(object catalogue, Array existing, string path) =>
            (Array)CatalogueType.GetMethod("ImportFiles").Invoke(catalogue,new object[]{new[]{path},84,null,true,existing});

        private static void Validate(Array books, object plan, int rooms)
        {
            int[] slots = Slots(plan);
            Require(Rooms(plan)==rooms && slots.Distinct().Count()==books.Length,"Wrong room count or duplicate address.");
            for(int i=0;i<slots.Length;i++)
            {
                int slot=slots[i];
                bool notes=(bool)Markdown.GetValue(books.GetValue(i));
                Require(slot>=0&&slot<6+14*rooms&&(slot<6?slot>=3:(slot-6)%14>=7)==notes,"Wrong format or out-of-range slot.");
            }
            for(int room=0;room<rooms;room++)
                for(int side=0;side<2;side++)
                {
                    int occupied = slots.Count(slot=>slot>=6+14*room+side*7 && slot<6+14*room+(side+1)*7);
                    int reported = (int)PlacementType.GetMethod("SideCount").Invoke(plan,new object[]{room,side});
                    Require(occupied==reported,"Gallery count disagrees with actual occupied slots.");
                }
        }

        private static int AppendSeries(bool mixed)
        {
            var books=Array.CreateInstance(BookType,1);
            books.SetValue(NewBook("Title 084",false),0);
            Plan(books);
            int moved=0;
            for(int count=2;count<=84;count++)
            {
                var old=Slots(Plan(books));
                var next=Array.CreateInstance(BookType,count);
                Array.Copy(books,next,books.Length);
                next.SetValue(NewBook("Title " + (mixed ? 85-count : 84+count).ToString("000"), mixed && count%2==0),count-1);
                var plan=Plan(next);
                if(!old.SequenceEqual(Slots(plan).Take(old.Length)))moved++;
                int notes=next.Cast<object>().Count(book=>(bool)Markdown.GetValue(book));
                Validate(next,plan,Math.Max(0,Math.Max(notes,count-notes)-3+6)/7);
                books=next;
            }
            return moved;
        }

        private static void Require(bool valid,string message) { if(!valid)throw new InvalidOperationException(message); }
    }
}
