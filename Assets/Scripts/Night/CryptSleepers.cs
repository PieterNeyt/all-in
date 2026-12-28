using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class CryptState
{
    // How often every bell rang.
    public int[] Rings = new int[0];
    public Vampire[] Guests = new Vampire[0];
    // Of the night the beds were made for.
    public uint Seed;
}

public enum CryptWhat { Ring, Shut }

[Serializable]
public struct CryptAsk
{
    public CryptWhat What;
    public int Which;
}

// The crypt. Six guests sleep with a cord in their hand: whoever walks into one rings for service, and that is heard far away.
// They snore, and hold their breath when he is near: when it is quiet, hide. Rung for once a guest sits up and smells, rung for twice or robbed he comes after you, see VampireRules.
public class CryptSleepers : Post<CryptState, CryptAsk>
{
    // Further than a welder (12): he comes from two rooms away, not from the other end of the castle.
    const float Carries = 22f, RingAgain = 2.5f, Swings = 2.2f, SwingTurn = 38f, SwingsPerSecond = 2.6f;
    // Metres of floor between him and whoever listens, with ShutDoor for a door that is shut. A bell keeps them quiet for a while too.
    const float HoldsBreath = 13f, ShutDoor = 5f, QuietAfter = 7f, Breathes = 0.09f, Soft = 0.32f;
    const float TurnsHead = 70f, HeadSpeed = 55f, LooksAfter = 1.2f;
    // Metres that a lid and a bite are heard, and seconds between two moves that are sent.
    const float LidHeard = 9f, BiteHeard = 8f, SendsEvery = 0.09f;
    // What one of them has with him in his bed tonight, how much more it is worth, and where it lies: on his knees.
    static readonly Good[] Riches = { Good.GoldFrame, Good.EyeJar };
    const int RicherBy = 15;
    static readonly Vector3 OnKnees = new Vector3(0.02f, 0.84f, 1.31f);

    // Out of his own window, to look in at his neighbour.
    static readonly Vector3 Leans = new Vector3(0.04f, 0.01f, 0.17f);

    public int Number;
    public Room Room;
    // Of every sleeper: the cord in the room, his bell, and the parts of him that move.
    public Vector3[] From, To;
    public Transform[] Bells, Heads, Blankets;
    // He shares the double room, and turns to whoever comes in.
    public Transform GuestHead;
    public HidePlace Shared;
    // Of every sleeper: his bed, the number of the place on the tray over his legs, 0 without one, and what is seen of him awake.
    public VampireBed[] Beds;
    public int[] Trays;
    public VampireLook[] Looks;

    Quaternion[] hang;
    Quaternion guestRest;
    Vector3 guestAt;
    int[] rung;
    bool[] isAgainst;
    float[] since, untilRing, breath, pace;
    float untilLook, quiet, breathing = 1f, guestTurn, sharedFor, untilSend;

    VampireRules rules;
    readonly VampirePrey[] prey = new VampirePrey[Crew.Most];
    // By number of the thing: whose it is. Only where it is decided.
    readonly Dictionary<int, int> belongings = new Dictionary<int, int>();
    HidePlace[] hides;

    protected override string Line => "crypt";

    void Awake()
    {
        int count = From.Length;
        guestAt = GuestHead.localPosition;
        State.Rings = new int[count];
        (rung, isAgainst, since, untilRing, breath, pace) = (new int[count], new bool[count], new float[count], new float[count], new float[count], new float[count]);
        (hang, guestRest) = (Array.ConvertAll(Bells, b => b.localRotation), GuestHead.localRotation);
        for (int i = 0; i < count; i++)
        {
            since[i] = 100f;
            // No two in step.
            (breath[i], pace[i]) = (i * 0.37f % 1f, 3.4f + i * 0.71f % 1.3f);
        }
        State.Guests = Array.ConvertAll(Beds, _ => new Vampire { Since = VampireRules.LiesBack });
        for (int i = 0; i < count; i++) Looks[i].Begin(Beds[i], Room.transform);
        hides = Room.GetComponentsInChildren<HidePlace>(true);
    }

    public bool CanShut(int which) => State.Guests[which].CanBeShut;

    public void ShutLid(int which)
    {
        Hunter.Now.Noise(new RoomSpot(Number, Beds[which].At), LidHeard);
        Ask(new CryptAsk { What = CryptWhat.Shut, Which = which });
    }

    protected override void Judge(CryptAsk ask, int body)
    {
        if (ask.What == CryptWhat.Shut) Rules.Shut(ask.Which);
        else
        {
            State.Rings[ask.Which]++;
            if (MayRise) Rules.Ring(ask.Which, body, Players);
        }
        Changed();
    }

    // ---- Where it is decided

    // The ground is only known when the castle stands.
    VampireRules Rules => rules ??= new VampireRules(State.Guests, Beds, House.Now.Ground(Number), Bitten);
    int Players
    {
        get
        {
            int count = 0;
            foreach (int body in Crew.Now.Playing) if (!Night.Now.IsDead(body)) count++;
            return count;
        }
    }

    // Of the demon they are more afraid than you are.
    bool MayRise => Night.Now.State.Phase == NightPhase.Out && !(Hunter.Now.State.Mood != HunterMood.Away && Hunter.Now.State.At.Room == Number);

    void Decide(float delta)
    {
        if (State.Seed != Bags.Now.State.Seed) MakeBeds();
        // While the great clock turns nobody moves.
        if (Night.Now.IsTurning) return;
        Array.Clear(prey, 0, prey.Length);
        foreach (int body in Crew.Now.Playing) prey[body] = Know(body);
        foreach (BagThing thing in Bags.Now.State.Things)
        {
            if (!belongings.TryGetValue(thing.Id, out int whose) || !thing.IsCarried) continue;
            belongings.Remove(thing.Id);
            if (MayRise) Rules.Rob(whose, thing.Body, Players);
            break;
        }
        int before = Turns();
        Rules.Step(delta, prey, MayRise, Players);
        untilSend -= delta;
        if (Turns() == before && (untilSend > 0f || !Array.Exists(State.Guests, g => g.IsOut))) return;
        untilSend = SendsEvery;
        Changed();
    }

    int Turns()
    {
        int all = 0;
        foreach (Vampire one in State.Guests) all += one.Turns;
        return all;
    }

    VampirePrey Know(int body)
    {
        RoomSpot at = Crew.Now.At(body);
        BodyState state = Crew.Now.StateOf(body);
        bool isHere = at.Room == Number && Night.Now.IsLoose(body) && !Hunter.Now.Drags(body) && !LastBlow.Now.Has(body) && !Ducts.Now.Holds(body), isHidden = Hunter.Now.IsHidden(body);
        var one = new VampirePrey
        {
            IsThere = isHere && !isHidden && !BloodTrail.Now.IsPale(body), HasHidden = isHere && isHidden, At = at.At,
            Speed = new Vector2(state.Speed.x, state.Speed.z).magnitude, Voice = HunterRules.Voice(Crew.Now.Loudness(body)), IsLow = state.Crouched > 0.5f, HasLight = isHere && Tools.Now.IsLit(body),
        };
        Physique size = Physique.Of((Speaker)body);
        one.Eye = at.At + Vector3.up * (size.Eye - (size.Tall - size.Low) * state.Crouched);
        one.Beam = Quaternion.Euler(-state.Up, at.Turn, 0f) * Vector3.forward;
        if (one.HasHidden)
        {
            HidePlace place = Nearest(at.At);
            one.Front = Room.transform.InverseTransformPoint(place.transform.TransformPoint(Vector3.forward * 0.85f));
            one.At = Room.transform.InverseTransformPoint(place.transform.position);
        }
        return one;
    }

    HidePlace Nearest(Vector3 at)
    {
        HidePlace best = hides[0];
        foreach (HidePlace place in hides) if (Far(place) < Far(best)) best = place;
        return best;
        float Far(HidePlace place) => (Room.transform.InverseTransformPoint(place.transform.position) - at).sqrMagnitude;
    }

    // A new night: everybody lies down, and one of them has something with him that is worth a lot.
    void MakeBeds()
    {
        State.Seed = Bags.Now.State.Seed;
        Rules.Reset();
        BloodTrail.Now.Clean();
        belongings.Clear();
        foreach (BagThing thing in Bags.Now.State.Things)
        {
            int whose = thing.At.Room == Number && !thing.IsCarried ? Array.FindIndex(Trays, tray => tray != 0 && tray == thing.Place) : -1;
            if (whose >= 0) belongings.Add(thing.Id, whose);
        }
        int rich = (int)(State.Seed % (uint)Beds.Length);
        VampireBed bed = Beds[rich];
        Bags.Now.Lay(Riches[State.Seed / (uint)Beds.Length % (uint)Riches.Length], new RoomSpot(Number, bed.At + bed.Way * OnKnees, bed.Turn));
        BagThing with = Bags.Now.State.Things[Bags.Now.State.Things.Count - 1];
        with.Extra = RicherBy;
        belongings.Add(with.Id, rich);
        Changed();
    }

    // It does not kill, but what he has in both arms falls, and he is heard.
    void Bitten(int which, int body)
    {
        RoomSpot at = Crew.Now.At(body);
        BloodTrail.Now.Bleed(body);
        if (Bags.Now.IsLaden(body)) Bags.Now.LayDown(body, at);
        else Bags.Now.Fumble(body);
        Hunter.Now.Noise(at, BiteHeard);
    }

    // What rang before somebody came in is over.
    protected override void Heard(CryptState before)
    {
        if (before == null) rung = (int[])State.Rings.Clone();
    }

    protected override void Update()
    {
        base.Update();
        float delta = Time.deltaTime;
        if (Decides) Decide(delta);
        else foreach (Vampire one in State.Guests) one.Since += delta;
        bool isSeen = House.Now.IsPlaced(Number);
        for (int i = 0; i < From.Length; i++)
        {
            since[i] += Time.deltaTime;
            untilRing[i] -= Time.deltaTime;
            if (rung[i] != State.Rings[i])
            {
                (rung[i], since[i], quiet) = (State.Rings[i], 0f, QuietAfter);
                if (isSeen) Mixer.Here.Play("Crypt bell", Bells[i].position, 0.9f).pitch = 1.12f - 0.05f * i;
            }
        }
        for (int i = 0; i < Looks.Length; i++)
        {
            Vampire one = State.Guests[i];
            bool hasPrey = one.Prey >= 0 && !Crew.Now.IsGone(one.Prey) && Crew.Now.At(one.Prey).Room == Number;
            Looks[i].Show(one, hasPrey ? Crew.Now.Bodies[one.Prey] : null, one.Prey == Crew.Now.Me, isSeen, delta);
        }
        if (!isSeen) return;
        if (House.Now.Here == Number) Walk();
        Sleep();
        Share();
    }

    // ---- Walking into a cord, on the computer of whoever does

    void Walk()
    {
        Player me = Crew.Now.Mine;
        Vector3 feet = Room.transform.InverseTransformPoint(me.transform.position);
        BodyState body = me.State;
        float tall = Mathf.Lerp(me.Physique.Tall, me.Physique.Low, body.Crouched);
        bool isFree = me.HasControl && !Hunter.Now.IsHidden(Crew.Now.Me);
        for (int i = 0; i < From.Length; i++)
        {
            bool was = isAgainst[i];
            isAgainst[i] = isFree && CryptCords.Touches(From[i], To[i], feet, tall, me.Physique.Radius);
            if (!isAgainst[i] || was || untilRing[i] > 0f) continue;
            untilRing[i] = RingAgain;
            Hunter.Now.Noise(new RoomSpot(Number, feet), Carries);
            Ask(new CryptAsk { What = CryptWhat.Ring, Which = i });
        }
    }

    // ---- What is seen and heard

    bool IsHeNear()
    {
        HunterState him = Hunter.Now.State;
        if (him.Mood == HunterMood.Away) return false;
        return him.At.Room == Number || House.Now.Hear(him.At, out _, out float length, out int shut) && length + shut * ShutDoor < HoldsBreath;
    }

    void Sleep()
    {
        untilLook -= Time.deltaTime;
        quiet -= Time.deltaTime;
        if (untilLook <= 0f)
        {
            untilLook = 0.25f;
            if (IsHeNear()) quiet = Mathf.Max(quiet, 1.5f);
        }
        breathing = Mathf.MoveTowards(breathing, quiet > 0f ? 0f : 1f, Time.deltaTime * (quiet > 0f ? 4f : 0.5f));
        for (int i = 0; i < From.Length; i++)
        {
            // Awake, or with the lid on him, he does not snore.
            bool isAsleep = State.Guests[i].Mood == VampireMood.Sleeps && !Looks[i].IsAwake;
            if (isAsleep && breathing > 0f && (breath[i] += Time.deltaTime / pace[i]) >= 1f)
            {
                breath[i] -= 1f;
                if (quiet <= 0f) Mixer.Here.Play("Crypt snore", Heads[i].position, Soft).pitch = 0.86f + 0.07f * i;
            }
            Blankets[i].localScale = new Vector3(1f, 1f + Breathes * breathing * Mathf.Sin(Mathf.PI * Mathf.Clamp01(breath[i] * 1.6f)), 1f);
            float left = Mathf.Clamp01(1f - since[i] / Swings);
            Bells[i].localRotation = hang[i] * Quaternion.Euler(Mathf.Sin(since[i] * SwingsPerSecond * 2f * Mathf.PI) * SwingTurn * left * left, 0f, 0f);
        }
    }

    // Not at once: first it is dark, then he moves.
    void Share()
    {
        sharedFor = Hunter.Now.IsTaken(Shared) ? sharedFor + Time.deltaTime : 0f;
        float wanted = sharedFor > LooksAfter ? TurnsHead : 0f;
        if (guestTurn == 0f && wanted > 0f && Hunter.Now.IsHidden(Crew.Now.Me)) Mixer.Here.Play("Breath", GuestHead.position, 0.35f);
        guestTurn = Mathf.MoveTowards(guestTurn, wanted, HeadSpeed * Time.deltaTime);
        GuestHead.localRotation = Quaternion.Euler(0f, guestTurn, 0f) * guestRest;
        GuestHead.localPosition = guestAt + Leans * Mathf.SmoothStep(0f, 1f, guestTurn / TurnsHead);
    }
}
