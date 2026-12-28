using System;
using System.Collections.Generic;

// What the pit boss says and when. Dry, polite, and never for long. Only where it is decided; everybody gets the number of the line.
public class GambleWords
{
    public enum Mood { Enters, Sits, Small, Big, Everything, LastLife, NoMore, Wins, Loses, Row, Waits, Walks, Ceiling, Closed, Alone, Hears, After, Scream, Bell, Chip, ChipPaid, ChipLost, Mocks, Torch, Goggles }

    // Seconds of quiet before he says something that he could also keep to himself.
    const float Quiet = 6f;

    static readonly (Mood mood, string text)[] all =
    {
        (Mood.Enters, "Good evening. Wipe your feet. The carpet remembers."),
        (Mood.Enters, "Come in. You are expected. You are always expected."),
        (Mood.Enters, "Welcome. The door is only heavy on the way out."),
        (Mood.Enters, "Ah. Fresh hands."),

        (Mood.Sits, "A pleasure. Do keep your fingers where I can count them."),
        (Mood.Sits, "Your place was still warm."),
        (Mood.Sits, "Thank you. Everything on this table is honest, except me."),

        (Mood.Small, "How careful. It will not help."),
        (Mood.Small, "A little something. Like a tip for the gravedigger."),
        (Mood.Small, "Modest. I shall eat it anyway."),
        (Mood.Small, "I have been offered teeth that were worth more."),

        (Mood.Big, "Now we are talking."),
        (Mood.Big, "Such confidence. I collect that too."),
        (Mood.Big, "Somebody bled for those, I hope."),
        (Mood.Big, "A handsome stake. Do your friends know?"),

        (Mood.Everything, "Everything. I do so love that word."),
        (Mood.Everything, "All of it. Shall I also take your coat?"),
        (Mood.Everything, "Then we understand each other at last."),

        (Mood.LastLife, "One life left, and you spend it here. I am touched."),
        (Mood.LastLife, "You look unwell. Do sit. It is nearly over."),
        (Mood.LastLife, "He will have you by midnight. I may as well have your coins."),

        (Mood.NoMore, "No more bets."),
        (Mood.NoMore, "Hands off the table, please. Yours."),
        (Mood.NoMore, "That is that, then."),

        (Mood.Wins, "The house pays. It hardly hurts."),
        (Mood.Wins, "Well done. Do stay."),
        (Mood.Wins, "Yours. For now."),
        (Mood.Wins, "Count it, please. I insist."),
        (Mood.Wins, "How clever. I shall remember your face."),

        (Mood.Loses, "The house thanks you."),
        (Mood.Loses, "So close. They always are."),
        (Mood.Loses, "Delicious."),
        (Mood.Loses, "What a shame. For one of us."),
        (Mood.Loses, "There, there. It was only money."),

        (Mood.Row, "Again. You are a most generous guest."),
        (Mood.Row, "The two over there also knew that it had to turn."),
        (Mood.Row, "I could stop you. I shall not."),
        (Mood.Row, "Do go on. I have all night, and you have less."),

        (Mood.Waits, "Take your time. You have some left."),
        (Mood.Waits, "The bones are getting cold."),
        (Mood.Waits, "You came all this way to look?"),
        (Mood.Waits, "I do not blink. I can wait."),

        (Mood.Walks, "Leaving with my coins. How rare. How brief."),
        (Mood.Walks, "Mind the corridor. People who win are so easily heard."),
        (Mood.Walks, "You will be back. They get heavy."),

        (Mood.Ceiling, "You take too much. I shall ring for my landlord."),
        (Mood.Ceiling, "Enough. He will see you out. All of you."),

        (Mood.Closed, "You again. I had only just aired the room."),
        (Mood.Closed, "Back already? Even the rats here know when to leave."),

        (Mood.Alone, "Quiet again. I shall deal for the two of you, then."),
        (Mood.Alone, "They always leave the door open."),
        (Mood.Alone, "Whose turn was it? Ah. Mine."),

        (Mood.Hears, "Hush. He is on the stairs."),
        (Mood.Hears, "Do not breathe so loudly. He is near."),
        (Mood.Hears, "One moment. My landlord."),
        (Mood.Hears, "I did not see you. I advise you to be unseen."),

        (Mood.After, "Where were we?"),
        (Mood.After, "He does not play. A pity. Your stake is still here."),
        (Mood.After, "All present? No matter. We go on."),

        (Mood.Scream, "He has a lovely voice, has he not?"),
        (Mood.Scream, "Another hour. The house always has time."),

        (Mood.Bell, "Somebody rings. Nobody ever comes."),
        (Mood.Bell, "Room service. How brave."),

        (Mood.Chip, "Where did you get this?"),
        (Mood.Chip, "The old woman. Again."),
        (Mood.Chip, "One of mine. She steals them, and I may pay for it."),

        (Mood.ChipPaid, "Paid. Tell her that it was the last one."),
        (Mood.ChipPaid, "My chip, my wheel, my coins. Charming."),

        (Mood.ChipLost, "It tastes of old woman."),
        (Mood.ChipLost, "You lost nothing. I find that so unsatisfying."),

        // At the end, because the clips go by the number.
        (Mood.Mocks, "Three skulls, and yours is the emptiest."),
        (Mood.Mocks, "I have no eyes, and I still saw that coming."),
        (Mood.Mocks, "My dead guests guess better than you."),
        (Mood.Mocks, "A child could do it. A child did. Lovely boy."),
        (Mood.Mocks, "You looked so sure. I nearly felt something."),
        (Mood.Mocks, "Shall I turn the lamp on next time? It will not help."),

        (Mood.Torch, "A lamp. In my dark. How rude."),
        (Mood.Torch, "Point that at my teeth again and you may keep one."),
        (Mood.Torch, "So you bring your own light. So did the last one. I have it still."),
        (Mood.Torch, "Go on, look at my hands. They are looking at you."),
        (Mood.Goggles, "Those spectacles. Do I look better in blue?"),
        (Mood.Goggles, "You see me in the dark. I have always seen you."),
        (Mood.Goggles, "Clever little eyes. I could make room for them on my wheel."),
        (Mood.Goggles, "Wear them, by all means. Now you also know how near I am."),

        (Mood.Closed, "You again. My coins still smell of your pockets."),
        (Mood.Closed, "Closed. To you, most of all."),
        (Mood.Closed, "What now? You have my money. Do you want my chair as well?"),
        (Mood.Closed, "Get out, you greedy little purse on legs."),
        (Mood.Closed, "I rang once. Do not think that I am too tired to ring again."),
        (Mood.Closed, "Look at that face. No wonder you have to pay for company."),
    };

    readonly List<int> said = new List<int>();
    readonly Random chance;
    float left, quiet = Quiet;

    public GambleWords(int seed) => chance = new Random(seed);

    public static int Count => all.Length;
    public static Mood MoodOf(int line) => all[line].mood;
    // He takes his time, as the evening voice does.
    public static Line LineOf(int line) => new Line { Who = Speaker.Radio, IsRead = true, Text = all[line].text };
    // A number at the end would make them ways of one sound.
    public static string ClipOf(int line) => $"Pit boss says {line} x";

    public bool IsTalking => left > 0f;

    public void Advance(float delta)
    {
        left -= delta;
        quiet = left > 0f ? 0f : quiet + delta;
    }

    // What he has to say, over whatever he said.
    public int Say(Mood mood)
    {
        List<int> fresh = Fresh(mood);
        if (fresh.Count == 0)
        {
            int newest = said.FindLast(i => all[i].mood == mood);
            said.RemoveAll(i => i != newest && all[i].mood == mood);
            fresh = Fresh(mood);
        }
        int line = fresh[chance.Next(fresh.Count)];
        said.Add(line);
        (left, quiet) = (LineOf(line).Shown, 0f);
        return line;
    }

    // What he only says when it has been quiet, and then in so many of a hundred times; -1 when he keeps it to himself.
    public int Remark(Mood mood, int often) => left <= 0f && quiet >= Quiet && chance.Next(100) < often ? Say(mood) : -1;

    List<int> Fresh(Mood mood)
    {
        var fresh = new List<int>();
        for (int i = 0; i < all.Length; i++) if (all[i].mood == mood && !said.Contains(i)) fresh.Add(i);
        return fresh;
    }
}
