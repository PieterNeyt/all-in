using System;
using System.Linq;
using UnityEngine;

public enum ChairWish : byte { Sit, Rise, Pull, SitGood, RiseGood }

[Serializable]
public struct ChairAsk
{
    public ChairWish What;
    public int Which;
}

// The chair room, a game of weight: the thin one stands on a chair below a cord, the strong one sits down on the chair beside it, and up he goes. Do not get up now.
// Then one of them sees a chair that turned its back, and only the other one may sit on it: four times, up the slope to the window. And then the good chair is free.
[DefaultExecutionOrder(-25)]
public class ChairGame : RoomGame<ChairState, ChairAsk>
{
    // Handles from here on are cords, below it places.
    public const int CordFrom = 1000, GoodChair = 2000, Curtain = 2001, Ticket = 2002;
    const float SeatHigh = 0.45f, Climbs = 0.8f, Falls = 5f, DarkFrom = 0.15f, DarkTo = 1.7f, CordFall = 0.35f;
    // Whoever sits has his feet this far below the floor; his knees do the rest.
    const float ThinSinks = 0.42f, StrongSinks = 0.24f;

    public ChairCrowd Crowd;
    public int[] Below, Beside;
    public Transform[] Cords;
    // Three places for every find.
    public int[] Odds;
    public Transform Good;
    public GameObject Thanks;

    ChairRules rules;
    Vector3[] cordRests;
    float[] mass, full;
    readonly float[] lifts = new float[ChairRules.Cords], high = new float[2], pulledFor = new float[ChairRules.Cords];
    int pulled, drops;
    int[] sits = { -1, -1 };
    const float Helps = 25f, HelpsEvery = 5f, ComputerSees = 1f, SaysEvery = 4f, Next = 2f;
    readonly Remark remark = new Remark();
    int found;
    bool hasSat;
    float searching, untilHelp, seen, untilSaid;
    float dark = 10f, untilCreak, waits;
    bool isShown;

    bool AreCordsDown => ChairRules.AreCordsDown(State);
    bool IsSeer => ChairRules.Seer(State) == Me;
    public override bool IsDone => State.HasSat;
    protected override int Progress => State.Pulled + State.Found + (State.HasSat ? 1 : 0);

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
        rules = new ChairRules(State, Below, Beside, rowOf, Crowd.Rows.Length, Odds);
    }

    public override string PromptOf(int handle)
    {
        if (handle == Curtain) return remark.Or(handle, "Look behind the curtain");
        if (handle == Ticket) return remark.Or(handle, "Read the ticket");
        if (handle == GoodChair) return State.Good == Me ? "Get up" : State.Good >= 0 ? Prompts.No("Your friend sits there") : State.Found < ChairRules.Finds ? Prompts.No("Reserved") : "Sit down. It is for you";
        if (State.Good == Me) return "";
        if (handle >= CordFrom) return (State.Pulled & 1 << handle - CordFrom) == 0 ? "Pull the cord" : "";
        if (State.Sits[Me] >= 0) return State.Sits[Me] == handle ? "Get up" : "";
        if (State.Sits[1 - Me] == handle) return IsAlone ? "" : Prompts.No("Your friend sits there");
        if (handle == State.Odd && IsSeer) return Prompts.Other("Not for you. For your friend");
        Friend(Thin, "rooms.chairs.dont");
        return Array.IndexOf(Below, handle) >= 0 ? "Stand on it" : "Sit down";
    }

    public override void Use(int handle)
    {
        if (handle == Curtain)
        {
            remark.Say(handle, "A very small chair. It faces the corner.");
            Sound("Cloth slides", Stage.Me.transform.position + Vector3.up, 0.6f);
        }
        else if (handle == Ticket) remark.Say(handle, "\"Admit one. No exit during the performance.\"");
        else if (handle == GoodChair) Ask(new ChairAsk { What = State.Good == Me ? ChairWish.RiseGood : ChairWish.SitGood });
        else if (State.Good == Me) return;
        else if (handle >= CordFrom) Ask(new ChairAsk { What = ChairWish.Pull, Which = handle - CordFrom });
        else Ask(new ChairAsk { What = State.Sits[Me] >= 0 ? ChairWish.Rise : ChairWish.Sit, Which = handle });
    }

    protected override void Judge(ChairAsk ask, int body)
    {
        if (rules == null) return;
        if (ask.What == ChairWish.SitGood ? rules.SitGood(body) : ask.What == ChairWish.RiseGood ? rules.RiseGood(body) : ask.What == ChairWish.Rise ? rules.Rise(body, mass) : ask.What == ChairWish.Pull ? rules.Pull(body, ask.Which, mass) : rules.Sit(body, ask.Which)) Changed();
    }

    protected override void Decide(float delta)
    {
        for (int i = 0; i < 2; i++)
        {
            if (State.Sits[i] >= 0 && !IsHere(i) && rules.Rise(i, mass)) Changed();
            if (State.Good == i && !IsHere(i) && rules.RiseGood(i)) Changed();
        }
        if (IsAlone) HelpOut(delta);
    }

    // The computer takes the other chair of the pair, and gets up when the cord is done.
    void HelpOut(float delta)
    {
        int other = 1 - Me, mine = State.Sits[Me], below = Array.IndexOf(Below, mine), beside = Array.IndexOf(Beside, mine), pair = Mathf.Max(below, beside);
        int wanted = pair < 0 || (State.Pulled & 1 << pair) != 0 ? -1 : below >= 0 ? Beside[pair] : Below[pair];
        waits += delta;
        if (State.Odd >= 0) wanted = Seek(delta);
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

    // You see it: look at it from close by, and the friend sits down. He sees it: he says where.
    int Seek(float delta)
    {
        Vector3 odd = World(Crowd.At[State.Odd]) + Vector3.up * 0.6f;
        float far = Flat(Stage.Me.transform.position, odd);
        if (IsSeer)
        {
            seen = far < Next + 0.5f && Looks(Stage.Me, odd, 9f) ? seen + delta : 0f;
            return seen > ComputerSees ? State.Odd : -1;
        }
        untilSaid -= delta;
        if (untilSaid > 0f) return -1;
        untilSaid = SaysEvery;
        Vector3 way = Stage.Me.transform.InverseTransformPoint(odd);
        string side = Mathf.Abs(way.x) > Mathf.Abs(way.z) ? way.x > 0f ? "to your right" : "to your left" : way.z > 0f ? "in front of you" : "behind you";
        Tell($"Your friend: \"{(far < Next ? "Close" : far < 2f * Next ? "A bit further" : "Far")}, {side}.\"", SaysEvery - 0.5f);
        return -1;
    }

    protected override Vector3? Seat(int body)
    {
        if (State.Good == body) return Room.transform.InverseTransformPoint(Good.position) + Vector3.down * (body == Thin ? ThinSinks : StrongSinks);
        int chair = State.Sits[body];
        if (chair < 0) return null;
        int pair = Array.IndexOf(Below, chair);
        return Crowd.At[chair] + Vector3.up * (pair >= 0 ? SeatHigh + lifts[pair] : body == Thin ? -ThinSinks : -StrongSinks);
    }

    protected override string Hint(Player me)
    {
        if (AreCordsDown)
        {
            if (State.Found >= ChairRules.Finds) return "The good chair is not reserved any more.";
            return IsSeer ? "One chair near the carpet has turned its back on you. Your friend does not see which. Tell." : "Your friend sees a chair that is different. You have to sit on it.";
        }
        int pair = Array.IndexOf(Below, State.Sits[Me]);
        if (pair >= 0) return Me == Strong ? "Nobody weighs more than you. Change places." : IsAlone ? "Wait for him to sit down." : "Now somebody heavier on the chair beside you.";
        if (Array.IndexOf(Beside, State.Sits[Me]) >= 0) return "Stay down until the cord is pulled.";
        return Me == Thin ? "Cords hang above some chairs. Stand on one." : "The chairs below the cords hang together, two by two.";
    }

    protected override void Show(float delta)
    {
        Crowd.Target = AreCordsDown && dark > DarkFrom ? At(Stage.Me) : Nearest();
        Crowd.Odd = IsSeer ? State.Odd : -1;
        Crowd.AreAway = IsDone;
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
                if (AreCordsDown) dark = 0f;
            }
            pulledFor[i] = Mathf.MoveTowards(pulledFor[i], isDown ? 1f : 0f, delta * 2.5f);
            // Down a little, and then up into the dark.
            Cords[i].localPosition = cordRests[i] + Vector3.up * (pulledFor[i] < 0.4f ? -pulledFor[i] / 0.4f * CordFall : Mathf.Lerp(-CordFall, 3.2f, (pulledFor[i] - 0.4f) / 0.6f));
        }
        pulled = State.Pulled;
        Search(delta);
        Darken(delta);
        if (Crowd.Turn(Stage.Me.Eye)) Creak();
        untilCreak -= delta;
        isShown = true;
    }

    void Search(float delta)
    {
        if (State.Found != found || IsDone != hasSat)
        {
            if (isShown)
            {
                dark = 0f;
                Sound("Bell", Good.position, 0.7f, IsDone ? 0.6f : 1f + 0.1f * State.Found);
            }
            (found, hasSat, searching) = (State.Found, IsDone, 0f);
        }
        Thanks.SetActive(IsDone);
        if (State.Odd < 0) return;
        // Whoever looks for too long hears it.
        searching += delta;
        untilHelp -= delta;
        if (searching < Helps || untilHelp > 0f) return;
        untilHelp = HelpsEvery;
        Sound("Creak", World(Crowd.At[State.Odd]) + Vector3.up * 0.5f, 0.6f, 0.9f);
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

    protected override void Skip()
    {
        if (!AreCordsDown) State.Pulled |= State.Pulled + 1;
        else if (State.Found < ChairRules.Finds) State.Found++;
        else State.HasSat = true;
        rules.Choose();
    }
}
