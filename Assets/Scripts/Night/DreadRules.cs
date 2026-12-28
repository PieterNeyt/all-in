using System;

// Small things that are not right. Only one computer sees or hears them, and none of them does anything.
public enum Fright : byte { LateStep, Breath, Shape, Portraits, Whisper, Knock, Lamp, DoorAgain }

// How it is with whoever plays here, a few times a second.
public struct DreadSense
{
    // Outside with the clock running. Hands free as well: not in a cutscene, not tied, not held.
    public bool IsOut;
    // Metres that he would have to walk to you; infinite when there is no way.
    public float Far;
    // He goes after you, or he has or hunts somebody: then there is noise enough.
    public bool IsHunted, IsBusy;
    public bool IsHidden, IsAlone, HasDeed;
    // From 0 to 1, as Night.Danger.
    public float Late;
}

// The director, without anything of a scene. It knows how near he is, how long it has been quiet and how alone somebody is;
// it lets that grow, chooses one small thing, and lets go again. It never touches him: he stays as fair as he was.
public class DreadRules
{
    // It falls silent when he is this near, by the way he has to walk, and ends a little further away, so that it does not stutter. Once or twice a night it does so without him: or a night full of noise would be safe.
    public const float HushFrom = 11f, HushTo = 14f;
    // In seconds: nothing before this, after this much of the night the clock does it, and the rest after he was near or after a fright.
    public const float First = 30f, Rests = 30f, RestsAfterHim = 35f;
    public const float Last = 0.8f;
    // What has to grow before the next one, how much slower it grows among friends and how much faster late in the night.
    const float Least = 5f, Most = 20f, Together = 0.6f, Later = 1.6f;
    // How long one of them waits for its moment before another one gets a turn.
    const float Patience = 9f;
    // Near for this long before the silence falls, and then at least this long.
    const float Notices = 0.5f, HushLeast = 5f;
    // Without him: how long after the last one at least and at most, how long it lasts, and how often in a night.
    const float FalseLeast = 80f, FalseMost = 200f, FalseFor = 7f;
    const int MostFalse = 2;
    // In one night.
    const int MostOfAll = 9, MostOfFewer = 4;
    static readonly Fright[] all = (Fright[])Enum.GetValues(typeof(Fright));

    readonly Random chance;
    // How often somebody had each of them, over all nights: what is new comes first.
    readonly int[] times = new int[all.Length];
    readonly bool[] isUsed = new bool[all.Length];
    float outside, rest, grown, wanted, waits;
    float near, hushed, calm;
    float untilFalse, inFalse;
    int count, falses;
    Fright? last;

    public DreadRules(int seed)
    {
        chance = new Random(seed);
        Begin();
    }

    public bool IsHushed { get; private set; }
    // Waits for its moment.
    public Fright? Ready { get; private set; }
    // Quiet for long enough that something may happen, also something that another part of the game has.
    public bool IsRested => rest <= 0f;
    public int Count => count;

    public void Begin()
    {
        Array.Clear(isUsed, 0, isUsed.Length);
        (outside, rest, near, hushed, calm, count, Ready, IsHushed) = (0f, 0f, 0f, 0f, Rests, 0, null, false);
        (falses, inFalse) = (0, 0f);
        DrawFalse();
        Draw();
    }

    void DrawFalse() => untilFalse = FalseLeast + (FalseMost - FalseLeast) * (float)chance.NextDouble();

    void Draw() => (grown, wanted) = (0f, Least + (Most - Least) * (float)chance.NextDouble());

    public void Step(float delta, DreadSense now, bool isFewer)
    {
        Hush(delta, now);
        rest -= delta;
        calm += delta;
        if (!now.IsOut)
        {
            Ready = null;
            return;
        }
        outside += delta;
        if (IsHushed || now.IsHunted || now.Far < HushTo)
        {
            // He is the fright himself. After him comes the relief, and that is left alone.
            (Ready, rest) = (null, Math.Max(rest, RestsAfterHim));
            return;
        }
        // Whoever sits in the dark behind a door, when he has just gone: the best moment there is, so it only waits for the last fright.
        bool isListening = now.IsHidden && !isFewer && !isUsed[(int)Fright.Breath] && last != Fright.Breath && calm > Rests;
        if (outside < First || now.Late > Last || rest > 0f && !isListening || count >= (isFewer ? MostOfFewer : MostOfAll))
        {
            Ready = null;
            return;
        }
        if (isListening)
        {
            Ready = Fright.Breath;
            return;
        }
        grown += delta * (now.IsAlone ? 1f : Together) * (1f + (Later - 1f) * now.Late);
        if (grown < wanted) return;
        waits -= delta;
        if (Ready != null && waits > 0f && Fits(Ready.Value, now, isFewer)) return;
        (Ready, waits) = (Choose(now, isFewer), Patience);
    }

    void Hush(float delta, DreadSense now)
    {
        bool mayBe = now.IsOut && !now.IsHunted && !now.IsBusy;
        near = mayBe && now.Far < HushFrom ? near + delta : 0f;
        hushed = IsHushed ? hushed + delta : 0f;
        IsHushed = mayBe && (IsHushed ? now.Far < HushTo || hushed < HushLeast || inFalse > 0f : near > Notices);
        inFalse -= delta;
        if (!mayBe || IsHushed || falses >= MostFalse || (untilFalse -= delta) > 0f) return;
        falses++;
        DrawFalse();
        (IsHushed, inFalse) = (true, FalseFor);
    }

    static bool Fits(Fright one, DreadSense now, bool isFewer)
    {
        if (now.IsHidden) return one == Fright.Breath && !isFewer;
        return one switch
        {
            Fright.Breath => false,
            Fright.Whisper => now.HasDeed && !isFewer,
            Fright.Shape => now.IsAlone && !isFewer,
            // Friends make steps and doors of their own.
            Fright.LateStep or Fright.DoorAgain => now.IsAlone,
            _ => true,
        };
    }

    Fright? Choose(DreadSense now, bool isFewer)
    {
        float Worth(Fright one) => isUsed[(int)one] || one == last || one == Ready || !Fits(one, now, isFewer) ? 0f : (one == Fright.Whisper ? 3f : 1f) / (1f + 2f * times[(int)one]);
        float whole = 0f;
        foreach (Fright one in all) whole += Worth(one);
        float left = whole * (float)chance.NextDouble();
        foreach (Fright one in all)
        {
            float worth = Worth(one);
            if (worth == 0f) continue;
            left -= worth;
            if (left <= 0f) return one;
        }
        return null;
    }

    // It stands ready somewhere and only has to be seen.
    public void Wait() => waits = Patience;

    // Seen or heard.
    public void Happened(Fright what)
    {
        (last, isUsed[(int)what]) = (what, true);
        times[(int)what]++;
        Startled();
    }

    // By this or by something else in the game: from the beginning again.
    public void Startled()
    {
        (rest, calm, Ready) = (Rests, 0f, null);
        count++;
        Draw();
    }
}
