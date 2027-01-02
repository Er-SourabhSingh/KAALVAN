using System;
using Kaalvan.Gameplay.Gorge;
using Kaalvan.Gameplay.Signs;
using UnityEngine;

namespace Kaalvan.App
{
    public enum Area { Pali, Gorge, Hunt, Valley }
    public enum Do { Go, Look, Talk, Stay, Shoot, Card, Spot, Order }

    /// <summary>One thing to do in a told mission.</summary>
    public sealed class Beat
    {
        public Do What;
        public Vector2 At;
        public float Within = 5f, Seconds, Pressure = 0.12f;
        public string Task = "", Who;
        public string[] Words = { };
        /// <summary>What lies there (SPEC-30).</summary>
        public Sign Sign;
        public Beat Shows(Sign sign) { Sign = sign; return this; }
        /// <summary>For Order: a word of help for each thing that should come next.</summary>
        public string[] Hints = { };
        public bool Growl;
        /// <summary>After this the companion stays behind.</summary>
        public bool Leaves;
        public Beat Stays() { Leaves = true; return this; }
    }

    public sealed class Actor
    {
        public string Kind, Id;
        public Vector2 At;
        /// <summary>He walks with the player.</summary>
        public bool Comes;
    }

    /// <summary>
    /// A mission that is told in simple steps: walk, look, listen, wait (SPEC-28). Events follow the chapter; all words are ours.
    /// Places: in Pali the village frame; in the gorge metres along the forest path and metres to its right; for the hunt the map.
    /// </summary>
    public sealed class Tale
    {
        /// <summary>A mission that is played in two places has two tales with the same number.</summary>
        public int Number, Part, Ghooral, Cartridges = 6;
        /// <summary>He carries the old Martini-Henry instead of his own rifle.</summary>
        public bool Martini;
        public Area Area;
        public float Fear = 60f;
        public bool Night, DeadTigress;
        public Vector2 Start;
        public string Opening, Ending;
        public Actor[] Cast = { };
        public Beat[] Beats;
    }

    public static class Tales
    {
        private static Vector2 P(float a, float b) => new Vector2(a, b);
        private static Beat Go(float a, float b, string task, params string[] say) => new Beat { What = Do.Go, At = P(a, b), Task = task, Words = say };
        private static Beat Look(float a, float b, string task, params string[] say) => new Beat { What = Do.Look, At = P(a, b), Task = task, Words = say };
        private static Beat Talk(string who, string task, params string[] lines) => new Beat { What = Do.Talk, Who = who, Task = task, Words = lines };
        private static Beat Stay(float a, float b, float seconds, float pressure, string task, params string[] say) => new Beat { What = Do.Stay, At = P(a, b), Seconds = seconds, Pressure = pressure, Within = 7f, Task = task, Words = say };
        private static Beat Card(string text) => new Beat { What = Do.Card, Words = new[] { text } };
        private static Actor Man(string kind, string id, float a, float b, bool comes = false) => new Actor { Kind = kind, Id = id, At = P(a, b), Comes = comes };

        public static Tale Of(int number, int part = 0) => Array.Find(All, t => t.Number == number && t.Part == part);

        public static readonly Tale[] All =
        {
            new Tale
            {
                Number = 0, Area = Area.Gorge, Start = P(0f, 0f), Fear = 0f,
                Opening = "A Promise\n\nFour years ago, at a camp in Malani, you first heard of her:\na tigress who had come over from Nepal after killing two hundred people.\n\nIt is 1907. She is still alive.\nThe Government has tried rewards, paid hunters and soldiers.\nNow the Deputy Commissioner in Naini Tal has asked you.",
                Cast = new[] { Man("Tahsildar", "Clerk", 34f, 2f), Man("Mohan", "Runner", 92f, 1.5f) },
                Beats = new[]
                {
                    Go(18f, 0f, "Walk along the forest path and think it over", "You have never hunted a man-eater. Nobody would blame you for saying no."),
                    Talk("Clerk", "Talk to the clerk of the Deputy Commissioner", "The Deputy Commissioner waits for your answer, Mr Corbett.", ">Tell him yes. On two conditions.", ">First: all rewards are cancelled. I shall not be paid for this.", ">Second: every other hunter leaves the forest.", "He will agree. He has nobody else to ask."),
                    Look(60f, 3f, "Look at the map of the deaths", "A cross for every death. Four years of crosses, and no two in the same place on the same day."),
                    Card("A week later"),
                    Talk("Runner", "A runner waits further on. Hear him", "Sahib! From Pali. Two days and two nights I ran.", "A woman. Up in an oak, cutting leaves.", "They sit behind their doors now. Nobody dares to fetch water.", ">Then we start tomorrow.")
                },
                Ending = "No reward, and no other guns in the forest.\nThat was the promise."
            },
            new Tale
            {
                Number = 1, Area = Area.Gorge, Start = P(-20f, 0f), Fear = 0f,
                Opening = "Four Marches\n\nWith six men from Naini Tal you walk towards Pali:\nDhari, Mornaula, Devidhura, and the last road.",
                Cast = new[] { Man("Bir", "Bir", -22f, 1.5f, true), Man("Ganga", "Ganga", -24f, -1.5f, true), Man("Mohan", "Mohan", -26f, 1f, true), Man("Kishan", "Traveller", 60f, 2f) },
                Beats = new[]
                {
                    Go(15f, 0f, "First march: seventeen miles to Dhari", "Bir: Seventeen miles, and my feet say twenty."),
                    Card("Breakfast at Mornaula. Night at Devidhura."),
                    Talk("Bir", "Speak with your men", "They sang on the road yesterday.", ">And today?", "After Devidhura nobody sings, Sahib."),
                    Talk("Traveller", "Ask the man on the road", "Pali? Turn round, Sahib.", "She walks on this road at night. They hear her.", "If you must go, be behind a door before the sun is."),
                    Go(100f, 0f, "Last march. Keep your men together", "No smoke over the houses. No dog barks.")
                },
                Ending = "You reach Pali five days after the death.\nThe village has some fifty people. Not one of them is to be seen."
            },
            new Tale
            {
                Number = 2, Area = Area.Pali, Start = P(-30f, 0f), Fear = 92f, Night = true, Cartridges = 6,
                Opening = "The Road by Moonlight\n\nThe people say that she walks along this road at night and calls.\nThe moon is nearly full.\nYou have told your men that you will sit by the road until morning.",
                Beats = new[]
                {
                    Go(-8f, 0f, "Bring your men to the empty house", "The door closes behind them. You hear the bar fall."),
                    Go(-58f, 1f, "Go to the tree by the road", "It was easy to say in daylight."),
                    Stay(-58f, 1f, 42f, 0.75f, "Stay by the tree and watch the road", "Every bush has come nearer since you sat down.", "Something moves. It is the shadow of a branch.", "Your teeth knock together. You are glad that nobody can hear it.", "A barking deer calls, far below.", "The moon goes down behind the hill. Now you see nothing at all."),
                    Card("At first light your men find you asleep against the tree.\n\nNothing came.")
                },
                Ending = "You had chosen this yourself.\nIn the night you could no longer remember why."
            },
            new Tale
            {
                Number = 4, Area = Area.Valley, Start = Valley.Start, Ghooral = 3, Cartridges = 8, Martini = true,
                Opening = "Meat and Trust\n\nThe wheat is in. But the people have had no meat for weeks,\nand they still do not believe that a young man with a gun can help them.\n\nTwo men will show you where the ghooral feed.\nFor this you have borrowed an old Martini-Henry. It kicks like a mule,\nholds one cartridge at a time, and shoots straight.",
                Cast = new[] { Man("Mohan", "Guide", -208f, -451f, true), Man("Ganga", "Ganga", -207f, -447f, true) },
                Beats = new[]
                {
                    Talk("Guide", "Talk to the guide", "Down there stands a pine, Sahib. From the pine one sees the other side.", "It is far for a gun. Very far.", ">Then I must shoot well."),
                    Go(Valley.Pine.x + 1.5f, Valley.Pine.y, "Climb down to the pine", "Guide: Quietly now. They have good eyes."),
                    new Beat { What = Do.Spot, At = Valley.Grass, Seconds = 14f, Task = "Find the ghooral on the other side of the valley", Words = new[] { "You see them before he can lift his hand. He looks at you differently now.", "Guide: There, Sahib. On the steep grass, over the valley." } },
                    new Beat { What = Do.Shoot, At = Valley.Grass, Task = "Lie down by the pine and shoot three ghooral", Words = new[] { "Two hundred yards. Lie down, and let the rifle rest.", "One! Did you see it? One!", "Two! From here!", "Three. Three! Nobody will believe us." } },
                    Card("The men run down into the valley and up the other side,\nand one of them sings. Nobody has sung here for a long time.")
                },
                Ending = "Three cartridges would have been enough for a better man, you think.\nThe men who carry the meat think something else."
            },
            new Tale
            {
                Number = 4, Part = 1, Area = Area.Pali, Start = P(-30f, 0f), Fear = 40f,
                Opening = "You walk back to Pali behind the men.\n\nThey walk faster than you, and the story walks faster than they do.",
                Cast = new[] { Man("Mohan", "Guide", 12f, 2.6f), Man("Kishan", "A neighbour", 13.6f, 3.4f) },
                Beats = new[]
                {
                    Go(9f, 0f, "Go back to Pali with the meat", "In the yard the distance is already a mile."),
                    Talk("A neighbour", "Listen to the neighbours", "He did not even aim, they say. The bullet found its own way.", ">I aimed for a long time.", "And they fell down one after the other, and rolled to his feet!", ">They did not.", "You are too modest, Sahib."),
                    Talk("Headman", "Talk to the headman", "They say you shot over a whole valley, Sahib. With your eyes closed.", ">It was two hundred yards.", "Do not tell them. Let them eat and be brave for one evening.", "Tomorrow two men will take you to the ravine.")
                },
                Ending = "That evening doors stand open that were barred for a week."
            },
            new Tale
            {
                Number = 5, Area = Area.Pali, Start = P(4f, -46f), Fear = 45f,
                Opening = "What the Ravine Says\n\nTwo men walk with you to the oak where it happened.\nThe women have told you what they saw.\nNow you want to hear it from the ground.",
                Cast = new[] { Man("Mohan", "Guide", 6f, -48f, true), Man("Ganga", "Brother", 2f, -47f, true) },
                Beats = new[]
                {
                    Go(18f, -56f, "Go down to the oaks", "Guide: Here, Sahib. We go no further."),
                    Look(24f, -62f, "Look at the broken branch", "A fresh break. She was standing on this branch, with one foot low.").Shows(Sign.Branch),
                    Look(27.5f, -59f, "Look at the stone below the oak", "A dark stain, long dry. It was over before she could cry out.").Shows(Sign.BloodStone),
                    Look(31f, -64f, "Look at the soft earth by the ravine", "A pug mark, clear as a seal. A tigress, and a little past her best years.").Shows(Sign.ClearPrint),
                    Look(37f, -70f, "Look at the stones", "She lay here a long time and waited. The woman could not have seen her.").Shows(Sign.Lair),
                    Look(28f, -76f, "Follow the marks into the ravine", "Something was dragged. Then it was carried.").Shows(Sign.Drag),
                    Look(16f, -78f, "Search at the bottom", "A piece of dark cloth. You fold it, and you do not call the others at once.").Shows(Sign.Cloth),
                    new Beat
                    {
                        What = Do.Order, At = P(16f, -78f), Task = "What happened here? Put the signs in order",
                        Words = new[] { "She lay by the stones and waited", "She crept over the soft earth", "The branch broke", "The stone was stained", "A load was dragged, then carried", "The cloth was left at the bottom" },
                        Hints = new[]
                        {
                            "Before anything else, she needed patience.", "From the stones to the oak she left one clear print.", "The woman stood in the oak, with one foot low.",
                            "Under the broken branch lies a stone.", "She did not stay under the oak.", "One thing is left, at the very end of the trail."
                        }
                    },
                    Talk("Brother", "Give the cloth to her brother", "Anything, Sahib. Even a little. She must reach the river.", ">It is hers. I am sorry.", "Then we can light the fire.")
                },
                Ending = "Eyes can be wrong. The ground is not.\nIt was a tigress, alone, and she has done this many times."
            },
            new Tale
            {
                Number = 6, Area = Area.Pali, Start = P(10f, 18f), Fear = 45f,
                Opening = "The Woman Who Lost Her Voice\n\nThere is one house where nobody has spoken to you.\nThe headman asks you to go there.",
                Cast = new[] { Man("Parvati", "The silent woman", 24f, 31.5f), Man("Bir", "Her husband", 26.5f, 31f) },
                Beats = new[]
                {
                    Go(18f, 30f, "Climb to the upper houses", "A woman stands by the wall. She looks at you, and not at you."),
                    Talk("Her husband", "Talk to her husband", "A year ago they cut grass together, she and her sister.", "The tigress took the sister. And my wife ran after them. With a sickle.", "She ran, and she shouted: take me, let her go.", "The tigress turned round once. Since that day my wife has not said a word."),
                    Talk("The silent woman", "Talk to her", "...", ">I shall come back when it is over. I promise you.", "*She puts her hands together.")
                },
                Ending = "You had come to Pali for the Government.\nFrom this day on you stay for another reason."
            },
            new Tale
            {
                Number = 7, Area = Area.Pali, Start = P(-4f, -44f), Fear = 55f,
                Opening = "Three Days\n\nFrom sunrise to sunset you search the forest round Pali.\nYou do not know this country, and she does.",
                Beats = new[]
                {
                    Look(30f, -70f, "Day one: search the oaks below the fields", "Old marks. Rain has been in them."),
                    Card("Day two"),
                    Look(-50f, 40f, "Day two: search the slope in the north-west", "Pheasants burst out of the bush under your feet. It takes some time before you can walk again."),
                    Card("Day three"),
                    Look(80f, -20f, "Day three: search the ridge in the east", "Nothing. One animal, in a whole country."),
                    Go(9f, 0f, "Go back to the village", "Nobody asks. They see it in your face."),
                    Talk("Headman", "Talk to the headman", "She has gone, Sahib. That is how she is. Two days here, and then twenty miles.", ">Where to?", "To Champawat. The road is empty since they heard of it.", ">Then I go to Champawat.")
                },
                Ending = "Three days, and not one fresh mark.\nShe has left Pali. You follow."
            },
            new Tale
            {
                Number = 8, Area = Area.Gorge, Start = P(-30f, 0f), Fear = 0f,
                Opening = "Twenty Men\n\nFifteen miles to Champawat.\nEight men set out with you. The road is not safe, and at every house more people join.\nIn the end there are thirty.",
                Cast = new[] { Man("Bir", "Bir", -32f, 1.5f, true), Man("Ganga", "Ganga", -33f, -1.5f, true), Man("Mohan", "Mohan", -35f, 1.2f, true), Man("Kishan", "A traveller", -36f, -1.4f, true), Man("Hira", "An old woman", -38f, 0.8f, true), Man("Tahsildar", "The Tahsildar", 104f, 1.5f) },
                Beats = new[]
                {
                    Go(0f, 0f, "Lead the men. Do not run ahead of them", "They walk close together. Nobody wants to be the last."),
                    Talk("A traveller", "The traveller wants to tell you something", "Two months ago we walked on this road, Sahib. We were twenty.", "We heard a cry. She came out of the valley with a woman in her mouth.", "The woman was alive. She held out her hands to us.", ">And you?", "We were twenty. Write that down. Twenty. And we stood there."),
                    Go(45f, 0f, "Go on", "For a long while nobody speaks."),
                    Talk("An old woman", "Talk to the old woman", "Later they went and looked for her, with drums.", "She lay on a great flat stone. They covered her with their own clothes.", "Do not think badly of them, Sahib. You have not heard her yet."),
                    Talk("The Tahsildar", "Champawat. Meet the Tahsildar", "Mr Corbett. I have a bungalow for you, and very little else.", ">I need news. The moment she kills, I must know it.", "You shall have it, at any hour. The road is mine too.")
                },
                Ending = "Thirty people arrive in Champawat.\nEach of them has looked behind him all the way."
            },
            new Tale
            {
                Number = 9, Area = Area.Gorge, Start = P(-10f, 0f), Fear = 0f,
                Opening = "The Wrong Tracks\n\nOn the first morning a man comes running.\nA cow has been killed, ten miles from here.",
                Cast = new[] { Man("Mohan", "The herdsman", 20f, 2f), Man("Tahsildar", "The Tahsildar", -6f, 2f) },
                Beats = new[]
                {
                    Talk("The herdsman", "Follow the path to the herdsman", "Over there, Sahib. The tigress! She took my cow.", ">I shall look."),
                    Look(34f, 6f, "Look at the dead animal", "Not a cow, a calf. And small teeth, close together."),
                    Look(40f, 3f, "Look at the marks beside it", "A leopard. It has done nothing but eat. You leave it alone.").Shows(Sign.LeopardTracks),
                    Look(74f, -4f, "Drink at the spring and look at the mud", "A tiger drank here some days ago. A big male. Not her.").Shows(Sign.OldTigerTracks),
                    Go(4f, 0f, "Go back before dark", "The light goes."),
                    Talk("The Tahsildar", "The Tahsildar has waited for you", "Not her, then.", ">No. And you should not walk home now. Four miles, in the dark.", "I have a lantern and one man. The people must see that somebody still uses this road.", "*He laughs, and goes.")
                },
                Ending = "You watch the lantern until the trees take it.\nThe bravest man in Champawat has no gun."
            },
            new Tale
            {
                Number = 10, Area = Area.Gorge, Start = P(-25f, 0f), Fear = 0f, Cartridges = 5,
                Opening = "Blue Beads\n\nNear midday a man comes up the hill without breath.\nA girl of sixteen. They were gathering sticks, a dozen of them.\nIt was ten minutes ago.\n\nThis time you are not too late to follow.",
                Cast = new[] { Man("Ganga", "Your companion", -27f, 1.5f, true), Man("Bir", "A villager", -8f, 2f) },
                Beats = new[]
                {
                    Talk("A villager", "Run to the people", "There. By the oak. She did not even cry out.", ">Stay together. Make no sound."),
                    Look(6f, 4f, "Look under the oak", "Blood, and a string of blue beads, torn. You put them down again as they were.").Shows(Sign.Beads),
                    Look(22f, -5f, "Follow the trail", "Long black hair on a blackthorn. She carried the girl high.").Shows(Sign.HairOnThorn),
                    Look(40f, 6f, "Follow the trail downhill", "Nettles pressed flat, and still rising.").Shows(Sign.Nettles),
                    Talk("Your companion", "Your companion is afraid", "It is on the left. No. Behind us.", ">Climb on this rock and stay there. Do not come down before I call.", "And if you do not call?").Stays(),
                    Look(62f, -7f, "Go on alone, to the pool", "The water is still red, and still moving. You are very close.").Shows(Sign.WetTracks),
                    new Beat { What = Do.Stay, At = P(62f, -7f), Seconds = 13f, Within = 8f, Pressure = 1f, Growl = true, Task = "Do not run. Face the bank", Words = new[] { "Earth trickles down from the bank above you.", "She is up there. She was about to jump.", "The fern moves. She goes." } },
                    new Beat { What = Do.Go, At = P(92f, 5f), Within = 5f, Pressure = 0.8f, Growl = true, Task = "Follow her over the rocks", Words = new[] { "Four hours. She growls ahead of you, and then she does not growl any more." } },
                    Look(100f, 0f, "Look over the valley from the ridge", "A ring of hills, a stream, one narrow way out. If enough men make enough noise...")
                },
                Ending = "You bury what you have found, so that her people can take her home.\n\nThen you go to the Tahsildar and ask for every man in the district."
            },
            new Tale
            {
                Number = 12, Area = Area.Hunt, Start = P(92f, -152f), Fear = 0f, DeadTigress = true, Night = false,
                Opening = "Torches\n\nThe men come down the hill with everything that can cut.\nThey have lost wives, sons and mothers.",
                Cast = new[] { Man("Bir", "The man in front", 97f, -145f), Man("Ganga", "Ganga", 100f, -147f), Man("Mohan", "Mohan", 95f, -142f), Man("Kishan", "Kishan", 99f, -140f), Man("Tahsildar", "The Tahsildar", 90f, -147f) },
                Beats = new[]
                {
                    Talk("The man in front", "Stand between the men and the tigress", "Out of the way! She took my wife and my two sons!", ">She is dead. She cannot hear you.", "...", "It has gone out of me. Forgive us."),
                    Look(93.5f, -141f, "Look at her mouth", "The teeth on the right side are broken. The upper one in half, the lower one down to the bone."),
                    Talk("The Tahsildar", "Talk to the Tahsildar", "Somebody shot at her, years ago.", ">Yes. She could not hold a deer any more. That is the whole secret.", "So a bad shot has killed four hundred and thirty-six people."),
                    Card("The men tie her to a young tree and carry her up the hill,\nholding each other like a rope.\n\nFrom the gorge the smoke of another fire rises. It is the girl's.\n\nAt night torches move through every valley, and all of them move towards Champawat.")
                },
                Ending = "In the towns they will call it a victory.\nHere they say the names, one after the other, until the torches are down."
            },
            new Tale
            {
                Number = 13, Area = Area.Pali, Start = P(10f, 18f), Fear = 12f,
                Opening = "The Voice\n\nThe others go straight home to Naini Tal.\nYou ride by way of Pali. You have made a promise there.",
                Cast = new[] { Man("Parvati", "The silent woman", 24f, 31.5f), Man("Bir", "Her husband", 26.5f, 31f) },
                Beats = new[]
                {
                    Go(18f, 30f, "Climb to the upper houses", "She stands by the wall, as if you had never been away."),
                    Talk("Her husband", "Talk to her husband", "Is it true, Sahib?", ">I have brought the skin. She should see it."),
                    Look(22.5f, 29.5f, "Lay the skin on the ground before her", "She looks. She goes round it. And then she runs."),
                    Talk("The silent woman", "Follow her voice", "Come! Come, all of you! See what the Sahib has brought!", "*Her husband cannot answer her. He has forgotten how.", "It is really her. It is really her!")
                },
                Ending = "She speaks.\n\nLater there will be a gun for the Tahsildar and a knife for the man on the rock.\nFor you there is this.\n\n\nKAALVAN: The Champawat Man-Eater\nAfter the first chapter of \"Man-Eaters of Kumaon\" by Jim Corbett.\n\nShe had killed four hundred and thirty-six people, because a man had once shot badly.\nToday it is the tigers who are few."
            }
        };
    }
}
