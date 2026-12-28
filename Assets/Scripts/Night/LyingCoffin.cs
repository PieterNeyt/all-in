using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class CoffinState : ChoreState
{
    // Who has the hammer, or -1.
    public int Nailer = -1;
    // Of the hammer, in degrees; and how often it came down, the last time well or badly.
    public float Swing;
    public int Blows;
    public bool WasGood;
    // How often it heaved in there.
    public int Heaves;
    // At which candles a nail lies tonight, and which of those are taken: a bit for each.
    public int Lie, Taken;
}

[Serializable]
public struct CoffinAsk
{
    public LyingCoffin.Act What;
    public float Much;
}

// Alone: a coffin that has to be nailed shut, and somebody in it who does not agree. The nails lie at the candles around, each one has to be found first. Up with the mouse raises the hammer, down brings it down. A blow on a lid that stands open only shuts it, with a scream.
public class LyingCoffin : ChoreWork<CoffinState, CoffinAsk>
{
    public enum Act { Hammer, Swing, Good, Bad, Down, Nail }

    const float Highest = 78f, PerTurn = 2.6f, Falls = 260f, LeastLift = 10f, WholeLift = 45f;
    // Of one nail: a weak blow and a strong one.
    const float LeastGain = 0.34f, MostGain = 0.5f, Bounce = 16f, Recovers = 0.2f;
    const float Loud = 6f, FaultLoud = 14f, ThisSide = 1.5f, Stands = 0.6f, GripLong = 0.27f, HeadHalf = 0.052f, Tapped = 0.1f, NailLong = 0.062f, Bent = 34f;
    // Seconds of one heave: it scrapes first, then the lid is up until it drops.
    const float Warns = 0.5f, Comes = 0.15f, Drops = 1.2f, Shuts = 0.1f, OverAfter = Drops + Shuts;
    const float Least = 5f, Most = 8f, Lone = 9f, Angle = 9f, UpFrom = 0.2f;
    // The last word, after the last nail: seconds until each knock.
    static readonly float[] Knocks = { 1.6f, 1.95f, 2.3f };

    // Where every nail goes in, in their order: y out of the wood, z away from whoever hammers.
    public Transform[] Spots, Nails;
    public Transform Hammer, NailHandle, Lid, Fingers;
    // On the floor, one at every candle.
    public Transform[] Lying;
    public Sparks Sparks;
    public ChoreLight Light;
    // From the middle to the edge on which the lid turns, and how high that is.
    public float Edge, Rim;

    readonly ChoreAhead ahead = new ChoreAhead();
    float swing, highest, untilTell, shownSwing, bend, recovers, untilHeave = 3f, up, side = 1f, sinceHeave = 100f, sinceDone = 100f;
    int shownBlows = -1, shownHeaves = -1;

    int Next => Mathf.Min((int)(ahead.Done * Spots.Length + 0.0001f), Spots.Length - 1);
    bool IsShut => up < UpFrom;
    static int Count(int bits)
    {
        int count = 0;
        for (; bits != 0; bits &= bits - 1) count++;
        return count;
    }
    static bool Has(int bits, int i) => (bits >> i & 1) != 0;
    bool HasNail => Count(State.Taken) > Next;

    Vector3 NailerAt
    {
        get
        {
            Vector3 at = InRoom(Spots[Next]), back = Room.transform.InverseTransformDirection(Spots[Next].forward);
            at -= new Vector3(back.x, 0f, back.z).normalized * Stands;
            return new Vector3(at.x, 0f, at.z);
        }
    }

    // ---- Where it is decided

    protected override void Deal(float progress)
    {
        System.Random dice = Dice();
        int[] at = Enumerable.Range(0, Lying.Length).OrderBy(_ => dice.Next()).Take(Spots.Length).ToArray();
        int used = Mathf.CeilToInt(progress * Spots.Length - 0.01f);
        for (int i = 0; i < at.Length; i++)
        {
            State.Lie |= 1 << at[i];
            if (i < used) State.Taken |= 1 << at[i];
        }
    }

    protected override void Decide()
    {
        if (State.Nailer >= 0 && !(IsOpen && HasNail && CanWork(State.Nailer, NailerAt, ThisSide + 0.8f)))
        {
            State.Nailer = -1;
            Changed();
        }
        if (!IsOpen || (untilHeave -= Time.deltaTime) > 0f) return;
        untilHeave = State.Nailer >= 0 ? UnityEngine.Random.Range(Least, Most) : Lone;
        State.Heaves++;
        Changed();
    }

    protected override void Judge(CoffinAsk ask, int body)
    {
        if (!IsOpen) return;
        if (ask.What == Act.Nail)
        {
            int which = (int)ask.Much;
            if (which < 0 || which >= Lying.Length || !Has(State.Lie & ~State.Taken, which) || !CanWork(body, InRoom(Lying[which]), Reach)) return;
            State.Taken |= 1 << which;
            // It hears that you found one.
            State.Heaves++;
        }
        else if (ask.What == Act.Hammer)
        {
            if (State.Nailer >= 0 || !HasNail || !CanWork(body, NailerAt, ThisSide)) return;
            (State.Nailer, State.Swing) = (body, 0f);
        }
        else
        {
            if (State.Nailer != body) return;
            if (ask.What == Act.Down) State.Nailer = -1;
            else if (ask.What == Act.Swing) State.Swing = ask.Much;
            else (State.Swing, State.Blows, State.WasGood) = (0f, State.Blows + 1, ask.What == Act.Good);
            if (ask.What == Act.Bad) Blunder(NailerAt, FaultLoud);
        }
        Changed();
    }

    // ---- The hands of whoever plays here

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (handle > 0) return "Take the coffin nail";
        if (State.Nailer >= 0 && State.Nailer != Me) return Prompts.No($"{NameOf(State.Nailer)} has the hammer");
        if (State.Nailer == Me) return IsShut ? "Mouse up, and hit it down" : Prompts.No("Not while it is open");
        if (!HasNail) return Prompts.No("No nail. They lie at the candles on the floor");
        return CanWork(Me, NailerAt, ThisSide) ? "Hammer the nail in" : Prompts.No("Not from this side");
    }

    public override HandMove MoveOf(int handle) => handle == 0 && State.Nailer == Me && IsShut ? HandMove.UpDown : HandMove.None;

    public override bool IsHeldAt(int handle) => handle == 0 && IsOpen && HasNail && (State.Nailer == Me || State.Nailer < 0 && CanWork(Me, NailerAt, ThisSide));

    public override void Use(int handle)
    {
        if (handle > 0) Ask(new CoffinAsk { What = Act.Nail, Much = handle - 1 });
        else if (IsHeldAt(handle) && State.Nailer != Me) Ask(new CoffinAsk { What = Act.Hammer });
    }

    public override void LetGo(int handle) => Ask(new CoffinAsk { What = Act.Down });

    protected override void Handle(float delta)
    {
        if (State.Nailer != Me || !HasNail)
        {
            (swing, highest, recovers) = (0f, 0f, 0f);
            return;
        }
        float moved = Hands().y * PerTurn;
        Lead(Room.transform.TransformPoint(NailerAt), Spots[Next].position, delta);
        recovers -= delta;
        if (recovers > 0f) return;
        float before = swing;
        // Once it falls it falls by itself too.
        swing = Mathf.Clamp(swing + moved - (moved < 0f && swing > 0f ? Falls * delta : 0f), 0f, Highest);
        highest = Mathf.Max(highest, swing);
        if (swing <= 0f && before > 0f)
        {
            if (highest > LeastLift) Strike(Mathf.Clamp01(highest / WholeLift));
            highest = 0f;
        }
        if ((untilTell -= delta) > 0f) return;
        untilTell = 0.08f;
        Ask(new CoffinAsk { What = Act.Swing, Much = swing });
    }

    void Strike(float power)
    {
        recovers = Recovers;
        bool isGood = IsShut;
        Struck(isGood, power);
        shownBlows = State.Blows + 1;
        Ask(new CoffinAsk { What = isGood ? Act.Good : Act.Bad });
        if (!isGood) return;
        Noise(Loud);
        float left = (Next + 1f) / Spots.Length - ahead.Done, much = Mathf.Min(left, Mathf.Lerp(LeastGain, MostGain, power) / Spots.Length);
        ahead.Add(much);
        Chores.Now.Work(Chore.Task, Chores.Long * much);
    }

    // ---- What everybody sees

    void Struck(bool isGood, float power)
    {
        Vector3 at = Spots[Next].position;
        Sound(isGood ? "Nail struck" : "Nail bends", at, Mathf.Lerp(0.6f, 1f, power), UnityEngine.Random.Range(0.93f, 1.07f));
        bend = isGood ? 0f : Bent * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
        if (isGood)
        {
            Sparks.transform.SetPositionAndRotation(at + Spots[Next].up * 0.03f, Quaternion.LookRotation(Spots[Next].up));
            Sparks.Throw(3);
            return;
        }
        // On his fingers.
        sinceHeave = OverAfter;
        Sound("Coffin thumps", at);
        Sound("Muffled scream", Lid.position, 0.7f);
    }

    protected override void Show(float delta)
    {
        // Before the host has been heard nothing is new, only unknown.
        if (!KnowsAll) return;
        ahead.Step(State.IsOn ? Chores.Now.Progress(Chore.Task) : 0f, IsOpen, delta);
        if (shownBlows < 0) (shownBlows, shownHeaves) = (State.Blows, State.Heaves);
        if (State.Blows > shownBlows && State.Nailer != Me) Struck(State.WasGood, 0.8f);
        shownBlows = State.Blows;
        sinceHeave += delta;
        if (State.Heaves > shownHeaves)
        {
            sinceHeave = 0f;
            Sound("Coffin scrapes", Spots[Next].position, 0.8f, UnityEngine.Random.Range(0.9f, 1.1f));
        }
        shownHeaves = State.Heaves;
        ShowLid();
        for (int i = 0; i < Lying.Length; i++)
        {
            bool isLying = IsOpen && Has(State.Lie & ~State.Taken, i);
            if (Lying[i].gameObject.activeSelf && !isLying && IsOpen) Sound("Nail bends", Lying[i].position, 0.25f, 1.5f);
            Lying[i].gameObject.SetActive(isLying);
        }
        for (int i = 0; i < Nails.Length; i++)
        {
            float deep = Mathf.Clamp01(ahead.Done * Nails.Length - i);
            bool isThere = State.IsOn && i <= Next && i < Count(State.Taken);
            Nails[i].gameObject.SetActive(isThere);
            if (!isThere) continue;
            Nails[i].localPosition = Vector3.up * NailLong * (1f - deep) * (1f - Tapped);
            Nails[i].localRotation = i == Next && !IsDone ? Quaternion.Euler(0f, 0f, bend) : Quaternion.identity;
        }
        NailHandle.gameObject.SetActive(IsOpen);
        NailHandle.SetPositionAndRotation(Spots[Next].position, Spots[Next].rotation);
        ShowHammer(delta);
        if (IsOpen && State.Nailer >= 0) Light.Show(Mathf.Lerp(0.3f, 0.62f, ahead.Done), new Color(0.78f, 0.86f, 1f));
        Knock(delta);
    }

    void ShowHammer(float delta)
    {
        bool isHeld = IsOpen && State.Nailer >= 0;
        Hammer.gameObject.SetActive(isHeld);
        if (!isHeld) return;
        // Down on the wood it springs back a little.
        shownSwing = State.Nailer == Me ? swing + Bounce * Mathf.Clamp01(recovers / Recovers) : Mathf.Lerp(shownSwing, State.Swing, 1f - Mathf.Exp(-(State.Swing < shownSwing ? 26f : 12f) * delta));
        Transform spot = Spots[Next];
        float high = Nails[Next].localPosition.y + HeadHalf, lift = shownSwing / Highest;
        Hammer.SetPositionAndRotation(spot.TransformPoint(0.02f * lift, high + 0.1f * lift, -GripLong - 0.05f * lift), spot.rotation * Quaternion.Euler(-shownSwing, 0f, 0f));
        ChoreHands.Now.Put(State.Nailer, 1, Hammer, Vector3.zero, Quaternion.identity, true);
        ChoreHands.Now.Put(State.Nailer, 0, spot, new Vector3(-0.17f, 0.012f, -0.1f), ChoreHands.Flat(0, Vector3.forward, Vector3.down), false);
    }

    // It comes up at the side where the next nail has to go in.
    void ShowLid()
    {
        float t = sinceHeave;
        up = IsOpen ? Mathf.SmoothStep(0f, 1f, (t - Warns) / Comes) * (1f - Mathf.SmoothStep(0f, 1f, (t - Drops) / Shuts)) : 0f;
        if (up > 0.5f && t < Drops) up -= 0.18f * Mathf.PerlinNoise(t * 14f, State.Heaves);
        Vector3 spot = Spots[Next].localPosition;
        if (up < UpFrom && !IsDone) side = Mathf.Sign(spot.x);
        var hinge = new Vector3(-side * Edge, Rim, 0f);
        Quaternion turned = Quaternion.Euler(0f, 0f, side * Angle * up * (1f - 0.45f * ahead.Done));
        Lid.localRotation = turned;
        Lid.localPosition = hinge + turned * (new Vector3(0f, Rim, 0f) - hinge);
        Fingers.gameObject.SetActive(up > 0.15f);
        Fingers.localPosition = new Vector3(side * Mathf.Lerp(Edge - 0.09f, Edge, up), Rim, spot.z - 0.24f * Mathf.Sign(spot.z));
        // Over the rim and down the outside.
        Fingers.localRotation = Quaternion.Euler(0f, side * 90f, 180f);
    }

    // Nailed in, he knocks, as one does at a door.
    void Knock(float delta)
    {
        float before = sinceDone;
        sinceDone += delta;
        foreach (float at in Knocks) if (before < at && sinceDone >= at) Sound("Polite knock", Lid.position, 0.7f);
    }

    protected override void Finished() => sinceDone = 0f;
}
