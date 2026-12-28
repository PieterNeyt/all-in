using System;
using System.Collections.Generic;
using System.Linq;

// What Gerald says and when, apart from the scene. An occasion is a trigger in gerald.json without its first word; behind a dot stands what or who it is about.
public class GeraldWords
{
    // Seconds: of quiet between two lines, before he starts about the same kind of thing again, and how long something is still worth saying.
    const float Breath = 1.2f, SameAgain = 5f, Fresh = 8f;
    // What nobody asked him: he lets a silence fall first, and does not come back to it for long.
    const float Silence = 13f, NoticedAgain = 100f;
    const float SoonestIdle = 24f, LatestIdle = 58f, StoryAfter = 14f;
    // The silence before he adds something.
    const float Pause = 2.4f;
    const int StoriesANight = 2, FirstHints = 2;
    // Before the first thing he ever says: there are other words to read first.
    const float MeetsAfter = 6f;

    readonly Func<string, List<int>> linesOf;
    // How long the words of a line stay on the screen.
    readonly Func<int, float> lengthOf;
    // The line that comes after this one, or -1.
    readonly Func<int, int> nextOf;
    readonly Random chance;
    // By kind of thing, on his own clock.
    readonly Dictionary<string, float> untilAgain = new Dictionary<string, float>();

    string wish, saying = "";
    float clock, wait, fresh, left, quiet, untilIdle = 8f, untilMeets = MeetsAfter;
    int toldTonight, hinted, next = -1;
    bool isNoticed;

    // Every line that was said in this round, the last one behind. And how much of his own story.
    public List<int> Said = new List<int>();
    public int Told;
    // How much of who he is he has told, and which parts of him are back.
    public int Met, Parts;

    public bool IsTalking => left > 0f;
    // They know who he is, and there is nothing that he is about to say.
    public bool IsFree => left <= 0f && wish == null && next < 0 && Met >= linesOf("meet").Count;

    public GeraldWords(Func<string, List<int>> linesOf, Func<int, float> lengthOf, Func<int, int> nextOf, Random chance) => (this.linesOf, this.lengthOf, this.nextOf, this.chance) = (linesOf, lengthOf, nextOf, chance);

    // With the lines of the game.
    public static GeraldWords Ours() => new GeraldWords(occasion => Lines.ByTrigger("gerald." + occasion), line => Lines.All[line].Say(0).Shown, line => string.IsNullOrEmpty(Lines.All[line].then) ? -1 : Lines.ById(Lines.All[line].then), new Random());

    static string KindOf(string occasion) => occasion.Split('.')[0];
    bool IsAgain(string occasion) => untilAgain.TryGetValue(KindOf(occasion), out float until) && until > clock;

    // The newest occasion wins, but what he keeps for a moment later comes first.
    public void Wish(string occasion, float later = 0f)
    {
        if (wait > 0f || IsAgain(occasion)) return;
        (wish, wait, fresh, isNoticed) = (occasion, later, Fresh, false);
    }

    // What he kept for later he says now.
    public void Sooner() => wait = Math.Min(wait, 0.4f);

    // Something he sees and could also keep to himself. Only when it has been quiet; says whether he is going to say it.
    public bool Notice(string occasion, float later = 0f)
    {
        if (wish != null || left > 0f || next >= 0 || quiet < Silence || IsAgain(occasion)) return false;
        (wish, wait, fresh, isNoticed) = (occasion, later, Fresh, true);
        return true;
    }

    public void BeginEvening() => toldTonight = 0;

    // He heard something. A piece of his story that was cut off he tells again.
    public void Hush() => (left, saying, next) = (0f, "", -1);

    // The line he starts now, or -1. Night is 0 while there is no time for stories.
    public int Advance(float delta, bool canTalk, bool canChat, int night)
    {
        clock += delta;
        wait -= delta;
        if (wish != null && wait <= 0f && (fresh -= delta) <= 0f) wish = null;
        if (left > 0f)
        {
            left -= delta;
            if (left > 0f) return -1;
            if (saying == "story") (Told, toldTonight) = (Told + 1, toldTonight + 1);
            if (saying == "meet") Met++;
            (saying, quiet) = ("", 0f);
        }
        quiet += delta;
        // Nothing else before they know who he is. What was cut off he says again.
        List<int> meets = linesOf("meet");
        if (Met < meets.Count)
        {
            if (canTalk) untilMeets -= delta;
            return canTalk && untilMeets <= 0f && quiet >= Breath ? Begin(meets[Met], "meet") : -1;
        }
        if (next >= 0)
        {
            // Whoever says something back has made a better joke.
            if (!canTalk || wish != null) next = -1;
            else return quiet < Pause ? -1 : Begin(next, "");
        }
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
        return Say(mustHelp ? "hint" : hasStory ? "story" : chance.Next(3 + Math.Clamp(night, 0, 3)) == 0 ? "hint" : chance.Next(3) > 0 ? Mood() : "idle");
    }

    // The weaker he is the less he jokes. Whole he says little, and all of it is polite. With his thoughts back he sometimes says one out loud.
    string Mood()
    {
        int count = GeraldGrowth.Count(Parts);
        if (GeraldGrowth.Has(Parts, Good.Brain) && count < GeraldGrowth.All && chance.Next(4) == 0) return "clear";
        return count switch { 0 => "begs", 1 => "thanks", 2 => chance.Next(3) == 0 ? "joke" : "taller", 3 => chance.Next(3) == 0 ? "greedy" : "friend", _ => "quiet" };
    }

    int Say(string occasion)
    {
        if (occasion == "hint") hinted++;
        int line = occasion == "story" ? linesOf("story")[Told] : Pick(occasion);
        untilAgain[KindOf(occasion)] = clock + lengthOf(line) + (isNoticed && occasion == wish ? NoticedAgain : SameAgain);
        wish = null;
        untilIdle = SoonestIdle + (float)chance.NextDouble() * (LatestIdle - SoonestIdle);
        return Begin(line, occasion);
    }

    int Begin(int line, string occasion)
    {
        Said.Remove(line);
        Said.Add(line);
        (saying, left, next) = (occasion, lengthOf(line), nextOf(line));
        return line;
    }

    // Never one twice before all of them had their turn. One in three times what he says about anything.
    int Pick(string occasion)
    {
        string kind = KindOf(occasion);
        List<int> all = linesOf(kind != occasion && chance.Next(3) == 0 ? kind : occasion), open = all.FindAll(line => !Said.Contains(line));
        if (open.Count == 0)
        {
            // Another round, but not with the one of just now.
            int last = all.OrderBy(line => Said.IndexOf(line)).Last();
            Said.RemoveAll(line => line != last && all.Contains(line));
            open = all.Count == 1 ? all : all.FindAll(line => line != last);
        }
        // Hints in the order of the file: what one needs first stands in front.
        return occasion == "hint" ? open[0] : open[chance.Next(open.Count)];
    }
}
