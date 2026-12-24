using System;
using System.Collections.Generic;
using System.Linq;

// What Gerald says and when, apart from the scene. An occasion is a trigger in gerald.json without its first word; behind a dot stands what or who it is about.
public class GeraldWords
{
    // Seconds: of quiet between two lines, before he starts about the same kind of thing again, and how long something is still worth saying.
    const float Breath = 1.2f, SameAgain = 5f, Fresh = 8f;
    const float SoonestIdle = 22f, LatestIdle = 48f, StoryAfter = 14f;
    const int StoriesANight = 2, FirstHints = 3;

    readonly Func<string, List<int>> linesOf;
    // How long the words of a line stay on the screen.
    readonly Func<int, float> lengthOf;
    readonly Random chance;
    readonly Dictionary<string, float> untilAgain = new Dictionary<string, float>();

    string wish, saying = "";
    float wait, fresh, left, quiet, untilIdle = 8f;
    int toldTonight, hinted;

    // Every line that was said, the last one behind. And how much of his own story.
    public List<int> Said = new List<int>();
    public int Told;

    public bool IsTalking => left > 0f;

    public GeraldWords(Func<string, List<int>> linesOf, Func<int, float> lengthOf, Random chance) => (this.linesOf, this.lengthOf, this.chance) = (linesOf, lengthOf, chance);

    static string KindOf(string occasion) => occasion.Split('.')[0];

    // The newest occasion wins, but what he keeps for a moment later comes first.
    public void Wish(string occasion, float later = 0f)
    {
        if (wait > 0f || untilAgain.TryGetValue(KindOf(occasion), out float until) && until > 0f) return;
        (wish, wait, fresh) = (occasion, later, Fresh);
    }

    public void BeginEvening() => toldTonight = 0;

    // He heard something. A piece of his story that was cut off he tells again.
    public void Hush() => (left, saying) = (0f, "");

    // The line he starts now, or -1. Night is 0 while there is no time for stories.
    public int Advance(float delta, bool canTalk, bool canChat, int night)
    {
        foreach (string kind in untilAgain.Keys.ToArray()) untilAgain[kind] -= delta;
        wait -= delta;
        if (wish != null && wait <= 0f && (fresh -= delta) <= 0f) wish = null;
        if (left > 0f)
        {
            left -= delta;
            if (left > 0f) return -1;
            if (saying == "story") (Told, toldTonight) = (Told + 1, toldTonight + 1);
            (saying, quiet) = ("", 0f);
        }
        quiet += delta;
        bool hasStory = Told < StoriesANight * night && toldTonight < StoriesANight && Told < linesOf("story").Count;
        // The first things he says are of use, and friends who chat do not hold them up.
        bool mustHelp = hinted < FirstHints;
        // With a story to tell he does not wait as long.
        if (hasStory || mustHelp) untilIdle = Math.Min(untilIdle, StoryAfter);
        if (canTalk && (canChat || mustHelp)) untilIdle -= delta;
        if (!canTalk || quiet < Breath) return -1;
        if (wish != null) return wait > 0f ? -1 : Say(wish);
        if (untilIdle > 0f || !canChat) return -1;
        // The first nights he helps more.
        return Say(mustHelp ? "hint" : hasStory ? "story" : chance.Next(1 + Math.Clamp(night, 1, 3)) == 0 ? "hint" : "idle");
    }

    int Say(string occasion)
    {
        if (occasion == "hint") hinted++;
        int line = occasion == "story" ? linesOf("story")[Told] : Pick(occasion);
        Said.Remove(line);
        Said.Add(line);
        (wish, saying, left) = (null, occasion, lengthOf(line));
        untilAgain[KindOf(occasion)] = left + SameAgain;
        untilIdle = SoonestIdle + (float)chance.NextDouble() * (LatestIdle - SoonestIdle);
        return line;
    }

    // One of the half that was not heard for the longest time, so never the same twice in a row. One in three times what he says about anything.
    int Pick(string occasion)
    {
        string kind = KindOf(occasion);
        List<int> all = linesOf(kind != occasion && chance.Next(3) == 0 ? kind : occasion);
        // Hints in the order of the file: what one needs first stands in front.
        if (occasion == "hint") foreach (int line in all) if (!Said.Contains(line)) return line;
        int half = (all.Count + 1) / 2;
        return all.OrderBy(line => Said.IndexOf(line)).Take(half).ElementAt(chance.Next(half));
    }
}
