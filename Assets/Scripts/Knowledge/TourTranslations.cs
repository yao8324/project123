using System.Collections.Generic;

namespace ArcaneArchive.Knowledge
{
    // Built-in books only. Keep the source identity for sorting, shelves and bookmarks.
    internal static class TourTranslations
    {
        private static readonly Dictionary<string, (string title, string body)> Entries = new()
        {
            ["被束缚的灵魂"] = ("The Bound Soul", "When the anchors went dark, I waited for another summons.\n\nSomeone bent down. Would I like to stay in the lamp, or go with them?\n\nFor the first time in years, someone waited for my answer."),
            ["典狱长的巡检记录"] = ("The Warden’s Log", "05:58   Outer seal intact.\n05:59   Inner seal intact.\n06:00   Duplicate entry.\n06:00   Duplicate entry.\n\nThe last line is lost under ink. A fingernail scratched two words on the reverse.\n\nLet through."),
            ["最后的誓言"] = ("The Last Oath", "I swore nobody would pass the gate before the bell fell silent.\n\nBut the clock had stopped long ago. Dawn found a crack in my shield.\n\nI loosened my grip on the sword and heard footsteps hurry past."),
            ["明天见"] = ("See You Tomorrow", "Borrowed at 06:01\nDue tomorrow\n\nYesterday this little box could only hold a date. Today I left room for a promise.\n\nSee you tomorrow.\n\n— IRIS"),
            ["01 第一封信"] = ("01 The First Letter", "The First Letter\n\nFather sent a blank postcard. When I hold it up to the light, a faint seal appears in the top right corner. A small island rests on an open book."),
            ["02 离岸"] = ("02 Leaving Shore", "Leaving Shore\n\nThe ferry sails once each morning. Today the only passengers were a bird and me. The ferryman told me the bird had a library card, too."),
            ["03 借书证"] = ("03 A Library Card", "A Library Card\n\nThe front desk drawer holds old cards in alphabetical order. I found Father's. The last return date is tomorrow."),
            ["04 纸桥"] = ("04 Paper Bridge", "Paper Bridge\n\nEach spine on the bridge plays a different note. Someone had written the order of the steps on a flyleaf. I tried it once and heard the lullaby of my childhood."),
            ["05 铜灯"] = ("05 Brass Lamps", "Brass Lamps\n\nThe keeper starts lighting the lamps before dark. He turns each wick toward the sea so the late boats can find the shore."),
            ["06 小雨"] = ("06 A Light Rain", "A Light Rain\n\nRaindrops turn into commas when they touch the pages. The librarian led me down the gallery under a wide umbrella. Neither of us finished a sentence."),
            ["07 午后的风"] = ("07 Afternoon Wind", "Afternoon Wind\n\nA row of bookmarks hangs under the eaves. In the breeze, the slips of paper brush together like someone turning the pages of an old newspaper far away."),
            ["08 夹页"] = ("08 Between Pages", "Between Pages\n\nI found half a train ticket in an old atlas. It was issued at the little station near home, torn down years ago. Three flights of stairs were drawn on the back."),
            ["09 失物招领"] = ("09 Lost and Found", "Lost and Found\n\nToday we found two pencils, a blue umbrella and a poem that had forgotten its last line. I left the umbrella by the door."),
            ["10 旧照片"] = ("10 An Old Photo", "An Old Photo\n\nFather stands at the top of the third book island, pointing beyond the frame. A white bird perches on a distant railing."),
            ["11 装订室"] = ("11 The Bindery", "The Bindery\n\nThe bookbinder taught me to mend a spine with flax thread. Leave the final knot a little loose so the book can lie flat."),
            ["12 晚钟"] = ("12 Evening Bells", "Evening Bells\n\nAt the sixth chime, the long shadows of the shelves meet. From the far west end you can just see a light on another island."),
            ["13 阅览台"] = ("13 The Reading Desk", "The Reading Desk\n\nA visitor log lies open on the desk. Father left a space after his name, just wide enough for my signature."),
            ["14 夜航"] = ("14 Night Crossing", "Night Crossing\n\nSea mist rose and the lights vanished into the clouds. The white bird nudged a slip of paper toward me. Follow the blue books, it said."),
            ["15 第三座岛"] = ("15 The Third Island", "The Third Island\n\nBeyond the last bridge I found two flights of steps made of colorful books. Father's travel journals were here. I opened the first volume."),
            ["01 测风"] = ("01 The Wind", "# The Wind\n\nI made a paper pinwheel for a child by the sea.\n\n## Notes\n\nThe wind comes from the gallery, rounds the first island and blows toward the stairs."),
            ["02 纸张"] = ("02 Paper", "# Paper\n\nThe paper here is thinner than the paper back home.\n\n## Experiment\n\nDraw a boat on one side and a sea shows through on the other."),
            ["03 潮汐"] = ("03 Tides", "# Tides\n\nBy dawn the sea of clouds had reached the bridge.\n\n## Evening\n\nOnly when the mist recedes can you see the layers of pages beneath the island."),
            ["04 灯语"] = ("04 Light Signals", "# Light Signals\n\nThe keeper lent me a small handbook.\n\n## Signals\n\nOne light means a boat is landing. Two mean someone is waiting for you at home."),
            ["05 标本"] = ("05 A Specimen", "# A Specimen\n\nI pressed a scrap of sunset between the pages of my journal.\n\n## Next day\n\nThe sunset faded, leaving only a pale gold edge on the paper."),
            ["06 蓝伞"] = ("06 Blue Umbrella", "# Blue Umbrella\n\nThe child loves to float an upside-down umbrella in a puddle.\n\n## Reminder\n\nBring him a new one on the way back."),
            ["07 钟声"] = ("07 Chimes", "# Chimes\n\nThe bell here rings at six.\n\n## Echo\n\nThree islands away, the sound always arrives a little late."),
            ["08 初雪"] = ("08 First Snow", "# First Snow\n\nSnow fell on the book covers all night.\n\n## Dawn\n\nThe white bird's footprints lead all the way to the second floor."),
            ["09 第二层"] = ("09 Upstairs", "# Upstairs\n\nTake your time at the top of the steps.\n\n## Look back\n\nLook down from the lamppost to see the bridge of books you just crossed."),
            ["10 木匣"] = ("10 A Wooden Box", "# A Wooden Box\n\nA narrow wooden box arrived from the bindery.\n\n## Contents\n\nFlax thread, a brass bookmark and the name the child wrote on his first day of school."),
            ["11 星图"] = ("11 Star Chart", "# Star Chart\n\nI traced the northern stars on blue paper.\n\n## Margin note\n\nThe brightest star lies in a crease. Unfold the paper all the way."),
            ["12 无字明信片"] = ("12 Blank Postcard", "# Blank Postcard\n\nI tried many opening lines. Each one felt unnecessary.\n\n## Postmark\n\nIn the end I left just the library seal. I hope he recognizes it."),
            ["13 白鸟"] = ("13 White Bird", "# White Bird\n\nToday I met a longtime reader with white wings.\n\n## Loans\n\nIt always borrows a map just before the boat leaves and brings it back the very next day."),
            ["14 缺页"] = ("14 Missing Page", "# Missing Page\n\nThe wind took the last page of a book.\n\n## Postscript\n\nI drew a staircase in the empty space. Whoever finds that page can finish the story."),
            ["15 留言"] = ("15 A Message", "# A Message\n\nThe child keeps asking how long a memory can last.\n\n## Reply\n\nAt least until the next person reads it, I think."),
            ["16 最后一级"] = ("16 The Last Step", "# The Last Step\n\nClimb five more steps from the second floor.\n\n## Landmark\n\nA lamp beside the highest shelf faces the sea."),
            ["17 归期"] = ("17 Homecoming", "# Homecoming\n\nThe books are due tomorrow.\n\n## List\n\nMy ticket goes in the atlas, my name in the visitor log and my last letter to you."),
            ["18 回信"] = ("18 The Reply", "# The Reply\n\nIf you have found your way here, you must have heard the lullaby by now.\n\n## For you\n\nI will wait for you at the pier. On your way back, try walking the tune in reverse."),
        };

        internal static string Title(VisitorBook book) =>
            Entries.TryGetValue(book.title, out var entry) ? entry.title : book.title;
        internal static string Body(VisitorBook book) =>
            Entries.TryGetValue(book.title, out var entry) ? entry.body : book.text;
    }
}
