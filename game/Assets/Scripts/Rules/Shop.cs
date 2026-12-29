// Everything that can be bought: tools, tricks of the hand, machines, town works and keepsakes. Text and prices only; Sim says what they do.
using System.Collections.Generic;

namespace Bail.Rules
{
    public static class Shop
    {
        static readonly string[] None = System.Array.Empty<string>();
        static Upgrade U(string id, Kind kind, int act, double at, double cost, string model, string name, string line, string effect, bool verb = false, string needs = null, string either = null, int max = 1, double growth = 1)
            => new Upgrade { Id = id, Kind = kind, Act = act, AtLevel = at, Cost = cost, Model = model, Name = name, Line = line, Effect = effect, Verb = verb, Needs = needs == null ? None : needs.Split(' '), Either = either, Max = max, Growth = growth };

        /// <summary>Vessels of the levelled "bucket" upgrade: the level each one arrives at, its name and how much more it holds than plain growth.</summary>
        public static readonly int[] TierAt = { 0, 4, 9, 15, 22, 31, 41, 53 };
        public static readonly string[] TierName = { "Tin Pail", "Coal Scuttle", "Milk Churn", "Tin Bath", "Half a Beer Barrel", "Church Bell", "Rowing Boat", "Swimming Pool" };
        public static readonly double[] TierMult = { 1, 1.5, 2.2, 3.2, 4.6, 7, 11, 18 };

        public static readonly Upgrade[] All = {
            // ---- the bucket itself
            U("bucket", Kind.Tool, 1, 0, 60, "pail0", "A Bigger Bucket", "The Board recommends a bucket of adequate size. It does not say adequate for what.", "Holds more with every size. At set sizes it becomes a new vessel altogether.", true, null, null, 120, 1.6),
            // ---- act 1, rooftops
            U("gloves", Kind.Hand, 1, 0, 130, "tool_gloves", "Rubber Gloves", "One left, one also left.", "You swing a fifth faster, by hand or by holding."),
            U("boots", Kind.Hand, 1, .8, 320, "tool_boots", "Boots with Opinions", "They will not be moved. This turns out to be useful.", "The clean spot in the middle of every mouth is much wider."),
            U("follow", Kind.Hand, 1, 2, 800, "tool_medal", "Follow-Through", "As taught to cricketers, and to nobody else for good reason.", "Flick as you let go: a full flick carries two thirds more water.", true),
            U("funnel", Kind.Tool, 1, 4, 1800, "tool_key", "The Copper Funnel", "The Board has seen the wall. The Board would prefer you aimed.", "The Board's mouth becomes a proper funnel and pays half as much again."),
            U("yoke", Kind.Hand, 1, 6, 4500, "tool_yoke", "Milkmaid's Yoke", "Two buckets are easier than one. Milkmaids kept quiet about it.", "You carry two buckets. Every throw sends two blobs.", true),
            U("scale", Kind.Hand, 1, 10, 14000, "tool_bell", "The Singing Bucket", "It does an octave and a half. After that it wants tea.", "Clean catches in a row climb a scale. Each step carries more, up to double.", true),
            U("spyglass", Kind.Tool, 1, 13, 2.5e5, "tool_spyglass", "Second-Hand Spyglass", "Everything looks closer. Some of it is.", "Lost things come up in the bucket twice as often."),
            U("skim", Kind.Hand, 1, 18, 5.7e5, "tool_shell", "The Flat Throw", "A good stone skips six times. A good bucket should not, but there we are.", "Throw low and the water skips off the sea, picking up more at every bounce.", true),
            U("net", Kind.Tool, 1, 21, 1.1e6, "tool_net", "Shrimping Net", "The shrimp have been told it is nothing personal.", "Now and then a bucket comes up full of supper, and the quay buys it."),
            // ---- act 2, streets
            U("seeds", Kind.Town, 2, 28, 1.6e6, "tool_seeds", "One Packet of Seeds", "Assorted. The packet had been wet for some time.", "The Gardens grow twice as fast."),
            U("longarm", Kind.Hand, 2, 29, 2.4e6, "tool_hook", "The Long Arm", "A boathook, a ladle and a grudge.", "You throw half as far again, and distance pays double.", true),
            U("heavy", Kind.Hand, 2, 30, 3.4e6, "tool_hammer", "The Heavy Hand", "Slow is smooth. Smooth is wet.", "Buckets hold twice as much and take a third longer to swing. Instead of Quick Wrists.", true, null, "quick"),
            U("quick", Kind.Hand, 2, 30, 3.4e6, "tool_pennant", "Quick Wrists", "She used to deal cards on the Bristol packet.", "You swing in two thirds of the time. Instead of The Heavy Hand.", true, null, "heavy"),
            U("line", Kind.Town, 2, 32, 5.5e6, "tool_whistle", "The Brigade Line", "Blow once for buckets. Blow twice for biscuits.", "Two neighbours stand beside you and throw whenever you do.", true),
            U("urn", Kind.Town, 2, 35, 3.8e6, "tool_teapot", "The Tea Urn", "Forty cups. Forty-one if nobody asks.", "The brigade bails twice as fast."),
            U("meniscus", Kind.Hand, 2, 38, 1.1e7, "tool_book", "On the Meniscus", "A slim volume about filling things slightly too full.", "A bucket filled right to the brim carries two fifths more.", true),
            U("shaft", Kind.Machine, 2, 40, 1.3e7, "tool_rope", "The Common Shaft", "One belt joins everything. Mind your scarf.", "Every machine runs a tenth faster for each other machine beside it."),
            U("homes", Kind.Town, 2, 43, 1.1e7, "tool_key", "A Drawer Full of Door Keys", "None are labelled. People have started trying them.", "Half as many people again move back in."),
            // ---- act 3, harbour floor
            U("permit", Kind.Tool, 3, 48, 8.7e7, "tool_umbrella", "Permit for Weather", "Form 9b. Under \"type of weather\", somebody has written \"yes\".", "A full sky can be let go as a squall: a waterspout that drinks the sea while you steer it.", true),
            U("oil", Kind.Machine, 3, 51, 4.8e7, "tool_lamp", "Best Lamp Oil", "The machines are not lamps. They have not noticed.", "All machines work twice as fast."),
            U("drains", Kind.Town, 3, 55, 2.6e8, "tool_tongs", "Storm Drains", "The original drains, unblocked. We will not list what with.", "Spills run away properly: a miss is worth nearly a catch.", true),
            U("union", Kind.Town, 3, 60, 4.8e8, "tool_pennant", "The Bucket Union", "Demands were met. The demand was a flag.", "The brigade works twice as fast. Instead of Overtime.", false, null, "overtime"),
            U("overtime", Kind.Machine, 3, 60, 4.8e8, "tool_hourglass", "Overtime", "The boilers have agreed. Nobody asked the neighbours.", "Machines work half as fast again. Instead of The Bucket Union.", false, null, "union"),
            U("kite", Kind.Tool, 3, 66, 1.3e9, "tool_pennant", "Storm Kite", "It has a key on the string. It is the key to the pantry.", "Clouds last three times as long before they blow away."),
            U("frost", Kind.Hand, 3, 75, 1.2e9, "tool_moonjar", "The Frost Pail", "Kept beside the moon overnight. Do not lick.", "You throw blocks of ice. They slide in, so near misses count as catches. Instead of The Kettle Pail.", true, null, "steam"),
            U("steam", Kind.Hand, 3, 75, 1.2e9, "tool_teapot", "The Kettle Pail", "Whistles when it is ready, and also when it is not.", "Every throw steams: half of it fills the sky as well, wherever it lands. Instead of The Frost Pail.", true, null, "frost"),
            U("magnet", Kind.Tool, 3, 90, 2.9e10, "tool_compass", "The Magnet Pail", "It points north, and at anything the Navy dropped.", "Every dozen throws it brings up a great lump of scrap, and the Board pays by weight.", true),
            U("choir", Kind.Town, 3, 105, 1.8e10, "tool_book", "Hymns for Bailing", "All forty verses rhyme with \"bucket\". Not all of them should.", "A clean catch sets the brigade singing. While they sing they work twice as fast.", true),
            U("rudder", Kind.Tool, 3, 120, 9.0e10, "tool_compass", "Rudder for a Waterspout", "The makers are not responsible for where you go.", "Squalls answer the helm: steering well counts for twice as much.", true, "permit"),
            // ---- act 4, the fleet
            U("whale", Kind.Tool, 4, 140, 5.9e10, "tool_shell", "The Whale's Telephone", "It is a shell. She picks up on the third ring.", "Call the whale. She swallows a very large piece of sea and puts it where you ask.", true),
            U("levy", Kind.Town, 4, 155, 3.7e11, "tool_medal", "Market Day", "There is a queue. Nobody knows what for. It is a good sign.", "Everyone living in the drained town is worth twice as much to the Board."),
            U("stokers", Kind.Machine, 4, 170, 2.6e11, "tool_whistle", "Stokers", "They were promised a dry job. They said it was warm, which is nearly the same.", "People look after the machines: the more people, the faster they run."),
            U("song", Kind.Tool, 4, 190, 1.2e13, "tool_horn", "A Song She Likes", "Slow, low and about krill.", "The whale comes back in half the time. Instead of A Proper Lunch.", false, "whale", "lunch"),
            U("lunch", Kind.Tool, 4, 190, 1.2e13, "tool_net", "A Proper Lunch", "Eleven tons. She said she was only peckish.", "The whale swallows twice as much. Instead of A Song She Likes.", false, "whale", "song"),
            U("relay", Kind.Machine, 4, 215, 5.5e13, "tool_lamp", "Mirror Relay", "A row of mirrors, each looking at the next with suspicion.", "Sunlight reaches the mirrors at night and in the trench. They never dim again."),
            U("slippers", Kind.Machine, 4, 240, 1.4e14, "tool_boots", "Her Grace's Good Slippers", "The Duchess prefers to be kicked by somebody properly dressed.", "A kick or a priming lasts three times as long, on every machine.", true),
            U("spout", Kind.Tool, 4, 280, 7.1e14, "tool_umbrella", "The Whale's Second Spout", "She has had it all along. She was waiting to be asked.", "The whale spouts twice: once at the mouth you asked for, once into the sky.", true, "whale"),
            U("barometer", Kind.Tool, 4, 320, 8.1e14, "tool_hourglass", "The Admiral's Barometer", "Stuck on \"interesting\" since the evening of the party.", "The wind can blow half as hard again."),
            // ---- act 5, the trench
            U("glass", Kind.Tool, 5, 400, 5.6e16, "tool_spyglass", "The Burning Glass", "Not for ants.", "Bring down a beam of real sunlight. Hold it on the water and the sea boils off into the sky.", true),
            U("steady", Kind.Hand, 5, 430, 2.4e17, "tool_boots", "A Steady Nerve", "You could hear a pin drop. It took nineteen minutes to land.", "Your scale survives an ordinary catch. Only a miss breaks it. Instead of A Sunday Arm.", false, "scale", "sunday"),
            U("sunday", Kind.Hand, 5, 430, 4.3e17, "tool_rope", "A Sunday Arm", "No aim, no regrets.", "A full flick carries twice as much again. Clean catches no longer pay extra. Instead of A Steady Nerve.", true, "follow", "steady"),
            U("lens", Kind.Tool, 5, 500, 6.9e19, "tool_lamp", "The Lighthouse Lens", "The keeper says he can spare it. There is not much left to warn.", "The beam burns twice as long and wakes the lamps of the deep quicker. Each lamp awake makes everything flow a little faster.", true, "glass"),
            U("siding", Kind.Town, 5, 600, 1.5e22, "tool_map", "The Number Seven, Extended", "It terminates at the bottom of the sea. Please take your belongings.", "The tram runs to the trench. The brigade works three times as fast."),
            U("echo", Kind.Hand, 5, 700, 4.4e23, "tool_horn", "The Echo", "It arrives a moment after you do, and is slightly better at it.", "Every clean catch lands again in the other two mouths, at half strength.", true),
            U("chainhook", Kind.Machine, 5, 800, 2.3e23, "tool_hook", "A Hook for Her Chain", "It fits. It has been waiting for somebody to notice the other end.", "Machines borrow a little of the moon's pull and work three times as fast.", true),
            // ---- pontoons
            U("pontoon", Kind.Machine, 1, 8, 2600, "tool_rope", "Another Pontoon", "Four barrels and a door. Whose door is being looked into.", "Room for one more machine.", true, null, null, 5, 60),

            // ---- keepsakes, bought with flotsam
            U("k_sea", Kind.Keepsake, 1, 0, 2, "tool_shell", "The Sea Remembers", "Hold it to your ear. It says \"oh, you again\".", "Water you have drained before goes three times faster still.", true),
            U("k_raft", Kind.Keepsake, 1, 0, 3, "tool_rope", "A Raft Kept Dry", "Somebody had the sense to tie it to the weathervane.", "After a high tide you start with the raft out and a coal scuttle in your hand."),
            U("k_night", Kind.Keepsake, 1, 0, 3, "tool_lamp", "The Night Shift", "They bring their own sandwiches.", "Time away counts in full for twelve hours instead of eight, and the buckets keep going too."),
            U("k_habit", Kind.Keepsake, 1, 0, 5, "tool_gloves", "Force of Habit", "You were asleep for that last one.", "Holding always lands clean.", true),
            U("k_pump", Kind.Keepsake, 1, 0, 6, "tool_hammer", "The Pump Left Running", "It has been going the whole time. It would like a word.", "Every machine you have ever owned is still there after a high tide, at level ten.", true),
            U("k_steward", Kind.Keepsake, 1, 0, 8, "tool_key", "The Steward", "He says \"very good\" in a way that means it is not.", "Buys machine levels for you whenever they are cheap.", true),
            U("k_sluice", Kind.Keepsake, 1, 0, 8, "tool_compass", "A Thoughtful Sluice", "It has read the manual, which makes one of you.", "The gates look after themselves, if you let them.", true),
            U("k_post", Kind.Keepsake, 1, 0, 10, "tool_umbrella", "Return to Sender", "Everything the sea ever took, marked \"not known at this address\".", "High tides leave half as much flotsam again."),
            U("k_cooper", Kind.Keepsake, 1, 0, 12, "tool_hook", "The Cooper's Apprentice", "Twelve years old. Unstoppable.", "Buys bigger buckets for you whenever they are cheap.", true),
            U("k_jar", Kind.Keepsake, 1, 0, 14, "tool_moonjar", "Moonlight in a Jar", "Screw the lid on tight. She counts them.", "Squalls, the whale and the beam are ready twice as often."),
            U("k_ladder", Kind.Keepsake, 1, 0, 16, "tool_pennant", "The Moon Leaves a Ladder", "Every rung is wet. It is the thought that counts.", "A high tide only comes back in part: you start a fifth of the way down.", true),
            U("k_museum", Kind.Keepsake, 1, 0, 18, "tool_spyglass", "The Lower Pell Museum", "Open Tuesdays. Please do not touch the boot.", "Every lost thing you have found makes everything flow faster."),
            U("k_roof", Kind.Keepsake, 1, 0, 22, "tool_teapot", "Tea on the Roofs", "High tide is now a social occasion.", "The brigade works three times as fast, and half of them turn up with a friend."),
            U("k_wind", Kind.Keepsake, 1, 0, 26, "tool_horn", "Second Wind", "Found in a biscuit tin. It had been a very quiet biscuit tin.", "The wind never drops below half."),
            U("k_link", Kind.Keepsake, 1, 0, 34, "tool_medal", "A Link of Her Chain", "Small. It must have come from her end.", "Everything flows three times as fast."),
            U("k_hand", Kind.Keepsake, 1, 0, 50, "tool_bell", "Her Other Hand", "She has been holding on with only the one.", "Everything flows four times as fast, and the moon pulls harder when you do.", true),
        };

        public static readonly MachineDef[] Machines = {
            new MachineDef { Id = "pump_hand", Name = "Hand Pump", Act = 1, Cost = 1100, Growth = 1.13, Rate = 3, Model = "pump_hand", Line = "Squeaks in F. Everything else in the harbour has had to tune to it.", Trait = "Steady. Asks for nothing. Give it a kick for a burst." },
            new MachineDef { Id = "siphon", Name = "Siphon", Act = 2, Cost = 2.7e6, Growth = 1.135, Rate = 300, Model = "siphon", Line = "Nobody on the Board can explain it, so nobody has forbidden it.", Trait = "The farther you lay the hose, the harder it pulls." },
            new MachineDef { Id = "screw_wind", Name = "Wind Screw", Act = 3, Cost = 8.3e7, Growth = 1.14, Rate = 2200, Model = "screw_wind", Line = "Invented by a Greek, sewn by a sailmaker, mended by you.", Trait = "Feels the wind twice. A full sky makes it fly." },
            new MachineDef { Id = "duchess", Name = "The Duchess", Act = 3, Cost = 1.5e9, Growth = 1.145, Rate = 10000, Model = "duchess", Line = "Forty tons of beam engine. Responds only to being kicked.", Trait = "Kick her and she runs at four times the speed." },
            new MachineDef { Id = "mirror", Name = "Seven Mirrors", Act = 4, Cost = 1.1e11, Growth = 1.15, Rate = 3.6e5, Model = "mirror", Line = "From the ballroom of the Admiral. They still show the wrong people.", Trait = "Boils the sea straight into the sky. Dim at night and in the trench without a relay." },
            new MachineDef { Id = "bilge", Name = "The Admiral's Bilge", Act = 4, Cost = 6.0e14, Growth = 1.155, Rate = 6.8e6, Model = "bilge", Line = "Her engine is still warm. We have decided not to ask.", Trait = "Enormous. Pulls hardest when the sea is deep." },
            new MachineDef { Id = "bellows", Name = "The Bellows", Act = 5, Cost = 6.3e16, Growth = 1.16, Rate = 8.0e8, Model = "bellows", Line = "Leather, whale rib and patience. The rib was a gift.", Trait = "Doubles the machines on either side of it." },
        };

        static Dictionary<string, Upgrade> byId; static Dictionary<string, MachineDef> machById;
        public static Upgrade Find(string id) { if (byId == null) { var d = new Dictionary<string, Upgrade>(); foreach (var u in All) d[u.Id] = u; byId = d; } return id != null && byId.TryGetValue(id, out var v) ? v : null; }
        public static MachineDef Machine(string id) { if (machById == null) { var d = new Dictionary<string, MachineDef>(); foreach (var u in Machines) d[u.Id] = u; machById = d; } return id != null && machById.TryGetValue(id, out var v) ? v : null; }

        public static readonly StationDef[] Stations = {
            St(0, 1, "The Weathervane", 0, 18), St(1, 1, "Chimney Row", 18, 28), St(2, 2, "Cathedral Square", 28, 38), St(3, 2, "Tram Street", 38, 48), St(4, 3, "The Quay", 48, 60), St(5, 3, "The Harbour Floor", 60, 90), St(6, 3, "The Kelp Forest", 90, 140),
            St(7, 4, "The Shelf", 140, 200), St(8, 4, "The Fleet", 200, 280), St(9, 4, "The Admiral", 280, 400), St(10, 5, "The Lip", 400, 550), St(11, 5, "The Smokers", 550, 700), St(12, 5, "The Lamp Garden", 700, 850), St(13, 5, "The Plug", 850, 1000) };
        static StationDef St(int id, int act, string name, double from, double to) => new StationDef { Id = id, Act = act, Name = name, From = from, To = to };

        /// <summary>Endless mode: one odd rule per go, in this order, round and round.</summary>
        public static readonly string[,] Odd = {
            { "near", "The Moon Sits Close", "She has pulled up a chair. Everything you throw goes twice as far and carries half as much again." },
            { "hands", "Boiler Holiday", "The machines are at the seaside, which is unfortunate. Machines work at a third. Your own hands are worth six." },
            { "wash", "Wash Day", "Everybody wants water. The Gardens take in four times as much. The Board pays half." },
            { "gale", "Gale Warning", "The wind never stops. Machines love it. A miss counts for nothing." },
            { "thick", "Thick Water", "It has the consistency of soup. Every metre takes twice the water. The Board pays triple." },
            { "choirs", "Everyone's Birthday", "The brigade works five times as fast, on cake. The machines have been told to keep it down." },
            { "bells", "Bells Only", "Clean catches count for three. Anything else counts for half. The neighbours have been warned." },
        };
    }
}
