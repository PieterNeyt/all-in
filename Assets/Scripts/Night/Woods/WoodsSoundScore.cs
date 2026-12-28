using System;
using System.Collections.Generic;
using UnityEngine;

// What goes round in the woods. Up to Flees it is in both ears, from Sea on it has a place.
public enum WoodsLoop { Throat, Near, Wrong, Worst, Scrapes, Breath, Ring, Man, Answer, Heart, Rises, Flees, Sea, Sap, Tears, Damned, Crowd }

// Where a sound comes from. Around, Close and Behind are seen from whoever hears it.
public enum WoodsFrom { Head, Around, Close, Behind, Gate, Giant, Trunk, Mouth }

// One sound, at a place in the woods.
public readonly struct WoodsSaid
{
    public readonly string Name;
    public readonly WoodsFrom From;
    public readonly Vector3 At;
    public readonly float Loud;
    public WoodsSaid(string name, WoodsFrom from, Vector3 at, float loud) => (Name, From, At, Loud) = (name, from, at, loud);
}

// What is heard in the woods and how loud, from moment to moment. Without the scene; WoodsSounds plays it.
public class WoodsSoundScore
{
    // From and Every in seconds of the stage; Every 0 is once. Wander: how much later it may come. Sudden: Calm makes it softer.
    readonly struct Cue
    {
        public readonly WoodsStage Stage;
        public readonly float From, Every, Wander, Loud;
        public readonly string Name;
        public readonly WoodsFrom At;
        public readonly bool IsSudden;
        public Cue(WoodsStage stage, float from, float every, float wander, string name, WoodsFrom at, float loud, bool isSudden = false) => (Stage, From, Every, Wander, Name, At, Loud, IsSudden) = (stage, from, every, wander, name, at, loud, isSudden);
    }

    public const int Loops = 17, Placed = (int)WoodsLoop.Sea;
    // When the one behind the sea roars in the chase, and at the edge: as WoodsHell opens his mouth.
    const float EdgeRoar = 15f, SecondRoar = 19f, LastRoar = 33f;
    // The throat swallows.
    public const float SwallowEvery = 4.8f;
    // In how many jerks the roots come out, and seconds between two screams.
    public const int Jerks = 4;
    const float CriesEvery = 2f, SilentAfterCry = 2.6f;
    // How fast something comes and goes, in a second; Cuts is for what stops at once.
    const float Changes = 0.7f, Cuts = 16f;
    const float Walks = 0.4f, StepAfter = 0.4f, SongNear = 13f;
    public const string Late = "Woods step late", GateHowls = "Woods gate howls", GiantRoars = "Woods giant roars", Damned = "Woods damned scream", Cry = "Woods man screams", TreesCry = "Woods trees scream", Gives = "Woods root gives", ManBreathes = "Woods man breathes", TreesBreathe = "Woods trees breathe", Breaks = "Woods branch breaks";

    public static readonly string[] Names = { "Woods throat", "Woods night near", "Woods night wrong", "Woods night worst", "Woods scrapes", "Woods own breath", "Woods ring sings", "Woods man sings", "Woods ring answers", "Woods heart beats", "Woods rises", "Woods flees", "Woods hell burns", "Woods sap", "Woods roots tear", "Woods damned", "Woods damned near" };

    static readonly Cue[] cues =
    {
        new Cue(WoodsStage.Throat, 2.2f, SwallowEvery, 0f, "Woods gulp", WoodsFrom.Close, 0.8f),
        new Cue(WoodsStage.Throat, 1f, 1.9f, 1.2f, "Woods wet", WoodsFrom.Close, 0.45f),
        new Cue(WoodsStage.Silence, WoodsTimes.FirstBreath, 0f, 0f, "Woods breath", WoodsFrom.Head, 0.9f, true),
        new Cue(WoodsStage.Rings, 9f, 8f, 4f, "Woods branch breaks", WoodsFrom.Around, 1f, true),
        new Cue(WoodsStage.Rings, 14f, 6.5f, 3f, "Woods wet", WoodsFrom.Around, 0.9f),
        new Cue(WoodsStage.Rings, 19f, 10f, 4f, "Woods groans", WoodsFrom.Around, 1f),
        new Cue(WoodsStage.Holes, 7f, 5f, 1.5f, "Woods wood tightens", WoodsFrom.Close, 0.7f),
        new Cue(WoodsStage.Rim, 6f, 23f, 7f, GateHowls, WoodsFrom.Gate, 0.9f, true),
        new Cue(WoodsStage.Rim, EdgeRoar, 0f, 0f, GiantRoars, WoodsFrom.Giant, 1f, true),
        new Cue(WoodsStage.Rim, 4f, 9f, 8f, Damned, WoodsFrom.Around, 0.35f),
        new Cue(WoodsStage.Tree, 9f, 21f, 14f, Damned, WoodsFrom.Around, 0.3f),
        new Cue(WoodsStage.Tree, 16f, 17f, 6f, "Woods groans", WoodsFrom.Around, 0.6f),
        new Cue(WoodsStage.Tree, 11f, 7f, 5f, Late, WoodsFrom.Behind, 0.5f),
        new Cue(WoodsStage.Chase, WoodsChase.Loose + 0.4f, 0f, 0f, GiantRoars, WoodsFrom.Giant, 0.8f, true),
        new Cue(WoodsStage.Chase, SecondRoar, 0f, 0f, GiantRoars, WoodsFrom.Giant, 1f, true),
        new Cue(WoodsStage.Chase, LastRoar, 0f, 0f, GiantRoars, WoodsFrom.Giant, 1f, true),
        new Cue(WoodsStage.Chase, 2.6f, 0f, 0f, GateHowls, WoodsFrom.Gate, 1f, true),
        new Cue(WoodsStage.Chase, 9f, 3.7f, 2f, Damned, WoodsFrom.Around, 0.55f, true),
        new Cue(WoodsStage.Chase, 8.5f, 2.3f, 1.1f, "Woods folds", WoodsFrom.Around, 0.9f, true),
        new Cue(WoodsStage.Chase, 10f, 7f, 2f, TreesCry, WoodsFrom.Around, 0.5f, true),
        new Cue(WoodsStage.Chase, 7f, 5.3f, 2f, "Woods branch breaks", WoodsFrom.Around, 0.9f, true),
        // The way back is where he calls from.
        new Cue(WoodsStage.Chase, 14f, 11f, 0f, "Glutton screams", WoodsFrom.Mouth, 1f, true),
        new Cue(WoodsStage.Chase, 16.5f, 4.5f, 0f, "Glutton breathes out", WoodsFrom.Mouth, 1f),
        new Cue(WoodsStage.Chase, WoodsTimes.Bites[0], 0f, 0f, "Glutton chews", WoodsFrom.Mouth, 1f),
        new Cue(WoodsStage.Chase, WoodsTimes.Bites[1], 0f, 0f, "Glutton chews", WoodsFrom.Mouth, 1f),
        new Cue(WoodsStage.Chase, WoodsTimes.Bites[2], 0f, 0f, "Glutton chews", WoodsFrom.Mouth, 1f),
        new Cue(WoodsStage.Chase, WoodsTimes.Bites[3], 0f, 0f, "Glutton chews", WoodsFrom.Mouth, 1f),
        new Cue(WoodsStage.Chase, WoodsTimes.Chase - 0.5f, 0f, 0f, "Woods mouth shuts", WoodsFrom.Head, 0.9f, true),
    };

    // Everything that Mixer has to unpack before they go in.
    public static readonly string[] All = Everything();

    static string[] Everything()
    {
        var all = new HashSet<string>(Names) { Late, Cry, TreesCry, Gives, ManBreathes, TreesBreathe, "Woods man comes", "Woods demon roars", "Woods island falls", "Woods island lands", "Woods ground gives", "Woods man jerks", "Woods man steps", "Woods man loose", "Woods lava takes" };
        foreach (Cue cue in cues) all.Add(cue.Name);
        var names = new string[all.Count];
        all.CopyTo(names);
        return names;
    }

    // How loud every loop is now, by WoodsLoop.
    public readonly float[] Loud = new float[Loops];
    // What is left of everything that is in the world: also of steps, not of voices.
    public float Things { get; private set; } = 1f;
    // What begins in this frame.
    public readonly List<WoodsSaid> Said = new List<WoodsSaid>();

    readonly List<(float left, WoodsSaid said)> waiting = new List<(float, WoodsSaid)>();
    WoodsStage stage = WoodsStage.Over;
    float before, pulled, tears, cried = 60f, walked, untilStep = -1f;
    int jerks;
    Vector3 eye;

    // Here everything stops in the middle of a note.
    static bool Cutting(WoodsStage stage) => stage is WoodsStage.Silence or WoodsStage.Hush or WoodsStage.Over;

    static float Rise(float from, float to, float at) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, at));
    // Always the same number for the same question, from 0 to 1.
    static float Chance(int a, int b) => Mathf.Repeat(Mathf.Sin(a * 127.1f + b * 311.7f) * 43758.55f, 1f);

    public void Step(WoodsMoment now)
    {
        Said.Clear();
        if (now.Stage != stage) Enter(now);
        cried += now.Delta;
        Walk(now);
        if (now.Stage == WoodsStage.Tree) Pull(now);
        for (int i = 0; i < cues.Length; i++) if (cues[i].Stage == stage) Ask(i, now);
        Come(now);
        bool cuts = Cutting(stage);
        Things = Mathf.MoveTowards(Things, stage switch { WoodsStage.Silence or WoodsStage.Hush => 0f, WoodsStage.Rings => Rise(0f, 14f, now.Since), _ => 1f }, now.Delta * (cuts ? Cuts : 2f));
        for (int i = 0; i < Loops; i++)
        {
            float wanted = Wanted((WoodsLoop)i, now), speed = cuts ? Cuts : (WoodsLoop)i is WoodsLoop.Tears or WoodsLoop.Scrapes or WoodsLoop.Man || cried < SilentAfterCry ? 4f : Changes;
            Loud[i] = Mathf.MoveTowards(Loud[i], wanted, now.Delta * speed);
        }
        (before, eye) = (now.Since, now.Eye);
    }

    void Enter(WoodsMoment now)
    {
        // Whoever comes in the middle does not hear everything that was before.
        (stage, before, eye) = (now.Stage, now.Since < 0.5f ? -1f : now.Since, now.Eye);
        waiting.Clear();
        untilStep = -1f;
        if (stage == WoodsStage.Tree) (pulled, jerks) = (now.Pulled, Mathf.FloorToInt(now.Pulled * Jerks));
    }

    // ---- What goes round

    float Wanted(WoodsLoop loop, WoodsMoment now)
    {
        float since = now.Since, z = now.Eye.z;
        switch (loop)
        {
            case WoodsLoop.Throat: return stage == WoodsStage.Throat ? Rise(0f, 1.5f, since) * 0.9f : 0f;
            // Every round less of it is right.
            case WoodsLoop.Near: return Night(since, z, 0f, WoodsMap.Rings[1]);
            case WoodsLoop.Wrong: return stage == WoodsStage.Rim ? 0.2f : Night(since, z, WoodsMap.Rings[1], WoodsMap.Rings[2]);
            case WoodsLoop.Worst: return stage == WoodsStage.Tree ? 0.35f : Night(since, z, WoodsMap.Rings[2], 1000f);
            case WoodsLoop.Scrapes: return stage == WoodsStage.Holes ? Tight(z) * (0.12f + 0.88f * Mathf.InverseLerp(0.1f, 0.8f, walked)) : 0f;
            case WoodsLoop.Breath: return stage == WoodsStage.Holes ? 0.25f + 0.55f * Tight(z) : 0f;
            case WoodsLoop.Ring: return stage switch { WoodsStage.Rim => 0.8f * Rise(1f, 7f, since) * Near(now.Eye, WoodsMap.Altar), WoodsStage.Tree => 0.85f * Under * Mathf.Max(Near(now.Eye, WoodsMap.Altar), 0.45f + 0.35f * now.Pulled), _ => 0f };
            // While he screams he does not sing.
            case WoodsLoop.Man: return stage == WoodsStage.Tree ? Rise(2f, 6f, since) * Near(now.Eye, WoodsMap.Trunk) * Rise(SilentAfterCry, SilentAfterCry + 1f, cried) : 0f;
            case WoodsLoop.Answer: return stage == WoodsStage.Tree ? Rise(18f, 34f, since) * (0.55f + 0.35f * now.Pulled) * Under : 0f;
            case WoodsLoop.Heart: return stage switch { WoodsStage.Hush => 1f, WoodsStage.Chase => IsWaiting(since) ? 1f : 0.4f, _ => 0f };
            case WoodsLoop.Rises: return Runs(since) * Mathf.Lerp(0.4f, 0.85f, since / WoodsTimes.Chase);
            case WoodsLoop.Flees: return Runs(since) * Mathf.Lerp(0.6f, 0.9f, since / WoodsTimes.Chase);
            case WoodsLoop.Sea: return IsOpen ? 0.8f : 0f;
            // Whoever stands at the edge hears single ones. While nothing moves they hold their breath as well.
            case WoodsLoop.Damned: return IsOpen ? IsWaiting(since) ? 0.15f : 0.9f : 0f;
            case WoodsLoop.Crowd: return IsOpen && !IsWaiting(since) ? Rise(4f, -16f, now.Eye.x) : 0f;
            case WoodsLoop.Sap: return stage == WoodsStage.Tree ? 0.55f + 0.45f * now.Pulled : 0f;
            case WoodsLoop.Tears: return stage == WoodsStage.Tree ? tears : 0f;
            default: throw new ArgumentException($"There is no sound for {loop}.");
        }
    }

    bool IsOpen => stage is WoodsStage.Rim or WoodsStage.Tree or WoodsStage.Chase;
    // Until he is loose there is nothing but the heart. And each time that something holds him, everything holds.
    bool IsWaiting(float since) => stage == WoodsStage.Chase && since < WoodsChase.Loose;
    float Runs(float since)
    {
        if (stage != WoodsStage.Chase || since < WoodsChase.Loose) return 0f;
        WoodsChase.ManAt(since, out float held);
        return 1f - 0.75f * held;
    }

    // It comes back slowly, and the next one takes over within a few metres.
    float Night(float since, float z, float from, float to) => stage != WoodsStage.Rings ? 0f : 0.9f * Rise(1f, 16f, since) * Mathf.Sqrt((from <= 0f ? 1f : Rise(from - 3f, from + 3f, z)) * (1f - Rise(to - 3f, to + 3f, z)));

    // What is left of the ring while he screams.
    float Under => Mathf.Lerp(0.3f, 1f, Rise(SilentAfterCry - 0.6f, SilentAfterCry + 1f, cried));

    static float Tight(float z) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WoodsMap.HolesFrom, WoodsMap.HolesFrom + 2.5f, z)) * (1f - Rise(WoodsMap.HolesTo - 1f, WoodsMap.HolesTo + 0.5f, z));

    static float Near(Vector3 eye, Vector3 place) => SongNear / Mathf.Max(SongNear, (eye - place).magnitude);

    // ---- What happens

    void Ask(int which, WoodsMoment now)
    {
        Cue cue = cues[which];
        int k = cue.Every > 0f ? Mathf.Max(0, Mathf.FloorToInt((now.Since - cue.From) / cue.Every)) : 0;
        // The one before may still have to come, when it wanders.
        for (int i = Mathf.Max(0, k - 1); i <= k; i++)
        {
            float at = cue.From + i * cue.Every + cue.Wander * Chance(which, i);
            if (before < at && now.Since >= at) Say(cue.Name, cue.At, cue.Loud * (cue.IsSudden ? Gentle(now) : 1f), now, which * 31 + i);
        }
    }

    static float Gentle(WoodsMoment now) => Mathf.Lerp(0.45f, 1f, now.Calm);

    void Say(string name, WoodsFrom from, float loud, WoodsMoment now, int seed) => Said.Add(new WoodsSaid(name, from, Place(from, now, seed), loud));

    static Vector3 Place(WoodsFrom from, WoodsMoment now, int seed)
    {
        switch (from)
        {
            case WoodsFrom.Gate: return WoodsMap.Gate + new Vector3(0f, 4f, 0f);
            case WoodsFrom.Giant: return new Vector3(-60f, 20f, 30f);
            case WoodsFrom.Mouth: return WoodsMap.WayOut + new Vector3(0f, 2f, 0f);
            case WoodsFrom.Trunk: return WoodsMap.Trunk + new Vector3(0f, 2f, 0f);
            case WoodsFrom.Behind: return now.Eye - now.Ahead * 2.2f - new Vector3(0f, 1.5f, 0f);
            case WoodsFrom.Head: return now.Eye;
            default:
                float turn = Chance(seed, 7) * 2f * Mathf.PI, far = from == WoodsFrom.Close ? 1.2f : 5f + 6f * Chance(seed, 3);
                return now.Eye + new Vector3(Mathf.Sin(turn) * far, from == WoodsFrom.Close ? 0f : 2f * Chance(seed, 5), Mathf.Cos(turn) * far);
        }
    }

    // From the second round on there is one step too many when somebody stands still.
    void Walk(WoodsMoment now)
    {
        float speed = now.Delta > 0f ? (now.Eye - eye).magnitude / now.Delta : 0f, was = walked;
        walked = Mathf.Lerp(walked, speed, 1f - Mathf.Exp(-8f * now.Delta));
        if (stage != WoodsStage.Rings || now.Eye.z < WoodsMap.Rings[1]) return;
        if (was >= Walks && walked < Walks) untilStep = StepAfter;
        if (untilStep > 0f && (untilStep -= now.Delta) <= 0f) Say(Late, WoodsFrom.Behind, 0.8f, now, 0);
    }

    // Every jerk is a scream, and then all trees scream along, one after the other and from everywhere.
    void Pull(WoodsMoment now)
    {
        float speed = now.Delta > 0f ? Mathf.Abs(now.Pulled - pulled) / now.Delta : 0f;
        pulled = now.Pulled;
        tears = Mathf.Lerp(tears, Mathf.Clamp01(speed * 9f), 1f - Mathf.Exp(-6f * now.Delta));
        int done = Mathf.FloorToInt(now.Pulled * Jerks + 0.001f);
        bool isNew = done > jerks;
        jerks = done;
        if (!isNew || cried < CriesEvery) return;
        cried = 0f;
        float gentle = Gentle(now);
        Say(Gives, WoodsFrom.Trunk, 0.7f * gentle, now, done);
        Say(Cry, WoodsFrom.Trunk, gentle, now, done);
        for (int i = 0; i < 5; i++) waiting.Add((0.35f + 0.3f * i + 0.25f * Chance(done, i), new WoodsSaid(TreesCry, WoodsFrom.Around, Place(WoodsFrom.Around, now, done * 17 + i), gentle * (0.75f + 0.08f * done))));
    }

    void Come(WoodsMoment now)
    {
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            (float left, WoodsSaid said) = waiting[i];
            waiting[i] = (left - now.Delta, said);
            if (left - now.Delta > 0f) continue;
            Said.Add(said);
            waiting.RemoveAt(i);
        }
    }
}
