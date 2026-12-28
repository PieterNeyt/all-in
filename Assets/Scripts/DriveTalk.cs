using System;
using System.Collections.Generic;
using System.Linq;

// What is said on the way to the castle. At every moment there is something for everybody alone, for every two, and for some groups.
// Whoever drives alone talks with the radio.
public static class DriveTalk
{
    // Between two who talk with each other.
    const float Breath = 0.35f;
    const Speaker D = Speaker.Driver, N = Speaker.Nerd, T = Speaker.Tourist, B = Speaker.Bro, H = Speaker.Host, R = Speaker.Radio;

    public class Talk
    {
        public float Start;
        public (Speaker who, string text)[] Words;
        // Places in Lines.
        public int[] Lines;
        // Of those in the van.
        public int[] Friends => Words.Select(w => (int)w.who).Where(who => who < Crew.Most).Distinct().ToArray();
    }

    static Talk Say(float start, params (Speaker, string)[] words) => new Talk { Start = start, Words = words };

    const string Trap = "A castle for nineteen euros a night. That is a trap.", OneReview = "There is only one review. \"So fun! I never left!\"", Listener = "A listener wrote in: \"So fun! I never left!\"";
    const string OnAir = "Night Radio. One van on the castle road tonight.", Sees = "You can see it now. It saw you a while ago.", Arrived = "You have arrived.", Alone = "Only one guest? Then we have all night for you.";

    // Talks with the same start are for the same moment. The larger group goes first.
    public static readonly Talk[] Talks =
    {
        // ---- In the van
        Say(5.9f, (T, "Are we there yet? I already took four hundred pictures."), (D, "Almost. I hope there is dinner.")),
        Say(5.9f, (D, "Is dinner in the price?"), (N, "It says full board. It does not say for whom.")),
        Say(5.9f, (B, "Bro. Two hours in a van. My legs are shrinking."), (D, "There are snacks under your seat.")),
        Say(5.9f, (T, "Smile! One more for the album."), (N, "You have four hundred pictures of my ear.")),
        Say(5.9f, (B, "Bro, how far is it? I eat at eight."), (N, "The map stops here. The road does not.")),
        Say(5.9f, (T, "Flex! The light is perfect."), (B, "The light is always perfect, bro.")),
        Say(5.9f, (R, OnAir), (D, "Hey. That is me.")),
        Say(5.9f, (R, OnAir), (N, "How do they know that?")),
        Say(5.9f, (R, OnAir), (T, "I am famous!")),
        Say(5.9f, (R, OnAir), (B, "Bro. Shout-out!")),

        Say(12f, (N, Trap), (B, "Bro. Does it have a gym?"), (N, "It has four hundred stairs."), (B, "So... yes.")),
        Say(12f, (N, Trap), (T, "It is a bargain! Look, it has towers."), (D, "And a kitchen. I checked.")),
        Say(12f, (N, Trap), (B, "Does it have a gym?"), (N, "It has four hundred stairs."), (D, "I will wait downstairs.")),
        Say(12f, (T, "Nineteen euros a night for a whole castle!"), (B, "Does it have a gym, bro?"), (D, "It has a dining hall. That is my gym.")),
        Say(12f, (N, Trap), (B, "Traps are my best muscle."), (T, "Show me! No, wait, the light.")),
        Say(12f, (N, Trap), (D, "For nineteen euros I would sleep in a trap."), (N, "Good. You will.")),
        Say(12f, (T, "A whole castle! Nineteen euros a night!"), (D, "Did you ask why?"), (T, "I did! They sent a smiley.")),
        Say(12f, (B, "Bro. Does it have a gym?"), (D, "It has four hundred stairs and a kitchen."), (B, "Leg day, then eat day. Perfect.")),
        Say(12f, (N, Trap), (T, "A trap with towers! I want the one on the left."), (N, "That one has bars on the window.")),
        Say(12f, (T, "Nineteen euros a night. With towers!"), (B, "Does it have a gym, bro?"), (T, "It has a dungeon. That is a gym with chains.")),
        Say(12f, (D, "How far to the castle?"), (R, "Eleven minutes. They have set a plate for you."), (D, "Finally. Good service.")),
        Say(12f, (N, "A radio cannot see a van."), (R, "This one can. You missed the dead tree."), (N, "There was no dead tree on the map.")),
        Say(12f, (T, "Say hello to everybody at home!"), (R, "Nobody at home knows where you are."), (T, "It is a surprise!")),
        Say(12f, (B, "Play something for leg day."), (R, "The castle has four hundred stairs."), (B, "Best station ever, bro.")),

        // ---- The review is on the screen
        Say(Plan.Reading - 0.8f, (N, OneReview), (B, "Never left? Bro. That is loyalty.")),
        Say(Plan.Reading - 0.8f, (N, OneReview), (D, "Never left? Then the food is good.")),
        Say(Plan.Reading - 0.8f, (N, OneReview), (T, "Look how happy he is!")),
        Say(Plan.Reading - 0.8f, (T, OneReview), (D, "Never left? Then the food is good.")),
        Say(Plan.Reading - 0.8f, (T, OneReview), (B, "Never left? Bro. That is loyalty.")),
        Say(Plan.Reading - 0.8f, (D, OneReview), (B, "Never left? Bro. That is loyalty.")),
        Say(Plan.Reading - 0.8f, (R, Listener), (D, "Then the food is good.")),
        Say(Plan.Reading - 0.8f, (R, Listener), (N, "That is the only review. I checked.")),
        Say(Plan.Reading - 0.8f, (R, Listener), (T, "I will write the second one!")),
        Say(Plan.Reading - 0.8f, (R, Listener), (B, "Never left? Bro. That is loyalty.")),

        // ---- The castle
        Say(28.3f, (T, "Stop! No, drive! No, stop! Look at it!"), (B, "Bro. That is a lot of stairs."), (N, "Who puts on all those lights?")),
        Say(28.3f, (D, "Big place. Big kitchen."), (N, "Who puts on all those lights?")),
        Say(28.3f, (T, "Look at it! Look at it!"), (D, "I see one very big kitchen.")),
        Say(28.3f, (B, "Bro. It is bigger than you."), (D, "First time for everything.")),
        Say(28.3f, (T, "Look at it! Look at it!"), (N, "Who puts on all those lights?"), (T, "Somebody nice!")),
        Say(28.3f, (B, "Bro. That is a lot of stairs."), (N, "I said four hundred. I was guessing.")),
        Say(28.3f, (T, "Look at it! Look at it!"), (B, "Bro. That castle works out.")),
        Say(28.3f, (R, Sees), (D, "Big place. Big kitchen.")),
        Say(28.3f, (R, Sees), (N, "I do not like this station.")),
        Say(28.3f, (R, Sees), (T, "Hello, castle!")),
        Say(28.3f, (R, Sees), (B, "Let it look, bro.")),

        // ---- The gate
        Say(36.1f, (N, "Is that gate shutting itself?")),
        Say(36.1f, (D, "A gate that shuts itself. Fancy.")),
        Say(36.1f, (T, "The gate waves goodbye!")),
        Say(36.1f, (B, "Bro. That gate is strong.")),

        // ---- The engine is off
        Say(39.9f, (T, "Someone is waving at us."), (N, "Since when?")),
        Say(39.9f, (N, "Someone is waving at us."), (D, "Maybe he cooks.")),
        Say(39.9f, (T, "Someone is waving at us."), (D, "Maybe he cooks.")),
        Say(39.9f, (B, "Bro. That guy is waving."), (D, "Maybe he cooks.")),
        Say(39.9f, (B, "Bro. That guy is waving."), (N, "Since when?")),
        Say(39.9f, (T, "Someone is waving at us."), (B, "Strong wrist.")),
        Say(39.9f, (R, Arrived), (D, "I turned that off.")),
        Say(39.9f, (R, Arrived), (N, "The engine is off.")),
        Say(39.9f, (R, Arrived), (T, "Thank you, radio!")),
        Say(39.9f, (R, Arrived), (B, "Respect, bro.")),

        // ---- The host
        Say(43.3f, (H, "Welcome, welcome! You are exactly on time.")),
        Say(46.8f, (N, "We never told you a time.")),
        Say(46.8f, (D, "On time for dinner?")),
        Say(46.8f, (T, "Can I take a picture of you?")),
        Say(46.8f, (B, "Bro. I am never late.")),
        Say(Plan.Midnight, (H, "Dinner is at midnight.")),

        // ---- Out of the van and up the stairs
        Say(53.7f, (D, "Careful. The big one is snacks."), (B, "Bro, this is my workout.")),
        Say(53.7f, (N, "Midnight? Who eats at midnight?"), (D, "I do.")),
        Say(53.7f, (D, "Midnight is late for dinner."), (T, "But early for breakfast!")),
        Say(53.7f, (N, "The gate is shut. Did you see that?"), (T, "I have it on camera!")),
        Say(53.7f, (N, "The gate shut behind us."), (B, "Good. No cardio.")),
        Say(53.7f, (T, "Smile on the stairs, everybody!"), (B, "Twelve steps. Easy, bro.")),
        Say(53.7f, (H, Alone), (D, "And all the dinner.")),
        Say(53.7f, (H, Alone), (N, "I would like a receipt.")),
        Say(53.7f, (H, Alone), (T, "A private tour!")),
        Say(53.7f, (H, Alone), (B, "One on one. I like it.")),

        // ---- Through the doors
        Say(61.1f, (N, "He did not ask our names."), (D, "Polite.")),
        Say(61.1f, (T, "It smells like old books!"), (D, "It smells like soup.")),
        Say(61.1f, (D, "Do you smell soup?"), (B, "I smell leg day.")),
        Say(61.1f, (N, "He did not ask our names."), (T, "Then we are friends already!")),
        Say(61.1f, (N, "He did not ask our names."), (B, "Everybody knows me, bro.")),
        Say(61.1f, (T, "It smells like old books!"), (B, "What is a book, bro?")),
        Say(61.1f, (D, "I smell soup.")),
        Say(61.1f, (N, "He did not ask my name.")),
        Say(61.1f, (T, "It smells like old books!")),
        Say(61.1f, (B, "Nice doors. Heavy.")),
    };

    public static readonly Line[] Lines = Lay();

    // One after the other, as long as each takes.
    static Line[] Lay()
    {
        var lines = new List<Line>();
        foreach (Talk talk in Talks)
        {
            float at = talk.Start;
            talk.Lines = new int[talk.Words.Length];
            for (int i = 0; i < talk.Words.Length; i++)
            {
                var line = new Line { Start = at, Who = talk.Words[i].who, Text = talk.Words[i].text };
                talk.Lines[i] = lines.Count;
                lines.Add(line);
                at += line.Length + Breath;
            }
        }
        return lines.ToArray();
    }

    // The talk of every moment for those who are here, the same on every computer: with as many of them as can be, and then with whoever has said the least.
    public static Talk[] For(int[] crew)
    {
        var said = new int[Crew.Most];
        var all = new List<Talk>();
        foreach (var moment in Talks.GroupBy(t => t.Start))
        {
            Talk[] fits = moment.Where(t => t.Friends.All(crew.Contains)).ToArray();
            int most = fits.Max(t => t.Friends.Length);
            Talk next = fits.Where(t => t.Friends.Length == most).OrderBy(t => t.Friends.Sum(who => said[who])).First();
            foreach ((Speaker who, string _) in next.Words) if ((int)who < said.Length) said[(int)who]++;
            all.Add(next);
        }
        return all.ToArray();
    }
}
