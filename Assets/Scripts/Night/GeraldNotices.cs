using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// What Gerald makes of what you do: the occasions for his lines, and what he remembers. Only where it is decided, so everybody hears the same.
public class GeraldNotices
{
    // Seconds. After a night there are other words to read before his.
    const float NightAfter = 6f, HelloAfter = 3f, ScreamAfter = 5f;
    // Seconds that somebody stands there, sits there, or keeps silent, and between two hops that belong together.
    const float Lurks = 26f, Squats = 5f, Silent = 150f, Together = 3.5f, Loud = 0.12f;
    // On the clock he comes in at the last moment.
    const float Late = 15f;
    // Metres from the window.
    const float Close = 2.2f, Hit = 0.9f;
    // From how many coins an evening is a very good one, something is dear, and something is rubbish.
    const int Rich = 20, RichPerHead = 25, Dear = 20, Cheap = 2, Regulars = 5, Tries = 3;

    // In the first night, one at a time and each at its moment: before they leave, with a part in the hands, and with something to sell.
    static readonly string[] Lessons = { "firsttask", "firstpart", "firstsell" };

    public GeraldMemory Memory = new GeraldMemory();
    // Who has had a shroom, a bit for every body.
    public int Tripped;

    class Seen
    {
        public float Stood, Sat, Quiet, SinceHop;
        public int Hops;
        public bool WasInAir, WasInside;
    }

    readonly Seen[] seen = { new Seen(), new Seen(), new Seen(), new Seen() };
    // Said this evening already.
    readonly HashSet<string> once = new HashSet<string>();
    NightPhase phase;
    // Of tonight: coins for loot, bits for who was caught, and for who came in at the last moment.
    int earned, caught, late, fallen = -1, hour;
    bool isHello, wasHushed, isBegun;

    static bool Maybe(float share) => Random.value < share;

    public void CountTied()
    {
        caught |= Night.Now.State.Tied;
    }

    // ---- The trade

    public void Sold(GeraldWords talk, Good best, int worth, int sum)
    {
        int before = earned, good = Rich + RichPerHead * Crew.Now.Playing.Count;
        earned += sum;
        Rest();
        // Once an evening that it is a very good one, otherwise about the best thing.
        talk.Wish(before < good && earned >= good ? "rich" : worth >= Dear && Maybe(0.45f) ? "dear" : worth <= Cheap && Maybe(0.45f) ? "cheap" : "sell." + best);
    }

    public void Bought(GeraldWords talk, Good good)
    {
        int bit = 1 << (int)good % 32;
        bool isAgain = (Memory.Bought & bit) != 0;
        Memory.Bought |= bit;
        Memory.Poor = 0;
        Rest();
        talk.Wish(isAgain && Maybe(0.5f) ? "same" : "buy." + good);
    }

    public void TooDear(GeraldWords talk)
    {
        Rest();
        talk.Wish(++Memory.Poor >= Tries && Maybe(0.6f) ? "poorer" : "poor");
    }

    // Whoever trades does not just stand there.
    void Rest()
    {
        foreach (Seen one in seen) one.Stood = 0f;
    }

    // ---- Every frame. Window: where he is, in the space of the bedroom.

    public void Look(GeraldWords talk, float delta, bool canTalk, bool isHere, ShopState shop, Vector3 window)
    {
        NightState night = Night.Now.State;
        if (night.Phase != phase || !isBegun) Turn(talk, night, isHere);
        if (!isHere) Memory.WasAway = true;
        CountHours(talk, night, canTalk);
        int near = 0;
        foreach (int body in Crew.Now.Playing) if (!Night.Now.IsDead(body) && Watch(talk, body, delta, canTalk, night, window)) near |= 1 << body;
        if (canTalk && isHere && night.Number == 1) Teach(talk, night);
        if (canTalk && isHere) Remark(talk, night, near, shop, window);
        wasHushed = shop.IsHushed;
    }

    void Teach(GeraldWords talk, NightState night)
    {
        if (!talk.IsFree) return;
        bool[] isNow =
        {
            night.Phase is NightPhase.Locked or NightPhase.Out && Chores.Now.State.Tonight.TrueForAll(d => !d.IsDone),
            HasInRoom(t => t.What == Good.BombPart),
            night.Phase == NightPhase.Home && HasInRoom(t => Goods.IsLoot(t.What)),
        };
        for (int i = 0; i < Lessons.Length; i++)
        {
            if (!isNow[i] || (Memory.Taught & 1 << i) != 0) continue;
            Memory.Taught |= 1 << i;
            talk.Wish(Lessons[i], 0.4f);
            return;
        }
    }

    static bool HasInRoom(Predicate<BagThing> isRight) => Bags.Now.State.Things.Exists(t => isRight(t) && (t.IsCarried ? Crew.Now.At(t.Body) : t.At).Room == Night.Now.Bedroom);

    void Turn(GeraldWords talk, NightState night, bool isHere)
    {
        (NightPhase before, bool wasBegun) = (phase, isBegun);
        (phase, isBegun) = (night.Phase, true);
        if (night.Phase == NightPhase.Out && before != NightPhase.Out) (earned, caught, late) = (0, 0, 0);
        if (night.Phase != NightPhase.Home) return;
        once.Clear();
        isHello = false;
        talk.BeginEvening();
        if (wasBegun && isHere) LookBack(talk);
    }

    // The night is over: whom he got, that there is nothing to buy, or how close it was.
    void LookBack(GeraldWords talk)
    {
        int all = 0;
        foreach (int body in Crew.Now.Playing) all |= 1 << body;
        int got = caught & all, again = got & Memory.Caught;
        bool hasLoot = HasInRoom(t => Goods.IsLoot(t.What));
        Memory.Empty = hasLoot ? 0 : Memory.Empty + 1;
        Memory.Caught = got;
        string about = again != 0 && Maybe(0.6f) ? "again" : (all & ~got) == 0 ? Crew.Now.Playing.Count == 1 ? "alone" : "all" : got != 0 ? WhoOf(got) : !hasLoot ? Memory.Empty > 1 ? "still" : "nothing" : late != 0 ? "late" : null;
        if (about == null) return;
        isHello = true;
        talk.Wish(about, NightAfter);
    }

    static string WhoOf(int got)
    {
        if ((got & got - 1) != 0) return "caught";
        int body = 0;
        while (got >> body != 1) body++;
        return "caught." + (Speaker)body;
    }

    void CountHours(GeraldWords talk, NightState night, bool canTalk)
    {
        int now = night.Phase == NightPhase.Out ? HourRules.Hour(night.Left) : 0;
        if (now > hour && canTalk) talk.Wish("scream", ScreamAfter);
        hour = now;
    }

    // Whether that one is near.
    bool Watch(GeraldWords talk, int body, float delta, bool canTalk, NightState night, Vector3 window)
    {
        Seen one = seen[body];
        RoomSpot at = Crew.Now.At(body);
        bool isInside = at.Room == Night.Now.Bedroom;
        if (isInside && !one.WasInside && night.Phase == NightPhase.Out && night.Left < Late && night.Left > 0f) late |= 1 << body;
        one.WasInside = isInside;
        one.SinceHop += delta;
        BodyState state = Crew.Now.StateOf(body);
        bool isNear = isInside && Vector3.ProjectOnPlane(at.At - window, Vector3.up).magnitude < Close;
        if (Crew.Now.Loudness(body) > Loud) one.Quiet = 0f;
        else if (isNear) one.Quiet += delta;
        one.Stood = isNear && state.Speed.sqrMagnitude < 0.5f ? one.Stood + delta : 0f;
        one.Sat = isNear && state.Crouched > 0.6f ? one.Sat + delta : 0f;
        if (isNear && state.InAir && !one.WasInAir) (one.Hops, one.SinceHop) = (one.SinceHop < Together ? one.Hops + 1 : 1, 0f);
        one.WasInAir = state.InAir;
        return isNear;
    }

    // The first of these that he has not said yet tonight.
    void Remark(GeraldWords talk, NightState night, int near, ShopState shop, Vector3 window)
    {
        // Thrown at him, or nearly.
        int down = 0;
        foreach (BagThing thing in Bags.Now.State.Things) if (thing.HasFallen && !thing.IsCarried && thing.At.Room == Night.Now.Bedroom && Vector3.ProjectOnPlane(thing.At.At - window, Vector3.up).magnitude < Hit) down++;
        if (fallen >= 0 && down > fallen) talk.Wish("throws", 0.6f);
        fallen = down;
        if (wasHushed && !shop.IsHushed && Maybe(0.35f)) talk.Notice("phew", 1f);
        if (near == 0) return;
        if (Memory.WasAway && Once(talk, "back")) Memory.WasAway = false;
        int trips = Tripped & near & ~Memory.Tripped;
        if (trips != 0 && Once(talk, "trip")) Memory.Tripped |= trips;
        if (!isHello && night.Phase == NightPhase.Home)
        {
            isHello = true;
            talk.Wish("hello", HelloAfter);
        }
        if (night.Number >= Regulars && !Memory.HasCounted && night.Phase == NightPhase.Home && Once(talk, "nights")) Memory.HasCounted = true;
        if (near == 15) Once(talk, "four");
        for (int body = 0; body < Crew.Most; body++)
        {
            if ((near & 1 << body) == 0) continue;
            Seen one = seen[body];
            if (one.Hops >= 3 && one.SinceHop < 1f) Once(talk, "jump");
            if (one.Sat > Squats) Once(talk, "crouch");
            if (one.Stood > Lurks) Once(talk, "lurks");
            if (Session.IsTogether && one.Quiet > Silent) Once(talk, "silent");
        }
    }

    bool Once(GeraldWords talk, string occasion)
    {
        if (once.Contains(occasion) || !talk.Notice(occasion, 0.4f)) return false;
        once.Add(occasion);
        return true;
    }
}
