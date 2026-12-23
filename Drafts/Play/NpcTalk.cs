using System;
using System.Collections.Generic;

// One way to say one thing. Key and Variant find it again in lines.json.
public struct NpcLine
{
    public int Key, Variant;
    public Speaker Who;
    public string Id, Scene, Trigger;
    public float Seconds;
}

// What the friends say: something happens, and the line that fits it best is said, once in a game. When nothing is left they are silent.
public class NpcTalk
{
    const float SameAgain = 45f, OtherWay = 300f;

    class Wish
    {
        public Speaker Who;
        public string Trigger;
        public float From, Until, Weight;
        public bool IsAnswer;
    }

    readonly List<NpcLine> lines;
    readonly System.Random chance;
    readonly HashSet<(int, int)> said = new HashSet<(int, int)>();
    readonly Dictionary<int, float> saidAt = new Dictionary<int, float>();
    readonly Dictionary<(Speaker, string), float> heard = new Dictionary<(Speaker, string), float>();
    readonly List<Wish> wishes = new List<Wish>();
    float time, speaksUntil, silentUntil;

    public event Action<NpcLine> Said;
    // Who is close enough to answer somebody.
    public Func<Speaker, Speaker?> Listener = _ => null;
    // The room somebody is in, for lines that only fit there.
    public Func<Speaker, string> SceneOf = _ => "";

    public Speaker? Speaking { get; private set; }

    public NpcTalk(IEnumerable<NpcLine> lines, int seed) => (this.lines, chance) = (new List<NpcLine>(lines), new System.Random(seed));

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    // Weight 1 is chatter and waits for a silence to end; from 2 on it only waits until nobody speaks.
    public void Ask(Speaker who, string trigger, float weight, float late, float patience = 3f)
    {
        if (heard.TryGetValue((who, trigger), out float last) && time - last < SameAgain) return;
        if (wishes.Exists(w => w.Who == who && w.Trigger == trigger)) return;
        wishes.Add(new Wish { Who = who, Trigger = trigger, Weight = weight, From = time + late, Until = time + late + patience });
    }

    // The story or the host speaks: everybody else holds their tongue.
    public void Hush(float seconds)
    {
        Speaking = null;
        speaksUntil = Math.Max(speaksUntil, time + seconds);
        silentUntil = Math.Max(silentUntil, speaksUntil + Between(3f, 7f));
        wishes.Clear();
    }

    public void Step(float delta)
    {
        time += delta;
        if (time < speaksUntil) return;
        Speaking = null;
        wishes.RemoveAll(w => time > w.Until);
        Wish best = null;
        foreach (Wish wish in wishes)
            if (time >= wish.From && (wish.IsAnswer || wish.Weight >= 2f || time >= silentUntil) && (best == null || wish.Weight > best.Weight)) best = wish;
        if (best == null) return;
        wishes.Remove(best);
        if (Find(best.Who, best.Trigger) is NpcLine line) Say(line, best);
    }

    void Say(NpcLine line, Wish wish)
    {
        said.Add((line.Key, line.Variant));
        saidAt[line.Key] = time;
        heard[(wish.Who, wish.Trigger)] = time;
        Speaking = line.Who;
        speaksUntil = time + line.Seconds + 0.25f;
        silentUntil = speaksUntil + Between(8f, 26f);
        Said?.Invoke(line);
        if (!(Listener(line.Who) is Speaker other)) return;
        string answer = "after." + line.Id;
        bool isOwn = Find(other, answer) != null;
        // An answer to an answer only when it was written that way, otherwise they never stop.
        if (!isOwn && (wish.IsAnswer || Between(0f, 1f) > 0.35f)) return;
        wishes.Add(new Wish { Who = other, Trigger = isOwn ? answer : "reply", Weight = 1.5f, IsAnswer = true, From = speaksUntil + Between(0.1f, 0.9f), Until = speaksUntil + 3f });
    }

    public bool Has(Speaker who, string trigger) => Find(who, trigger) != null;

    // The most precise line that was not said yet: this thing before any thing, this room before any room.
    NpcLine? Find(Speaker who, string trigger)
    {
        string scene = SceneOf(who), any = trigger.StartsWith("look.") ? "look" : trigger.StartsWith("ahead.") ? "ahead" : null;
        int most = 0;
        var best = new List<NpcLine>();
        foreach (NpcLine line in lines)
        {
            if (line.Who != who || said.Contains((line.Key, line.Variant))) continue;
            int worth = line.Trigger == trigger ? 3 : any != null && line.Trigger == any ? 1 : 0;
            if (worth == 0 || !string.IsNullOrEmpty(line.Scene) && line.Scene != scene) continue;
            // The same joke in other words only after a long time.
            if (saidAt.TryGetValue(line.Key, out float last) && time - last < OtherWay) continue;
            if (!string.IsNullOrEmpty(line.Scene)) worth++;
            if (worth > most) best.Clear();
            if (worth < most) continue;
            most = worth;
            best.Add(line);
        }
        return best.Count == 0 ? (NpcLine?)null : best[chance.Next(best.Count)];
    }
}
