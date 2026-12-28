using System;
using UnityEngine;

[Serializable]
public class CandlesState : HeldState
{
    // A bit for every candle that burns, and for every one that the wind does not get any more.
    public int Lit, Steady;
    // How many times the wind came.
    public int Gusts;
    // Which hatch stands open, or -1, and whether a second one was blown open already.
    public int Open = -1;
    public bool HasBlown;
}

// The arched corridor, alone: four candles, and after every match a wind out of the far end that blows out what nobody shields. In the dark of it somebody stands there, every time nearer. The draught comes in at a hatch that rattles: whoever shuts it can light the rest in peace, until another one is blown open.
[DefaultExecutionOrder(27)]
public class WindCandles : HeldChore<CandlesState>
{
    const int Candles = 4, Hatches = 3;
    const float Shuts = 0.9f, Ajar = 48f, HatchHeard = 5f;
    // Seconds: to light one, from the whistle to the wind, and how long it is dark.
    const float Lights = 0.7f, Warns = 1.6f, Dark = 1.4f;
    const float MatchHeard = 3f, OutHeard = 14f;
    const float Bright = 0.4f;
    // From the wick: the tip of the taper, and a hand on the side of the wind.
    static readonly Vector3 Shelter = new Vector3(0f, 0.045f, 0.1f);

    public Transform[] Wicks, Flames, Tapers;
    public Light[] Lamps;
    // Of the taper, from where the hand has it.
    public Vector3 TaperTip;
    // The doors in front of the draught, and where they hang.
    public Transform[] Leaves;
    // On the floor, from the far end on.
    public Vector3[] Stands;

    readonly float[] sizes = new float[Candles];
    float windAt = float.PositiveInfinity, lighting;
    // How long ago the whistle was heard here.
    float since = float.PositiveInfinity;
    int gusts = -1, lit = -1, open = -1;
    readonly float[] turned = new float[Hatches];
    bool hasLit, hasCome;

    protected override int Handles => Candles + Hatches;
    protected override Vector3 Stand(int handle) => InRoom(handle < Candles ? Wicks[handle] : Leaves[handle - Candles]);

    static bool Has(int bits, int i) => (bits >> i & 1) != 0;

    protected override void Begin(float much)
    {
        for (int i = 0; i < Mathf.FloorToInt(much * Candles + 0.01f); i++) State.Lit = State.Steady = State.Steady | 1 << i;
        windAt = float.PositiveInfinity;
        (State.Open, State.HasBlown) = (Dice().Next(Hatches), much >= 0.49f);
    }

    static int CountOf(int bits)
    {
        int count = 0;
        for (int i = 0; i < Candles; i++) if (Has(bits, i)) count++;
        return count;
    }

    // What burns now goes out no more.
    void Settle()
    {
        State.Steady = State.Lit;
        State.Much = CountOf(State.Steady) / (float)Candles;
        if (State.HasBlown || State.Open >= 0 || CountOf(State.Steady) != Candles / 2) return;
        State.HasBlown = true;
        State.Open = Dice().Next(Hatches);
        State.Open = (State.Open + 1) % Hatches;
    }

    public override string PromptOf(int handle)
    {
        if (handle >= Candles) return IsOpen && State.Open == handle - Candles && MayGrab(handle) ? "Push the hatch shut" : "";
        if (!IsOpen || Has(State.Steady, handle) || !MayGrab(handle)) return "";
        return State.Open < 0 ? "Light it" : Has(State.Lit, handle) ? "Shield the flame" : "Light it, and shield it";
    }

    public override HandMove MoveOf(int handle) => HandMove.Hold;

    protected override void Grabbed(int handle) => (lighting, hasLit) = (0f, false);

    protected override void Handle(float delta)
    {
        if (Mine < 0) return;
        lighting += delta;
        if (Mine >= Candles)
        {
            if (State.Open != Mine - Candles) LetGo(Mine);
            else if (lighting > Shuts && !hasLit)
            {
                hasLit = true;
                Noise(HatchHeard);
                Say(HeldWish.Step, Mine);
            }
            return;
        }
        if (Has(State.Steady, Mine))
        {
            LetGo(Mine);
            return;
        }
        if (Has(State.Lit, Mine) || hasLit && lighting < Lights + 0.5f || lighting < Lights) return;
        (hasLit, lighting) = (true, Lights);
        Noise(MatchHeard);
        Say(HeldWish.Step, Mine);
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.Which >= Candles && ask.Which < Candles + Hatches && State.Open == ask.Which - Candles && State.Hold[ask.Which] == body)
        {
            State.Open = -1;
            Settle();
            return;
        }
        if (ask.Which < 0 || ask.Which >= Candles || Has(State.Lit, ask.Which) || State.Hold[ask.Which] != body) return;
        State.Lit |= 1 << ask.Which;
    }

    protected override void Go(float delta)
    {
        if (State.Open < 0)
        {
            windAt = float.PositiveInfinity;
            if (State.Lit == State.Steady) return;
            Settle();
            Changed();
            return;
        }
        // Only when there is something for it to blow out.
        if (State.Lit != State.Steady && windAt == float.PositiveInfinity)
        {
            windAt = Warns;
            State.Gusts++;
            Changed();
        }
        windAt -= delta;
        if (windAt > 0f) return;
        windAt = float.PositiveInfinity;
        int before = State.Lit;
        for (int i = 0; i < Candles; i++)
        {
            if (!Has(State.Lit, i) || Has(State.Steady, i)) continue;
            if (State.Hold[i] >= 0) State.Steady |= 1 << i;
            else State.Lit &= ~(1 << i);
        }
        State.Much = CountOf(State.Steady) / (float)Candles;
        if (State.Lit != before) Blunder(Stand(0), OutHeard);
        Changed();
    }

    protected override void Show(float delta)
    {
        if (gusts >= 0 && State.Gusts > gusts && IsOpen)
        {
            (since, hasCome) = (0f, false);
            Sound("Chore wind comes", World(Stands[0]) + Vector3.up * 1.6f, 1f);
        }
        gusts = Counted(State.Gusts);
        ShowHatches(delta);
        since += delta;
        bool isDark = IsOpen && since > Warns && since < Warns + Dark;
        // It leans before the wind is there, and lies down in it.
        float blows = !IsOpen ? 0f : since < Warns ? 0.45f * since / Warns : 1f - Mathf.Clamp01((since - Warns) / Dark);
        if (IsOpen) Light.Show(isDark ? 0.88f : 0.3f, new Color(0.8f, 0.92f, 1f));
        if (isDark && !hasCome)
        {
            hasCome = true;
            Shape.Come(Stands[Mathf.Min(State.Gusts - 1, Stands.Length - 1)], true);
        }
        else if (!isDark && Shape.IsThere && since < Warns + Dark + 0.5f) Shape.Go();

        int now = State.IsOn ? State.Lit : 0;
        for (int i = 0; i < Candles; i++)
        {
            bool isLit = Has(now, i), isSteady = State.IsOn && Has(State.Steady, i);
            if (lit >= 0 && isLit != Has(lit, i) && IsHeard) Sound(isLit ? "Chore match" : "Chore flame out", Wicks[i].position, isLit ? 0.6f : 0.5f);
            sizes[i] = Mathf.MoveTowards(sizes[i], !isLit ? 0f : isSteady ? 1f : 0.55f, delta * (isLit ? 1.2f : 5f));
            if (IsOpen && State.Open >= 0) blows = Mathf.Max(blows, 0.1f);
            Burn(i, isSteady || IsHeld(i) ? 0.25f * blows : blows);
        }
        lit = Counted(now);
        for (int body = 0; body < Tapers.Length; body++) Taper(body);
    }

    // The one that is open hits its frame, and that is how it is found.
    void ShowHatches(float delta)
    {
        int now = IsOpen ? State.Open : -1;
        if (now != open && IsHeard && KnowsAll) Sound(now >= 0 ? "Chore wind comes" : "Door shuts", Leaves[now >= 0 ? now : open].position, 0.7f, now >= 0 ? 1.2f : 1.4f);
        open = now;
        for (int i = 0; i < Hatches; i++)
        {
            bool isPushed = now == i && Holder(Candles + i) >= 0;
            float beats = Mathf.PerlinNoise(Time.time * 1.7f, i * 9f), goal = now != i ? 0f : isPushed ? 6f : Ajar * (0.25f + beats) + 5f * Mathf.Sin(Time.time * 23f) * beats;
            turned[i] = Mathf.Lerp(turned[i], goal, ChoreKit.Near(isPushed ? 5f : 14f, delta));
            Leaves[i].localRotation = Quaternion.Euler(0f, -turned[i], 0f);
            if (now == i && IsHeard) Mixer.Here.Keep("Chore wood groans", Leaves[i], isPushed ? 1f : 0.8f, 1.15f);
            if (isPushed) ChoreHands.Now.Put(Holder(Candles + i), 1, Leaves[i], new Vector3(0.24f, 0f, 0.03f), ChoreHands.Flat(1, Vector3.up, Vector3.back), true);
        }
    }

    // Out of the wind is towards -z.
    void Burn(int i, float blows)
    {
        bool isSeen = sizes[i] > 0.01f && Room.IsShown;
        Set(Flames[i], isSeen);
        Lamps[i].enabled = isSeen;
        if (!isSeen) return;
        float lick = Mathf.PerlinNoise(Time.time * (5f + 9f * blows), i * 5f), size = sizes[i] * (1f - 0.45f * blows * lick);
        Flames[i].localScale = new Vector3(size, size * (0.8f + 0.45f * lick), size);
        Flames[i].localRotation = Quaternion.Euler(-68f * blows - 7f + 14f * lick, 0f, Mathf.PerlinNoise(Time.time * 3f, i * 2f) * 14f - 7f);
        Lamps[i].intensity = Bright * size * (0.85f + 0.15f * lick);
    }

    // In the right hand of whoever is at a candle; the left one keeps the wind off.
    void Taper(int body)
    {
        int at = -1;
        for (int i = 0; i < Candles; i++) if (IsOpen && (Holder(i) == body || body == Me && Mine == i)) at = i;
        Set(Tapers[body], at >= 0 && IsHeard && Crew.Now.IsPlaying(body));
        if (at < 0 || !IsHeard || !Crew.Now.IsPlaying(body)) return;
        Vector3 wick = Wicks[at].position, from = Crew.Now.Bodies[body].transform.position - wick;
        from.y = 0f;
        Quaternion facing = Quaternion.LookRotation(-from);
        bool isLit = Has(State.Lit, at);
        Quaternion turn = facing * Quaternion.Euler(isLit ? 8f : 38f, 0f, isLit ? 0f : 22f);
        Vector3 tip = wick + facing * (isLit ? new Vector3(0.2f, -0.06f, -0.14f) : new Vector3(0.012f, 0.03f + 0.008f * Mathf.Sin(Time.time * 9f), -0.012f));
        Tapers[body].SetPositionAndRotation(tip - turn * TaperTip, turn);
        ChoreHands.Now.Put(body, 1, Tapers[body], Vector3.zero, Around(Vector3.up, new Vector3(-0.8f, 0f, 0.6f)), true);
        // Between the flame and the far end; whoever stands there himself holds it before him.
        Transform room = Room.transform;
        ChoreHands.Now.Put(body, 0, Wicks[at], Wicks[at].InverseTransformPoint(wick + room.TransformDirection(Shelter)), Quaternion.Inverse(Wicks[at].rotation) * ChoreHands.Flat(0, (Vector3.up * 0.8f + facing * Vector3.forward * 0.6f).normalized, room.TransformDirection(Vector3.back)), false);
    }
}
