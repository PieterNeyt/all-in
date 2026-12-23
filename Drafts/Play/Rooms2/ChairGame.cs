using System;
using System.Linq;
using UnityEngine;

public enum ChairWish : byte { Sit, Rise, Pull }

public struct ChairAsk
{
    public ChairWish What;
    public int Which;
}

// The chair room, a game of weight: the thin one stands on a chair below a cord, the strong one sits down on the chair beside it, and up he goes. Do not get up now.
[DefaultExecutionOrder(-25)]
public class ChairGame : RoomGame<ChairState, ChairAsk>
{
    // Handles from here on are cords, below it places.
    public const int CordFrom = 1000;
    const float SeatHigh = 0.45f, Climbs = 0.8f, Falls = 5f, DarkFrom = 0.15f, DarkTo = 1.7f, CordFall = 0.35f;
    // Whoever sits has his feet this far below the floor; his knees do the rest.
    const float ThinSinks = 0.42f, StrongSinks = 0.24f;

    public ChairCrowd Crowd;
    public int[] Below, Beside;
    public Transform[] Cords;

    ChairRules rules;
    Vector3[] cordRests;
    float[] mass, full;
    readonly float[] lifts = new float[ChairRules.Cords], high = new float[2], pulledFor = new float[ChairRules.Cords];
    int pulled, drops;
    int[] sits = { -1, -1 };
    float dark = 10f, untilCreak, waits;
    bool isShown;

    public override bool IsDone => State.Pulled == (1 << ChairRules.Cords) - 1;
    protected override int Progress => State.Pulled;

    void Awake()
    {
        cordRests = Array.ConvertAll(Cords, c => c.localPosition);
        full = Array.ConvertAll(Room.Lamps, l => l.intensity);
    }

    protected override void Start()
    {
        base.Start();
        mass = Array.ConvertAll(Stage.Bodies, b => b.Physique.Mass);
        if (!Decides) return;
        var rowOf = new int[Crowd.At.Length];
        Array.Fill(rowOf, -1);
        for (int r = 0; r < Crowd.Rows.Length; r++) foreach (int seat in Crowd.Rows[r].Seats) rowOf[seat] = r;
        rules = new ChairRules(State, Below, Beside, rowOf, Crowd.Rows.Length);
    }

    public override string PromptOf(int handle)
    {
        if (handle >= CordFrom) return (State.Pulled & 1 << handle - CordFrom) == 0 ? "Pull the cord" : "";
        if (State.Sits[Me] >= 0) return State.Sits[Me] == handle ? "Get up" : "";
        if (State.Sits[1 - Me] == handle) return IsAlone ? "" : "Your friend sits there";
        Friend(Thin, "rooms.chairs.dont");
        return Array.IndexOf(Below, handle) >= 0 ? "Stand on it" : "Sit down";
    }

    public override void Use(int handle)
    {
        if (handle >= CordFrom) Ask(new ChairAsk { What = ChairWish.Pull, Which = handle - CordFrom });
        else Ask(new ChairAsk { What = State.Sits[Me] >= 0 ? ChairWish.Rise : ChairWish.Sit, Which = handle });
    }

    protected override void Judge(ChairAsk ask, int body)
    {
        if (rules == null) return;
        if (ask.What == ChairWish.Rise ? rules.Rise(body, mass) : ask.What == ChairWish.Pull ? rules.Pull(body, ask.Which, mass) : rules.Sit(body, ask.Which)) Changed();
    }

    protected override void Decide(float delta)
    {
        for (int i = 0; i < 2; i++)
            if (State.Sits[i] >= 0 && !IsHere(i) && rules.Rise(i, mass)) Changed();
        if (IsAlone) HelpOut(delta);
    }

    // The computer takes the other chair of the pair, and gets up when the cord is done.
    void HelpOut(float delta)
    {
        int other = 1 - Me, mine = State.Sits[Me], below = Array.IndexOf(Below, mine), beside = Array.IndexOf(Beside, mine), pair = Mathf.Max(below, beside);
        int wanted = pair < 0 || (State.Pulled & 1 << pair) != 0 ? -1 : below >= 0 ? Beside[pair] : Below[pair];
        waits += delta;
        if (State.Sits[other] != wanted)
        {
            if (waits < 1f) return;
            waits = 0f;
            if (State.Sits[other] >= 0 ? rules.Rise(other, mass) : rules.Sit(other, wanted)) Changed();
        }
        else if (wanted < 0) waits = 0f;
        else if (other == Thin && waits > 2.6f && rules.Pull(other, pair, mass))
        {
            waits = 0f;
            Changed();
        }
    }

    protected override Vector3? Seat(int body)
    {
        int chair = State.Sits[body];
        if (chair < 0) return null;
        int pair = Array.IndexOf(Below, chair);
        return Crowd.At[chair] + Vector3.up * (pair >= 0 ? SeatHigh + lifts[pair] : body == Thin ? -ThinSinks : -StrongSinks);
    }

    protected override string Hint(Player me)
    {
        int pair = Array.IndexOf(Below, State.Sits[Me]);
        if (pair >= 0) return Me == Strong ? "Nobody weighs more than you. Change places." : IsAlone ? "Wait for him to sit down." : "Now somebody heavier on the chair beside you.";
        if (Array.IndexOf(Beside, State.Sits[Me]) >= 0) return "Stay down until the cord is pulled.";
        return Me == Thin ? "Cords hang above some chairs. Stand on one." : "The chairs below the cords hang together, two by two.";
    }

    protected override void Show(float delta)
    {
        Crowd.Target = IsDone && dark > DarkFrom ? At(Stage.Me) : Nearest();
        for (int i = 0; i < Below.Length; i++) Swing(i, delta);
        for (int i = 0; i < 2; i++) Notice(i);
        Crowd.Move(State.Moved, !isShown);
        if (State.Drops != drops && isShown) Drop();
        drops = State.Drops;
        for (int i = 0; i < Cords.Length; i++)
        {
            bool isDown = (State.Pulled & 1 << i) != 0;
            if (isDown && (pulled & 1 << i) == 0 && isShown)
            {
                Sound("Bell cord", Cords[i].position);
                Sound("Bell", Cords[i].position, 0.8f, 0.8f);
                if (IsDone) dark = 0f;
            }
            pulledFor[i] = Mathf.MoveTowards(pulledFor[i], isDown ? 1f : 0f, delta * 2.5f);
            // Down a little, and then up into the dark.
            Cords[i].localPosition = cordRests[i] + Vector3.up * (pulledFor[i] < 0.4f ? -pulledFor[i] / 0.4f * CordFall : Mathf.Lerp(-CordFall, 3.2f, (pulledFor[i] - 0.4f) / 0.6f));
        }
        pulled = State.Pulled;
        Darken(delta);
        if (Crowd.Turn(Stage.Me.Eye)) Creak();
        untilCreak -= delta;
        isShown = true;
    }

    // The door that is closest to whoever looks.
    Vector3 Nearest()
    {
        Vector3 me = At(Stage.Me), best = Vector3.zero;
        float least = float.MaxValue;
        foreach (Room.Port port in Room.Ports)
        {
            Vector3 at = Room.transform.InverseTransformPoint(port.At.position);
            if (Flat(at, me) >= least) continue;
            (least, best) = (Flat(at, me), at);
        }
        return best;
    }

    void Swing(int pair, float delta)
    {
        float wanted = ChairRules.Lift(State, Below[pair], Beside[pair], mass) * ChairRules.Highest;
        float before = lifts[pair];
        lifts[pair] = Mathf.MoveTowards(before, wanted, delta * (wanted > before ? Climbs : Falls));
        Crowd.Lift[Below[pair]] = lifts[pair];
        if (before == 0f && lifts[pair] > 0f) Sound("Rack wheel", Cords[pair].position + Vector3.down * 2f, 0.8f, 0.8f);
        if (before > 0f && lifts[pair] == 0f) Sound("Door bangs", World(Crowd.At[Below[pair]]), 0.6f, 1.3f);
    }

    void Notice(int body)
    {
        int now = State.Sits[body];
        if (now == sits[body]) return;
        if (isShown && now >= 0)
        {
            // The chair sighs, not you.
            Sound("Breath", World(Crowd.At[now]), 0.7f, body == Strong ? 0.6f : 0.85f);
            if (Decides) Host("rooms.chairs.host");
        }
        if (isShown && now < 0) Sound("Crate pushed", World(Crowd.At[sits[body]]), 0.4f, 1.5f);
        sits[body] = now;
    }

    void Drop()
    {
        if (Array.IndexOf(Below, State.Sits[Me]) >= 0) Stage.Me.Stumble();
    }

    void Creak()
    {
        if (untilCreak > 0f) return;
        untilCreak = 5f;
        Vector3 behind = Stage.Me.Eye.position - Stage.Me.transform.forward * 3f;
        Sound("Creak", behind, 0.25f, 1.2f);
    }

    // After the last cord it is dark for a moment. Then they do not look at the door any more.
    void Darken(float delta)
    {
        if (dark > DarkTo + 1f) return;
        float before = dark;
        dark += delta;
        float power = dark < DarkTo ? Mathf.Clamp01(1f - dark / DarkFrom) : Mathf.Clamp01(dark - DarkTo);
        for (int i = 0; i < full.Length; i++) Room.Lamps[i].intensity = full[i] * power;
        if (before >= 0.6f || dark < 0.6f) return;
        Crowd.Target = At(Stage.Me);
        Crowd.TurnAll();
        for (int i = 0; i < 4; i++) Sound("Crate pushed", Stage.Me.transform.position + Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 3f, 0.6f, 1.2f + i * 0.1f);
    }

    protected override void Skip() => State.Pulled |= State.Pulled + 1;
}
