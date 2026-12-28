using System;
using System.Collections.Generic;

// What the soul in the cage says and when. Sweet at first, impatient for whoever waits; and always a little off, for whoever listens well. Only where it is decided.
public class SoulWords
{
    public enum Mood { Calls, Sweet, Impatient, Angry, Alone, Pulls, Drops, Free }

    // Seconds with somebody before the cage: when the sweetness is over, and the patience.
    const float SweetFor = 48f, PatientFor = 100f;
    static readonly float[] Silences = { 2.6f, 2.8f, 2.2f, 5.5f, 2.6f, 0.4f, 0.2f, 0f };

    // IsOff: something is wrong with it, and then another voice speaks along, very softly.
    static readonly (Mood mood, bool isOff, string text)[] all =
    {
        (Mood.Calls, false, "There you are. Oh, there you are."),
        (Mood.Calls, true, "Closer. I cannot count you from here."),
        (Mood.Calls, false, "Do not mind the dark. It is only your own room. The other way around."),

        (Mood.Sweet, false, "I am Gerald. The part of him that was kind."),
        (Mood.Sweet, false, "He told you that I was lost. I was put here. That is not the same thing."),
        (Mood.Sweet, false, "I remember the sun. I remember a shirt with flowers on it."),
        (Mood.Sweet, true, "You carried so much for him. You must be so tired. So soft and tired."),
        (Mood.Sweet, true, "I would never hurt you. Nobody asked. But I would never."),
        (Mood.Sweet, false, "Take hold of the bars, all of you, and pull. It is an old cage. It wants to open."),
        (Mood.Sweet, true, "Then we all go home. Every one of you that is left."),
        (Mood.Sweet, true, "You are warm. I had forgotten that people are warm on the inside."),
        (Mood.Sweet, true, "Whoever put me here had a reason. No reason. I said, no reason."),

        (Mood.Impatient, false, "Why do you wait?"),
        (Mood.Impatient, false, "It is such a small thing, a cage. Put your hands on it."),
        (Mood.Impatient, true, "The others also stood there and looked. I told them the same."),
        (Mood.Impatient, false, "Do not talk to each other. Talk to me."),
        (Mood.Impatient, false, "I have been patient for longer than you have been alive."),
        (Mood.Impatient, true, "You want to go home. I want to go out. It is nearly the same."),

        (Mood.Angry, false, "Open it."),
        (Mood.Angry, false, "Open it. Please. I said please."),
        (Mood.Angry, true, "Open it! ... Forgive me. It is so cold in here."),
        (Mood.Angry, true, "I know all your names. I have had time to learn them."),

        (Mood.Alone, false, "Together. I need all of your hands."),
        (Mood.Alone, true, "One is not pulling. Which one is not pulling?"),
        (Mood.Alone, true, "All of you. Nobody stays behind. Nobody."),

        // One for every lock.
        (Mood.Pulls, false, "Yes. Like that."),
        (Mood.Pulls, false, "Harder. Do not think. Pull."),
        (Mood.Pulls, true, "I can feel his hands again. My hands."),
        (Mood.Pulls, true, "Nearly. You cannot let go now. You really cannot."),

        (Mood.Drops, false, "No. No, no. Take hold again."),
        (Mood.Drops, true, "Come back. It hurts when you stop."),

        (Mood.Free, true, "Oh, you good, good people."),
    };

    readonly List<int> said = new List<int>();
    readonly Random chance = new Random();
    float quiet, left, before;
    Mood last = Mood.Calls;

    public static string Text(int line) => all[line].text;
    public static bool IsOff(int line) => all[line].isOff;
    public static Mood MoodOf(int line) => all[line].mood;
    public static Line LineOf(int line) => new Line { Who = Speaker.Gerald, IsRead = true, Text = all[line].text };

    // Somebody stands before it for so long now: how much of its patience is gone, from 0 to 1.
    public static float Hunger(float waited) => Math.Clamp((waited - SweetFor * 0.6f) / (PatientFor - SweetFor * 0.6f), 0f, 1f);

    // The line it starts now, or -1. Near: somebody is close; some and all: hands on the cage.
    public int Advance(float delta, bool isNear, bool some, bool everybody)
    {
        if (isNear) before += delta;
        left -= delta;
        if (left > 0f) return -1;
        quiet += delta;
        // While they pull it only speaks when a lock gives way.
        if (everybody) return -1;
        Mood now = some ? Mood.Alone : !isNear ? Mood.Calls : before < SweetFor ? Mood.Sweet : before < PatientFor ? Mood.Impatient : Mood.Angry;
        if (quiet < Silences[(int)now]) return -1;
        // Nobody listens yet: it calls, and then it waits longer.
        if (now == Mood.Calls && last == Mood.Calls && said.Count > 0 && quiet < 7f) return -1;
        return Begin(Pick(now));
    }

    public float Waited => before;

    // At once, over whatever it said.
    public int Lock(int which) => Begin(First(Mood.Pulls) + which);
    public int Say(Mood mood) => Begin(Pick(mood));

    static int First(Mood mood) => Array.FindIndex(all, l => l.mood == mood);

    int Begin(int line)
    {
        said.Remove(line);
        said.Add(line);
        (quiet, left, last) = (0f, LineOf(line).Shown, all[line].mood);
        return line;
    }

    // Sweet in the order of the list, because it tells a story; the others by chance. Never one twice before all of them had their turn.
    int Pick(Mood mood)
    {
        List<int> fresh = Fresh(mood);
        if (fresh.Count == 0)
        {
            int newest = said.FindLast(i => all[i].mood == mood);
            said.RemoveAll(i => i != newest && all[i].mood == mood);
            fresh = Fresh(mood);
            if (fresh.Count == 0) return newest;
        }
        return mood is Mood.Sweet or Mood.Calls ? fresh[0] : fresh[chance.Next(fresh.Count)];
    }

    List<int> Fresh(Mood mood)
    {
        var fresh = new List<int>();
        for (int i = 0; i < all.Length; i++) if (all[i].mood == mood && !said.Contains(i)) fresh.Add(i);
        return fresh;
    }
}
