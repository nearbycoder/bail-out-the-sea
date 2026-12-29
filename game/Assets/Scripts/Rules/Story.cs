// The words: letters from the Harbour Board and others, and captions for the 42 lost things.
using System.Collections.Generic;

namespace Bail.Rules
{
    public static class Story
    {
        /// <summary>Letters with AtLevel = AfterTide + n come with the n-th high tide; AfterEnd comes when the ending has been shown. Neither is ever reached by depth.</summary>
        public const double AfterTide = 1e6, AfterEnd = 2e6;
        static Letter L(double at, string id, string from, string body) => new Letter { Id = id, AtLevel = at, From = from, Body = body };
        const string Board = "E. Pell, Clerk to the Harbour Board";

        public static readonly Letter[] Letters = {
            L(0, "form", Board, "The Board notes your application to remove the sea. Please state reason. One bucket is enclosed. Kindly return it in the condition in which you found it, which was poor."),
            L(1.5, "reason", Board, "Under \"reason\" you have written \"it is in the way\". The Board has discussed this at length and can find no fault with it. You will be paid by the bucket."),
            L(6, "chimney", Board, "We have received a complaint from a gull regarding a chimney. The gull has been told the chimney was there first. Please continue, but politely."),
            L(12, "rate", Board, "The Board's surveyor reports that the sea is lower. He has measured it twice, because the first time he laughed. Your rate has been adjusted for depth."),
            L(18, "attic", Board, "You have reached Chimney Row. The attics are dry and full of other people's Christmas decorations. The Board has no form for this. I am drawing one up."),
            L(23, "moon", Board, "The moon has been seen looking. The Board's position is that she floods the city out of spite, monthly, and has done since 1604. I only file the position. I did not write it."),
            L(AfterTide + 1, "tide1", Board, "The sea came back. I am told this is what it does. People have gone up on the roofs with tea and are asking when you start again. So, unofficially, am I."),
            L(28, "square", Board, "Cathedral Square is above water for the first time in living memory, if one does not count Mrs Tregear, who says it was smaller. The gardens would take some water, should you have any."),
            L(33, "statue", "Mrs I. Tregear, the Square", "I have moved back into number three. There is a cod in the bath. I have let it stay until Friday. Could you aim a little to the left, dear. You are getting the washing."),
            L(38, "street", Board, "You are now working in Tram Street. The Board asks you to take particular care at number fourteen. It does not say why. I am the Board's clerk, so I suppose I could say why. Not yet."),
            L(42, "door", "E. Pell", "Number fourteen was mine. The door is green under the weed. I left in a hurry with my hat and the wrong umbrella. If the kettle is on the stove, I would be obliged if you did not tell me."),
            L(45, "kettle", "E. Pell", "You told me. It is exactly where I left it. I have been sitting in my kitchen for an hour. The tap drips. I never thought I should be so pleased to hear a tap."),
            L(49, "weather", Board, "The Board has received your application for weather. It has been approved by mistake and we are all standing by it. The black kettle on the raft will do nicely."),
            L(55, "resign", "E. Pell", "Dear Sirs, I resign. Please find enclosed my keys, my stamp and a list of everything the Board has said was impossible, with dates. I shall be down at the pumps. Yours, dry, E. Pell."),
            L(63, "pumps", "E. Pell, Pumps", "I have been put in charge of the Duchess. She has been put in charge of me. My hands are black and I have not filed anything for nine days. I recommend it."),
            L(69, "parking", "The Harbour Master", "Every boat in the harbour is lying down. I have issued forty-one parking notices. Thirty-nine owners have come back to argue. It is the most people I have spoken to since the flood. Please carry on."),
            L(76, "bell", "Master T. Hocking, aged eight", "I found a diving bell and there is a crab in it who is the captain. Mr Pell says I may write to you as long as I spell it right. When you get to the bottom can I have it."),
            L(84, "tenors", "Miss A. Penrose, Choir", "We are short of tenors and long on buckets. The acoustics of an empty harbour are remarkable. A man sneezed on Tuesday and we are still enjoying it."),
            L(AfterTide + 2, "tide2", "E. Pell, Roofs", "Second high tide. We had cards this time, and a cake. Mrs Tregear says the moon looked tired. I said the moon always looks like that. I have been thinking about it since."),
            L(92, "kelp", "E. Pell, Pumps", "It is green down here, like being inside a bottle. The tram driver came along for the walk and cried a bit, and said it was the salt. It was not the salt. It is just very lovely."),
            L(105, "cod", "Mrs I. Tregear, the Square", "The cod did not leave on Friday. We have come to an arrangement. He has the bath until noon and I have it after. He is quieter than my late husband and a better listener. Mind the seals, dear. They stare."),
            L(118, "seal", "The Tram Driver, No. 7", "Terminus moved again. That is the fourth this month. I have stopped painting it on the front and now it just says FURTHER. Passengers seem to prefer it."),
            L(130, "cushion", "E. Pell, Pumps", "The Duchess stopped at four this morning. I said good morning to her and she started again. I have worked for people like that. I have brought her a cushion for the pressure gauge. It is not regulation. I wrote the regulations, so I should know."),
            L(140, "whale", "E. Pell, the Shelf", "There is a whale. She is older than the Board and considerably better mannered. She has been waiting for someone to ask. It turns out nobody had, because there was no form."),
            L(156, "deckchair", "Master T. Hocking, aged eight", "The whale let me look in her mouth. It is very clean. She has a ladder in there and a deckchair. I asked whose and she hummed. Mr Pell says not everything needs a form."),
            L(172, "bread", "J. Bako, Baker", "The brigade eats four hundred loaves a day now. I started with one oven and no roof. If you see my rolling pin down there it has my initials on it, and a bite. The bite is a long story."),
            L(187, "plaque", "The Harbour Board", "The Board wishes it known that removing the sea was its own idea. A plaque has been ordered. The Board has since been told that Mr Pell kept the minutes. The plaque has been cancelled. Please go on."),
            L(205, "fleet", "E. Pell, the Fleet", "So many ships. We have lit a lamp on each. It was Hocking's idea. He says it is so they know somebody came. I had to go and check a valve for a while."),
            L(228, "seven", "The Tram Driver, No. 7", "I was asked if the Number Seven stops at the wrecks. It does now. Nineteen people got on, all with flowers. Nobody said much. On the way back somebody started humming, and I drove slowly so they could finish."),
            L(254, "face", "The Keeper, Pell Light", "I keep the light, so I see a good deal of the moon. You get to know a face. Lately she comes up early and looks straight down at your boat. I do not think it is spite. I think she is counting the buckets."),
            L(AfterTide + 3, "tide3", "E. Pell, Roofs", "I kept a log this time. The sea rose for six hours. The moon shook the whole while. I have seen spite, I worked in planning. That was not spite. That was somebody lifting."),
            L(285, "admiral", "E. Pell, aboard", "The Admiral Gladys went down in the middle of a party. The tables are still laid. The engine is still warm. Her log has one line on the last page: \"The moon has something on a chain.\""),
            L(312, "waltz", "Miss A. Penrose, aboard", "We have cleared the tables on the Admiral Gladys and washed four hundred glasses. It seemed rude not to. Then somebody wound the gramophone. There were two minutes left of the waltz. We used them."),
            L(345, "engineer", "The Engineer's log, Admiral Gladys", "Noon. Struck by a chain, vertical. Followed it up with the glass as far as the moon. Followed it down with the lead as far as the lead would go. Captain says it is not our department."),
            L(375, "calendar", "E. Pell, aboard", "There is a calendar in the engineer's cabin. He had ringed every high tide and written the height beside it. Beside the last one he wrote \"poor thing\". I have read it several times. I do not know who he meant."),
            L(402, "lip", "E. Pell, the Lip", "This is where the daylight stops. We are all coming down with you. I did say it was optional. Nobody seems to have heard. They were busy packing sandwiches."),
            L(436, "chair", "Mrs I. Tregear, the Lip", "It is quite dark and I have brought a chair. People keep asking if I am frightened. I was frightened on the stairs with the water coming up behind me. This is only a long way down, with company."),
            L(470, "keeper", "The Keeper, Pell Light", "I have sent the lamp down to you. I kept it lit every night for thirty-one years so that ships could see where the sea was. It would be nice to show it something else."),
            L(520, "ear", "Master T. Hocking, aged eight", "If you put your ear on the rock down here you can hear something pull. Then it has a rest. Then it pulls. Mr Pell put his ear on it too and did not say anything, and then he took his hat off."),
            L(560, "smoke", "E. Pell, the Smokers", "The sea floor is boiling and Mrs Tregear has done forty eggs. I used to think a thing was finished when it was stamped. I do not know what I was finishing."),
            L(AfterTide + 4, "tide4", "E. Pell, Roofs", "I waved to her. The moon. It was foolish and there was a good deal of spray. Then the whole roof waved. I do not think anyone has, before. She held on a little longer, I am nearly sure."),
            L(630, "oven", "J. Bako, Baker", "The rock down here is two hundred degrees and perfectly level. I have moved the second oven. The loaves come out tasting slightly of volcano, which people now ask for. We deliver upwards."),
            L(705, "lamps", "Master T. Hocking, aged nine", "The lamps down here wake up if you shine on them. I have named them all. I had a birthday. Mr Pell gave me his stamp. I have approved the crab."),
            L(748, "hold", "The Harbour Board, what is left of it", "There were seven of us on the Board. Six have come down to help. The seventh is taking the minutes. We find that we were never against it. It is only that nobody had asked us to hold anything."),
            L(790, "chain", "E. Pell, below", "We have found the other end of the chain. It is fastened to a plug. I have read the Board's position on the moon again. Three hundred years of it, in my handwriting for the last thirty. She was never pouring it in."),
            L(870, "her", "E. Pell, the Plug", "Once a month, for three hundred years, on her own, she has tried to pull the plug out. Every tide was her nearly doing it. And we wrote her letters of complaint. I would like to help her, please. We all would."),
            L(930, "terminus", "The Tram Driver, No. 7", "Terminus. I have checked, and there is nowhere after this. I have put the brake on for the first time since spring. Everybody got off. Nobody asked for a return."),
            L(990, "last", "E. Pell", "Everybody is here. The Duchess is hooked on. The whale has an end. I am holding a rope, next to you, in the wrong hat. I have written a great many letters to say that things could not be done. This is the last one, and it says pull."),
            L(AfterEnd, "end", "E. Pell, 14 Tram Street", "Under \"reason\", I should now like to put: so that somebody could come home. The kettle is on. Your bucket is on the hook by the door. There is a pond where you threw the last of it, and a fish, who has been given a form. He says take your time."),
        };

        static Find F(int st, string id, string model, string name, string line) => new Find { Station = st, Id = id, Model = model, Name = name, Line = line };
        public static readonly Find[] Finds = {
            F(0, "f_boot", "find_boot", "A Left Boot", "Somebody has been hopping since the flood."),
            F(0, "f_vane", "tool_compass", "The Vane's Opinion", "A compass. It disagrees with the weathervane. They used to be married."),
            F(0, "f_egg", "basket", "A Gull's Savings", "Eleven teaspoons and a wedding ring. He says he was holding them for a friend."),
            F(1, "f_teacup", "find_teacup", "A Teacup, Full", "Still warm if you believe Mrs Tregear, and it is easier to."),
            F(1, "f_tinsel", "chest", "Next Year's Christmas", "Labelled \"this side up\". It was not."),
            F(1, "f_doll", "find_doll", "Susan", "She has seen things. She would rather not say in front of the crab."),
            F(2, "f_specs", "find_spectacles", "The Founder's Spectacles", "This explains the statue."),
            F(2, "f_hymn", "tool_book", "A Damp Hymnal", "Open at \"For Those in Peril\". A little late."),
            F(2, "f_plate", "bench", "A Reserved Bench", "The brass plate says \"Back in five minutes\"."),
            F(3, "f_kettle", "kettle", "Mr Pell's Kettle", "Exactly where he left it. It is the only thing in Lower Pell that is."),
            F(3, "f_ticket", "tool_map", "A Return Ticket", "To Tram Street, from Tram Street. Valid any day. Today, for instance."),
            F(3, "f_dentures", "find_dentures", "A Set of Teeth", "Found smiling."),
            F(4, "f_crate", "crate", "A Crate Marked \"Not Fish\"", "It was fish."),
            F(4, "f_clock", "find_clock", "The Harbour Clock", "Stopped at ten to four. The quay has been on its tea break ever since."),
            F(4, "f_keys", "tool_key", "The Harbour Master's Keys", "One opens the harbour. It had been open for some time."),
            F(5, "f_pot", "lobster_pot", "A Lobster Pot, Occupied", "He has done it up. There is a little lamp."),
            F(5, "f_bottle", "find_bottle", "A Ship in a Bottle", "In a shipwreck. In a bay. It goes on like this if you let it."),
            F(5, "f_anchor", "anchor", "Somebody's Anchor", "With a note: \"Do not lift. Holding harbour down.\""),
            F(6, "f_violin", "find_violin", "A Violin", "The seals have been taking turns. One of them is not bad."),
            F(6, "f_hat", "net_pile", "Forty Fathoms of Net", "It has caught one hat, which it is very proud of."),
            F(6, "f_letter", "letterbox_bottle", "A Letter to the Sea", "\"Give it back.\" No signature. Everybody has said they wrote it."),
            F(7, "f_skate", "find_skate", "An Ice Skate", "Seven hundred miles from any ice. Beautifully kept."),
            F(7, "f_pearl", "shell_giant", "A Pearl, Large", "The oyster would like it known that it was an accident."),
            F(7, "f_pin", "tool_hammer", "The Baker's Rolling Pin", "Initials, J.B. One bite. We have not asked whose."),
            F(8, "f_crown", "find_crown", "A Paper Crown, Gilded", "A king wore it to be rescued in. It had worked in the rehearsal."),
            F(8, "f_cannon", "cannon", "A Cannon with a Cork", "Fired once, in 1788, for a birthday. They missed."),
            F(8, "f_figure", "tool_medal", "A Medal for Swimming", "Awarded to the whole crew. Afterwards."),
            F(9, "f_gram", "find_gramophone", "The Party's Gramophone", "The record is still on. It is a waltz, and it has two minutes left."),
            F(9, "f_menu", "tool_book", "The Admiral's Menu", "Soup, fish, more fish, sudden fish."),
            F(9, "f_shoe", "piano", "Half a Piano", "The half with the tune in it."),
            F(10, "f_type", "find_typewriter", "A Typewriter", "The last word on the page is \"however\"."),
            F(10, "f_lamp", "tool_lamp", "A Miner's Lamp", "Still lit. We looked for the miner. He had left a note to say he was fine."),
            F(10, "f_sign", "signpost", "A Signpost", "One arm says UP. The others have given it some thought and agree."),
            F(11, "f_pan", "kettle", "A Second Kettle", "Boils by itself down here. It thinks it has been promoted."),
            F(11, "f_umbrella", "tool_umbrella", "The Right Umbrella", "E.P. on the handle. He has been carrying the wrong one for thirty years."),
            F(11, "f_glass", "crystals", "A Window That Grew", "Sand, heat and three centuries. It looks out on nothing, very clearly."),
            F(12, "f_bowl", "fishbowl", "A Goldfish Bowl, Empty", "In the sea. Somebody, at some time, set something free."),
            F(12, "f_jar", "tool_moonjar", "A Jar of Old Moonlight", "Dated 1723. It is a little more yellow than the new sort."),
            F(12, "f_bell", "tool_bell", "The First Bell", "It rang when the water came. It has been trying to tell us which way."),
            F(13, "f_link", "tool_rope", "A Mended Link", "It broke, once. She mended it herself, in the dark, with her own patch."),
            F(13, "f_glove", "tool_gloves", "One Very Large Glove", "Worn right through at the palm."),
            F(13, "f_form", "pillar_box", "Three Hundred Years of Post", "All of it complaints, all addressed to the moon. Every one has been opened, and kept."),
        };
        public static Letter Letter(string id) { foreach (var l in Letters) if (l.Id == id) return l; return null; }
        public static Find Find(string id) { foreach (var f in Finds) if (f.Id == id) return f; return null; }
        public static bool HasFind(string id) => Find(id) != null;
    }
}
