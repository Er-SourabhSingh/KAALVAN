namespace Kaalvan.Gameplay.People
{
    public enum Duty { Headman, Witness, Reaper, Water, OldMan, Grinder, Store }

    /// <summary>What has just happened and is worth a word.</summary>
    public enum News { None, Shot, DeadAnimal, Meat, Hungry }

    /// <summary>What the people of Pali say (SPEC-27, section 3). All of it is invented and waits for the Kumaoni reader.</summary>
    public static class Talk
    {
        private const float Afraid = 40f;

        public static string Title(Duty d) => d switch { Duty.Headman => "Headman", Duty.Witness => "Basanti", Duty.Reaper => "Reaper", Duty.Water => "Water carrier", Duty.OldMan => "Old man", Duty.Grinder => "Grinder", _ => "Storeman" };

        public static string[] Lines(Duty d, bool tigressGone, float fear)
        {
            if (tigressGone) return After(d);
            return fear >= Afraid ? InFear(d) : Calmer(d);
        }

        public static string Answer(News news, Duty d) => news switch
        {
            News.Shot => d == Duty.OldMan ? "My ears are old, Sahib, but that I heard." : "Was that your gun, Sahib? My heart stopped.",
            News.DeadAnimal => "That animal was somebody's milk and somebody's field, Sahib.",
            News.Meat => d == Duty.Headman ? "Tonight every house eats. We shall not forget it." : "You shared your meat with us. Sit, Sahib, sit.",
            News.Hungry => "You are pale, Sahib. Eat something. The storeman has bread, and the spring is on the west side.",
            _ => null
        };

        private static string[] InFear(Duty d) => d switch
        {
            Duty.Headman => new[] { "Stay where we can see you, Sahib.", "Fifty of us, and not one has slept." },
            Duty.Witness => new[] { "I still hear her call, Sahib. I do not go near the trees.", "Do not turn your back to the forest." },
            Duty.Reaper => new[] { "We cut fast. Our eyes are on the trees, not on the wheat.", "If you go, we go.", "Another week and the grain falls out of the ear." },
            _ => new[] { "Speak softly, Sahib.", "She was on the road last night. We all heard her." }
        };

        private static string[] Calmer(Duty d) => d switch
        {
            Duty.Headman => new[] { "They are talking again. Do you hear it, Sahib?", "Bread first. Then we shall think about the tigress." },
            Duty.Witness => new[] { "I shall show you the place. Not today.", "The oak still has the broken branch." },
            Duty.Reaper => new[] { "My back hurts, and I am glad of it.", "Five fields! My father never cut five in a day." },
            Duty.Water => new[] { "This is the first water I carry without running." },
            Duty.OldMan => new[] { "I am too old for her. All bones.", "Before her there was one in Nepal, they say. The same one." },
            _ => new[] { "The mill stone turns again." }
        };

        private static string[] After(Duty d) => d switch
        {
            Duty.Headman => new[] { "Pali is loud again. I complain about it, and I am happy.", "If you have time, there is always work.", "The boys from Dhunaghat ask if you are really the one. I say: ask his boots." },
            Duty.Witness => new[] { "I go to the oaks again for leaves. Never alone, but I go.", "My sister's voice came back, did you know?", "Rain by the evening. My knees say so." },
            Duty.Reaper => new[] { "The bears take the maize, the deer take the wheat, and we take what is left.", "Good rain this year. The ears are heavy.", "Stand by the field one morning, Sahib. We cut better when you look.", "Ghooral come down to the grass in the east before the sun is high." },
            Duty.Water => new[] { "The spring never dries, not even in June.", "Drink, Sahib. It is cold enough to hurt your teeth.", "Forty steps with the pot, and not a drop lost." },
            Duty.OldMan => new[] { "Sit by the fire. A cold man tells no stories.", "When I was a boy a leopard slept on my roof. We were both surprised.", "A barking deer does not lie. If it barks at the bushes, look at the bushes.", "Four hundred and thirty-six, the Government counted. I knew some of the names." },
            Duty.Grinder => new[] { "Flour for eight houses. My arms know every one of them.", "Bring me barley and I give you flour. Bring me news and I give you tea." },
            _ => new[] { "Two cartridges, four annas. In Naini Tal you would pay the same and walk for a week.", "Bread is fresh. The shotgun is not." }
        };

        /// <summary>Short talks between two people, line by line.</summary>
        public static string[][] Chats(bool tigressGone, float fear) => tigressGone ? AfterChats : fear >= Afraid ? FearChats : CalmChats;

        private static readonly string[][] AfterChats =
        {
            new[] { "Did you count the goats?", "Twice. Eight, and then seven.", "Then count a third time.", "Then it will be nine." },
            new[] { "Your brother comes from Lohaghat?", "On Friday, if the mule agrees.", "And if it does not?", "Then on Saturday, with a stick." },
            new[] { "The dog barked all night.", "A leopard?", "The moon, I think." },
            new[] { "The wall of the third field is down again.", "The water does it.", "The water, and your cousin's buffalo." },
            new[] { "You put too much salt.", "You eat too much bread.", "Because of the salt." },
            new[] { "Kafal is ripe on the upper path.", "And who has eaten it all?", "Monkeys.", "Monkeys with red hands like yours?" },
            new[] { "I dreamt of her again.", "She is dead. We all touched her.", "I know. She knew it too, in the dream." }
        };
        private static readonly string[][] FearChats =
        {
            new[] { "Did you hear it?", "Hear what?", "Nothing. That is what I mean." },
            new[] { "Look at the trees while I cut.", "And who looks behind me?", "The Sahib." },
            new[] { "How much flour have you left?", "Two days.", "We have one. Come to us after that." }
        };
        private static readonly string[][] CalmChats =
        {
            new[] { "Is that you laughing?", "I had forgotten how loud I am." },
            new[] { "Tomorrow the threshing floor.", "Tomorrow! You said tomorrow. Did you hear yourself?" },
            new[] { "He is young, this Sahib.", "He stood there the whole day.", "Yes. He was afraid too. I saw his hands." }
        };
    }
}
